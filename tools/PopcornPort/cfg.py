"""POPCORN.EXE code segment: recursive disassembly into routines and basic blocks (capstone, 16-bit).

Seeds: the entry point, the keyboard handler, the indirect call targets known (TARGETS) and, optionally, the blocks
the reference runner saw executed. Writes analysis.json: instructions, routines, blocks, data gaps.
"""
import json
import os
import struct
import sys

import capstone
from capstone import x86_const as X

EXE = os.environ.get('POPCORN_EXE', 'POPCORN.EXE')   # the CD's UNSUPP\POPCORN\POPCORN.EXE (145,606 bytes)
CODE_SEG = 0x1DAA

# Indirect call targets ([0x5c25]/[0x5c27] input modes, and the call [bx] tables) -- filled in as they are found
TARGETS = {0x16AB, 0x1630, 0x175D}


def load():
    exe = open(EXE, 'rb').read()
    cblp, cp, crlc, hdr, mn, mx, ss, sp, csum, ip, cs, lfarlc = struct.unpack_from('<12H', exe, 2)
    size = (cp - 1) * 512 + (cblp or 512)
    image = exe[hdr * 16:size]
    relocs = [struct.unpack_from('<HH', exe, lfarlc + 4 * i) for i in range(crlc)]
    code = image[CODE_SEG * 16:]
    code_relocs = {off for off, seg in relocs if seg == CODE_SEG}
    other = [(off, seg) for off, seg in relocs if seg != CODE_SEG]
    return image, code, code_relocs, other, ip


class Ins:
    __slots__ = ('addr', 'size', 'mnem', 'ops', 'bytes', 'raw')

    def __init__(self, i):
        self.addr = i.address
        self.size = i.size
        self.mnem = i.mnemonic
        self.ops = i.op_str
        self.bytes = bytes(i.bytes)
        self.raw = i


def disasm_at(md, code, addr):
    for i in md.disasm(code[addr:addr + 16], addr, 1):
        return Ins(i)
    return None


COND_JUMPS = {'je', 'jne', 'jb', 'jae', 'jbe', 'ja', 'js', 'jns', 'jo', 'jno', 'jp', 'jnp', 'jl', 'jge', 'jle', 'jg',
              'loop', 'loope', 'loopne', 'jcxz'}


def imm_target(ins):
    op = ins.raw.operands[0]
    if op.type == X.X86_OP_IMM:
        return op.imm & 0xFFFF
    return None


def analyse(extra_seeds=(), executed=()):
    image, code, code_relocs, other, entry = load()
    md = capstone.Cs(capstone.CS_ARCH_X86, capstone.CS_MODE_16)
    md.detail = True
    ins = {}
    calls = {}             # routine entry -> callers
    jumps_in = {}          # jump targets
    indirect = []          # (addr, text)
    work = [entry, 0x3E7] + list(TARGETS) + list(extra_seeds) + list(executed)
    routines = {entry, 0x3E7} | set(TARGETS) | set(extra_seeds)
    seen = set()
    while work:
        a = work.pop()
        while a not in seen and a < len(code):
            i = disasm_at(md, code, a)
            if i is None:
                break
            seen.add(a)
            ins[a] = i
            m = i.mnem
            nxt = a + i.size
            if m == 'call':
                t = imm_target(i)
                if t is None:
                    indirect.append((a, '%s %s' % (m, i.ops)))
                else:
                    routines.add(t)
                    calls.setdefault(t, set()).add(a)
                    work.append(t)
                a = nxt
            elif m in ('jmp',):
                t = imm_target(i)
                if t is None:
                    indirect.append((a, '%s %s' % (m, i.ops)))
                else:
                    jumps_in.setdefault(t, set()).add(a)
                    work.append(t)
                break
            elif m in COND_JUMPS:
                t = imm_target(i)
                jumps_in.setdefault(t, set()).add(a)
                work.append(t)
                a = nxt
            elif m in ('ret', 'iret', 'retf', 'hlt'):
                break
            elif m == 'int' and i.raw.operands[0].imm == 0x21:
                a = nxt      # (int 21h 4Ch never returns, but the next bytes are reached otherwise or not at all)
            else:
                a = nxt
    return image, code, code_relocs, other, entry, ins, routines, calls, jumps_in, indirect


if __name__ == '__main__':
    executed = []
    for p in sys.argv[1:]:
        for off, size in json.load(open(p)):
            executed.append(off)
    image, code, code_relocs, other, entry, ins, routines, calls, jumps_in, indirect = analyse(executed=executed)
    covered = set()
    for a, i in ins.items():
        covered.update(range(a, a + i.size))
    print('instructions', len(ins), 'code bytes', len(covered), 'routines', len(routines))
    print('indirect:', indirect)
    # gaps: bytes not in any instruction, below the last instruction
    last = max(ins)
    gaps = []
    a = 0
    while a <= last:
        if a not in covered:
            b = a
            while b <= last and b not in covered:
                b += 1
            gaps.append((a, b - a))
            a = b
        else:
            a += 1
    print('gaps:', ['%04X+%d' % g for g in gaps])
    # overlapping instructions (the same byte decoded at two starts)
    starts = sorted(ins)
    overl = [(x, y) for x, y in zip(starts, starts[1:]) if x + ins[x].size > y]
    print('overlaps:', ['%04X/%04X' % o for o in overl][:20])
    print('code relocs in code:', sorted('%04X' % r for r in code_relocs))
