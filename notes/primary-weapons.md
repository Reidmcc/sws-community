# Primary weapons from other ships: research record (2026-12-02)

Asked by the community through Pseudo: unlock other ships' primary weapons the way `[extra_items]` unlocks
countermeasures and auxiliaries. The worry was mount points: every ship's cannons sit in different places, and the
X-wing has four where the Y-wing has two.

## What the game data says

Read with `local/tools/swsdata.py` (`dump <asset>`, not in the repo) from the ten ship blueprints, the 40 primary slot
configs and their weapon configs and firing patterns.

**The mount points are the ship's, not the weapon's.** A ship has one `StarshipWeaponComponentData` per weapon slot
(`WeaponSlot` +188: primary, countermeasures, auxiliary; `EquipmentSlot` +192 for the two aux). The component holds:

- `Barrels` (+184): how many barrels of the default type it has;
- `BarrelsLinkHashes` (+136, an Int32 array, count at -4): the names of its barrel locators;
- `BarrelCounts` (+128): counts of barrels of other types (`StarshipBarrelType_Front`, `_Back`, `_Bottom`);
- `DefaultWeaponConfig` (+152).

The names are the same on every ship. The laser barrels are -1985304289, -1985304290, ... (one lower each); other
families are -870372625.. ("front") and -541614425.. ("back").

| Ship | Primary's `Barrels` | Its list |
|---|---|---|
| X-wing | 4 | four laser barrels, then one front barrel (`BarrelCounts` Front 1) |
| Y-wing, A-wing, U-wing, TIE Fighter, TIE Bomber, TIE Reaper | 2 | two laser barrels |
| B-wing | 5 | five laser barrels |
| TIE Interceptor | 4 | four laser barrels |
| TIE Defender | 6 | six laser barrels |

**A weapon names no mount point.** Its firing data has a `BarrelType` (Default for every primary), a `FiringMode`, and a
`StarshipWeaponFiringPattern`: an asset with steps, each a list of `BarrelIndices` that fire together. A barrel index is a
position in the ship component's list (the Y-wing's turret fires `[[3],[4]]` of its aux component's list, the two front
barrels there).

| Weapons | Pattern |
|---|---|
| X-wing burst, burst auto and charge cannons | `[[0,1,2,3]]` |
| A-wing charge cannon; every TIE Fighter primary | `[[0,1]]` |
| TIE Interceptor charge cannon | `[[0,1,2,3]]` |
| TIE Defender lasers | `[[0],[1],[2],[3],[4],[5]]` |
| TIE Defender burst and charge cannons | `[[0,1,2,3,4,5]]` |
| every B-wing primary | `[[0,3],[1,4],[2,3],[0,4],[1,3],[2,4]]` |
| the rest (standard lasers and ion cannons elsewhere, chain guns, the A-wing's and Interceptor's SMG, the U-wing's and Reaper's auto cannon) | none |

So a borrowed weapon fires from the borrowing ship's own cannons, as far as that ship's list goes. That fits October's
flights (an inference, not rechecked): borrowed auxiliaries worked because the ship supplies the barrels; the beams
drew in front of the cockpit on the X-wing because its aux components have `Barrels` 0 and no laser names; the Y-wing's
turret needs entries 3 and 4, which a TIE Fighter's aux list doesn't have in those places.

**Families.** A slot config has a `ConfigFamily`. The X-wing's burst cannons each have a family of their own. Shared
families: the A-wing's and X-wing's charge cannons; the TIE Fighter's and Defender's burst cannons; the TIE Fighter's,
Interceptor's and Defender's charge cannons; and four that each pair a B-wing weapon with the Rebel weapon of the
same name (its chain gun with the Y-wing's, its auto-aim chain gun with the Y-wing's, its auto cannon with the
U-wing's, its lasers with the other four Rebel ships'). What the hangar does with two items of one family in a kit is
not known. The rules allow it only with a B-wing weapon: on a ship with its own weapon of that name, on a ship also
given another ship's (the X-wing with the Y-wing's chain gun and the B-wing's), and on any Rebel ship given the
B-wing's laser.

## The prototype (flown 2026-12-02)

`primary_prototype=1` (branch `claude/primary-prototype`): the Y-wing's hangar offered the X-wing's burst cannon, and the
Y-wing's primary list `[a, b]` became `[a, b, a, b]`. Pseudo: "It worked beautifully! The mount points were right, the
overlapping bolts for 3 and 4 weren't noticeable, the sound effects were right, the firing pace was right, everything!"
Not tried: the same weapon without the longer list.

**Corrected 2026-12-05: the list was NOT lengthened in that flight.** Its log line reads "0 weapon components ... now
list four barrels" (`server_20261202_233002`, line 985), and nobody read it at the time. So what Pseudo flew was the
X-wing's burst cannon over the Y-wing's stock two-entry list, and there were no overlapping bolts to notice. What the
game does with pattern indexes 2 and 3 over a two-entry list isn't known; nothing crashed.

## Flown 2026-12-05 (the general build, d5661ca; Steam, hosting, profile Testing)

Logs `server_20261205_123207`, `_124446`, `_124654`, `_124822`, `_125000`. Two faults, both the mod's:

1. **No barrel list was changed.** Every given ship logged "primary weapon component isn't laid out as expected" with
   an empty component list. The weapon components are not in the blueprint partition's instance list (`+0x20`): they
   hang in the entity's component tree, StarshipEntityData `+0x60`, then each component's `+0x70`, the way the
   ship-scale code reaches them. The stand-in had passed because its fake ships put the components in the instance
   list: the test was built from the same assumption as the code (the lesson of the auto-start's manager, again).
   Fixed in 2a337ac: `weapon_comps_walk`; the stand-in's ships now hold them in the tree only.
2. **The Y-wing's chain guns were refused** ("the ywing's kit has no primary named chain_gun"), on the X-wing, A-wing
   and U-wing. Pseudo saw only the B-wing's two in the hangar and guessed a clash; it was the lookup. The Y-wing's kit
   lists both (AdditionalConfigs, TelemetryName `chain_gun` / `auto_cannon_chain_gun`, ID 0, read in the game data).
   They and the TIE bomber's two are the only primaries whose Config import names a file the data reader here can't
   find, and the lookup required a Config. That it was empty when the kits were read is the likely cause and was NOT
   seen. Fixed in 2a337ac by not requiring it; the log says "its weapon data wasn't filled in yet" where that is so,
   and a failed lookup now logs what the kit holds.

What did work (Pseudo): the B-wing's chain gun and auto-aim chain gun "do show up in the loadout screen and work when
equipped", tested on the X-wing and A-wing; and the B-wing's standard laser was flown on the X-wing. So two items of
one family in a kit was fine there (the B-wing's laser beside the X-wing's own).

**The B-wing's laser on the X-wing against the B-wing's own** (`_125000`, `hit_log`, hits on TIE bomber creep; Pseudo
flew the X-wing first, then the B-wing, no overcharge). The B-wing's firing data has
`AssignBarrelIndexToProjectileIndex` with barrel indexes 0-2 its laser bolt and 3-4 its ion bolt, and the pattern
fires one of each per step. In the log both ships land a laser hit (material 3, 80 at full) and an ion hit (material
10, 60 at full, always 0.75 of the laser's) per step, and the steps are 0.15 s apart on both. The X-wing's stock list
is `[L1 L2 L3 L4 F1]`, so every index existed and its ion bolts left from its fourth cannon and its front barrel. The
X-wing's hits were closer in (up to the full 80 and 60; the B-wing's sat at 58 and 44), about 37% more per hit, which
fits Pseudo's "damage with the X-wing felt faster". Not shown: an extra set of damage from a fourth cannon. One thing
unexplained: ten hits of exactly 60.0 on material 3 during the X-wing's 9.5 s, off the step rhythm; hits of 30 and 60
from other attackers run through the minute between the two ships, and the hit log doesn't name the attacker.

## Read 2026-12-06 (2a337ac, the EA app's copy, hosting, to the lobby; nothing fired)

A launch made to test something else (the EA offer id), with a profile that gives the X-wing the B-wing's three
primaries and the B-wing the X-wing's three. Log `server_20261206_133905`, build stamp `Dec  5 2026 13:12:06`. One
line, the first of its kind in any log:

    primaries: starship_xwing's primary lists 5 barrels now, its 4 in turn, for the primaries it was given (weapon
    components, slot/equipment: barrels of list: slot 0/0: 4 of 5; slot 2/1: 0 of 3; slot 1/0: 0 of 9; slot 2/0: 0 of 3)

What it shows:

- **The tree walk finds the weapon components in the game**, on the EA app's build: four on the X-wing. So 2a337ac's
  fix for "no barrel list has ever been lengthened" works where it has to.
- **`WeaponSlot` at +188, read in a running game for the first time:** 0 the primary, 1 the countermeasures, 2 the
  two auxiliaries (`EquipmentSlot` 1 and 0), as the game data's enum order said. The part in brackets is each
  component as found, before the change: the primary had `Barrels` 4 over a list of 5 (`[L1 L2 L3 L4 F1]`), and the
  other three list no laser barrels (`Barrels` 0), which fits the beams drawing from nowhere on the X-wing in October.
- **A lengthened list has now been live in a game** without a crash at load: the X-wing's primary reaches 5 for the
  B-wing's weapons, so by the code its list is `[L1 L2 L3 L4 L1 F1]`. The log line gives the reach, not the new list.

The B-wing got no such line: the X-wing's weapons reach 4 and it has five barrels of its own. No Y-wing chain gun was
in that profile, so that fix is still unseen. Nothing was fired, so every firing question below stands.

## What is built

`[extra_items]` entries with a dot, `<source ship>.<item>`. The rules are Pseudo's (2026-12-02):

- the same faction only (the other's bolts are the wrong colour);
- only the primaries in Pseudo's list (the table `kExtraPrims`): burst, burst auto and charge cannons, chain guns, SMGs
  and auto cannons, plus all four of the B-wing's, its standard laser among them. Not the ion cannon: every ship has
  one but the B-wing, and the B-wing isn't given one. The second reader raised it; Pseudo, 2026-12-05: "No, the
  B-wing's lasers all incorporate ions automatically; that's what makes then unique.";
- not to a ship that has its own weapon of that name, except from the B-wing, whose weapons fire laser and ion
  together and are their own kind;
- one weapon of a name per ship from the others (the first in the list's order), plus the B-wing's.

As a ship's blueprint loads (`primary_barrels_partition`), its primary's list grows to what the weapons it was given
reach: its laser barrels again, in turn, ahead of whatever the list held after them. `Barrels` is left, so weapons
without a pattern use the ship's own count. The loadout resolver gives a primary the ship doesn't offer the ship's
default primary. The unlock list has to hold the ten standard lasers, so the B-wing's borrowed one counts as owned:
that list is made by a local tool outside the repo (`local/tools/unlock_ids.py`, changed 2026-12-02 to take the
default primaries), and `make_release.bat` now refuses a list without them.

## Not known

- A lengthened barrel list FIRING: one has loaded (see "Read 2026-12-06") and none has fired. With one, the Y-wing
  should fire the X-wing's burst cannon as four bolts, two from each cannon. To check: damage per trigger pull with
  `hit_log`.
- What the game does with a pattern index past the list (the prototype flight had that and nothing crashed).
- Two items of one family in a kit, for the cases not flown yet: the Y-wing with its own chain gun and the B-wing's.
- The X-wing given a B-wing weapon, once the list is lengthened: four lasers, the first again, then its front barrel,
  so the ion bolts leave from cannons 4 and 1 where on 12-05 they left from cannon 4 and the front barrel.
- A weapon whose pattern is shorter than the ship (the TIE Fighter's `[[0,1]]` on an Interceptor or Defender) fires
  two of its cannons.
- Weapons with no pattern (chain guns, SMGs, auto cannons, standard lasers) on a ship with more or fewer cannons than
  their own: that they fire the ship's barrels one at a time, so the cannon count doesn't change their damage, is read
  from the data and not measured.
- `WeaponSlot` at +188 has been read on one ship, the X-wing (see "Read 2026-12-06": 0, 1, 2 as the enum table
  says). Not read on a TIE, whose weapons hang under the targeting computer.
- Whether the Y-wing's and TIE bomber's chain guns work on another ship, and what their slot configs' Config held.
- The hangar's names for the weapons. The grid's are the app's own.
