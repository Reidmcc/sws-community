# The game's own table of balance overrides (2026-12-07)

Squadrons' last balance passes were delivered without a client patch. This is where they arrive in a running game, what
one launch of the mod found there, and what that means for the mod's value engine. It follows from
`notes/weapon-data.md`, where the table first turned up in the code that applies a weapon's modifiers.

## What was seen

One launch of the dev build with `override_log=1` (Steam's copy, hosting, profile 'Testing' with six value overrides,
none of them on a config below; log `server_20261207_205406`, into a match and out):

- 20:54:17: the server's table exists, switched off, empty. No client table yet.
- 20:54:43: the server's table holds 27 ids and 45 values, still switched off. This is three seconds after EA's
  loadouts arrived (20:54:40) and as the local server began to listen.
- 20:54:47: the server's table is in use, as the match's level starts. A client table exists, in use, empty.
- 20:55:41: switched off again as the match ends; the 45 values stay. The client table was empty throughout.

Where the 45 values come from was NOT found: the code that fills the table has not been read (the table object listens
for two messages, hashed 0xa23a0e7c and 0x20fbc3ec). That it arrives from EA's services is an inference from the
timing and from what the values are.

## What the table holds

The key the notes called "the id" is a config's own `Identifier` (the u32 at +0x20 of a `StarshipWeaponConfig`,
`StarshipMovementConfig`, `StarshipShieldData`, ...): all 27 ids are identifiers of configs in the game's data, found
by indexing every config that registers attributes (2,332 of them). Two kinds of entry:

- **Plain values** (modifier id 0): a replacement for one attribute the config registers. 37 of the 45.
- **A weapon's modifier** (keyed by the modifier's `ModifierIdentifier`): a replacement for one modifier's value.
  8 of the 45, and they are exactly the B-wing's turn-rate penalties.

Every one of the 45 differs from the value on disk.

| Config | Attribute | On disk | In the table |
|---|---|---|---|
| `starshipweaponconfig_advancedpower_tiedefender` | cooldown_auxiliary | 20 | 24 |
| `starshipmovementconfig_tieinterceptor` | afterburneractivationcost | 0.05 | 0.08 |
| `starshipweaponconfigls_homingmissile_tiedefender` | maxammo_auxiliary | 6 | 4 |
| `starshipshielddata_bwing` | shieldmaxhealth | 400 | 600 |
| `starshipshielddata_bwing` | shieldinitialhealth | 200 | 300 |
| `starshipweaponconfig_radarjamming_tiereaper` | cooldown_auxiliary | 20 | 28 |
| `starshipweaponconfig_radarjamming_tiereaper` | duration | 10 | 7 |
| `starshipmovementconfig_ywingai_bot` | afterburnerchargerate | 0.05 | 0.065 |
| `starshipmovementconfig_xwing` | afterburneractivationcost | 0.05 | 0.07 |
| `starshipmovementconfig_bwing` | afterburnermaxspeed | 200 | 210 |
| `starshipmovementconfig_bwing` | afterburnerchargerate | 0.05 | 0.1 |
| `starshipmovementconfig_bwing` | loseafterburnerdecayrate | -0.0125 | -0.05 |
| `starshipmovementconfig_bwing` | afterburneractivationcost | 0.05 | 0.1 |
| `starshipmovementconfig_tiedefender` | afterburnerengineaccelerationrate | 260 | 245 |
| `starshipmovementconfig_tiedefender` | afterburnerchargerate | 0.3 | 0.27 |
| `starshipmovementconfig_tiedefender` | loseafterburnerdecayrate | -0.075 | -0.15 |
| `starshipmovementconfig_tiedefender` | afterburneractivationcost | 0.05 | 0.092 |
| `starshipweaponconfigls_swarm_tiedefender` | maxammo_auxiliary | 5 | 3 |
| `starshipmovementconfig_ywing` | activatedafterburnerdecayrate | -0.15 | -0.085 |
| `starshipmovementconfig_ywing` | afterburnerchargerate | 0.05 | 0.065 |
| `starshipmovementconfig_ywing` | afterburneractivationcost | 0.05 | 0.065 |
| `starshipshielddata_tiedefender` | shieldregenratefactor | 1 | 0.55 |
| `starshipshielddata_tiedefender` | shieldlosesuperchargedecayrate | -0.01 | -0.011 |
| `starshipweaponconfig_sensoryarray_tiereaper` | cooldown_auxiliary | 30 | 35 |
| `starshipmovementconfig_tiereaper` | afterburneractivationcost | 0.05 | 0.08 |
| `starshipmovementconfig_tiefighter` | afterburneractivationcost | 0.05 | 0.08 |
| `starshipmovementconfig_tiebomber` | afterburneractivationcost | 0.05 | 0.08 |
| `starshipmovementconfig_uwing` | afterburneractivationcost | 0.05 | 0.08 |
| `starshipweaponconfig_radarjamming_uwing` | cooldown_auxiliary | 20 | 28 |
| `starshipweaponconfig_radarjamming_uwing` | duration | 10 | 7 |
| `starshipmovementconfig_awing` | afterburneractivationcost | 0.05 | 0.08 |
| `starshipweaponconfig_sensoryarray_uwing` | cooldown_auxiliary | 30 | 35 |
| `starshipweaponconfigls_chaingun_bwing` | axisturnratesfactor (the weapon's modifier `7c4a24e8`) | -0.6 | -0.4 |
| `starshipweaponconfigls_chaingun_bwing` | driftaxisturnrate (the weapon's modifier `5905f047`) | -0.6, -0.6, -0.6 | -0.4, -0.4, -0.4 |
| `starshipweaponconfigls_ionmissile_tiedefender` | maxammo_auxiliary | 6 | 4 |
| `starshipweaponconfigls_chaingun_bwing_autoaim` | axisturnratesfactor (the weapon's modifier `da32b314`) | -0.6 | -0.4 |
| `starshipweaponconfigls_chaingun_bwing_autoaim` | driftaxisturnrate (the weapon's modifier `3eb3fe1a`) | -0.6, -0.6, -0.6 | -0.4, -0.4, -0.4 |
| `starshipshielddata_awing` | shieldmaxhealth | 500 | 400 |
| `starshipshielddata_awing` | shieldinitialhealth | 250 | 200 |
| `starshipshielddata_awing` | shieldlosesuperchargedecayrate | -0.006 | -0.012 |
| `starshipmovementconfig_ywingai` | afterburnerchargerate | 0.05 | 0.065 |
| `starshipweaponconfigls_laser_bwing_lasers` | axisturnratesfactor (the weapon's modifier `ed33dba2`) | -0.45 | -0.3 |
| `starshipweaponconfigls_laser_bwing_lasers` | driftaxisturnrate (the weapon's modifier `6d2b8b3f`) | -0.45, -0.45, -0.45 | -0.3, -0.3, -0.3 |
| `starshipweaponconfigls_laser_bwing_autoaim` | axisturnratesfactor (the weapon's modifier `2740149c`) | -0.45 | -0.3 |
| `starshipweaponconfigls_laser_bwing_autoaim` | driftaxisturnrate (the weapon's modifier `ddb909ca`) | -0.45, -0.45, -0.45 | -0.3, -0.3, -0.3 |

Read against the published balance notes: "Decreased maneuverability penalty on all [B-wing] primary weapons by 33%"
is -0.6 to -0.4 and -0.45 to -0.3 here. So the disk holds the values from before that pass, and this table is the pass.

A vec3 entry in the table is 32 bytes: the modifier id, eight bytes not read, three floats at +16.

## What a mod session actually plays with (measured; corrected the same evening)

CORRECTION. This section first said "the values are in force in a mod session", on the strength of two outputs the
recorder read from the server's copy of a B-wing (`AfterburnerMaxSpeed` 210, `CurrentMaxShieldHealth` 600, profile
'Default', `server_20261207_193448`). Those outputs report what the server's side holds. They are not what the player
gets. Pseudo flew a Defender an hour later and its missiles launched with 6, not the table's 4; two launches then
showed a split:

- **Defender, profile 'Default', no overrides (`server_20261207_210721`).** Both missile weapons report `MaxAmmo` 4
  on the server from the first sample. `CurrentAmmo` is 4 in the first sample and 6 a tenth of a second later, then 5
  after the first shot. So the ship flies with six where the server's own maximum says four.
- **B-wing, profile setting `afterburnermaxspeed` 300, `maxshieldhealth` 20, `initialshieldhealth` 10
  (`server_20261207_211034`).** Shields: 300 a side at spawn and a maximum of 600 for the whole record, the table's
  numbers; the profile's 20 and 10 appear nowhere. Boost: `AfterburnerMaxSpeed`, `TargetSpeed` and `CurrentMaxSpeed`
  all report 210 while boosting, and `CurrentSpeed` climbs to 299.9 and holds there: the profile's 300.

So in one session some things follow the table (shield health), some follow the config's data, which is the disk's
value or the profile's (boost speed, how many missiles the ship has), and the server reports the table's number even
where the ship does otherwise.

The likely reason, part read and part guessed. Read: there are two tables, one per realm, and in every launch logged
the client's was in use during the match and EMPTY while the server's held the 45 values. Guessed: movement and the
missile count are decided on the client's side and shields on the server's, so each follows its own realm's table.
The 2026-10-21 record fits the same guess (the server takes its own 0.07 off the charge, then takes over the
client's state, which had charged the profile's 0.15), and that fit is not evidence.

## How the game applies it (read in the code)

- **Plain values.** FUN_1415bd700(attribute manager, config, optional) finds or makes the manager's entry for the
  config's `Identifier` (a map at manager+0x350). If the entry's byte +0x120 is clear it registers the config's
  attributes (FUN_1415bd460) and then calls FUN_1415bdaa0(manager, identifier, entry+8), the only caller of that
  function. FUN_1415bdaa0 takes the realm from the manager's vtable (+0x10), returns at once if that realm's table is
  missing or its byte +0x10 is clear, and otherwise walks the id's trees: for each attribute that the entry holds and
  the table lists with modifier id 0, it writes the table's value into the entry. Read for the bool tree
  (0x1415bdb14..0x1415bdc5f); the float, int, vec3 and vec4 parts that follow were not read line by line.
- **Modifiers.** FUN_1415be820, as in `notes/weapon-data.md`: a match on (identifier, attribute, modifier id)
  replaces the modifier's value at the moment it is applied.

So within one realm the table is consulted after the config's own data is read, and it wins there.

## How the tables are filled (read in the code, partly)

Each table has a message handler at +0x50 (server 0x1415b9dc0, client 0x1415bcec0).

- Both act on a message (0x20fbc3ec, 0xf3c8d23c) whose byte +0x30 is set: each takes a pointer and a size from an
  object of its own (server: the object FUN_1412e42b0 returns for `[0x1441c5f28]`, at +0x88 and +0x90; client:
  `[[[0x1441c5f20]]]` at +0x5268 and +0x5270) and hands that buffer to a parser (the client's call is to
  0x1415bae20, with the table). So each realm fills its table from its own copy of some downloaded data.
- The client, on a message (0xc6e40ba0, 0x87a03ebb), sends the server a message (0x20fbc3ec, 0x848b4a1b) carrying
  a number of its own (`[handler-0x44]`). The server compares it with its own; if they differ it stores the client's
  number, sets a flag and a time five seconds ahead. What it does when that time comes was not read. It looks like a
  version check between the two sides, with a resend when they disagree.

Why the client's table stays empty in a mod session is NOT KNOWN. Nor is whether it is empty in the unmodded game's
own solo matches, which the mod can't log.

## What that meant for the mod, through v0.8.2 (before the change described further down)

- The settings app shows the disk's value as the game's own for these 45, and a match uses a mix.
- A profile's value on one of them takes where the client's side decides (boost speed did) and not where the
  server's side decides (shield health did not).
- The four B-wing weapons' "Turn Rate While Firing" rows: the server's table replaces the modifier's value when the
  server applies it. Which side decides the turn rate was not measured. The Y-wing's and TIE Bomber's rotary cannons
  are not in the table, so a changed penalty should be tried on one of those.
- A hosted match is not current vanilla as it stands, and it is not the disk's balance either.

## Two more facts (the same evening)

- The unmodded game does the same. Pseudo flew a solo match against AI through Steam with no mod: the Defender
  launched with 6 missiles. So the client half going without the table is the game's own behaviour when it hosts
  locally, not something the mod causes.
- A launch with the filling log (`server_20261207_214226`): the server's source data goes from 0 bytes to 12,318 bytes
  about 20 s after load, and it is JSON, beginning `{"version": "9", "con`. Four seconds later the table holds the 45
  values and its own number is 9; it owes the client a resend, the client's number being ffffffff, and by the next
  look the resend is no longer owed. The client's table has number ffffffff, 0 bytes of source data, and stays empty.
  So the server did go through its resend, and nothing arrived in the client's table. Why wasn't looked into: the
  mod no longer depends on it.

## What the mod does about it (built 2026-12-07; Pseudo: "the mod uses the table for the 45 values if they are not adjusted in the setting app, but if the user changes them in the settings app that should override the table values")

- `live_balance.ini` (repo: `mod/release/`, shipped beside the DLL): the 45 values as 53 `asset.field=number` lines,
  made from this log's dump and checked key by key against the recorded defaults. `load_live_balance` adds each one
  the profile doesn't set to the override list, marked `base`. They are clamped and fingerprinted like the profile's.
  `build_targets` gives a base value to the config it names and to no vs-AI bot; where a profile value's bot rule
  already targets the same config and field, the base value is left out.
- `table_sync`: the table's entries are overwritten in place with what the config data says, for both realms, on the
  main loop's thread: when a config is written or turns up at a new address, when the table's root or number changes
  (checked every tick), and every two seconds. A config is found by its `Identifier` (`cfg_by_id`, filled by
  `process_config`), walked with the type table, and each leaf that the table lists is copied: an attribute leaf by
  (attribute id, modifier id 0), a modifier's leaf by (attribute id, its `ModifierIdentifier`). Entry layouts from
  0x1415bdaa0 on: bool {u32, byte +4}; float and int {u32, float +4} (the int tree's values are floats, converted with
  cvttss2si on the way out); vec3 and vec4 32 bytes with the vector at +0x10.
- The settings app overlays the file on the recorded defaults (`Defaults.Overlay`), shows `live  (files: x)`, and
  merges it under the profile for the fingerprint (`Effective.Of`).
- `tools/gen_limits.py` pools the file's values with the recorded ones, so no live value can fall outside a limit.
  Four limits widen.
- "Version 4.2 Base" (`mod/release/profiles/`): the same 53 keys at the files' values.
- Cost: `Default` no longer has fingerprint 0, so this version and v0.8.2 or earlier don't connect to each other on any profile.

Stand-in: the file's values under the profile's (one applied, one beaten by the profile, one left to a bot's rule,
one axis of a Vec3 modifier), none passed to the bot, the fingerprint agreed with the app, and ten table values of
five kinds brought to the data while two ids with no config are left. Four deliberate breaks, each failing it.

Flown 2026-12-17 (server_20261217_165637, the updated Steam game, hosting, Default, fingerprint 93274cc4): Pseudo's
Defender launched with 4 missiles instead of 6. EA's data still arrives on the updated game: 12,318 bytes, version 9,
the same 27 ids and 45 lists. In the lobby the sync found 51 of its 53 numbers already equal and two configs not loaded
yet; in the match all 53 equal, none to set, as it should be on Default, since the data holds the live values by then.
So `table_sync` itself has not yet had anything to overwrite in a real match: that needs a profile that changes one of
the 45. The client's table stayed empty, as before.

## Not known

- Why the client's table is empty in a locally hosted match (the unmodded game's too, by one value seen).
- Which of the 45 values each side decides. Three were seen: shield health (server), boost speed and missile count
  (not the server).
- What a joiner's game gets.
- Whether the tables would fill with EA's services unreachable or gone.
- The EA app's copy: not looked at.

## Tools

`override_log=1` writes the tables (see `docs/weapon-effects.md`). The decoding was done with throwaway scripts: an
index of every config's `Identifier` and registered attribute values, the 294 attribute id assets by identifier, and
the 1,141 modifiers by `ModifierIdentifier`. The recorder's outputs used: movement (kind 1) words 1, 7, 8, 11;
health (kind 2) words 7, 8, 9; ammo (kind 6) words 0, 1.
