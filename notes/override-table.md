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
- 20:55:41: switched off again as the match ends; the 45 values stay.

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

## The values are in force in a mod session (measured)

The flight recorder reads the ship's own outputs. In a launch with the profile 'Default' and no value overrides at all
(`server_20261207_193448`, a B-wing), the player's ship reported `AfterburnerMaxSpeed` 210 and
`CurrentMaxShieldHealth` 600 for the whole record. Disk says 200 and 400; the table says 210 and 600. Three later
launches the same evening (profile 'Testing', nothing set on the B-wing's movement) report 210 as well.

So a host's match is already played with these 45 values, as long as the table arrives. One flight, two outputs; the
other 43 were not measured.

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

So in both cases the table is consulted AFTER the config's own data is read, and it wins.

## What that means for the mod (by the code; not yet shown in flight)

The value engine writes a profile's values into the config's data. For these 27 configs' 45 values the game then
replaces what it read with the table's value. If that is the whole story:

- A profile's value on one of these 45 is not what the match is played with.
- The settings app shows the disk's value as the game's own for them, and the match uses another.
- The four B-wing weapons' new "Turn Rate While Firing" rows do nothing while the table is in use. The Y-wing's and
  TIE Bomber's rotary cannons are not in the table, so a changed penalty should be tried on one of those.

One older record bears on it and does NOT settle it: on 2026-10-21 (`server_20261021_173533`, profile
'Stress_xwing_movement', which sets the X-wing's `afterburneractivationcost` to 0.15; disk 0.05, table 0.07) each
boost start took 0.07 off the afterburner charge and, two to four tenths of a second later, another 0.08. The total is
the profile's number and the first step is the table's. What the two steps are is not known.

The test that would settle it: a profile that sets the B-wing's `afterburnermaxspeed` and `maxshieldhealth` to values
that are neither the disk's nor the table's, one launch, and the recorder's two outputs.

## Not known

- What fills the table, and whether it would be there with EA's services unreachable or gone.
- Whether a joiner's game needs it: the host's server table held the values and the host's client table was empty.
- Whether the mod's writes or the table's win for the 37 plain values (above).
- The EA app's copy: not looked at.

## Tools

`override_log=1` writes the table (see `docs/weapon-effects.md`). The decoding was done with throwaway scripts: an
index of every config's `Identifier` and registered attribute values, the 294 attribute id assets by identifier, and
the 1,141 modifiers by `ModifierIdentifier`.
