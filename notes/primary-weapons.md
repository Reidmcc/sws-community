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

- Two items of one family in a kit (the B-wing's weapons beside a ship's own of that name).
- The X-wing given a B-wing weapon: its list becomes four lasers, the first again, then its front barrel. Whether
  anything read that front barrel by its old place (index 4) isn't known; no X-wing primary has a front barrel type.
- A weapon whose pattern is shorter than the ship (the TIE Fighter's `[[0,1]]` on an Interceptor or Defender) fires
  two of its cannons.
- Whether four bolts really leave the Y-wing's two cannons. The prototype's flight looked right, and two bolts would
  have looked the same. For it: the Y-wing's turret has barrel type Front and the pattern `[[3],[4]]` over a list whose
  `Barrels` is 2 (the second reader's reading), so pattern indices are places in the whole list and 2 and 3 would have
  been past a two-entry list. To settle it: damage per trigger pull with `hit_log`, against the same cannon on the
  X-wing.
- `WeaponSlot` at +188 has not been read in a running game (0 is primary by the game data's enum table). The log
  line of `primary_barrels_partition` lists every weapon component's slot and equipment values on its first real run.
- The hangar's names for the weapons. The grid's are the app's own.
