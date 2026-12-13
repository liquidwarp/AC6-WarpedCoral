# AC6 Warped Coral

A local, offline balance mod for **Armored Core VI on PC, regulation 1.09.1**. It carries [FuroCindras’s AC Rebalance 1.17](https://www.nexusmods.com/armoredcore6firesofrubicon/mods/49) forward from 1.07.2. The goal is to make longer-range firefights effective while retaining newer game fixes.

## Build

Install the .NET 10 SDK. From the repository root, run this in PowerShell.

```powershell
.\build.ps1 -GamePath 'E:\SteamLibrary\steamapps\common\ARMORED CORE VI FIRES OF RUBICON'
```

`-GamePath` accepts the installation directory, its `Game` directory or the full path to a clean `regulation.bin`. The console entry point also works directly from the repository root.

```powershell
dotnet run --project src -c Release -- 'E:\SteamLibrary\steamapps\common\ARMORED CORE VI FIRES OF RUBICON\Game\regulation.bin'
```

The result is **[artifacts/mod/regulation.bin](artifacts/mod/regulation.bin)**. Each build starts from the supplied file, validates the decoded vanilla data, applies the CSV files in order, then reopens and verifies the entire output before publishing it. A failed patch leaves the previous successful output in place. Game files and saves remain untouched. The original mod, historical game files, Smithbox and third-party packages are unnecessary for a build.

For offline testing, back up your save and copy the generated file into an isolated Mod Engine 2 profile as `mod/regulation.bin`. Start that profile with `launchmod_armoredcore6.bat`. Keep the Steam installation clean. The mod shares the usual AC6 save location. A second regulation mod needs a field-level merge.

## What changes in play

Values below compare current vanilla with the default build. They are game parameters. Actual hit rates, tracking and damage depend on the rest of the build and the target.

| Area | Changes inherited from Furo |
|---|---|
| Ranged targeting | Normal lock distance increases from 450 to 1,500. Ten FCS entries get new prediction distances and tracking bands. For example, P01 prediction starts at 1,200 instead of 390. |
| Rifles and machine guns | Standard HARRIS and CURTIS shots use their charged attack entries. HARRIS has a three-shot magazine, 90 rounds and a 1.5 s reload. TURNER gets a 30-round magazine and 600 rounds. LUDLOW gets 50 and 1,000. |
| Projectile behavior | Initial speed rises from 700 to 2,900 for HARRIS, 620 to 2,750 for CURTIS and 530 to 1,450 for LUDLOW. Changes also cover range, homing, explosive behavior, firing stances and arcing grenades. |
| Stagger and armor | Many ranged direct-hit bonus fields drop to roughly 30% of their original values. Furo also changes frame stability, stagger thresholds, damage reactions, scan distance and resistance. |
| Mobility and load | Faster boosts, revised acceleration, tank speeds and weight curves. LAMMERGEIER hover speed rises from 380 to 500. Most equipment weights scale together with load limits and performance curves. A fivefold raw weight does not mean a fivefold penalty. |
| Enemies | NPC projectile speeds, attack timing, damage, perception, team attack behavior, HP and defeat scores change. For example, the basic BAWS Guard MT walker entry goes from 102 to 306 HP and its sight distance increases from 450 to 675. |

## Updating Furo’s balance for 1.09.1

The [first layer](patches/) records every one of the 7,176 field edits measured between vanilla 1.07.2 and Furo 1.17. Original assignments are separated by table. Their `Expect` column checks the **current** vanilla value. The [second layer](patches/20-rebalance-1.09.1.csv) revises 13 of these edits using the current vanilla values. These 13 choices are Warped Coral’s interpretation of Furo’s patterns.

| Target | Vanilla 1.07.2 | Vanilla 1.09.1 | Furo 1.17 | Warped Coral |
|---|---:|---:|---:|---:|
| ETSUJIN physical stagger bonus | 95 | 80 | 28 | 24 |
| WLT 011 regular projectile attack correction | 335 | 355 | 436 | 462 |
| WLT 011 regular blast attack correction | 35 | 25 | 46 | 32 |
| NACHTREIHER/44E weight | 2,320 | 2,120 | 11,600 | 10,600 |
| HAL 826 leg weight | 20,590 | 20,190 | 102,950 | 100,950 |
| EPHEMERA leg weight | 15,200 | 14,560 | 76,000 | 72,800 |
| FORTALEZA leg weight | 24,650 | 23,650 | 123,250 | 118,250 |
| SPRING CHICKEN load and matching computed value | 70,360 | 73,360 | 351,800 | 366,800 |
| LUDLOW weight, both hands | 2,450 | 2,350 | 12,250 | 11,750 |
| P20MLT-04 weight, both sides | 2,120 | 1,770 | 10,600 | 8,850 |

The scale factors are 0.30 for the ETSUJIN bonus, 1.30 for the two WLT 011 corrections and 5 for eight weights and two load fields. Integer scaling rounds ties to even. The two WLT values therefore round from 461.5 to 462 and 32.5 to 32.

The three-way comparison identified 7,110 Furo-only fields, 103 official-only fields, two identical changes and 64 divergent changes. The default build keeps Furo’s values for the other 51 conflicts, including projectile speeds, booster speeds, DIZZY and JVLN ALPHA reloads and missile behavior timings. The two shared P03MLT-06 reload edits are harmless assignments of the existing value.

Current vanilla supplies all 103 official-only changes and the added effect row `SpEffectParam 5355`. Examples include LUDLOW recoil of 3, VERRILL hover speed of 340, FIRMEZA head AP of 750 and VP-20D capacity of 3,840. The default build preserves all 55,911 rows in all 257 tables. It changes 7,174 distinct values in 3,316 rows across 18 tables.

### What still needs playtesting

The file comparison verifies data, not live combat. In AC Test, check sustained fire and lock behavior at multiple distances. Compare P20MLT-04 and P31DUO-02 reload cycles against their displayed timings because the behavior and equipment fields changed separately. Check WLT 011 direct and blast damage together, and test stagger recovery in an AC duel. The runtime purpose of effect 5355 remains unverified.

## Add a patch

Create a UTF-8 CSV such as `patches/30-personal.csv`. The builder reads only direct children of `patches/`, in ordinal filename order. Use zero-padded prefixes. For example, this optional layer brings both normal lock entries down to 1,200.

```csv
Table,Id,Occurrence,Field,Expect,Operation,Value,Label
TentativePlayerParam,0,1,normalLock_MaxDist,1500,set,1200,Normal lock
TentativePlayerParam,1,1,normalLock_MaxDist,1500,set,1200,Normal lock
```

- Find row IDs and examples in the [patch files](patches/). [The field catalog](layouts/10910042.csv) lists supported numeric fields across the 18 edited tables. Use the exact spellings, including `initVellocity`.
- `Occurrence` starts at 1. Some row IDs occur more than once. For example, the ALLMIND projectile edit at `Bullet_Npc` ID 42010701 targets occurrence 2.
- `Expect` is the value immediately before this layer. A mismatch stops the build. A field can appear once per file. Later files may override it explicitly.
- `set` assigns a value. `scale` multiplies the current value. `scale-vanilla` multiplies the clean input value, even after earlier layers. Use decimal points. Integer assignments must be whole numbers within the field range.
- `Label` is descriptive and may be empty. Quote any CSV value containing commas. The example is optional and is not included in the default build.

## Verify and maintain

```powershell
.\build.ps1 -GamePath 'E:\SteamLibrary\steamapps\common\ARMORED CORE VI FIRES OF RUBICON' -Test
```

The tests rebuild the shipped 10 and 20 layers in isolation, compare the full decoded SHA-256 twice, exercise ordered overrides and check ten failure cases. Extra personal layers are included in your normal build and excluded from the reference test. Encrypted files use a fresh IV, so compare the printed decoded hash across builds. If you deliberately change the shipped balance, review the field differences before updating the reference digest in [the tests](tests/Test-Build.ps1).

The builder supports the checked PC regulation only. It verifies the decoded 1.09.1 binder against the audited digest before using its row layout. For a future patch, compare old vanilla, new vanilla and the mod at field level, review row structure and duplicate IDs, update the field catalog and expected values, then refresh the version and hashes. Avoid bypassing the input check.

## Credits and provenance

- [FuroCindras, Furo’s AC Rebalance 1.17](https://www.nexusmods.com/armoredcore6firesofrubicon/mods/49?tab=files) supplied the original balance changes. This is an independent local adaptation.
- [ACVI Regulation Archive](https://www.nexusmods.com/armoredcore6firesofrubicon/mods/103) supplied the historical 1.07.2 and 1.08.1 comparison files. Archived 1.09.1 matched Steam build 21034069.
- [Paramdex AC6 definitions](https://github.com/soulsmods/Paramdex/tree/ff7245e524329bc3eab00036723d2bd53384cedf/AC6) supplied field names, types and layout information. [SoulsFormatsNEXT](https://github.com/soulsmods/SoulsFormatsNEXT/blob/master/SoulsFormats/Utilities/Cryptography/RegulationDecryptor.cs) documents AC6 regulation handling.
- The repository contains source, declarative edits and numeric layouts. No game or original mod binaries are tracked.
