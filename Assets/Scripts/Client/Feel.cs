#pragma warning disable CS0414
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Wolfsun
{
    /// <summary>Sound cues, pulsing highlights and the round/turn banners.</summary>
    public sealed partial class Game
    {
        private float lastUiSound = -1f;
        private string lastUiKind = "";
        private int announcedRound = -1, announcedTurn = -1;
        private AudioSource menuAmbience;

        /// <summary>Maps a UI intent to an audio cue and plays it, with a little rate limiting so hover never machine-guns.</summary>
        private void UiSound(string kind)
        {
            if (string.IsNullOrEmpty(kind) || sfx == null) return;
            string cue;
            switch (kind)
            {
                case "click": cue = "ui-click"; break;
                case "hover": cue = "ui-hover"; break;
                case "open": cue = "ui-open"; break;
                case "close": cue = "ui-close"; break;
                case "deny": cue = "ui-deny"; break;
                case "tab": cue = "ui-tab"; break;
                default: cue = kind; break;
            }
            if (cue == "ui-hover" && Time.unscaledTime - lastUiSound < .06f) return;
            if (cue == lastUiKind && Time.unscaledTime - lastUiSound < .03f) return;
            lastUiSound = Time.unscaledTime;
            lastUiKind = cue;
            var clip = Clip(cue);
            if (clip)
            {
                sfx.PlayOneShot(clip, cue == "ui-hover" ? .35f : .6f);
                // Prophecy and boss stingers are played through this path. Duck with the same cue list SoundVaried uses.
                if (DuckCues.Contains(cue)) DuckMusic(Mathf.Min(1.8f, clip.length * .8f + .3f), .55f);
            }
        }

        private void PolishButton(RectTransform box, Button button, bool enabled, bool primary, bool pulse)
        {
            if (button == null) return;
            button.interactable = enabled;
            HoverCue(box, () => enabled);
            if (pulse && enabled) PulseEndTurn(box, true);
        }

        /// <summary>Gently breathes the alpha of a graphic on the given rect (static when reduce-motion is on).</summary>
        private void PulseEndTurn(RectTransform box, bool active)
        {
            if (box == null || !active) return;
            var graphic = box.GetComponent<Graphic>();
            if (graphic == null || reduceMotion) return;
            StartCoroutine(Pulse(graphic));
        }

        /// <summary>Slow idle breathing for hero portraits.</summary>
        private IEnumerator Breathe(RectTransform rect, int seed = -1)
        {
            float phase = seed >= 0 ? (seed & 0xFFFF) / 65535f * 6f : Random.value * 6f; // seeded per piece so a redraw never makes the board twitch
            // Scale around the centre: move the pivot without moving the rect.
            var half = rect.sizeDelta * .5f;
            rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition += new Vector2(half.x, -half.y);
            while (rect != null)
            {
                float t = (Mathf.Sin(Time.unscaledTime * 1.5f + phase) + 1f) * .5f;
                rect.localScale = Vector3.one * (1f + t * .018f);
                yield return null;
            }
        }

        private IEnumerator Pulse(Graphic graphic)
        {
            while (graphic != null)
            {
                float t = (Mathf.Sin(Time.unscaledTime * 3.2f) + 1f) * .5f;
                var c = graphic.color;
                // Only glow overlays pulse; opaque faces keep their alpha.
                if (graphic.gameObject.name == "glow") { c.a = .25f + t * .75f; graphic.color = c; }
                yield return null;
            }
        }

        private void ShowPhaseBanner(RectTransform layer, string title, string subtitle, Color accent, float hold = .78f)
        {
            layer = PopupLayer();
            if (layer == null) return;
            StartCoroutine(PhaseBanner(layer, title, subtitle, accent, hold));
        }

        private IEnumerator PhaseBanner(RectTransform layer, string title, string subtitle, Color accent, float hold)
        {
            // A compact carved plaque (not a full-width band) so it never blankets the board.
            // One line, docked in the empty strip at the top of the table so it never covers units, lanes or heroes.
            bool sub = false;
            if (!string.IsNullOrEmpty(subtitle)) title = title + "  ·  " + subtitle;
            float pw = 700f, ph = 72f;
            var group = Box(layer, "Phase banner", 960f - pw / 2f, 16f, pw, ph);
            var canvasGroup = group.gameObject.AddComponent<CanvasGroup>();
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
            canvasGroup.alpha = 0;
            ChromePanel(group, "Plaque", 0, 0, pw, ph, "Panel");
            ColorBox(group, "rule-top", 40, 8, pw - 80, 2, new Color(accent.r, accent.g, accent.b, .85f));
            ColorBox(group, "rule-bottom", 40, ph - 10, pw - 80, 2, new Color(accent.r, accent.g, accent.b, .85f));
            foreach (float dx in new[] { 22f, pw - 22f })
            {
                var gem = ColorBox(group, "Gem", dx, ph / 2f, 16, 16, accent);
                gem.pivot = new Vector2(.5f, .5f);
                gem.localRotation = Quaternion.Euler(0, 0, 45);
            }
            OutlinedText(group, title, 40, 8, pw - 80, 56, 36, accent, true, TextAnchor.MiddleCenter, 20);
            if (sub)
                SafeText(group, subtitle, 40, 74, pw - 80, 30, 21, White, false, TextAnchor.MiddleCenter, 15);
            float fade = reduceMotion ? 0.001f : .18f;
            // The band slides open from the centre (scaleX 0 to 1 over 160 ms) and the title pops past full size and settles.
            group.pivot = new Vector2(.5f, .5f);
            group.anchoredPosition += new Vector2(pw / 2f, -ph / 2f);
            for (float t = 0; t < fade && group; t += Time.unscaledDeltaTime)
            {
                float k = t / fade;
                canvasGroup.alpha = k;
                if (!reduceMotion)
                    group.localScale = new Vector3(EaseOut(Mathf.Clamp01(t / .16f)), 1f + .3f * (1f - k) * (1f - k), 1f);
                yield return null;
            }
            if (!group) yield break;
            group.localScale = Vector3.one;
            canvasGroup.alpha = 1;
            yield return new WaitForSecondsRealtime(hold);
            for (float t = 0; t < fade && group; t += Time.unscaledDeltaTime)
            {
                canvasGroup.alpha = 1 - t / fade;
                yield return null;
            }
            if (group) Destroy(group.gameObject);
        }

        /// <summary>Announces a new round and whose turn it is after a move resolved.</summary>
        private void QueuePhaseFeedback(RectTransform layer, int oldRound, int oldTurn, Move move)
        {
            if (match == null || layer == null) return;
            if (match.Round != oldRound && match.Round > 0 && match.Round != announcedRound)
            {
                announcedRound = match.Round;
                string sub = match.Contested >= 0 ? Lane(match.Contested) + " lane is contested" : "No lane contested yet";
                ShowPhaseBanner(layer, "Round " + match.Round, sub, Brass, .9f);
                UiSound("round-start");
            }
            else if (match.Turn != oldTurn && match.Winner < 0 && !match.Opening)
                StartCoroutine(TurnBanner(layer, match.Turn == Me));
        }

        /// <summary>Announces whose turn it is once the move that ended the last one has finished playing.</summary>
        private IEnumerator TurnBanner(RectTransform layer, bool mine)
        {
            for (float t = 0; t < 4f && presenting; t += Time.unscaledDeltaTime) yield return null;
            yield return null;
            if (!layer || page != Page.Battle || match == null || match.Winner >= 0 || match.Turn != (mine ? Me : Foe)) yield break;
            UiSound(mine ? "your-turn" : "enemy-turn");
            if (reduceMotion) yield break;
            ShowPhaseBanner(layer, mine ? "Your turn" : "Enemy turn", "", mine ? Gold : EnemyCopper, mine ? .45f : .35f);
        }

        private void ResetPhaseAnnouncements()
        {
            announcedRound = -1;
            announcedTurn = -1;
        }

        private void TryMenuAmbience()
        {
            if (menuAmbience == null)
            {
                menuAmbience = gameObject.AddComponent<AudioSource>();
                menuAmbience.loop = true;
                menuAmbience.spatialBlend = 0;
            }
            var clip = Clip("ambience-menu");
            if (clip == null) return;
            menuAmbience.clip = clip;
            menuAmbience.volume = .22f * (score != null ? Mathf.Clamp01(score.volume * 1.6f) : 1f);
            if (!menuAmbience.isPlaying) menuAmbience.Play();
        }
    }
}
