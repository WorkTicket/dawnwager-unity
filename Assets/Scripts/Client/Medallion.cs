using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Wolfsun
{
    /// <summary>
    /// Hearthstone-style framed unit medallion: an oval window showing the card's own painted scene, a metal rim coloured by
    /// allegiance, and the cut-out figure standing in front so its head and weapons break out past the frame.
    /// </summary>
    public sealed partial class Game
    {
        private Sprite ovalSolid, ovalRim;

        private void EnsureOvals() { if (ovalSolid == null) { ovalSolid = BuildOval(false); ovalRim = BuildOval(true); } }

        private static Sprite BuildOval(bool rim)
        {
            const int n = 192;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[n * n];
            const float inner = .86f; // rim thickness as a fraction of the radius
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + .5f) / n * 2f - 1f, dy = (y + .5f) / n * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy), edge = 1.5f / n * 2f;
                    float outerA = Mathf.Clamp01((1f - d) / edge);
                    float a = outerA;
                    if (rim)
                    {
                        float innerA = Mathf.Clamp01((d - inner) / edge);
                        a = outerA * innerA;
                        // light from the upper left: a bevel so the rim reads as metal, not a flat band
                        float bevel = Mathf.Clamp01(.5f + (-dx - dy) * .45f);
                        float v = Mathf.Lerp(.55f, 1f, bevel);
                        px[y * n + x] = new Color(v, v, v, a);
                    }
                    else px[y * n + x] = new Color(1, 1, 1, a);
                }
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100f);
        }

        /// <summary>
        /// The board frame every unit shares: one plain rectangle with a single even border (gold for your units, copper for the foe's),
        /// a dark ground tinted by faction behind the painted figure, and a soft drop shadow. No ovals, halos or glows.
        /// </summary>
        private void UnitFrame(RectTransform tile, string cardId, bool mine, float sc, bool dim, Color? edge)
        {
            float x = 4 * sc, w = 168 * sc, h = 212 * sc;
            Color metal = mine ? new Color(1f, .84f, .46f, 1f) : new Color(.86f, .42f, .3f, 1f);
            // A spent or blocked unit is dimmed by the same amount everywhere.
            if (dim) metal = Color.Lerp(metal, new Color(.5f, .5f, .55f, 1f), .45f);
            float b = 3 * sc;
            // A unit you can pick or strike gets a thicker border in the action colour.
            if (edge.HasValue) { metal = edge.Value; b = 5 * sc; }
            ColorBox(tile, "Drop shadow", x + 4 * sc, 7 * sc, w, h, new Color(0, 0, 0, .42f));
            ColorBox(tile, "Frame", x, 0, w, h, metal, true);
            var ground = Box(tile, "Window", x + b, b, w - 2 * b, h - 2 * b);
            var pal = Pal(Catalog.Get(cardId).Faction);
            Color top = Color.Lerp(new Color(.05f, .06f, .09f, 1f), pal[0], .38f);
            Color bottom = Color.Lerp(new Color(.02f, .03f, .05f, 1f), pal[1], .14f);
            Gradient(ground, "Ground", 0, 0, w - 2 * b, h - 2 * b, top, bottom, true);
            Gradient(ground, "Light", 0, 0, w - 2 * b, (h - 2 * b) * .35f, new Color(1, 1, 1, .07f), new Color(1, 1, 1, 0f), true);
        }
    }
}
