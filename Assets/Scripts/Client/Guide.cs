using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Wolfsun
{
    public sealed partial class Game
    {
        /// <summary>
        /// One plain sentence at the top of the table that always says what to do right now.
        /// It reads only the engine's legal moves, so it can never disagree with the rules.
        /// </summary>
        private void DrawGuideLine(List<Move> legal)
        {
            // The tutorial coach panel covers this corner and says the same thing in more detail.
            if (match == null || match.Opening || match.Winner >= 0 || tutorialMatch) return;
            string head, sub;
            Color accent;
            if (match.Turn != Me)
            {
                head = "Enemy turn"; sub = "Watch their move. You act next."; accent = EnemyCopper;
            }
            else if (choosing)
            {
                accent = Gold;
                head = selected == ActionKind.Play ? "Pick a lane" :
                       selected == ActionKind.Power ? "Pick a target" : "Pick a target to attack";
                sub = "Click the glowing spot. Right-click cancels.";
            }
            else
            {
                accent = AllySage;
                bool play = legal.Any(m => m.Kind == ActionKind.Play);
                bool attack = legal.Any(m => m.Kind == ActionKind.Attack);
                bool power = legal.Any(m => m.Kind == ActionKind.Power);
                if (play) { head = "Your turn: play a card"; sub = "Click a card, then a lane. Win 6 Seals."; }
                else if (attack) { head = "Your turn: attack"; sub = "Click a unit, then an enemy or open lane."; }
                else if (power) { head = "Your turn: use your hero power"; sub = "Press Q, or end your turn."; }
                else { head = "Nothing left to play"; sub = "End your turn."; }
            }
            ColorBox(Hud, "Guide plate", 330, 14, 420, 62, new Color(.016f, .024f, .04f, .72f));
            ColorBox(Hud, "Guide accent", 330, 14, 4, 62, accent);
            OutlinedText(Hud, head, 346, 16, 400, 32, 26, accent, true, TextAnchor.MiddleLeft, 20);
            SafeText(Hud, sub, 346, 46, 400, 28, 18, Muted, false, TextAnchor.MiddleLeft, 15);
            // Key for the little glyphs on unit tiles, listing only the ones currently on the board.
            var units = match.Board.Where(p => p.Card.Kind != Kind.Site).ToList();
            var key = new List<string>();
            if (units.Any(p => p.Guard)) key.Add("◆ Guard");
            if (units.Any(p => p.Card.Rush && !p.Spent)) key.Add("➤ Rush");
            if (units.Any(p => p.Shield)) key.Add("✦ Shield");
            if (units.Any(p => p.Spent)) key.Add("z Spent");
            if (key.Count > 0)
                SafeText(Hud, string.Join("   ", key), 334, 80, 416, 26, 18, Quiet, false, TextAnchor.MiddleLeft, 15);
        }
    }
}
