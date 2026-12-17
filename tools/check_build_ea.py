"""Check that every build's address table covers every game address the mod's source names (no game files needed; CI
runs it), and that the tables are sound: in the order the lookup needs, no two addresses sharing a place, every place
inside the build's image, each with its evidence, and expected bytes only at addresses the table has and as long as the
hook there steals.

An address added to the source without regenerating the tables would give 0 in those builds. This lists any, and fails.
Regenerate with tools/gen_build_ea.py --build ea | steam2026 | ea2026 (needs the builds' images, see tools/ea_map).

Usage: python tools/check_build_ea.py
"""
import os
import re
import sys

PROJECT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SOURCES = [os.path.join(PROJECT, "mod", "sws_probe.cpp"), os.path.join(PROJECT, "mod", "config_types.h")]
ADDR = re.compile(r"\b0x(14[0-9a-fA-F]{7})(?:ull|ULL)?\b")


def code_only(text):
    """The source without comments and string literals (addresses there are notes, not uses)."""
    out = re.sub(r'"(?:\\.|[^"\\\n])*"', '""', text)
    out = re.sub(r"/\*.*?\*/", " ", out, flags=re.S)
    return re.sub(r"//[^\n]*", "", out)


def main():
    used = set()
    for f in SOURCES:
        used |= {int(m.group(1), 16) for m in ADDR.finditer(code_only(open(f, encoding="utf-8").read()))}
    probe = open(SOURCES[0], encoding="utf-8").read()
    steal = {int(a, 16): int(n) for a, n in re.findall(r'\{"[^"]*", 0x([0-9a-f]+), (\d+),', probe)}
    bad = 0
    for name in ("build_ea.h", "build_steam2026.h", "build_ea2026.h"):
        text = open(os.path.join(PROJECT, "mod", name), encoding="utf-8").read()
        rows = [(int(a, 16), int(b, 16), how) for a, b, how in
                re.findall(r"\{ 0x([0-9a-f]+)ull, 0x([0-9a-f]+)ull \},\s*// (\w+)", text)]
        have = [r[0] for r in rows]
        size = int(re.search(r"SizeOfImage = 0x([0-9a-f]+)", text).group(1), 16)
        faults = ["missing: 0x%x" % a for a in sorted(used - set(have))]
        if text.count("ull, 0x") != len(rows): faults.append("%d rows, but only %d with their evidence" % (text.count("ull, 0x"), len(rows)))
        if have != sorted(set(have)): faults.append("not sorted, or an address twice")
        places = {}
        for a, b, how in rows:
            if not 0x140000000 <= b <= 0x140000000 + size: faults.append("0x%x: 0x%x is outside the image" % (a, b))
            if how != "range" and b in places: faults.append("0x%x and 0x%x both at 0x%x" % (places[b], a, b))
            places[b] = a
        for a, n, body in re.findall(r"\{ 0x([0-9a-f]+)ull, (\d+), \{([^}]*)\} \}", text):
            if int(a, 16) not in have or len(body.split(",")) != int(n): faults.append("expected bytes at 0x%s are wrong" % a)
            if int(n) < steal.get(int(a, 16), 0): faults.append("expected bytes at 0x%s are shorter than its hook steals" % a)
        for f in faults: print("%s: %s" % (name, f))
        print("%s: %d addresses in the source, %d in the table, %d fault(s)" % (name, len(used), len(have), len(faults)))
        bad += len(faults)
    return 1 if bad else 0


if __name__ == "__main__":
    sys.exit(main())
