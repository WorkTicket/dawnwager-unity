using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Wolfsun;
using Wolfsun.Net;

namespace DawnwagerServer
{
    /// <summary>
    /// Matchmaking and referee server. Players connect over TCP and exchange one JSON message per line (see NetMsg).
    /// The server pairs players by rating with the game's own Matchmaker, runs the real rules engine as referee
    /// (it rejects illegal moves, enforces turn time, ends the match), and relays every accepted move to both players.
    /// Each client runs an identical copy of the match from the same seed, so the two stay in step.
    /// Known limit for Early Access: both clients hold full match state, so a modified client could read hidden information.
    /// </summary>
    public sealed class GameServer
    {
        private static readonly JsonSerializerOptions Json = new JsonSerializerOptions { IncludeFields = true };
        private const int MaxLineBytes = 64 * 1024;
        public const double TurnSeconds = 90, OpeningSeconds = 30;

        private sealed class Session
        {
            public string Id, Name = "Player", PlayerId;
            public TcpClient Tcp;
            public StreamWriter Out;
            public readonly SemaphoreSlim WriteGate = new SemaphoreSlim(1, 1);
            public Room Room;
            public int Seat = -1;
            public double Mmr = 1500, Rd = 350;
            public bool Alive = true;
            public string[] Deck = Array.Empty<string>();
            public string Hero = "A23";
            public QueueMode Mode;
            public DateTime QueuedAt;
        }

        private sealed class Room
        {
            public AuthoritativeDuel Duel;
            public Session[] Players = new Session[2];
            public int[][] Replace = new int[2][];
            public int Seq;
            public DateTime TurnStarted = DateTime.UtcNow;
            public bool Ended;
            public readonly object Gate = new object();
            /// <summary>Held from applying a move until it has been relayed, so every client sees moves in one order.</summary>
            public readonly SemaphoreSlim Order = new SemaphoreSlim(1, 1);
        }

        private readonly Matchmaker matchmaker = new Matchmaker();
        public int MaxConnectionsPerIp = 12;
        private static readonly TimeSpan IdleTimeout = TimeSpan.FromMinutes(5);
        public int MaxMessagesPerSecond = 40;
        private readonly ConcurrentDictionary<string, int> perIp = new ConcurrentDictionary<string, int>();
        private readonly ConcurrentDictionary<string, Session> queued = new ConcurrentDictionary<string, Session>();
        private readonly List<Room> rooms = new List<Room>();
        private readonly object roomsGate = new object();
        private readonly Random rng = new Random();
        private readonly HashSet<string> baseCards = new HashSet<string>(
            Catalog.All.Where(c => c.Faction != 'P' && c.Faction != 'X').Select(c => c.Id));
        private TcpListener listener;
        private CancellationTokenSource stop;
        public int Port => ((IPEndPoint)listener.LocalEndpoint).Port;
        public int ActiveRooms { get { lock (roomsGate) return rooms.Count; } }
        public int QueuedPlayers => matchmaker.QueuedCount;
        public int Completed;

        public void Start(int port)
        {
            stop = new CancellationTokenSource();
            listener = new TcpListener(IPAddress.Any, port);
            listener.Start();
            _ = Task.Run(() => AcceptLoop(stop.Token));
            _ = Task.Run(() => PairLoop(stop.Token));
            _ = Task.Run(() => ClockLoop(stop.Token));
        }

        public void Stop() { stop?.Cancel(); listener?.Stop(); }

        // ------------------------------------------------------------------ connections

        private async Task AcceptLoop(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                TcpClient tcp;
                try { tcp = await listener.AcceptTcpClientAsync(); }
                catch (Exception) { return; }
                tcp.NoDelay = true;
                // Cap simultaneous connections per address so one machine cannot exhaust the server.
                string ip = (tcp.Client.RemoteEndPoint as IPEndPoint)?.Address.ToString() ?? "?";
                int open = perIp.AddOrUpdate(ip, 1, (_, n) => n + 1);
                if (open > MaxConnectionsPerIp) { perIp.AddOrUpdate(ip, 0, (_, n) => n - 1); try { tcp.Close(); } catch (Exception) { } continue; }
                _ = Task.Run(async () => { try { await Serve(tcp, token); } finally { perIp.AddOrUpdate(ip, 0, (_, n) => Math.Max(0, n - 1)); } });
            }
        }

        private async Task Serve(TcpClient tcp, CancellationToken token)
        {
            var s = new Session { Id = Guid.NewGuid().ToString("N"), Tcp = tcp };
            try
            {
                var stream = tcp.GetStream();
                s.Out = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };
                using var reader = new StreamReader(stream, Encoding.UTF8);
                var buffer = new char[1];
                long windowStart = Environment.TickCount64; int inWindow = 0;
                while (!token.IsCancellationRequested)
                {
                    string line = await ReadLine(reader);
                    if (line == null) break;
                    long now = Environment.TickCount64;
                    if (now - windowStart > 1000) { windowStart = now; inWindow = 0; }
                    if (++inWindow > MaxMessagesPerSecond) { await Send(s, Error("too many messages")); break; }
                    NetMsg msg;
                    try { msg = JsonSerializer.Deserialize<NetMsg>(line, Json); }
                    catch (JsonException) { await Send(s, Error("bad message")); break; }
                    if (msg == null) continue;
                    if (!await Handle(s, msg)) break;
                }
            }
            catch (Exception e) when (e is IOException || e is ObjectDisposedException || e is SocketException || e is OperationCanceledException) { }
            finally { await Drop(s); }
        }

        private static async Task<string> ReadLine(StreamReader reader)
        {
            var sb = new StringBuilder();
            var one = new char[1];
            // A connection that sends nothing for five minutes is dropped, so idle sockets cannot pile up.
            using var idle = new CancellationTokenSource(IdleTimeout);
            while (true)
            {
                int n = await reader.ReadAsync(one.AsMemory(0, 1), idle.Token);
                if (n == 0) return sb.Length == 0 ? null : sb.ToString();
                if (one[0] == '\n') return sb.ToString();
                sb.Append(one[0]);
                if (sb.Length > MaxLineBytes) return null;
            }
        }

        private async Task Drop(Session s)
        {
            s.Alive = false;
            if (!string.IsNullOrEmpty(s.PlayerId)) matchmaker.Cancel(s.PlayerId, s.Mode);
            queued.TryRemove(s.Id, out _);
            var room = s.Room;
            if (room != null)
            {
                Session other = null;
                bool ended;
                await room.Order.WaitAsync();
                try {
                lock (room.Gate)
                {
                    ended = room.Ended;
                    if (!ended) { room.Duel.Concede(s.Seat); other = room.Players[1 - s.Seat]; }
                }
                if (!ended && other != null)
                {
                    await Send(other, new NetMsg { type = "opponentLeft" });
                    await Finish(room);
                }
                } finally { room.Order.Release(); }
            }
            try { s.Tcp.Close(); } catch (Exception) { }
        }

        private static NetMsg Error(string why) => new NetMsg { type = "error", reason = why };

        private async Task Send(Session s, NetMsg msg)
        {
            if (!s.Alive || s.Out == null) return;
            string line = JsonSerializer.Serialize(msg, Json);
            await s.WriteGate.WaitAsync();
            try { await s.Out.WriteLineAsync(line); }
            catch (Exception e) when (e is IOException || e is ObjectDisposedException) { s.Alive = false; }
            finally { s.WriteGate.Release(); }
        }

        // ------------------------------------------------------------------ messages

        private async Task<bool> Handle(Session s, NetMsg m)
        {
            switch (m.type)
            {
                case "hello":
                    if (m.protocol != NetMsg.ProtocolVersion) { await Send(s, Error("Update the game: this server speaks protocol " + NetMsg.ProtocolVersion)); return false; }
                    s.PlayerId = string.IsNullOrWhiteSpace(m.playerId) ? s.Id : Truncate(m.playerId, 64);
                    s.Name = string.IsNullOrWhiteSpace(m.name) ? "Player" : Truncate(m.name, 24);
                    await Send(s, new NetMsg { type = "welcome", playerId = s.PlayerId });
                    return true;
                case "queue": return await Enqueue(s, m);
                case "cancel":
                    if (s.PlayerId != null) matchmaker.Cancel(s.PlayerId, s.Mode);
                    queued.TryRemove(s.Id, out _);
                    return true;
                case "keep": return await Keep(s, m);
                case "move": return await PlayMove(s, m);
                case "concede":
                    if (s.Room != null)
                    {
                        lock (s.Room.Gate) { if (!s.Room.Ended) s.Room.Duel.Concede(s.Seat); }
                        await Finish(s.Room);
                    }
                    return true;
                default:
                    await Send(s, Error("unknown message"));
                    return true;
            }
        }

        private static string Truncate(string text, int max) => text.Length <= max ? text : text.Substring(0, max);

        private async Task<bool> Enqueue(Session s, NetMsg m)
        {
            if (s.PlayerId == null) { await Send(s, Error("say hello first")); return false; }
            if (s.Room != null) return true;
            var deck = m.deck ?? Array.Empty<string>();
            if (!Campaign.LegalDeck(deck, baseCards) || Hero.All.All(h => h.Id != m.hero0)) { await Send(s, Error("deck not legal")); return true; }
            s.Deck = deck;
            s.Hero = m.hero0;
            s.Mode = string.Equals(m.mode, "Ranked", StringComparison.OrdinalIgnoreCase) ? QueueMode.Ranked : QueueMode.Casual;
            s.Mmr = Math.Clamp(m.mmr, 0, 5000);
            s.Rd = Math.Clamp(m.rd, 30, 500);
            s.QueuedAt = DateTime.UtcNow;
            queued[s.Id] = s;
            matchmaker.Enqueue(new QueueTicket
            {
                PlayerId = s.PlayerId, Mode = s.Mode, Mmr = s.Mmr, MmrRd = s.Rd, DeckHash = "", AllowAiFill = false
            });
            await Send(s, new NetMsg { type = "queued", queued = matchmaker.QueuedCount });
            return true;
        }

        private async Task PairLoop(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                await Task.Delay(400);
                MatchPair pair;
                while ((pair = matchmaker.TryPair(DateTime.UtcNow)) != null)
                {
                    var a = queued.Values.FirstOrDefault(x => x.PlayerId == pair.A.PlayerId && x.Alive && x.Room == null);
                    var b = queued.Values.FirstOrDefault(x => x.PlayerId == pair.B.PlayerId && x.Alive && x.Room == null);
                    if (a == null || b == null)
                    {
                        // One side vanished while waiting: put the other back in line.
                        var keep = a ?? b;
                        if (keep != null) matchmaker.Enqueue(pair.A.PlayerId == keep.PlayerId ? pair.A : pair.B);
                        continue;
                    }
                    queued.TryRemove(a.Id, out _); queued.TryRemove(b.Id, out _);
                    await StartRoom(a, b);
                }
            }
        }

        private async Task StartRoom(Session a, Session b)
        {
            if (rng.Next(2) == 0) (a, b) = (b, a); // random seats
            int seed = rng.Next(), first = rng.Next(1, 7), second;
            do { second = rng.Next(1, 7); } while (second == first);
            var duel = new AuthoritativeDuel(Guid.NewGuid().ToString("N"), new[] { a.PlayerId, b.PlayerId }, a.Deck, b.Deck, a.Hero, b.Hero,
                "P0" + first, "P0" + second, seed, false, a.Mode, 24);
            var room = new Room { Duel = duel, Players = new[] { a, b } };
            a.Room = room; a.Seat = 0; b.Room = room; b.Seat = 1;
            lock (roomsGate) rooms.Add(room);
            foreach (var s in room.Players)
            {
                var other = room.Players[1 - s.Seat];
                await Send(s, new NetMsg
                {
                    type = "matched", matchId = duel.MatchId, seat = s.Seat, seed = seed, mode = a.Mode.ToString(),
                    deck0 = a.Deck, deck1 = b.Deck, hero0 = a.Hero, hero1 = b.Hero,
                    prophecy0 = "P0" + first, prophecy1 = "P0" + second,
                    opponentName = other.Name, opponentMmr = other.Mmr, opponentRd = other.Rd
                });
            }
            room.TurnStarted = DateTime.UtcNow;
        }

        private async Task<bool> Keep(Session s, NetMsg m)
        {
            var room = s.Room;
            if (room == null) return true;
            bool both = false;
            lock (room.Gate)
            {
                if (room.Ended || !room.Duel.Match.Opening || room.Replace[s.Seat] != null) return true;
                room.Replace[s.Seat] = (m.replace ?? Array.Empty<int>()).Where(i => i >= 0 && i < 8).Distinct().ToArray();
                both = room.Replace[0] != null && room.Replace[1] != null;
            }
            if (both) await ResolveOpening(room);
            return true;
        }

        private async Task ResolveOpening(Room room)
        {
            await room.Order.WaitAsync();
            try { await ResolveOpeningOrdered(room); }
            finally { room.Order.Release(); }
        }

        private async Task ResolveOpeningOrdered(Room room)
        {
            NetMsg msg;
            lock (room.Gate)
            {
                if (!room.Duel.Match.Opening) return;
                var r0 = room.Replace[0] ?? Array.Empty<int>();
                var r1 = room.Replace[1] ?? Array.Empty<int>();
                room.Duel.KeepOpening(0, r0);
                room.Duel.KeepOpening(1, r1);
                room.TurnStarted = DateTime.UtcNow;
                msg = new NetMsg { type = "opening", replace0 = r0, replace1 = r1 };
            }
            foreach (var p in room.Players) await Send(p, msg);
        }

        private async Task<bool> PlayMove(Session s, NetMsg m)
        {
            var room = s.Room;
            if (room == null) return true;
            await room.Order.WaitAsync();
            try { return await PlayMoveOrdered(s, room, m); }
            finally { room.Order.Release(); }
        }

        private async Task<bool> PlayMoveOrdered(Session s, Room room, NetMsg m)
        {
            var move = m.ToMove();
            bool accepted, over;
            int seq;
            lock (room.Gate)
            {
                if (room.Ended || move == null) { accepted = false; over = room.Ended; seq = 0; }
                else
                {
                    accepted = room.Duel.Submit(s.Seat, move);
                    seq = accepted ? ++room.Seq : 0;
                    over = room.Duel.Finished;
                    if (accepted) room.TurnStarted = DateTime.UtcNow;
                }
            }
            if (!accepted) { await Send(s, Error("illegal move")); return true; }
            var relay = NetMsg.FromMove("move", s.Seat, move);
            relay.seq = seq;
            foreach (var p in room.Players) await Send(p, relay);
            if (over) await Finish(room);
            return true;
        }

        private async Task Finish(Room room)
        {
            lock (room.Gate)
            {
                if (room.Ended) return;
                room.Ended = true;
            }
            int winner = room.Duel.Match.Winner;
            lock (roomsGate) rooms.Remove(room);
            Interlocked.Increment(ref Completed);
            foreach (var p in room.Players)
            {
                await Send(p, new NetMsg { type = "result", winner = winner });
                p.Room = null;
            }
        }

        // ------------------------------------------------------------------ turn clock

        /// <summary>Passes for a player who runs out of time, and gives up an opening-hand choice nobody made.</summary>
        private async Task ClockLoop(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                await Task.Delay(1000);
                Room[] snapshot;
                lock (roomsGate) snapshot = rooms.ToArray();
                foreach (var room in snapshot)
                {
                    double idle = (DateTime.UtcNow - room.TurnStarted).TotalSeconds;
                    bool opening;
                    int turn;
                    lock (room.Gate) { if (room.Ended) continue; opening = room.Duel.Match.Opening; turn = room.Duel.Match.Turn; }
                    if (opening && idle > OpeningSeconds) await ResolveOpening(room);
                    else if (!opening && idle > TurnSeconds)
                    {
                        var seat = room.Players[turn];
                        if (seat != null) await PlayMove(seat, NetMsg.FromMove("move", turn, new Move(ActionKind.Pass)));
                    }
                }
            }
        }
    }
}
