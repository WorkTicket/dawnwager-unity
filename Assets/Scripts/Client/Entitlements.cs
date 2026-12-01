using System.Linq;
using UnityEngine;

namespace Wolfsun
{
    /// <summary>
    /// Founders Edition: a one-time purchase that unlocks every base-set card and a founder card back.
    /// The purchase itself happens on Steam. This file only asks "does this player own it?" through one switch point,
    /// so wiring in Steamworks later means filling in <see cref="OwnsFoundersOnPlatform"/> and nothing else.
    /// </summary>
    public sealed partial class Game
    {
        /// <summary>Steam App ID (or DLC App ID) of the store page. 0 means "not published yet".</summary>
        private static readonly uint SteamStoreAppId = 0;
        private static readonly uint SteamFoundersDlcAppId = 0;
        private const string FoundersCardBack = "Foundry/CardBack-Legend";
        private const string FoundersPrefKey = "wolfsun.founders.dev";

        private bool showFounders;

        /// <summary>True when the platform says this player bought the Founders Edition.</summary>
        private static bool OwnsFoundersOnPlatform()
        {
            // 0 means the Founders DLC is not published yet. Reading the id here keeps the field live
            // (and silent) when STEAMWORKS_NET is off; the Steamworks call stays behind that define.
            if (SteamFoundersDlcAppId == 0) return false;
#if STEAMWORKS_NET
            // Requires the Steamworks.NET package and an initialised SteamManager.
            if (Steamworks.SteamManager.Initialized)
                return Steamworks.SteamApps.BIsSubscribedApp(new Steamworks.AppId_t(SteamFoundersDlcAppId));
#endif
            return false;
        }

        private static bool DevFounders => (Application.isEditor || Debug.isDebugBuild) && PlayerPrefs.GetInt(FoundersPrefKey, 0) != 0;

        private bool IsFounder => OwnsFoundersOnPlatform() || DevFounders;

        /// <summary>Adds everything Founders Edition grants. Safe to call repeatedly.</summary>
        private void ApplyFounders()
        {
            if (!IsFounder) return;
            foreach (var card in Catalog.All.Where(c => c.Faction != 'P' && c.Faction != 'X')) owned.Add(card.Id);
            if (!profile.unlockedCardBacks.Contains(FoundersCardBack))
                profile.unlockedCardBacks = profile.unlockedCardBacks.Concat(new[] { FoundersCardBack }).ToArray();
        }

        private void FoundersOverlay()
        {
            ViewportShade("Founders shade", new Color(0, 0, 0, .78f));
            ChromeModal(root, "Founders", 460, 90, 1000, 900);
            OutlinedText(root, "Founders Edition", 460, 112, 1000, 70, 54, Gold, true, TextAnchor.MiddleCenter, 30);
            SafeText(root, IsFounder ? "Thank you for backing Dawnwager. Everything below is yours." : "Back the game from day one and own every card in the base set.",
                520, 190, 880, 44, 24, IsFounder ? AllySage : Muted, false, TextAnchor.MiddleCenter, 14);

            string[] perks =
            {
                "Every base-set card unlocked from the start, for deckbuilding in all modes",
                "Exclusive Founders card back",
                "A Founder mark on the home screen",
            };
            float y = 270;
            foreach (var perk in perks)
            {
                OutlinedText(root, "◆", 540, y, 40, 56, 26, Gold, true, TextAnchor.MiddleCenter, 16);
                SafeText(root, perk, 590, y, 800, 56, 24, White, false, TextAnchor.MiddleLeft, 14);
                y += 66;
            }
            SafeText(root, "Free players keep the full campaign, ranked ladder and every reward earned through play. Founders simply skip the unlock grind.",
                540, 560, 840, 90, 20, Muted, false, TextAnchor.UpperLeft, 13);

            if (IsFounder)
                OutlinedText(root, "FOUNDER", 460, 690, 1000, 70, 48, AllySage, true, TextAnchor.MiddleCenter, 28);
            else if (SteamStoreAppId != 0)
                TableButton("View on Steam", 660, 690, 600, 72, () => Application.OpenURL("https://store.steampowered.com/app/" + SteamStoreAppId), true, true);
            else
                SafeText(root, "The Founders Edition will be available on Steam at Early Access launch.", 540, 700, 840, 50, 24, Gold, true, TextAnchor.MiddleCenter, 14);

            if (!IsFounder)
                TableButton("Restore purchase", 760, 786, 400, 52, () =>
                {
                    ApplyFounders();
                    status = IsFounder ? "Founders Edition restored." : "No Founders Edition found on this account.";
                    Render();
                });
            if (Application.isEditor || Debug.isDebugBuild)
                TableButton(DevFounders ? "Dev: remove Founders" : "Dev: grant Founders", 760, 846, 400, 44, () =>
                {
                    PlayerPrefs.SetInt(FoundersPrefKey, DevFounders ? 0 : 1);
                    LoadOwned();
                    Render();
                });
            TableButton("Close", 760, 918, 400, 56, () => { showFounders = false; UiSound("close"); Render(); }, true, true);
        }
    }
}
