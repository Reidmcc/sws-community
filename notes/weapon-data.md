# The other half of a weapon config (2026-12-07)

Research record for exposing `StarshipWeaponConfig.Weapon` to the value engine. The user's page is
`docs/weapon-effects.md`.

## Why

The game's last balance passes were server-side only, so the values on disk are those of the last client patch. Pseudo
is building a profile that applies the later notes to match current vanilla. One note, "Decreased maneuverability
penalty on all [B-wing] primary weapons by 33%", had no value to set: the penalty was in the half of the weapon config
the mod didn't walk.

## Where the penalty is

`StarshipWeaponConfig` (size 144): `WeaponFiring` +96 (a `StarshipWeaponFiringData`, walked since October) and `Weapon`
+104, a `StarshipWeaponData` (size 80) or a subclass:

| Offset | Field | Type |
|---|---|---|
| +24 | SoundConfiguration | an asset (not exposed) |
| +32 | LightSetupOnFire | an asset (not exposed) |
| +40 | DebuffEffect | DebuffWeaponEffect: DistanceMaximalToOtherStarship +32 |
| +48 | ProjectileList | StarshipProjectileParameters array (value type, 144 bytes): InheritWeaponSpeedAmount +136 |
| +56 | PassiveAttributeModifiers | a StarshipAttributeModifiersConfig asset |
| +64 | AttributeModifier | array of pointers to IncomAttributeModifier |
| +72 | ShowDeployedMissileInfoPostDestructionTime | float |
| +76 | EnableDeployedMissileOutputData | bool (not exposed: the HUD's readout) |
| +77 | ApplyAttributeModifiersInPreFire | bool |
| +78 | ApplyAttributeModifiersInCharge | bool |

`IncomAttributeModifier` (size 48, an `IncomAttribute`: AttributeId +24): Condition +32, ValueType +40 (Absolute or
Percentage), ModifierIdentifier +44. `...Float` and `...Int` hold a float Value at +48; `...Vec3` a Vec3 at +48;
`...Bool` and `...Vec4` exist and are not exposed.

The penalty is a pair of Percentage modifiers on each weapon that has one: a Float on `attributeid_axisturnratesfactor`
and a Vec3 on `attributeid_driftaxisturnrate`, the same number on all four. Read from the Steam copy's data
(2026-12-07, every `starshipweaponconfig*` asset, 347 of them):

| Weapon | Value | Also in pre-fire |
|---|---|---|
| `starshipweaponconfigls_chaingun_ywing`, `_ywing_autoaim`, `_tiebomber`, `_tiebomber_auto` | -0.5 | no |
| `starshipweaponconfigls_chaingun_bwing`, `_bwing_autoaim` | -0.6 | no |
| `starshipweaponconfigls_laser_bwing_lasers`, `_laser_bwing_autoaim` | -0.45 | no |
| `starshipweaponconfig_beam_reb_ywing`, `_beam_imp_tiebomber` (Float only) | -0.9 | yes |
| `starshipweaponconfigls_beam_bwing`, `starshipweaponconfig_ionbeam_bwing` | -0.9 | yes |

The other weapons with modifiers are the five charge cannons (+0.5 on the four hull and shield damage multipliers,
applied in charge). Every modifier in weapon data is a Float or a Vec3, Percentage, with no condition. The older
`starshipweaponconfig_chaingun_ywing` and `_tiebomber` have no modifiers; the slot configs name the `ls` ones.

The hangar knows the stat: `WeaponDisplayStat_BeamManeuverabilityPenalty` holds an attribute id.

Whether the disk values are from before or after the B-wing balance pass can't be read from the data. If before, the
note's 33% makes them -0.4 and -0.3.

## The subclasses

`ActivationWeaponData` (208; subclasses MissileCorrupter, BoostInjection, AdvancedPowerSupply, TurretActivation,
SelfHeal, and Scrambler, whose type record has no parent and no fields): ApplyAffectorInputsOnSelf +176 and
OnTargets +184 (arrays of pointers to `ApplyAffectorInput`), RemoveAffectorsOnDeactivate +192. `BeamWeaponData` (128):
BeamConvergenceOffset +80, three attributes, BeamParamsList +120 (pointers to `StarshipBeamParameters`: Start and End
damage, falloff start). `ChargeWeaponData` adds only a light setup.

`ApplyAffectorInput` (56, a policy asset): DurationOverride +32, Affector +40, OverrideAffectorDuration +48. In the
data 34 of the weapons' entries are inline objects (name empty) and 38 are imports of 8 shared assets (the sensor
scramble input is named by 20 weapons). All 43 of the components' entries are imports.

`StarshipAttributeModifiersConfig` (104): AttributeModifiers +96. 22 assets: the Assault Shield's maneuverability set
(-0.75, Float and Vec3), the tractor beam's, the Boost Extension Kit's, the B-wing's Gyro/Aux Control Module's (an Int
and a Float modifier, both under a condition), and single-player and AI ones.

## What was built

- `tools/gen_config_types.py`: `StarshipWeaponData` and `DebuffWeaponEffect` are followed classes; two new roots,
  `StarshipAttributeModifiersConfig` and `ApplyAffectorInput`; three new field kinds (below); `StarshipWeaponEffectData`
  (where a muzzle effect is drawn) left out; the yes/no fields chosen one by one, as before.
- The walker (`ve_walk`):
  - kind 16, a modifier list whose key keeps the field's name: `weapon.attributemodifier.<attribute>` and
    `attributemodifiers.<attribute>`. Kind 10, the components', keeps its older keys without it. Both now read Vec3
    modifiers (`.x .y .z`) and Int ones.
  - kind 14, a list of pointers to objects of one class, each `[i]`: the beam parameter sets.
  - kind 15, the same for a class that can also be an asset of its own: an entry with an asset name is passed over. A
    shared affector input is its own section, so one weapon's value can't change another weapon's.
- Limits: modifiers anywhere take the components' percentage rule. Two new categories, by asset name prefix:
  `starshipattributemodifiersconf` (the game spells some "...confg_") and `applyaffectorinput`.
- The app: tips and names for the 59 new fields, two new groups (Modifier sets, Effect inputs).

## How it was checked

- `mod/run_standin.sh`: fake weapon halves through the real hooks. A Float modifier and one axis of a Vec3 modifier
  written, a modifier of an unread class left; the weapon's own affector input written at its list index and the shared
  one before it left; a beam parameter set's attribute with the root's list entry; a modifier set of its own.
- The keys and stock values the walker should record were worked out from the game data by a separate script (405
  configs, 2,179 values, 59 distinct fields), and limits and tips were generated from them in a scratch copy. That is a
  prediction: the shipped `defaults.ini` and `limits.ini` come from the game itself, after a launch with this build.

## First launch (2026-12-07, 7:34 PM, Steam's copy, hosting, a match in a B-wing)

Log `server_20261207_193448`. Nothing was changed by a profile; the launch only recorded.

- **The recording matches the prediction exactly.** Of the 405 predicted sections the launch loaded 368. In those,
  2,000 values were predicted and 2,000 recorded, every one equal, with none recorded that wasn't predicted and none
  predicted that wasn't recorded. No exception in the log. The 37 sections not loaded are single-player and AI ones.
- So in memory, as in the data: a weapon's own affector inputs have no asset name and are walked under the weapon, the
  shared ones have one and are their own sections; Vec3 modifiers hold three floats at +0x30; `ScramblerWeaponData`
  resolves as an activation weapon.
- Limits regenerated from that recording differ from the predicted ones only for modifier sets the launch didn't load.

Two faults showed in the settings app, neither in the walker:

- **The app read `defaults.ini` once, at startup.** Left open across the launch, it showed nothing new. It now reads
  the recorded values and the limits again when its window comes back to the front, if either file has changed, and
  never drops a config it has already shown (the mod's file only grows; a smaller one was caught half written).
- **The two new groups never appeared in the tree.** `Catalog.SystemOf` named them and `Catalog.SystemOrder`, the list
  the tree is built from, didn't have them. The tips check couldn't see it: it asks about fields, not about the tree.
  `sws_settings_test <dir> --groups` now lists every config's group and fails on one the tree doesn't show, and the
  stand-in runs it.

Pseudo had closed and reopened the app after that launch and still saw no new rows. Started fresh on the same files,
that build of the app does list them (its own edit test finds the row), so what hid them then is not explained. They
showed after the fixed app and the regenerated limits were installed.

## Second launch (2026-12-07, 7:50 PM): the B-wing rotary cannon's penalty set to 0

Log `server_20261207_195019`, profile Testing, the four values of `starshipweaponconfigls_chaingun_bwing` at 0.

- The log shows them written as the config loaded, before the match: `-0.600000024 -> 0` four times at 19:50:30.4, no
  failed write, no exception.
- The flight record (`tools/observe_report.py`'s data; a ship whose weapon component has the 1.7 s pre-fire delay and
  whose movement component sits beside it): the cannon fired for 4.3 s of the 12 s recorded. Peak pitch speed while
  firing 0.303 against 0.320 while not; peak yaw 0.362 against 0.370. With a -0.6 penalty in force, turning while
  firing would top out near 40% of the ship's rate.
- That is one flight with no stock flight to set beside it: the first launch's record has no rotary cannon firing. It
  fits the penalty being gone. A stock flight, firing while turning as hard as the ship will go, would make it a
  measurement.

## Not known

- Whether the game reads a modifier's value each time it applies it, or copies it when the weapon is built. If it
  copies, a value written after the ship exists won't take until the next spawn.
- Behaviour of most of the specialised values: their tips are from names.
- Not exposed: the affectors themselves (an effect's own duration and strength), modifier conditions and their
  thresholds, the components' affector inputs that are inline (none in the data), Bool and Vec4 modifiers.
