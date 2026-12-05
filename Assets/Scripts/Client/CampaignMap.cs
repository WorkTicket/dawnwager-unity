using System;
using System.Linq;
using UnityEngine;

namespace Wolfsun
{
    /// <summary>
    /// The campaign: six chapters, each with its own map showing nine skirmishes that climb in strength and then the boss.
    /// The map is the chapter's own painting with a route over it; each chapter's route has a different shape.
    /// </summary>
    public sealed partial class Game
    {
        private int mapBattle = -1;

        private static readonly string[] ChapterTabNames = { "Fimbulwinter", "Heimdall’s Horn", "Road to Hel", "Fenrir", "Loki", "Surtr’s Fire" };

        private const float MapX = 580f, MapY = 300f, MapW = 1300f, MapH = 740f;

        /// <summary>Ten route points (nine skirmishes and the boss), shaped differently for each chapter.</summary>
        private static Vector2[] RoutePoints(int chapterIndex)
        {
            var points = new Vector2[Campaign.SkirmishesPerChapter + 1];
            float phase = chapterIndex * 1.15f, waves = 1f + (chapterIndex % 3) * .3f, amplitude = 150f + (chapterIndex % 2) * 40f;
            for (int i = 0; i < points.Length; i++)
            {
                float t = i / (float)(points.Length - 1);
                float y = 670f + amplitude * Mathf.Sin(t * Mathf.PI * 2f * waves + phase);
                points[i] = new Vector2(Mathf.Lerp(670f, 1780f, t), Mathf.Clamp(y, 450f, 900f));
            }
            return points;
        }

        private void MapLine(Vector2 a, Vector2 b, bool lit)
        {
            Vector2 d = b - a;
            var line = Box(root, "Route", a.x, a.y, d.magnitude, lit ? 7 : 4);
            line.pivot = new Vector2(0, .5f);
            line.anchoredPosition = new Vector2(a.x, -a.y);
            line.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg);
            var image = line.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color = lit ? new Color(Brass.r, Brass.g, Brass.b, .95f) : new Color(1, 1, 1, .3f);
            image.raycastTarget = false;
        }

        private void Story()
        {
            var mains = CampaignMeta.Encounters;
            chapter = Mathf.Clamp(chapter, 0, mains.Length - 1);
            Banner("Ragnarök", "Six chapters, each on its own map. Nine skirmishes, each tougher than the last, open the road to the boss.");

            // Chapter tabs.
            for (int i = 0; i < mains.Length; i++)
            {
                int index = i;
                bool open = Campaign.CanPlayChapter(i, profile.progress);
                string label = (i + 1) + "  " + ChapterTabNames[Mathf.Min(i, ChapterTabNames.Length - 1)];
                TableButton(label, MapX + i * 218f, 238f, 208f, 48f, open || true ? () => { chapter = index; mapBattle = -1; UiSound("tab"); Render(); } : (Action)null, open, i == chapter);
            }

            // This chapter's map: its own painting under a dark wash, with the route over it.
            ColorBox(root, "Map frame", MapX - 3, MapY - 3, MapW + 6, MapH + 6, new Color(Brass.r, Brass.g, Brass.b, .9f));
            string art = CampaignArt(chapter);
            if (Texture(art) != null)
            {
                var ground = Pic(root, art, MapX, MapY, MapW, MapH);
                var uv = CampaignArtUv(11);
                float h = uv.height * (MapH / MapW) * (uv.width / uv.height);
                ground.uvRect = new Rect(uv.x, uv.y + (uv.height - h) * .5f, uv.width, h);
            }
            else ColorBox(root, "Map ground", MapX, MapY, MapW, MapH, Ink);
            ColorBox(root, "Map wash", MapX, MapY, MapW, MapH, new Color(.01f, .02f, .035f, .5f));

            bool chapterCleared = chapter < profile.progress;
            bool chapterOpen = Campaign.CanPlayChapter(chapter, profile.progress);
            int next = NextCampaignBattle(chapter);
            var route = RoutePoints(chapter);
            for (int i = 0; i + 1 < route.Length; i++)
                MapLine(route[i], route[i + 1], chapterCleared || i + 1 <= next);
            for (int i = 0; i < route.Length; i++) DrawMapNode(i, route[i], next, chapterCleared, chapterOpen);
            DrawEncounterPanel(mains[chapter], mapBattle >= 0 ? mapBattle : next);
        }

        private void DrawMapNode(int battle, Vector2 at, int next, bool chapterCleared, bool chapterOpen)
        {
            bool boss = battle == Campaign.SkirmishesPerChapter;
            bool cleared = chapterCleared || battle < next;
            bool current = chapterOpen && !chapterCleared && battle == next;
            bool focus = (mapBattle >= 0 ? mapBattle : next) == battle;
            float size = boss ? 112 : 74;
            var node = Box(root, "Battle " + (battle + 1), at.x - size / 2, at.y - size / 2, size, size);
            if (current || focus) Pic(node, Foundry + "UnitTokenGlow", -size * .22f, -size * .22f, size * 1.44f, size * 1.44f, current ? Gold : new Color(Gold.r, Gold.g, Gold.b, .5f));
            Pic(node, cleared ? "Campaign/NodePurchased" : current ? "Campaign/NodeAvailable" : "Campaign/NodeLocked", 0, 0, size, size);
            if (boss) Pic(node, "Campaign/EncounterBoss", size * .25f, size * .25f, size * .5f, size * .5f, chapterOpen ? Color.white : new Color(.6f, .6f, .6f, 1));
            else OutlinedText(node, (battle + 1).ToString(), 0, 0, size, size, 30, cleared || current ? White : Quiet, true, TextAnchor.MiddleCenter, 16);
            if (cleared && !boss) Pic(node, Foundry + "SealLit", size * .6f, -6, size * .42f, size * .42f);
            // Names alternate above and below the route so neighbours never overlap.
            string name = Campaign.FoeName(chapter, battle);
            float ly = battle % 2 == 0 ? at.y + size / 2 + 4 : at.y - size / 2 - 32;
            ColorBox(root, "Label back", at.x - 112, ly + 1, 224, 28, new Color(.016f, .024f, .04f, .62f));
            OutlinedText(root, name, at.x - 118, ly, 236, 30, 18, current ? Gold : cleared ? White : Muted, true, TextAnchor.MiddleCenter, 11);
            int index = battle;
            Click(node, () => { mapBattle = index; UiSound("tab"); Render(); }).transition = UnityEngine.UI.Selectable.Transition.None;
            HoverCue(node);
        }

        private void DrawEncounterPanel(CampaignEncounter enc, int battle)
        {
            ChromePanel(root, "Encounter", 40, 280, 500, 770, "PanelGold");
            bool cleared = chapter < profile.progress;
            bool open = Campaign.CanPlayChapter(chapter, profile.progress);
            var ch = Campaign.Chapters[Mathf.Clamp(chapter, 0, Campaign.Chapters.Length - 1)];
            OutlinedText(root, enc.Name, 60, 296, 460, 54, 36, Gold, true, TextAnchor.MiddleLeft, 18);
            var realm = Faction.Of(ch.Hero[0]);
            Pic(root, FactionEmblem(realm.Letter), 62, 346, 31, 31);
            SafeText(root, realm.Name + " · Chapter " + (chapter + 1) + " of " + Campaign.Chapters.Length, 100, 350, 400, 28, 20, Muted, false, TextAnchor.MiddleLeft, 12);
            if (Texture(CampaignArt(chapter)) != null)
            {
                var region = Pic(root, CampaignArt(chapter), 62, 400, 436, 180);
                var uv = CampaignArtUv(11);
                region.uvRect = new Rect(uv.x, uv.y + uv.height * .29f, uv.width, uv.height * .42f);
                CirclePortrait(root, CampaignArt(chapter), 366, 418, 122, HeroFrameArt(ch.Hero),
                    cropToFace: false, artUv: CampaignArtUv(Campaign.ArtCell(Mathf.Clamp(battle, 0, Campaign.SkirmishesPerChapter))));
            }
            else CirclePortrait(root, HeroArt(ch.Hero), 366, 418, 122, HeroFrameArt(ch.Hero));
            bool isBoss = battle == Campaign.SkirmishesPerChapter;
            string progress = isBoss ? "Boss battle" : "Battle " + (battle + 1) + " of " + Campaign.SkirmishesPerChapter;
            SafeText(root, progress + " · " + Campaign.FoeName(chapter, battle) + " · " +
                Campaign.FoeHealth(chapter, battle) + " health · " + Campaign.ThreatName(battle), 62, 592, 460, 34, 22, EnemyCopper,
                true, TextAnchor.MiddleLeft, 13);
            SafeText(root, cleared ? ch.After : ch.Before, 62, 640, 440, 140, 21, White, false, TextAnchor.UpperLeft, 13);
            float y = 787;
            Label(root, "Chapter rewards", 62, y, 440, 30, 22, Gold, true);
            string reward = "+" + enc.FirstWinSkillPoints + " skill point" + (enc.FirstWinSkillPoints == 1 ? "" : "s");
            if (!string.IsNullOrEmpty(enc.Relic)) reward += " · relic: " + enc.Relic;
            if (chapter == profile.progress) reward += " · new cards";
            SafeText(root, cleared ? "Claimed — replays give no repeat rewards." : reward + " (for beating the boss)", 62, y + 32, 440, 56, 19, cleared ? Muted : White, false, TextAnchor.UpperLeft, 12);
            Label(root, "Skill points to spend: " + UnspentSkillPoints(profile.hero), 62, y + 90, 440, 28, 19, Frost);
            if (!open)
            {
                Label(root, "Clear the previous chapter first.", 62, 960, 440, 30, 20, EnemyCopper, false, TextAnchor.MiddleCenter);
                TableButton("Locked", 60, 988, 220, 52, null, false);
            }
            else
            {
                int next = NextCampaignBattle(chapter);
                string label = cleared ? "Replay Boss" : next == Campaign.SkirmishesPerChapter ? "Challenge Boss" : "Begin Battle " + (next + 1);
                TableButton(label, 60, 988, 250, 52, () => StartMatch(false), true, true);
            }
            TableButton("Skills", 326, 988, 100, 52, () => Go(Page.Skills));
            TableButton("Deck", 436, 988, 96, 52, () => Go(Page.Collection));
        }
    }
}
