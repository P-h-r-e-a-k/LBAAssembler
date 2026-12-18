"""POPCORN.EXE's code segment -> C++ (SOURCES/POPCORN/POPCODE.CPP + POPCODE.H).

Each routine becomes a method of Popcorn::Program working on the registers, flags and memory of POPCPU.H exactly as
its instructions do. Jumps inside a routine are gotos; a jump or a fall into another routine is a tail call; a call
pushes its return address on the program's own stack as the original does, and RET pops it.
"""
import json
import os
import sys

from capstone import x86_const as X

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import cfg

# Indirect call targets: the input modes ([0x5c25]), the tables at DS:5F24, DS:629C and DS:6327, and the objects'
# handlers (the list at DS:6018, called through their first word)
TABLE_TARGETS = {0x16AB, 0x1630, 0x175D,
                 0x288E, 0x2948, 0x2A02, 0x31E3, 0x2A36, 0x2A77, 0x2AB8, 0x2AF9, 0x2B60, 0x2C1C, 0x2D2B, 0x2C90,
                 0x2D6D, 0x2DB2, 0x31F3, 0x2DC6, 0x2DD9, 0x30DC, 0x311E, 0x314D, 0x2D63, 0x31AA, 0x31C2, 0x2E55,
                 0x3C1A, 0x3CF0, 0x3CA7, 0x3C63,
                 0x3234, 0x3626, 0x364D, 0x3658, 0x36AD, 0x36CE, 0x3797, 0x3A75,
                 0x3342, 0x351C, 0x3615, 0x38C4, 0x39B0, 0x3AA4}
MAIN = 0x0113
LONGJMP_SITES = {0x104F, 0x165E, 0x1796}      # jmp 0x1d7 right after mov sp,[0x1405]: back to the main menu
LONGJMP_TARGET = 0x01D7
SPIN_SITES = {0x15C9, 0x16DB}                  # loops that wait on the keyboard interrupt's variables alone: Spin()

COND = {'je': 'zf', 'jne': '!zf', 'jb': 'cf', 'jae': '!cf', 'jbe': '(cf || zf)', 'ja': '(!cf && !zf)',
        'js': 'sf', 'jns': '!sf', 'jo': 'of', 'jno': '!of', 'jl': '(sf != of)', 'jge': '(sf == of)',
        'jle': '(zf || sf != of)', 'jg': '(!zf && sf == of)'}


class Gen:
    def __init__(self, ins, routines, relocs):
        self.ins = ins
        self.routines = routines
        self.relocs = relocs

    # ---- operands ------------------------------------------------------------------------------------------------------
    def reg(self, i, r):
        return i.raw.reg_name(r)

    def imm(self, i, op):
        v = op.imm & (0xFF if op.size == 1 else 0xFFFF)
        io = i.raw.imm_offset
        if io and (i.addr + io) in self.relocs:
            return '(uint16_t)(0x%04X + LOAD_SEG)' % v
        return '0x%X' % v

    def mem(self, i, op):
        m = op.mem
        seg = self.reg(i, m.segment) if m.segment else None
        parts = []
        base = self.reg(i, m.base) if m.base else None
        index = self.reg(i, m.index) if m.index else None
        if base:
            parts.append(base)
        if index:
            parts.append(index)
        disp = m.disp & 0xFFFF
        if disp or not parts:
            parts.append('0x%X' % disp)
        if not seg:
            seg = 'ss' if base == 'bp' else 'ds'
        off = parts[0] if len(parts) == 1 and not parts[0].startswith('0x') else '(uint16_t)(%s)' % ' + '.join(parts)
        if len(parts) == 1 and parts[0].startswith('0x'):
            off = parts[0]
        return seg, off

    def load(self, i, op):
        if op.type == X.X86_OP_REG:
            return self.reg(i, op.reg)
        if op.type == X.X86_OP_IMM:
            return self.imm(i, op)
        seg, off = self.mem(i, op)
        return ('m8(%s, %s)' if op.size == 1 else 'r16(%s, %s)') % (seg, off)

    def store(self, i, op, value):
        if op.type == X.X86_OP_REG:
            r = self.reg(i, op.reg)
            if r == 'sp' or op.size == 2:
                return '%s = (uint16_t)(%s);' % (r, value)
            return '%s = (uint8_t)(%s);' % (r, value)
        seg, off = self.mem(i, op)
        if op.size == 1:
            return 'm8(%s, %s) = (uint8_t)(%s);' % (seg, off, value)
        return 'w16(%s, %s, (uint16_t)(%s));' % (seg, off, value)

    # ---- one instruction -------------------------------------------------------------------------------------------
    def emit(self, a, f):
        """C++ statements for the instruction at a, inside routine f (its body set); returns (code, falls_through)"""
        i = self.ins[a]
        m = i.mnem.split()[-1]         # (capstone spells a string instruction's prefix into its mnemonic: 'rep movsb')
        ops = i.raw.operands
        nxt = a + i.size
        size = ops[0].size if ops else 0
        w = '16' if size == 2 else '8'
        pfx = i.raw.prefix[0]

        def jump_to(t):
            if t in f.body and not (t == f.entry and f.entry == MAIN and False):
                f.labels.add(t)
                return 'goto L_%04X;' % t
            if t in self.routines:
                return '{ f_%04X(); return; }' % t
            raise ValueError('jump out of routine %04X to %04X at %04X' % (f.entry, t, a))

        if m == 'mov':
            return self.store(i, ops[0], self.load(i, ops[1])), True
        if m in ('add', 'adc', 'sub', 'sbb', 'and', 'or', 'xor', 'cmp', 'test'):
            d, s = ops
            dv, sv = self.load(i, d), self.load(i, s)
            if m in ('and', 'or', 'xor', 'test'):
                c = {'and': '&', 'or': '|', 'xor': '^', 'test': '&'}[m]
                expr = 'logic%s((uint%s_t)(%s %s %s))' % (w, w, dv, c, sv)
            else:
                fn = {'add': 'add', 'adc': 'adc', 'sub': 'sub', 'sbb': 'sbb', 'cmp': 'sub'}[m]
                expr = '%s%s(%s, (uint%s_t)(%s))' % (fn, w, dv, w, sv)
            if m in ('cmp', 'test'):
                return expr + ';', True
            return self.store(i, d, expr), True
        if m in ('inc', 'dec', 'neg'):
            return self.store(i, ops[0], '%s%s(%s)' % (m, w, self.load(i, ops[0]))), True
        if m == 'not':
            return self.store(i, ops[0], '~%s' % self.load(i, ops[0])), True
        if m in ('shl', 'sal', 'shr', 'rcl', 'rcr', 'ror'):
            d = ops[0]
            if len(ops) == 1 or (ops[1].type == X.X86_OP_IMM and ops[1].size == 0):
                n = '1'
            else:
                n = self.load(i, ops[1])
            fn = {'sal': 'shl'}.get(m, m)
            return self.store(i, d, '%s%s(%s, %s)' % (fn, w, self.load(i, d), n)), True
        if m in ('mul', 'imul', 'div', 'idiv'):
            if len(ops) != 1:
                raise ValueError('%s form at %04X' % (m, a))
            return '%s%s(%s);' % (m, w, self.load(i, ops[0])), True
        if m == 'xchg':
            x, y = ops
            if x.type != X.X86_OP_REG or y.type != X.X86_OP_REG:
                raise ValueError('xchg form at %04X' % a)
            t = 'uint16_t' if x.size == 2 else 'uint8_t'
            return '{ const %s t_ = %s; %s = %s; %s = t_; }' % (t, self.reg(i, x.reg), self.reg(i, x.reg),
                                                               self.reg(i, y.reg), self.reg(i, y.reg)), True
        if m == 'push':
            return 'push16(%s);' % self.load(i, ops[0]), True
        if m == 'pop':
            return self.store(i, ops[0], 'pop16()'), True
        if m == 'pushf':
            return 'push16(flagsWord());', True
        if m == 'popf':
            return 'setFlagsWord(pop16());', True
        if m in ('clc', 'stc', 'cmc', 'cli', 'sti', 'cld', 'std'):
            return {'clc': 'cf = false;', 'stc': 'cf = true;', 'cmc': 'cf = !cf;', 'cli': 'ifl = false;',
                    'sti': 'ifl = true;', 'cld': 'df = false;', 'std': 'df = true;'}[m], True
        if m == 'in':
            d, p = ops
            port = self.load(i, p)
            if d.size != 1:
                raise ValueError('in word at %04X' % a)
            return 'al = In8(%s, 0x%04X);' % (port, a), True
        if m == 'out':
            p, s = ops
            if s.size != 1:
                raise ValueError('out word at %04X' % a)
            return 'Out8(%s, al, 0x%04X);' % (self.load(i, p), a), True
        if m == 'int':
            return 'Int(0x%X, 0x%04X);' % (ops[0].imm, nxt), True
        if m in ('movsb', 'movsw', 'stosb', 'stosw', 'lodsb', 'lodsw', 'scasb', 'cmpsb'):
            return self.string(i, m, pfx), True
        if m == 'ret':
            if ops:
                raise ValueError('ret n at %04X' % a)
            return 'pop16(); return;', False
        if m == 'iret':
            return 'pop16(); pop16(); setFlagsWord(pop16()); return;', False
        if m == 'call':
            op = ops[0]
            if op.type == X.X86_OP_IMM:
                t = op.imm & 0xFFFF
                return 'CALL(f_%04X, 0x%04X, 0x%04X);' % (t, nxt, a), True
            seg, off = self.mem(i, op)
            return 'CALLI(r16(%s, %s), 0x%04X, 0x%04X);' % (seg, off, nxt, a), True
        if m == 'jmp':
            if a in LONGJMP_SITES:
                return 'throw LongJump();', False
            op = ops[0]
            if op.type != X.X86_OP_IMM:
                raise ValueError('indirect jmp at %04X' % a)
            return jump_to(op.imm & 0xFFFF), False
        if m in COND:
            return 'if (%s) %s' % (COND[m], jump_to(ops[0].imm & 0xFFFF)), True
        if m == 'loop':
            return 'if (--cx != 0) %s' % jump_to(ops[0].imm & 0xFFFF), True
        if m == 'jcxz':
            return 'if (cx == 0) %s' % jump_to(ops[0].imm & 0xFFFF), True
        if m == 'nop':
            return ';', True
        raise ValueError('no translation for %s %s at %04X' % (m, i.ops, a))

    def string(self, i, m, pfx):
        ops = i.raw.operands
        seg = 'ds'
        for op in ops:
            if op.type == X.X86_OP_MEM and op.mem.segment and self.reg(i, op.mem.segment) != 'es':
                seg = self.reg(i, op.mem.segment)
        if m == 'movsb':
            one = 'm8(es, di) = m8(%s, si); si = (uint16_t)(si + step()); di = (uint16_t)(di + step());' % seg
        elif m == 'movsw':
            one = 'w16(es, di, r16(%s, si)); si = (uint16_t)(si + 2 * step()); di = (uint16_t)(di + 2 * step());' % seg
        elif m == 'stosb':
            one = 'm8(es, di) = al; di = (uint16_t)(di + step());'
        elif m == 'stosw':
            one = 'w16(es, di, ax); di = (uint16_t)(di + 2 * step());'
        elif m == 'lodsb':
            one = 'al = m8(%s, si); si = (uint16_t)(si + step());' % seg
        elif m == 'lodsw':
            one = 'ax = r16(%s, si); si = (uint16_t)(si + 2 * step());' % seg
        elif m == 'scasb':
            one = 'sub8(al, m8(es, di)); di = (uint16_t)(di + step());'
        elif m == 'cmpsb':
            one = 'sub8(m8(%s, si), m8(es, di)); si = (uint16_t)(si + step()); di = (uint16_t)(di + step());' % seg
        else:
            raise ValueError(m)
        if pfx == 0xF3:            # rep / repe
            if m in ('scasb', 'cmpsb'):
                return 'while (cx) { cx--; %s if (!zf) break; }' % one
            return 'while (cx) { %s cx--; }' % one
        if pfx == 0xF2:            # repne
            return 'while (cx) { cx--; %s if (zf) break; }' % one
        return one


class Func:
    def __init__(self, entry):
        self.entry = entry
        self.body = set()
        self.labels = set()


def successors(i):
    m = i.mnem
    nxt = i.addr + i.size
    out = []
    if m in ('ret', 'iret'):
        return out
    if m == 'jmp':
        if i.addr in LONGJMP_SITES:
            return out
        op = i.raw.operands[0]
        return [op.imm & 0xFFFF] if op.type == X.X86_OP_IMM else []
    if m in COND or m in ('loop', 'jcxz'):
        out.append(i.raw.operands[0].imm & 0xFFFF)
    out.append(nxt)
    return out


def build(ins, routines):
    funcs = {}
    for e in sorted(routines):
        f = Func(e)
        work = [e]
        while work:
            a = work.pop()
            if a in f.body or (a != e and a in routines):
                continue
            if a not in ins:
                raise ValueError('routine %04X reaches %04X, not disassembled' % (e, a))
            f.body.add(a)
            work.extend(successors(ins[a]))
        funcs[e] = f
    return funcs


HEADER = '''/* Popcorn (c) 1988 Christophe Lacaze & Frederick Raynal (LACRAL software), 1997 version -- native port for LBRA.
 * GENERATED by tools/PopcornPort/translate.py from POPCORN.EXE (145,606 bytes): do not edit, regenerate.
 * Each method is one routine of the original, named by its offset in the code segment; the comments are its
 * instructions. */
'''


def main(out_dir, blocks):
    executed = []
    for p in blocks:
        executed += [o for o, s in json.load(open(p))]
    cfg.TARGETS |= TABLE_TARGETS
    image, code, code_relocs, other, entry, ins, routines, calls, jumps_in, indirect = cfg.analyse(executed=executed)
    routines = set(routines) | TABLE_TARGETS
    funcs = build(ins, routines)
    g = Gen(ins, routines, code_relocs)
    bodies = {}
    for e, f in sorted(funcs.items()):
        lines = []
        order = sorted(f.body)
        order = [a for a in order if a >= e] + [a for a in order if a < e]   # (from its entry: some jump back before it)
        for k, a in enumerate(order):
            code_txt, falls = g.emit(a, f)
            if a in SPIN_SITES:
                code_txt = 'Spin(0x%04X); %s' % (a, code_txt)
            lines.append((a, code_txt, '%04X %s %s' % (a, ins[a].mnem, ins[a].ops)))
            if falls:
                ft = a + ins[a].size
                nxt_emitted = order[k + 1] if k + 1 < len(order) else None
                if ft != nxt_emitted:
                    if ft in f.body:
                        f.labels.add(ft)
                        lines.append((None, 'goto L_%04X;' % ft, 'falls into %04X' % ft))
                    elif ft in routines:
                        lines.append((None, 'f_%04X(); return;' % ft, 'falls into routine %04X' % ft))
                    else:
                        raise ValueError('fall out of %04X at %04X' % (e, a))
        bodies[e] = (f, lines)

    cpp = [HEADER, '#include "POPCODE.H"\n', 'namespace Popcorn {\n']
    for e, (f, lines) in sorted(bodies.items()):
        cpp.append('void Program::f_%04X() {' % e)
        main_ = e == MAIN
        ind = '    '
        if main_:
            cpp.append('    bool resume = false;')
            cpp.append('    for (;;) {')
            cpp.append('        try {')
            cpp.append('            if (resume) goto L_%04X;' % LONGJMP_TARGET)
            f.labels.add(LONGJMP_TARGET)
            ind = '            '
        for a, code_txt, comment in lines:
            if a is not None and a in f.labels:
                cpp.append('L_%04X:' % a)
            cpp.append('%s%-90s // %s' % (ind, code_txt, comment))
        if main_:
            cpp.append('            return;')
            cpp.append('        } catch (const LongJump &) { resume = true; }')
            cpp.append('    }')
        cpp.append('}\n')
    # dispatch for the indirect calls: any routine (the objects' handlers include ones also called directly)
    cpp.append('void Program::Dispatch(uint16_t target, uint16_t at) {')
    cpp.append('    switch (target) {')
    for e in sorted(funcs):
        cpp.append('    case 0x%04X: f_%04X(); return;' % (e, e))
    cpp.append('    default: BadTarget(target, at); return;')
    cpp.append('    }')
    cpp.append('}\n')
    cpp.append('}')
    # labels that were declared but never used would warn: they are only added on use
    with open(os.path.join(out_dir, 'POPCODE.CPP'), 'w', newline='\n') as fh:
        fh.write('\n'.join(cpp) + '\n')

    h = [HEADER, '#ifndef POPCODE_H', '#define POPCODE_H', '', '#include "POPMACHINE.H"', '', 'namespace Popcorn {', '',
         'struct Program : Machine {']
    for e in sorted(funcs):
        h.append('    void f_%04X();' % e)
    h.append('    void Dispatch(uint16_t target, uint16_t at);')
    h.append('    void Main() override { f_%04X(); }' % MAIN)
    h.append('    void KeyboardIrq() override { f_03E7(); }')
    h.append('};')
    h.append('')
    h.append('}')
    h.append('')
    h.append('#endif')
    with open(os.path.join(out_dir, 'POPCODE.H'), 'w', newline='\n') as fh:
        fh.write('\n'.join(h) + '\n')
    n = sum(len(l) for f, l in bodies.values())
    print('routines', len(funcs), 'lines', n, 'instructions', len(ins))


if __name__ == '__main__':
    main(sys.argv[1], sys.argv[2:])
