using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Wolfsun
{
    /// <summary>Drag a hand card onto a highlighted lane or target. Click-to-select still works; this is the faster path.</summary>
    public sealed partial class Game
    {
        private readonly RectTransform[] laneZones = new RectTransform[2];
        private readonly Dictionary<int, RectTransform> handPoints = new Dictionary<int, RectTransform>();
        private readonly List<(Move Move, RectTransform Area, Image Glow)> dragTargets = new List<(Move, RectTransform, Image)>();
        private RectTransform dragLayer, carriedCard, dragArrow;
        private int dragPointer = int.MinValue;
        private Move dropMove;
        private CanvasGroup dragSource;

        private static Vector2 PointerInRoot(RectTransform root, PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, e.position, null, out Vector2 local);
            return new Vector2(local.x, -local.y); // x right, y down: matches Box coordinates
        }

        private void BindCardDrag(RectTransform area, int slot)
        {
            var relay = Ensure<PointerRelay>(area.gameObject);
            relay.BeginDrag = e => BeginHandDrag(area, slot, e);
            relay.Drag = e => ContinueHandDrag(e);
            relay.EndDrag = e => EndHandDrag(e);
        }

        /// <summary>An unplayable card shakes, says why, and settles back instead of silently ignoring the drag.</summary>
        private void DenyCard(RectTransform card, int slot)
        {
            UiSound("deny");
            var hand = match.Players[Me].Hand;
            if (slot < hand.Count)
            {
                var def = Catalog.Get(hand[slot]);
                int cost = match.Cost(Me, def), have = match.Players[Me].Charge;
                Callout(cost > have ? "Needs " + cost + " Charge (you have " + have + ")" : "No legal target for " + def.Name, EnemyCopper);
            }
            if (!reduceMotion && card) StartCoroutine(ShakeCard(card));
        }

        private IEnumerator ShakeCard(RectTransform card)
        {
            const float duration = .24f;
            Vector2 home = card.anchoredPosition;
            for (float t = 0; t < duration && card; t += Time.unscaledDeltaTime)
            {
                float k = t / duration;
                card.anchoredPosition = home + new Vector2(Mathf.Sin(k * Mathf.PI * 6f) * 6f * (1f - k * .5f), 0f);
                yield return null;
            }
            if (card) card.anchoredPosition = home;
        }

        private void BeginHandDrag(RectTransform source, int slot, PointerEventData e)
        {
            if (!canAct || presenting || dragLayer != null) return;
            var options = match.Legal(Me).Where(m => m.Kind == ActionKind.Play && m.Slot == slot).ToArray();
            if (options.Length == 0) { DenyCard(source, slot); return; }
            ClearCardPreview();
            dragPointer = e.pointerId;
            dragTargets.Clear();
            dragLayer = Box(root, "Drag layer", 0, 0, 1920, 1080);
            dragSource = Ensure<CanvasGroup>(source.gameObject);
            dragSource.alpha = .25f;
            foreach (var move in options)
            {
                if (move.Target != 0 && battlePieces.TryGetValue(move.Target, out var tile) && tile)
                {
                    var c = RootCenter(tile);
                    var box = ColorBox(dragLayer, "Target", c.x - tile.rect.width / 2f, c.y - tile.rect.height / 2f, tile.rect.width, tile.rect.height, new Color(1, .8f, .4f, .22f));
                    TargetBrackets(box, tile.rect.width, tile.rect.height);
                    dragTargets.Add((move, box, box.GetComponent<Image>()));
                }
                else if (move.Target == 0 && move.Lane >= 0)
                {
                    var box = ColorBox(dragLayer, "Lane", LaneX[move.Lane], AllyRowY - 8, LaneWidth, AllySiteY + 48 - AllyRowY, new Color(1f, .9f, .62f, .05f));
                    // The unit's landing slot: an oval ghost at the centre of the row where it will stand.
                    // Named apart from the hand-index parameter `slot` (CS0136).
                    var landingSlot = Box(box, "Slot", LaneWidth / 2f - 95f, 36f, 190f, 150f);
                    TargetBrackets(landingSlot, 190f, 150f);
                    dragTargets.Add((move, box, box.GetComponent<Image>()));
                }
                else if (move.Target == 0 && move.Lane < 0)
                {
                    // Untargeted: dropping anywhere on the table plays it.
                    dropMove = move;
                }
            }
            var card = Catalog.Get(match.Players[Me].Hand[slot]);
            carriedCard = PaperCard(card, 0, 0, 190, 270, match.Cost(Me, card), true, dragLayer, false);
            carriedCard.pivot = new Vector2(.5f, .5f);
            var at = PointerInRoot(root, e);
            carriedCard.anchoredPosition = new Vector2(at.x, -at.y);
            lastDragAt = at;
            UiSound("card-select");
        }

        private Vector2 lastDragAt;

        private void ContinueHandDrag(PointerEventData e)
        {
            if (dragLayer == null || e.pointerId != dragPointer) return;
            lastDragAt = PointerInRoot(root, e);
            RefreshDrag();
        }

        /// <summary>Four corner brackets around a legal target: tight to the tile, no filled circle in the middle of the art.</summary>
        /// <summary>Marks a drop target with an oval ring (not corner brackets or a box) sized to the figure it surrounds.</summary>
        private void TargetBrackets(RectTransform box, float w, float h)
        {
            EnsureOvals();
            float rw = Mathf.Min(w * .96f, h * 1.05f), rh = Mathf.Min(h * .74f, rw * .86f);
            if (Mathf.Abs(w - h) < 8f) { rw = w * .92f; rh = h * .92f; }
            var ring = Box(box, "Edge", (w - rw) / 2f, (h - rh) / 2f + h * .06f, rw, rh).gameObject.AddComponent<Image>();
            ring.sprite = ovalRim;
            ring.color = new Color(1f, .86f, .5f, .9f);
            ring.raycastTarget = false;
        }

        private static Color BaseGlow(Move move) =>
            move.Kind == ActionKind.Attack ? new Color(1f, .4f, .32f, .26f)
            : move.Kind == ActionKind.March ? new Color(.6f, .8f, 1f, .16f)
            : move.Target != 0 ? new Color(1f, .8f, .4f, .24f) : new Color(1f, .9f, .62f, .16f);

        /// <summary>Runs every frame while dragging: moves the carried card or aim chain and pulses every legal target.</summary>
        private void RefreshDrag()
        {
            if (dragLayer == null) return;
            var at = lastDragAt;
            if (carriedCard != null) carriedCard.anchoredPosition = new Vector2(at.x, -at.y);
            var hit = DropTargetAt(at);
            float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * 5f);
            foreach (var target in dragTargets)
            {
                if (!target.Glow) continue;
                var c = BaseGlow(target.Move);
                bool hovered = hit != null && target.Move == hit;
                bool piece = target.Move.Target != 0;
                c.a = hovered ? (piece ? .16f : .3f) : c.a * (piece ? .22f : 1f) * (.75f + .5f * pulse);
                var edge = new Color(c.r, c.g, c.b, hovered ? 1f : .5f + .35f * pulse);
                // Targets that are units or the Bastion are marked by their corner brackets only; nothing tints the art.
                if (piece || target.Area.name == "Bastion") c.a = 0f;
                target.Glow.color = c;
                foreach (var img in target.Area.GetComponentsInChildren<Image>(true))
                    if (img.name == "Edge") img.color = edge;
            }
            if (dragArrow != null) AimArrow(at, hit);
        }

        private Move DropTargetAt(Vector2 at)
        {
            // Units and sites win over lane zones so targeted cards can be dropped on a creature in a lane.
            foreach (var target in dragTargets.Where(t => t.Move.Target != 0))
                if (Contains(target.Area, at)) return target.Move;
            foreach (var target in dragTargets.Where(t => t.Move.Target == 0))
                if (Contains(target.Area, at)) return target.Move;
            if (dropMove != null && at.y < 780 && at.y > 150 && at.x > 290 && at.x < 1630) return dropMove;
            return null;
        }

        private bool Contains(RectTransform rect, Vector2 at)
        {
            if (!rect) return false;
            var c = RootCenter(rect);
            return Mathf.Abs(at.x - c.x) <= rect.rect.width / 2f && Mathf.Abs(at.y - c.y) <= rect.rect.height / 2f;
        }

        private void EndHandDrag(PointerEventData e)
        {
            if (dragLayer == null || e.pointerId != dragPointer) return;
            var at = PointerInRoot(root, e);
            var move = DropTargetAt(at);
            if (dragSource) dragSource.alpha = 1f;
            CancelDrag();
            if (move != null) CommitMove(move);
            else UiSound("deny");
        }

        private void CancelDrag()
        {
            if (dragSource) dragSource.alpha = 1f;
            dragSource = null;
            if (dragLayer) { Destroy(dragLayer.gameObject); dragLayer = null; }
            carriedCard = null;
            dragArrow = null;
            dragPointer = int.MinValue;
            dropMove = null;
            dragTargets.Clear();
        }

        // ---------------------------------------------------------------- unit attack / march

        private Vector2 arrowFrom;

        private void BindUnitDrag(RectTransform tile, Piece unit)
        {
            var relay = Ensure<PointerRelay>(tile.gameObject);
            relay.BeginDrag = e => BeginUnitDrag(tile, unit, e);
            relay.Drag = e => ContinueHandDrag(e);
            relay.EndDrag = e => EndHandDrag(e);
        }

        private void BeginUnitDrag(RectTransform tile, Piece unit, PointerEventData e)
        {
            if (!canAct || presenting || dragLayer != null) return;
            var options = match.Legal(Me).Where(m => (m.Kind == ActionKind.Attack || m.Kind == ActionKind.March) && m.Slot == unit.Key).ToArray();
            if (options.Length == 0) { UiSound("deny"); return; }
            ClearCardPreview();
            dragPointer = e.pointerId;
            dragTargets.Clear();
            dropMove = null;
            dragLayer = Box(root, "Drag layer", 0, 0, 1920, 1080);
            foreach (var move in options)
            {
                if (move.Target != 0 && battlePieces.TryGetValue(move.Target, out var victim) && victim)
                {
                    var c = RootCenter(victim);
                    var box = ColorBox(dragLayer, "Target", c.x - victim.rect.width / 2f, c.y - victim.rect.height / 2f, victim.rect.width, victim.rect.height, new Color(1, .45f, .35f, 0f));
                    TargetBrackets(box, victim.rect.width, victim.rect.height);
                    dragTargets.Add((move, box, box.GetComponent<Image>()));
                }
                else if (move.Kind == ActionKind.Attack && move.Target == 0 && heroBadges[Foe])
                {
                    var c = RootCenter(heroBadges[Foe]);
                    var box = ColorBox(dragLayer, "Bastion", c.x - 100, c.y - 120, 200, 200, new Color(1, .45f, .35f, 0f));
                    TargetBrackets(box, 200, 200);
                    dragTargets.Add((move, box, box.GetComponent<Image>()));
                }
                else if (move.Kind == ActionKind.March && move.Lane >= 0)
                {
                    var box = ColorBox(dragLayer, "March", LaneX[move.Lane], AllyRowY - 8, LaneWidth, AllySiteY + 48 - AllyRowY, new Color(.6f, .8f, 1f, .14f));
                    dragTargets.Add((move, box, box.GetComponent<Image>()));
                }
            }
            // Enemies that cannot be attacked (behind a Guard) fade back so legal targets stand out.
            if (options.Any(m => m.Kind == ActionKind.Attack && m.Target != 0))
                foreach (var foe in match.Units(Foe))
                    if (!options.Any(m => m.Target == foe.Key) && battlePieces.TryGetValue(foe.Key, out var cover) && cover)
                    {
                        var cc = RootCenter(cover);
                        var veil = ColorBox(dragLayer, "Blocked", cc.x - cover.rect.width / 2f, cc.y - cover.rect.height / 2f, cover.rect.width, cover.rect.height, new Color(0, 0, 0, .42f));
                        var why = SafeText(veil, "Guarded", 0, cover.rect.height / 2f - 14, cover.rect.width, 28, 17, Quiet, true, TextAnchor.MiddleCenter, 10);
                        why.raycastTarget = false;
                        veil.GetComponent<Image>().raycastTarget = false;
                    }
            arrowFrom = RootCenter(tile);
            var mark = ColorBox(dragLayer, "Attacker", arrowFrom.x - tile.rect.width / 2f, arrowFrom.y - tile.rect.height / 2f, tile.rect.width, tile.rect.height, new Color(0, 0, 0, 0));
            TargetBrackets(mark, tile.rect.width, tile.rect.height);
            dragArrow = Box(dragLayer, "Aim", 0, 0, 1, 1);
            aimDots.Clear();
            for (int i = 0; i < AimDotCount; i++)
            {
                var dot = Pic(dragArrow, "Gen/Shadow", 0, 0, 20, 20, Gold);
                dot.raycastTarget = false;
                dot.rectTransform.pivot = new Vector2(.5f, .5f);
                aimDots.Add(dot.rectTransform);
            }
            // A clean chevron arrowhead (two bars) and a quiet target ring.
            aimWings[0] = Bar(dragArrow, Vector2.zero, new Vector2(40f, 0f), 10f, Gold);
            aimWings[1] = Bar(dragArrow, Vector2.zero, new Vector2(40f, 0f), 10f, Gold);
            aimHead = Pic(dragArrow, Foundry + "TargetNode", 0, 0, 96, 96, Gold).rectTransform;
            aimHead.pivot = new Vector2(.5f, .5f);
            aimHead.GetComponent<RawImage>().raycastTarget = false;
            aimTip = Box(dragArrow, "Preview", 0, 0, 260, 40);
            var pill = ColorBox(aimTip, "pill", 0, 0, 260, 40, new Color(.05f, .07f, .1f, .88f));
            pill.GetComponent<Image>().raycastTarget = false;
            aimTipText = SafeText(aimTip, "", 0, 0, 260, 40, 19, White, true, TextAnchor.MiddleCenter, 12);
            aimTipText.raycastTarget = false;
            aimAttacker = unit;
            lastDragAt = PointerInRoot(root, e);
            RefreshDrag();
            UiSound("card-select");
        }

        private const int AimDotCount = 14;
        private readonly List<RectTransform> aimDots = new List<RectTransform>();
        private readonly RectTransform[] aimWings = new RectTransform[2];
        private RectTransform aimHead, aimTip;
        private Text aimTipText;
        private Piece aimAttacker;

        /// <summary>Outcome of the attack being aimed: damage dealt, whether it kills, and what comes back.</summary>
        private void UpdateAimPreview(Vector2 end, Move hit)
        {
            if (!aimTip) return;
            bool show = hit != null && hit.Kind == ActionKind.Attack && aimAttacker != null;
            aimTip.gameObject.SetActive(show);
            if (!show) return;
            string line;
            Color tone = White;
            if (hit.Target == 0) line = "Strike the Bastion  −" + aimAttacker.Attack;
            else
            {
                var foe = match.Find(hit.Target);
                if (foe == null) { aimTip.gameObject.SetActive(false); return; }
                bool kills = !foe.Shield && aimAttacker.Attack >= foe.Hp;
                int back = foe.Attack;
                bool dies = !aimAttacker.Shield && back >= aimAttacker.Hp;
                string dealt = foe.Shield ? "breaks Ward" : (kills ? "kills" : "deals " + aimAttacker.Attack);
                line = dealt + (back > 0 ? "  ·  " + (dies ? "dies" : "takes " + back) : "");
                tone = kills && !dies ? AllySage : dies && !kills ? EnemyCopper : White;
            }
            aimTipText.text = line;
            aimTipText.color = tone;
            aimTip.anchoredPosition = new Vector2(Mathf.Clamp(end.x - 130, 8, 1920 - 268), -Mathf.Max(8f, end.y - 150f));
        }

        /// <summary>
        /// A single clean arc of evenly spaced beads ending in a chevron. It snaps its tip to a valid target, which
        /// gets a soft pulsing ring; the colour reads red for an attack, blue for a march and gold otherwise.
        /// </summary>
        private Move lastAimHit;

        private void AimArrow(Vector2 at, Move hit)
        {
            if (!dragArrow || aimHead == null) return;
            Vector2 end = at;
            if (hit != null)
                foreach (var target in dragTargets)
                    if (target.Move == hit && target.Area) { end = RootCenter(target.Area); break; }
            if (hit != lastAimHit) { if (hit != null) SoundVaried("target-confirm", .03f); lastAimHit = hit; }
            Vector2 start = arrowFrom;
            float distance = (end - start).magnitude;
            Vector2 control = (start + end) * .5f + new Vector2(0, -Mathf.Min(120f, distance * .22f));
            Color tint = hit == null ? new Color(Gold.r, Gold.g, Gold.b, .9f)
                : hit.Kind == ActionKind.Attack ? new Color(1f, .36f, .3f, 1f) : new Color(.6f, .9f, 1f, 1f);
            Vector2 last = start;
            for (int i = 0; i < aimDots.Count; i++)
            {
                // Beads drift toward the target; locking on is felt as a soft click.
                float t = Mathf.Clamp01((i + Mathf.Repeat(Time.unscaledTime * 1.5f, 1f)) / aimDots.Count);
                Vector2 p = (1 - t) * (1 - t) * start + 2 * (1 - t) * t * control + t * t * end;
                var dot = aimDots[i];
                dot.anchoredPosition = new Vector2(p.x, -p.y);
                dot.sizeDelta = Vector2.one * Mathf.Lerp(14f, 22f, t);
                var image = dot.GetComponent<RawImage>();
                if (image) image.color = new Color(tint.r, tint.g, tint.b, Mathf.Lerp(.3f, .95f, t));
                last = p;
            }
            Vector2 dir = (end - last).sqrMagnitude > .01f ? (end - last).normalized : Vector2.up;
            float baseAngle = Mathf.Atan2(-dir.y, dir.x) * Mathf.Rad2Deg; // anchored space is y-up, root space is y-down
            for (int i = 0; i < 2; i++)
            {
                var wing = aimWings[i];
                if (!wing) continue;
                wing.anchoredPosition = new Vector2(end.x, -end.y);
                wing.localRotation = Quaternion.Euler(0, 0, baseAngle + 180f + (i == 0 ? 32f : -32f));
                var image = wing.GetComponent<Image>();
                if (image) image.color = tint;
            }
            UpdateAimPreview(end, hit);
            bool locked = hit != null;
            aimHead.anchoredPosition = new Vector2(end.x, -end.y);
            aimHead.localScale = Vector3.one * (locked ? 1f + .05f * Mathf.Sin(Time.unscaledTime * 7f) : .0f);
            var headImage = aimHead.GetComponent<RawImage>();
            if (headImage) headImage.color = new Color(tint.r, tint.g, tint.b, locked ? .9f : 0f);
        }
    }
}
