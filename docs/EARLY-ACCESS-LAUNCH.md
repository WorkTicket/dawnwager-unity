# Early Access launch checklist

What the code already does, and what still needs a human (Steamworks account, store page, legal text).

## In the game (done, not Unity-verified)
- Founders Edition entitlement switch: `Assets/Scripts/Client/Entitlements.cs`. Unlocks every base-set card
  (Faction not `P`/`X`) and the Founders card back. Free players keep campaign/ranked/rewards.
- Dev toggle for testing: Founders overlay, "Dev: grant Founders" (Editor and development builds only).
- Rewards loop: Embers + XP per match, player level, level-up Embers, card back every 5th level.
- Turn timer (75 s, optional), confirm-plays option, death-cause captions, recent plays list, build stamp.

## Needs you
1. **Steamworks app + store page.** Create the app, set `SteamStoreAppId` in `Entitlements.cs`.
2. **Founders as a Steam DLC (or a second package).** Put its App ID in `SteamFoundersDlcAppId`.
3. **Steamworks.NET.** Add the package, define the scripting symbol `STEAMWORKS_NET`, and add a `SteamManager`
   that initialises Steam. `OwnsFoundersOnPlatform()` then reads `SteamApps.BIsSubscribedApp`.
4. **Store assets.** Capsules, screenshots (use real battles), trailer, short and long description, Early Access
   section describing what is unfinished and the roadmap.
5. **Legal.** Privacy policy and EULA links; credit text for third-party assets (the Vinish VFX CC BY 4.0 credit is
   already in Options).
6. **Build hygiene.** Remove or gate the dev tools, set `Application.version`, bump `BuildStamp` or replace it with
   a real version string, test a clean install with no PlayerPrefs.
7. **Playtests.** At least a few full sessions on each target resolution. Check the Unity review lists in
   `ArtBrief/VFX/CLAUDE-VFX-IMPLEMENTATION.md` and the card-art checklist.
8. **Save safety.** Profile lives in PlayerPrefs. Consider Steam Cloud or an exported save before launch.

## Decide before launch
- Founders price and what is promised in the store text (only promise what ships).
- Whether the Founders card back should stay exclusive.
