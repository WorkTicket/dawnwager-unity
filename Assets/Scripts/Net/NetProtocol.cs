using System;

namespace Wolfsun.Net
{
    /// <summary>
    /// One wire message. The game and the server exchange these as one JSON object per line over TCP.
    /// A single flat class keeps Unity's JsonUtility and the server's serializer in agreement.
    ///
    /// Client to server: hello, queue, cancel, keep, move, concede.
    /// Server to client: welcome, queued, matched, opening, move, result, opponentLeft, error.
    /// </summary>
    [Serializable]
    public sealed class NetMsg
    {
        public const int ProtocolVersion = 1;

        public string type = "";
        public int protocol;
        public string playerId = "", name = "", mode = "", matchId = "", opponentName = "", reason = "";
        public string hero0 = "", hero1 = "", prophecy0 = "", prophecy1 = "", kind = "";
        public int seat, seed, seq, slot = -1, lane = -1, target, winner = -1, queued;
        public double mmr, rd, opponentMmr, opponentRd;
        public string[] deck = new string[0], deck0 = new string[0], deck1 = new string[0];
        public int[] replace = new int[0], replace0 = new int[0], replace1 = new int[0];

        public static NetMsg Of(string type) => new NetMsg { type = type };

        public Move ToMove()
        {
            if (!Enum.TryParse(kind, out ActionKind parsed) || !Enum.IsDefined(typeof(ActionKind), parsed)) return null;
            return new Move(parsed, slot, lane, target);
        }

        public static NetMsg FromMove(string type, int seat, Move move) => new NetMsg
        {
            type = type, seat = seat, kind = move.Kind.ToString(), slot = move.Slot, lane = move.Lane, target = move.Target
        };
    }
}
