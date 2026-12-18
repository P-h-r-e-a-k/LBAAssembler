"""Reference runner for POPCORN.EXE (Raynal & Lacaze, 1988/1997): runs the original program under a CPU emulator,
for TESTING the native port only -- nothing here ships.

Time model (shared with the port): the CPU takes no time; time moves only at the program's waits:
  - int 15h AH=86h: CX:DX microseconds
  - polling port 3DA: a second read from the same instruction with no time passed in between jumps to the next edge
    of the vertical-retrace bit (bit 3)
  - int 16h AH=0 with no key: to the next scripted key
  - 100,000 int 16h AH=1 polls with no time passed: 1 ms
  - 1,000 passes through a loop that waits on the keyboard interrupt's variables alone (SPIN_SITES) with no time
    passed: 1 ms
The BIOS tick count (0040:006C) follows that time (65536 / 1193182 s a tick).

Input script lines:  <time_ms> key <scancode-hex> down|up [ascii-hex]   |   <time_ms> mouse <x> <y> <buttons>
Events reach the program at the first wait at or after their time.
"""
import hashlib
import zlib
import json
import struct
import sys
import os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

from unicorn import Uc, UcError, UC_ARCH_X86, UC_MODE_16, UC_HOOK_INTR, UC_HOOK_INSN, UC_HOOK_BLOCK, UC_HOOK_CODE
from unicorn.x86_const import *

PIT_HZ = 1193182                           # the BIOS tick: 65536 PIT counts

PSP_SEG = 0x0800
SPIN_SITES = (0x15C9, 0x16DB)              # the key definition's wait for a key; the boss screen's, in a game
SPIN_LIMIT = 1000
LOAD_SEG = PSP_SEG + 0x10


class Retrace:
    """Vertical retrace timing in whole nanoseconds: the period and how long bit 3 of 3DA stays set"""

    def __init__(self, period_ns, vs_ns):
        self.period = int(period_ns)
        self.vs = int(vs_ns)

    def state(self, t):
        return (t % self.period) < self.vs

    def next_edge(self, t):
        start = t - t % self.period
        if t - start < self.vs:
            return start + self.vs            # retrace ends
        return start + self.period            # next retrace starts


class Dos:
    def __init__(self, exe_path, sandbox, script=(), period_ns=14268184, vs_ns=63555, mouse=True, trace=None, frames_dir=None,
                 frame_every=1, cover=False):
        self.sandbox = sandbox
        self.blocks = {}
        os.makedirs(sandbox, exist_ok=True)
        hsc = os.path.join(sandbox, 'POPCORN.HSC')
        if not os.path.exists(hsc):
            src = os.path.join(os.path.dirname(exe_path), 'POPCORN.HSC')
            if os.path.exists(src):
                open(hsc, 'wb').write(open(src, 'rb').read())
        self.t = 0                              # nanoseconds
        self.retrace = Retrace(period_ns, vs_ns)
        self.script = sorted(script, key=lambda e: e[0])
        self.script_at = 0
        self.mouse_present = mouse
        self.mouse = [0, 0, 0]
        self.mouse_range = [0, 639, 0, 199]
        self.keyq = []                         # BIOS buffer: (scan<<8)|ascii
        self.irq_pending = []                  # scancodes for int 9
        self.irq_now = False
        self.port60 = 0
        self.port61 = 0
        self.ports = {}
        self.pit = {'mode': None, 'latch': [], 'count': 0}
        self.speaker = []                      # (t, port, value)
        self.events = []                       # wait log
        self.files = {}
        self.next_handle = 5
        self.exit_code = None
        self.last_poll = None                  # (pc, t) of the last 3DA read
        self.idle_polls = 0
        self.spin_count = 0
        self.spin_resume = None
        self.stop_reason = None
        self.trace = trace
        self.frames_dir = frames_dir
        self.frame_every = frame_every
        self.frame_no = 0
        self.vs_count = 0
        self.palette_reg = 0x30
        self.mode_reg = 0
        self.video_mode = 3
        self.unknown = []

        mu = Uc(UC_ARCH_X86, UC_MODE_16)
        self.mu = mu
        mu.mem_map(0, 0x110000)
        exe = open(exe_path, 'rb').read()
        cblp, cp, crlc, hdr, mn, mx, ss, sp, csum, ip, cs, lfarlc = struct.unpack_from('<12H', exe, 2)
        size = (cp - 1) * 512 + (cblp or 512)
        image = bytearray(exe[hdr * 16:size])
        for i in range(crlc):
            off, seg = struct.unpack_from('<HH', exe, lfarlc + 4 * i)
            a = seg * 16 + off
            v = struct.unpack_from('<H', image, a)[0]
            struct.pack_into('<H', image, a, (v + LOAD_SEG) & 0xFFFF)
        self.image_len = len(image)
        mu.mem_write(LOAD_SEG * 16, bytes(image))
        # PSP: int 20h at 0, top of memory at 2, empty command tail
        psp = bytearray(256)
        psp[0:2] = b'\xCD\x20'
        struct.pack_into('<H', psp, 2, 0xA000)
        struct.pack_into('<H', psp, 0x2C, 0x0700)
        psp[0x80] = 0
        psp[0x81] = 0x0D
        mu.mem_write(PSP_SEG * 16, bytes(psp))
        mu.mem_write(0x7000, b'PATH=C:\\\x00\x00\x01\x00C:\\POPCORN.EXE\x00')
        # BIOS data area: colour 80x25, CGA CRTC at 3D4
        bda = bytearray(256)
        struct.pack_into('<H', bda, 0x10, 0x0021 | 0x20)  # equipment: 80x25 colour
        bda[0x49] = 3
        struct.pack_into('<H', bda, 0x4A, 80)
        struct.pack_into('<H', bda, 0x63, 0x3D4)
        mu.mem_write(0x400, bytes(bda))
        # IVT: every vector to a dummy IRET in the BIOS area (F000:FF53)
        mu.mem_write(0xFFF53, b'\xCF')
        for v in range(256):
            mu.mem_write(v * 4, struct.pack('<HH', 0xFF53, 0xF000))
        mu.mem_write(0x68 * 4, struct.pack('<HH', 0, 0))   # INT 68h unset, as plain DOS leaves it

        mu.reg_write(UC_X86_REG_CS, cs + LOAD_SEG)
        mu.reg_write(UC_X86_REG_IP, ip)
        mu.reg_write(UC_X86_REG_SS, ss + LOAD_SEG)
        mu.reg_write(UC_X86_REG_SP, sp)
        mu.reg_write(UC_X86_REG_DS, PSP_SEG)
        mu.reg_write(UC_X86_REG_ES, PSP_SEG)
        mu.reg_write(UC_X86_REG_EFLAGS, 0x0202)
        self.code_seg = cs + LOAD_SEG
        if cover:
            base = self.code_seg * 16
            mu.hook_add(UC_HOOK_BLOCK, self.on_block, None, base, base + 0x10000)
        for site in SPIN_SITES:
            a = self.code_seg * 16 + site
            mu.hook_add(UC_HOOK_CODE, self.on_spin, site, a, a)
        mu.hook_add(UC_HOOK_INTR, self.on_int)
        mu.hook_add(UC_HOOK_INSN, self.on_in, None, 1, 0, UC_X86_INS_IN)
        mu.hook_add(UC_HOOK_INSN, self.on_out, None, 1, 0, UC_X86_INS_OUT)
        self.set_ticks()

    def on_block(self, mu, addr, size, user):
        off = addr - self.code_seg * 16
        if size > self.blocks.get(off, 0):
            self.blocks[off] = size

    # ---- helpers ------------------------------------------------------------------------------------
    def r(self, reg):
        return self.mu.reg_read(reg)

    def w(self, reg, v):
        self.mu.reg_write(reg, v)

    def pc(self):
        return (self.r(UC_X86_REG_CS), self.r(UC_X86_REG_IP))

    def code_pc(self):
        cs, ip = self.pc()
        return ip if cs == self.code_seg else (cs << 16) | ip

    def set_flag(self, bit, on):
        f = self.r(UC_X86_REG_EFLAGS)
        f = (f | bit) if on else (f & ~bit)
        self.w(UC_X86_REG_EFLAGS, f)

    def set_cf(self, on):
        self.set_flag(1, on)

    def set_zf(self, on):
        self.set_flag(0x40, on)

    def lin(self, seg, off):
        return seg * 16 + off

    def read(self, a, n):
        return bytes(self.mu.mem_read(a, n))

    def asciiz(self, a):
        s = bytearray()
        while True:
            b = self.read(a + len(s), 1)[0]
            if b == 0:
                return s.decode('latin-1')
            s.append(b)

    def set_ticks(self):
        ticks = self.t * PIT_HZ // (65536 * 1_000_000_000)
        self.mu.mem_write(0x46C, struct.pack('<I', ticks & 0xFFFFFFFF))

    def advance(self, to, why):
        if to > self.t:
            before = self.t
            self.t = to
            self.set_ticks()
            if getattr(self, 'max_t', None) is not None and self.t >= self.max_t and self.stop_reason is None:
                self.stop_reason = 'time limit'
                self.mu.emu_stop()
            # frames: one per retrace start crossed
            p = self.retrace.period
            crossed = int(self.t // p) - int(before // p)
            if crossed > 0:
                for _ in range(crossed):
                    self.vs_count += 1
                    if self.frames_dir and self.vs_count % self.frame_every == 0:
                        self.save_frame()
        self.deliver_input()
        self.idle_polls = 0
        self.spin_count = 0

    def deliver_input(self):
        while self.script_at < len(self.script) and self.script[self.script_at][0] * 1_000_000 <= self.t:
            e = self.script[self.script_at]
            self.script_at += 1
            if e[1] == 'key':
                scan, down = e[2], e[3]
                ascii_ = e[4] if len(e) > 4 else 0
                code = scan if down else (scan | 0x80)
                if self.int9_hooked():
                    self.irq_pending.append(code)
                elif down:
                    self.keyq.append((scan << 8) | ascii_)
            elif e[1] == 'mouse':
                self.mouse = [e[2], e[3], e[4]]
            elif e[1] == 'stop':
                self.stop_reason = 'script stop'
                self.mu.emu_stop()
        if self.irq_pending and (self.r(UC_X86_REG_EFLAGS) & 0x200):
            self.irq_now = True
            self.mu.emu_stop()   # one IRQ goes in after this instruction, in run()

    def on_spin(self, mu, addr, size, site):
        # (stopped here for an interrupt, the emulator comes back to this instruction once the handler returns: that
        # pass is the same one, not another)
        if self.spin_resume == site:
            self.spin_resume = None
            return
        self.spin_count += 1
        if self.spin_count >= SPIN_LIMIT:
            self.log('spin', pc=site)
            self.advance(self.t + 1_000_000, 'spin')
            if self.irq_now:
                self.spin_resume = site

    def int9_hooked(self):
        off, seg = struct.unpack('<HH', self.read(9 * 4, 4))
        return not (seg == 0xF000 and off == 0xFF53)

    def mem_hash(self):
        """CRC-32 of the program's image without its stack segment (the bytes below SP are an interrupt's leftovers),
        then the video memory"""
        img = LOAD_SEG * 16
        stk = (LOAD_SEG + 0x1D8A) * 16
        c = zlib.crc32(self.read(img, stk - img))
        c = zlib.crc32(self.read(stk + 0x200, img + self.image_len - stk - 0x200), c)
        c = zlib.crc32(self.read(0xB8000, 0x4000), c)
        return c & 0xFFFFFFFF

    def log(self, kind, pc=None, **kw):
        e = {'t': self.t, 'kind': kind, 'pc': '%04X' % ((self.code_pc() if pc is None else pc) & 0xFFFF)}
        e.update(kw)
        if self.trace is not None:
            e['mem'] = self.mem_hash()
            detail = ' '.join('%s=%s' % (k, v) for k, v in kw.items())
            self.trace.write('%d %s %s %s %08X\n' % (self.t, kind, e['pc'], detail, e['mem']))
        self.events.append(e)

    # ---- video ----------------------------------------------------------------------------------------
    def save_frame(self, name=None):
        from cga import render
        img = render(self.read(0xB8000, 0x4000), self.video_mode, self.mode_reg, self.palette_reg)
        self.frame_no += 1
        img.save(os.path.join(self.frames_dir, name or ('f%06d.png' % self.vs_count)))

    # ---- interrupts ------------------------------------------------------------------------------------
    def on_int(self, mu, intno, user):
        ah = self.r(UC_X86_REG_AH)
        al = self.r(UC_X86_REG_AL)
        if intno == 0x21:
            self.int21(ah, al)
        elif intno == 0x10:
            self.int10(ah, al)
        elif intno == 0x16:
            self.int16(ah)
        elif intno == 0x15:
            if ah == 0x86:
                us = (self.r(UC_X86_REG_CX) << 16) | self.r(UC_X86_REG_DX)
                self.log('wait', us=us)
                self.advance(self.t + us * 1000, 'int15')
                self.set_cf(False)
            else:
                self.set_cf(True)
                self.unknown.append(('int15', ah))
        elif intno == 0x33:
            self.int33(self.r(UC_X86_REG_AX))
        else:
            self.unknown.append(('int', intno, ah))
            self.stop_reason = 'unknown int %02X ah=%02X at %s' % (intno, ah, self.pc())
            mu.emu_stop()

    def int10(self, ah, al):
        if ah == 0x00:
            self.video_mode = al & 0x7F
            self.mu.mem_write(0x449, bytes([self.video_mode]))
            if not (al & 0x80):
                if self.video_mode in (4, 5, 6):
                    self.mu.mem_write(0xB8000, bytes(0x4000))
                else:
                    self.mu.mem_write(0xB8000, b'\x20\x07' * 0x2000)
            self.mode_reg = {0: 0x2C, 1: 0x28, 2: 0x2D, 3: 0x29, 4: 0x2A, 5: 0x2E, 6: 0x1E}.get(self.video_mode, 0x29)
            self.palette_reg = 0x30 if self.video_mode != 6 else 0x3F
            self.log('mode', mode=self.video_mode)
        elif ah == 0x01:
            pass                                   # cursor shape
        elif ah == 0x02:
            pass                                   # cursor position
        elif ah == 0x0B:
            bh, bl = self.r(UC_X86_REG_BH), self.r(UC_X86_REG_BL)
            if bh == 0:
                self.palette_reg = (self.palette_reg & 0xF0) | (bl & 0x1F)
            else:
                self.palette_reg = (self.palette_reg & 0xDF) | (0x20 if bl & 1 else 0)
            self.log('pal10', bh=bh, bl=bl)
        elif ah == 0x0C and self.video_mode in (4, 5):
            x, y = self.r(UC_X86_REG_CX), self.r(UC_X86_REG_DX)
            if x < 320 and y < 200:
                a = 0xB8000 + (y & 1) * 0x2000 + (y >> 1) * 80 + (x >> 2)
                sh = 6 - 2 * (x & 3)
                b = self.read(a, 1)[0]
                c = (al & 3) << sh
                b = (b ^ c) if al & 0x80 else ((b & ~(3 << sh)) | c)
                self.mu.mem_write(a, bytes([b & 0xFF]))
        elif ah == 0x0F:
            self.w(UC_X86_REG_AL, self.video_mode)
            self.w(UC_X86_REG_AH, 40 if self.video_mode in (0, 1, 4, 5) else 80)
            self.w(UC_X86_REG_BH, 0)
        else:
            self.unknown.append(('int10', ah, al))

    def int16(self, ah):
        if ah in (0x00, 0x10):
            if not self.keyq:
                # blocked until the next key
                nxt = None
                for e in self.script[self.script_at:]:
                    if e[1] == 'key' and e[3]:
                        nxt = int(e[0] * 1_000_000)
                        break
                if nxt is None:
                    self.stop_reason = 'int16 waits with no more keys'
                    self.mu.emu_stop()
                    self.w(UC_X86_REG_AX, 0)
                    return
                self.log('keywait')
                self.advance(nxt, 'int16')
            k = self.keyq.pop(0) if self.keyq else 0
            self.w(UC_X86_REG_AX, k)
            self.log('key', ax='%04X' % k)
        elif ah in (0x01, 0x11):
            if self.keyq:
                self.w(UC_X86_REG_AX, self.keyq[0])
                self.set_zf(False)
            else:
                self.set_zf(True)
                self.idle_polls += 1
                if self.idle_polls >= 100000:
                    self.log('idle')
                    self.advance(self.t + 1_000_000, 'idle')
        elif ah == 0x02:
            self.w(UC_X86_REG_AL, 0)
        else:
            self.unknown.append(('int16', ah))

    def int33(self, ax):
        if ax == 0x00:
            self.w(UC_X86_REG_AX, 0xFFFF if self.mouse_present else 0)
            self.w(UC_X86_REG_BX, 2)
        elif ax == 0x03:
            x = max(self.mouse_range[0], min(self.mouse_range[1], self.mouse[0]))
            y = max(self.mouse_range[2], min(self.mouse_range[3], self.mouse[1]))
            self.w(UC_X86_REG_BX, self.mouse[2])
            self.w(UC_X86_REG_CX, x)
            self.w(UC_X86_REG_DX, y)
        elif ax == 0x04:
            self.mouse[0], self.mouse[1] = self.r(UC_X86_REG_CX), self.r(UC_X86_REG_DX)
        elif ax == 0x07:
            self.mouse_range[0], self.mouse_range[1] = self.r(UC_X86_REG_CX), self.r(UC_X86_REG_DX)
        elif ax == 0x08:
            self.mouse_range[2], self.mouse_range[3] = self.r(UC_X86_REG_CX), self.r(UC_X86_REG_DX)
        else:
            self.unknown.append(('int33', ax, self.r(UC_X86_REG_CX), self.r(UC_X86_REG_DX)))
        self.log('mouse', ax=ax)

    def int21(self, ah, al):
        ds, dx = self.r(UC_X86_REG_DS), self.r(UC_X86_REG_DX)
        if ah == 0x19:
            self.w(UC_X86_REG_AL, 2)
        elif ah == 0x25:
            self.mu.mem_write(al * 4, struct.pack('<HH', dx, ds))
            self.log('setvec', n=al, to='%04X:%04X' % (ds, dx))
        elif ah == 0x35:
            off, seg = struct.unpack('<HH', self.read(al * 4, 4))
            if seg == 0xF000 and off == 0xFF53 and al == 0x68:
                off, seg = 0, 0
            self.w(UC_X86_REG_BX, off)
            self.w(UC_X86_REG_ES, seg)
        elif ah in (0x3C, 0x3D):
            name = self.asciiz(self.lin(ds, dx))
            base = name.split('\\')[-1].split(':')[-1].upper()
            path = os.path.join(self.sandbox, base)
            try:
                if ah == 0x3C:
                    f = open(path, 'w+b')
                else:
                    f = open(path, 'r+b' if (al & 3) else 'rb')
                h = self.next_handle
                self.next_handle += 1
                self.files[h] = f
                self.w(UC_X86_REG_AX, h)
                self.set_cf(False)
                self.log('open', name=name, h=h, create=ah == 0x3C)
            except OSError:
                self.w(UC_X86_REG_AX, 2)
                self.set_cf(True)
                self.log('open-failed', name=name)
        elif ah == 0x3E:
            f = self.files.pop(self.r(UC_X86_REG_BX), None)
            if f:
                f.close()
            self.set_cf(False)
        elif ah == 0x3F:
            f = self.files.get(self.r(UC_X86_REG_BX))
            n = self.r(UC_X86_REG_CX)
            data = f.read(n) if f else b''
            self.mu.mem_write(self.lin(ds, dx), data)
            self.w(UC_X86_REG_AX, len(data))
            self.set_cf(False)
            self.log('read', n=len(data))
        elif ah == 0x40:
            f = self.files.get(self.r(UC_X86_REG_BX))
            n = self.r(UC_X86_REG_CX)
            data = self.read(self.lin(ds, dx), n)
            if self.r(UC_X86_REG_BX) in (1, 2):
                sys.stdout.write(data.decode('latin-1'))
            elif f:
                f.write(data)
            self.w(UC_X86_REG_AX, n)
            self.set_cf(False)
            self.log('write', n=n)
        elif ah == 0x42:
            f = self.files.get(self.r(UC_X86_REG_BX))
            off = (self.r(UC_X86_REG_CX) << 16) | dx
            pos = f.seek(off, al) if f else 0
            self.w(UC_X86_REG_AX, pos & 0xFFFF)
            self.w(UC_X86_REG_DX, pos >> 16)
            self.set_cf(False)
        elif ah == 0x07 or ah == 0x08:
            self.int16(0)
        elif ah == 0x09:
            a = self.lin(ds, dx)
            s = bytearray()
            while True:
                b = self.read(a + len(s), 1)[0]
                if b == ord('$'):
                    break
                s.append(b)
            self.log('print', text=s.decode('latin-1'))
        elif ah == 0x4C:
            self.exit_code = al
            self.stop_reason = 'exit %d' % al
            self.log('exit', code=al)
            self.mu.emu_stop()
        else:
            self.unknown.append(('int21', ah, al))
            self.stop_reason = 'unknown int21 ah=%02X' % ah
            self.mu.emu_stop()

    # ---- ports --------------------------------------------------------------------------------------
    def on_in(self, mu, port, size, user):
        if port == 0x3DA:
            pc = self.code_pc()
            if self.last_poll == (pc, self.t):
                self.advance(self.retrace.next_edge(self.t), 'poll')
                self.log('poll', vs=int(self.retrace.state(self.t)))
            self.last_poll = (pc, self.t)
            vs = self.retrace.state(self.t)
            return (0x08 | 0x01) if vs else 0x00
        if port == 0x60:
            return self.port60
        if port == 0x61:
            return self.port61
        self.unknown.append(('in', port))
        return 0xFF

    def on_out(self, mu, port, size, value, user):
        if port in (0x42, 0x43, 0x61):
            self.speaker.append((self.t, port, value))
            if port == 0x61:
                self.port61 = value & 0xFF
            return
        if port == 0x3D9:
            self.palette_reg = value & 0xFF
            self.log('pal', v=value)
            return
        if port == 0x3D8:
            self.mode_reg = value & 0xFF
            self.log('modereg', v=value)
            return
        if port == 0x20:
            return
        self.ports[port] = value
        self.unknown.append(('out', port, value))

    # ---- running ------------------------------------------------------------------------------------
    def inject_irq(self):
        code = self.irq_pending.pop(0)
        self.port60 = code
        cs, ip = self.pc()
        ss, sp = self.r(UC_X86_REG_SS), self.r(UC_X86_REG_SP)
        flags = self.r(UC_X86_REG_EFLAGS) & 0xFFFF
        sp = (sp - 6) & 0xFFFF
        self.mu.mem_write(ss * 16 + sp, struct.pack('<HHH', ip, cs, flags))
        self.w(UC_X86_REG_SP, sp)
        self.set_flag(0x200, False)
        self.set_flag(0x100, False)
        off, seg = struct.unpack('<HH', self.read(9 * 4, 4))
        self.w(UC_X86_REG_CS, seg)
        self.w(UC_X86_REG_IP, off)
        self.log('irq', code='%02X' % code)

    def run(self, max_ms=None, max_chunks=100000):
        chunks = 0
        self.max_t = None if max_ms is None else int(max_ms * 1_000_000)
        while self.stop_reason is None and chunks < max_chunks:
            if max_ms is not None and self.t >= max_ms * 1_000_000:
                self.stop_reason = 'time limit'
                break
            if self.irq_now:
                self.irq_now = False
                self.inject_irq()
            cs, ip = self.pc()
            try:
                self.mu.emu_start(cs * 16 + ip, 0xFFFFFFFF, 0, 0)   # (no instruction count: a stop lands only at a hook)
            except UcError as e:
                self.stop_reason = 'cpu error %s at %04X:%04X' % (e, *self.pc())
                break
            chunks += 1
        return self.stop_reason


def load_script(path):
    out = []
    if not path:
        return out
    for line in open(path):
        line = line.split('#')[0].strip()
        if not line:
            continue
        p = line.split()
        t = float(p[0])
        if p[1] == 'key':
            out.append((t, 'key', int(p[2], 16), p[3] == 'down', int(p[4], 16) if len(p) > 4 else 0))
        elif p[1] == 'mouse':
            out.append((t, 'mouse', int(p[2]), int(p[3]), int(p[4])))
        elif p[1] == 'stop':
            out.append((t, 'stop'))
    return out


if __name__ == '__main__':
    import argparse
    ap = argparse.ArgumentParser()
    ap.add_argument('exe')
    ap.add_argument('out')
    ap.add_argument('--script')
    ap.add_argument('--ms', type=float, default=5000)
    ap.add_argument('--period', type=int, default=14268184, help='retrace period, ns (VGA mode 5: 800*449 dots at 25.175 MHz)')
    ap.add_argument('--vs', type=int, default=63555, help='ns bit 3 stays set (VGA: 2 lines)')
    ap.add_argument('--every', type=int, default=0, help='save every Nth retrace as a PNG (0: none)')
    ap.add_argument('--hash', action='store_true', help='write trace.txt: every event with a CRC of memory')
    ap.add_argument('--nomouse', action='store_true')
    ap.add_argument('--cover', action='store_true')
    a = ap.parse_args()
    os.makedirs(a.out, exist_ok=True)
    frames = os.path.join(a.out, 'frames') if a.every else None
    if frames:
        os.makedirs(frames, exist_ok=True)
    d = Dos(a.exe, os.path.join(a.out, 'files'), load_script(a.script), a.period, a.vs, not a.nomouse,
            trace=open(os.path.join(a.out, 'trace.txt'), 'w') if a.hash else None, frames_dir=frames, frame_every=max(1, a.every), cover=a.cover)
    why = d.run(a.ms)
    if frames:
        d.save_frame('last.png')
    json.dump(d.events, open(os.path.join(a.out, 'events.json'), 'w'), indent=0)
    json.dump(d.speaker, open(os.path.join(a.out, 'speaker.json'), 'w'))
    if a.cover:
        json.dump(sorted(d.blocks.items()), open(os.path.join(a.out, 'blocks.json'), 'w'))
    print('stopped:', why, 't=%.1f ms' % (d.t / 1e6), 'events', len(d.events), 'retraces', d.vs_count)
    from collections import Counter
    print('event kinds:', Counter(e['kind'] for e in d.events).most_common())
    print('wait pcs:', Counter((e['kind'], e['pc']) for e in d.events if e['kind'] in ('wait', 'poll')).most_common(40))
    print('unknown:', Counter(map(str, d.unknown)).most_common(30))
