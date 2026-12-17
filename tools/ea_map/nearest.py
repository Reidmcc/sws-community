# For addresses the map has no pair for: the closest function in the whole target build, by its instructions with their
# relocatable parts masked, how close the runner-up is, whether the targets the two share agree with the map, where the
# address lands, and every instruction that differs. For the HAND table in gen_build_ea.py.
# Usage (SWS_BUILD names the target build): nearest.py <2020 Steam address, hex> ...
import bisect, collections, difflib, os, re, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from imgs import *
import capstone
cs = capstone.Cs(capstone.CS_ARCH_X86, capstone.CS_MODE_64)
S, D = Steam(), Dump()
fs, fe = load("funcs_steam.pkl"), load("funcs_ea.pkl")
ok = load("verified_all.pkl"); used = set(ok.values()); dataev = load("dataev.pkl")
fst = [f[0] for f in fs]
RIP = re.compile(r"rip ([+-]) (0x[0-9a-f]+)")


def dis(img, b, e):
    """[(normalized text, target rva or None, kind)]"""
    out = []
    for i in cs.disasm(img.read(b, e - b), b):
        m = RIP.search(i.op_str)
        if m: out.append((i.mnemonic + " " + RIP.sub("rip+D", i.op_str), i.address + i.size + int(m.group(2), 16) * (1 if m.group(1) == "+" else -1), "d", i.address))
        elif (i.mnemonic == "call" or i.mnemonic.startswith("j")) and i.op_str.startswith("0x"):
            t = int(i.op_str, 16); out.append((i.mnemonic + (" in" if b <= t < e else " T"), None if b <= t < e else t, "c", i.address))
        else: out.append((i.mnemonic + " " + i.op_str, None, "", i.address))
    return out


def grams(x):
    t = [a[0] for a in x]
    return collections.Counter(zip(t, t[1:], t[2:]))


def func_of(r):
    i = bisect.bisect_right(fst, r) - 1
    return fs[i] if i >= 0 and fs[i][0] <= r < fs[i][1] else None


def target_map(t, k):
    if k == "c": return ok.get(t)
    f = func_of(t)
    if f and f[0] in ok: return ok[f[0]] + t - f[0]
    c = dataev.get(t)
    return c.most_common(1)[0][0] if c else None


todo = [int(x, 16) for x in sys.argv[1:]]
bysize = sorted((e - b, b, e) for b, e in fe if b not in used)
cache = {}
for a in todo:
    f = func_of(a - BASE)
    if not f: print("%x: no unwind entry (leaf)" % a); continue
    x = dis(S, *f); gx = grams(x); size = f[1] - f[0]
    lo, hi = int(size * 0.80) - 8, int(size * 1.25) + 8
    best = []
    for sz, b, e in bysize[bisect.bisect_left(bysize, (lo,)):bisect.bisect_right(bysize, (hi,))]:
        if b not in cache:
            y = dis(D, b, e); cache[b] = (y, grams(y))
        y, gy = cache[b]
        inter = sum((gx & gy).values()); tot = max(1, max(sum(gx.values()), sum(gy.values())))
        best.append((inter / tot, b, e))
    best.sort(reverse=True)
    if not best: print("%x: no candidates" % a); continue
    sc, b, e = best[0]; y = cache[b][0]
    sm = difflib.SequenceMatcher(None, [i[0] for i in x], [i[0] for i in y], autojunk=False)
    agree = dis_ = unk = 0; new_a = None
    for op, i1, i2, j1, j2 in sm.get_opcodes():
        if op != "equal": continue
        for i, j in zip(range(i1, i2), range(j1, j2)):
            if x[i][3] == a - BASE: new_a = y[j][3]
            if x[i][1] is not None and y[j][1] is not None:
                m = target_map(x[i][1], x[i][2])
                if m is None: unk += 1
                elif m == y[j][1]: agree += 1
                else: dis_ += 1
    print("%x: fn %x (%d bytes) -> %x (%d bytes) alike %.0f%% (next best %.0f%%), targets agree %d disagree %d unknown %d, address -> %s%s" % (
        a, f[0] + BASE, size, b + BASE, e - b, 100 * sm.ratio(), 100 * (best[1][0] if len(best) > 1 else 0), agree, dis_, unk,
        hex(new_a + BASE) if new_a else "-", "" if a - BASE != f[0] or new_a == b else "  (ENTRY MOVED?)"))
    for op, i1, i2, j1, j2 in sm.get_opcodes():
        if op != "equal": print("      old %s | new %s" % ([i[0] for i in x[i1:i2]][:8], [i[0] for i in y[j1:j2]][:8]))
