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
- **The game's code is the same, as far as looked**, built again on 2026-12-08 (`Engine.BuildInfo.dll`: "IncomShipping", built by
  "builder"). Of the old Steam exe's 194,838 functions, 192,462 have a twin in the new one with the same instructions
  once relocated fields are masked. The handful looked at among the rest differ in table addresses, and one of the mod's
  hook sites (`starship-direct-hit`) in how the compiler spots a method it has inlined. The rest were not looked at. Both exes gained 15 functions.
- **The data is the same** apart from 101 of 97,444 assets on Steam against an index of 2026-10-19: by their names art,
  textures, sound and level dressing, none of them a ship's or a weapon's stats. Not decoded one by one. The
  two new copies differ from each other in 8, all of the tutorial's trading post.
- **The network protocol number changed** (`Scripts/Game.cfg` in `initfs_Win32`). The server refuses a client whose number
  differs (WrongProtocolVersion), so copies from before and after the update can't join each other. Our logs show both old
  builds sending 625524 (`00098b74`); the new copies both hold 988787 (`000f1673`).
- **Still no ASLR.** The new exes have a relocation table, which the old ones lacked, but not the flag that lets Windows
  use it, so the addresses stay fixed. The mod checks the base before it hooks. One
  difference: with Windows' "Force randomization for images (Mandatory ASLR)" switched on (Exploit protection; off by
  default), the new exes can be moved, which the old ones couldn't. The mod then hooks nothing and its log says "ABORT: exe
  base"; on the EA app's copy only after two minutes of waiting.

- **Easy Anti-Cheat is still there.** Steam's file list for the new build (manifest 3576898104208173736) has the same 32
  files under `EasyAntiCheat` as the old one. What it dropped is the entries for the bare folders (`Data`, `Patch`,
  `scripts` and `EasyAntiCheat` alike), which a site comparing the lists can show as folders removed. Two of the files are
  new, `Certificates/game.bin` (on the EA app's copy too) and Steam's install script, and Steam still starts the game
  through `starwarssquadrons_launcher.exe`. Whether its service still runs a session was not tested.
- **About 2,800 functions left Denuvo's section** for the game's ordinary code: the old exe had 192,017 functions in its own
  sections and 2,821 in the protection's, the new one 194,853 and none. Not read yet. `inventory-unlocks.md` marks
  several things as "probably in protected code" that can be looked for now.
- **The Steam exe no longer imports `SteamAPI_RestartAppIfNecessary`**, only `SteamAPI_Init`. `steam_api64.dll` still names
  `SteamAppId` (the environment variable) beside `steam_appid.txt`, so the launcher can pass the app id itself
  (it does now, see Flown).
- **It starts faster** (from the DLL's load to the main loop, one start each, development PC): Steam 7.6 s before, 0.2 s
  after; the EA app's copy 13.3 s before, 2.2 s after.

## What the mod needed

A table of addresses for each new exe (`tools/ea_map/README.md`), and `game_build.h` knowing four builds where it knew
two. All 196 addresses the source names, and one jump target the generator adds, have a place in both, and every hook site's first bytes are as in the 2020 build,
except the one the EA builds have always compiled differently (`error-event`). Nothing else in the mod depends on the build.

A release before this one refuses the new exes and starts nothing (its launcher says it doesn't know the build), and its
DLL would hook nothing in them.

## Checked by a second reader (2026-12-17)

With their own scripts and masking, not the repo's tools: all 197 entries of both tables confirmed, every hook's stolen
bytes, and all 346 of `config_types.h`'s fields at their offsets. No class in either new build has a changed field list.

## Flown (2026-12-17, the test package of a101ab5, as host, Default profile)

- **Steam**, 14:58 to 15:01: hooked at load, straight into the lobby, into the match and back to the menu.
- **The EA app's copy** (an Epic purchase), 15:01 to 15:04: the same. Its wrapper still fills the import table last:
  hooked 1.8 s after load. The game's main loop was created 0.4 s later, where the old build took about 7 s (Denuvo's
  start-up, presumably). The hooks have to be in before that, so the margin is smaller now; the poll is every millisecond.
- Both logs: protocol `000f1673`, 53 loadouts from EA, no missing address, no hook refused, no exception.
- **Steam and EA together:** the owner joined, on the EA app's copy, a match a friend hosted on an updated Steam copy
  (15:23, in the match 5.5 s after the start), both on a customised Bomber Escort Fleet Battle (fingerprint 09299b44). An
  attempt a minute and a half earlier, on Default against that host, was turned away, as it should be.
- **Without `steam_appid.txt`** (Steam, 16:38), with `SteamAppId=1222730` in the environment instead: signed in to EA, its
  loadouts in, into the lobby. The launcher sets it now, flown the same way at 16:56 (the file gone from the game folder).
- **With the internet unplugged** (Steam, 16:35): the main menu, the mod's unlocks in, then the game's failed-to-connect
  error; the auto-start's 30 s fallback then put it in the lobby. Only the default loadouts: the mod lays saved ones over
  EA's records, and there were none. The game's error event names its own reason offline (`d012c15b`, status 3), where an
  online start begins with `8ec30718`, status 6.
- **A wrong offer id no longer stops the EA app's copy** (15:43 and 15:47, `ea_offer=` naming one the account doesn't hold):
  the EA app logged "could not find entitlement" and the game ran. The updated game no longer asks the EA app for a licence
  by that id at all (no "Requesting license" line since the update). EA's wrapper is still there, on an account that owns
  the game, so this says nothing about starting without owning it.
- **Not flown:** a Steam player joining an EA host.

To look for in a log: `game build: Steam, December 2026` (or `EA app, December 2026`), `all hooks
installed`, no `WARNING: ... game addresses missing`, and `ruleset: ... protocol 000f1673 -> ...`. On the EA app's copy
also `the game has started; hooked after N ms`: the wrapper's last step before the game runs, filling the import table,
is the trigger, and whether the new wrapper still works that way shows only there.
