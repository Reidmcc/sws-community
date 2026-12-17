# Extra weapons and items

A profile can let a ship carry another ship's primary weapons, countermeasures and auxiliaries, for example the X-wing's burst cannon on the Y-wing, or a tractor beam on the TIE Defender. Pick them in the settings app's **Extra weapons and items** grid on Rules and fixes: one row per item, one column per ship. Click an open cell to give that item to that ship, and click again to take it back. The ship's hangar and briefing room then offer it like any of its own.

The grid also takes a ship's own items away: click a "stock" cell and it reads "removed". The ship's hangar no longer offers that item.

In the profile it's an `[extra_items]` section, one line per ship, with items by the game's own names. An item taken away has a `-` in front:

```ini
[extra_items]
tiedefender=tractor_beam,missile_torpedo
awing=aux_advancedpowersystem,-stealth
ywing=xwing.burst,bwing.chain_gun
```

A primary weapon is written with the ship it comes from, `<ship>.<item>`.

The grid shows each item by its in-game name. The anti-fighter missile is the Empire's Anti-Starfighter Missile; the New Republic calls it the Quick-Lock Missile. The profile file uses the game's internal names, which the grid shows on hover. The ships are `xwing`, `ywing`, `awing`, `uwing`, `bwing`, `tiefighter`, `tiebomber`, `tieinterceptor`, `tiereaper` and `tiedefender`. Hovering an item's name in the grid shows its name for the profile file. The setting is part of the fingerprint, so everyone in a match offers the same items.

## How it works

Each ship's hangar offers the items its customization data lists. As that data loads, the mod adds the chosen items to the ship's list. This happens in every player's game, since everyone runs the mod.

- **The item is the other ship's own,** with that ship's values. To tune a borrowed item, change it under the ship it comes from.
- **Where several ships carry an item,** the one used is the first of the same faction to carry it, in the order above. If none of that faction does, it's the first of the other faction. So the Defender's tractor beam is the Reaper's, not the U-wing's.
- **An item the ship already carries** is left as it is.
- **Ownership:** a borrowed item is owned through the unlock list, so it needs `all_unlocked=1` in `server.ini`, which release builds have. The list includes the items that are free defaults on their own ships, like the laser mines, the resupply droid or each ship's standard lasers. Without them a borrowed default showed the unlock icon, and picking it sent a purchase request that the game's backend refused.

## Primary weapons

Each row of the grid's first group is one ship's own weapon, such as the X-wing's burst cannon. The rules:

- **The same faction only.** The other faction's bolts would be the wrong colour.
- **These weapons:** burst, burst auto and charge cannons, chain guns, the SMG and the auto cannon. Not the standard lasers, which every ship has, nor the ion cannon, which every ship but the B-wing has. The B-wing isn't given one: its own lasers already fire ion with every shot, which is what makes them its own kind.
- **Not to a ship with its own weapon of that kind.** A ship with a charge cannon doesn't get another ship's.
- **The B-wing's weapons go to any Rebel ship,** its standard laser included, even one with a weapon of the same name: they fire laser and ion together, which no other ship's do.
- **One weapon of a kind from the other ships.** The Y-wing can have the X-wing's charge cannon or the A-wing's, not both. Ticking one unticks the other. In a hand-edited profile that lists both, the one whose ship comes first by name is kept.

**The weapon fires from the borrowing ship's own cannons.** In the game's data the mount points belong to the ship, and a weapon only says which of the ship's barrels fire together, by number. The X-wing's burst cannon fires barrels 0 to 3; the Y-wing has two. So for a ship given a weapon that reaches further than its own barrels, the mod makes the ship's barrel list longer as the ship loads, with its own cannons again in turn. By the data, the Y-wing should then fire the X-wing's burst cannon as two bolts from each of its two cannons, with the damage the weapon does on the X-wing. No flight has had a lengthened list yet: in the flights of 2026-12-02 and 12-05 the mod didn't find the ships' weapon parts and left every list as it was (fixed since, not flown).

A borrowed weapon's damage is the weapon's own, bolt for bolt: the weapon's pattern decides how many bolts fire per shot, and the ship's cannon count doesn't. Measured once: the B-wing's laser on an X-wing landed one laser hit and one ion hit per step, at the same pace as on the B-wing.

By the same reading, a weapon written for fewer barrels than the ship has, like the TIE Fighter's burst cannon on an Interceptor, should fire only that many of its cannons. That hasn't been flown.

It's the other ship's own weapon, with that ship's values. A ship's own primaries can't be taken away.

## Taking items away

- **Every ship keeps at least two of its stock auxiliaries and one of its stock countermeasures,** so the game can always fill its countermeasure slot and both aux slots. In the grid, the last ones a ship keeps are greyed, and clicking one says why. The mod ignores a hand-edited profile that asks for more, with a line in the log.
- **A default taken away** (each ship has one default countermeasure and two default auxiliaries, which fill empty slots) is replaced by the first stock item of the same kind the ship still has. That item becomes the default.

## Loadouts that hold an item the ship doesn't offer

A loadout keeps each item by its id. A loadout made where a ship could carry another ship's item, or before one of its own items was taken away, can hold an item that this match's profile doesn't offer that ship. The game would leave that slot empty. The mod gives the slot the ship's default instead, for every player and with any profile. The loadout itself keeps the item, so it comes back in a match that allows it.

## What can't be given

- **The B-wing's Gyro/Aux Control Module** (`aux_bwing_rotation`): no other ship has the parts it turns.
- **The two beams,** the B-wing's Ion Beam (`sec_ionbeam`) and the Beam Cannon the Y-wing, TIE Bomber and B-wing carry (`beam`):
  their effects are drawn from their own ship's laser mounts. Flown on an X-wing, both worked, but the beam started in
  front of the cockpit, joined to nothing. They can be revisited if mount points are ever worked out for primary weapons.
- **The Y-wing's Automatic Ion Cannon** (`laser_turret`): it sits on the Y-wing's turret mount, on top of the ship. On a TIE Fighter it didn't work.
- **The TIE Defender's APS** (`aux_advancedpowersystem`) on the TIE Fighter, Bomber or Interceptor: it needs shields, and those three have none.

The grid shows these as a dash. The mod also leaves them out of a hand-edited profile, with a line in the log.

**Clear the grid**, under it, takes every extra item out of the profile at once, after asking.

## Tested

Primary weapons, flown on Steam's copy, all over the ships' stock barrel lists (above):

- 2026-12-02, a prototype: the X-wing's burst cannon on the Y-wing fired from the Y-wing's two cannons with the right sound and pace.
- 2026-12-05: the B-wing's chain gun and auto-aim chain gun showed in the X-wing's and A-wing's hangars and worked when equipped. The B-wing's standard laser was flown on the X-wing and measured against the B-wing's own with the hit log: the same hits per step, at the same pace.
- 2026-12-05: the Y-wing's two chain guns did not show on the X-wing or A-wing. The mod had refused them. Fixed since, not flown.

Not flown: a lengthened barrel list; the Empire's ships; a weapon written for fewer barrels than the ship has; the Y-wing with its own chain gun and the B-wing's (in the game's data those two share a family, as the B-wing's laser does with the X-wing's own, which was fine).

The Reaper's tractor beam on the Defender was flown on 2026-10-30. It showed in the hangar and the briefing room, and worked in flight.

Also flown on an X-wing (2026-10-30): stealth and the missile corrupter countermeasure, which worked, and the two beams, which worked but looked wrong (above). Later the same day: the Defender's power system on the A-wing, across factions, worked; the laser turret on a TIE Fighter didn't.
