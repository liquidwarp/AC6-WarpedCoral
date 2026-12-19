# AC6 Warped Coral

## Mission health and repair kits

Campaign bosses, selected elites and scripted targets retain **33% of their HP after rebalancing**. The reduction scales `NpcParam.hp` on [32 boss and elite entries](patches/92-reduced-boss-health-bosses.csv) and [three scripted targets](patches/92-reduced-boss-health-scripted.csv), rounded to the nearest point.

| Encounter | Rebalanced HP | Final HP |
|---|---:|---:|
| STRIDER eye | 17,960 | 5,927 |
| JUGGERNAUT | 63,985 | 21,115 |
| BALTEUS and ARQUEBUS BALTEUS | 40,110 | 13,236 |
| SEA SPIDER in Ocean Crossing | 76,400 | 25,212 |
| ICE WORM | 210,000 | 69,300 |
| CEL 240 | 21,010 | 6,933 |

- **[Mission ACs](patches/92-reduced-boss-health-acs.csv).** 38 opponents receive effect 9981 in `NpcParam.spEffectID5`. Its `maxHpRate` of 0.33 scales both assembled AP and explicit overrides. In Attack the Dam Complex, Iguazu and Volta receive the reduction only through hostile effect 2020018. Arena loadouts and allied presets keep their normal AP.
- **[Player repair kits](patches/91-infinite-repair-kits.csv).** `EquipParamGoods.isConsume` drops to 0 on IDs 89–94. Kit 89 covers LOADER 4, JAILBREAK and seven training presets. Healing, OS upgrades and cooldowns remain intact. The 42 NPC loadouts use [consumable copies](patches/91-infinite-repair-kits.copies.csv) 95–99.

## Targeting and projectiles

- [Normal lock range](patches/10-furo-TentativePlayerParam.csv) rises from 450 to 1,500 m. Scan range increases on 22 heads, including MELANDER (380 → 775 m) and ALBA (500 → 1,250 m).
- Across [ten FCS units](patches/10-furo-EquipParamFcs.csv), prediction range rises from 390 to 1,200 m. The two tracking transitions move from 120–140 and 250–270 m to 390–410 and 790–810 m.
- Initial speed rises on 88 of 92 modified [player projectiles](patches/10-furo-Bullet.csv). TURNER's velocity rises from 550 to 1,900, its `perfSustainDist` from 171 to 770 and its `lifeMoveDist` from 1,000 to 1,300. RANSETSU-RF's standard shot goes from 530 to 2,130 with a sustained range of 945.

## Weapons and ammunition

[Total ammunition](patches/90-increased-ammo.csv) quadruples on 177 finite arm and back weapon entries, including both Escape weapons. The multiplier applies to each hand's `EquipParamWeapon.totalBulletNum` **after** the [weapon rebalance](patches/10-furo-EquipParamWeapon.csv). Magazine sizes change independently.

| Weapon | Magazine (stock → final) | Total rounds (stock → rebalanced → final) |
|---|---:|---:|
| CURTIS | 12 → 5 | 420 → 150 → 600 |
| HARRIS | 10 → 3 | 360 → 90 → 360 |
| TURNER | 18 → 30 | 540 → 600 → 2,400 |
| SCUDDER | 15 → 25 | 450 → 500 → 2,000 |
| HALDEMAN | 1 → 6 | 66 → 180 → 720 |
| ZIMMERMAN | 1 → 4 | 53 → 120 → 480 |

- **[Arm consistency](patches/85-arm-consistency.csv).** Either hand carries 160 rounds for LITTLE GEM, 1,000 for DUCKETT and 360 for KYORAI after scaling. Both HARRIS entries use 250% overheat recovery scaling and retain the stock `unk54c_3` flag. RANSETSU-RF's normal shot uses variation ID 10000 to match both weapon entries.
- **[Firing behavior](patches/10-furo-BehaviorParam_PC.csv).** CURTIS and HARRIS fire charged shots by default, with half the original charged impact. Reloads drop from 2.2 to 1 s and 3 to 1.5 s, respectively. RANSETSU-RF fires three-round bursts at 0.06 s intervals. HALDEMAN and ZIMMERMAN fire every 0.7 s.
- **[Missile timing](patches/30-balance-missile-timing.csv).** Magazine reloads match the firing interval on both shoulders. P20MLT-04 and P31DUO-02 reload in 2 s, P32DUO-03 in 3 s and P05MLT-10 in 6 s. Charge delays exceed those intervals by 0.1 s.
- **[Regulation 1.09.1 adjustments](patches/20-update-furo-1.09.1.csv).** 48 fields reapply Furo's scaling to updated attack, impact, reload, weight, load, speed and stability values. WLT 011's regular shot and blast both use 1.3× the stock `atkThunCorrection`.

## Stagger, armor and enemies

- **[Stagger](patches/10-furo-AtkParam_Pc.csv).** After the 1.09.1 adjustments, 162 of 166 reduced stagger bonuses fall to roughly 30% of their stock values. TURNER's physical bonus drops from 85 to 26. This affects the extra damage against staggered targets.
- **[Frames](patches/10-furo-EquipParamProtector.csv).** Stability rises on 58 entries and falls on eight in the initial rebalance. Most equipment weights increase fivefold. Arm and leg load limits, booster weight ratings and [performance curves](patches/10-furo-CalcCorrectGraph.csv) change alongside them.
- **[Enemies](patches/10-furo-NpcParam.csv).** The initial rebalance raises HP on 658 NPC entries and adjusts 596 defeat scores. [AI changes](patches/10-furo-NpcThinkParam.csv) extend sight on 607 entries and hearing on 730, and set `TeamAttackEffectivity` to zero on 616. Initial speed rises on 152 of 154 modified [enemy projectiles](patches/10-furo-Bullet_Npc.csv).

## Movement and energy

[Booster changes](patches/10-furo-EquipParamBooster.csv) raise ALULA's ground and aerial boost end speeds from 400 to 600 km/h and assault boost from 545 to 787.5 km/h. [Quick boost start and end speeds](patches/80-vanilla-quick-boost.csv) return to stock values on 15 boosters, including three built-in tank boosters.

| [Movement across 19 profiles](patches/50-struggle-movement.csv) | Before | After |
|---|---:|---:|
| Horizontal airborne braking | 20 / 60 | 10 / 30 |
| Upward airborne braking | 15 | 3.75 |
| High-speed landing braking | 125 / 60 | 62.5 / 30 |
| Maximum upward jump speed | 100–220 km/h | 200–440 km/h |
| Maximum upward quick boost speed | 100 km/h | 50 km/h |
| Maximum landing stiffness | 0.5 s | 4 s |
| Speed for maximum stiffness | 350 / 500 km/h | 1,000 km/h |

- **[Boosters](patches/60-next-movement.csv).** Across 16 entries, quick boost cooldown drops 40%, sustained climb cost drops 50% and aerial jump cost drops 15%. ALULA's cooldown falls from 0.35 to 0.21 s and sustained climb cost from 700 to 350 EN/s.
- **Generators.** All 16 normal recharge delays halve. After depletion, delays drop 40% except on standard JOSO (2 → 1.5 s) and YABA (1.8 → 1.2 s). Recovery rates 003 and 005 in `ENAutoRecoveryControlParam` rise from 10% and 5% to 22% each.

## Camera and graphics

- **[Third person](patches/40-camera.csv).** Eight standard profiles widen vertical FoV from 45° to 63° and move 7 m closer, to 17–20 m. [Follow rates](patches/70-responsive-camera.csv) move one third of the way toward 0.95. Forward quick boost tracking rises from 0.11 to 0.39 and lateral tracking from 0.22 to 0.46.
- **[First person](patches/99-first-person.csv).** All 98 profiles use 63° vertical FoV, a 0.1 m camera distance and a target 13 m above the AC origin. Lateral, forward and backward follow rates are set to 0.95. Shoulder framing and character fading are disabled.
- **Graphics.** Across 222 draw parameter files, 744 chromatic aberration switches turn off and 586 vignette power values drop to zero.

## Credits

- [Furo’s AC Rebalance 1.17](https://www.nexusmods.com/armoredcore6firesofrubicon/mods/49) by FuroCindras provided the base rebalance, including KJ8888’s changes to non-AC projectile speed and AI vision.
- [Struggle Inc. 1.0](https://www.nexusmods.com/armoredcore6firesofrubicon/mods/310) by abyssalichor provided the movement settings for 19 AC profiles.
- [NEXT Movement Regulation 1.4.9](https://www.nexusmods.com/armoredcore6firesofrubicon/mods/34) by ooyuusaku provided the booster and energy settings adapted for regulation 1.09.1.
- [Enhanced First Person Camera 1.0.1](https://www.nexusmods.com/armoredcore6firesofrubicon/mods/305) by Liquidation provided the 120 FOV preset used as a reference for camera placement and character fading. Liquidation credits neburas for the original First Person Camera.
- [ACVI Raw Graphics 1.0.1](https://www.nexusmods.com/armoredcore6firesofrubicon/mods/121) by TKGP provided the CA + Vignette reference preset.
- [ACVI Regulation Archive](https://www.nexusmods.com/armoredcore6firesofrubicon/mods/103) by TKGP provided the historical regulations used to compare balance changes across game updates.
- [Smithbox](https://github.com/vawser/Smithbox) supplied the AC6 file dictionary and Data0 public key. [Paramdex](https://github.com/soulsmods/Paramdex/tree/ff7245e524329bc3eab00036723d2bd53384cedf/AC6) supplied field definitions and layouts. [SoulsFormatsNEXT](https://github.com/soulsmods/SoulsFormatsNEXT) documented the regulation format.
- [Mod Engine 3](https://github.com/garyttierney/me3) loads the gameplay and graphics overrides.
