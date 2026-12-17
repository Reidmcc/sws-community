# The game's update of December 17, 2026

Squadrons' first update in over four years came out on Steam and in the EA app on the same day, with no patch notes. Read here
from the two new exes and the installed data, against our copies of the old ones. "Measured" below means by our own
tools on the development PC's two copies.

## What changed

| | Steam, before | Steam, after | EA app, before | EA app, after |
|---|---|---|---|---|
| exe size | 514,754,880 | 74,663,312 | 463,792,960 | 75,340,136 |
| PE time stamp | 5fdc04ec | 6b182113 | 614a2e7b | 6b181949 |
| image size | 1f168000 | 04dae000 | 1c0e0000 | 04e68000 |
| functions (unwind table) | 194,838 | 194,853 | 196,785 | 196,800 |
| `Network.ProtocolVersion` | 625524 | 988787 | 625524 | 988787 |

- **Denuvo is gone.** The old Steam exe names it and the new one doesn't; the 440 MB executable section is gone and the
  sections have a linker's ordinary names. The EA app's exe keeps EA's own licence wrapper (the `.ooa` section,
  `Activation64.dll`), and its code and data sections are still encrypted on disk. ("Denuvo" still occurs in it, in
  the names of two Origin SDK calls; the old EA exe has those too.)
- **The game's code is the same**, built again on 2026-12-08 (`Engine.BuildInfo.dll`: "IncomShipping", built by
  "builder"). Of the old Steam exe's 194,838 functions, 192,476 have a twin in the new one with the same instructions
  once relocated fields are masked. The handful looked at among the rest differ in table addresses and in the compiler's
  choice of registers. The rest were not looked at one by one. Both exes gained 15 functions.
- **The data is the same** apart from 101 of 97,444 assets on Steam against an index of 2026-10-19: by their names art,
  textures, sound and level dressing, none of them a ship's or a weapon's stats. Not decoded one by one. The
  two new copies differ from each other in 8, all of the tutorial's trading post.
- **The network protocol number changed** (`Scripts/Game.cfg` in `initfs_Win32`). The server refuses a client whose number
  differs (WrongProtocolVersion), so copies from before and after the update can't join each other. Our logs show both old
  builds sending 625524 (`00098b74`); the new copies both hold 988787 (`000f1673`).
- **Still no ASLR.** The new exes have a relocation table, which the old ones lacked, but not the flag that lets Windows
  use it, so the addresses stay fixed. The mod checks the base before it hooks.

## What the mod needed

A table of addresses for each new exe (`tools/ea_map/README.md`), and `game_build.h` knowing four builds where it knew
two. All 197 addresses the source names have a place in both, and every hook site's first bytes are as in the 2020 build,
except the one the EA builds have always compiled differently (`error-event`). Nothing else in the mod depends on the build.

A release before this one refuses the new exes and starts nothing (its launcher says it doesn't know the build), and its
DLL would hook nothing in them.

## Flown

Nothing yet. To look for in the log: `game build: Steam, December 2026` (or `EA app, December 2026`), `all hooks
installed`, no `WARNING: ... game addresses missing`, and `ruleset: ... protocol 000f1673 -> ...`. On the EA app's copy
also `the game has started; hooked after N ms`: the wrapper's last step before the game runs, filling the import table,
is the trigger, and whether the new wrapper still works that way shows only there.
