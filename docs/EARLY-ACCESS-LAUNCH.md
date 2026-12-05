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

## Status as of build ea-56 (code complete, not run in Unity)
Updated 2026-12-03. Earlier notes above are history; where they disagree, this section wins.

**Changed since the earlier notes**
- Online duels exist (client plus .NET server, hardened with per-IP and rate limits; see `ONLINE-SERVER-HOSTING.md`).
  Store text may mention online play only after a server is actually hosted and tested.
- The enemy speed setting is gone; pacing is fixed and slower.
- Factions are realms and heroes lead them (4 per faction). Balance is simulated (`BALANCE-SIMULATION.md`).
- Every campaign chapter is nine rising skirmishes plus a boss (`CAMPAIGN-BALANCE.md`).
- Battle table has a guide line that says what to do now, plus a key for unit symbols.

**Ship blockers (only a person can do these)**
1. Open the project in Unity 6000.5.9f1, fix compile errors (none of the client code has ever been compiled; only syntax-checked), then play every screen.
2. Run the checks in `ArtBrief/CLAUDE-UNITY-ART-HANDOFF.md` and the VFX review list. The 161-row card-art checklist has no rows marked done.
3. Steamworks app, store page, Founders DLC, Steamworks.NET (section above).
4. Privacy policy and EULA text, hosted at a URL.
5. A hosted game server with TLS if online play is advertised; otherwise say "offline" on the store page.
6. Clean-install test with no saved data; test the save backup and restore.
7. Remove the Unity-editor-only Dev: grant Founders switch from release builds (it is already behind `UNITY_EDITOR`, but confirm in a built player).

**Known gaps**
- No post-processing, particle polish or TextMeshPro yet (needs the editor).
- Menus beyond the battle table need screenshot-driven restyling.
- No automated UI tests; the headless suite covers rules, campaign, AI and server only.
