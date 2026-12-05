# Dawnwager Unity art handoff

Use the latest `claude/ui-rebuild` from `WorkTicket/dawnwager-unity`. The finished gouache card and board art, hero portraits and frames, campaign atlases, realm emblems, and original VFX sheets are already on this branch.

```bash
git fetch origin claude/ui-rebuild
git switch claude/ui-rebuild
git merge --ff-only origin/claude/ui-rebuild
```

Open the repository in Unity **6000.5.9f1** as specified by `ProjectSettings/ProjectVersion.txt`. Let Unity finish importing. Use **Dawnwager → Check Art Imports** to check the primary runtime art and open `Assets/Scenes/TheLastDawn.unity`. Check that Options displays `ea-51` or the newer stamp from the branch. Keep existing file names and Unity `.meta` GUIDs when replacing artwork.

## Where each asset goes

Paths in this table start at `Assets/Resources/Art/`. Scripts are under `Assets/Scripts/Client/`. Resource keys omit the extension and use an `Art/` prefix at the point of loading.

| Asset | Files | Where it appears and what loads it |
|---|---|---|
| 161 card illustrations | `CardFaces/<card-id>.png` | Hand, mulligan, collection, and card inspection via `Cards.cs` (`PaperCard`). Includes `N19–N24` and `X01–X11`. |
| 97 played cutouts | `BoardPortraits/<card-id>.png` | Unit and Site views via `BattleTable.cs`. Unit crop coordinates are in `PortraitBounds.cs`. Orders and Prophecies resolve through effects. |
| Played-unit background | `Foundry/UnitTerrain.png` | Painted stone beneath the unit figure. `Medallion.cs` draws the faction-tinted oval behind it. `BattleTable.cs` draws the figure, stats, and nameplate above the terrain. Sites use their own strip. |
| Card frames and foil | `Foundry/Card-<faction>-<kind>[-Mythic].png`, `Foil/Faces/<card-id>.png` | `Cards.cs` composites card chrome, foil, and live rules and stats. See [card art direction](CLAUDE-CARD-ART-HANDOFF.md). |
| 20 selectable heroes plus Runa | `HeroBusts/<hero-id>.png` | Hero menu and Career busts, plus the battle portrait for heroes without a dedicated crop. Loaded by `Foundry.cs` and `BattleTable.cs`. |
| Five dedicated battle portraits | `HeroPortraits/A23.png`, `M23.png`, `J23.png`, `H23.png`, `L23.png` | The realm leaders' battle crops. `BattleTable.cs` loads a dedicated crop before falling back to the same hero's bust. |
| Five Norse hero frames | `Foundry/HeroFrame-<leader-id>.png` | `Foundry.cs` resolves a hero-specific frame first, then the hero's realm frame. `UiKit.cs` sets the frame aperture. |
| Five realm emblems | `FactionEmblems/<realm-letter>.png` | Collection filters, hero selection, campaign chapter details, and battle nameplates. `Assets/Scripts/Core/Factions.cs` defines the realm and its leader. |
| Six chapter atlases (files numbered 01–07; 04 is unused) | `Campaign/Chapter-01.jpg`–`03`, `05`–`07` | Used in the campaign map and enemy battle badges. See `CampaignMap.cs`, `CampaignProgress.cs`, and `BattleTable.cs`. |
| 49 original card VFX atlases | `VFX/<effect-key>.png` | `CardVfx.cs` reads `Assets/Resources/Data/VfxByCard.json` for all 161 card IDs. Preserve the original 8 × 8 layout, top-left frame order at 30 fps, blend settings, and Vinish CC BY 4.0 credit. |

### Realm keys

| Realm | Key | Leader and frame suffix | Other selectable hero IDs |
|---|---|---|---|
| Asgard | A | Thor, A23 | A24, A25, A26 |
| Midgard | M | Runa, M23 | M25, M26, M27, M28 |
| Jötunheim | J | Fenrir, J23 | J24, J25, J26 |
| Helheim | H | Hel, H23 | H24, H25, H26 |
| Útgarð | L | Loki, L23 | L24, L25, L26 |

Runa appears as the Midgard realm leader and campaign opponent. The current playable Midgard roster uses M25–M28.

### Campaign atlas order

Each 1024 × 768 atlas is a **4-column × 3-row** sheet of 256 × 256 cells. Count across from the top left. Cells 1–10 hold ten skirmish portraits, cell 11 is the boss, and cell 12 is the chapter landscape. The campaign now plays **nine skirmishes plus the boss**, so cell 5 (the old fifth opponent) is skipped; `Campaign.ArtCell(battle)` maps each fight to its cell. Keep the order used by `ChapterOpponents` in `Assets/Scripts/Core/Campaign.cs`.

| File | Chapter |
|---|---|
| `Chapter-01.jpg` | Fimbulwinter |
| `Chapter-02.jpg` | Heimdall’s Horn |
| `Chapter-03.jpg` | The Road to Hel |
| `Chapter-04.jpg` | Unused (cut Naglfar chapter) |
| `Chapter-05.jpg` | Fenrir at Vígríðr |
| `Chapter-06.jpg` | Loki at the Broken Bridge |
| `Chapter-07.jpg` | Surtr’s Fire |

## Unity review

1. Run **Dawnwager → Check Art Imports**, then **Dawnwager → Check Campaign in Play Mode**. Check that the chapter preview, battle portrait, and opponent name track the encounter. Compare the first and ninth skirmish and the boss against their atlas cells. Repeat in all six chapters using a test profile.
2. In Collection and Career, check all five emblems and cycle through all four selectable heroes for each realm. Confirm portraits and frame apertures match in menus and battle. Use the Runa encounter to verify her portrait and Midgard frame.
3. Play a humanoid Unit, an animal Unit, and a Site. Verify cutout edges, the painted terrain below Units, and that nameplates and stats stay readable in both lanes. Compare the card and played art for N06 Fisher of the Sound and inspect the completed N19–N24 and X01–X11 faces. Check Legendary foils with Reduce Motion both on and off.
4. Follow the [VFX review checklist](VFX/CLAUDE-VFX-IMPLEMENTATION.md) for a targeted Order, Unit, Site, summon, and all six Prophecies. Check normal and additive blending, secondary layering, invalid plays, Reduce Motion, a missing atlas, and leaving battle during playback. Keep the original PNGs intact and the Options credit visible.
5. Record the Unity version, tested hero and card IDs, tested encounter numbers, screenshots of any issue, and which checks passed. Once verified, run **Dawnwager → Build Windows Player** if Windows Build Support is installed.
