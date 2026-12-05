using System;
using System.Collections.Generic;
using UnityEngine;
using Wolfsun.Net;
using QueueMode = Wolfsun.Net.QueueMode;

namespace Wolfsun
{
    /// <summary>
    /// Online play against other people through a match server. The game keeps a deterministic replica of the match: the
    /// server decides the seed, seats and move order, the client sends only its own choices, and every move the server
    /// relays (including the player's own) is applied through the normal animated path. If no server is configured or it
    /// cannot be reached, the queue falls back to a computer rival and says so.
    /// </summary>
    public sealed partial class Game
    {
        /// <summary>Address of the match server as host:port. Leave empty to play against computer rivals only.</summary>
        private const string OnlineServerDefault = "";

        private OnlineClient net;
        private bool online, onlineStarting, onlineQueued, onlineAwaiting, onlineKept, onlineResultPending, onlineLost;
        private int onlineWinner;
        private Vector2? onlineDragOrigin;
        private string onlineOpponent = "", queueNotice = "";
        private float onlineConnectStarted;
        private QueueMode onlineMode;
        private readonly Queue<NetMsg> onlineMoves = new Queue<NetMsg>();

        private void SetQueueNotice(string text)
        {
            if (queueNotice == text) return;
            queueNotice = text;
            if (page == Page.Play && queueSearching) Render();
        }

        private bool OnlineSearching => net != null && !online && queueSearching;

        private string OnlineServer => PlayerPrefs.GetString("wolfsun.server", OnlineServerDefault).Trim();

        private static void InitOnlineJson()
        {
            OnlineClient.Serialize = message => JsonUtility.ToJson(message);
            OnlineClient.Deserialize = line => JsonUtility.FromJson<NetMsg>(line);
        }

        private string OnlinePlayerId()
        {
            string id = PlayerPrefs.GetString("wolfsun.playerId", "");
            if (string.IsNullOrEmpty(id)) { id = Guid.NewGuid().ToString("N"); PlayerPrefs.SetString("wolfsun.playerId", id); }
            return id;
        }

        private bool ParseServer(out string host, out int port)
        {
            host = ""; port = 7777;
            string address = OnlineServer;
            if (string.IsNullOrEmpty(address)) return false;
            int colon = address.LastIndexOf(':');
            if (colon > 0 && int.TryParse(address.Substring(colon + 1), out int parsed)) { host = address.Substring(0, colon); port = parsed; }
            else host = address;
            return host.Length > 0;
        }

        /// <summary>Starts searching on the match server. Returns false when none is configured, so the caller plays offline.</summary>
        private bool BeginOnlineQueue(QueueMode mode)
        {
            if (!ParseServer(out string host, out int port)) return false;
            InitOnlineJson();
            DisposeNet();
            net = new OnlineClient();
            net.Connect(host, port, OnlinePlayerId(), PlayerPrefs.GetString("wolfsun.playerName", "Wanderer"));
            onlineMode = mode;
            onlineQueued = false;
            onlineConnectStarted = Time.unscaledTime;
            queueNotice = "Connecting to the match server";
            return true;
        }

        /// <summary>Cancels a search that is still waiting on the server.</summary>
        private void AbortOnlineQueue()
        {
            if (net == null || online) return;
            if (onlineQueued) net.Send(NetMsg.Of("cancel"));
            DisposeNet();
            queueNotice = "";
        }

        private void DisposeNet()
        {
            if (net != null) { net.Dispose(); net = null; }
            onlineQueued = false;
        }

        /// <summary>Leaves online play and restores the single-player seat.</summary>
        private void LeaveOnline()
        {
            DisposeNet();
            online = false; onlineAwaiting = false; onlineKept = false; onlineResultPending = false; onlineLost = false;
            onlineMoves.Clear();
            mySeat = 0;
        }

        /// <summary>The server could not be used: say so plainly and fall back to a computer rival.</summary>
        private void OnlineFallback(string reason)
        {
            DisposeNet();
            SetQueueNotice(reason + " Playing a computer rival instead.");
            matchmaker.Enqueue(LocalTicket(onlineMode));
            StartCoroutine(QueuePump());
            if (page == Page.Play) Render();
        }

        /// <summary>Runs every frame: feeds the connection into the queue, opening and move handling.</summary>
        private void PollOnline()
        {
            if (net == null) return;
            if (!online)
            {
                if (!queueSearching) return;
                if (net.State == OnlineClient.LinkState.Failed || net.State == OnlineClient.LinkState.Closed) { OnlineFallback("The match server could not be reached."); return; }
                if (net.State == OnlineClient.LinkState.Connected && !onlineQueued)
                {
                    var queue = NetMsg.Of("queue");
                    queue.mode = onlineMode.ToString();
                    queue.mmr = onlineMode == QueueMode.Ranked ? profile.rankedMmr : profile.casualMmr;
                    queue.rd = onlineMode == QueueMode.Ranked ? profile.rankedRd : profile.casualRd;
                    queue.hero0 = profile.hero;
                    queue.deck = profile.deck;
                    net.Send(queue);
                    onlineQueued = true;
                    SetQueueNotice("Searching for an opponent");
                }
            }
            NetMsg msg;
            while (net != null && (msg = net.Poll()) != null)
            {
                switch (msg.type)
                {
                    case "queued":
                        SetQueueNotice("Searching for an opponent" + (msg.queued > 1 ? " · " + msg.queued + " in line" : ""));
                        break;
                    case "matched":
                        if (!online && queueSearching) StartOnlineMatch(msg);
                        break;
                    case "opening":
                        if (online && match != null && match.Opening)
                        {
                            match.ChooseOpeningHand(0, msg.replace0 ?? Array.Empty<int>());
                            match.ChooseOpeningHand(1, msg.replace1 ?? Array.Empty<int>());
                            onlineKept = false;
                            Render();
                            ShowPhaseBanner(CardAnimationLayer(), "Round 1", match.Turn == Me ? "You move first" : "The enemy moves first", Brass, 1.0f);
                            announcedRound = match.Round;
                            Schedule();
                        }
                        break;
                    case "move":
                        if (online) onlineMoves.Enqueue(msg);
                        break;
                    case "result":
                        if (online) { onlineWinner = msg.winner; onlineResultPending = true; }
                        break;
                    case "opponentLeft":
                        if (online) status = onlineOpponent + " left the match.";
                        break;
                    case "error":
                        if (online) { onlineAwaiting = false; status = msg.reason; Render(); }
                        else if (queueSearching) OnlineFallback("The match server refused the request (" + msg.reason + ").");
                        break;
                }
            }
            if (online) PumpOnlineMoves();
        }

        /// <summary>Applies relayed moves one at a time, after the previous move has finished playing.</summary>
        private void PumpOnlineMoves()
        {
            if (match == null || page != Page.Battle) return;
            if (onlineMoves.Count > 0 && !presenting && !match.Opening && match.Winner < 0)
            {
                var msg = onlineMoves.Dequeue();
                var move = msg.ToMove();
                bool mine = msg.seat == Me;
                if (move != null && ResolveWithMotion(msg.seat, move, mine ? onlineDragOrigin : null))
                {
                    if (mine) { onlineAwaiting = false; onlineDragOrigin = null; }
                    Schedule();
                }
                else if (mine) onlineAwaiting = false;
                return;
            }
            if (onlineMoves.Count == 0 && !presenting && match.Winner < 0 && (onlineResultPending || onlineLost))
            {
                // The server ended the match (concession, timeout, disconnect): reflect its verdict in the replica.
                bool iWon = !onlineLost && onlineWinner == Me;
                match.Surrender(iWon ? Foe : Me);
                onlineResultPending = false;
                Render();
                Schedule();
                return;
            }
            if (!onlineLost && net != null && (net.State == OnlineClient.LinkState.Failed || net.State == OnlineClient.LinkState.Closed) && match.Winner < 0 && !onlineResultPending)
            {
                onlineLost = true;
                status = "Connection to the server was lost.";
            }
        }

        private void StartOnlineMatch(NetMsg m)
        {
            StopAllCoroutines();
            ResetMatchState();
            onlineStarting = true;
            queueSearching = false;
            queueNotice = "";
            returnPage = Page.Play;
            tutorialMatch = false;
            duel = true;
            activeEncounterId = "";
            online = true;
            mySeat = Mathf.Clamp(m.seat, 0, 1);
            onlineAwaiting = false; onlineKept = false; onlineResultPending = false; onlineLost = false;
            onlineMoves.Clear();
            onlineOpponent = string.IsNullOrEmpty(m.opponentName) ? "Opponent" : m.opponentName;
            match = new Match(m.deck0, m.deck1, m.hero0, m.hero1, m.prophecy0, m.prophecy1, m.seed, 24);
            PlayerPrefs.SetInt("dawnwager.rated", 1);
            PlayerPrefs.SetInt("dawnwager.lastMode", (int)onlineMode);
            PlayerPrefs.SetFloat("dawnwager.lastOppMmr", (float)m.opponentMmr);
            PlayerPrefs.SetFloat("dawnwager.lastOppRd", (float)m.opponentRd);
            Sound("match-found");
            Go(Page.Battle);
            onlineStarting = false;
            status = "vs " + onlineOpponent;
            DealOpeningHand();
            StartCoroutine(PreloadVfx());
        }

        /// <summary>Sends the player's mulligan choice and waits for the opponent's.</summary>
        private void SendOnlineKeep(List<int> replace)
        {
            var keep = NetMsg.Of("keep");
            keep.replace = replace.ToArray();
            net?.Send(keep);
            onlineKept = true;
            Render();
        }

        /// <summary>Sends one move for the server to validate and relay back.</summary>
        private void SendOnlineMove(Move move, Vector2? dragOrigin)
        {
            if (net == null || onlineAwaiting || match.Turn != Me || onlineMoves.Count > 0) return;
            onlineAwaiting = true;
            onlineDragOrigin = dragOrigin;
            net.Send(NetMsg.FromMove("move", Me, move));
        }

        private void OnlineConcede()
        {
            net?.Send(NetMsg.Of("concede"));
        }
    }
}
