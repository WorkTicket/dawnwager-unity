using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Wolfsun
{
    /// <summary>Hover preview: a large copy of a card with full rules and keyword help, drawn above the screen.</summary>
    public sealed partial class Game
    {
        private RectTransform previewCard;
        private RectTransform previewSource;

        private RectTransform hoverRing;
        private Coroutine previewDelay;

        private void ClearCardPreview()
        {
            if (previewDelay != null) { StopCoroutine(previewDelay); previewDelay = null; }
            if (hoverRing) Destroy(hoverRing.gameObject);
            hoverRing = null;
            if (previewCard) Destroy(previewCard.gameObject);
            previewCard = null;
            previewSource = null;
        }

        private Vector2 RootCenter(RectTransform rect)
        {
            if (rect == null || root == null) return new Vector2(960, 540);
            Vector3 local = root.InverseTransformPoint(rect.TransformPoint(rect.rect.center));
            return new Vector2(local.x, -local.y);
        }

        /// <summary>Shows or hides the preview as the pointer moves on and off the source. Right-click also pins it open as Inspect.</summary>
        private void BindPreview(RectTransform source, string id, Piece piece, bool grid = false)
        {
            var relay = Ensure<PointerRelay>(source.gameObject);
            var prior = relay.Enter;
            relay.Enter = () =>
            {
                if (prior != null) prior();
                if (settings || showRules || inspected != null || dragLayer != null) return;
                ClearCardPreview();
                previewSource = source;
                // A short dwell first, so sweeping the pointer across the board never flashes big cards at you.
                previewDelay = StartCoroutine(DelayedPreview(source, id, piece));
            };
            relay.Exit = () => { if (previewSource == source) ClearCardPreview(); };
            relay.RightClick = _ => { ClearCardPreview(); inspected = id; inspectBack = true; Render(); };
        }

        private System.Collections.IEnumerator DelayedPreview(RectTransform source, string id, Piece piece)
        {
            yield return new WaitForSecondsRealtime(.8f);
            previewDelay = null;
            if (!source || previewSource != source) yield break;
            ShowCardPreview(source, id, piece);
        }

        /// <summary>A thin gold frame on whatever the pointer is over, so it is always clear which card the preview describes.</summary>
        private void ShowHoverRing(RectTransform source)
        {
            if (!source || root == null) return;
            var at = RootCenter(source);
            float w = source.rect.width * source.lossyScale.x / Mathf.Max(.0001f, root.lossyScale.x) + 8f;
            float h = source.rect.height * source.lossyScale.y / Mathf.Max(.0001f, root.lossyScale.y) + 8f;
            hoverRing = Box(root, "Hover ring", at.x - w / 2f, at.y - h / 2f, w, h);
            MountCanvas(hoverRing, SortPreview, false);
            var c = new Color(1f, .86f, .45f, .95f);
            ColorBox(hoverRing, "t", 0, 0, w, 3, c, false);
            ColorBox(hoverRing, "b", 0, h - 3, w, 3, c, false);
            ColorBox(hoverRing, "l", 0, 0, 3, h, c, false);
            ColorBox(hoverRing, "r", w - 3, 0, 3, h, c, false);
        }

        private System.Collections.IEnumerator FadeIn(CanvasGroup group, float seconds)
        {
            for (float t = 0; t < seconds && group; t += Time.unscaledDeltaTime) { group.alpha = t / seconds; yield return null; }
            if (group) group.alpha = 1f;
        }

        private void ShowCardPreview(RectTransform source, string id, Piece piece)
        {
            if (settings || showRules || inspected != null || dragLayer != null) return;
            if (previewCard) { Destroy(previewCard.gameObject); previewCard = null; }
            Card card;
            try { card = Catalog.Get(id); } catch (System.InvalidOperationException) { return; }
            const int w = 352, h = 499;
            var at = RootCenter(source);
            bool right = at.x < 960;
            float px = right ? at.x + source.rect.width * .5f + 24 : at.x - source.rect.width * .5f - 24 - w;
            // Keep room for the keyword panel on the open side of the card.
            px = right ? Mathf.Clamp(px, 16, 1904 - w - 310) : Mathf.Clamp(px, 330, 1904 - w);
            float py = Mathf.Clamp(at.y - h * .5f, 16, 1080 - h - 16);
            var layer = Box(root, "Card preview", px, py, w + 20, h);
            MountCanvas(layer, SortPreview, true);
            previewCard = layer;
            previewSource = source;
            var fade = Ensure<CanvasGroup>(layer.gameObject);
            fade.blocksRaycasts = false;
            fade.alpha = reduceMotion ? 1f : 0f;
            if (!reduceMotion) StartCoroutine(FadeIn(fade, .12f));
            PaperCard(card, 0, 0, w, h, piece != null ? card.Cost : card.Cost, false, layer, true, piece);
            var terms = RulesText.Terms(card).Take(3).ToArray();
            if (terms.Length > 0)
            {
                float th = 28 + terms.Length * 64;
                float tx = at.x < 960 ? w + 14 : -304;
                var tip = Box(layer, "Terms", tx, 0, 290, th);
                ChromePanel(tip, "plate", 0, 0, 290, th, "Panel");
                for (int i = 0; i < terms.Length; i++)
                {
                    SafeText(tip, terms[i].Key, 16, 12 + i * 64, 258, 22, 19, Gold, true, TextAnchor.MiddleLeft, 12);
                    SafeText(tip, terms[i].Value, 16, 33 + i * 64, 258, 42, 15, White, false, TextAnchor.UpperLeft, 10);
                }
            }
        }
    }
}
