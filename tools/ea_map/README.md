# The other builds' address maps

The mod names every game address as the Steam build's of December 2020. The game's other builds are the same code linked
differently, so almost every address moves. Each gets a map, made once from that build's code as it sits in memory, and
`tools/gen_build_ea.py --build <name>` writes it into a table with the evidence for each address. At run time the mod
tells the builds apart by the exe's PE header and looks addresses up through `G()` (`mod/game_build.h`).

| Name | Build | Table |
|---|---|---|
| `ea` | the EA app's, September 2021 | `mod/build_ea.h` |
| `steam2026` | Steam's, built 2026-12-08, released 2026-12-17 | `mod/build_steam2026.h` |
| `ea2026` | the EA app's, the same dates | `mod/build_ea2026.h` |

Nothing from the game goes into the repo apart from those tables' addresses and the few expected prologue bytes that
differ (the mod's source already carries the 2020 Steam ones).

## What it needs (all under `work/`, which git ignores; `SWS_WORK` names another folder)

- `work/starwarssquadrons.exe`: a copy of the 2020 Steam build's exe. Steam no longer serves it, so keep it.
- The target build's image, at the path `imgs.py` gives for its name. The EA app's exes are encrypted on disk until EA's
  wrapper decrypts them at start, so theirs are captured running, by `mod/sws_dump.dll` (`mod/build_dump.bat`), started
  through `sws_launch.exe --target <exe> --dll sws_dump.dll`, which gives it the EA app's environment; the image is
  written beside the DLL. An exe that isn't encrypted (Steam's of 2026) is laid out by `flat_image.py <exe> <image>`.
- For the 2026 builds, the exe itself too (`IMPORTS` are read from it by name).
- `capstone` in the project's `.venv`.

## Steps (set `SWS_BUILD` to the build's name; results go beside its image)

1. The function lists, from each image's unwind table:
   `.venv/Scripts/python.exe -c "import sys; sys.path.insert(0, 'tools/ea_map'); from imgs import *; import os; os.makedirs(RESULTS, exist_ok=True); pickle.dump(funcs(Steam()), open(os.path.join(RESULTS, 'funcs_steam.pkl'), 'wb')); pickle.dump(funcs(Dump()), open(os.path.join(RESULTS, 'funcs_ea.pkl'), 'wb'))"`
2. `align.py`: pairs the two lists by function size (unique sizes anchor it), writing `fmap.pkl`.
3. `verify.py`: checks every pair instruction by instruction. Lengths and text must match, except RIP-relative and
   branch targets, which are collected as evidence (`verified.pkl`, `codeev.pkl`, `dataev.pkl`).
4. `map_sites.py`: extends the verified set through call targets and a second pass that allows switch tables
   (`verified_all.pkl`; about 174,000 functions for the 2021 EA build).
5. `hash_pairs.py` (the 2026 builds): pairs the rest by content, wherever the linker put them, and collects where every
   paired function's calls went (`callev.pkl`). A pair whose callers point elsewhere is dropped. About 166,000 to 167,000
   functions.
6. `tools/gen_build_ea.py --build <name>`: every address the source names, with evidence, strongest first (its docstring lists the
   kinds). It stops at any address without evidence or with contradicting evidence. The functions the alignment
   missed or that EA rebuilt are checked by hand and listed in its `HAND` table (`--missing` lists what still needs
   evidence). These tools did that:
   - `nearest.py`: the closest function in the whole build, the runner-up, whether their targets agree, and every
     instruction that differs.
   - `pairchk.py`: the strict check on one pair, with every implied target compared against the map.
   - `shapediff.py` / `eqtargets.py`: where two functions differ, and whether the shared parts' targets agree.
   - `callers.py`: the direct callers of a function in either build.
   - `datacheck.py`: compares the contents of data at two addresses, slot by slot.

`tools/check_build_ea.py` (run by CI) checks that every table covers every address in the source and is sound. An address
added to the source needs `gen_build_ea.py` run again for each of the three builds, on a machine that has their images.

## Things learned the hard way (2026-10-27)

- **Nearest-reference placement is not evidence.** Placing a data address by the shift of the nearest code reference
  put the socket and bind import slots on the wrong slots. EA orders its import slots and its vtables differently.
- **Range bounds aren't addresses.** A few constants in the mod (`0x143000000`, `0x146000000`, `0x1459b0000`) are bounds
  for pointer checks in its logging; they get layout values, not matches.
- **Small vtables run together.** Many component vtables are three entries long, so a vtable is matched by its run of
  entries from the start, and must be the only best match.
- **Import slots are found by value.** The wrappers fill the game's own import table at start, so the dump holds live
  function addresses. System DLLs load at the same address in every process until a reboot, so the generator looks
  them up live only if the machine hasn't rebooted since the dump, and keeps the result in `imports_ea.json`.

And from the December 2026 builds (2026-12-17):

- **Likeness isn't identity.** The function that sends loadouts to EA is one of about 75 copies of a template, alike but
  for their call targets. A search by content finds several; only the callers tell which is which. So the generator now
  stops if any paired function calls a mapped address somewhere else.
- **Whole object files moved**, some by five megabytes, which the size alignment can't follow: it left 33 of the 128
  code addresses in `check_sites.h` unpaired on Steam, though their functions were all there, elsewhere. Hence `hash_pairs.py`.
