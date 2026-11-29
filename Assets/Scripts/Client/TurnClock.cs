using UnityEngine;
using UnityEngine.UI;

namespace Wolfsun
{
    /// <summary>A per-turn countdown. It only runs while the player can act, pauses behind menus and card animations, and passes the turn at zero.</summary>
    public sealed partial class Game
    {
        private const float TurnSeconds = 75f;
        private const float TimerBarWidth = 200f;
        private bool turnTimerOn = true, clockActing;
        private float turnClock = TurnSeconds;
        private Text clockText;
        private RectTransform clockFill;
        private Image clockFillImage;

        private bool TimerApplies => turnTimerOn && !tutorialMatch && match != null && !match.Opening && page == Page.Battle;

        /// <summary>Draws the bar under the turn button. Called from the battle layout.</summary>
        private void DrawTurnClock()
        {
            clockText = null; clockFill = null; clockFillImage = null;
            if (!canAct || !TimerApplies) return;
            ColorBox(root, "Clock track", 40, 646, TimerBarWidth, 7, new Color(1, 1, 1, .16f));
            clockFill = ColorBox(root, "Clock fill", 40, 646, TimerBarWidth, 7, Gold);
            clockFillImage = clockFill.GetComponent<Image>();
            clockText = SafeText(root, "", 250, 664, 90, 34, 22, White, true, TextAnchor.MiddleLeft, 12);
            PaintClock();
        }

        private void PaintClock()
        {
            if (!clockText || !clockFill) return;
            int secs = Mathf.Max(0, Mathf.CeilToInt(turnClock));
            clockText.text = (secs / 60) + ":" + (secs % 60).ToString("00");
            clockFill.sizeDelta = new Vector2(TimerBarWidth * Mathf.Clamp01(turnClock / TurnSeconds), clockFill.sizeDelta.y);
            bool low = turnClock <= 15f;
            Color tone = low ? Color.Lerp(new Color(1f, .35f, .3f), Gold, .5f + .5f * Mathf.Sin(Time.unscaledTime * 8f)) : Gold;
            if (clockFillImage) clockFillImage.color = tone;
            clockText.color = low ? tone : White;
        }

        private void TickTurnClock()
        {
            bool acting = TimerApplies && canAct;
            if (acting && !clockActing) turnClock = TurnSeconds;
            clockActing = acting;
            if (!acting) return;
            if (settings || showRules || inspected != null || presenting || pendingPlay != null) return;
            turnClock -= Time.unscaledDeltaTime;
            PaintClock();
            if (turnClock > 0f) return;
            turnClock = TurnSeconds;
            clockActing = false;
            if (dragLayer) CancelDrag();
            CancelSelection(false);
            status = "Time ran out. Your turn was passed.";
            Command(new Move(ActionKind.Pass));
        }
    }
}
