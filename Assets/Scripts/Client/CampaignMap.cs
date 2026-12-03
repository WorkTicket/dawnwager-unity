using System;
using System.Linq;
using UnityEngine;

namespace Wolfsun
{
    /// <summary>The Ragnarök map: seven main encounters along the river and three optional detours.</summary>
    public sealed partial class Game
    {
        private string mapFocus = "";

        private static readonly Vector2[] MainNodes =
        {
            new Vector2(1260, 860), new Vector2(1060, 740), new Vector2(880, 630), new Vector2(860, 470),
            new Vector2(1040, 350), new Vector2(1280, 300), new Vector2(1620, 230)
        };

        private static Vector2 OptionalNode(string id)
        {
            switch (id)
            {
                case "O01": return new Vector2(1520, 740);
                case "O02": return new Vector2(690, 540);
                case "O04": return new Vector2(1400, 610);
                case "O05": return new Vector2(660, 380);
                default: return new Vector2(1240, 470);
            }
        }

        private bool EncounterAvailable(CampaignEncounter enc)
        {
            if (!enc.IsOptional)
            {
                int index = Array.FindIndex(CampaignMeta.Encounters.Where(e => !e.IsOptional).ToArray(), e => e.Id == enc.Id);
                return Campaign.CanPlayChapter(index, profile.progress);
            }
            return string.IsNullOrEmpty(enc.UnlockAfter) || EncounterCleared(enc.UnlockAfter);
        }

        private int MainIndex(CampaignEncounter enc) =>
            Array.FindIndex(CampaignMeta.Encounters.Where(e => !e.IsOptional).ToArray(), e => e.Id == enc.Id);

        private void MapLine(Vector2 a, Vector2 b, bool lit)
        {
            Vector2 d = b - a;
            var line = Box(root, "Route", a.x, a.y, d.magnitude, lit ? 7 : 4);
            line.pivot = new Vector2(0, .5f);
            line.anchoredPosition = new Vector2(a.x, -a.y);
            line.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg);
            var image = line.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color = lit ? new Color(Brass.r, Brass.g, Brass.b, .9f) : new Color(1, 1, 1, .22f);
            image.raycastTarget = false;
        }

        private void Story()
        {
            var mains = CampaignMeta.Encounters.Where(e => !e.IsOptional).ToArray();
            var all = CampaignMeta.Encounters;
            ColorBox(root, "Map shade", 0, 128, 1920, 952, new Color(0, 0, 0, .18f));
            Banner("Ragnarök", "Choose your route. Nine skirmishes, each tougher than the last, open the road to the chapter boss.");
            if (string.IsNullOrEmpty(mapFocus) || all.All(e => e.Id != mapFocus))
                mapFocus = (mains.FirstOrDefault(e => !EncounterCleared(e.Id)) ?? mains.Last()).Id;

            for (int i = 0; i + 1 < mains.Length && i + 1 < MainNodes.Length; i++)
                MapLine(MainNodes[i], MainNodes[i + 1], EncounterCleared(mains[i].Id));
            foreach (var opt in all.Where(e => e.IsOptional))
            {
                var parent = all.FirstOrDefault(e => e.Id == opt.UnlockAfter);
                int pi = parent != null ? MainIndex(parent) : -1;
                if (pi >= 0 && pi < MainNodes.Length) MapLine(MainNodes[pi], OptionalNode(opt.Id), EncounterAvailable(opt));
            }
            foreach (var enc in all)
            {
                Vector2 at;
                if (enc.IsOptional) at = OptionalNode(enc.Id);
                else { int i = MainIndex(enc); if (i < 0 || i >= MainNodes.Length) continue; at = MainNodes[i]; }
                DrawMapNode(enc, at);
            }
            DrawEncounterPanel(all.First(e => e.Id == mapFocus));
        }

        private void DrawMapNode(CampaignEncounter enc, Vector2 at)
        {
            bool open = EncounterAvailable(enc);
            bool cleared = EncounterCleared(enc.Id);
            bool focus = mapFocus == enc.Id;
            float size = enc.IsOptional ? 78 : 96;
            var node = Box(root, enc.Id, at.x - size / 2, at.y - size / 2, size, size);
            if (focus) Pic(node, Foundry + "UnitTokenGlow", -size * .22f, -size * .22f, size * 1.44f, size * 1.44f, Gold);
            string art = cleared ? "Campaign/NodePurchased" : open ? "Campaign/NodeAvailable" : "Campaign/NodeLocked";
            Pic(node, art, 0, 0, size, size);
            string icon = enc.IsOptional ? "Campaign/EncounterShrine" : "Campaign/EncounterBoss";
            Pic(node, icon, size * .25f, size * .25f, size * .5f, size * .5f, open ? Color.white : new Color(.6f, .6f, .6f, 1));
            if (cleared) Pic(node, Foundry + "SealLit", size * .58f, -8, size * .46f, size * .46f);
            string name = enc.Name;
            ColorBox(root, "Label back", at.x - 118, at.y + size / 2 + 3, 236, 28, new Color(.016f, .024f, .04f, .6f));
            OutlinedText(root, name, at.x - 130, at.y + size / 2 + 2, 260, 30, 20, open ? White : Quiet, true, TextAnchor.MiddleCenter, 11);
            string id = enc.Id;
            Click(node, () => { mapFocus = id; UiSound("tab"); Render(); }).transition = UnityEngine.UI.Selectable.Transition.None;
            HoverCue(node);
        }

        private void DrawEncounterPanel(CampaignEncounter enc)
        {
            ChromePanel(root, "Encounter", 40, 280, 500, 770, "PanelGold");
            bool open = EncounterAvailable(enc);
            bool cleared = EncounterCleared(enc.Id);
            OutlinedText(root, enc.Name, 60, 296, 460, 54, 36, Gold, true, TextAnchor.MiddleLeft, 18);
            string story;
            if (!enc.IsOptional)
            {
                int index = MainIndex(enc);
                var ch = Campaign.Chapters[Mathf.Clamp(index, 0, Campaign.Chapters.Length - 1)];
                var realm = Faction.Of(ch.Hero[0]);
                Pic(root, FactionEmblem(realm.Letter), 62, 346, 31, 31);
                SafeText(root, realm.Name + " · Chapter " + (index + 1), 100, 350, 400, 28, 20,
                    Muted, false, TextAnchor.MiddleLeft, 12);
                story = cleared ? ch.After : ch.Before;
                int battle = NextCampaignBattle(index);
                if (Texture(CampaignArt(index)) != null)
                {
                    var region = Pic(root, CampaignArt(index), 62, 400, 436, 180);
                    var uv = CampaignArtUv(11);
                    region.uvRect = new Rect(uv.x, uv.y + uv.height * .29f, uv.width, uv.height * .42f);
                    var next = Campaign.ArtCell(Mathf.Clamp(battle, 0, Campaign.SkirmishesPerChapter));
                    CirclePortrait(root, CampaignArt(index), 366, 418, 122, HeroFrameArt(ch.Hero),
                        cropToFace: false, artUv: CampaignArtUv(next));
                }
                else CirclePortrait(root, HeroArt(ch.Hero), 366, 418, 122, HeroFrameArt(ch.Hero));
                string progress = battle == Campaign.SkirmishesPerChapter ? "Boss battle" :
                    "Battle " + (battle + 1) + " of " + Campaign.SkirmishesPerChapter;
                SafeText(root, progress + " · " + Campaign.FoeName(index, battle) + " · " +
                    Campaign.FoeHealth(index, battle) + " health · " + Campaign.ThreatName(battle), 62, 592, 460, 34, 22, EnemyCopper,
                    true, TextAnchor.MiddleLeft, 13);
                for (int i = 0; i <= Campaign.SkirmishesPerChapter; i++)
                {
                    string marker = i == Campaign.SkirmishesPerChapter ? "Campaign/EncounterBoss" :
                        i < battle || cleared ? "Foundry/SealLit" : "Foundry/SealDim";
                    // Seals warm from green to red along the chapter, so the climb to the boss reads at a glance.
                    Color ramp = i == Campaign.SkirmishesPerChapter ? new Color(.86f, .22f, .2f, 1f)
                        : Color.Lerp(new Color(.55f, .85f, .5f, 1f), new Color(.95f, .55f, .25f, 1f), i / (float)(Campaign.SkirmishesPerChapter - 1));
                    Pic(root, marker, 65 + 39 * i, 637, 27, 27, i < battle || cleared ? ramp : i == battle ? Color.Lerp(ramp, Color.white, .35f) : new Color(ramp.r, ramp.g, ramp.b, .45f));
                }
            }
            else
            {
                SafeText(root, "Optional detour", 62, 350, 460, 28, 20, Muted, false, TextAnchor.MiddleLeft, 12);
                story = "Special rule: " + enc.BossOrRule + ".";
            }
            SafeText(root, story, 62, enc.IsOptional ? 420 : 676, 440, enc.IsOptional ? 280 : 96, 21,
                White, false, TextAnchor.UpperLeft, 13);
            float y = 787;
            Label(root, "First clear rewards", 62, y, 440, 30, 22, Gold, true);
            string reward = "+" + enc.FirstWinSkillPoints + " skill point" + (enc.FirstWinSkillPoints == 1 ? "" : "s");
            if (!string.IsNullOrEmpty(enc.Relic)) reward += " · relic: " + enc.Relic;
            if (!enc.IsOptional && MainIndex(enc) == profile.progress) reward += " · new cards";
            SafeText(root, cleared ? "Claimed — replays give no repeat rewards." : reward, 62, y + 32, 440, 56, 19, cleared ? Muted : White, false, TextAnchor.UpperLeft, 12);
            Label(root, "Skill points to spend: " + UnspentSkillPoints(profile.hero), 62, y + 90, 440, 28, 19, Frost);
            if (!open)
            {
                string needs = enc.IsOptional ? "Clear " + enc.UnlockAfter + " first." : "Clear the previous chapter first.";
                Label(root, needs, 62, 960, 440, 30, 20, EnemyCopper, false, TextAnchor.MiddleCenter);
                TableButton("Locked", 60, 988, 220, 52, null, false);
            }
            else
            {
                string id = enc.Id;
                TableButton(enc.IsOptional ? (cleared ? "Replay Detour" : "Begin Battle") : cleared ? "Replay Boss" :
                    NextCampaignBattle(MainIndex(enc)) == Campaign.SkirmishesPerChapter ? "Challenge Boss" : "Begin Skirmish", 60, 988, 250, 52, () =>
                {
                    if (enc.IsOptional) StartOptionalEncounter(id);
                    else { chapter = MainIndex(enc); StartMatch(false); }
                }, true, true);
            }
            TableButton("Skills", 326, 988, 100, 52, () => Go(Page.Skills));
            TableButton("Deck", 436, 988, 96, 52, () => Go(Page.Collection));
        }

        private void StartOptionalEncounter(string encounterId)
        {
            var enc = CampaignMeta.Encounters.FirstOrDefault(e => e.Id == encounterId);
            if (enc == null || !enc.IsOptional) return;
            if (!string.IsNullOrEmpty(enc.UnlockAfter) && !EncounterCleared(enc.UnlockAfter)) return;
            StopAllCoroutines();
            if (!Campaign.LegalDeck(profile.deck, owned))
            {
                profile.deck = Campaign.Starter;
                Save();
            }
            ResetMatchState();
            returnPage = Page.Story;
            duel = false;
            tutorialMatch = false;
            activeEncounterId = enc.Id;
            var foe = CampaignMeta.OptionalFoe(enc.Id);
            var rules = SnapshotCampaignRules(enc.Id);
            match = new Match(profile.deck, Catalog.Deck(Catalog.ThemedDecks[foe.Deck]), profile.hero, foe.Hero, foe.First, foe.Second,
                Environment.TickCount, foe.Health, rules);
            Go(Page.Battle);
            DealOpeningHand();
        }
    }
}
