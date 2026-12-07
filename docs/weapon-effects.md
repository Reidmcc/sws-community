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

Two switches say when a weapon's modifiers apply besides while firing: `weapon.applyattributemodifiersinprefire`
(during the wind-up; on for the beams) and `weapon.applyattributemodifiersincharge` (while charging; on for the charge
cannons).

The Y-wing and the TIE Bomber each have two sets of rotary cannon configs. The game uses the ones whose names start with
`starshipweaponconfigls_`. The older `starshipweaponconfig_chaingun_ywing` and `_tiebomber` carry no penalty and aren't
what the hangar equips.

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

## What has been checked

The values and their stock numbers are read from the game's data, and the stand-in test writes each kind through the
mod's real code. As of 2026-12-07 nobody has flown a changed value from this half, and the tips for most of them come
from their names alone; the app says so on those.
