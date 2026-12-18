#!/usr/bin/env python3
"""poptext.py: Popcorn's French screens in LBRA's other languages -- writes POPTEXTDATA.CPP.

The 1997 POPCORN.EXE is French throughout: its menu, credits and pause prompt are pictures in its image (raw CGA rows), its
other words are strings (the player's and level's headers in its 8 x 12 capitals, the key definition and the boss screen in
the PC's text modes, and the robot's scrolling sign, XOR AAh, in a 6 x 6 font of its own). Each language's version is a set of
changes to the image's bytes, made before the program is loaded (POPTEXT.CPP applies them): the code is never touched, so
every language runs the same program, event for event.

    poptext.py <POPCORN.EXE> <out POPTEXTDATA.CPP> [--preview <dir>] [--langs EN,DE,...]

The words: poptext/<LANG>.txt (UTF-8). The letters the program's art lacks, drawn in its own style: poptext/art.txt. The
letters it has are cut from its own pictures here. French is the original, unchanged. --preview writes each language's
pictures (and the French originals) as PNGs, 4x.
"""
import os
import re
import struct
import sys
import zlib

HERE = os.path.dirname(os.path.abspath(__file__))
DATA = os.path.join(HERE, 'poptext')
LANGS = ['EN', 'FR', 'DE', 'SP', 'IT', 'PO']           # the engine's order (MESSAGE.CPP's TabLanguage)
HDR = 0x200                                              # the MZ header: image offset = file offset - 0x200

# ---- the image ---------------------------------------------------------------------------------------------------------
class Exe:
    def __init__(self, path):
        d = open(path, 'rb').read()
        if len(d) != 145606 or d[:2] != b'MZ':
            raise SystemExit('not the 1997 POPCORN.EXE (145,606 bytes)')
        self.file = d
        self.img = d[HDR:]


# ---- pictures: CGA 2 bits a pixel, 4 pixels a byte, the leftmost in the top bits ------------------------------------------
class Pic:
    def __init__(self, w, h, px=None):
        self.w, self.h = w, h
        self.px = px if px is not None else [[0] * w for _ in range(h)]

    @staticmethod
    def cut(img, off, bpr, rows):
        p = Pic(bpr * 4, rows)
        for r in range(rows):
            for b in range(bpr):
                v = img[off + r * bpr + b]
                for k in range(4):
                    p.px[r][b * 4 + k] = (v >> (6 - 2 * k)) & 3
        return p

    def bytes(self):
        out = bytearray()
        for row in self.px:
            for b in range(self.w // 4):
                v = 0
                for k in range(4):
                    v |= (row[b * 4 + k] & 3) << (6 - 2 * k)
                out.append(v)
        return bytes(out)

    def copy(self):
        return Pic(self.w, self.h, [r[:] for r in self.px])

    def png(self, path, scale=4, pal=((0, 0, 0), (0x55, 0xFF, 0xFF), (0xFF, 0x55, 0x55), (0xFF, 0xFF, 0xFF))):
        from PIL import Image
        im = Image.new('RGB', (self.w, self.h))
        im.putdata([pal[c] for row in self.px for c in row])
        im.resize((self.w * scale, self.h * scale), Image.NEAREST).save(path)


# The pictures: (image offset, bytes a row, rows)
MENU_AT, MENU_BPR, MENU_ROWS, MENU_STEP = 0x12B64, 52, 21, 1092     # 7 entries, F1 F2 F3 F4 F5 F6 F9, drawn sliding in
CREDITS_AT, CREDITS_BPR, CREDITS_ROWS = 0x1266A, 49, 26             # "(c)1988 LACRAL", "Programmation:", "Graphismes :"
PAUSE_AT, PAUSE_BPR, PAUSE_ROWS = 0xBFA0, 50, 38                    # PAUSE and its capsule, "ESC:JOUER" / "A:ABANDON"


# ---- the art file: glyphs drawn in the program's styles -----------------------------------------------------------------
def load_art():
    """art.txt: '== <font> <char>' then its rows; the rows' characters by font:
       menu, pause:  ' ' background, '.' cyan, '+' red, '#' white (the menu's: rows 0-20 of its 21; the pause's: whole)
       capsule, credits, scroll:  'X' ink, '.' none"""
    art = {}
    cur = None
    for line in open(os.path.join(DATA, 'art.txt'), encoding='utf-8'):
        line = line.rstrip('\n')
        if line.startswith('#') and cur is None:
            continue
        m = re.match(r'^== (\w+) (\S+)(?: (.*))?$', line)
        if m:
            cur = (m.group(1), m.group(2))
            art[cur] = {'rows': [], 'opt': m.group(3) or ''}
            continue
        if cur is None:
            continue
        if line.startswith('|'):
            art[cur]['rows'].append(line[1:].rstrip('|'))
        elif line.strip() == '':
            cur = None
    return art


FOUR = {' ': 0, '.': 1, '+': 2, '#': 3}


# ---- the menu's letters ---------------------------------------------------------------------------------------------------
# Each entry's word starts at x 47; its letters stand on a 9-pixel grid, each in a cell 8 wide (the narrow ones in its middle);
# a space is a cell, or less where a word needs the room. The cyan line (row 10) runs behind the words, a pixel clear of each.
MENU_FR = ['Jouer', 'Démo.', 'Souris', 'Clavier', 'Définition Clavier', 'Table High-Score', 'Son (on/off)']
MENU_CUT = {  # letter: (entry, x of its cell, width)  -- the program's own letters
    'J': (0, 47, 8), 'o': (0, 56, 8), 'u': (0, 65, 8), 'e': (0, 74, 8), 'r': (0, 83, 8),
    'D': (1, 47, 8), 'é': (1, 56, 8), 'm': (1, 64, 9), '.': (1, 83, 8),
    'S': (2, 47, 8), 'i': (2, 83, 8), 's': (2, 92, 8),
    'C': (3, 47, 8), 'l': (3, 56, 8), 'a': (3, 65, 8), 'v': (3, 74, 8),
    'f': (4, 65, 8), 'n': (4, 83, 8), 't': (4, 101, 8),
    'T': (5, 47, 8), 'b': (5, 65, 8), 'H': (5, 101, 8), 'g': (5, 119, 8), 'h': (5, 128, 8), '-': (5, 137, 8),
    'c': (5, 155, 8),
    '(': (6, 83, 8), '/': (6, 110, 8), ')': (6, 146, 8),
}
MENU_LINE = 10
MENU_X0 = 47
MENU_CLEAR = 44                    # the words' area starts here (the F and its number are left of it)
MENU_ARROW_X = 118                 # F3's and F4's words end before it: the program toggles its arrow there (XOR) on both


def menu_glyphs(exe, art):
    g = {}
    for ch, (k, x, w) in MENU_CUT.items():
        p = Pic.cut(exe.img, MENU_AT + k * MENU_STEP, MENU_BPR, MENU_ROWS)
        rows = []
        for r in range(MENU_ROWS):
            rows.append([0 if (r == MENU_LINE and p.px[r][x + i] == 1) else p.px[r][x + i] for i in range(w)])
        g[ch] = {'rows': rows, 'dx': -1 if ch == 'm' else 0}
    for (font, ch), a in art.items():
        if font != 'menu':
            continue
        base = re.search(r'base=(\S)', a['opt'])
        if base:
            b = g[base.group(1)]
            rows = [r[:] for r in b['rows']]
            for r, row in enumerate(a['rows']):
                for c, v in enumerate(row):
                    if v == '~':
                        rows[r][c] = 0
                    elif v != ' ':
                        rows[r][c] = FOUR[v]
            g[ch] = {'rows': rows, 'dx': b['dx']}
            continue
        rows = [[FOUR[c] for c in row] for row in a['rows']]
        w = max(len(r) for r in rows)
        rows = [r + [0] * (w - len(r)) for r in rows] + [[0] * w for _ in range(MENU_ROWS - len(rows))]
        dx = int(re.search(r'dx=(-?\d+)', a['opt']).group(1)) if 'dx=' in a['opt'] else 0
        g[ch] = {'rows': rows[:MENU_ROWS], 'dx': dx}
    return g


def menu_layout(text, space=9):
    """[(char, x of its cell)], the end x (inclusive) of the last cell"""
    out, x = [], MENU_X0
    for ch in text:
        if ch == ' ':
            x += space
            continue
        out.append((ch, x))
        x += 9
    return out, x - 2


def menu_entry(exe, glyphs, k, text, space=9):
    orig = Pic.cut(exe.img, MENU_AT + k * MENU_STEP, MENU_BPR, MENU_ROWS)
    p = orig.copy()
    place, end = menu_layout(text, space)
    _, orig_end = menu_layout(MENU_FR[k], 4 if k == 4 else 9)
    limit = MENU_ARROW_X if k in (2, 3) else p.w
    if end >= limit:
        raise SystemExit('menu entry %d "%s" ends at x %d, past %d' % (k, text, end, limit - 1))
    clear_to = min(max(end, orig_end) + 3, limit - 1)
    ink = [[0] * p.w for _ in range(p.h)]
    for ch, x in place:
        if ch not in glyphs:
            raise SystemExit('menu: no letter "%s" (for "%s")' % (ch, text))
        gl = glyphs[ch]
        for r, row in enumerate(gl['rows']):
            for i, c in enumerate(row):
                if c:
                    ink[r][x + gl['dx'] + i] = c
    for r in range(p.h):
        for x in range(MENU_CLEAR, clear_to + 1):
            p.px[r][x] = ink[r][x]
    r = MENU_LINE
    for x in range(MENU_CLEAR, clear_to + 1):
        if not ink[r][x] and not ink[r][x - 1] and not (x + 1 < p.w and ink[r][x + 1]):
            p.px[r][x] = 1
    return p


# ---- the credits' small letters: 5 x 5 on a 6-pixel grid from x 3; line 1 rows 11-16, line 2 rows 18-23 ------------------
CRED_LINES = (11, 18)
CRED_ACCENT = 1                    # rows above a line's first for an accent (10, 17: blank in the original)
CRED_FR = ('Programmation', 'Graphismes')
CRED_NAMES = ('LACAZE Christophe', 'RAYNAL Frederick')
CRED_COLON = 13                    # its cell; the names from cell 15


def cred_x(cell):
    return 3 + 6 * cell


def credits_glyphs(exe, art):
    p = Pic.cut(exe.img, CREDITS_AT, CREDITS_BPR, CREDITS_ROWS)
    g = {}
    for line, (label, names) in enumerate(zip(CRED_FR, CRED_NAMES)):
        r0 = CRED_LINES[line]
        for cells in ((label, 0), (names, 15)):
            for i, ch in enumerate(cells[0]):
                if ch == ' ' or ch in g:
                    continue
                x = cred_x(cells[1] + i)
                g[ch] = [[1 if p.px[r0 + r][x + c] else 0 for c in range(6)] for r in range(-CRED_ACCENT, 6)]
    for (font, ch), a in art.items():
        if font == 'credits':
            base = re.search(r'base=(\S)', a['opt'])
            rows = [r[:] for r in g[base.group(1)]] if base else [[0] * 6 for _ in range(6 + CRED_ACCENT)]
            for r, row in enumerate(a['rows'][:6 + CRED_ACCENT]):
                for c, v in enumerate(row[:6]):
                    if v == 'X':
                        rows[r][c] = 1
                    elif v == '~' or not base:
                        rows[r][c] = 0
            g[ch] = rows
    return g


def credits_pic(exe, glyphs, labels):
    p = Pic.cut(exe.img, CREDITS_AT, CREDITS_BPR, CREDITS_ROWS)
    for line, label in enumerate(labels):
        if len(label) > CRED_COLON:
            raise SystemExit('credits: "%s" is longer than %d letters' % (label, CRED_COLON))
        r0 = CRED_LINES[line] - CRED_ACCENT
        for r in range(r0, CRED_LINES[line] + 6):
            for x in range(0, cred_x(CRED_COLON)):
                p.px[r][x] = 0
        for i, ch in enumerate(label):
            if ch == ' ':
                continue
            if ch not in glyphs:
                raise SystemExit('credits: no letter "%s"' % ch)
            for r, row in enumerate(glyphs[ch]):
                for c, v in enumerate(row):
                    if v:
                        p.px[r0 + r][cred_x(i) + c] = 1
    return p


# ---- the pause: PAUSE in its own big letters, and the capsule's two lines in 5 x 5 capitals on a 7-pixel grid ---------------
CAP_LINES = (6, 13)                # rows of the capsule's two lines
CAP_CENTRE = 134.5                 # x the original's lines are centred on (106-163)
CAP_FR = ('ESC:JOUER', 'A:ABANDON')
CAP_CUT = {'E': (0, 106), 'S': (0, 113), 'C': (0, 120), ':': (0, 127), 'J': (0, 131), 'O': (0, 138), 'U': (0, 145),
           'R': (0, 159), 'A': (1, 106), 'B': (1, 124), 'N': (1, 138), 'D': (1, 145)}
CAP_AREA = (94, 178)               # the capsule's cyan, x, where the lines are drawn


def capsule_glyphs(exe, art):
    p = Pic.cut(exe.img, PAUSE_AT, PAUSE_BPR, PAUSE_ROWS)
    g = {}
    for ch, (line, x) in CAP_CUT.items():
        w = 2 if ch == ':' else 5
        g[ch] = [[1 if p.px[CAP_LINES[line] + r][x + c] == 0 else 0 for c in range(w)] for r in range(5)]
    for (font, ch), a in art.items():
        if font == 'capsule':
            g[ch] = [[1 if c == 'X' else 0 for c in row] for row in a['rows']]
    return g


def capsule_width(text, g):
    w = 0
    for ch in text:
        w += (len(g[ch][0]) + 2) if ch != ' ' else 4
    return w - 2


def pause_pic(exe, cap, art, lines, word):
    p = Pic.cut(exe.img, PAUSE_AT, PAUSE_BPR, PAUSE_ROWS)
    # the capsule's background behind the lines: its cyan, the third highlight (row 6) as the second (row 4) runs
    x0, x1 = CAP_AREA
    for r in range(CAP_LINES[0], CAP_LINES[1] + 5):
        for x in range(x0, x1 + 1):
            p.px[r][x] = 1
    for x in range(x0, x1 + 1):
        p.px[CAP_LINES[0]][x] = 3 if p.px[4][x] == 3 else 1
    for line, text in enumerate(lines):
        for ch in text:
            if ch != ' ' and ch not in cap:
                raise SystemExit('pause: no capsule letter "%s"' % ch)
        w = capsule_width(text, cap)
        x = int(round(CAP_CENTRE - (w - 1) / 2.0))
        if x < x0 + 2 or x + w > x1 - 1:
            raise SystemExit('pause: "%s" is too wide for the capsule (%d)' % (text, w))
        for ch in text:
            if ch == ' ':
                x += 4
                continue
            gl = cap[ch]
            for r, row in enumerate(gl):
                for c, v in enumerate(row):
                    if v:
                        p.px[CAP_LINES[line] + r][x + c] = 0
            x += len(gl[0]) + 2
    if word != 'PAUSE':
        a = art.get(('pause', word))
        if not a:
            raise SystemExit('pause: no art for "%s"' % word)
        x0 = int(re.search(r'x=(\d+)', a['opt']).group(1))
        y0 = int(re.search(r'y=(\d+)', a['opt']).group(1))
        for r, row in enumerate(a['rows']):
            for c, ch in enumerate(row):
                if ch != '?':
                    p.px[y0 + r][x0 + c] = FOUR[ch]
    return p


# ---- the strings --------------------------------------------------------------------------------------------------------
def big(text):
    """the 8 x 12 capitals: A-Z, 0-9, '-', ':' and space"""
    for ch in text:
        if not (ch == ' ' or ch == '-' or ch == ':' or '0' <= ch <= '9' or 'A' <= ch <= 'Z'):
            raise SystemExit('the capitals have no "%s" (%r)' % (ch, text))
    return text.encode('ascii')


# The PC's characters (code page 437); Portuguese's ã and õ as code page 860 has them (84h, 94h): the text screens draw those
# two with them (POPTEXT.CPP's TranslateFont)
CP860_EXTRA = {'ã': 0x84, 'õ': 0x94, 'Ã': 0x8E, 'Õ': 0x99}


def pc_text(text, lang):
    out = bytearray()
    for ch in text:
        if lang == 'PO' and ch in CP860_EXTRA:
            out.append(CP860_EXTRA[ch])
            continue
        try:
            out += ch.encode('cp437')
        except UnicodeEncodeError:
            raise SystemExit('%s: the PC has no "%s" (%r)' % (lang, ch, text))
    return bytes(out)


# ---- the robot's sign ---------------------------------------------------------------------------------------------------
SCROLL_AT, SCROLL_END = 0x6DFE, 0x776F      # its first byte (checked, never shown) to its terminating 0, which is fixed:
                                            # the arrow's picture follows at 7770h
SCROLL_FONT = 0xCB30                        # glyphs for 20h-A0h, 6 bytes each, a set bit the sign's white
LOGO = bytes(range(0x98, 0xA1))             # 98h-A0h draw POPCORN's name
# Codes of letters the program's sign never draws (å ë î Å æ Æ \ ^ _ ` { } DEL), for the letters the translations need that
# its font lacks: their glyphs (art.txt, 'scroll') go in their places
SCROLL_EXTRA = {'á': 0x86, 'í': 0x89, 'ó': 0x8C, 'ú': 0x8F, 'ñ': 0x91, 'ã': 0x92, 'õ': 0x7F, '¡': 0x5C, '¿': 0x5E,
                'ß': 0x5F, 'Ö': 0x60, 'Ü': 0x7B, 'È': 0x7D}


def scroll_font(exe):
    f = {}
    for c in range(0x20, 0xA1):
        f[c] = exe.img[SCROLL_FONT + (c - 0x20) * 6:SCROLL_FONT + (c - 0x20) * 6 + 6]
    return f


def scroll_text(text):
    out = bytearray()
    i = 0
    while i < len(text):
        if text.startswith('{POPCORN}', i):
            out += LOGO
            i += len('{POPCORN}')
            continue
        ch = text[i]
        if ch in SCROLL_EXTRA:
            out.append(SCROLL_EXTRA[ch])
        else:
            try:
                b = ch.encode('cp437')
            except UnicodeEncodeError:
                raise SystemExit('the sign has no "%s"' % ch)
            if not (0x20 <= b[0] <= 0x97) or b[0] in SCROLL_EXTRA.values():
                raise SystemExit('the sign has no "%s"' % ch)
            out += b
        i += 1
    return bytes(out)


def scroll_glyph_bytes(rows):
    out = bytearray()
    for row in rows:
        v = 0
        for c in range(6):
            if row[c] != 'X':
                v |= 0x80 >> c
        out.append(v)
    return bytes(out)


# ---- the boss screen (F10): a spreadsheet in 80-column text, the program's own shorthand ----------------------------------
BOSS_AT = 0xF340 + 0x2298           # its text, to a 0: '[' inverse on, 9Ch inverse off, '$' 8 spaces, 09h 3 spaces
BOSS_END = 0xF340 + 0x2298 + 1322   # its 0 (the original's length); what follows is data


def boss_cells(exe):
    cells, inv = [], False
    i = BOSS_AT
    while exe.img[i]:
        b = exe.img[i]
        i += 1
        if b == 0x5B:
            inv = True
        elif b == 0x9C:
            inv = False
        elif b == 0x24:
            cells += [(0x20, inv)] * 8
        elif b == 0x09:
            cells += [(0x20, inv)] * 3
        else:
            cells.append((b, inv))
    return cells


def boss_encode(cells):
    out = bytearray()
    inv = False
    i = 0
    while i < len(cells):
        b, v = cells[i]
        if v != inv:
            out.append(0x5B if v else 0x9C)
            inv = v
        if b == 0x20:
            n = 0
            while i + n < len(cells) and cells[i + n] == (0x20, v):
                n += 1
            while n >= 8:
                out.append(0x24)
                n -= 8
                i += 8
            while n >= 3:
                out.append(0x09)
                n -= 3
                i += 3
            for _ in range(n):
                out.append(0x20)
                i += 1
            continue
        if b in (0x5B, 0x9C, 0x24, 0x09, 0):
            raise SystemExit('the boss screen cannot show %02X' % b)
        out.append(b)
        i += 1
    if inv:
        out.append(0x9C)
    return bytes(out)


def boss_translate(exe, pairs, lang):
    """the original's cells with each French piece replaced in its place: a longer one takes the spaces after it, a shorter
    one leaves spaces; '*...*' in a translation is shown inverse, as the original's highlighted command"""
    cells = boss_cells(exe)
    text = ''.join(bytes([b]).decode('cp437') for b, _ in cells)
    for fr, tx in pairs:
        at = text.find(fr)
        if at < 0:
            raise SystemExit('%s boss: no "%s" in the original' % (lang, fr))
        plain = tx.replace('*', '')
        room = len(fr)
        while at + room < len(text) and text[at + room] == ' ' and room < len(plain) + 1:
            room += 1
        if len(plain) > room or (len(plain) > len(fr) and len(plain) == room and at + room < len(text)
                                 and text[at + room] != ' '):
            if len(plain) > room:
                raise SystemExit('%s boss: "%s" does not fit where "%s" was (%d)' % (lang, plain, fr, room))
        enc = pc_text(plain, lang)
        inv = []
        on = False
        for ch in tx:
            if ch == '*':
                on = not on
                continue
            inv.append(on)
        new = [(enc[k], inv[k]) for k in range(len(enc))]
        span = max(len(fr), len(plain))
        new += [(0x20, False)] * (span - len(plain))
        cells[at:at + span] = new
        text = text[:at] + plain + ' ' * (span - len(plain)) + text[at + span:]
    return boss_encode(cells)


# ---- each language --------------------------------------------------------------------------------------------------------
def load_lang(lang):
    """<LANG>.txt: 'key = value' lines ('#' comments); 'scroll:' then the sign's text to the end, its lines joined by a
    space (several spaces inside a line kept)"""
    d = {'boss': []}
    path = os.path.join(DATA, lang + '.txt')
    lines = open(path, encoding='utf-8').read().split('\n')
    i = 0
    while i < len(lines):
        line = lines[i]
        i += 1
        if line.startswith('#') or not line.strip():
            continue
        if line.strip() == 'scroll:':
            body = [l for l in lines[i:] if not l.startswith('#')]
            while body and not body[-1].strip():
                body.pop()
            d['scroll'] = ' '.join(l.strip('\n') for l in body)
            break
        k, _, v = line.partition('=')
        k, v = k.strip(), v.strip()
        if v.startswith('"') and v.endswith('"'):
            v = v[1:-1]
        if k == 'boss':
            fr, _, tx = v.partition('->')
            d['boss'].append((fr.strip().strip('"'), tx.strip().strip('"')))
        else:
            d[k] = v
    return d


class Patches:
    def __init__(self, exe):
        self.exe = exe
        self.runs = []                   # (image offset, new bytes)

    def put(self, at, data, end=None):
        """data at at; with end, the rest up to end (exclusive) zeroed"""
        if end is not None:
            if at + len(data) > end:
                raise SystemExit('%d bytes at %05X run past %05X' % (len(data), at, end))
            data = data + bytes(end - at - len(data))
        self.runs.append((at, bytes(data)))

    def merged(self):
        """the runs, only the bytes that differ from the original, as (offset, bytes, original's CRC)"""
        new = bytearray(self.exe.img)
        for at, data in self.runs:
            new[at:at + len(data)] = data
        out, i = [], 0
        img = self.exe.img
        while i < len(img):
            if new[i] == img[i]:
                i += 1
                continue
            j = i
            while j < len(img) and (new[j] != img[j] or (j + 8 < len(img) and new[j + 1:j + 9] != img[j + 1:j + 9])):
                j += 1
            out.append((i, bytes(new[i:j]), zlib.crc32(img[i:j]) & 0xFFFFFFFF))
            i = j
        return out


def build(exe, lang, art, previews=None):
    d = load_lang(lang)
    P = Patches(exe)
    # the menu
    mg = menu_glyphs(exe, art)
    for k in range(7):
        text = d['menu%d' % (k + 1)]
        space = int(d.get('menu%d.space' % (k + 1), 9))
        pic = menu_entry(exe, mg, k, text, space)
        P.put(MENU_AT + k * MENU_STEP, pic.bytes())
        if previews is not None:
            previews.setdefault('menu', []).append(pic)
    # the credits
    cg = credits_glyphs(exe, art)
    pic = credits_pic(exe, cg, (d['credits1'], d['credits2']))
    P.put(CREDITS_AT, pic.bytes())
    if previews is not None:
        previews['credits'] = pic
    # the pause
    cap = capsule_glyphs(exe, art)
    pic = pause_pic(exe, cap, art, (d['pause1'], d['pause2']), d.get('pauseword', 'PAUSE'))
    P.put(PAUSE_AT, pic.bytes())
    if previews is not None:
        previews['pause'] = pic
    # the players' and the level's headers (8 x 12 capitals): " JOUEUR 1: ------------ " (the player's digit at 8, the
    # name from 11, the program's), "  COMPUTER  " (the demo's player), " TABLEAU 00 " (its digits at 9-10, the program's)
    player = d['player']
    if len(player) > 7:
        raise SystemExit('%s: player "%s" longer than 7' % (lang, player))
    P.put(0x13E1, big((' ' + player).rjust(8) if len(player) < 7 else player.ljust(8)))
    comp = d['computer']
    if len(comp) > 12:
        raise SystemExit('%s: computer "%s" longer than 12' % (lang, comp))
    P.put(0x13F9, big(comp.center(12)))
    level = d['level']                                   # its first 9 characters, the digits after
    if len(level) != 9:
        raise SystemExit('%s: level "%s" must be 9 characters (its digits follow)' % (lang, level))
    P.put(0x1407, big(level))
    # the keys' definition (40-column text): its title from column 9, its prompt from 5, the three keys' names from 6, one
    # after another in the 48 bytes the original's take
    title, prompt = d['keys.title'], d['keys.prompt']
    P.put(0x59E3, pc_text(title, lang) + b'\0', 0x59FA)
    P.put(0x59FA, pc_text(prompt, lang) + b'\0', 0x5A19)
    names = b''.join(pc_text(d[k], lang) + b'\0' for k in ('keys.left', 'keys.right', 'keys.action'))
    P.put(0x5C3C, names, 0x5C6C)
    # the two error messages (DOS's int 21h 09h, '$'-ended), which the levels inside the program never let it show
    for k, (at, end) in (('error1', (0x596F, 0x59A3)), ('error2', (0x59A3, 0x59E3))):
        msg = b'\n\n\r' + pc_text(d[k], lang) + b'\n\n\r$'
        P.put(at, msg.ljust(end - at, b'\0') if len(msg) <= end - at else msg, end)
    # the sign
    text = scroll_text(d['scroll'])
    if 1 + len(text) > SCROLL_END - SCROLL_AT:
        raise SystemExit('%s: the sign is %d characters, %d fit' % (lang, len(text), SCROLL_END - SCROLL_AT - 1))
    sign = bytes(b ^ 0xAA for b in b' ' + text)
    P.put(SCROLL_AT, sign + b'\0', SCROLL_END + 1)
    for (font, ch), a in art.items():
        if font == 'scroll':
            code = SCROLL_EXTRA[ch]
            P.put(SCROLL_FONT + (code - 0x20) * 6, scroll_glyph_bytes(a['rows']))
    # the boss screen
    boss = boss_translate(exe, d['boss'], lang)
    P.put(BOSS_AT, boss + b'\0', BOSS_END + 1)
    if previews is not None:
        previews['boss'] = boss
        previews['sign_len'] = len(text)
    return P


# ---- output ----------------------------------------------------------------------------------------------------------------
def write_cpp(path, exe, per_lang):
    out = []
    out.append('/* Popcorn (c) 1988 Christophe Lacaze & Frederick Raynal (LACRAL software), 1997 version -- native port for LBRA.\n'
               ' * GENERATED by tools/PopcornPort/poptext.py from POPCORN.EXE (145,606 bytes) and tools/PopcornPort/poptext/:\n'
               ' * do not edit, regenerate. Each language\'s changes to the program\'s image (its offsets, the bytes, the CRC-32 of\n'
               ' * the original bytes they replace); French is the original. See POPTEXT.H. */\n')
    out.append('#include "POPTEXT.H"\n\nnamespace Popcorn {\n')
    names = []
    for lang in LANGS:
        runs = per_lang.get(lang)
        if not runs:
            names.append('{nullptr, nullptr, 0}')
            continue
        blob = b''.join(r[1] for r in runs)
        out.append('static const uint8_t kBytes%s[%d] = {' % (lang, len(blob)))
        for i in range(0, len(blob), 24):
            out.append('    ' + ', '.join('0x%02X' % b for b in blob[i:i + 24]) + ',')
        out.append('};')
        out.append('static const TextRun kRuns%s[%d] = {' % (lang, len(runs)))
        for at, data, crc in runs:
            out.append('    {0x%05X, %d, 0x%08X},' % (at, len(data), crc))
        out.append('};')
        names.append('{kRuns%s, kBytes%s, %d}' % (lang, lang, len(runs)))
    out.append('\nconst TextLanguage kTextLanguages[6] = {%s};\n' % ', '.join(names))
    out.append('}\n')
    open(path, 'w', newline='\n').write('\n'.join(out))


def main():
    args = sys.argv[1:]
    preview = None
    only = None
    if '--langs' in args:
        i = args.index('--langs')
        only = args[i + 1].split(',')
        del args[i:i + 2]
    if '--preview' in args:
        i = args.index('--preview')
        preview = args[i + 1]
        del args[i:i + 2]
    if len(args) != 2:
        print(__doc__)
        return 2
    exe = Exe(args[0])
    art = load_art()
    per_lang = {}
    for lang in LANGS:
        if lang == 'FR' or (only and lang not in only):
            continue
        pv = {} if preview else None
        P = build(exe, lang, art, pv)
        per_lang[lang] = P.merged()
        n = sum(len(r[1]) for r in per_lang[lang])
        print('%s: %d runs, %d bytes; the sign %d characters' % (lang, len(per_lang[lang]), n,
                                                                 len(scroll_text(load_lang(lang)['scroll']))))
        if preview:
            os.makedirs(preview, exist_ok=True)
            for k, pic in enumerate(pv['menu']):
                pic.png(os.path.join(preview, '%s_menu%d.png' % (lang, k + 1)))
            pv['credits'].png(os.path.join(preview, '%s_credits.png' % lang))
            pv['pause'].png(os.path.join(preview, '%s_pause.png' % lang))
    write_cpp(args[1], exe, per_lang)
    return 0


if __name__ == '__main__':
    sys.exit(main())
