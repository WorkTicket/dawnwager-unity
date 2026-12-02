using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Wolfsun
{
    /// <summary>Applies a move to the match, then plays its sound, redraws the table and layers feedback on top.</summary>
    public sealed partial class Game
    {
        private RectTransform fxLayer;

        private bool ResolveWithMotion(int side, Move move, Vector2? dragOrigin = null)
        {
            if (match == null || move == null) return false;
            int oldRound = match.Round, oldTurn = match.Turn;
            Card played = null;
            var hand = match.Players[side].Hand;
            if (move.Kind == ActionKind.Play && move.Slot >= 0 && move.Slot < hand.Count) played = Catalog.Get(hand[move.Slot]);
            Piece actor = (move.Kind == ActionKind.Attack || move.Kind == ActionKind.March) ? match.Find(move.Slot) : null;
            Piece victim = move.Target != 0 ? match.Find(move.Target) : null;
            Vector2 impactAt = new Vector2(960, -540);
            Card impactCard = played;
            bool strike = false;
            if (move.Kind == ActionKind.Attack && actor != null)
            {
                impactCard = actor.Card;
                strike = true;
                impactAt = victim != null ? LanePoint(victim.Side, victim.Lane) : new Vector2(150, side == Me ? -105f : -625f);
                if (victim != null && battlePieces.TryGetValue(victim.Key, out var tile)) impactAt = CenterAnchored(tile);
            }
            else if (played != null)
            {
                if (victim != null)
                    impactAt = battlePieces.TryGetValue(victim.Key, out var tile) && tile
                        ? PieceEffectPoint(victim, tile) : LanePoint(victim.Side, victim.Lane);
                else if (move.Lane >= 0) impactAt = LanePoint(side, move.Lane);
            }
            var snap = TakeSnap();
            snap.Kind = move.Kind;
            snap.ActorKey = actor != null ? actor.Key : 0;
            snap.TargetKey = move.Target;
            snap.ActorName = actor != null ? actor.Card.Name : null;
            snap.TargetName = victim != null ? victim.Card.Name : null;
            snap.PlayedName = played != null ? played.Name : null;
            var previousPieces = new HashSet<int>(match.Board.Select(piece => piece.Key));
            Vector2? actorFrom = null;
            string actorArt = null;
            if (strike && actor != null)
            {
                if (battlePieces.TryGetValue(actor.Key, out var actorTile) && actorTile) actorFrom = CenterAnchored(actorTile);
                actorArt = UnitArt(actor.Card.Id);
                if (victim == null && heroBadges[1 - side]) impactAt = CenterAnchored(heroBadges[1 - side]) + new Vector2(-20, 40);
            }
            Vector2? handFrom = null;
            if (move.Kind == ActionKind.Play && side == Me && handPoints.TryGetValue(move.Slot, out var handRect) && handRect) handFrom = CenterAnchored(handRect);
            else if (move.Kind == ActionKind.Play && side != Me) handFrom = new Vector2(960, -60);
            var pendingProphecies = match.Prophecies.Where(prophecy => !prophecy.Spent).ToArray();
            if (!match.Apply(side, move))
            {
                UiSound("deny");
                return false;
            }
            if (side != Me)
            {
                string line = null;
                if (played != null) line = "The enemy plays " + played.Name;
                else if (actor != null && strike) line = actor.Card.Name + " attacks " + (victim != null ? victim.Card.Name : "your Bastion");
                else if (actor != null) line = actor.Card.Name + " moves lanes";
                else if (move.Kind == ActionKind.Power) line = "The enemy uses their hero power";
                else if (move.Kind == ActionKind.Pass) line = "The enemy passes";
                if (line != null) Callout(line, EnemyCopper);
            }
            // Sounds belong to the beat that owns them: card foley as it lands, blows at impact, not at resolve time.
            // A targeted spell flies from its card to the target (like a unit attack); untargeted ones are held up at centre.
            bool flies = played != null && played.Kind == Kind.Order && !reduceMotion && (victim != null || (move.Target == 0 && move.Lane < 0));
            float castLead = flies ? SpellFlightTime : ShowcaseTime;
            cueDelay = reduceMotion ? 0f : played != null ? (played.Kind == Kind.Order ? castLead + .12f : .3f) : strike ? .32f : 0f;
            MixLog();
            choosing = false; selected = ActionKind.Pass; cursor = -1;
            if (played != null) RecordPlay(side, played);
            if (move.Kind == ActionKind.Attack) matchAttacks[side]++;
            Render();
            var layer = CardAnimationLayer();
            QueuePhaseFeedback(layer, oldRound, oldTurn, move);
            bool prophecyResolved = false;
            foreach (var prophecy in pendingProphecies)
                if (prophecy.Spent)
                {
                    prophecyResolved = true;
                    StartCoroutine(ProphecyFx(layer, prophecy.Card.Id));
                    TryStartCardVfx(layer, prophecy.Card.Id, new Vector2(960f, -540f), new Vector2(1920f, 1080f), opacity: .48f, screen: true);
                    StartCoroutine(DelayedBanner(layer, "Prophecy", prophecy.Card.Name, Gold, 1.4f, 0f));
                    StartCoroutine(ResolveArt(layer, prophecy.Card.Id, new Vector2(960, -520), 650));
                }
            Color accent = side == Me ? Gold : EnemyCopper;
            float feedbackDelay = 0f;
            if (played != null)
            {
                if (played.Kind == Kind.Order)
                {
                    var kind = PickFx(played);
                    Vector2 spellAt = impactAt;
                    if (victim != null && battlePieces.TryGetValue(victim.Key, out var targetTile) && targetTile)
                        spellAt = PieceEffectPoint(victim, targetTile);
                    else if (move.Target == 0 && move.Lane < 0)
                    {
                        int owner = WantsOwnHero(kind) ? side : 1 - side;
                        if (heroBadges[owner]) spellAt = CenterAnchored(heroBadges[owner]);
                    }
                    if (reduceMotion)
                        StartCoroutine(ResolveArt(layer, played.Id, spellAt, 290));
                    else
                    {
                        float castDelay = castLead;
                        Vector2 cardFrom = handFrom ?? new Vector2(960f, side == Me ? -900f : -40f);
                        if (flies) StartCoroutine(SpellCardFlight(layer, played, side, cardFrom, spellAt, accent));
                        Vector2 caster = flies ? cardFrom : heroBadges[side] ? CenterAnchored(heroBadges[side]) : handFrom ?? spellAt;
                        StartCoroutine(DelayedSpell(layer, played, caster, spellAt, castDelay));
                        feedbackDelay = castDelay + ImpactDelay(kind) + .06f;
                    }
                }
                else if (!reduceMotion)
                {
                    var arrival = match.Board.FirstOrDefault(piece => piece.Side == side && piece.Card.Id == played.Id &&
                        !previousPieces.Contains(piece.Key));
                    if (arrival != null && battlePieces.TryGetValue(arrival.Key, out var arrivalTile) && arrivalTile)
                        impactAt = PieceEffectPoint(arrival, arrivalTile);
                    feedbackDelay = ShowcaseTime;
                }
            }
            if (!reduceMotion)
            {
                float arrivalDelay = prophecyResolved ? 1.05f : feedbackDelay;
                foreach (var piece in match.Board)
                {
                    if (previousPieces.Contains(piece.Key) || !battlePieces.TryGetValue(piece.Key, out var tile) || !tile)
                        continue;
                    if (piece.Card.Kind == Kind.Unit)
                        StartCoroutine(SpawnReveal(tile, arrivalDelay));
                    StartCoroutine(DelayedEntrance(layer, piece.Card, PieceEffectPoint(piece, tile), arrivalDelay));
                    if (piece.Card.Legendary) StartCoroutine(LegendaryLanding(layer, piece.Card, PieceEffectPoint(piece, tile), arrivalDelay));
                }
            }
            if (strike && actorFrom.HasValue && actorArt != null && !reduceMotion)
            {
                battlePieces.TryGetValue(actor.Key, out var realTile);
                RectTransform victimTile = null;
                if (victim != null) battlePieces.TryGetValue(victim.Key, out victimTile);
                StartCoroutine(StrikeLunge(layer, actorArt, actorFrom.Value, impactAt, realTile, Pal(actor.Card.Faction)[0], actor.Card, victimTile));
                feedbackDelay = .21f;
            }
            else if (move.Kind == ActionKind.March && actor != null && actorFrom.HasValue && !reduceMotion && battlePieces.TryGetValue(actor.Key, out var marchTile) && marchTile)
                StartCoroutine(MarchHop(marchTile, actorFrom.Value));
            else if (impactCard != null && played == null) StartCoroutine(CardImpact(layer, impactCard, impactAt, strike));
            if (feedbackDelay > 0f) StartCoroutine(DelayedFeedback(layer, snap, feedbackDelay));
            else PlayFeedback(layer, snap);
            // Hold input, the turn clock and the enemy until this move's beats have played; click or Space skips ahead.
            if (!reduceMotion && match.Winner < 0)
            {
                float beat = played != null ? (played.Kind == Kind.Order ? castLead + .65f : ShowcaseTime + .4f)
                    : strike ? .9f : move.Kind == ActionKind.March ? .3f : 0f;
                if (beat > 0f) BeginPresenting(beat);
            }
            return true;
        }

        /// <summary>A layer above the screen that survives Render(), so banners and impacts are not wiped by redraws.</summary>
        private const float ShowcaseTime = .32f;

        private RectTransform underFx;
        private RectTransform tableLayer, hudLayer;
        private const int SortUnder = 5, SortTable = 10, SortHud = 20, SortDrag = 25, SortFx = 30, SortPreview = 23, SortPop = 50, SortModal = 40;

        /// <summary>A nested canvas so this layer batches and sorts on its own. No second scaler: it inherits the root canvas scale.</summary>
        private void MountCanvas(RectTransform layer, int sortOrder, bool raycast)
        {
            if (!layer) return;
            var canvas = layer.GetComponent<Canvas>();
            if (!canvas) canvas = layer.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = sortOrder;
            // A nested canvas must keep scale 1 so it inherits the root CanvasScaler instead of shrinking HUD type.
            layer.localScale = Vector3.one;
            var ray = layer.GetComponent<GraphicRaycaster>();
            if (raycast) { if (!ray) layer.gameObject.AddComponent<GraphicRaycaster>(); }
            else if (ray) Destroy(ray);
        }

        private RectTransform Table => tableLayer ? tableLayer : root;
        private RectTransform Hud => hudLayer ? hudLayer : root;

        /// <summary>Battle splits the rebuilt screen into a static HUD canvas and an animated table canvas.</summary>
        private void MountBattleLayers()
        {
            tableLayer = Box(root, "Table", 0, 0, 1920, 1080);
            hudLayer = Box(root, "HUD", 0, 0, 1920, 1080);
            MountCanvas(tableLayer, SortTable, true);
            MountCanvas(hudLayer, SortHud, true);
        }

        private RectTransform BeginDragLayer()
        {
            var layer = Box(root, "Drag layer", 0, 0, 1920, 1080);
            MountCanvas(layer, SortDrag, false);
            return layer;
        }

        /// <summary>
        /// Effects layer that sits beneath the screen contents: rings, flashes and spell visuals draw behind every card and
        /// unit and only show around their edges. It survives Render() because it is not a child of the rebuilt root.
        /// </summary>
        private RectTransform UnderEffectsLayer()
        {
            if (!underFx)
            {
                underFx = Box(stage, "Effects under", 0, 0, 1920, 1080);
                MountCanvas(underFx, SortUnder, false);
            }
            if (root) underFx.SetSiblingIndex(Mathf.Max(0, root.GetSiblingIndex() - (underFx.GetSiblingIndex() < root.GetSiblingIndex() ? 1 : 0)));
            return underFx;
        }

        /// <summary>The big beat for a legendary arrival: stinger, double shockwave, gold embers and a weighty shake.</summary>
        private IEnumerator LegendaryLanding(RectTransform layer, Card card, Vector2 at, float delay)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            if (!layer || page != Page.Battle || reduceMotion) yield break;
            UiSound("boss-intro");
            StartCoroutine(Shake(12f));
            StartCoroutine(RingFx(layer, at, 50f, 360f, Gold, .6f, 0f));
            StartCoroutine(RingFx(layer, at, 30f, 230f, Color.white, .4f, 0f));
            var embers = new List<Spark>();
            StartCoroutine(RunSparks(embers, 1.4f));
            for (int i = 0; i < 26; i++)
            {
                float ang = Random.value * Mathf.PI * 2f, sp = Random.Range(120f, 420f);
                Emit(embers, layer, at, new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * sp, Random.Range(.7f, 1.3f), Random.Range(10f, 20f), 2f, Gold, new Color(Gold.r, Gold.g, Gold.b, 0f), 80f);
            }
        }

        private RectTransform popLayer;

        /// <summary>
        /// The topmost layer: floating numbers, callouts, banners and toasts. It never blocks clicks and is re-raised after every
        /// Render, so nothing (cards, units, effects, previews) can ever draw over a pop-up.
        /// </summary>
        private RectTransform PopupLayer()
        {
            if (!popLayer)
            {
                popLayer = Box(stage, "Pop-ups", 0, 0, 1920, 1080);
                MountCanvas(popLayer, SortPop, false);
                Ensure<CanvasGroup>(popLayer.gameObject).blocksRaycasts = false;
            }
            popLayer.SetAsLastSibling();
            return popLayer;
        }

        private void RaiseTopLayers()
        {
            if (fxLayer) fxLayer.SetAsLastSibling();
            if (popLayer) popLayer.SetAsLastSibling();
        }

        private RectTransform CardAnimationLayer()
        {
            if (fxLayer == null)
            {
                fxLayer = Box(stage, "Effects", 0, 0, 1920, 1080);
                MountCanvas(fxLayer, SortFx, false);
            }
            fxLayer.SetAsLastSibling();
            return fxLayer;
        }

        private Vector2 PieceEffectPoint(Piece piece, RectTransform tile)
        {
            var center = CenterAnchored(tile);
            // Sites draw their portrait at the left edge of the strip. Unit stats sit below the art.
            return piece.Card.Kind == Kind.Site
                ? center + new Vector2(21f - tile.rect.width * .5f, 0f)
                : center + new Vector2(0f, 24f);
        }

        private Vector2 CenterPoint(RectTransform rect)
        {
            if (!rect) return Vector2.zero;
            return rect.anchoredPosition + new Vector2(rect.sizeDelta.x * .5f, -rect.sizeDelta.y * .5f);
        }

        private Vector2 CenterAnchored(RectTransform rect)
        {
            var c = RootCenter(rect);
            return new Vector2(c.x, -c.y);
        }

        /// <summary>A marching unit lifts off its old lane, arcs across and lands with a puff of dust.</summary>
        private IEnumerator MarchHop(RectTransform tile, Vector2 from)
        {
            if (!tile) yield break;
            CenterPivot(tile);
            Vector2 to = tile.anchoredPosition;
            const float duration = .35f;
            for (float t = 0; t < duration && tile; t += Time.unscaledDeltaTime)
            {
                float k = t / duration;
                float ease = k < .5f ? 4f * k * k * k : 1f - Mathf.Pow(-2f * k + 2f, 3f) / 2f;
                tile.anchoredPosition = Vector2.Lerp(from, to, ease) + new Vector2(0, 12f + 46f * Mathf.Sin(k * Mathf.PI));
                tile.localScale = Vector3.one * (1f + .06f * Mathf.Sin(k * Mathf.PI));
                yield return null;
            }
            if (!tile) yield break;
            tile.anchoredPosition = to;
            tile.localScale = Vector3.one;
            StartCoroutine(RingFx(CardAnimationLayer(), to + new Vector2(0, -TileH * .4f), 24f, 110f, new Color(.8f, .74f, .62f, .5f), .35f, 0f));
            SoundVaried("card-play-site", .08f, -.15f);
        }

        private int presentSerial;

        private void BeginPresenting(float seconds)
        {
            presenting = true;
            StartCoroutine(FinishMotion(++presentSerial, seconds));
        }

        private IEnumerator FinishMotion(int serial, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            if (serial != presentSerial || !presenting) yield break;
            presenting = false;
            if (page == Page.Battle && match != null && !pendingRender) Render();
        }

        private bool pendingRender;

        /// <summary>Click or Space ends the current presentation hold early so input returns at once.</summary>
        private void SkipPresentation()
        {
            if (!presenting) return;
            presentSerial++;
            presenting = false;
            if (page == Page.Battle && match != null) Render();
        }

        // ---------------------------------------------------------------- combat feedback

        private sealed class BoardSnap
        {
            public readonly Dictionary<int, int> Hp = new Dictionary<int, int>();
            public readonly Dictionary<int, Vector2> At = new Dictionary<int, Vector2>();
            public readonly Dictionary<int, string> Art = new Dictionary<int, string>();
            public readonly int[] HeroHp = new int[2];
            public readonly int[] Seals = new int[2];
            public readonly Dictionary<int, string> Name = new Dictionary<int, string>();
            public readonly Dictionary<int, int> Side = new Dictionary<int, int>();
            public int Contested, Round;
            // What the player just did, so a unit that disappears can be explained.
            public ActionKind Kind;
            public int ActorKey, TargetKey;
            public string ActorName, TargetName, PlayedName;
        }

        /// <summary>One plain-language sentence for why a unit left the board.</summary>
        private static string CauseFor(BoardSnap snap, int key)
        {
            string who = (snap.Side.TryGetValue(key, out int s) && s == 0 ? "Your " : "Enemy ") + (snap.Name.TryGetValue(key, out var n) ? n : "unit");
            switch (snap.Kind)
            {
                case ActionKind.Attack:
                    if (key == snap.TargetKey && snap.ActorName != null) return who + " was slain by " + snap.ActorName;
                    if (key == snap.ActorKey && snap.TargetName != null) return who + " fell to " + snap.TargetName + "'s counterattack";
                    return who + " fell in the clash";
                case ActionKind.Play:
                    return snap.PlayedName != null ? who + " was destroyed by " + snap.PlayedName : who + " was lost to an effect";
                case ActionKind.Pass:
                    return who + " fell as the round ended";
                default:
                    return who + " was lost to an effect";
            }
        }

        private BoardSnap TakeSnap()
        {
            var snap = new BoardSnap();
            foreach (var unit in match.Units())
            {
                snap.Hp[unit.Key] = unit.Hp;
                snap.Art[unit.Key] = UnitArt(unit.Card.Id);
                snap.Name[unit.Key] = unit.Card.Name;
                snap.Side[unit.Key] = unit.Side;
                if (battlePieces.TryGetValue(unit.Key, out var rect) && rect) snap.At[unit.Key] = CenterAnchored(rect);
            }
            snap.Contested = match.Contested;
            snap.Round = match.Round;
            for (int i = 0; i < 2; i++) { snap.HeroHp[i] = match.Players[i].Hp; snap.Seals[i] = match.Players[i].Seals; }
            return snap;
        }

        /// <summary>Floating damage and healing numbers, fading ghosts for fallen units, and a banner when a Seal is claimed.</summary>
        private void PlayFeedback(RectTransform layer, BoardSnap before)
        {
            foreach (var unit in match.Units())
            {
                if (!before.Hp.TryGetValue(unit.Key, out int old) || unit.Hp == old) continue;
                if (!battlePieces.TryGetValue(unit.Key, out var rect) || !rect) continue;
                int delta = unit.Hp - old;
                StartCoroutine(FloatText(PopupLayer(), (delta > 0 ? "+" : "−") + Mathf.Abs(delta), delta > 0 ? AllySage : EnemyCopper, CenterAnchored(rect)));
            }
            var alive = new HashSet<int>(match.Units().Select(u => u.Key));
            int fallen = 0;
            foreach (var pair in before.At)
            {
                if (alive.Contains(pair.Key) || !before.Art.TryGetValue(pair.Key, out var art)) continue;
                StartCoroutine(Shake(7f));
                StartCoroutine(FallenGhost(layer, art, pair.Value));
                StartCoroutine(CauseTag(PopupLayer(), CauseFor(before, pair.Key), pair.Value, fallen++));
            }
            for (int side = 0; side < 2; side++)
            {
                int delta = match.Players[side].Hp - before.HeroHp[side];
                if (delta != 0 && heroBadges[side])
                {
                    var at = CenterAnchored(heroBadges[side]) + new Vector2(70, side == Me ? 20 : 40);
                    StartCoroutine(FloatText(PopupLayer(), (delta > 0 ? "+" : "−") + Mathf.Abs(delta), delta > 0 ? AllySage : EnemyCopper, at));
                    if (delta < 0) { UiSound("hero-hit"); StartCoroutine(Shake(Mathf.Min(16f, 5f + -delta * 1.5f))); }
                }
                if (match.Players[side].Seals > before.Seals[side])
                    StartCoroutine(DelayedBanner(layer, "Seal claimed", (side == Me ? "You hold" : "The enemy holds") + " the " + Lane(Mathf.Max(0, before.Contested)) + " lane",
                        side == Me ? AllySage : EnemyCopper, 1.0f, match.Round != before.Round ? 1.2f : 0f));
            }
        }

        /// <summary>Short decaying screen shake; skipped when reduce-motion is on.</summary>
        private float shakeEnergy;
        private bool shaking;
        private float shakeTick;

        /// <summary>
        /// Trauma-model shake: each hit adds trauma, the offset scales with trauma squared and decays smoothly. Only blows
        /// worth feeling shake the screen; ordinary landings and small effects pass through silently.
        /// </summary>
        private IEnumerator Shake(float magnitude)
        {
            if (reduceMotion || !shakeOn || stage == null || magnitude < 6f) yield break;
            shakeEnergy = Mathf.Min(1f, shakeEnergy + magnitude / 22f);
            if (shaking && Time.unscaledTime - shakeTick < .25f) yield break; // a stopped coroutine leaves the flag stale
            shaking = true;
            float t = 0f;
            while (stage != null && shakeEnergy > .01f)
            {
                t += Time.unscaledDeltaTime;
                shakeTick = Time.unscaledTime;
                float k = shakeEnergy * shakeEnergy;
                float nx = Mathf.PerlinNoise(t * 25f, 0f) * 2f - 1f, ny = Mathf.PerlinNoise(0f, t * 25f + 7f) * 2f - 1f, nr = Mathf.PerlinNoise(t * 19f, 11f) * 2f - 1f;
                stage.anchoredPosition = new Vector2(nx, ny) * 18f * k;
                stage.localRotation = Quaternion.Euler(0, 0, nr * 1.0f * k);
                shakeEnergy = Mathf.Max(0f, shakeEnergy - 1.6f * Time.unscaledDeltaTime);
                yield return null;
            }
            shakeEnergy = 0f;
            shaking = false;
            if (stage != null) { stage.anchoredPosition = Vector2.zero; stage.localRotation = Quaternion.identity; }
        }

        private bool shakeOn = true;

        private IEnumerator FloatText(RectTransform layer, string text, Color color, Vector2 at)
        {
            if (!layer) yield break;
            var holder = Box(layer, "Float", at.x - 90, -at.y - 36, 180, 72);
            var group = holder.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            // Bigger swings read bigger: the number grows with the amount (1 -> 44px, 9+ -> 68px).
            int amount = 0;
            foreach (char ch in text) if (ch >= '0' && ch <= '9') amount = amount * 10 + (ch - '0');
            int fontSize = 44 + Mathf.Clamp(amount, 1, 9) * 3;
            OutlinedText(holder, text, 0, 0, 180, 72, fontSize, color, true, TextAnchor.MiddleCenter, 30);
            float duration = reduceMotion ? .9f : 1.05f;
            for (float t = 0; t < duration && holder; t += Time.unscaledDeltaTime)
            {
                float k = t / duration;
                if (!reduceMotion)
                {
                    holder.anchoredPosition = new Vector2(at.x - 90, at.y + 36 + 70 * Mathf.Sin(k * Mathf.PI * .5f));
                    holder.localScale = Vector3.one * (k < .12f ? .6f + k / .12f * .55f : 1.15f - Mathf.Min(.15f, (k - .12f)));
                }
                group.alpha = k < .6f ? 1 : 1 - (k - .6f) / .4f;
                yield return null;
            }
            if (holder) Destroy(holder.gameObject);
        }

        /// <summary>A caption under a unit that just left the board, saying what removed it.</summary>
        private IEnumerator CauseTag(RectTransform layer, string text, Vector2 at, int index)
        {
            if (!layer) yield break;
            yield return new WaitForSecondsRealtime(.12f);
            if (!layer) yield break;
            float y = Mathf.Clamp(-at.y + 104f + index * 44f, 20f, 1030f);
            var holder = Box(layer, "Cause", Mathf.Clamp(at.x - 230f, 10f, 1920f - 470f), y, 460, 40);
            var group = holder.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            ColorBox(holder, "Plate", 0, 0, 460, 40, new Color(.04f, .06f, .09f, .9f));
            ColorBox(holder, "Accent", 0, 0, 5, 40, EnemyCopper);
            SafeText(holder, text, 16, 0, 436, 40, 20, White, true, TextAnchor.MiddleLeft, 12);
            const float hold = 2.3f, fade = .4f;
            for (float t = 0; t < hold + fade && holder; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.Clamp01(Mathf.Min(t / .15f, (hold + fade - t) / fade));
                yield return null;
            }
            if (holder) Destroy(holder.gameObject);
        }

        private IEnumerator FallenGhost(RectTransform layer, string art, Vector2 at)
        {
            if (!layer) yield break;
            var holder = Box(layer, "Fallen", at.x - TileW / 2f, -at.y - TileH / 2f, TileW, TileH);
            var group = holder.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            DrawBoardUnit(holder, art, 1f, Color.white);
            if (reduceMotion)
            {
                for (float t = 0; t < .4f && holder; t += Time.unscaledDeltaTime) { group.alpha = 1f - t / .4f; yield return null; }
                if (holder) Destroy(holder.gameObject);
                yield break;
            }
            SoundVaried("unit-death", .04f);
            // A white-hot silhouette flash on the figure itself (an additive copy of the art), held for a beat.
            var flashes = new List<RawImage>();
            var material = AdditiveVfxMaterial();
            if (material != null)
                foreach (var source in holder.GetComponentsInChildren<RawImage>())
                {
                    var copy = Instantiate(source.gameObject, source.transform.parent).GetComponent<RawImage>();
                    copy.material = material;
                    copy.color = new Color(1f, 1f, 1f, 0f);
                    copy.raycastTarget = false;
                    flashes.Add(copy);
                }
            for (float t = 0; t < .1f && holder; t += Time.unscaledDeltaTime) yield return null;
            for (float t = 0; t < .08f && holder; t += Time.unscaledDeltaTime)
            {
                foreach (var f in flashes) if (f) f.color = new Color(1f, 1f, 1f, Mathf.Clamp01(t / .04f));
                yield return null;
            }
            // Ash and embers lift off the figure as it dissolves away.
            var ash = new List<Spark>();
            StartCoroutine(RunSparks(ash, 1.2f));
            for (int i = 0; i < 26; i++)
                Emit(ash, layer, at + new Vector2(Random.Range(-TileW * .35f, TileW * .35f), Random.Range(-TileH * .3f, TileH * .25f)), new Vector2(Random.Range(-40f, 40f), Random.Range(50f, 170f)),
                    Random.Range(.6f, 1.1f), Random.Range(8f, 16f), 2f, i % 3 == 0 ? new Color(1f, .62f, .25f, .9f) : new Color(.55f, .5f, .46f, .8f), new Color(.2f, .18f, .16f, 0f));
            const float dissolve = .45f;
            for (float t = 0; t < dissolve && holder; t += Time.unscaledDeltaTime)
            {
                float k = t / dissolve;
                group.alpha = 1f - k * k;
                holder.localScale = new Vector3(1f - .06f * k, 1f - .1f * k, 1f);
                foreach (var f in flashes) if (f) f.color = new Color(1f, .7f, .4f, .6f * (1f - k) * (1f - k));
                yield return null;
            }
            if (holder) Destroy(holder.gameObject);
        }

        /// <summary>A copy of a played card that glides from the hand (or the enemy) to its lane and fades.</summary>
        private IEnumerator GhostFlight(RectTransform layer, Card card, Vector2 from, Vector2 to)
        {
            if (!layer || reduceMotion) yield break;
            const int w = 170;
            var ghost = PaperCard(card, 0, 0, w, 240, card.Cost, false, layer, false);
            var group = ghost.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            ghost.pivot = new Vector2(.5f, .5f);
            const float duration = .38f;
            for (float t = 0; t < duration && ghost; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0, 1, t / duration);
                ghost.anchoredPosition = Vector2.Lerp(from, to, k);
                ghost.localScale = Vector3.one * Mathf.Lerp(1.15f, .62f, k);
                ghost.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(k * Mathf.PI) * (from.x < to.x ? -6f : 6f));
                group.alpha = k < .7f ? 1 : 1 - (k - .7f) / .3f;
                yield return null;
            }
            if (ghost) Destroy(ghost.gameObject);
        }

        private IEnumerator DelayedBanner(RectTransform layer, string title, string subtitle, Color accent, float hold, float delay)
        {
            if (delay > 0) yield return new WaitForSecondsRealtime(delay);
            if (layer) ShowPhaseBanner(layer, title, subtitle, accent, hold);
        }

        /// <summary>Removes any floating text, ghosts or banners left on the effects layer (their coroutines were stopped).</summary>
        private void ClearEffects()
        {
            if (underFx)
                for (int i = underFx.childCount - 1; i >= 0; i--) Destroy(underFx.GetChild(i).gameObject);
            if (popLayer)
                for (int i = popLayer.childCount - 1; i >= 0; i--) Destroy(popLayer.GetChild(i).gameObject);
            if (!fxLayer) return;
            for (int i = fxLayer.childCount - 1; i >= 0; i--) Destroy(fxLayer.GetChild(i).gameObject);
        }
    }
}
