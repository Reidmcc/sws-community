# A third pass over the function pairs, by content alone: each function of both builds is hashed with its relocatable
# parts masked (RIP-relative operands, branch targets outside the function, image-relative table addresses), and a hash
# that occurs once in each build is a pair, wherever the linker put it. The December 2026 builds moved whole object files
# by megabytes, which the size alignment (align.py) can't follow. Then every newly paired function's references are
# collected as evidence for the data map, as verify.py does, and every pair's direct calls as evidence of where each
# function went (callev.pkl): many functions are copies of one template, alike but for their targets, and only their
# callers tell them apart. Extends verified_all.pkl and dataev.pkl; run after map_sites.py.
import collections, hashlib, os, pickle, re, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from imgs import *
import capstone
os.chdir(RESULTS)

cs = capstone.Cs(capstone.CS_ARCH_X86, capstone.CS_MODE_64)
RIP = re.compile(r'rip ([+-]) (0x[0-9a-f]+)')
BIG = re.compile(r'[+-] 0x[0-9a-f]{6,8}\]')


def read_fn(img, b, e):
    """(hash, [(kind, target rva)]): kind 'T' a direct branch target, 'R' a RIP-relative one."""
    h = hashlib.blake2b(digest_size=16); out = []
    for a, sz, mn, op in cs.disasm_lite(img.read(b, e - b), b):
        m = RIP.search(op) if 'rip' in op else None
        if m:
            out.append(('R', a + sz + int(m.group(2), 16) * (1 if m.group(1) == '+' else -1))); op = RIP.sub('R', op)
        elif op.startswith('0x') and (mn == 'call' or mn[0] == 'j'):
            t = int(op, 16)
            if b <= t < e: op = 'in%x' % (t - b)
            else: out.append(('T', t)); op = 'T'
        elif '0x' in op: op = BIG.sub('X]', op)
        h.update((mn + op + ';').encode())
    h.update(b'%d' % (e - b))     # the length too: the disassembler stops at a switch table's first undecodable byte
    return h.digest(), out


S, D = Steam(), Dump()
fs, fe = load('funcs_steam.pkl'), load('funcs_ea.pkl')
a = [read_fn(S, *f) for f in fs]; b = [read_fn(D, *f) for f in fe]
ca, cb = collections.Counter(x[0] for x in a), collections.Counter(x[0] for x in b)
where = {x[0]: i for i, x in enumerate(b) if cb[x[0]] == 1}
ok, dataev = load('verified_all.pkl'), load('dataev.pkl')
strict = set(load('verified.pkl'))          # their references are in dataev.pkl already
at_s, at_e = {f[0]: i for i, f in enumerate(fs)}, {f[0]: i for i, f in enumerate(fe)}
before, clash = len(ok), 0
for i, f in enumerate(fs):
    h = a[i][0]
    if ca[h] != 1 or h not in where: continue
    e = fe[where[h]][0]
    if ok.setdefault(f[0], e) != e: clash += 1
agree = disagree = 0
callev = collections.defaultdict(collections.Counter)
for s, e in ok.items():
    if s not in at_s or e not in at_e: continue
    x, y = a[at_s[s]][1], b[at_e[e]][1]
    if [k for k, _ in x] != [k for k, _ in y]: continue
    for (k, t), (_, u) in zip(x, y):
        if k == 'T': callev[t][u] += 1
        if s in strict: continue
        if k == 'R': dataev.setdefault(t, collections.Counter())[u] += 1
        elif t in ok:
            if ok[t] == u: agree += 1
            else: disagree += 1
# A pair whose callers disagree about where it went is no evidence: copies of one template can be told apart by nothing
# else. Drop it, so the generator has to find the address another way or stop.
dropped = [s for s, e in ok.items() if s in callev and set(callev[s]) != {e}]
for s in dropped: del ok[s]
print('pairs dropped because their callers point elsewhere: %d' % len(dropped))
print('functions: %d in the Steam build, %d here; same content in both: %d' % (len(fs), len(fe), sum((ca & cb).values())))
print('paired: %d -> %d; content pairs that contradict the earlier passes: %d' % (before, len(ok), clash))
print('branch targets of the added pairs: agree %d, disagree %d' % (agree, disagree))
if clash: sys.exit('contradictions: nothing written')
pickle.dump(ok, open('verified_all.pkl', 'wb')); pickle.dump(dataev, open('dataev.pkl', 'wb'))
pickle.dump(dict(callev), open('callev.pkl', 'wb'))
