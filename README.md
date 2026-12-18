# AC6 Warped Coral

A local, offline balance mod for **Armored Core VI on PC, regulation 1.09.1**.

Customized partial merge of multiple existing tweak mods with extras on top.

## Changes

### Camera

| Build command | Camera | Vertical FoV | Distance |
|---|---|---:|---:|
| `.\build.ps1` | Responsive third person (default) | 63° | 17–20 m |
| `.\build.ps1 -FirstPerson` | First person | 63° | 0.1 m |

Both commands write to `artifacts/mod` for [WarpedCoral.me3](WarpedCoral.me3) and include increased ammo, infinite player repair kits and reduced boss health. Run `.\build.ps1` again to return to responsive third person.

Run the script with PowerShell 7 and the .NET 10 SDK. Add `-Test` to either command to check both camera modes against their reference hashes. The script publishes the selected package only after it passes. Custom tuning can change the hashes. Review the [reference values](tests/Verify.cs) when adopting a new preset.

**Responsive third person.** [Layer 40](patches/40-camera.csv) widens vertical FoV from 45° and moves the camera 7 m closer. [Layer 70](patches/70-responsive-camera.csv) tightens lateral, forward and backward tracking during normal movement, boosts and quick boosts. Each follow rate moves one third of the way from vanilla toward 0.95, rounded to two decimal places. For example, forward quick boost goes from 0.11 to 0.39 and lateral quick boost from 0.22 to 0.46. These layers cover eight standard `LockCamParam` rows and leave the other 90 untouched.

**First person.** [Layer 99](patches/99-first-person.csv) places the camera 0.1 m behind a target 13 m above the AC origin. All 98 profiles use the same target height, including the offsets for looking up and down. The 63° vertical FoV matches the third-person setting and gives about 95° horizontally at 16:9. The layer disables shoulder framing and sets lateral, forward and backward follow rates to 0.95. It also disables camera fading across all 62 `ChrModelParam` entries, including NPCs. Movement, balance and graphics are identical in both modes.

### Increased ammo

Both camera modes give you **four times the ammo available after the balance patches (+300%)**. For example, TURNER goes from 600 to 2,400 rounds and keeps its 30-round magazine. HARRIS goes from 90 back to its vanilla 360 rounds per hand and keeps Furo’s three-round magazine.

[Layer 90](patches/90-increased-ammo.csv) scales `EquipParamWeapon.totalBulletNum` on all 177 finite arm and back weapon rows, including both Escape mission weapons and the explosive thrower. Each side uses its own total after the balance patches. Magazine sizes, reload times, ammo costs, unlimited weapons and core expansions stay unchanged. NPC-only weapons are untouched, and all shared rows retain the NPC exemption from reserve ammo consumption.

### Infinite repair kits

**Players can reuse repair kits.** Allies and enemies still consume theirs.

[Layer 91](patches/91-infinite-repair-kits.csv) keeps the usual AP recovery, OS upgrades and cooldown. It doesn't grant kits where you start with none. The [row copies](patches/91-infinite-repair-kits.copies.csv) preserve the five standard kits at IDs 95–99 for 42 NPC loadouts, so enemies and allies keep their original consumable kits and counts. LOADER 4, JAILBREAK and the seven training presets get a separate reusable copy of kit 25 at ID 89. Only IDs 89–94 have consumption disabled.

### Reduced boss health

Campaign bosses retain **33% of their health after the balance patches** (a 67% reduction).

| Encounter | HP before reduction | In-game HP |
|---|---:|---:|
| HC Helicopter in Illegal Entry | 23,875 | 7,879 |
| STRIDER eye | 17,960 | 5,927 |
| JUGGERNAUT | 63,985 | 21,115 |
| BALTEUS and ARQUEBUS BALTEUS | 40,110 | 13,236 |
| SEA SPIDER in Ocean Crossing | 76,400 | 25,212 |
| ICE WORM | 210,000 | 69,300 |
| CEL 240 | 21,010 | 6,933 |
| ALLMIND (SOL 644) | 58,255 | 19,224 |

Layer 92 scales 35 mission `NpcParam.hp` values by 0.33 for [boss and elite encounters](patches/92-reduced-boss-health-bosses.csv) and [scripted objectives](patches/92-reduced-boss-health-scripted.csv), rounding to the nearest whole point. This includes alternate fights and ALLMIND's two SEA SPIDERs. The STRIDER eye starts from Furo's doubled HP.

The [AC layer](patches/92-reduced-boss-health-acs.csv) assigns permanent effect 9981 to the empty `NpcParam.spEffectID5` slot on 38 mission AC rows. Its `SpEffectParam.maxHpRate` is set to 0.33 so the reduction applies to both assembled AP and explicit AP overrides. This leaves player parts, Arena loadouts and separate ally rows unchanged.

In **Attack the Dam Complex**, Iguazu and Volta keep normal maximum AP while friendly. If you accept the RLF offer, mission event 2201 applies hostile marker 2020018 to the pair. The AC layer sets that marker's `maxHpRate` to 0.33, leaving their permanent effects and the friendly marker unchanged.

The STRIDER eye row is shared with the escort mission. The health reduction leaves shields, repair kits and scripted phase transitions unchanged. Build tests verify regulation data.

### Chromatic aberration and vignette

Warped Coral removes color fringing and darkening at the edges of the screen. Bloom, fog and lighting keep their original settings. The [Mod Engine profile](WarpedCoral.me3) loads the graphics overrides alongside the gameplay changes.

Run `.\build.ps1` with the installed PC game to rebuild both. The [graphics builder](https://github.com/liquidwarp/FS-WarpedSoft/blob/364e0a1c9d289fac1aeeec7ea14d0e8b78a613db/Graphics.cs) reads `Data0.bhd` and `Data0.bdt` with the game's `oo2core_8_win64.dll`. It checks [284 stock files](layouts/drawparam.csv) and writes only the 222 that need changes to `artifacts/mod/param/drawparam`. With a standalone `regulation.bin` and no archives, `build.ps1` produces a gameplay-only release and removes any previous graphics overrides.

Across those 222 files, the builder turns off 744 chromatic aberration switches and sets 586 vignette power values to zero. This covers 59 files absent from Raw Graphics 1.0.1 and one additional switch in `m22_00_0000`.

### Momentum, braking and landings

[Layer 50](patches/50-struggle-movement.csv) applies all 263 changes from Struggle Inc. 1.0’s `MovementAcTypeParam` across 19 profiles. It preserves Furo’s six tank and tetrapod edits and leaves Warped Coral’s booster speeds and energy costs intact.

| Setting | Before layer 50 | With layer 50 |
|---|---:|---:|
| Horizontal airborne braking | 20 or 60 | 10 or 30 |
| Upward airborne braking | 15 | 3.75 |
| High-speed landing braking | 125 or 60 | 62.5 or 30 |
| Slow / fast landing brake thresholds | 55 / 56–60 | 27.5 / 112–120 |
| Airborne direction reversal braking | 0 | 5 |
| Secondary ground boost acceleration | 100 | 50 |
| Velocity feedback rate | 0.1 | 0.01 |
| Maximum upward jump speed | 100–220 | 200–440 |
| Maximum upward quick boost speed | 100 | 50 |
| Upward quick boost acceleration | 200 or 300 | 100 or 150 |
| Minimum landing stiffness | 0.05 or 0.15 s | 0.15 or 0.45 s |
| Maximum landing stiffness | 0.5 s | 4 s |
| Speed threshold for maximum stiffness | 350 or 500 | 1,000 |

Values vary by profile. The 4-second setting is the upper limit for hard landings.

### Energy recovery, quick boosts and flight

[Layer 80](patches/80-vanilla-quick-boost.csv) restores vanilla quick boost start and end speeds on all 15 boosters that Furo doubled, including the three built-in tank boosters. On ALULA/21E, the starting speed bonus returns from 866 to 433 km/h and the end speed from 736 to 368 km/h. Weight scaling and layer 50’s lighter airborne braking still affect travel distance. Layer 60’s shorter cooldown still applies.

[Layer 60](patches/60-next-movement.csv) adapts 82 settings from NEXT Movement Regulation 1.4.9. The standard build and [WarpedCoral.me3](WarpedCoral.me3) include it automatically. Warped Coral keeps its boost speeds, thrust durations, energy cost per quick boost and landing physics.

| Setting | Before layer 60 | Warped Coral |
|---|---:|---:|
| ALULA quick boost cooldown | 0.35 s | 0.21 s |
| ALULA sustained climb | 700 EN/s | 350 EN/s |
| ALULA aerial jump input | 700 EN/s | 595 EN/s |
| SAN-TAI recharge delay | 0.98 s | 0.49 s |
| SAN-TAI recharge delay after depletion | 1.9 s | 1.14 s |

- **Boosters.** Across 16 entries, quick boost cooldown drops by 40%, sustained climb cost by 50% and aerial jump input cost by 15%. The percentages apply to current 1.09.1 values. For example, ALULA’s climb cost falls from 700 to 350 EN/s. NEXT used the older 760 EN/s base and reached 380 EN/s.
- **Generators.** All 16 affected entries halve their normal recharge delay. After depletion, the delay drops by 40% except for standard JOSO (2 → 1.5 s) and YABA (1.8 → 1.2 s).
- **EN recovery rates.** In `ENAutoRecoveryControlParam` row 0, rates 003 and 005 rise from 10% and 5% respectively to 22% each.

### Furo’s AC Rebalance 1.17

The comparisons in this section run from **vanilla 1.07.2 → Furo 1.17**. They describe Furo’s original edits.

#### Targeting and effective range

- **Finding a target.** Both normal lock entries rise from 450 to 1,500. Scan distance increases on 22 heads. MELANDER goes from 380 to 775 and ALBA from 500 to 1,250.
- **Tracking a target.** Across ten [fire control systems](patches/10-furo-EquipParamFcs.csv), the prediction distance changes from 390 to 1,200. The two tracking transitions move from 120–140 and 250–270 to 390–410 and 790–810. Individual assist values still differ between parts.
- **Landing a shot.** Initial speed increases on 88 of the 92 [player projectile entries](patches/10-furo-Bullet.csv) where Furo changed it. Faster shots give moving targets less time to dodge. Each projectile still has its own range and lifetime. A lock at 1,500 does not guarantee a hit at that distance.

| Standard shot | Initial speed | Distance before performance falls off (`perfSustainDist`) |
|---|---:|---:|
| CURTIS | 620 → 2,750 | 190 → 1,940.75 |
| HARRIS | 700 → 2,900 | 195 → 2,079 |
| RANSETSU-RF | 530 → 2,130 | 180 → 945 |
| TURNER | 550 → 1,900 | 171 → 770 |
| SCUDDER | 550 → 1,900 | 173 → 857.5 |
| LUDLOW | 520 → 1,450 | 127 → 507.5 |
| ETSUJIN | 580 → 2,050 | 117 → 612.5 |
| VP-66LR | 700 → 3,700 | 200 → 962.5 |
| ZIMMERMAN | 550 → 1,410 | 102 → 385 |

#### Weapon roles and ammunition

| Weapon | What changes | Trade-off |
|---|---|---|
| CURTIS | Standard fire uses the charged attack. Magazine reload falls from 2.2 to 1 s. | Magazine size drops from 12 to 5 and total rounds from 420 to 150. Charged attack impact drops from 850 to 425. |
| HARRIS | Standard fire uses the charged attack. Magazine reload falls from 3 to 1.5 s. | Magazine size drops from 10 to 3 and total rounds from 360 to 90. Charged attack impact drops from 1,250 to 625. |
| RANSETSU-RF | Default fire becomes a three-shot burst with 0.06 s between shots. | The firing interval field rises from 0.7 to 1 s. |
| TURNER and SCUDDER | Magazines grow from 18 to 30 and 15 to 25 respectively. Total ammunition rises to 600 and 500. | Both fire faster, so sustained pressure also spends ammunition faster. |
| LUDLOW and ETSUJIN | LUDLOW gets 50 rounds per magazine and 1,000 total. ETSUJIN gets 24 and 744. | LUDLOW impact drops from 41 to 30. ETSUJIN impact rises from 44 to 48, but its magazine shrinks from 28. |
| HU-BEN | Total rounds rise from 1,300 to 2,500. The firing interval field drops from 0.05 to 0.01 s. | Recoil buildup doubles from 5 to 10. Cooling and overheat recovery also change. |
| HALDEMAN and ZIMMERMAN | Single-shot magazines become six- and four-round magazines respectively. | Both get a 0.7 s firing interval. Their stagger bonuses fall from 90 to 27 and 80 to 24. |

The [equipment](patches/10-furo-EquipParamWeapon.csv), [firing behavior](patches/10-furo-BehaviorParam_PC.csv) and [attack action](patches/10-furo-AttackActionParam_PC.csv) tables control different parts of the firing cycle. Magazine reload time and the interval between shots are separate settings.

**Explosives and missiles.** Furo changes the firing stance for LITTLE GEM, MAJESTIC, XUAN-GE, JVLN ALPHA and the three arm grenade launchers. DIZZY gains an arcing trajectory and a longer reload. TRUENO trades homing for a faster initial shot, from 200 to 800. P20MLT-04, P03MLT-06, P05MLT-10 and P31DUO-02 all gain lock range from 500 to 850. P20MLT-04 also cuts lock time from 0.3 to 0.2 s and spacing within a volley from 0.05 to 0.02 s.

#### Stagger, armor and melee

Furo reduces 166 [stagger bonus fields](patches/10-furo-AtkParam_Pc.csv) across four damage types. Of these, 162 land within half a point of 30% of their previous value. For example, TURNER’s physical bonus drops from 85 to 26. This reduces the **extra damage during stagger**. It does not cut ordinary shot damage by 70%.

Stability rises on 58 frame entries and falls on eight. MELANDER legs go from 843 to 1,096, while LAMMERGEIER legs drop from 980 to 851. Melee remains useful for punishing stagger. The pulse blade keeps its stagger bonus, while the laser blade’s charged attack correction falls from 1,450 to 1,170. Furo also changes damage reactions, including 676 player attack entries that switch to the same reaction setting.

#### Movement, load and energy

- **Boosters.** Furo edits 23 booster entries. On ALULA/21E, the ground boost end speed rises from 400 to 600 and assault boost from 545 to 787.5. [Layer 80](#energy-recovery-quick-boosts-and-flight) reverses Furo’s quick boost speed increases. Actual speed depends on the assembled AC.
- **Tanks and tetrapods.** BORNEMISSZA ground dash speed rises from 362 to 464 and VE-42B from 316 to 384. FORTALEZA gains speed from 430 to 575 but loses acceleration from 310 to 186. LAMMERGEIER hover speed rises from 380 to 500 and acceleration from 350 to 500.
- **Weight and load.** Furo multiplies 393 of 410 changed equipment weights by five. Arm and leg load limits, booster weight ratings and [20 performance curves](patches/10-furo-CalcCorrectGraph.csv) change alongside those weights. These curves cover movement, attitude recovery, kick damage and quick boost costs. Compare the assembled build against its new limits before judging a part by its raw weight alone.
- **Generators.** All 24 generator edits in Furo’s layer concern weight. The game update revised YABA and VP-20D, then [layer 60](#energy-recovery-quick-boosts-and-flight) shortened their recharge delays.

#### Enemy pressure

Furo increases HP on 658 NPC entries and changes 596 defeat scores. Sight distance rises on 607 AI entries, hearing distance on 730, and 616 team attack settings drop to zero. Enemies can engage earlier and attack together. Of 154 NPC projectile entries with edited initial speeds, 152 get faster.

For example, the BAWS Guard MT walker with a kinetic gun goes from 102 to 306 HP. Its sight distance increases from 450 to 675 and its projectile speed from 300 to 1,300. The longer opening distance gives you more time to choose a target, but the return fire arrives sooner.

## Updating Furo’s balance for 1.09.1

Warped Coral starts with a clean **1.09.1** file. The [first layer](patches/) applies Furo’s 7,176 original field edits, grouped by table. Each `Expect` value checks the 1.09.1 starting value. The [second layer](patches/20-update-furo-1.09.1.csv) recalculates 48 fields covering attacks, impact, reloads, weight, load limits, booster speeds and frame stability. The [third layer](patches/30-balance-missile-timing.csv) aligns magazine reloads and charge delays with Furo’s firing intervals on four missile launchers.

### How the versions fit together

The comparison uses vanilla 1.07.2 as the common starting point. The intermediate 1.08.1 file shows when each official change first appeared.

| Change since 1.07.2 | Fields | Result before the missile timing layer |
|---|---:|---|
| Only Furo changed it | 7,110 | Apply Furo’s value. |
| Only FromSoftware changed it | 103 | Keep 41 changes from 1.08.1 and 62 from 1.09.1. |
| Both arrived at the same value | 2 | Keep the P03MLT-06 firing interval at 4 s on both sides. |
| Both changed it differently | 64 | Recalculate 48 fields and retain Furo’s other 16 values. All 64 conflicts arose in 1.09.1. |

The game also added one row in 1.08.1, `SpEffectParam 5355`. Warped Coral keeps it unchanged. Across all 257 tables, both builds retain all 55,911 current rows and add six repair kit copies.

| Camera | Field edits | Distinct fields | Rows edited | Tables edited | Fields ending at vanilla values |
|---|---:|---:|---:|---:|---:|
| Responsive third person (default) | 8,010 | 7,886 | 3,471 | 23 | 34 |
| First person | 11,793 | 11,581 | 3,619 | 24 | 41 |

Layer 80 restores 30 quick boost speeds and layer 90 restores both HARRIS ammo totals. Two P03MLT-06 firing intervals and seven first-person camera target heights already matched vanilla.

### Where Warped Coral reapplies Furo’s scaling

**LUDLOW illustrates the three decisions.** Furo increased projectile speed from 520 to 1,450. Vanilla later raised it to 530. Warped Coral keeps 1,450, takes vanilla’s recoil reduction from 4 to 3, and scales the new weight of 2,350 by five to get 11,750 per hand.

The tables below cover 20 weapon fields and ten weight and load fields. The default rule is **vanilla 1.09.1 × (Furo 1.17 ÷ vanilla 1.07.2)**. ETSUJIN’s stagger bonus and the two WLT 011 attack corrections use the fixed multipliers described below. Integer fields round ties to even. Reloads retain floating-point precision and are shown to two decimal places.

#### Attack power, stagger and reloads

| Target | Vanilla 1.07.2 | Vanilla 1.09.1 | Furo 1.17 | Warped Coral |
|---|---:|---:|---:|---:|
| ETSUJIN physical attack correction | 48 | 45 | 54 | 51 |
| ETSUJIN physical stagger bonus | 95 | 80 | 28 | 24 |
| VE-60SNA physical attack correction, both variants | 1,258 | 1,398 | 1,088 | 1,209 |
| DIZZY magazine reload, both hands | 6.3 s | 5.6 s | 7.1 s | 6.31 s |
| JVLN ALPHA magazine reload, both hands | 4.3 s | 4.1 s | 2.3 s | 2.19 s |

ETSUJIN keeps Furo’s 12.5% boost to ordinary attack power correction and applies a 0.30 multiplier to the newer stagger bonus. VE-60SNA keeps Furo’s 13.5% reduction relative to vanilla. DIZZY still reloads more slowly than current vanilla, and JVLN ALPHA still reloads faster.

#### WLT 011 regular fire

Vanilla shifted damage and impact from the blast to the projectile. Warped Coral keeps the 1.30 attack correction multiplier for each component and scales the other fields individually. Charged shots keep Furo’s tuning.

| Target | Vanilla 1.07.2 | Vanilla 1.09.1 | Furo 1.17 | Warped Coral |
|---|---:|---:|---:|---:|
| WLT 011 regular projectile attack correction | 335 | 355 | 436 | 462 |
| Projectile impact and accumulative impact | 88 | 98 | 80 | 89 |
| Projectile pulse armor damage | 106 | 118 | 96 | 107 |
| Projectile bonus impact against guard and initial guard | 18 | 20 | 16 | 18 |
| Projectile object damage | 142 | 154 | 132 | 143 |
| WLT 011 regular blast attack correction | 35 | 25 | 46 | 32 |
| Blast impact and accumulative impact | 40 | 35 | 36 | 32 |
| Blast pulse armor damage | 48 | 42 | 44 | 38 |
| Blast object damage | 84 | 78 | 80 | 74 |

For example, blast pulse armor damage scales to 42 × 44 ÷ 48 = 38.5, which rounds to 38. The two blast guard bonuses stay at vanilla’s updated value of 7.

#### Weight and load

Both hands or shoulders count separately, and SPRING CHICKEN has two matching load fields.

| Target | Vanilla 1.07.2 | Vanilla 1.09.1 | Furo 1.17 | Warped Coral |
|---|---:|---:|---:|---:|
| NACHTREIHER/44E weight | 2,320 | 2,120 | 11,600 | 10,600 |
| HAL 826 leg weight | 20,590 | 20,190 | 102,950 | 100,950 |
| EPHEMERA leg weight | 15,200 | 14,560 | 76,000 | 72,800 |
| FORTALEZA leg weight | 24,650 | 23,650 | 123,250 | 118,250 |
| SPRING CHICKEN load and matching computed value | 70,360 | 73,360 | 351,800 | 366,800 |
| LUDLOW weight, both hands | 2,450 | 2,350 | 12,250 | 11,750 |
| P20MLT-04 weight, both sides | 2,120 | 1,770 | 10,600 | 8,850 |

All eight weight fields and both SPRING CHICKEN load fields follow the original fivefold scale. Applying it to the new values preserves the official weight reductions and the increase in carrying capacity.

### Booster speed and frame stability

For each speed and stability field except ALBA, Warped Coral takes **vanilla 1.09.1 × (Furo 1.17 ÷ vanilla 1.07.2)**. The CSV stores each ratio as a `scale-vanilla` factor. The tables round fractional results to three decimal places for display. The build retains floating-point precision for speeds and computed fields and rounds integer stability to the nearest whole point.

| Booster and speed | Vanilla 1.07.2 | Vanilla 1.09.1 | Furo 1.17 | Warped Coral |
|---|---:|---:|---:|---:|
| FLUEGEL ground and air end speed | 375 | 386 | 549 | 565.104 |
| FLUEGEL assault boost start | 572 | 581 | 758 | 769.927 |
| FLUEGEL assault boost end | 520 | 528 | 750 | 761.538 |
| FLUEGEL assault boost side dodge start | 486 | 494 | 972 | 988 |
| FLUEGEL assault boost side dodge end | 442 | 449 | 884 | 898 |
| GILLS ground and air end speed | 392 | 396 | 569 | 574.806 |
| FORTALEZA assault boost start | 572 | 594 | 874.5 | 908.135 |
| FORTALEZA assault boost end | 520 | 540 | 765 | 794.423 |
| FORTALEZA assault boost side dodge start | 486 | 505 | 992 | 1,030.782 |
| FORTALEZA assault boost side dodge end | 442 | 459 | 902 | 936.692 |

| Frame and field | Vanilla 1.07.2 | Vanilla 1.09.1 | Furo 1.17 | Warped Coral |
|---|---:|---:|---:|---:|
| FIRMEZA head stability | 421 | 431 | 438 | 448 |
| ALBA head stability | 465 | 485 | 455 | 534 |
| SPRING CHICKEN leg stability | 801 | 841 | 1,029 | 1,080 |
| SPRING CHICKEN `computed_f03` | 801 | 841 | 1,029 | 1,080.386 |
| FORTALEZA leg stability | 822 | 842 | 1,082 | 1,108 |
| FORTALEZA `computed_f03` | 822 | 842 | 902 | 923.946 |

**ALBA** follows the 10% head stability increase. Furo’s 455 is consistent with applying 1.10 to the earlier 1.01 value of 414. Using 455 ÷ 465 would carry a reduction forward. Warped Coral instead applies 1.10 to 485, which rounds to 534.

**FORTALEZA** has different ratios for stability and `computed_f03`. Each retains its own ratio. Ground and air speeds on FLUEGEL and GILLS also occupy separate fields, giving 12 booster edits and six frame edits in total.

### Official changes carried forward before layer 60

**[1.08.1](https://en.bandainamcoent.eu/armored-core/news/armored-core-vi-fires-of-rubicon-patch-notes-1081)** raised BASHO core booster efficiency from 119 to 121, NACHTREIHER/42E AP from 3,360 to 3,460 and VE-42A AP from 5,700 to 5,900. The other 38 fields contain newer data in 36 frame entries and two player settings. Their purpose is unconfirmed, so the build preserves the bytes.

**[1.09.1](https://en.bandainamcoent.eu/armored-core/news/armored-core-vi-fires-of-rubicon-patch-notes-109)** contributes the following changes among its 62 fields that Furo left untouched. Each arrow goes from the old value to the value before layer 60. That layer then halves the YABA and VP-20D recovery delays to 0.39 and 0.605 s, and ALULA upward boost consumption to 350 EN/s.

| System | Retained changes |
|---|---|
| Ranged fire and cooling | LUDLOW recoil 4 → 3. VE-66LRA heat per shot 205 → 190. WLT 011 cooling per second 180 → 190. APERITIF magazine reload 6.5 → 6 s. |
| Generators | YABA energy recovery per second 3,000 → 3,160 and recovery delay 0.92 → 0.78 s. VP-20D capacity 3,720 → 3,840 and recovery delay 1.4 → 1.21 s. |
| Frame durability | FIRMEZA head AP 620 → 750, HAL 826 leg AP 4,120 → 4,320 and VERRILL AP 5,250 → 5,650. WRECKER, VERRILL and LAMMERGEIER also retain revised defense values. |
| Movement and energy | VERRILL hover speed 320 → 340 and acceleration 250 → 270. ALULA upward boost consumption 760 → 700. FORTALEZA quick boost cost 720 → 680. HAL 826 leg EN load 385 → 345. |
| Shields | VP-61PS initial guard damage reduction 78 → 72 across four damage types. SU-R8 EN load 323 → 258 and initial guard duration 0.2 → 0.3 s, with longer heat delays. |

### Where Furo’s tuning takes precedence

After the first two layers, 16 conflicts retain Furo’s values. These cover four missile behavior fields and 12 projectile speeds. The missile layer then revises P31DUO-02’s charge delay. The other three behavior fields and all 12 projectile speeds keep Furo’s values.

| Setting | Vanilla 1.07.2 | Vanilla 1.09.1 | Furo 1.17 and Warped Coral |
|---|---:|---:|---:|
| WLT 011 regular projectile speed | 650 | 700 | 3,400 |
| JVLN ALPHA projectile speed | 360 | 385 | 750 |
| VE-60SNA projectile speed | 500 | 550 | 1,500 |

### Missile timing corrections

[Layer 30](patches/30-balance-missile-timing.csv) keeps each launcher’s firing interval, sets magazine reload to the same duration and sets charge delay 0.1 s higher. The arrows show the change from the first two layers to the final build. Both shoulders use these values.

| Launcher | Firing interval | Magazine reload | Charge delay |
|---|---:|---:|---:|
| P20MLT-04 | 2 s | 3.8 → 2 s | 3.9 → 2.1 s |
| P31DUO-02 | 2 s | 3.1 → 2 s | 3.6 → 2.1 s |
| P05MLT-10 | 6 s | 6.4 → 6 s | 6.5 → 6.1 s |
| P32DUO-03 | 3 s | 3.5 → 3 s | 4.4 → 3.1 s |
| P03MLT-06 (unchanged) | 4 s | 4 s | 4.1 s |
| Vvc-703PM (unchanged) | 4.2 s | 4.2 s | 4.3 s |

The four launchers have eight magazine entries in `EquipParamWeapon` and six charge-delay entries in `BehaviorParam_PC`. Each DUO model shares one behavior between shoulders. The 14 edits leave lock time, spacing within a volley and damage untouched. Charge delay controls when charging can begin.

## Patches

The shared [WarpedSoft builder](https://github.com/liquidwarp/FS-WarpedSoft) is pinned in `lib/FS-WarpedSoft`. Clone with `git clone --recurse-submodules` or let `build.ps1` initialize the submodule on the first build. After pulling a new pin, run `git submodule update --init`. [Game.cs](src/Game.cs) defines the game version, archive format and graphics settings.

The builder applies all CSV files directly under [patches/](patches/) with one camera preset. Third person requires `40-camera.csv` and `70-responsive-camera.csv`. First person requires `99-first-person.csv` and skips both third-person layers. All other files, including custom layers, run in both modes. Camera edits in a custom layer must match the active preset’s values at that point in filename order.

After the build and any requested tests pass, `build.ps1` deletes the entire `artifacts/mod` directory and replaces it with the new package. Keep custom files outside that directory. For direct CLI usage, run `dotnet run --project src -- --help` from the repository root. Use `--first-person` to select that camera. The CLI checks a single preset with `--test --output <directory>`. Use a separate output directory for this check.

### Copying rows

Use a file ending in `.copies.csv` to duplicate complete rows within a table. Give it the same numbered prefix as its field edits. For example, the repair kit layer preserves the original default kit for NPCs with this entry.

```csv
Table,SourceId,Occurrence,NewId,Label
EquipParamGoods,90,1,95,NPC default
```

All copies read from the clean input before any field edits. `Occurrence` starts at 1 and selects among rows with the same source ID. Each `NewId` must be unused in that table, including across copy files. A copy cannot serve as another copy's source.

Target the new ID at occurrence 1 in an ordinary field edit. Its initial `Expect` and `scale-vanilla` values come from the original source row. Editing the source later leaves the copy unchanged.

### Editing fields

Field edits run in ordinal filename order. Use zero-padded prefixes for the numbered layers. For example, this custom layer brings both normal lock entries down to 1,200.

```csv
Table,Id,Occurrence,Field,Expect,Operation,Value,Label
TentativePlayerParam,0,1,normalLock_MaxDist,1500,set,1200,Normal lock
TentativePlayerParam,1,1,normalLock_MaxDist,1500,set,1200,Normal lock
```

- Find row IDs and examples in the [patch files](patches/). [The field catalog](layouts/10910042.csv) lists supported numeric fields across 24 tables, including model fade, repair kit and maximum HP settings. Use the exact spellings, including `initVellocity`.
- `Occurrence` starts at 1. Some row IDs occur more than once. For example, the ALLMIND projectile edit at `Bullet_Npc` ID 42010701 targets occurrence 2.
- `Expect` is the value immediately before this layer. A mismatch stops the build. A field can appear once per file. Later files may override it explicitly.
- `set` assigns a value. `scale` multiplies the current value. `scale-vanilla` multiplies the clean input value, even after earlier layers. Use decimal points. For integer fields, `set` requires a whole number. Both scaling operations round to the nearest integer with ties to even. The result must fit the field’s range.
- `Label` is descriptive and may be empty. Quote any CSV value containing commas. The example is optional and is not included in the default build.

## Credits and provenance

- [120 FOV (RECOMMENDED) 1.0.1](https://www.nexusmods.com/armoredcore6firesofrubicon/mods/305) supplied the reference camera and character fade settings for first person. The build uses the local CSV layers and needs no separate mod download.
- [ACVI Raw Graphics 1.0.1](https://www.nexusmods.com/armoredcore6firesofrubicon/mods/121) supplied the reference `CA + Vignette` preset. Smithbox 3.0.0 supplied the AC6 file dictionary and Data0 public key. Neither download is needed to build.
- [NEXT Movement Regulation 1.4.9](https://www.nexusmods.com/armoredcore6firesofrubicon/mods/34) supplied the 82 changes in layer 60, compared against vanilla 1.06.1 and adapted to 1.09.1.
- [Struggle Inc. 1.0](https://www.nexusmods.com/armoredcore6firesofrubicon/mods/310) supplied the movement changes in layer 50, compared against vanilla 1.09.1.
- [FuroCindras, Furo’s AC Rebalance 1.17](https://www.nexusmods.com/armoredcore6firesofrubicon/mods/49?tab=files) supplied the original balance changes. This is an independent local adaptation.
- [ACVI Regulation Archive](https://www.nexusmods.com/armoredcore6firesofrubicon/mods/103) supplied the historical 1.07.2 and 1.08.1 comparison files. Archived 1.09.1 matched Steam build 21034069.
- [Paramdex AC6 definitions](https://github.com/soulsmods/Paramdex/tree/ff7245e524329bc3eab00036723d2bd53384cedf/AC6) supplied field names, types and layout information. [SoulsFormatsNEXT](https://github.com/soulsmods/SoulsFormatsNEXT/blob/master/SoulsFormats/Utilities/Cryptography/RegulationDecryptor.cs) documents AC6 regulation handling.
- The repository contains source, declarative edits and numeric layouts. No game or original mod binaries are tracked.
