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

        /// <summary>Draws a faction-tinted window behind the painted unit cutout.</summary>
        private void UnitMedallion(RectTransform tile, string cardId, bool mine, float sc, bool dim)
        {
            if (ovalSolid == null) { ovalSolid = BuildOval(false); ovalRim = BuildOval(true); }
            float x = 10 * sc, y = 44 * sc, w = (TileW - 20) * sc, h = 138 * sc;

            // soft drop shadow under the whole medallion
            var shadow = Box(tile, "Medal shadow", x - 2 * sc, y + 3 * sc, w + 4 * sc, h + 2 * sc).gameObject.AddComponent<Image>();
            shadow.sprite = ovalSolid; shadow.color = new Color(0, 0, 0, .4f); shadow.raycastTarget = false;

            // the window: the scene art clipped to an oval
            var window = Box(tile, "Window", x, y, w, h);
            var cut = window.gameObject.AddComponent<Image>();
            cut.sprite = ovalSolid; cut.raycastTarget = false;
            var mask = window.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = false;
            // Same treatment for every unit: a deep window tinted by the card's faction, so figures read on a consistent ground.
            var pal = Pal(Catalog.Get(cardId).Faction);
            Color top = Color.Lerp(new Color(.05f, .06f, .09f, 1f), pal[0], .38f);
            Color bottom = Color.Lerp(new Color(.02f, .03f, .05f, 1f), pal[1], .14f);
            Gradient(window, "Window ground", 0, 0, w, h, top, bottom, true);
            Gradient(window, "Window light", 0, 0, w, h * .4f, new Color(1, 1, 1, .08f), new Color(1, 1, 1, 0f), true);
            Gradient(window, "Window shade", 0, h * .45f, w, h * .55f, new Color(0, 0, 0, 0f), new Color(0, 0, 0, .5f), true);

            // the rim: allegiance colour, bevelled, with a dark keyline outside
            Color metal = mine ? new Color(1f, .84f, .46f, 1f) : new Color(.86f, .42f, .3f, 1f);
            // One fixed colour per side; a spent or blocked unit is dimmed by the same amount everywhere.
            if (dim) metal = Color.Lerp(metal, new Color(.5f, .5f, .55f, 1f), .45f);
            var keyline = Box(tile, "Rim keyline", x - 3 * sc, y - 3 * sc, w + 6 * sc, h + 6 * sc).gameObject.AddComponent<Image>();
            keyline.sprite = ovalRim; keyline.color = new Color(.02f, .03f, .05f, .95f); keyline.raycastTarget = false;
            var rim = Box(tile, "Rim", x, y, w, h).gameObject.AddComponent<Image>();
            rim.sprite = ovalRim; rim.color = metal; rim.raycastTarget = false;
        }
    }
}
