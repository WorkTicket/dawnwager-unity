using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Wolfsun
{
    /// <summary>
    /// Silhouette helpers: hit-testing and hover outlines that follow the painted figure instead of the square tile around it.
    /// Textures are read back through a render target, so they do not need to be imported as readable.
    /// </summary>
    public sealed partial class Game
    {
        private readonly Dictionary<Texture, byte[]> alphaMasks = new Dictionary<Texture, byte[]>();
        private readonly Dictionary<Texture, Texture2D> silhouettes = new Dictionary<Texture, Texture2D>();
        private const int MaskSize = 64;
        public const int MaskCells = MaskSize;

        /// <summary>A 64x64 alpha map of the texture (255 = opaque), or null if it cannot be read.</summary>
        private byte[] AlphaMask(Texture source)
        {
            if (source == null) return null;
            if (alphaMasks.TryGetValue(source, out var cached)) return cached;
            byte[] mask = null;
            try
            {
                var pixels = ReadBack(source, MaskSize);
                mask = new byte[pixels.Length];
                for (int i = 0; i < pixels.Length; i++) mask[i] = pixels[i].a;
            }
            catch (System.Exception) { mask = null; }
            alphaMasks[source] = mask;
            return mask;
        }

        private static Color32[] ReadBack(Texture source, int size)
        {
            var target = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var previous = RenderTexture.active;
            try
            {
                Graphics.Blit(source, target);
                RenderTexture.active = target;
                var readable = new Texture2D(size, size, TextureFormat.RGBA32, false);
                readable.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                var pixels = readable.GetPixels32();
                Destroy(readable);
                return pixels; // row 0 is the bottom, matching UV space
            }
            finally { RenderTexture.active = previous; RenderTexture.ReleaseTemporary(target); }
        }

        /// <summary>A flat white copy of the texture's shape (same alpha), tintable into an outline.</summary>
        private Texture2D Silhouette(Texture source)
        {
            if (source == null) return null;
            if (silhouettes.TryGetValue(source, out var cached) && cached) return cached;
            Texture2D result = null;
            try
            {
                const int size = 256;
                var pixels = ReadBack(source, size);
                for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, pixels[i].a);
                result = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                result.SetPixels32(pixels);
                result.Apply(false, true);
            }
            catch (System.Exception) { result = null; }
            silhouettes[source] = result;
            return result;
        }

        /// <summary>
        /// Makes a board unit clickable only where its figure is (plus its plate and stat medals), and outlines the figure on hover.
        /// </summary>
        private void ShapeUnitHit(RectTransform tile, float scale)
        {
            var art = tile.Find("Art");
            RawImage figure = art ? art.GetComponentInChildren<RawImage>() : null;
            if (figure == null || figure.texture == null) return;
            var mask = AlphaMask(figure.texture);
            if (mask != null)
            {
                var filter = tile.gameObject.AddComponent<ShapedHit>();
                filter.Figure = figure.rectTransform;
                filter.Tile = tile;
                filter.Mask = mask;
                filter.LowerBand = .26f;
            }
            var silhouette = Silhouette(figure.texture);
            if (silhouette == null) return;
            var relay = Ensure<PointerRelay>(tile.gameObject);
            RectTransform outline = null;
            var enter = relay.Enter; var exit = relay.Exit;
            relay.Enter = () =>
            {
                if (enter != null) enter();
                if (outline || !figure) return;
                outline = Box(figure.rectTransform.parent, "Outline", figure.rectTransform.anchoredPosition.x, -figure.rectTransform.anchoredPosition.y, figure.rectTransform.sizeDelta.x, figure.rectTransform.sizeDelta.y);
                var colour = new Color(1f, .86f, .45f, .95f);
                float d = Mathf.Max(2f, 3.2f * scale);
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4f;
                    var copy = Box(outline, "o", Mathf.Cos(a) * d, Mathf.Sin(a) * d, figure.rectTransform.sizeDelta.x, figure.rectTransform.sizeDelta.y).gameObject.AddComponent<RawImage>();
                    copy.texture = silhouette; copy.color = colour; copy.raycastTarget = false;
                }
                outline.SetSiblingIndex(figure.rectTransform.GetSiblingIndex());
            };
            relay.Exit = () =>
            {
                if (exit != null) exit();
                if (outline) Destroy(outline.gameObject);
                outline = null;
            };
        }
    }

    /// <summary>Raycast filter: a pointer only counts over opaque figure pixels or the lower band holding the nameplate and medals.</summary>
    public sealed class ShapedHit : MonoBehaviour, ICanvasRaycastFilter
    {
        public RectTransform Figure, Tile;
        public byte[] Mask;
        public float LowerBand = .26f;

        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
        {
            if (Tile && RectTransformUtility.ScreenPointToLocalPointInRectangle(Tile, screenPoint, eventCamera, out var tl))
            {
                var tr = Tile.rect;
                float vt = (tl.y - tr.yMin) / Mathf.Max(1f, tr.height);
                if (vt < LowerBand + .02f && vt > -.05f) return true;
            }
            if (!Figure || Mask == null) return true;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(Figure, screenPoint, eventCamera, out var lp)) return true;
            var r = Figure.rect;
            float u = (lp.x - r.xMin) / Mathf.Max(1f, r.width), v = (lp.y - r.yMin) / Mathf.Max(1f, r.height);
            if (u < 0f || u > 1f || v < 0f || v > 1f) return false;
            int x = Mathf.Clamp((int)(u * Game.MaskCells), 0, Game.MaskCells - 1), y = Mathf.Clamp((int)(v * Game.MaskCells), 0, Game.MaskCells - 1);
            // Accept any opaque pixel in the 3x3 neighbourhood so thin edges and gaps never feel dead.
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int px = x + dx, py = y + dy;
                    if (px < 0 || py < 0 || px >= Game.MaskCells || py >= Game.MaskCells) continue;
                    if (Mask[py * Game.MaskCells + px] > 24) return true;
                }
            return false;
        }
    }
}
