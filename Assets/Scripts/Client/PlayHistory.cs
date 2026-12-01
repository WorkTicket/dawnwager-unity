using System.Collections.Generic;
using UnityEngine;

namespace Wolfsun
{
    /// <summary>
    /// A short "recent plays" list on the right of the table so neither player has to remember what just happened:
    /// who played which card, newest first. Hover shows the card, right-click inspects it.
    /// </summary>
    public sealed partial class Game
    {
        private readonly List<(int side, string id, int round)> playHistory = new List<(int, string, int)>();
        private const int HistoryRows = 6;
        private readonly int[] matchPlays = new int[2], matchAttacks = new int[2];

        private void RecordPlay(int side, Card card)
        {
            matchPlays[side]++;
            playHistory.Insert(0, (side, card.Id, match != null ? match.Round : 0));
            if (playHistory.Count > HistoryRows) playHistory.RemoveRange(HistoryRows, playHistory.Count - HistoryRows);
        }

        private void DrawPlayHistory()
        {
            if (match == null || match.Opening || playHistory.Count == 0) return;
            // Below the opponent pile caption (card at y=60, label ends near y=182).
            const float x = 1672, y = 236;
            OutlinedText(Hud, "RECENT PLAYS", x, y - 36, 230, 30, 18, Muted, true, TextAnchor.MiddleLeft, 18);
            for (int i = 0; i < playHistory.Count; i++)
            {
                var entry = playHistory[i];
                Card card;
                try { card = Catalog.Get(entry.id); } catch (System.InvalidOperationException) { continue; }
                Color side = entry.side == Me ? AllySage : EnemyCopper;
                float fade = Mathf.Lerp(1f, .55f, i / (float)HistoryRows);
                var row = ColorBox(Hud, "Play " + i, x, y + i * 40, 230, 36, new Color(.05f, .07f, .1f, .72f * fade), true);
                ColorBox(row, "Side", 0, 0, 5, 36, side);
                SafeText(row, card.Name, 14, 0, 160, 36, 18, new Color(1f, 1f, 1f, fade), i == 0, TextAnchor.MiddleLeft, 14);
                SafeText(row, "R" + entry.round, 174, 0, 52, 36, 18, Muted, false, TextAnchor.MiddleRight, 14);
                string id = entry.id;
                Click(row, () => { inspected = id; inspectBack = true; UiSound("open"); Render(); }, true).transition = UnityEngine.UI.Selectable.Transition.None;
                BindPreview(row, id, null);
            }
        }
    }
}
