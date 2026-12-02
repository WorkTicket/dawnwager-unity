using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Wolfsun
{
    /// <summary>Combat feel: attackers lunge into their target with a hit-stop and sparks, played cards fly in, hold, then slam into the lane.</summary>
    public sealed partial class Game
    {
        private static float EaseOut(float k) => 1f - (1f - k) * (1f - k) * (1f - k);
        private static float EaseIn(float k) => k * k * k;

        private static void Centered(RectTransform rect, Vector2 anchored)
        {
            rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = anchored;
        }

        /// <summary>Flash plus flying sparks at an anchored point on the effects layer.</summary>
        private IEnumerator Burst(RectTransform layer, Vector2 at, Color color, int count, float speed)
        {
            if (!layer || reduceMotion) yield break;
            var holder = Box(layer, "Burst", 0, 0, 10, 10);
            var group = holder.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            var flash = Shade(holder, 0, 0, 260, 260, new Color(color.r, color.g, color.b, .95f));
            Centered(flash.rectTransform, at);
            var sparks = new List<RectTransform>();
            var velocity = new List<Vector2>();
            for (int i = 0; i < count; i++)
            {
                var spark = ColorBox(holder, "Spark", 0, 0, 8, 22, Color.Lerp(color, Color.white, .55f));
                Centered(spark, at);
                float angle = (i / (float)count) * Mathf.PI * 2f + Random.value * .5f;
                var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                spark.localRotation = Quaternion.Euler(0, 0, angle * Mathf.Rad2Deg + 90f);
                sparks.Add(spark);
                velocity.Add(dir * speed * (.6f + Random.value * .8f));
            }
            const float duration = .45f;
            for (float t = 0; t < duration && holder; t += Time.unscaledDeltaTime)
            {
                float k = t / duration;
                flash.rectTransform.localScale = Vector3.one * (.4f + k * 1.1f);
                flash.color = new Color(color.r, color.g, color.b, (1f - k) * .9f);
                for (int i = 0; i < sparks.Count; i++)
                    if (sparks[i]) sparks[i].anchoredPosition = at + velocity[i] * EaseOut(k) * .5f;
                group.alpha = k < .5f ? 1f : 1f - (k - .5f) / .5f;
                yield return null;
            }
            if (holder) Destroy(holder.gameObject);
        }

        /// <summary>The attacker leaves its tile, winds up, lunges at the target, freezes a beat on impact, then returns.</summary>
        private IEnumerator StrikeLunge(RectTransform layer, string art, Vector2 from, Vector2 to, RectTransform realTile, Color accent, Card striker = null, RectTransform victimTile = null)
        {
            if (!layer || reduceMotion) yield break;
            CanvasGroup realGroup = null;
            if (realTile)
            {
                realGroup = Ensure<CanvasGroup>(realTile.gameObject);
                realGroup.alpha = 0f;
            }
            var holder = Box(layer, "Striker", 0, 0, TileW, TileH);
            var group = holder.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            Shade(holder, -12, 176, 200, 46, new Color(0, 0, 0, .6f));
            var body = Box(holder, "Art", 0, 0, TileW, 184);
            DrawBoardUnit(body, art, 1f, Color.white);
            // Pivot at the centre so scale and tilt look natural; anchored y is negative downwards.
            holder.pivot = new Vector2(.5f, .5f);
            Vector2 dir = to - from;
            float dist = dir.magnitude;
            dir = dist > 1f ? dir / dist : Vector2.up;
            Vector2 hit = from + dir * Mathf.Max(0f, dist - 70f); // end overlapped with the target, not short of it
            Vector2 wind = from - dir * 30f;
            holder.SetAsLastSibling();

            // Anticipation: back, bigger, tilting away from the target.
            for (float t = 0; t < .14f && holder; t += Time.unscaledDeltaTime)
            {
                float k = EaseOut(t / .14f);
                holder.anchoredPosition = Vector2.Lerp(from, wind, k);
                holder.localScale = Vector3.one * (1f + .08f * k);
                holder.localRotation = Quaternion.Euler(0, 0, dir.x * 4f * k);
                yield return null;
            }
            // Strike: very fast, easeInQuint.
            for (float t = 0; t < .09f && holder; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.Pow(t / .09f, 5f);
                holder.anchoredPosition = Vector2.Lerp(wind, hit, k);
                holder.localScale = Vector3.one * Mathf.Lerp(1.08f, 1.18f, k);
                holder.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(dir.x * 4f, -dir.x * 9f, k));
                yield return null;
            }
            StartCoroutine(StrikeImpact(layer, to, accent, striker, dir, victimTile));
            SoundVaried("unit-hit");
            yield return new WaitForSecondsRealtime(.08f); // hit-stop
            // Return with a small overshoot.
            for (float t = 0; t < .22f && holder; t += Time.unscaledDeltaTime)
            {
                float k = t / .22f;
                float back = 1f + 1.1f * Mathf.Pow(k - 1f, 3f) + 2.1f * Mathf.Pow(k - 1f, 2f); // easeOutBack
                holder.anchoredPosition = Vector2.LerpUnclamped(hit, from, back);
                holder.localScale = Vector3.one * Mathf.Lerp(1.18f, 1f, EaseOut(k));
                holder.localRotation = Quaternion.Euler(0, 0, -dir.x * 9f * (1f - k));
                yield return null;
            }
            if (holder) Destroy(holder.gameObject);
            if (realGroup) realGroup.alpha = 1f;
        }

        private IEnumerator DelayedFeedback(RectTransform layer, BoardSnap before, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            if (layer && match != null && page == Page.Battle) PlayFeedback(layer, before);
        }

        /// <summary>A played card flies from its owner, hangs in the air so it can be read, then slams into its lane.</summary>
        /// <summary>
        /// Announces a played card: it rises from its owner's hand to the middle of the table, holds so it can be
        /// read, then fades away before the spell or unit takes over. It never travels to the target.
        /// </summary>
        private const float SpellFlightTime = .4f;

        /// <summary>The played spell card lifts out of the hand and flies to its target like an attack, trailing embers, then bursts on arrival.</summary>
        private IEnumerator SpellCardFlight(RectTransform layer, Card card, int side, Vector2 from, Vector2 to, Color accent)
        {
            if (!layer || reduceMotion) yield break;
            // No card ghost: a bright orb of the spell's colour leaves the hand and streaks to the target.
            var ghost = Pic(layer, "Gen/Shadow", 0, 0, 56, 56, Color.Lerp(accent, Color.white, .35f)).rectTransform;
            ghost.GetComponent<RawImage>().raycastTarget = false;
            var group = ghost.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            ghost.pivot = new Vector2(.5f, .5f);
            ghost.SetAsLastSibling();
            UiSound("card-select");
            var trail = new List<Spark>();
            StartCoroutine(RunSparks(trail, 1f));
            Vector2 prev = from;
            float lift = .12f, fly = SpellFlightTime - lift;
            // Brief anticipation: the card rises and tilts toward the target.
            Vector2 aim = (to - from).normalized;
            for (float t = 0; t < lift && ghost; t += Time.unscaledDeltaTime)
            {
                float k = EaseOut(t / lift);
                ghost.anchoredPosition = from + new Vector2(0f, 40f * k) - aim * 14f * k;
                ghost.localScale = Vector3.one * Mathf.Lerp(.4f, 1f, k);
                group.alpha = Mathf.Clamp01(t / (lift * .5f));
                yield return null;
            }
            Vector2 start = ghost ? ghost.anchoredPosition : from;
            for (float t = 0; t < fly && ghost; t += Time.unscaledDeltaTime)
            {
                float k = t / fly;
                float e = k * k * (3f - 2f * k) * .35f + k * k * k * .65f; // accelerates into the hit
                Vector2 pos = Vector2.LerpUnclamped(start, to, e) + new Vector2(0f, Mathf.Sin(k * Mathf.PI) * 70f);
                ghost.anchoredPosition = pos;
                ghost.localScale = Vector3.one * Mathf.Lerp(1f, .7f, k);
                ghost.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(to.y - pos.y, to.x - pos.x) * Mathf.Rad2Deg * .12f + (side == Me ? -8f : 8f) * (1f - k));
                if (Vector2.Distance(prev, pos) > 14f)
                {
                    prev = pos;
                    Emit(trail, layer, pos, Random.insideUnitCircle * 40f, .45f, 18f, 3f, Color.Lerp(accent, Color.white, .4f), new Color(accent.r, accent.g, accent.b, 0f));
                }
                yield return null;
            }
            if (ghost) Destroy(ghost.gameObject);
            StartCoroutine(RingFx(layer, to, 40f, 170f, accent, .35f, 0f));
        }

        private IEnumerator CardShowcase(RectTransform layer, Card card, int side, Vector2 from, Color accent)
        {
            if (!layer || reduceMotion) yield break;
            const int w = 270, h = 383;
            Vector2 mid = new Vector2(960f, -500f);
            // Soft halo sits behind the card (never over its art) and breathes while the card is held.
            var halo = Pic(layer, Foundry + "CardPlayableGlow", 0, 0, w * 1.6f, h * 1.4f, new Color(accent.r, accent.g, accent.b, 0f));
            halo.raycastTarget = false;
            if (halo.texture == null) { Destroy(halo.gameObject); halo = null; }
            else Centered(halo.rectTransform, mid);
            var ghost = PaperCard(card, 0, 0, w, h, card.Cost, false, layer, false);
            var group = ghost.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            ghost.pivot = new Vector2(.5f, .5f);
            ghost.SetAsLastSibling();
            var caption = OutlinedText(ghost, side == Me ? "YOU PLAY" : "OPPONENT PLAYS", 0, -46, w, 38, 26, accent, true, TextAnchor.MiddleCenter, 16);
            caption.raycastTarget = false;
            UiSound("card-select");
            const float fly = .3f, hold = .62f, leave = .16f;
            for (float t = 0; t < fly && ghost; t += Time.unscaledDeltaTime)
            {
                float k = EaseOut(t / fly);
                ghost.anchoredPosition = Vector2.Lerp(from, mid, k);
                float turn = side != Me ? Mathf.Sin(Mathf.Clamp01(t / (fly * .85f)) * Mathf.PI * .5f) : 1f; // the opponent's card turns face-up as it arrives
                ghost.localScale = new Vector3(Mathf.Lerp(.55f, 1f, k) * turn, Mathf.Lerp(.55f, 1f, k), 1f);
                ghost.localRotation = Quaternion.Euler(0, 0, (1f - k) * (side == Me ? -8f : 8f));
                group.alpha = Mathf.Clamp01(t / (fly * .5f));
                if (halo) halo.color = new Color(accent.r, accent.g, accent.b, .55f * k);
                yield return null;
            }
            if (ghost) { ghost.anchoredPosition = mid; ghost.localRotation = Quaternion.identity; group.alpha = 1f; }
            StartCoroutine(RingFx(layer, mid, 150f, 330f, accent, .5f, 0f));
            // Landing: embers lift off the card's side edges and drift outward, never across the art.
            var embers = new List<Spark>();
            StartCoroutine(RunSparks(embers, 1.1f));
            for (int i = 0; i < 14; i++)
            {
                float sign = i % 2 == 0 ? 1f : -1f;
                Emit(embers, layer, mid + new Vector2(sign * (w * .5f + 6f), Random.Range(-h * .4f, h * .4f)), new Vector2(sign * Random.Range(40f, 130f), Random.Range(40f, 150f)),
                    Random.Range(.7f, 1.1f), Random.Range(10f, 18f), 2f, Color.Lerp(accent, Color.white, .5f), new Color(accent.r, accent.g, accent.b, 0f));
            }
            for (float t = 0; t < hold && ghost; t += Time.unscaledDeltaTime)
            {
                float k = t / hold;
                ghost.localScale = Vector3.one * (1f + .025f * Mathf.Sin(k * Mathf.PI));
                if (halo) halo.color = new Color(accent.r, accent.g, accent.b, .45f + .15f * Mathf.Sin(k * Mathf.PI * 2f));
                yield return null;
            }
            for (float t = 0; t < leave && ghost; t += Time.unscaledDeltaTime)
            {
                float k = EaseIn(t / leave);
                ghost.localScale = Vector3.one * (1f + .12f * k);
                group.alpha = 1f - k;
                if (halo) halo.color = new Color(accent.r, accent.g, accent.b, .5f * (1f - k));
                yield return null;
            }
            if (halo) Destroy(halo.gameObject);
            if (ghost) Destroy(ghost.gameObject);
        }

        private IEnumerator CardSlam(RectTransform layer, Card card, Vector2 from, Vector2 to, Color accent)
        {
            if (!layer || reduceMotion) yield break;
            const int w = 230, h = 326;
            var ghost = PaperCard(card, 0, 0, w, h, card.Cost, false, layer, false);
            var group = ghost.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            ghost.pivot = new Vector2(.5f, .5f);
            ghost.SetAsLastSibling();
            Vector2 stage1 = to + new Vector2(0, 40);
            for (float t = 0; t < .3f && ghost; t += Time.unscaledDeltaTime)
            {
                float k = EaseOut(t / .3f);
                ghost.anchoredPosition = Vector2.Lerp(from, stage1, k) + new Vector2(0, 70f * Mathf.Sin(k * Mathf.PI));
                ghost.localScale = Vector3.one * Mathf.Lerp(.7f, 1.05f, k);
                ghost.localRotation = Quaternion.Euler(0, 0, (1f - k) * (from.x < to.x ? -10f : 10f));
                yield return null;
            }
            for (float t = 0; t < .28f && ghost; t += Time.unscaledDeltaTime)
            {
                float k = t / .28f;
                ghost.anchoredPosition = stage1 + new Vector2(0, Mathf.Sin(k * Mathf.PI * 2f) * 4f);
                ghost.localScale = Vector3.one * (1.05f + .03f * k);
                yield return null;
            }
            for (float t = 0; t < .14f && ghost; t += Time.unscaledDeltaTime)
            {
                float k = EaseIn(t / .14f);
                ghost.anchoredPosition = Vector2.Lerp(stage1, to, k);
                ghost.localScale = Vector3.one * Mathf.Lerp(1.08f, .5f, k);
                group.alpha = 1f - k * .6f;
                yield return null;
            }
            if (card.Kind == Kind.Order && Texture("ResolveEffects/" + card.Id) != null)
                StartCoroutine(ResolveArt(layer, card.Id, to, 290));
            else StartCoroutine(Burst(layer, to, accent, 8, 220f));
            StartCoroutine(Shake(4f));
            UiSound("card-play-unit");
            for (float t = 0; t < .12f && ghost; t += Time.unscaledDeltaTime)
            {
                group.alpha = .4f * (1f - t / .12f);
                yield return null;
            }
            if (ghost) Destroy(ghost.gameObject);
        }

        /// <summary>Holds a freshly summoned tile invisible until the card lands, then pops it in.</summary>
        private IEnumerator SpawnReveal(RectTransform tile, float delay)
        {
            if (!tile || delay <= 0f) yield break;
            var group = Ensure<CanvasGroup>(tile.gameObject);
            group.alpha = 0f;
            yield return new WaitForSecondsRealtime(delay);
            if (!tile) yield break;
            if (reduceMotion) { group.alpha = 1f; yield break; }
            CenterPivot(tile);
            Vector2 rest = tile.anchoredPosition;
            // Drop in from above, then squash on landing and settle back with a little bounce.
            for (float t = 0; t < .14f && tile && !reduceMotion; t += Time.unscaledDeltaTime)
            {
                float k = EaseIn(t / .14f);
                group.alpha = Mathf.Clamp01(t / .07f);
                tile.anchoredPosition = rest + new Vector2(0, 40f * (1f - k));
                tile.localScale = Vector3.one * Mathf.Lerp(1.15f, 1f, k);
                yield return null;
            }
            if (tile)
            {
                tile.anchoredPosition = rest;
                StartCoroutine(RingFx(CardAnimationLayer(), rest + new Vector2(0, -TileH * .4f), 30f, 120f, new Color(.8f, .74f, .62f, .5f), .35f, 0f));
            }
            for (float t = 0; t < .22f && tile && !reduceMotion; t += Time.unscaledDeltaTime)
            {
                float k = t / .22f;
                float squash = k < .27f ? Mathf.Lerp(0f, 1f, k / .27f) : 1f - EaseOut((k - .27f) / .73f); // 60 ms down, rest back
                tile.localScale = new Vector3(1f + .08f * squash, 1f - .12f * squash, 1f);
                yield return null;
            }
            if (tile) { group.alpha = 1f; tile.localScale = Vector3.one; }
        }

        /// <summary>A short caption under the lane labels that says what the enemy just did.</summary>
        private void Callout(string text, Color accent)
        {
            if (reduceMotion && false) return;
            StartCoroutine(CalloutRoutine(text, accent));
        }

        private IEnumerator CalloutRoutine(string text, Color accent)
        {
            var layer = PopupLayer();
            var holder = Box(layer, "Callout", 770, 98, 380, 52);
            var group = holder.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            ChromePanel(holder, "Callout panel", 0, 0, 380, 52, "Panel");
            ColorBox(holder, "Accent", 0, 8, 4, 36, accent);
            OutlinedText(holder, text, 18, 0, 344, 52, 24, White, true, TextAnchor.MiddleCenter, 13);
            for (float t = 0; t < 1.6f && holder; t += Time.unscaledDeltaTime)
            {
                group.alpha = t < .15f ? t / .15f : t > 1.3f ? 1f - (t - 1.3f) / .3f : 1f;
                yield return null;
            }
            if (holder) Destroy(holder.gameObject);
        }

        /// <summary>The moment of contact: a weapon slash across the target, a shockwave, faction sparks and a recoil on the victim.</summary>
        private IEnumerator StrikeImpact(RectTransform layer, Vector2 at, Color accent, Card striker, Vector2 dir, RectTransform victimTile)
        {
            if (!layer || reduceMotion) yield break;
            int power = striker != null ? Mathf.Clamp(striker.Attack, 1, 9) : 3;
            float weight = Mathf.Lerp(7f, 15f, power / 9f);
            StartCoroutine(Shake(weight));
            StartCoroutine(Burst(layer, at, accent, 8 + power, 240f + power * 25f));
            StartCoroutine(RingFx(layer, at, 30f, 180f + power * 14f, accent, .32f, 0f));
            StartCoroutine(Flash(layer, at, 240f + power * 18f, Color.white, .16f));
            // Two crossing slash arcs, angled along the line of attack.
            float baseAngle = Mathf.Atan2(dir.y, dir.x);
            var bars = new List<RectTransform>();
            for (int i = 0; i < 2; i++)
            {
                float a = baseAngle + (i == 0 ? .9f : -.9f);
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (110f + power * 8f);
                bars.Add(Bar(layer, at - d, at + d, 10f, new Color(accent.r, accent.g, accent.b, .75f)));
                bars.Add(Bar(layer, at - d, at + d, 3f, Color.white));
            }
            StartCoroutine(FadeBars(bars, .03f, .2f));
            if (victimTile) StartCoroutine(Recoil(victimTile, dir, weight));
            // Faction flavour on top of the generic spark burst.
            if (striker != null)
            {
                var list = new List<Spark>();
                StartCoroutine(RunSparks(list, .9f));
                var pal = Pal(striker.Faction);
                for (int i = 0; i < 8; i++)
                {
                    Vector2 v = Random.insideUnitCircle * 260f + dir * 160f;
                    switch (striker.Faction)
                    {
                        case 'J': Emit(list, layer, at, v, .5f, 24f, 4f, pal[1], pal[0], -200f, 0f, true); break;
                        case 'H': Emit(list, layer, at, new Vector2(v.x * .3f, Mathf.Abs(v.y) * .6f + 40f), .8f, 34f, 8f, pal[0], new Color(pal[1].r, pal[1].g, pal[1].b, 0f)); break;
                        case 'L': Emit(list, layer, at, v, .55f, 26f, 5f, pal[0], pal[1], 0f, 0f, true); break;
                        case 'A': Emit(list, layer, at, v * 1.2f, .3f, 28f, 3f, Color.white, pal[1], 0f, 0f, true); break;
                        default: Emit(list, layer, at, v, .5f, 22f, 4f, pal[1], pal[0], -420f, 0f, true); break;
                    }
                }
            }
        }

        private Material AdditiveVfxMaterial()
        {
            if (additiveVfxMaterial == null)
            {
                var shader = Resources.Load<Shader>("Shaders/FoundryVfxAdditiveUI");
                if (shader == null) shader = Shader.Find("UI/Foundry VFX Additive");
                if (shader != null) additiveVfxMaterial = new Material(shader) { name = "Foundry VFX Additive (runtime)" };
            }
            return additiveVfxMaterial;
        }

        /// <summary>The struck tile is knocked back along the blow, flashes red, and settles.</summary>
        private IEnumerator Recoil(RectTransform tile, Vector2 dir, float weight)
        {
            if (!tile) yield break;
            Vector2 home = tile.anchoredPosition;
            // The flash is drawn on the figure itself: a copy of the painted art with an additive material, so only the
            // character brightens and no rectangle appears around it.
            var flashes = new List<RawImage>();
            var material = AdditiveVfxMaterial();
            if (material != null)
                foreach (var source in tile.GetComponentsInChildren<RawImage>())
                {
                    if (!source.texture || !(source.name.StartsWith("BoardPortraits/", System.StringComparison.Ordinal) || source.name.StartsWith("Units/", System.StringComparison.Ordinal) || source.name.StartsWith("Heroes/", System.StringComparison.Ordinal))) continue;
                    var copy = Instantiate(source.gameObject, source.transform.parent).GetComponent<RawImage>();
                    copy.name = "Hit flash";
                    copy.material = material;
                    copy.raycastTarget = false;
                    copy.color = new Color(1, 1, 1, 0);
                    foreach (var child in copy.GetComponentsInChildren<Transform>()) if (child != copy.transform) Destroy(child.gameObject);
                    flashes.Add(copy);
                }
            const float duration = .3f;
            bool stopped = false;
            for (float t = 0; t < duration && tile; t += Time.unscaledDeltaTime)
            {
                // Heavy blows freeze the victim for a beat at the moment of contact: the classic hit-stop that sells weight.
                if (!stopped && weight >= 11f && t >= .05f)
                {
                    stopped = true;
                    foreach (var f in flashes) if (f) f.color = new Color(1f, 1f, 1f, .9f);
                    yield return new WaitForSecondsRealtime(.07f);
                    if (!tile) break;
                }
                float k = t / duration;
                float kick = Mathf.Sin(k * Mathf.PI) * (1f - k);
                tile.anchoredPosition = home + new Vector2(dir.x, dir.y) * weight * 2.4f * kick + new Vector2(Mathf.Sin(t * 70f), 0f) * weight * .35f * (1f - k);
                // White-hot for the first 90 ms, then a warm red that fades.
                Color flashColor = t < .09f ? new Color(1f, 1f, 1f, .85f) : new Color(1f, .35f, .22f, .55f * (1f - (t - .09f) / (duration - .09f)));
                foreach (var f in flashes) if (f) f.color = flashColor;
                yield return null;
            }
            foreach (var f in flashes) if (f) Destroy(f.gameObject);
            if (tile) tile.anchoredPosition = home;
        }
    }
}
