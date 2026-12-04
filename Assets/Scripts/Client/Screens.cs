using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Wolfsun
{
    /// <summary>Shared screens: navigation, home, settings, card inspect, rules and the battle outcome.</summary>
    public sealed partial class Game
    {
        private Page returnPage = Page.Home;

        // ---------------------------------------------------------------- navigation

        private void Nav()
        {
            Gradient(root, "Nav shade", 0, 0, 1920, 130, new Color(.016f, .024f, .04f, .92f), new Color(.016f, .024f, .04f, 0f), true);
            TableButton("‹  Home", 40, 24, 160, 52, () => { UiSound("tab"); Go(Page.Home); });
            (string label, Page target)[] tabs =
            {
                ("Play", Page.Play), ("Campaign", Page.Story), ("Collection", Page.Collection),
                ("Career", Page.Career), ("Skills", Page.Skills)
            };
            for (int i = 0; i < tabs.Length; i++)
            {
                var tab = tabs[i];
                bool current = page == tab.target;
                float x = 250 + i * 170;
                TextLink(tab.label, x, 26, 160, 52, 28, current ? Gold : Muted, () => { if (!current) { UiSound("tab"); Go(tab.target); } });
                if (current) ColorBox(root, "Tab line", x, 78, 130, 3, Gold);
            }
            ChromePanel(root, "Wallet", 1500, 22, 260, 56, "Panel");
            Pic(root, Foundry + "Attack", 1514, 30, 40, 40);
            Label(root, profile.embers + " Embers", 1562, 22, 190, 56, 24, Gold, true, TextAnchor.MiddleLeft);
            TextLink("Options", 1780, 26, 120, 52, 24, new Color32(207, 213, 216, 255), () => { settings = true; UiSound("open"); Render(); });
        }

        /// <summary>Page heading with a soft gold rule, drawn just below the navigation bar.</summary>
        private void Banner(string title, string subtitle)
        {
            OutlinedText(root, title, 120, 116, 1100, 60, 48, Gold, true, TextAnchor.MiddleLeft, 28);
            if (!string.IsNullOrEmpty(subtitle))
                SafeText(root, subtitle, 124, 176, 1500, 30, 21, Muted, false, TextAnchor.MiddleLeft, 14);
            Gradient(root, "Banner rule", 120, 222, 1100, 2, new Color(GoldEdge.r, GoldEdge.g, GoldEdge.b, .7f), new Color(GoldEdge.r, GoldEdge.g, GoldEdge.b, 0f), false);
        }

        // ---------------------------------------------------------------- home

        private void ModeTile(string art, string title, string sub, float x, float y, Action click)
        {
            const float w = 400, h = 225;
            var tile = Box(root, title, x, y, w, h);
            var image = tile.gameObject.AddComponent<RawImage>();
            image.texture = Texture(Foundry + "Mode-" + art);
            if (image.texture == null) image.color = Slate;
            Click(tile, () => { UiSound("click"); click(); }, true, image).transition = Selectable.Transition.None;
            var relay = tile.gameObject.AddComponent<PointerRelay>();
            relay.Enter = () =>
            {
                var hover = Texture(Foundry + "Mode-" + art + "Hover");
                if (hover != null) image.texture = hover;
                UiSound("hover");
            };
            relay.Exit = () =>
            {
                var normal = Texture(Foundry + "Mode-" + art);
                if (normal != null) image.texture = normal;
            };
            OutlinedText(root, title, x, y + h + 6, w, 40, 30, Gold, true, TextAnchor.MiddleCenter, 18);
            SafeText(root, sub, x + 8, y + h + 46, w - 16, 30, 19, Muted, false, TextAnchor.MiddleCenter, 12);
        }

        private void Home()
        {
            Gradient(root, "Left shade", 0, 0, 1100, 1080, new Color(.016f, .024f, .04f, .9f), new Color(.016f, .024f, .04f, 0f), false);
            Gradient(root, "Bottom shade", 0, 800, 1920, 280, new Color(.016f, .024f, .04f, 0f), new Color(.016f, .024f, .04f, .7f), true);
            FitSafe(root, Identity + "Emblem", 110, 86, 92, 92);
            FitSafe(root, Identity + "Wordmark", 216, 108, 560, 52);
            Label(root, "RAGNARÖK · EARLY ACCESS", 220, 166, 560, 26, 18, Brass, false);
            bool finished = profile.progress >= Campaign.Chapters.Length;
            TableButton("Play", 110, 290, 360, 86, () => Go(Page.Play), true, true);
            // One consistent column of menu plates: the primary action first, the rest at a calm, equal size.
            string[] names = { "Campaign", "Collection", "Career" };
            for (int i = 0; i < names.Length; i++)
            {
                float y = 400 + i * 78;
                string n = names[i];
                Action act = n == "Collection" ? (Action)(() => Go(Page.Collection))
                    : n == "Campaign" ? () => { chapter = Campaign.ChapterAtProgress(profile.progress); Go(Page.Story); }
                    : (Action)(() => Go(Page.Career));
                TableButton(n, 110, y, 360, 62, act);
                if (n == "Campaign")
                {
                    ColorBox(root, "Chapter tag", 366, y + 16, 90, 30, Gold, false);
                    Label(root, finished ? "Cleared" : "Ch. " + (Campaign.ChapterAtProgress(profile.progress) + 1), 366, y + 16, 90, 30, 18, InkOnGold, true, TextAnchor.MiddleCenter);
                }
            }
            HomeFooter();

            // player plate and wallet (top right)
            var hero = Hero.Info(profile.hero);
            ChromePanel(root, "Wallet", 1500, 22, 380, 56, "Panel");
            Pic(root, Foundry + "Attack", 1516, 30, 40, 40);
            Label(root, profile.embers + " Embers", 1564, 22, 300, 56, 24, Gold, true, TextAnchor.MiddleLeft);
            LevelOf(profile.xp, out int homeLevel, out int homeInto, out int homeNeed);
            SafeText(root, "Level " + homeLevel + " · " + homeInto + "/" + homeNeed + " XP", 1564, 72, 300, 24, 18, Muted, false, TextAnchor.MiddleLeft, 13);
            CirclePortrait(root, HeroArt(profile.hero), 1418, 18, 64, HeroFrameArt(profile.hero));
            Label(root, hero.Name, 1170, 24, 232, 28, 21, White, true, TextAnchor.MiddleRight);
            Label(root, Ladder.DisplayName(profile.ladderAbsolute, profile.legendPlace), 1170, 52, 232, 26, 18, Muted, false, TextAnchor.MiddleRight);

            // daily quests (bottom right)
            RefreshDailies();
            ChromePanel(root, "Dailies", 1380, 640, 490, 300, "Panel");
            OutlinedText(root, "Daily quests", 1408, 652, 300, 40, 26, Gold, true, TextAnchor.MiddleLeft, 16);
            for (int i = 0; i < profile.dailies.Count && i < 3; i++)
            {
                var quest = profile.dailies[i];
                float y = 704 + i * 70;
                SafeText(root, quest.label, 1408, y, 330, 28, 20, quest.progress >= quest.target ? AllySage : White, false, TextAnchor.MiddleLeft, 12);
                ColorBox(root, "bar", 1408, y + 38, 300, 10, new Color(1, 1, 1, .12f));
                ColorBox(root, "bar fill", 1408, y + 38, 300 * Mathf.Clamp01((float)quest.progress / Mathf.Max(1, quest.target)), 10, quest.claimed ? AllySage : Brass);
                Label(root, quest.progress + "/" + quest.target, 1716, y + 26, 66, 28, 18, Muted, false, TextAnchor.MiddleLeft);
                Label(root, "+" + quest.rewardEmbers, 1766, y + 2, 90, 26, 20, Gold, true, TextAnchor.MiddleRight);
            }
            Label(root, profile.wins + " wins · " + profile.losses + " losses", 1380, 948, 490, 30, 18, Muted, false, TextAnchor.MiddleRight);
            if (!string.IsNullOrEmpty(status)) Label(root, status, 120, 930, 900, 40, 20, Gold, false, TextAnchor.MiddleLeft);
        }

        private bool quitArmed;

        /// <summary>Closes the game (stops Play Mode in the Editor) after saving.</summary>
        private void QuitGame()
        {
            PlayerPrefs.Save();
            Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /// <summary>Two-step quit: the first press arms it, the second leaves, so a stray click cannot close the game.</summary>
        private void QuitPressed()
        {
            if (!quitArmed) { quitArmed = true; UiSound("deny"); Render(); return; }
            QuitGame();
        }

        /// <summary>Bottom bar of the home screen: help and info on the left, Options and Quit on the right.</summary>
        private void HomeFooter()
        {
            Gradient(root, "Footer shade", 0, 972, 1920, 108, new Color(.016f, .024f, .04f, 0f), new Color(.016f, .024f, .04f, .94f), true);
            ColorBox(root, "Footer rule", 0, 1002, 1920, 1, new Color(GoldEdge.r, GoldEdge.g, GoldEdge.b, .45f));
            bool learn = !profile.tutorialDone;
            const float y = 1016, h = 48;
            float x = 110;
            TableButton(learn ? "Learn to Play" : "Practice Basics", x, y, 210, h, () => StartTutorial(), true, learn); x += 222;
            TableButton("How It Works", x, y, 190, h, () => OpenRules()); x += 202;
            TableButton(IsFounder ? "Founder ✦" : "Founders Edition", x, y, 220, h, () => { showFounders = true; UiSound("open"); Render(); }); x += 232;
            TableButton("About", x, y, 130, h, () => { showAbout = true; UiSound("open"); Render(); });
            SafeText(root, "v" + Application.version + " · early access · build " + BuildStamp, 840, 1024, 600, 30, 18, Quiet, false, TextAnchor.MiddleCenter, 10);
            TableButton("Options", 1480, y, 150, h, () => { settings = true; UiSound("open"); Render(); });
            TableButton(quitArmed ? "Click to quit" : "Quit", 1644, y, 176, h, QuitPressed, true, quitArmed);
        }

        // ---------------------------------------------------------------- settings

        private void VolumeControl(string name, AudioSource source, string key, int y)
        {
            // Everything sits inside the modal frame (x 660-1260): label, minus, ten clickable notches, plus, percentage.
            Label(root, name, 700, y, 150, 56, 26, White, true);
            float stored = PlayerPrefs.GetFloat(key, key == "wolfsun.music" ? .62f : .8f);
            int level = Mathf.RoundToInt(Mathf.Clamp01(stored) * 10f);
            TableButton("-", 850, y, 60, 56, () => ChangeVolume(key, (level - 1) / 10f));
            for (int i = 0; i < 10; i++)
            {
                int target = i + 1;
                var notch = Box(root, name + " notch " + target, 920 + i * 19, y + 6, 18, 44);
                var img = notch.gameObject.AddComponent<Image>();
                img.color = new Color(0, 0, 0, 0.001f);
                ColorBox(notch, "bar", 0, 44 - (12 + i * 2.5f), 18, 12 + i * 2.5f, i < level ? Gold : new Color(1, 1, 1, .16f));
                Click(notch, () => ChangeVolume(key, target / 10f)).transition = Selectable.Transition.None;
            }
            TableButton("+", 1116, y, 60, 56, () => ChangeVolume(key, (level + 1) / 10f));
            SafeText(root, level * 10 + "%", 1176, y, 70, 56, 20, Muted, false, TextAnchor.MiddleLeft, 14);
        }

        /// <summary>Single place volume changes: the saved value is the truth, applied to every audio source at once.</summary>
        private void ChangeVolume(string key, float value)
        {
            value = Mathf.Clamp01(Mathf.Round(value * 10f) / 10f);
            PlayerPrefs.SetFloat(key, value);
            PlayerPrefs.Save();
            if (key == "wolfsun.music")
            {
                if (score != null) score.volume = value;
                if (menuAmbience != null) menuAmbience.volume = .22f * Mathf.Clamp01(value * 1.6f);
            }
            else
            {
                if (sfx != null) sfx.volume = value;
                if (sfxPool != null) foreach (var pooled in sfxPool) if (pooled != null) pooled.volume = value;
                SoundVaried("target-confirm", .02f); // audible preview of the new level
            }
            Render();
        }

        /// <summary>Bumped with each pushed change so a tester can confirm which build they are looking at.</summary>
        private const string BuildStamp = "ea-61";

        private bool concedeArmed, refundArmed;

        private void Settings()
        {
            ViewportShade("Settings shade", new Color(0, 0, 0, .66f));
            ChromeModal(root, "Settings", 660, 90, 600, 900);
            OutlinedText(root, page == Page.Battle ? "Paused" : "Options", 660, 112, 600, 60, 44, Gold, true, TextAnchor.MiddleCenter, 24);
            SettingsHeading("AUDIO", 168);
            VolumeControl("Music", score, "wolfsun.music", 190);
            VolumeControl("Effects", sfx, "wolfsun.effects", 252);
            SettingsHeading("GAMEPLAY", 316);
            ToggleRow("Reduce motion", 340, reduceMotion, () => { reduceMotion = !reduceMotion; PlayerPrefs.SetInt("wolfsun.reduceMotion", reduceMotion ? 1 : 0); Render(); });
            ToggleRow("Screen shake", 390, shakeOn, () => { shakeOn = !shakeOn; PlayerPrefs.SetInt("wolfsun.shake", shakeOn ? 1 : 0); Render(); });
            ToggleRow("Fullscreen", 440, Screen.fullScreen, () => { ToggleFullscreen(); Render(); }, !Application.isEditor);
            ToggleRow("Turn timer (75 s)", 490, turnTimerOn, () => { turnTimerOn = !turnTimerOn; PlayerPrefs.SetInt("wolfsun.turnTimer", turnTimerOn ? 1 : 0); Render(); });
            ToggleRow("Confirm card plays", 540, confirmPlays, () => { confirmPlays = !confirmPlays; PlayerPrefs.SetInt("wolfsun.confirmPlays", confirmPlays ? 1 : 0); Render(); });
            SettingsHeading("OPPONENT SKILL", 598);
            string[] levels = { "Easy", "Normal", "Hard" };
            for (int i = 0; i < 3; i++)
            {
                int level = i;
                TableButton(levels[i], 700 + i * 188, 622, 176, 44, () => { profile.aiDifficulty = level; Save(); Render(); }, true, profile.aiDifficulty == level);
            }
            SafeText(root, "Applies to practice and campaign. The tutorial always uses Easy.", 700, 672, 520, 28, 18, Quiet, false, TextAnchor.UpperLeft, 14);
            TableButton("How It Works", 700, 708, 520, 42, () => { settings = false; OpenRules(); });
            bool inMatch = page == Page.Battle && match != null && match.Winner < 0;
            if (inMatch)
                TableButton(concedeArmed ? "Really concede?" : "Concede Match", 700, 758, 520, 42, () =>
                {
                    if (!concedeArmed) { concedeArmed = true; UiSound("deny"); Render(); return; }
                    concedeArmed = false;
                    settings = false;
                    if (online) OnlineConcede();
                    match.Surrender(Me);
                    Schedule();
                    Render();
                });
            else if (page != Page.Home)
                TableButton("Main Menu", 700, 758, 520, 42, () => Go(Page.Home));
            TableButton(quitArmed ? "Click again to quit" : "Quit Game", 700, 808, 520, 42, QuitPressed, true, quitArmed);
            TableButton(page == Page.Battle ? "Resume" : "Close", 700, 858, 520, 56, () => { settings = false; concedeArmed = false; quitArmed = false; PlayerPrefs.Save(); UiSound("close"); Render(); }, true, true);
            SafeText(root, "VFX: vinish.dev (https://vinish.dev/free-vfx), CC BY 4.0 · build " + BuildStamp, 700, 922, 520, 26, 18, Quiet, false, TextAnchor.MiddleCenter, 14);
        }

        private void SettingsHeading(string text, float y)
        {
            SafeText(root, text, 700, y, 360, 24, 18, Brass, true, TextAnchor.MiddleLeft, 14);
            ColorBox(root, "Rule", 700, y + 24, 520, 1, new Color(1, 1, 1, .14f));
        }

        /// <summary>A full-width settings row with a pill switch; the whole row is the click target.</summary>
        private void ToggleRow(string label, float y, bool on, Action toggle, bool enabled = true)
        {
            var row = ColorBox(root, label + " row", 700, y, 520, 48, new Color(1, 1, 1, .05f), true);
            Click(row, enabled ? toggle : null, enabled).transition = Selectable.Transition.None;
            HoverCue(row, () => enabled, true);
            Label(row, label, 16, 0, 340, 48, 24, enabled ? White : Quiet, false);
            var track = ColorBox(row, "Switch", 424, 9, 80, 30, on ? Gold : new Color(1, 1, 1, .2f));
            ColorBox(track, "Knob", on ? 52 : 4, 3, 24, 24, on ? new Color32(40, 28, 10, 255) : White);
        }


        // ---------------------------------------------------------------- inspect

        private void Inspect()
        {
            if (inspected == null) return;
            Card card;
            try { card = Catalog.Get(inspected); } catch (InvalidOperationException) { inspected = null; return; }
            var shade = ViewportShade("Inspect shade", new Color(0, 0, 0, .74f));
            Click(shade, () => { inspected = null; UiSound("close"); Render(); }, true).transition = Selectable.Transition.None;
            const int w = 480, h = 680;
            PaperCard(card, 380, 190, w, h, card.Cost, false, root, true);
            ChromePanel(root, "Details", 900, 190, 640, 680, "Panel");
            OutlinedText(root, card.Name, 930, 210, 580, 56, 40, card.Legendary ? Gold : White, true, TextAnchor.MiddleLeft, 22);
            string stats = card.Kind == Kind.Unit
                ? card.Cost + " Charge · " + card.Attack + " Attack · " + card.Health + " Health"
                : card.Kind == Kind.Prophecy ? "Prophecy" : card.Cost + " Charge";
            SafeText(root, FactionName(card.Faction) + " " + KindName(card) + " · " + stats, 930, 266, 580, 34, 22, Gold, false, TextAnchor.MiddleLeft, 14);
            SafeText(root, RulesText.Describe(card), 930, 310, 580, 150, 24, White, false, TextAnchor.UpperLeft, 14);
            int row = 0;
            foreach (var term in RulesText.Terms(card).Take(5))
            {
                SafeText(root, term.Key, 930, 470 + row * 70, 580, 26, 21, Gold, true, TextAnchor.MiddleLeft, 13);
                SafeText(root, term.Value, 930, 496 + row * 70, 580, 42, 17, Muted, false, TextAnchor.UpperLeft, 13);
                row++;
            }
            TableButton("Close", 930, 800, 580, 56, () => { inspected = null; UiSound("close"); Render(); }, true, true);
        }

        // ---------------------------------------------------------------- rules

        private static readonly string[] HowToPlay =
        {
            "Two lanes, West and East. Each lane holds up to three Units and one Site per side.",
            "From round 2 one lane is contested, and the contested lane flips every round.",
            "Charge is your mana. It rises by one each round up to ten and refills at round start.",
            "On your turn play a card, march a Unit to the other lane, attack, use your hero power (2 Charge) or pass.",
            "Attack an enemy Unit, or strike the Bastion if the lane has none. Guards must be struck first.",
            "When both sides pass the round ends. The side with more Seal Power in the contested lane claims a Seal.",
            "Claim six Seals, or break the enemy Bastion (24 health), to win. Your hand holds at most eight cards.",
            "Prophecies fire on rounds three and five and change the board for everyone.",
            "Right-click or hold the pointer on any card to read its full rules."
        };

        private void OpenRules()
        {
            showRules = true;
            UiSound("open");
            Render();
        }

        private void RulesOverlay()
        {
            ViewportShade("Rules shade", new Color(0, 0, 0, .72f));
            ChromeModal(root, "Rules", 260, 70, 1400, 940);
            OutlinedText(root, "How It Works", 260, 92, 1400, 60, 44, Gold, true, TextAnchor.MiddleCenter, 24);
            var scroll = ScrollPanel(root, 320, 170, 1280, 740, 140 + HowToPlay.Length * 70 + RulesText.Keywords.Count * 86 + 80);
            float y = 0;
            foreach (string line in HowToPlay)
            {
                Label(scroll, (y / 70 + 1).ToString(), 8, y + 8, 46, 46, 28, Gold, true, TextAnchor.MiddleCenter);
                SafeText(scroll, line, 70, y, 1180, 66, 25, White, false, TextAnchor.MiddleLeft, 15);
                y += 70;
            }
            y += 20;
            Label(scroll, "Keywords", 8, y, 600, 50, 34, Gold, true);
            y += 56;
            foreach (var pair in RulesText.Keywords)
            {
                Label(scroll, pair.Key, 8, y, 280, 36, 24, Gold, true);
                SafeText(scroll, pair.Value, 300, y, 940, 80, 20, Muted, false, TextAnchor.UpperLeft, 13);
                y += 86;
            }
            TableButton("Close", 760, 928, 400, 64, () => { showRules = false; UiSound("close"); Render(); }, true, true);
        }

        // ---------------------------------------------------------------- outcome

        private void Outcome()
        {
            bool won = result == "Victory";
            Gradient(root, "Fade", 0, 0, 1920, 1080, new Color(.016f, .024f, .04f, .1f), new Color(.016f, .024f, .04f, .45f), true);
            Gradient(root, "Right shade", 700, 0, 1220, 1080, new Color(.016f, .024f, .04f, 0f), new Color(.016f, .024f, .04f, .85f), false);
            if (match != null)
            {
                var holder = Box(root, "Hero", 140, 220, 560, 700);
                Shade(holder, 40, 640, 480, 70, new Color(0, 0, 0, .8f));
                CutFit(holder, "Heroes/" + match.Players[Me].Hero, 560, 660, won ? Color.white : new Color(.6f, .6f, .66f, 1f));
            }
            OutlinedText(root, result.ToUpperInvariant(), 900, 70, 920, 150, 120, won ? Gold : result == "Draw" ? White : EnemyCopper, true, TextAnchor.MiddleLeft, 60);
            if (match != null)
                SafeText(root, "Seals " + match.Players[Me].Seals + " – " + match.Players[Foe].Seals + " · Round " + match.Round, 906, 224, 900, 36, 26, White, false, TextAnchor.MiddleLeft, 16);
            if (match != null)
                SafeText(root, "You: " + matchPlays[0] + " cards, " + matchAttacks[0] + " attacks   ·   Foe: " + matchPlays[1] + " cards, " + matchAttacks[1] + " attacks",
                    906, 258, 900, 26, 19, Muted, false, TextAnchor.MiddleLeft, 12);
            float y = 290;
            if (lastReward.embers > 0 || lastReward.xp > 0)
            {
                ChromePanel(root, "Rewards", 900, y, 920, 84, "Panel");
                OutlinedText(root, "+" + lastReward.embers + " Embers", 924, y + 6, 260, 38, 28, Gold, true, TextAnchor.MiddleLeft, 16);
                SafeText(root, "+" + lastReward.xp + " XP" + (lastReward.levelEmbers > 0 ? "   ·   Level up! +" + lastReward.levelEmbers + " Embers" : ""), 924, y + 44, 620, 30, 20,
                    lastReward.levelAfter > lastReward.levelBefore ? AllySage : White, false, TextAnchor.MiddleLeft, 12);
                LevelOf(profile.xp, out int level, out int into, out int need);
                SafeText(root, "Level " + level, 1560, y + 8, 240, 30, 24, Gold, true, TextAnchor.MiddleRight, 14);
                ColorBox(root, "XP track", 1560, y + 48, 240, 12, new Color(1, 1, 1, .16f));
                ColorBox(root, "XP fill", 1560, y + 48, 240f * into / Mathf.Max(1, need), 12, Gold);
                y += 94;
            }
            if (!string.IsNullOrEmpty(status))
            {
                SafeText(root, status, 906, y, 900, 36, 22, Gold, false, TextAnchor.MiddleLeft, 14);
                y += 44;
            }
            if (won && rewardCards.Length > 0)
            {
                ChromePanel(root, "Reward panel", 900, y, 920, 236, "Panel");
                OutlinedText(root, "New cards unlocked", 930, y + 6, 600, 40, 28, Gold, true, TextAnchor.MiddleLeft, 18);
                int shown = Mathf.Min(rewardCards.Length, 7);
                float cw = 92, ch = cw * 590f / 416f;
                for (int i = 0; i < shown; i++) FullCard(rewardCards[i], 926 + i * (cw + 8), y + 52, cw, ch, null);
                if (rewardCards.Length > shown)
                    Label(root, "+" + (rewardCards.Length - shown) + " more in your Collection", 930, y + 198, 860, 30, 19, Muted, false, TextAnchor.MiddleLeft);
                y += 246;
            }
            else if (won && !duel && !tutorialMatch)
            {
                SafeText(root, "Chapter replayed. First clears earn new cards, skill points and relics.", 906, y, 900, 40, 22, Muted, false, TextAnchor.MiddleLeft, 14);
                y += 50;
            }
            if (won && pendingRelicChoices != null && pendingRelicChoices.Length > 0)
            {
                ChromePanel(root, "Relic panel", 900, y, 920, 214, "Panel");
                OutlinedText(root, "Choose a relic", 930, y + 6, 560, 40, 28, Gold, true, TextAnchor.MiddleLeft, 18);
                int n = pendingRelicChoices.Length;
                for (int i = 0; i < n; i++)
                {
                    var relic = CampaignMeta.Relic(pendingRelicChoices[i]);
                    if (relic == null) continue;
                    string id = relic.Id;
                    float rx = 930 + i * 290;
                    int index = Array.FindIndex(CampaignMeta.Relics, r => r.Id == id);
                    FitSafe(root, "Campaign/Relic" + (index + 1), rx, y + 54, 80, 80);
                    Label(root, relic.Name, rx + 86, y + 52, 196, 30, 21, Gold, true);
                    SafeText(root, relic.Summary, rx + 86, y + 82, 196, 56, 16, White, false, TextAnchor.UpperLeft, 13);
                    TableButton("Take", rx + 86, y + 154, 130, 44, () => ChoosePendingRelic(id), true, true);
                }
                TableButton("Skip relic", 1650, y + 8, 150, 40, () => SkipPendingRelic());
                y += 224;
            }
            // "Next up": always show the nearest goal, so every match ends with a reason to play one more.
            {
                LevelOf(profile.xp, out int nl, out int nInto, out int nNeed);
                string next = (nNeed - nInto) + " XP to Level " + (nl + 1);
                DailyQuest near = null;
                foreach (var q in profile.dailies) if (!q.claimed && q.progress < q.target && (near == null || (q.target - q.progress) < (near.target - near.progress))) near = q;
                if (near != null) next = near.label + " · " + near.progress + "/" + near.target + "   ·   " + next;
                ChromePanel(root, "Next up", 900, Mathf.Min(y, 880), 920, 56, "Panel");
                SafeText(root, "NEXT UP   " + next, 924, Mathf.Min(y, 880) + 6, 880, 44, 20, Gold, false, TextAnchor.MiddleLeft, 14);
                y += 66;
            }
            float by = Mathf.Min(y + 10, 960);
            TableButton(won && CanContinueChapter ?
                (NextCampaignBattle(chapter) == Campaign.SkirmishesPerChapter ? "Challenge Boss" : "Next Battle") : "Continue",
                900, by, 360, 76, () => { if (won && CanContinueChapter) StartMatch(false); else LeaveOutcome(); }, true, true);
            if (won && CanContinueChapter) TableButton("Campaign Map", 1290, by, 270, 76, LeaveOutcome);
            if (duel && !tutorialMatch) TableButton("Play Again", 1290, by, 270, 76, () => StartMatch(true));
            else if (!won && !duel && !tutorialMatch) TableButton("Try Again", 1290, by, 270, 76, () =>
            {
                if (activeCampaignBattle >= 0) StartMatch(false);
                else StartOptionalEncounter(activeEncounterId);
            });
            else if (tutorialMatch) TableButton("Replay Tutorial", 1290, by, 270, 76, () => StartTutorial());
        }

        private void LeaveOutcome()
        {
            var target = tutorialMatch ? Page.Home : returnPage;
            if (target == Page.Story && result == "Victory") chapter = Campaign.ChapterAtProgress(profile.progress);
            Go(target);
        }
    }
}
