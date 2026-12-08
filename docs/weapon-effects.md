# What a weapon does besides shooting

A weapon's config has two halves. The firing half holds its energy, cooldown and timings, and has been in the values
list from the start. The other half, `weapon`, holds what the weapon does to the ship that carries it, its projectiles,
and the data of the specialised weapons: beams, repair kits, the tractor beam and the rest. The mod exposes it too.

In the settings app these values appear under each weapon, in a **Weapon** group. In a profile file their keys start
with `weapon.`:

```ini
[values]
starshipweaponconfigls_chaingun_bwing.weapon.attributemodifier.axisturnratesfactor=-0.4
```

## The turn-rate penalty

Rotary cannons and beam cannons slow the ship's turning while they fire. The game does it with two modifiers on the
weapon, both a fraction of the ship's own rate (`-0.5` is half as fast, `0` is no penalty):

| Value | What it changes |
|---|---|
| `weapon.attributemodifier.axisturnratesfactor` | the normal turn rate |
| `weapon.attributemodifier.driftaxisturnrate.x`, `.y`, `.z` | the turn rate while drifting, per axis |

Drifting uses its own turn rates, so the game sets all four to the same number, and a change should too.

Stock values, read from the game's data:

| Weapon | Penalty |
|---|---|
| Y-wing and TIE Bomber rotary cannons (plain and auto-aim) | -0.5 |
| B-wing rotary cannons (plain and auto-aim) | -0.6 |
| B-wing lasers (plain and auto-aim) | -0.45 |
| Beam cannons and the B-wing's ion beam | -0.9 |

### When the penalty applies

A weapon's modifiers go on when it starts firing and come off when it stops. For a rotary cannon that is after its
wind-up: the ship turns freely while the barrels spin up, and from the first shot it eases down to the slower rate over
a couple of seconds, then back up after the last shot.

`weapon.applyattributemodifiersinprefire` moves the start earlier: on, the modifiers go on as the wind-up begins, and
come off when firing stops or the wind-up is cancelled. It is on for the beam cannons and off for the rotary cannons.
Turn it on for a rotary cannon to slow the ship during the spin-up as well.

`weapon.applyattributemodifiersincharge` is locked. It says what kind of weapon this is: on, the modifiers follow
charging and the weapon's firing is ignored. Only charge cannons charge, and only they have it on. On any other weapon
the modifiers would never apply, and with the wind-up switch on as well they go on and never come off (flown: a
B-wing's rotary cannon kept its penalty for the rest of that life).

The Y-wing and the TIE Bomber each have two sets of rotary cannon configs. The hangar's are the ones whose names start
with `starshipweaponconfigls_`. The older `starshipweaponconfig_chaingun_ywing` and `_tiebomber` carry no penalty; only
the ship's blueprint names them, as a default a loadout always replaces.

## The charge cannons

A charge cannon's modifiers raise the damage its own ship takes by half while it charges: 0.5 on each of
`weapon.attributemodifier.hulldamagemultiplier_laser`, `_nonlaser`, and the two `shielddamagemultiplier_` values.

## Beams

`weapon.beamparamslist[0].startdamageattribute` and `.enddamageattribute` are the beam's damage rate at its near and far
end, `weapon.maxbeamlengthattribute` its length and `weapon.beamextensionspeedattribute` how fast it reaches out.

## The specialised weapons

Each has a few values of its own: the repair kits' repair rates, the Sensor Inverter's range and interval, the Boost
Extension Kit's refill, the Advanced Power System's charge shares, the Y-wing turret's activation delay. Every weapon
also lists `weapon.projectilelist[i].inheritweaponspeedamount`, how much of the ship's speed a projectile starts with.

## Effects and modifier sets

Some weapons put an effect on a ship: the tractor beam on its target, the Assault Shield on its own ship. What the mod
reaches of those:

- **A weapon's own effect inputs**, `weapon.applyaffectorinputsonself[i]` and `weapon.applyaffectorinputsontargets[i]`:
  a duration and a switch that makes the effect use it. The tractor beams use this (1.75 seconds).
- **Shared effect inputs**, each a section of its own (`applyaffectorinput_...`). An input that several weapons name
  is listed once, there, and not under each weapon.
- **Modifier sets**, each a section of its own (`starshipattributemodifiersconfg_...`, the game's own spelling). The
  Assault Shield's turn-rate penalty is one: `starshipattributemodifiersconfg_assaultshield_maneuverability`, -0.75.

The effects themselves, with their own durations and strengths, are not exposed yet.

## Limits

Modifiers follow the components' rule: down to -0.9, and up to 5 times the highest stock value, or 0 where the game
never raises the attribute. So a turn-rate penalty can be set anywhere from -0.9 to 0. Everything else follows the
general rule in [limits.md](limits.md).

## Diagnostics

`override_log=1` under `[server]` in `server.ini` writes out the game's own table of modifier overrides. Before the game
uses a modifier's value, it looks the modifier up in that table, and a match replaces the value from the data. The log
gets an `overrides:` line for the server's table and the client's whenever their contents change, and one line per
entry: the id it is filed under, the attribute's identifier, the modifier's identifier and the value. It only reads.

The table is where the developers' last balance changes arrive: they never reached the game's files. One launch
(2026-12-07) found 45 values in the server's table, the B-wing's turn-rate penalties among them at -0.4 and -0.3 where
the files say -0.6 and -0.45. The client's table was empty in the same launch, and a match hosted by the mod followed
the table for some of the 45 and the files for others. The mod now applies those 45 values itself and keeps the game's
table equal to the data, so a penalty changed in a profile is what both halves of the game use
([live-balance.md](live-balance.md)). That is tested on the stand-in and not yet flown.

The same switch writes `overrides: filling:` lines: each table's own version number, whether the server owes the
client a resend, and how much source data each side holds. They are there to find out why the client's table is
empty.

## What has been checked

The values and their stock numbers are read from the game's data, and a launch recorded the same 2,000 values from the
running game. The stand-in test writes each kind through the mod's real code. When the modifiers go on and come off is
read from the game's code and seen in flight records (2026-12-07, a B-wing's rotary cannon: free turning through the
wind-up, then easing down while firing).

Not yet shown in flight: that a changed penalty value changes the turn rate. The flight flown with the penalty at 0
held no hard turn while firing, so it can't tell. The tips for most of the other values come from their names alone;
the app says so on those.

The settings app lists six weapon configs only with "AI, single-player and unused configs" ticked: the default weapon
a ship's blueprint names for a slot, which a loadout always replaces (the B-wing's plain "Lasers", a second rotary
cannon on the Y-wing and TIE Bomber, and one each on the TIE Defender, U-wing and X-wing).
