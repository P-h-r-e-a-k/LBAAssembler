"""Loops that can spin with no wait in them: back-edges whose loop (the addresses between target and source) holds no
int, no in, and no call to a routine that can reach one."""
import sys, os, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from capstone import x86_const as X
import cfg, translate as T

ex = []
for p in sys.argv[1:]:
    ex += [o for o, s in json.load(open(p))]
cfg.TARGETS |= T.TABLE_TARGETS
r = cfg.analyse(executed=ex)
ins, routines = r[5], set(r[6]) | T.TABLE_TARGETS
funcs = T.build(ins, routines)

def waits_direct(a):
    # time passes only at int 15h, int 16h (a key read, or the idle rule's polls), int 21h (a key read) and a read of
    # 3DAh (in al,dx); int 10h, int 33h and the keyboard's ports take none
    i = ins[a]; m = i.mnem.split()[-1]
    if m == 'int':
        return i.raw.operands[0].imm in (0x15, 0x16, 0x21)
    if m == 'in':
        return i.raw.operands[1].type == X.X86_OP_REG
    return m == 'call' and i.raw.operands[0].type != X.X86_OP_IMM
calls = {e: set() for e in funcs}
direct = {e: False for e in funcs}
for e, f in funcs.items():
    for a in f.body:
        m = ins[a].mnem.split()[-1]
        if waits_direct(a): direct[e] = True
        if m == 'call' and ins[a].raw.operands[0].type == X.X86_OP_IMM:
            calls[e].add(ins[a].raw.operands[0].imm & 0xFFFF)
        if m == 'jmp' and ins[a].raw.operands[0].type == X.X86_OP_IMM:
            t = ins[a].raw.operands[0].imm & 0xFFFF
            if t not in f.body and t in funcs: calls[e].add(t)
may = dict(direct)
changed = True
while changed:
    changed = False
    for e in funcs:
        if not may[e] and any(may.get(c, True) for c in calls[e]):
            may[e] = True; changed = True
exs = set(ex)
for e, f in sorted(funcs.items()):
    for a in sorted(f.body):
        i = ins[a]; m = i.mnem.split()[-1]
        if (m in T.COND or m in ('jmp', 'loop', 'jcxz')) and i.raw.operands[0].type == X.X86_OP_IMM:
            t = i.raw.operands[0].imm & 0xFFFF
            if t <= a and t in f.body:
                body = [b for b in f.body if t <= b <= a]
                w = False
                for b in body:
                    mb = ins[b].mnem.split()[-1]
                    if waits_direct(b): w = True
                    if mb == 'call' and ins[b].raw.operands[0].type == X.X86_OP_IMM and may.get(ins[b].raw.operands[0].imm & 0xFFFF, True): w = True
                if not w:
                    reads = set()
                    for b in body:
                        for op in ins[b].raw.operands:
                            if op.type == X.X86_OP_MEM and not op.mem.base and not op.mem.index:
                                reads.add(op.mem.disp & 0xFFFF)
                    irqv = sorted(x for x in reads if 0x5C25 <= x <= 0x5C40 or x in (0x6C, 0x46C))
                    ints = sorted({'%X' % ins[b].raw.operands[0].imm for b in body if ins[b].mnem == 'int'})
                    if irqv or ints:
                        print('%04X loop %04X-%04X (%d ins) %s exec=%s irqvars=%s ints=%s' % (e, t, a, len(body), m, t in exs, ['%04X' % x for x in irqv], ints))
