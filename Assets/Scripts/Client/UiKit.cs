using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Wolfsun
{
    /// <summary>
    /// Shared chrome: sliced panels, buttons with per-state sprites, End Turn, masks, safe text.
    /// Slice borders follow DesignData/Sprite-Borders.json (stored here as Unity order: left, bottom, right, top).
    /// </summary>
    public sealed partial class Game
    {
        private static readonly Vector4 PanelBorder = new Vector4(24, 24, 24, 24);
        private static readonly Vector4 ButtonBorder = new Vector4(20, 20, 20, 20);
        private static readonly Vector4 ModalBorder = new Vector4(28, 28, 28, 28);
        private static readonly Vector4 EndTurnBorder = new Vector4(24, 16, 24, 16);
        private static readonly Vector4 RailBorder = new Vector4(24, 26, 24, 26);
        private static readonly Color SoftPlate = new Color32(14, 20, 30, 248);

        private readonly Dictionary<string, Sprite> tintedSprites = new Dictionary<string, Sprite>();
        private readonly Dictionary<string, Sprite> buttonFaces = new Dictionary<string, Sprite>();
        private Sprite circleSprite;

        private static Vector4 BorderFor(string art)
        {
            if (art.StartsWith("EndTurn", StringComparison.Ordinal)) return EndTurnBorder;
            if (art == "ModalFrame") return ModalBorder;
            if (art == "HistoryRail") return RailBorder;
            if (art.StartsWith("Primary", StringComparison.Ordinal) || art.StartsWith("Secondary", StringComparison.Ordinal)) return ButtonBorder;
            return PanelBorder;
        }

        /// <summary>A 9-sliced sprite from Art/Foundry, or null if the art is missing.</summary>
        private Sprite Slice(string art) => GeneratedSlice(art) ?? FoundrySprite(art, BorderFor(art));

        /// <summary>Like Picture, but a missing texture draws nothing instead of a white box.</summary>
        private Texture2D gradientTex;

        /// <summary>Vertical accent gradient used behind cut-out busts so transparent art never shows a black hole.</summary>
        private RawImage Backdrop(Transform parent, float x, float y, float w, float h, Color accent, bool raw = false)
        {
            if (gradientTex == null)
            {
                gradientTex = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                for (int i = 0; i < 64; i++)
                {
                    float t = i / 63f; // 0 = bottom
                    float v = Mathf.Lerp(.28f, 1f, Mathf.SmoothStep(0, 1, t));
                    gradientTex.SetPixel(0, i, new Color(v, v, v, 1));
                }
                gradientTex.Apply();
            }
            var rect = Box(parent, "backdrop", x, y, w, h);
            var view = rect.gameObject.AddComponent<RawImage>();
            view.texture = gradientTex;
            view.color = raw ? accent : Color.Lerp(accent, new Color(.12f, .16f, .24f, 1f), .45f);
            view.raycastTarget = false;
            return view;
        }

        private RawImage Pic(Transform parent, string name, float x, float y, float w, float h, Color? tint = null)
        {
            var view = Picture(parent, name, x, y, w, h, tint);
            if (view.texture == null) view.color = Color.clear;
            return view;
        }

        private RawImage CoverSafe(Transform parent, string name, float x, float y, float w, float h, Color tint)
        {
            var view = Cover(parent, name, x, y, w, h, tint);
            if (view.texture == null) view.color = Color.clear;
            return view;
        }

        private RawImage FitSafe(Transform parent, string name, float x, float y, float w, float h, Color? tint = null)
        {
            var view = Fit(parent, name, x, y, w, h);
            if (view.texture == null) { view.color = Color.clear; return view; }
            if (tint.HasValue) view.color = tint.Value;
            return view;
        }

        private RectTransform ChromePanel(Transform parent, string name, float x, float y, float w, float h,
            string art = "Panel", bool hit = false)
        {
            var rect = Box(parent != null ? parent : root, name, x, y, w, h);
            var sprite = Slice(art);
            var image = rect.gameObject.AddComponent<Image>();
            if (sprite != null) { image.sprite = sprite; image.type = Image.Type.Sliced; }
            else image.color = SoftPlate;
            image.raycastTarget = hit;
            return rect;
        }

        private RectTransform ChromeModal(Transform parent, string name, float x, float y, float w, float h) =>
            ChromePanel(parent, name, x, y, w, h, "ModalFrame", true);

        private void SlicePanel(Transform parent, string art, float x, float y, float w, float h, bool hit = false) =>
            ChromePanel(parent, art, x, y, w, h, art, hit);

        private Text SafeText(Transform parent, string words, float x, float y, float w, float h, int size, Color color,
            bool formal = false, TextAnchor anchor = TextAnchor.MiddleLeft, int minSize = 13, bool critical = false)
        {
            // minSize under 10 marks a scaled card face or a status glyph. Those boxes cannot hold an 18px face.
            bool micro = minSize < 10;
            if (!micro)
            {
                int floor = TextFloor(parent, critical);
                if (size < floor) size = floor;
                if (minSize < floor) minSize = floor;
                if (minSize > size) minSize = size;
                if (h > 0f && h < size + 8f) h = size + 8f;
            }
            var text = Label(parent, words, x, y, w, h, size, color, formal, anchor, true);
            // Best fit stays on only for scaled card faces. Everywhere else the max was capping the floor.
            text.resizeTextForBestFit = micro;
            text.resizeTextMinSize = micro ? Mathf.Min(minSize, size) : size;
            text.resizeTextMaxSize = size;
            text.fontSize = size;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }

        /// <summary>Text with a dark outline so numerals and names stay readable on busy art.</summary>
        private Text OutlinedText(Transform parent, string words, float x, float y, float w, float h, int size, Color color,
            bool formal = true, TextAnchor anchor = TextAnchor.MiddleCenter, int minSize = 12, bool critical = false)
        {
            var text = SafeText(parent, words, x, y, w, h, size, color, formal, anchor, minSize, critical);
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color32(8, 6, 4, 230);
            float d = Mathf.Max(1f, size * .06f);
            outline.effectDistance = new Vector2(d, -d);
            return text;
        }

        private void ChromeButton(string text, float x, float y, float w, float h, Action click,
            bool enabled = true, bool primary = false, Transform parent = null, bool pulse = false) =>
            TableButton(text, x, y, w, h, click, enabled, primary, parent, pulse);

        private RectTransform MaskedContent(Transform parent, string name, float x, float y, float w, float h)
        {
            var rect = Box(parent, name, x, y, w, h);
            rect.gameObject.AddComponent<RectMask2D>();
            return rect;
        }

        private Sprite CircleSprite()
        {
            if (circleSprite != null) return circleSprite;
            var tex = Texture(Foundry + "CircleMask");
            if (tex == null) return null;
            circleSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, .5f), 100f);
            return circleSprite;
        }

        private RectTransform CirclePortrait(Transform parent, string artPath, float x, float y, float size,
            string frameArt = null, Color? spentTint = null, bool cropToFace = true, Rect? artUv = null)
        {
            var holder = Box(parent, "portrait", x, y, size, size);
            bool framed = !string.IsNullOrEmpty(frameArt);
            // Every hero ring is scaled so its opening has the same diameter, whatever the artist's canvas margins were.
            float[] info = null;
            bool measured = framed && HeroFrameInfo.TryGetValue(frameArt, out info);
            float hole = size * .72f;
            float d = measured ? hole * 1.05f : framed ? size * .82f : size * .92f;
            float off = (size - d) / 2f;
            var disc = Box(holder, "disc", off, off, d, d);
            var maskImage = disc.gameObject.AddComponent<Image>();
            var sprite = CircleSprite();
            if (sprite != null) maskImage.sprite = sprite;
            maskImage.color = framed ? new Color(.05f, .07f, .1f, 1f) : Color.white;
            maskImage.raycastTarget = false;
            disc.gameObject.AddComponent<Mask>().showMaskGraphic = framed;
            if (framed)
            {
                // Busts have the face near the top: scale down and sit lower so the circle never clips it.
                Backdrop(disc, 0, 0, d, d, new Color(.31f, .45f, .62f, 1f), true);
                float s = cropToFace ? d * 1.22f : d;
                float top = cropToFace ? d * .03f : 0f;
                if (artUv.HasValue)
                    Pic(disc, artPath, 0, 0, d, d, spentTint).uvRect = artUv.Value;
                else CoverSafe(disc, artPath, (d - s) / 2f, top, s, s, spentTint ?? Color.white);
                if (measured)
                {
                    float k = hole / info[2];
                    float fw = info[3] * k;
                    Pic(holder, frameArt, size / 2f - info[0] * k, size / 2f - info[1] * k, fw, fw);
                }
                else Pic(holder, frameArt, 0, 0, size, size);
            }
            else CoverSafe(disc, artPath, 0, 0, d, d, spentTint ?? Color.white);
            return holder;
        }

        private Sprite ButtonFace(string name) => Slice(name);

        private void HoverCue(RectTransform rect, Func<bool> active = null, bool lift = true)
        {
            var relay = rect.gameObject.GetComponent<PointerRelay>();
            if (relay == null) relay = rect.gameObject.AddComponent<PointerRelay>();
            relay.Enter = () => { if (active == null || active()) UiSound("hover"); };
            if (lift) Hoverable(rect, 1.035f, active);
        }

        private readonly Dictionary<RectTransform, Coroutine> scaleTweens = new Dictionary<RectTransform, Coroutine>();

        /// <summary>Moves the pivot to the centre without moving the element, so it can scale around its middle.</summary>
        private static void CenterPivot(RectTransform rect)
        {
            if (!rect || (Mathf.Approximately(rect.pivot.x, .5f) && Mathf.Approximately(rect.pivot.y, .5f))) return;
            Vector2 p = rect.pivot;
            rect.anchoredPosition += new Vector2((.5f - p.x) * rect.rect.width, (.5f - p.y) * rect.rect.height);
            rect.pivot = new Vector2(.5f, .5f);
        }

        /// <summary>Eased grow on hover and settle on exit, around the element's centre.</summary>
        private void Hoverable(RectTransform rect, float scale, Func<bool> active = null)
        {
            if (!rect) return;
            CenterPivot(rect);
            var relay = Ensure<PointerRelay>(rect.gameObject);
            relay.HoverIn = () => { if (active == null || active()) TweenScale(rect, scale, .12f); };
            relay.HoverOut = () => TweenScale(rect, 1f, .14f);
        }

        private void TweenScale(RectTransform rect, float target, float duration)
        {
            if (!rect) return;
            if (scaleTweens.TryGetValue(rect, out var running) && running != null) StopCoroutine(running);
            if (reduceMotion) { rect.localScale = Vector3.one * target; return; }
            scaleTweens[rect] = StartCoroutine(TweenScaleRoutine(rect, target, duration));
        }

        private System.Collections.IEnumerator TweenScaleRoutine(RectTransform rect, float target, float duration)
        {
            float from = rect.localScale.x;
            for (float t = 0; t < duration && rect; t += Time.unscaledDeltaTime)
            {
                float k = t / duration;
                rect.localScale = Vector3.one * Mathf.Lerp(from, target, 1f - (1f - k) * (1f - k));
                yield return null;
            }
            if (rect) rect.localScale = Vector3.one * target;
            scaleTweens.Remove(rect);
        }

        private void TableButton(string text, float x, float y, float w, float h, Action click,
            bool enabled = true, bool primary = false, Transform parent = null, bool pulse = false, string icon = null)
        {
            string family = primary ? "Primary" : "Secondary";
            // Battle buttons belong on the HUD canvas. While a menu is being built, root is that menu's canvas.
            Transform host = parent != null ? parent : (drawingModal || !hudLayer ? root : hudLayer);
            var rect = Box(host, text, x, y, w, h);
            var image = rect.gameObject.AddComponent<Image>();
            image.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.interactable = enabled;
            var face = Slice(enabled ? family : family + "Disabled");
            if (face != null)
            {
                image.sprite = face;
                image.type = Image.Type.Sliced;
                button.transition = Selectable.Transition.SpriteSwap;
                button.spriteState = new SpriteState
                {
                    highlightedSprite = Slice(family + "Hover"),
                    selectedSprite = Slice(family + "Hover"),
                    pressedSprite = Slice(family + "Pressed"),
                    disabledSprite = Slice(family + "Disabled")
                };
            }
            else image.color = primary ? Brass : Slate;
            if (click != null)
                button.onClick.AddListener(() => { UiSound("click"); click(); });
            HoverCue(rect, () => enabled, !pulse);
            int size = Mathf.Clamp(Mathf.RoundToInt(h * .36f), BodyTextFloor, 30);
            bool critical = h >= 64f;
            if (critical) size = Mathf.Max(size, CriticalTextFloor);
            Color ink = enabled ? (primary ? InkOnGold : new Color32(241, 223, 174, 255)) : Quiet;
            float textLeft = 16f, textRight = 16f;
            if (!string.IsNullOrEmpty(icon) && Texture(icon) != null)
            {
                float iconSize = Mathf.Min(w < 100f ? 18f : 26f, h - 6f);
                Pic(rect, icon, 5, (h - iconSize) / 2f, iconSize, iconSize,
                    enabled ? Color.white : Quiet);
                textLeft = iconSize + 8f;
                textRight = 4f;
            }
            SafeText(rect, text, textLeft, 0, w - textLeft - textRight, h, size, ink,
                true, TextAnchor.MiddleCenter, 13, critical);
            if (pulse && enabled) PulseEndTurn(rect, true);
        }

        private void EndTurnButton(string text, float x, float y, float w, float h, Action click, bool enabled, bool pulse, Transform parent)
        {
            // The art is 3.2:1; keep that aspect so the lever and lantern silhouettes survive.
            h = Mathf.Min(h, w / 3.2f);
            var rect = Box(parent != null ? parent : root, "End turn", x, y, w, h);
            var image = rect.gameObject.AddComponent<Image>();
            image.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.interactable = enabled;
            var face = Slice(enabled ? "EndTurn" : "EndTurnDisabled");
            if (face != null)
            {
                image.sprite = face;
                image.type = Image.Type.Sliced;
                button.transition = Selectable.Transition.SpriteSwap;
                button.spriteState = new SpriteState
                {
                    highlightedSprite = Slice("EndTurnHover"),
                    selectedSprite = Slice("EndTurnHover"),
                    pressedSprite = Slice("EndTurnPressed"),
                    disabledSprite = Slice("EndTurnDisabled")
                };
            }
            else image.color = Slate;
            if (click != null)
                button.onClick.AddListener(() => { UiSound("click"); click(); });
            HoverCue(rect, () => enabled);
            if (enabled && pulse)
            {
                var glow = Box(rect, "glow", 0, 0, w, h);
                var glowImage = glow.gameObject.AddComponent<Image>();
                var glowSprite = Slice("EndTurnGlow");
                if (glowSprite != null) { glowImage.sprite = glowSprite; glowImage.type = Image.Type.Sliced; }
                else glowImage.color = Color.clear;
                glowImage.raycastTarget = false;
                PulseEndTurn(glow, true);
            }
            // Label box measured on the source art (512x160): x 108-436, y 53-134.
            float lx = w * (108f / 512f), ly = h * (53f / 160f), lw = w * (328f / 512f), lh = h * (81f / 160f);
            SafeText(rect, text, lx, ly, lw, lh, Mathf.Clamp(Mathf.RoundToInt(h * .3f), CriticalTextFloor, 26),
                enabled ? Gold : Quiet, true, TextAnchor.MiddleCenter, 12, true);
        }

        /// <summary>A clipped, wheel- and drag-scrollable area. Returns the content rect to add children to.</summary>
        private RectTransform ScrollPanel(Transform parent, int x, int y, int w, int h, int contentHeight)
        {
            var view = MaskedContent(parent, "Scroll", x, y, w, h);
            var catcher = view.gameObject.AddComponent<Image>();
            catcher.color = new Color(0, 0, 0, 0);
            catcher.raycastTarget = true;
            var content = Box(view, "Content", 0, 0, w, Mathf.Max(h, contentHeight));
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 48;
            return content;
        }
    }
}
