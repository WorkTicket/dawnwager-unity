using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Wolfsun;
using Wolfsun.Net;

namespace DawnwagerServer
{
    /// <summary>
    /// Plays N full games through a real server on a local port with bot clients that each keep their own copy of the
    /// match. Passes only if every game finishes, the server rejects nothing a bot sent, and both copies agree at the end.
    /// </summary>
    public static class SelfTest
    {
        private static readonly JsonSerializerOptions Json = new JsonSerializerOptions { IncludeFields = true };
        private static readonly ConcurrentBag<string> Problems = new ConcurrentBag<string>();
        private static readonly ConcurrentDictionary<string, string[]> Finals = new ConcurrentDictionary<string, string[]>();

        public static int Run(int games)
        {
            var server = new GameServer { MaxConnectionsPerIp = 10000, MaxMessagesPerSecond = 100000 }; // every bot connects from localhost
            server.Start(0);
            int port = server.Port;
            var tasks = Enumerable.Range(0, games * 2).Select(i => Task.Run(() => Bot(port, i))).ToArray();
            bool finished = Task.WaitAll(tasks, TimeSpan.FromSeconds(25));
            int agreed = 0, compared = 0;
            foreach (var pair in Finals)
            {
                if (pair.Value[0] == null || pair.Value[1] == null) { Problems.Add("game " + pair.Key.Substring(0, 6) + " missing a final state"); continue; }
                compared++;
                if (pair.Value[0] == pair.Value[1]) agreed++;
                else Problems.Add("DESYNC in game " + pair.Key.Substring(0, 6) + "\n  seat0 " + pair.Value[0] + "\n  seat1 " + pair.Value[1]);
            }
            Console.WriteLine("games requested " + games + ", finished on server " + server.Completed + ", compared " + compared + ", identical " + agreed + ", all bots done " + finished);
            foreach (var p in Problems.Distinct().Take(10)) Console.WriteLine("PROBLEM: " + p);
            server.Stop();
            return finished && Problems.IsEmpty && agreed == games ? 0 : 1;
        }

        private static string Fingerprint(Match m) =>
            m.Round + "|" + m.Turn + "|" + m.Winner + "|" +
            string.Join(";", m.Players.Select(p => p.Hp + "," + p.Seals + "," + string.Join("", p.Hand) + "," + p.Pile.Count)) + "|" +
            string.Join(";", m.Board.OrderBy(u => u.Key).Select(u => u.Key + ":" + u.Side + ":" + u.Lane + ":" + u.Card.Id + ":" + u.Hp + ":" + u.Attack));

        private static async Task Bot(int port, int index)
        {
            var rng = new Random(index * 7919 + 13);
            using var tcp = new TcpClient();
            await tcp.ConnectAsync("127.0.0.1", port);
            var stream = tcp.GetStream();
            var writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };
            var reader = new StreamReader(stream, Encoding.UTF8);
            async Task Say(NetMsg msg) => await writer.WriteLineAsync(JsonSerializer.Serialize(msg, Json));
            await Say(new NetMsg { type = "hello", protocol = NetMsg.ProtocolVersion, playerId = "bot" + index, name = "Bot " + index });
            await Say(new NetMsg { type = "queue", mode = "Casual", mmr = 1500, rd = 200, hero0 = Hero.All[index % 5].Id, deck = Campaign.Starter });

            Match replica = null;
            string matchId = null;
            int seat = -1;
            bool awaiting = false;
            int moves = 0;

            async Task Act()
            {
                if (replica == null || awaiting || replica.Opening || replica.Winner >= 0 || replica.Turn != seat) return;
                var legal = replica.Legal(seat);
                if (legal.Count == 0) { Problems.Add("bot " + index + " has no legal move on its turn"); return; }
                var nonPass = legal.Where(x => x.Kind != ActionKind.Pass).ToList();
                var pick = nonPass.Count > 0 && rng.Next(10) < 8 ? nonPass[rng.Next(nonPass.Count)] : legal[rng.Next(legal.Count)];
                awaiting = true;
                await Say(NetMsg.FromMove("move", seat, pick));
            }

            while (true)
            {
                var line = await reader.ReadLineAsync();
                if (line == null) { Problems.Add("bot " + index + " lost its connection"); return; }
                var msg = JsonSerializer.Deserialize<NetMsg>(line, Json);
                switch (msg.type)
                {
                    case "matched":
                        seat = msg.seat; matchId = msg.matchId;
                        replica = new Match(msg.deck0, msg.deck1, msg.hero0, msg.hero1, msg.prophecy0, msg.prophecy1, msg.seed, 24);
                        Finals.TryAdd(matchId, new string[2]);
                        await Say(new NetMsg { type = "keep", replace = Enumerable.Range(0, 4).Where(_ => rng.Next(3) == 0).ToArray() });
                        break;
                    case "opening":
                        replica.ChooseOpeningHand(0, msg.replace0);
                        replica.ChooseOpeningHand(1, msg.replace1);
                        await Act();
                        break;
                    case "move":
                        if (!replica.Apply(msg.seat, msg.ToMove())) Problems.Add("bot " + index + " could not apply seq " + msg.seq + " " + msg.kind + " seat " + msg.seat + " slot " + msg.slot + " lane " + msg.lane + " target " + msg.target + " | replica turn " + replica.Turn + " winner " + replica.Winner + " opening " + replica.Opening + " legal " + replica.Legal(msg.seat).Any(x => x.Same(msg.ToMove())));
                        if (msg.seat == seat) awaiting = false;
                        moves++;
                        await Act();
                        break;
                    case "result":
                        Finals[matchId][seat] = Fingerprint(replica) + "|server-winner " + msg.winner;
                        return;
                    case "error":
                        Problems.Add("bot " + index + " got error: " + msg.reason);
                        return;
                }
            }
        }
    }
}
