using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Wolfsun
{
    public sealed partial class Game
    {
        private readonly RectTransform[] drawPiles = new RectTransform[2];
        private readonly List<RectTransform> enemyHandPoints = new List<RectTransform>();
        private string CardBackArt => string.IsNullOrEmpty(profile.cardBack) ? Foundry + "CardBack" : profile.cardBack;

        private void DrawPiles()
        {
            DrawPile(1, 1700, 60, 56, 80);
            DrawPile(0, 1700, 560, 56, 80);
        }

        private void DrawPile(int side, int x, int y, int w, int h)
        {
            var pilot = match.Players[side];
            int count = pilot.Pile.Count;
            var pile = Box(Hud, "Draw pile " + side, x, y, w, h);
            drawPiles[side] = pile;
            if (count > 0)
            {
                Pic(pile, CardBackArt, 4, 4, w, h, new Color(1, 1, 1, .7f));
                Pic(pile, CardBackArt, 0, 0, w, h);
            }
            else ColorBox(pile, "Empty", 0, 0, w, h, new Color(0, 0, 0, .35f));
            Label(Hud, count + (count == 1 ? " card" : " cards"), x - 40, y + h + 4, w + 88, 32, 22, Muted, false, TextAnchor.MiddleCenter, false, true);
            if (pilot.Fatigue > 0) Label(Hud, "Fatigue " + pilot.Fatigue, x - 32, y + h + 28, 140, 26, 18, EnemyCopper, false, TextAnchor.MiddleCenter);
        }

        private static CanvasGroup HideUntilLanding(RectTransform destination)
        {
            if (!destination) return null;
            var group = Ensure<CanvasGroup>(destination.gameObject);
            group.alpha = 0;
            return group;
        }

        private IEnumerator CardFlight(RectTransform layer, string id, Vector2 from, Vector2 to,
            float duration, float delay, float startScale, float endScale, bool reveal, bool dealSound,
            CanvasGroup destination = null, bool fadeOut = false, bool turnOver = false)
        {
            yield break;
        }
    }
}
