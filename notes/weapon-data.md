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
- CORRECTED the same evening: that comparison shows nothing. Read at 0.1 s steps, the pilot held no hard turn while
  firing in that flight (pitch never above 0.32 at any time, and it was reversing direction through the bursts), so a
  penalty of 0 and one of -0.6 would look alike. Whether a changed penalty value changes the turn rate is still unflown.

## Third and fourth launches (2026-12-07, 7:59 and 8:01 PM): stock values, the two Apply switches off and on

Pseudo flew both in a B-wing with the rotary cannon. Logs `server_20261207_195955` (nothing on weapons changed) and
`server_20261207_200159` (`applyattributemodifiersinprefire` and `...incharge` both 0 -> 1 on
`starshipweaponconfigls_chaingun_bwing`). Pseudo: the first "behaved as expected"; in the second the penalty "stayed
on, never speeding back up to non-firing rate".

Read from the flight records at 0.1 s (the ammo output's PreFireDelayTime is the time remaining: 1.70 idle, counting
down while the trigger is held):

- **Stock.** Idle peak pitch speed 0.91. Through the 1.8 s wind-up the ship held 0.89 to 0.91: no penalty. From the
  first shot the pitch speed eased down, 0.90, 0.88, 0.78, 0.68, 0.61, 0.56, 0.53 over 1.4 s, and in a second, longer
  burst from 0.74 to 0.45 over 2.4 s, still falling slowly. So the penalty goes on with firing and the turn rate eases
  toward the lower rate; it is not a step. (My first reading used one-second peaks, saw 0.85 "while firing", and
  called it no penalty. Wrong: the peak of each second was the start of a decay.)
- **Both switches on.** Idle peaks 0.85 pitch, 0.55 yaw before the first use. After it, pitch sat at 0.40 to 0.41 and
  yaw at 0.28, and stayed there after firing stopped and the timer was back at 1.70.

## How the game applies a weapon's modifiers (read in the code, 2026-12-07)

A subagent traced it (its file: scratchpad `wh_apply_findings.md`); the four server handlers below I disassembled and
read myself. A weapon keeps a listener on its firing object; the listener holds the attribute owner, the
`StarshipWeaponData`, and an "applied" byte. Apply is 0x1415be820 (owner, id, data+0x40, owner+0x120); remove is
0x1415be770.

| Handler (server) | Runs when | Does |
|---|---|---|
| 0x141731380, pre-fire start | the pre-fire delay is above 0 AND `InPreFire` (+0x4d) AND nothing applied | applies |
| 0x1417313d0, pre-fire end | the wind-up was cancelled AND something applied | removes |
| 0x141731470, firing changed | `InCharge` (+0x4e) is 0 | applies on start, removes on stop |
| 0x141731400, charging changed | `InCharge` is 1 | applies on start, removes on stop |

So `InCharge` is a switch between two sources of the same on and off, not an extra. Stock rotary cannon (0, 0): on at
the first shot, off at the last. Beam (1, 0): on at wind-up start, off when firing stops or the wind-up is cancelled.
Charge cannon (0, 1): follows charging. Both on, on a weapon that never charges: applied at wind-up start, the wind-up
completes (not cancelled, so no removal), firing start and stop are ignored, charging never happens: never removed.
That is the fourth launch. From the subagent, not checked by me: the client handlers (0x1417234a0, 0x141723560,
0x1417233a0, the end of 0x141722820) follow the same logic; only LaserChargeWeaponFiring raises "charging changed";
the modifier's value is read from the data at apply time (so a changed value takes effect at the next apply).

One thing it found that may matter more than the rest: before using the data's value, apply looks in a per-realm table
(0x1441c8240 server, 0x1441c8248 client) keyed by the id, the attribute and the modifier's `ModifierIdentifier`, and a
match replaces the value. What fills that table was not found. If it is filled from online data, it could be how the
developers delivered their server-side balance changes, and it could be filled in a mod session too, since the game
still signs in to EA. NOT KNOWN; it would decide whether a "current vanilla" profile needs those changes at all.

ANSWERED the same evening by one launch with `override_log=1`: the server's table fills with 45 values on 27 configs
in a mod session, the B-wing's penalties among them at -0.4 and -0.3, and a stock flight reports the table's values.
The id is a config's own `Identifier`. See `notes/override-table.md`.

The table's layout, read by me from the lookup at 0x1415be848..0x1415bea40, and `override_log=1`, which writes it out
(Pseudo, 2026-12-07: "Yes, add the log of the value-override table"):

- `[0x1441c8240 + realm*8]` (EA 0x1442647c0, ten agreeing references); used only while its byte at +0x10 is set.
- +0x20: the anchor of a red-black tree, root at anchor+0x10. A node: right child +0, left +8, u32 key +0x20, value
  +0x28. The key is the id FUN_1415be820 is given, `[[[listener-0x10]+8]+0x20]`; what that id names isn't known.
- A node's value: five trees 0x38 apart, in the order bool, float, int, vec3, vec4, each with its anchor at +8 (the
  bool lookup uses +0x08/+0x18, the float one +0x40/+0x50), keyed by the attribute's identifier (`[AttributeId+0x20]`).
- Each of those nodes: a vector (begin +0x28, end +0x30) of 8-byte pairs {u32 ModifierIdentifier, value at +4: a byte
  for bool, a float for float}. The vec3 and vec4 entries' size wasn't read; the log writes their words as they are.

`applyattributemodifiersincharge` is now locked in the limits (a weapon-kind switch). `...inprefire` stays open: with
`InCharge` 0 its on and off are matched.

## Not known

- Whether the game reads a modifier's value each time it applies it, or copies it when the weapon is built. If it
  copies, a value written after the ship exists won't take until the next spawn.
- Behaviour of most of the specialised values: their tips are from names.
- Not exposed: the affectors themselves (an effect's own duration and strength), modifier conditions and their
  thresholds, the components' affector inputs that are inline (none in the data), Bool and Vec4 modifiers.
