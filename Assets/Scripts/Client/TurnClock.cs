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
        private Image[] clockEdges;
        private int lastTickSecond = -1;
        private float nextFuseSpark;
        private bool fuseRunning;
        private readonly System.Collections.Generic.List<Spark> fuseSparks = new System.Collections.Generic.List<Spark>();

        private System.Collections.IEnumerator RunFuse()
        {
            fuseRunning = true;
            yield return RunSparks(fuseSparks, 0f);
            fuseSparks.Clear();
            fuseRunning = false;
        }

        private Image ClockEdge(float x, float y, float w, float h, bool horizontal, bool reverse)
        {
            var box = ColorBox(Hud, "Clock edge", x, y, w, h, new Color(.9f, .1f, .08f, 0f));
            var image = box.GetComponent<Image>();
            image.raycastTarget = false;
            return image;
        }

        private RectTransform clockFill;
        private Image clockFillImage;

        private bool TimerApplies => turnTimerOn && (profile.tutorialDone || profile.skipTutorialOffer) && !online && !tutorialMatch && match != null && !match.Opening && page == Page.Battle;

        /// <summary>Draws the bar under the turn button. Called from the battle layout.</summary>
        private void DrawTurnClock()
        {
            clockText = null; clockFill = null; clockFillImage = null; clockEdges = null;
            if (!canAct || !TimerApplies) return;
            ColorBox(Hud, "Clock track", 40, 644, TimerBarWidth, 12, new Color(1, 1, 1, .16f));
            clockFill = ColorBox(Hud, "Clock fill", 40, 644, TimerBarWidth, 12, Gold);
            // Soft red edges: four thin gradients that only show in the final seconds.
            clockEdges = new[] { ClockEdge(0, 0, 1920, 120, true, false), ClockEdge(0, 960, 1920, 120, true, true), ClockEdge(0, 0, 120, 1080, false, false), ClockEdge(1800, 0, 120, 1080, false, true) };
            clockFillImage = clockFill.GetComponent<Image>();
            clockText = SafeText(Hud, "", 250, 664, 90, 34, 22, White, true, TextAnchor.MiddleLeft, 16, true);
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
            // The last 20 seconds burn like a fuse: embers spit from the leading end of the bar.
            if (turnClock <= 20f && !reduceMotion && Time.unscaledTime >= nextFuseSpark)
            {
                nextFuseSpark = Time.unscaledTime + .06f;
                float frac = Mathf.Clamp01(turnClock / TurnSeconds);
                var layer = CardAnimationLayer();
                Emit(fuseSparks, layer, new Vector2(40f + TimerBarWidth * frac, -650f), new Vector2(Random.Range(-30f, 30f), Random.Range(30f, 90f)),
                    Random.Range(.3f, .6f), Random.Range(5f, 9f), 1f, new Color(1f, .75f, .35f, .95f), new Color(1f, .3f, .1f, 0f), -60f);
                if (!fuseRunning) StartCoroutine(RunFuse());
            }
            // Final ten seconds: a tick per second with rising pitch, a pulsing red edge and a punching numeral.
            if (turnClock <= 10f && secs != lastTickSecond)
            {
                lastTickSecond = secs;
                SoundVaried("ui-hover", 0f, (10 - secs) * .03f);
                clockText.transform.localScale = Vector3.one * 1.25f;
            }
            else if (clockText.transform.localScale.x > 1f)
                clockText.transform.localScale = Vector3.one * Mathf.Max(1f, clockText.transform.localScale.x - Time.unscaledDeltaTime * 1.2f);
            float danger = turnClock <= 10f ? (1f - turnClock / 10f) : 0f;
            float beat = .5f + .5f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f);
            if (clockEdges != null)
                foreach (var edge in clockEdges)
                    if (edge) edge.color = new Color(.9f, .1f, .08f, danger * (.04f + .08f * beat));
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
            lastTickSecond = -1;
            SoundVaried("pass-turn", 0f, -.12f);
            if (dragLayer) CancelDrag();
            CancelSelection(false);
            status = "Time ran out. Your turn was passed.";
            Command(new Move(ActionKind.Pass));
        }
    }
}
