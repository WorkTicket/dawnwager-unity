using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Wolfsun
{
    /// <summary>
    /// The battle table. Interaction is click-to-select: pick a hand card, unit or hero power, then click a highlighted
    /// lane header, unit, site or Bastion. Every legal choice comes straight from Match.Legal.
    /// </summary>
    public sealed partial class Game
    {
        private static readonly Color Slate = new Color32(17, 24, 35, 247);
        private static readonly Color Edge = new Color32(117, 96, 78, 220);
        private static readonly Color Brass = new Color32(232, 188, 112, 255);
        private static readonly Color Parchment = new Color32(230, 221, 199, 255);
        private static readonly Color DarkInk = new Color32(47, 40, 32, 255);
        private static readonly Color EnemyCopper = new Color32(225, 151, 129, 255);
        private static readonly Color AllySage = new Color32(180, 211, 193, 255);
        private static readonly Color Quiet = new Color32(179, 188, 180, 255);

        private static readonly int[] LaneX = { 300, 1040 };
        private readonly Dictionary<int, RectTransform> battlePieces = new Dictionary<int, RectTransform>();
        private readonly RectTransform[] heroBadges = new RectTransform[2];
        private bool showRules, presenting, reduceMotion, canAct;
        private const int TableY = 158;
        private const int LaneWidth = 580;
        private const float HandBaseY = 777f;
        private const int HandCardW = 204;
        private const int HandCardH = 289;
        private const int TileW = 176, TileH = 220;
        private const float EnemyRowY = 302f, AllyRowY = 530f, EnemySiteY = 262f, AllySiteY = 744f;
        private const float EnemyFoot = 478f, AllyFoot = 742f, EnemyScale = .9f, AllyScale = 1f;

        private static float RowY(int side) => side != Me ? EnemyRowY : AllyRowY;
        private static float SlotCx(int lane, int index) => LaneX[lane] + 26 + (LaneWidth - 52) / 3f * (index + .5f);
        private Vector2 LanePoint(int side, int lane) => new Vector2(LaneX[lane] + LaneWidth / 2f, -(RowY(side) + TileH / 2f));

        private void Battle()
        {
            if (match == null) { page = Page.Home; UpdateBackdrop(); Home(); return; }
            MountBattleLayers();
            battlePieces.Clear();
            bool live = match.Winner < 0 && !match.Opening;
            canAct = live && match.Turn == Me && !ai && !presenting && !onlineAwaiting;
            var legal = live && match.Turn == Me ? match.Legal(Me) : new List<Move>();
            if (!canAct && !match.Opening) { choosing = false; selected = ActionKind.Pass; cursor = -1; }
            var choices = PresentMoves(legal);

            Gradient(Table, "Vignette top", 0, 0, 1920, 220, new Color(.016f, .024f, .04f, .55f), new Color(.016f, .024f, .04f, 0f), true);
            Gradient(Table, "Tray fade", 0, 760, 1920, 320, new Color(.016f, .024f, .04f, 0f), new Color(.016f, .024f, .04f, .9f), true);

            DrawEnemyHand();
            DrawPiles();
            BoardLane(0, choices);
            BoardLane(1, choices);
            PlayerBadge(Foe, 108, activeCampaignBattle >= 0 ? Campaign.FoeName(chapter, activeCampaignBattle) :
                Hero.Info(match.Players[Foe].Hero).Name, choices);
            PlayerBadge(Me, 420, Hero.Info(match.Players[Me].Hero).Name, choices);
            DrawChargeRow();
            DrawHeroPower();
            DrawLeftHud();
            DrawPlayHistory();
            if (!match.Opening) DrawHand(legal);
            if (!match.Opening) DrawControls(legal, choices);
            DrawGuideLine(legal);
            DrawTurnClock();
            DrawPlayConfirm();
            if (match.Opening) OpeningPanel();
            if (tutorialMatch) DrawTutorialCoach();
        }

        // ---------------------------------------------------------------- left HUD (text only)

        private void DrawLeftHud()
        {
            TextLink("Menu", 40, 20, 200, 34, 22, new Color32(207, 213, 216, 255), () => { settings = true; UiSound("open"); Render(); });
            TextLink("Rules", 40, 54, 200, 32, 18, Muted, () => OpenRules(), false);
            // One quiet panel holds the match state top to bottom: round, seals, turn (with the clock), prophecy, then the last events.
            ChromePanel(Hud, "Match panel", 24, 100, 282, 600, "Panel");
            SafeText(Hud, "ROUND", 40, 112, 250, 24, 18, Quiet, true, TextAnchor.MiddleLeft, 18);
            OutlinedText(Hud, Mathf.Max(1, match.Round).ToString(), 40, 134, 250, 62, 52, Gold, true, TextAnchor.MiddleLeft, 30);
            OutlinedText(Hud, "Seals   " + match.Players[Me].Seals + " – " + match.Players[Foe].Seals + "   of 6", 40, 202, 250, 36, 26, White, true, TextAnchor.MiddleLeft, 18);
            OutlinedText(Hud, "Bastion  " + match.Players[Me].Hp + " – " + match.Players[Foe].Hp, 40, 238, 250, 36, 26, White, true, TextAnchor.MiddleLeft, 18);
            SafeText(Hud, "Win: 6 Seals, or break the Bastion", 40, 272, 250, 26, 18, Quiet, false, TextAnchor.MiddleLeft, 14);
            ColorBox(Hud, "Rule 1", 40, 306, 250, 1, new Color(1, 1, 1, .14f));
            if (match.Winner < 0 && !match.Opening)
                OutlinedText(Hud, match.Turn == Me ? "Your turn" : "Enemy turn", 40, 314, 250, 40, 28, match.Turn == Me ? AllySage : EnemyCopper, true, TextAnchor.MiddleLeft, 22);
            ColorBox(Hud, "Rule 2", 40, 416, 250, 1, new Color(1, 1, 1, .14f));
            var fresh = match.Prophecies.FirstOrDefault(p => !p.Spent);
            string line = fresh == null ? "All prophecies spent" : (match.Round == fresh.Round ? "Prophecy now" : "Prophecy, round " + fresh.Round);
            var note = SafeText(Hud, line + (fresh != null ? "\n" + fresh.Card.Name : "") +
                "\n" + (match.Contested < 0 ? "No contested lane" : Lane(match.Contested) + " lane contested"), 40, 424, 250, 96, 22, Muted, false, TextAnchor.UpperLeft, 22);
            if (fresh != null)
            {
                string id = fresh.Card.Id;
                Click(note.rectTransform, () => { inspected = id; UiSound("open"); Render(); }, true, note).transition = Selectable.Transition.None;
                BindPreview(note.rectTransform, id, null);
            }
            ColorBox(Hud, "Rule 3", 40, 526, 250, 1, new Color(1, 1, 1, .14f));
            var lines = match.Log.Skip(Mathf.Max(0, match.Log.Count - 3)).Select(b => b.Text).ToArray();
            for (int i = 0; i < lines.Length; i++)
                SafeText(Hud, lines[i], 40, 534 + i * 54, 250, 50, 22, i == lines.Length - 1 ? White : Muted, false, TextAnchor.UpperLeft, 22);
        }

        // ---------------------------------------------------------------- lanes (text labels only)

        private void BoardLane(int lane, Move[] choices)
        {
            int lx = LaneX[lane];
            bool contested = match.Contested == lane;
            int mine = match.SealPower(Me, lane), theirs = match.SealPower(Foe, lane);
            var lead = mine > theirs ? AllySage : mine < theirs ? EnemyCopper : Muted;
            var zone = choices.FirstOrDefault(m => m.Target == 0 && m.Lane == lane && m.Kind != ActionKind.Attack);
            // The lane is a lit zone: tinted by who is ahead, edged in gold when contested, with the Seal totals as the biggest numbers on screen.
            var zoneTint = mine > theirs ? AllySage : mine < theirs ? EnemyCopper : new Color(.75f, .8f, .85f, 1f);
            const float zoneTop = 162f, zoneH = 622f;
            // Minimalist lane: a quiet dark surface, hairline edges that light up only when the lane matters, and a divider between the two rows.
            Gradient(Table, "Lane body " + lane, lx, zoneTop, LaneWidth, zoneH, new Color(.06f, .08f, .11f, .5f), new Color(.04f, .05f, .08f, .62f), true);
            if (zone != null || contested)
                ColorBox(Table, "Lane tint " + lane, lx, zoneTop, LaneWidth, zoneH, new Color(zoneTint.r, zoneTint.g, zoneTint.b, zone != null ? .12f : .06f));
            Color rule = zone != null ? new Color(.62f, 1f, .72f, .9f) : contested ? new Color(1f, .84f, .42f, .85f) : new Color(1f, 1f, 1f, .14f);
            float et = zone != null || contested ? 2f : 1f;
            ColorBox(Table, "Lane edge t", lx, zoneTop, LaneWidth, et, rule);
            ColorBox(Table, "Lane edge b", lx, zoneTop + zoneH - et, LaneWidth, et, rule);
            ColorBox(Table, "Lane edge l", lx, zoneTop, et, zoneH, rule);
            ColorBox(Table, "Lane edge r", lx + LaneWidth - et, zoneTop, et, zoneH, rule);
            ColorBox(Table, "Lane divider " + lane, lx + 40, zoneTop + zoneH * .5f, LaneWidth - 80, 1, new Color(1f, 1f, 1f, .08f));
            ColorBox(Table, "Lane header rule " + lane, lx + 16, zoneTop + 84, LaneWidth - 32, 1, new Color(1f, 1f, 1f, .1f));
            OutlinedText(Table, Lane(lane).ToUpperInvariant() + (contested ? "  ·  CONTESTED" : ""), lx + 130, zoneTop + 8, LaneWidth - 260, 30, 22, contested ? Gold : new Color32(228, 232, 234, 255), true, TextAnchor.MiddleCenter, 18);
            DrawSealSocket(lx + 24, zoneTop + 8, mine, mine >= theirs && mine > 0 ? AllySage : White);
            DrawSealSocket(lx + LaneWidth - 76, zoneTop + 8, theirs, theirs >= mine && theirs > 0 ? EnemyCopper : White);
            SafeText(Table, "YOU", lx + 10, zoneTop + 58, 80, 22, 18, Muted, true, TextAnchor.MiddleCenter, 18);
            SafeText(Table, "FOE", lx + LaneWidth - 90, zoneTop + 58, 80, 22, 18, Muted, true, TextAnchor.MiddleCenter, 18);
            var site0 = match.Board.FirstOrDefault(p => p.Card.Kind == Kind.Site && p.Lane == lane && p.Side == Me);
            var site1 = match.Board.FirstOrDefault(p => p.Card.Kind == Kind.Site && p.Lane == lane && p.Side != Me);
            if (contested)
            {
                int winner = mine == theirs ? -1 : mine > theirs ? 0 : 1;
                bool holds = winner >= 0 && match.Units(winner, lane).Any();
                string forecast = holds ? (winner == 0 ? "Round end: you claim a Seal" : "Round end: foe claims a Seal") : "Round end: no Seal yet";
                OutlinedText(Table, forecast, lx + 130, zoneTop + 42, LaneWidth - 260, 44, 22, holds ? (winner == 0 ? AllySage : EnemyCopper) : Muted, false, TextAnchor.MiddleCenter, 16, true);
            }
            // Open-lane cues: a lane with no defenders is where the Bastion can be struck, so say so in plain words on the empty row.
            bool myUnits = match.Units(Me, lane).Any(), foeUnits = match.Units(1 - Me, lane).Any();
            float rowH = (zoneH * .5f - 90f);
            if (myUnits && !foeUnits)
                OutlinedText(Table, "OPEN LANE\nYour units can strike the Bastion", lx + 40, zoneTop + 90 + rowH * .5f - 34, LaneWidth - 80, 68, 22, AllySage, false, TextAnchor.MiddleCenter, 18, true);
            else if (foeUnits && !myUnits)
                OutlinedText(Table, "NO DEFENDERS\nThe foe can strike your Bastion", lx + 40, zoneTop + zoneH * .5f + 8 + rowH * .5f - 34, LaneWidth - 80, 68, 22, EnemyCopper, false, TextAnchor.MiddleCenter, 18, true);
            if (zone != null)
            {
                string verb = zone.Kind == ActionKind.March ? "March " : zone.Kind == ActionKind.Power ? "Invoke in " : "Play in ";
                string arrow = zone.Kind == ActionKind.March ? (lane == 0 ? "◀ " : "") : "▶ ";
                string arrowEnd = zone.Kind == ActionKind.March && lane != 0 ? " ▶" : "";
                TableButton(arrow + verb + Lane(lane) + arrowEnd, lx + (LaneWidth - 340) / 2f, 118, 340, 46, () => CommitMove(zone), true, true);
                // The whole lane is a click target (behind the units), so the card can be placed from where the player is looking.
                var field = ColorBox(Table, "Lane target " + lane, lx, 254, LaneWidth, 530, new Color(1f, .9f, .62f, .004f), true);
                Click(field, () => CommitMove(zone)).transition = Selectable.Transition.None;
            }
            for (int side = 1; side >= 0; side--)
            {
                float foot = side != Me ? EnemyFoot : AllyFoot, sc = side != Me ? EnemyScale : AllyScale;
                var units = match.Units(side, lane).ToList();
                for (int i = 0; i < units.Count && i < 3; i++)
                    UnitTile(Table, units[i], SlotCx(lane, i), foot, sc, choices);
                DrawSite(side == Me ? site0 : site1, lx + (LaneWidth - 360) / 2f, side != Me ? EnemySiteY : AllySiteY, choices);
            }
        }

        private void DrawSealSocket(float x, float y, int power, Color color)
        {
            const float ring = 52f;
            var pic = Pic(Table, Foundry + "DropRing", x, y, ring, ring, color);
            if (pic) pic.raycastTarget = false;
            var num = OutlinedText(Table, power.ToString(), x, y + 4f, ring, 44f, 32, color, true, TextAnchor.MiddleCenter, 24);
            num.verticalOverflow = VerticalWrapMode.Overflow;
            num.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        private void DrawSite(Piece site, float x, float y, Move[] choices)
        {
            if (site == null) return;
            const float w = 360, h = 34;
            bool target = choices.Any(m => m.Target == site.Key);
            var strip = ChromePanel(Table, site.Card.Name, x, y, w, h, target ? "PanelGold" : "Panel");
            battlePieces[site.Key] = strip;
            string portrait = "BoardPortraits/" + site.Card.Id;
            bool hasPortrait = Texture(portrait) != null;
            if (hasPortrait) Pic(strip, portrait, 5, 1, h - 2, h - 2);
            float inset = hasPortrait ? h + 8 : 14;
            SafeText(strip, "Site · " + site.Card.Name + " — " + CompactRules(RulesText.Describe(site.Card)), inset, 0, w - inset - 14, h, 18, target ? Gold : White, false, TextAnchor.MiddleLeft, 14);
            CardTarget(strip, site.Card.Id, target ? (Action)(() => CommitMove(choices.First(m => m.Target == site.Key))) : null, false, site);
        }

        private string UnitArt(string id)
        {
            string portrait = "BoardPortraits/" + id;
            if (Texture(portrait) != null) return portrait;
            if (Hero.All.Any(hero => hero.Id == id)) return "Heroes/" + id;
            return "Units/" + id;
        }

        private void DrawBoardUnit(Transform parent, string art, float scale, Color tint)
        {
            if (art.StartsWith("BoardPortraits/", StringComparison.Ordinal) && PortraitBounds.TryGetValue(art, out var pb) && Texture(art) != null)
            {
                // Fit the painted figure itself (not the transparent square around it) and stand it on the nameplate:
                // the lowest opaque pixel lands just behind the plate so feet and robes are grounded, never floating.
                float bw = pb[2] - pb[0] + 1, bh = pb[3] - pb[1] + 1;
                // Width is capped inside the medallion so wide figures never swallow the oval and every unit shows the same frame.
                float s = Mathf.Min((TileW - 40) * scale / bw, 186 * scale / bh);
                float left = TileW * scale / 2f - (pb[0] + pb[2] + 1) / 2f * s;
                float top = 190 * scale - (pb[3] + 1) * s;
                var figure = Picture(parent, art, left, top, 320f * s, 320f * s, tint);
                figure.raycastTarget = false;
            }
            else if (art.StartsWith("BoardPortraits/", StringComparison.Ordinal))
                FitSafe(parent, art, 6 * scale, 0, (TileW - 12) * scale, 176 * scale, tint);
            else
                CutFit(parent, art, TileW * scale, 184 * scale, tint);
        }

        private void UnitTile(Transform parent, Piece unit, float cx, float foot, float sc, Move[] choices)
        {
            float tx = cx - 88 * sc, ty = foot - 200 * sc + 4;
            var tile = Box(parent, unit.Card.Name + " " + unit.Key, tx, ty, TileW * sc, TileH * sc);
            battlePieces[unit.Key] = tile;
            bool mine = unit.Side == Me;
            bool target = choices.Any(m => m.Target == unit.Key);
            bool picked = choosing && selected == ActionKind.Attack && cursor == unit.Key;
            bool ready = mine && canAct && !unit.Spent && !choosing;
            bool blocked = !mine && !target && choosing && selected == ActionKind.Attack && choices.Any(m => m.Kind == ActionKind.Attack && m.Target != 0);
            Color tint = blocked ? new Color(.45f, .45f, .5f, 1f) : unit.Spent ? new Color(.62f, .62f, .68f, 1f) : Color.white;
            Color glow = target ? (mine ? AllySage : EnemyCopper) : picked ? Gold : new Color(1f, .88f, .5f, 1f);
            // Soft ground shadow, warmed when the unit can act.
            Shade(tile, -12 * sc, 176 * sc - 4, 200 * sc, 46 * sc, new Color(0, 0, 0, .75f));
            if (picked || target || ready) Shade(tile, -4 * sc, 150 * sc, 184 * sc, 52 * sc, new Color(glow.r, glow.g, glow.b, target || picked ? .85f : .8f));
            string portrait = UnitArt(unit.Card.Id);
            if (portrait.StartsWith("BoardPortraits/", StringComparison.Ordinal))
                UnitMedallion(tile, unit.Card.Id, mine, sc, tint);
            FitSafe(tile, Foundry + "UnitTerrain", 8 * sc, 176 * sc, (TileW - 16) * sc, 20 * sc, tint);
            var art = Box(tile, "Art", 0, 0, TileW * sc, 184 * sc);
            DrawBoardUnit(art, portrait, sc, tint);
            if (!reduceMotion && !unit.Spent) StartCoroutine(Breathe(art, unit.Key.GetHashCode() & 0x7FFFFFFF));
            Medal(tile, "Attack", unit.Attack.ToString(), -2 * sc, 156 * sc, 58 * sc, Mathf.RoundToInt(28 * sc));
            Medal(tile, "Health", unit.Hp.ToString(), 120 * sc, 156 * sc, 58 * sc, Mathf.RoundToInt(28 * sc));
            Pic(tile, Foundry + "UnitPlate", 44 * sc, 180 * sc, 88 * sc, 30 * sc, new Color(1, 1, 1, .92f));
            OutlinedText(tile, unit.Card.Name, 50 * sc, 182 * sc, 76 * sc, 26 * sc, Mathf.RoundToInt(14 * sc), unit.Card.Legendary ? Gold : White, true, TextAnchor.MiddleCenter, 8);
            // Status glyphs sit in the gap between the two stat medals, never over the painted figure.
            var marks = new List<(string glyph, Color color)>();
            if (unit.Guard) marks.Add(("◆", Frost));
            if (unit.Card.Rush && !unit.Spent) marks.Add(("➤", Gold));
            if (unit.Shield) marks.Add(("✦", new Color32(255, 236, 160, 255)));
            if (unit.Spent) marks.Add(("z", Muted));
            for (int i = 0; i < marks.Count && i < 3; i++)
            {
                float mx = (TileW * sc - marks.Count * 20f * sc) / 2f + i * 20f * sc;
                ColorBox(tile, "Mark chip", mx, 160 * sc, 18 * sc, 18 * sc, new Color(.04f, .06f, .09f, .85f));
                OutlinedText(tile, marks[i].glyph, mx - 2 * sc, 158 * sc, 22 * sc, 22 * sc, Mathf.RoundToInt(15 * sc), marks[i].color, true, TextAnchor.MiddleCenter, 8);
            }
            Action act = null;
            if (target) act = () => CommitMove(choices.First(m => m.Target == unit.Key));
            else if (mine) act = () => SelectPiece(unit);
            CardTarget(tile, unit.Card.Id, act, false, unit);
            ShapeUnitHit(tile, sc);
            if (mine && ready) BindUnitDrag(tile, unit);
        }

        // ---------------------------------------------------------------- heroes (cut-outs on the right)

        private void PlayerBadge(int side, float y, string name, Move[] choices)
        {
            var pilot = match.Players[side];
            var badge = Box(Table, "Hero " + side, 880, y, 210, 270);
            badge.localScale = Vector3.one * .78f; // heroes face each other down the centre of the table
            heroBadges[side] = badge;
            bool strike = side != Me && choices.Any(m => m.Kind == ActionKind.Attack && m.Target == 0);
            Shade(badge, 10, 176, 170, 34, new Color(0, 0, 0, .8f));
            string heroPortrait = "HeroPortraits/" + pilot.Hero;
            bool campaignFoe = side == Foe && activeCampaignBattle >= 0 && Texture(CampaignArt(chapter)) != null;
            var portrait = campaignFoe
                ? CirclePortrait(badge, CampaignArt(chapter), 0, 0, 190, HeroFrameArt(pilot.Hero),
                    cropToFace: false, artUv: CampaignArtUv(activeCampaignBattle))
                : CirclePortrait(badge, Texture(heroPortrait) != null ? heroPortrait : HeroArt(pilot.Hero),
                    0, 0, 190, HeroFrameArt(pilot.Hero), cropToFace: false);
            if (!reduceMotion) StartCoroutine(Breathe(portrait));
            if (strike)
            {
                Pic(badge, Foundry + "TargetNode", 45, 45, 100, 100);
                var move = choices.First(m => m.Kind == ActionKind.Attack && m.Target == 0);
                Click(portrait, () => CommitMove(move)).transition = Selectable.Transition.None;
                SafeText(badge, "Strike the Bastion", 0, 146, 190, 30, 22, EnemyCopper, true, TextAnchor.MiddleCenter, 16, true);
            }
            else if (side != Me) Click(portrait, null).transition = Selectable.Transition.None;
            Medal(badge, "Health", pilot.Hp.ToString(), 106, 112, 100, 48);
            // Everything below the portrait is in canvas pixels, under the scaled badge, so it cannot cover the face or the seal track.
            const float badgeScale = .78f;
            float visLeft = 880f;
            float visW = 210f * badgeScale;
            float row = y + 190f * badgeScale + 6f;
            var nameChip = ColorBox(Table, "Hero name chip " + side, visLeft, row, visW, 28, new Color(.05f, .07f, .1f, .92f));
            ColorBox(nameChip, "Accent", 0, 0, 4, 28, side == Me ? AllySage : EnemyCopper);
            string emblem = FactionEmblem(Hero.Info(pilot.Hero).Faction);
            float nameLeft = 6f;
            if (Texture(emblem) != null)
            {
                Pic(nameChip, emblem, 7, 2, 24, 24);
                nameLeft = 34f;
            }
            OutlinedText(nameChip, name, nameLeft, 0, visW - nameLeft - 4f, 28, 18,
                White, true, TextAnchor.MiddleCenter, 13);
            row += 32f;
            var gold = new Color(1f, .86f, .45f, 1f);
            Color sideTint = side == Me ? AllySage : EnemyCopper;
            float barH = 30f;
            var bar = ChromePanel(Table, "Seal track " + side, visLeft, row, visW, barH, "Panel");
            ColorBox(Table, "Seal track tint", visLeft + 3, row + 3, visW - 6, barH - 6, new Color(sideTint.r, sideTint.g, sideTint.b, .16f));
            for (int i = 0; i < 6; i++)
            {
                bool claimed = i < pilot.Seals;
                float cx = visLeft + 18f + i * ((visW - 36f) / 5f);
                float cy = row + barH * .5f;
                if (claimed) SealGem(cx, cy, 24f, new Color(gold.r, gold.g, gold.b, .3f));
                SealGem(cx, cy, claimed ? 16f : 15f, claimed ? gold : new Color(.55f, .5f, .38f, .75f));
                SealGem(cx, cy, claimed ? 9f : 11f, claimed ? new Color(1f, .94f, .7f, 1f) : new Color(.03f, .04f, .06f, 1f));
            }
            row += barH + 4f;
            float chipW = (visW - 4f) * .5f;
            for (int c = 0; c < 2; c++)
            {
                float chipX = visLeft + c * (chipW + 4f);
                int count = c == 0 ? pilot.Pile.Count : pilot.Hand.Count;
                var chip = ColorBox(Table, c == 0 ? "Deck chip" : "Hand chip", chipX, row, chipW, 28, new Color(.05f, .07f, .1f, .92f));
                ColorBox(chip, "Rim", 0, 0, chipW, 2, new Color(.7f, .62f, .4f, .7f));
                SafeText(chip, (c == 0 ? "Deck " : "Hand ") + count, 2, 0, chipW - 4f, 28, 18, c == 0 && count <= 3 ? EnemyCopper : White, true, TextAnchor.MiddleCenter, 18);
            }
        }

        /// <summary>A diamond centred on (cx, cy): pivot is set before positioning so it never drifts off its slot.</summary>
        private RectTransform SealGem(float cx, float cy, float size, Color fill)
        {
            var g = ColorBox(Table, "Seal gem", cx, cy, size, size, fill);
            g.pivot = new Vector2(.5f, .5f);
            g.localRotation = Quaternion.Euler(0, 0, 45);
            return g;
        }

        private void DrawChargeRow()
        {
            var pilot = match.Players[Me];
            int cap = Mathf.Max(1, match.Capacity);
            float size = Mathf.Min(34f, (210f - 6f * (cap - 1)) / cap);
            for (int i = 0; i < cap; i++)
                Pic(Hud, Foundry + (i < pilot.Charge ? "ChargePipOn" : "ChargePipOff"), 1700 + i * (size + 6), 764, size, size);
            SafeText(Hud, "CHARGE  " + pilot.Charge + " / " + cap, 1688, 764 + size + 8, 230, 36, 22, Frost, true, TextAnchor.MiddleLeft, 22, true);
        }

        private void DrawHeroPower()
        {
            var info = Hero.Info(match.Players[Me].Hero);
            bool usable = canAct && match.Legal(Me).Any(m => m.Kind == ActionKind.Power);
            bool picked = choosing && selected == ActionKind.Power;
            var rect = Box(Hud, "Hero power", 1760, 860, 74, 74);
            var image = rect.gameObject.AddComponent<RawImage>();
            string baseArt = usable ? "HeroPower" : "HeroPowerDisabled";
            image.texture = Texture(Foundry + baseArt);
            if (image.texture == null) image.color = usable ? Brass : Quiet;
            Click(rect, () => SelectPower(), true, image).transition = Selectable.Transition.None;
            var relay = rect.gameObject.AddComponent<PointerRelay>();
            relay.Enter = () =>
            {
                if (!usable) return;
                var hover = Texture(Foundry + "HeroPowerHover");
                if (hover != null) image.texture = hover;
                UiSound("hover");
            };
            relay.Exit = () => { var t = Texture(Foundry + baseArt); if (t != null) image.texture = t; };
            if (picked) Pic(Hud, Foundry + "UnitTokenGlow", 1750, 850, 94, 94, Gold);
            Medal(Hud, "Cost", "2", 1810, 910, 40, 22);
            SafeText(Hud, info.Power, 1688, 954, 220, 36, 22, usable ? Gold : Quiet, true, TextAnchor.MiddleCenter, 22, true);
            SafeText(Hud, info.Description, 1688, 992, 220, 72, 18, Muted, false, TextAnchor.UpperCenter, 18);
        }

        // ---------------------------------------------------------------- selection

        private Move[] PresentMoves(List<Move> legal)
        {
            if (!choosing) return Array.Empty<Move>();
            return legal.Where(move => selected == ActionKind.Attack
                ? (move.Kind == ActionKind.Attack || move.Kind == ActionKind.March) && move.Slot == cursor
                : move.Kind == selected && (selected == ActionKind.Power || move.Slot == cursor)).ToArray();
        }

        private bool IsOmenTimingMove(Move move) => move.Kind == ActionKind.Play && match.Players[Me].Hand[move.Slot] == "L11";
        private string MoveLabel(Move move) => move.Kind.ToString();

        private void CancelSelection(bool sound = true)
        {
            if (!choosing) return;
            choosing = false; selected = ActionKind.Pass; cursor = -1;
            if (sound) UiSound("close");
            Render();
        }

        private bool confirmPlays;
        private Move pendingPlay;

        private void CommitMove(Move move)
        {
            if (confirmPlays && move.Kind == ActionKind.Play && !tutorialMatch && pendingPlay == null)
            {
                pendingPlay = move;
                UiSound("card-select");
                Render();
                return;
            }
            CommitMoveNow(move);
        }

        /// <summary>Optional "are you sure" for card plays, so a slip of the mouse cannot spend a card.</summary>
        private void DrawPlayConfirm()
        {
            if (pendingPlay == null) return;
            var hand = match.Players[Me].Hand;
            if (!canAct || pendingPlay.Slot < 0 || pendingPlay.Slot >= hand.Count) { pendingPlay = null; return; }
            var card = Catalog.Get(hand[pendingPlay.Slot]);
            ViewportShade("Confirm shade", new Color(0, 0, 0, .5f));
            ChromePanel(Hud, "Confirm plate", 660, 400, 600, 250, "Panel");
            string where = pendingPlay.Lane >= 0 ? " in the " + Lane(pendingPlay.Lane) + " lane" : "";
            OutlinedText(Hud, "Play " + card.Name + where + "?", 680, 420, 560, 80, 34, Gold, true, TextAnchor.MiddleCenter, 18);
            SafeText(Hud, "Costs " + match.Cost(Me, card) + " — this cannot be undone.", 680, 500, 560, 34, 20, Muted, false, TextAnchor.MiddleCenter, 12);
            var go = pendingPlay;
            TableButton("Play", 700, 560, 240, 64, () => { pendingPlay = null; CommitMoveNow(go); }, true, true);
            TableButton("Cancel", 980, 560, 240, 64, () => { pendingPlay = null; UiSound("close"); Render(); });
        }

        private void CommitMoveNow(Move move)
        {
            pendingPlay = null;
            choosing = false; selected = ActionKind.Pass; cursor = -1; status = "";
            Command(move);
        }

        private void SelectHand(int slot)
        {
            endTurnArmed = false;
            if (!canAct) return;
            var options = match.Legal(Me).Where(m => m.Kind == ActionKind.Play && m.Slot == slot).ToArray();
            if (options.Length == 0) { UiSound("deny"); status = "Not enough Charge or no legal target."; Render(); return; }
            if (choosing && selected == ActionKind.Play && cursor == slot) { CancelSelection(); return; }
            if (options.Length == 1 && options[0].Lane < 0 && options[0].Target == 0) { CommitMove(options[0]); return; }
            selected = ActionKind.Play; cursor = slot; choosing = true;
            UiSound("card-select");
            Render();
        }

        private void SelectPower()
        {
            endTurnArmed = false;
            if (!canAct) return;
            if (choosing && selected == ActionKind.Power) { CancelSelection(); return; }
            if (!match.Legal(Me).Any(m => m.Kind == ActionKind.Power)) { UiSound("deny"); return; }
            selected = ActionKind.Power; cursor = -1; choosing = true;
            UiSound("card-select");
            Render();
        }

        private void SelectPiece(Piece piece)
        {
            if (piece == null || piece.Side != Me || !canAct) return;
            if (choosing && selected == ActionKind.Attack && cursor == piece.Key) { CancelSelection(); return; }
            bool any = match.Legal(Me).Any(m => (m.Kind == ActionKind.Attack || m.Kind == ActionKind.March) && m.Slot == piece.Key);
            if (!any)
            {
                UiSound("deny");
                status = piece.Card.Name + (piece.Spent ? " has already acted this round." : " cannot act yet.");
                Render();
                return;
            }
            selected = ActionKind.Attack; cursor = piece.Key; choosing = true;
            UiSound("card-select");
            Render();
        }

        private void SelectInfo(string id) { inspected = id; UiSound("open"); Render(); }

        /// <summary>Marks an area as a card: hover preview, right-click inspect and an optional click action.</summary>
        private void CardTarget(RectTransform area, string id, Action click, bool fromHand = false, Piece piece = null, bool canPlay = false)
        {
            var button = Click(area, click);
            button.transition = Selectable.Transition.None;
            BindPreview(area, id, piece);
            if (piece != null) Hoverable(area, 1.045f);
        }

        // ---------------------------------------------------------------- hand

        private void DrawEnemyHand()
        {
            int n = Mathf.Min(8, match.Players[Foe].Hand.Count);
            for (int i = 0; i < n; i++)
            {
                float t = n == 1 ? 0 : i - (n - 1) / 2f;
                var back = Pic(Table, CardBackArt, 960 - 40 + t * 46, -26 + Mathf.Abs(t) * 3f, 80, 113);
                back.rectTransform.pivot = new Vector2(.5f, .5f);
                back.rectTransform.anchoredPosition = new Vector2(960 + t * 46, -(-26 + Mathf.Abs(t) * 3f + 56f));
                back.rectTransform.localRotation = Quaternion.Euler(0, 0, 180 + t * 3f);
            }
        }

        private void DrawHand(List<Move> legal)
        {
            var hand = match.Players[Me].Hand;
            int n = hand.Count;
            handPoints.Clear();
            bool drew = !reduceMotion && lastHandCount > 0 && n > lastHandCount && !match.Opening;
            float step = n <= 1 ? 0 : Mathf.Min(212f, 1060f / (n - 1));
            float x0 = 960 - (HandCardW + step * Mathf.Max(0, n - 1)) / 2f;
            for (int i = 0; i < n; i++)
            {
                int slot = i;
                var card = Catalog.Get(hand[i]);
                bool playable = canAct && legal.Any(m => m.Kind == ActionKind.Play && m.Slot == slot);
                bool picked = choosing && selected == ActionKind.Play && cursor == slot;
                float t = n == 1 ? 0 : i - (n - 1) / 2f;
                float tilt = -t * 2.2f;
                float y = HandBaseY + t * t * 5f - (picked ? 46 : playable ? 14 : 0);
                var rect = PaperCard(card, x0 + i * step, y, HandCardW, HandCardH, match.Cost(Me, card), picked, Table, false);
                // Affordable cards keep a soft standing glow and brighten on hover.
                RawImage hoverGlow = null; // no halos or frames around cards: playable cards simply sit a little higher, unplayable ones dim
                if (!playable && canAct) Pic(rect, Foundry + "CardShadow", 0, 0, rect.sizeDelta.x, rect.sizeDelta.y, new Color(0, 0, 0, .6f));
                var size = rect.sizeDelta;
                rect.pivot = new Vector2(.5f, .5f);
                rect.anchoredPosition = new Vector2(x0 + i * step + size.x / 2f, -(y + size.y / 2f));
                rect.localRotation = Quaternion.Euler(0, 0, picked ? 0 : tilt);
                handPoints[slot] = rect;
                Click(rect, () => SelectHand(slot)).transition = Selectable.Transition.None;
                BindHandHover(rect, card.Id, tilt, picked, hoverGlow);
                if (canAct) BindCardDrag(rect, slot);
                if (drew && i >= lastHandCount) StartCoroutine(DrawIn(rect, (i - lastHandCount) * .09f, tilt));
            }
            lastHandCount = n;
        }

        private int lastHandCount;

        /// <summary>A drawn card slides in from the deck at the right, turning upright as it settles.</summary>
        private IEnumerator DrawIn(RectTransform card, float delay, float restTilt)
        {
            if (!card) yield break;
            var group = Ensure<CanvasGroup>(card.gameObject);
            Vector2 rest = card.anchoredPosition;
            group.alpha = 0f;
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            if (!card) yield break;
            SoundVaried("card-draw-" + (1 + Random.Range(0, 3)), .04f);
            // A card back rides in an arc from the deck, flips face-up mid-flight, and settles with a soft pulse.
            var back = Pic(card, CardBackArt, 0, 0, card.sizeDelta.x, card.sizeDelta.y);
            back.raycastTarget = false;
            back.transform.SetAsLastSibling();
            Vector2 deck = new Vector2(1800f, -690f);
            const float duration = .5f;
            bool flipped = false;
            for (float t = 0; t < duration && card; t += Time.unscaledDeltaTime)
            {
                float u = t / duration, k = EaseOut(u);
                Vector2 pos = Vector2.LerpUnclamped(deck, rest, k) + new Vector2(0f, Mathf.Sin(u * Mathf.PI) * 120f);
                card.anchoredPosition = pos;
                // Flip: width collapses to nothing at 45%, then opens on the face.
                float sx = u < .45f ? Mathf.Lerp(1f, 0.02f, u / .45f) : Mathf.Lerp(0.02f, 1f, (u - .45f) / .55f);
                if (!flipped && u >= .45f) { flipped = true; if (back) Destroy(back.gameObject); }
                float scale = Mathf.Lerp(.7f, 1f, k);
                card.localScale = new Vector3(sx * scale, scale, 1f);
                card.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(-18f, restTilt, k));
                group.alpha = Mathf.Clamp01(t / .08f);
                yield return null;
            }
            if (back) Destroy(back.gameObject);
            if (card)
            {
                card.anchoredPosition = rest; card.localScale = Vector3.one; card.localRotation = Quaternion.Euler(0, 0, restTilt); group.alpha = 1f;
                var layer = CardAnimationLayer();
                if (layer) StartCoroutine(RingFx(layer, new Vector2(rest.x, rest.y + 20f), 60f, 150f, new Color(1f, .9f, .6f, 1f), .3f, 0f));
            }
        }

        private readonly Dictionary<RectTransform, Coroutine> handTweens = new Dictionary<RectTransform, Coroutine>();

        private void TweenCard(RectTransform card, Vector2 pos, float scale, float tilt, float duration = .14f)
        {
            if (!card) return;
            if (handTweens.TryGetValue(card, out var running) && running != null) StopCoroutine(running);
            if (reduceMotion || duration <= 0f)
            {
                card.anchoredPosition = pos; card.localScale = Vector3.one * scale; card.localRotation = Quaternion.Euler(0, 0, tilt);
                return;
            }
            handTweens[card] = StartCoroutine(TweenCardRoutine(card, pos, scale, tilt, duration));
        }

        private IEnumerator TweenCardRoutine(RectTransform card, Vector2 pos, float scale, float tilt, float duration)
        {
            Vector2 p0 = card.anchoredPosition;
            float s0 = card.localScale.x;
            float r0 = Mathf.DeltaAngle(0f, card.localEulerAngles.z);
            for (float t = 0; t < duration && card; t += Time.unscaledDeltaTime)
            {
                float k = t / duration, e = 1f - (1f - k) * (1f - k) * (1f - k);
                card.anchoredPosition = Vector2.Lerp(p0, pos, e);
                card.localScale = Vector3.one * Mathf.Lerp(s0, scale, e);
                card.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(r0, tilt, e));
                yield return null;
            }
            if (card)
            {
                card.anchoredPosition = pos; card.localScale = Vector3.one * scale; card.localRotation = Quaternion.Euler(0, 0, tilt);
            }
            handTweens.Remove(card);
        }

        private void BindHandHover(RectTransform card, string id, float restTilt, bool pinned, RawImage hoverGlow = null)
        {
            var relay = Ensure<PointerRelay>(card.gameObject);
            Vector2 rest = card.anchoredPosition;
            relay.Enter = () =>
            {
                UiSound("hover");
                if (pinned || dragLayer != null) return;
                if (hoverGlow) hoverGlow.color = Color.white;
                card.SetAsLastSibling();
                // Lift and enlarge so the full rules are comfortably readable.
                // Lift only as far as keeps the enlarged card covering the resting card's bottom edge, so the pointer
                // can never fall into a gap and make the card flicker between states.
                TweenCard(card, rest + new Vector2(0, 90), 1.32f, 0f);
            };
            int hoverToken = 0;
            relay.Exit = () =>
            {
                if (hoverGlow) hoverGlow.color = new Color(1, 1, 1, .55f);
                if (pinned) return;
                // Hysteresis: the lifted card moves away from a pointer resting near its old edge, so only drop it once the
                // pointer has really left the lifted card and the strip it was lifted out of.
                int token = ++hoverToken;
                StartCoroutine(DropWhenPointerLeaves(card, rest, restTilt, () => token == hoverToken));
            };
            var enter = relay.Enter;
            relay.Enter = () => { hoverToken++; hoveredHand = card; enter(); };
            relay.RightClick = _ => { inspected = id; UiSound("open"); Render(); };
        }

        private RectTransform hoveredHand;

        private IEnumerator DropWhenPointerLeaves(RectTransform card, Vector2 rest, float restTilt, Func<bool> stillCurrent)
        {
            yield return null;
            while (card && stillCurrent())
            {
                var mouse = UnityEngine.InputSystem.Mouse.current;
                if (mouse == null) break;
                var corners = new Vector3[4];
                card.GetWorldCorners(corners);
                float extend = 110f * Mathf.Max(.0001f, root ? root.lossyScale.y : 1f);
                Vector2 p = mouse.position.ReadValue();
                bool inside = p.x >= corners[0].x - 6f && p.x <= corners[2].x + 6f && p.y >= corners[0].y - extend && p.y <= corners[2].y + 6f;
                if (!inside || dragLayer != null || hoveredHand != card) break;
                yield return null;
            }
            if (card && stillCurrent()) TweenCard(card, rest, 1f, restTilt, .12f);
        }

        private void BindCardHover(RectTransform card, string id) => BindHandHover(card, id, 0, false);

        // ---------------------------------------------------------------- controls

        private void DrawControls(List<Move> legal, Move[] choices)
        {
            if (choosing)
            {
                string hint = selected == ActionKind.Play ? "Choose where to play it" : selected == ActionKind.Power ? "Choose a target for your hero power" : "Click an enemy to attack, or a March button to change lanes";
                SafeText(Hud, hint + " · right-click to cancel", 40, 530, 248, 72, 18, Gold, false, TextAnchor.UpperLeft, 18);
                TableButton("Cancel", 40, 728, 200, 44, () => CancelSelection());
                if (choices.Any(m => m.Target == 0 && m.Lane < 0 && m.Kind != ActionKind.Attack))
                {
                    var confirm = choices.First(m => m.Target == 0 && m.Lane < 0 && m.Kind != ActionKind.Attack);
                    TableButton(selected == ActionKind.Power ? "Invoke now" : "Play without target", 40, 598, 260, 46, () => CommitMove(confirm), true, true);
                }
            }
            else if (!string.IsNullOrEmpty(status) && canAct)
                SafeText(Hud, status, 40, 556, 248, 60, 18, Muted, false, TextAnchor.UpperLeft, 18);
            bool idle = canAct && !legal.Any(m => m.Kind != ActionKind.Pass);
            string label = !canAct ? (match.Winner >= 0 ? "Finished" : "Enemy Turn") : match.AwaitingSecondPass ? "End Round" : (idle ? "End Turn" : "Pass");
            if (canAct && endTurnArmed && !idle) label = "Confirm End";
            GoldPill(label, 40, 692, 220, 56, EndTurnPressed, canAct, idle);
            // Stay left of the West lane (x = 300) and wrap instead of running under the plate.
            if (canAct) SafeText(Hud, "Space pass · 1-8 cards · Q power · R rules", 40, 754, 248, 56, 18, Quiet, false, TextAnchor.UpperLeft, 18);
        }

        private void EndTurnWithAutoCombat()
        {
            var attack = BestAutoAttack(match.Legal(Me));
            Command(attack != null ? attack : new Move(ActionKind.Pass));
        }

        private static Move BestAutoAttack(List<Move> legal) =>
            legal.Where(m => m.Kind == ActionKind.Attack).OrderByDescending(m => m.Target != 0).FirstOrDefault();

        private int Measure(string value, int fontSize, int width) => 40;

        private static void CardSize(ref int w, ref int h)
        {
            w = Mathf.Max(48, w);
            h = Mathf.RoundToInt(w * (590f / 416f));
        }

        private static float CardX(float logical, float w) => logical * (w / 416f);
        private static float CardY(float logical, float h) => logical * (h / 590f);

        private string OrderArt(string id) => "Orders/" + id;
        private string PlaceArt(string id) => "Places/" + id;

        // ---------------------------------------------------------------- opening hand

        private void OpeningPanel()
        {
            ViewportShade("Opening shade", new Color(0, 0, 0, .72f));
            OutlinedText(Table, "Your opening hand", 360, 120, 1200, 70, 54, Gold, true, TextAnchor.MiddleCenter, 28);
            SafeText(Table, "Click the cards you want to replace, then confirm.", 360, 190, 1200, 40, 26, White, false, TextAnchor.MiddleCenter, 16);
            var hand = match.Players[Me].Hand;
            const int w = 330;
            int h = Mathf.RoundToInt(w * 590f / 416f);
            float total = hand.Count * (w + 40) - 40;
            float x0 = 960 - total / 2f;
            for (int i = 0; i < hand.Count; i++)
            {
                int slot = i;
                bool swap = mulligan.Contains(i);
                float cx = x0 + i * (w + 40), cy = 220;
                var rect = PaperCard(Catalog.Get(hand[i]), cx, cy, w, h, Catalog.Get(hand[i]).Cost, false, Table, false);
                if (swap)
                {
                    Pic(Table, Foundry + "CardShadow", cx, cy, w, h, new Color(.5f, .05f, .08f, .62f));
                    OutlinedText(Table, "REPLACE", cx, cy + h / 2f - 40, w, 80, 44, new Color32(255, 170, 156, 255), true, TextAnchor.MiddleCenter, 24);
                }
                OutlinedText(Table, swap ? "Click to keep" : "Keep", cx, cy + h + 12, w, 40, 28, swap ? Muted : AllySage, true, TextAnchor.MiddleCenter, 16);
                if (!onlineKept)
                    Click(rect, () =>
                    {
                        UiSound("card-select");
                        if (!mulligan.Remove(slot)) mulligan.Add(slot);
                        Render();
                    }).transition = Selectable.Transition.None;
                HoverCue(rect);
            }
            string keep = mulligan.Count == 0 ? "Keep Hand" : "Replace " + mulligan.Count + (mulligan.Count == 1 ? " Card" : " Cards");
            if (onlineKept) OutlinedText(Table, "Waiting for " + onlineOpponent + "…", 560, 944, 800, 70, 40, Gold, true, TextAnchor.MiddleCenter, 22);
            else TableButton(keep, 760, 940, 400, 80, () => FinishOpening(), true, true);
        }

        private void FinishOpening()
        {
            var replace = mulligan.ToList();
            mulligan.Clear();
            UiSound("card-shuffle");
            if (online) { if (!onlineKept) SendOnlineKeep(replace); return; }
            if (!match.ChooseOpeningHand(0, replace)) return;
            if (!match.ChooseOpeningHand(1, Array.Empty<int>()) && match.Opening) return;
            Render();
            ShowPhaseBanner(CardAnimationLayer(), "Round 1", match.Turn == Me ? "You move first" : "The enemy moves first", Brass, 1.0f);
            announcedRound = match.Round;
            Schedule();
        }

        /// <summary>Keyboard play: 1-8 pick a hand card, Q the hero power, Space or Enter passes, R opens the rules.</summary>
        private void BattleKeys(UnityEngine.InputSystem.Keyboard keyboard)
        {
            if (page != Page.Battle || match == null || settings || showRules || inspected != null || presenting) return;
            if (match.Opening)
            {
                if (keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame) FinishOpening();
                return;
            }
            if (keyboard.rKey.wasPressedThisFrame) { OpenRules(); return; }
            if (!canAct) return;
            var digits = new[] { keyboard.digit1Key, keyboard.digit2Key, keyboard.digit3Key, keyboard.digit4Key,
                keyboard.digit5Key, keyboard.digit6Key, keyboard.digit7Key, keyboard.digit8Key };
            for (int i = 0; i < digits.Length; i++)
                if (digits[i].wasPressedThisFrame && i < match.Players[Me].Hand.Count) { SelectHand(i); return; }
            if (keyboard.qKey.wasPressedThisFrame) { SelectPower(); return; }
            if (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame)
            {
                EndTurnPressed();
            }
        }

        private bool endTurnArmed;

        /// <summary>Ending the turn while moves remain asks for one confirming press so a stray click cannot throw a turn away.</summary>
        private void EndTurnPressed()
        {
            if (!canAct) return;
            bool movesLeft = !match.AwaitingSecondPass && match.Legal(Me).Any(m => m.Kind != ActionKind.Pass);
            if (movesLeft && !endTurnArmed)
            {
                endTurnArmed = true;
                if (choosing) CancelSelection(false);
                status = "You still have moves. Press again to end your turn.";
                UiSound("deny");
                Render();
                return;
            }
            if (choosing) CancelSelection(false);
            Command(new Move(ActionKind.Pass));
        }
    }
}
