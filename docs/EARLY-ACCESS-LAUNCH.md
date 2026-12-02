# Early Access launch checklist

What the code already does, and what still needs a human (Steamworks account, store page, legal text).

## In the game (done, not Unity-verified)
- Founders Edition entitlement switch: `Assets/Scripts/Client/Entitlements.cs`. Unlocks every base-set card
  (Faction not `P`/`X`) and the Founders card back. Free players keep campaign/ranked/rewards.
- Dev toggle for testing: Founders overlay, "Dev: grant Founders" (Editor and development builds only).
- Rewards loop: Embers + XP per match, player level, level-up Embers, card back every 5th level.
- Turn timer (75 s, optional), confirm-plays option, death-cause captions, recent plays list, build stamp.

## Added for Early Access readiness
- **Honest mode labels:** Ranked and Casual are played against computer rivals (the game has no networking).
  In-game text now says so, the queue reads "Summoning a rival", and the About screen states that online play is planned.
  Your Steam store text must say the same: do not advertise online multiplayer.
- **About screen** (home screen, "About"): version, Early Access note, credits, privacy statement, support tools.
- **Save safety:** the previous save is kept as a backup and restored if the current one is unreadable; About has
  "Copy save data" and "Restore save" (clipboard) for manual backups.
- **Error log:** errors and exceptions are written to `dawnwager-log.txt` in the player data folder; About has
  "Open log folder" so testers can send it with bug reports.
- Version set to 0.7.0 in Project Settings.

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

## Status as of build ea-34 (code complete without Unity verification)
Done: online client + server (see ONLINE-SERVER-HOSTING.md), top pop-up layer, lit lane zones, framed unit medallions, figure-shaped hit boxes and
outlines, oval drop-target rings, spell/draw/legendary animations, per-spell sounds + music ducking, enemy speed setting, F8 feedback capture,
screen fades. Everything needs a Unity Play-Mode review: send Console output and a recording.
Needs the Unity editor (cannot be written blind): retained battle views (persistent card objects), post-processing + particle packages,
TextMeshPro migration, foil shader.
Needs you: Founders decision (cosmetic vs card unlock), Steamworks setup, store assets, legal text.
