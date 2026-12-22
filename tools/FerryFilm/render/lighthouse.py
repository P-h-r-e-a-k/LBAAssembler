"""The top of the mod's Citadel lighthouse for film 2, as textured triangles (.tri files for render.c) -- its plan and heights the
island's own (Terrain/Citadel: the tower in cube (7,10), its decor at (13952, 3250, 11776), the walkway's floor at 7628; read off
the island written by Export/), its look the mod's: white walls with grey stone quoins, a balcony of grey brick round the lamp
room on its west and south, the carved wooden door into the lamp room, the gallery over it with its black railing, the lantern
and its slate roof. The textures are painted here (numpy), at film detail, after the island's.

Film 2's world: the island's / 1000, moved so the cube's (13000, -, 11000) is at x = z = 0 (ORIGIN); y as the island's (the
sea at 0, the walkway at FLOOR). North is -z, east +x.

    build(folder) -> {name: (path, spec, shin)}   writes the .tri files (once) and says how to draw each
"""
import math
import os
import struct
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ORIGIN = (7 * 32.768 + 13.0, 0.0, 10 * 32.768 + 11.0)
FLOOR = 7.628
# the plan (film world), from the island's faces
TOWER = (-0.777, 2.087, -0.683, 1.478)            # x0 x1 z0 z1 of the tower's top
LAMP = (0.736, 2.087, -0.683, 0.722, 9.574)      # the lamp room's block: x0 x1 z0 z1, its top
DOOR = (-0.467, 0.506, 9.304)                    # its door, on its west face: z0 z1, its top
PARAPET_TOP = 8.168
WALL = 0.162
GALLERY = (0.25, 2.25, -0.95, 0.99, 9.574, 10.06)  # the gallery's deck over the lamp room (x0 here 0.25: the island's reaches 0.26 west of this)
LANTERN = (1.2, 0.02, 0.62, 10.06, 10.28, 10.95, 11.6)   # its middle x, z, apothem; base, glass from, glass to, roof's apex
TOWER_BASE = 3.25

rng = np.random.default_rng(46)


# ---------------------------------------------------------------- textures
def _noise(h, w, scale, octaves=4, seed=0):
    r = np.random.default_rng(seed)
    out = np.zeros((h, w))
    amp = 1.0
    for o in range(octaves):
        s = max(1, int(scale / (2 ** o)))
        g = r.random((h // s + 2, w // s + 2))
        im = Image.fromarray((g * 255).astype(np.uint8)).resize(((w // s + 2) * s, (h // s + 2) * s), Image.BICUBIC)
        out += np.asarray(im, float)[:h, :w] / 255.0 * amp
        amp *= 0.5
    return out / (2 - 2 ** (1 - octaves))


def tex_bricks(w=256, h=256, rows=8, per=3, stone=(168, 168, 162), mortar=(92, 92, 88), seed=1, var=18):
    img = np.zeros((h, w, 3))
    n = _noise(h, w, 32, 4, seed)
    fine = _noise(h, w, 4, 2, seed + 1)
    rh = h / rows
    r = np.random.default_rng(seed)
    for j in range(rows):
        off = (rh * per / 2 * (j % 2)) if per else 0
        bw = w / per
        y0, y1 = int(j * rh), int((j + 1) * rh)
        for i in range(-1, per + 1):
            x0 = int(i * bw + (j % 2) * bw / 2)
            x1 = int(x0 + bw)
            c = np.array(stone, float) + r.normal(0, var)
            xs = np.arange(max(0, x0), min(w, x1))
            if len(xs) == 0:
                continue
            img[y0:y1, xs] = c
    img *= (0.82 + 0.3 * n)[:, :, None]
    img *= (0.92 + 0.12 * fine)[:, :, None]
    # mortar: lines between rows and bricks (and a dark lower edge on each brick)
    for j in range(rows + 1):
        y = int(j * rh) % h
        img[max(0, y - 2):y + 2] = mortar
        img[y + 2:y + 4] *= 0.85
    for j in range(rows):
        y0, y1 = int(j * rh), int((j + 1) * rh)
        bw = w / per
        for i in range(per + 1):
            x = int(i * bw + (j % 2) * bw / 2) % w
            img[y0:y1, max(0, x - 2):x + 2] = mortar
    return np.clip(img, 0, 255).astype(np.uint8)


def tex_plaster(w=256, h=256, seed=3):
    n = _noise(h, w, 48, 5, seed)
    base = np.array((214, 212, 204), float)
    img = base[None, None, :] * (0.86 + 0.18 * n)[:, :, None]
    # rain's streaks down it
    r = np.random.default_rng(seed)
    for _ in range(26):
        x = int(r.integers(0, w - 8)); ww = int(r.integers(2, 7)); y0 = int(r.integers(0, h // 2)); L = int(r.integers(h // 3, h))
        n_ = min(h, y0 + L) - y0
        fade = np.linspace(1, 0, n_)[:, None, None]
        img[y0:y0 + n_, x:x + ww] *= (1 - 0.14 * fade)
    return np.clip(img, 0, 255).astype(np.uint8)


def tex_slabs(w=256, h=256, seed=5):
    img = tex_bricks(w, h, rows=3, per=3, stone=(124, 124, 122), mortar=(70, 70, 68), seed=seed, var=10)
    n = _noise(h, w, 64, 3, seed + 9)
    img = img * (0.85 + 0.25 * n)[:, :, None]
    return np.clip(img, 0, 255).astype(np.uint8)


def tex_cap(w=256, h=64, seed=7):
    n = _noise(h, w, 16, 3, seed)
    img = np.array((190, 188, 180), float)[None, None, :] * (0.85 + 0.2 * n)[:, :, None]
    for x in (0, w // 2):
        img[:, x:x + 2] = (110, 108, 104)
    return np.clip(img, 0, 255).astype(np.uint8)


def tex_slate(w=256, h=256, seed=8):
    img = np.zeros((h, w, 3))
    rows, per = 8, 8
    rh, bw = h / rows, w / per
    r = np.random.default_rng(seed)
    yy, xx = np.mgrid[0:h, 0:w]
    for j in range(rows):
        for i in range(-1, per + 1):
            cx = (i + 0.5 + 0.5 * (j % 2)) * bw
            y0 = j * rh
            c = np.array((74, 82, 96), float) + r.normal(0, 8)
            m = (yy >= y0) & (yy < y0 + rh * 1.0) & (np.abs(xx - cx) < bw / 2) & ((yy - y0) < rh * 0.6 + np.sqrt(np.maximum(0, (bw / 2) ** 2 - (xx - cx) ** 2)) * 0.8)
            img[m] = c
            edge = m & ((yy - y0) > rh * 0.6 + np.sqrt(np.maximum(0, (bw / 2) ** 2 - (xx - cx) ** 2)) * 0.8 - 3)
            img[edge] *= 0.6
    img[img.sum(2) == 0] = (40, 44, 52)
    n = _noise(h, w, 8, 2, seed)
    return np.clip(img * (0.85 + 0.25 * n)[:, :, None], 0, 255).astype(np.uint8)


def tex_door(w=256, h=880, seed=11):
    """One leaf of the lamp room's door, as the mod's: dark-red wood, a darker frame, two panels framed by gold lines, a gold
    scroll on each, the upper the larger."""
    n = _noise(h, w, 24, 3, seed)
    grain = _noise(h, w, 6, 2, seed + 1)
    yy, xx = np.mgrid[0:h, 0:w]
    streak = 0.5 + 0.5 * np.sin(xx / w * 40 + 6 * _noise(h, w, 64, 2, seed + 2))
    img = np.array((112, 54, 32), float)[None, None, :] * (0.78 + 0.18 * n + 0.1 * streak + 0.06 * grain)[:, :, None]
    im = Image.fromarray(np.clip(img, 0, 255).astype(np.uint8))
    d = ImageDraw.Draw(im)
    dark = (52, 22, 12); gold = (222, 176, 76); gold_d = (150, 104, 40)
    d.rectangle((0, 0, w - 1, h - 1), outline=dark, width=14)
    panels = [(34, 40, w - 34, int(h * 0.56)), (34, int(h * 0.62), w - 34, h - 44)]
    for (x0, y0, x1, y1) in panels:
        d.rectangle((x0 - 8, y0 - 8, x1 + 8, y1 + 8), fill=None, outline=dark, width=8)
        d.rectangle((x0, y0, x1, y1), outline=gold_d, width=7)
        d.rectangle((x0 + 2, y0 + 2, x1 - 2, y1 - 2), outline=gold, width=3)
        # the scroll: an S of two spirals and a leaf
        cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
        sc = min(x1 - x0, y1 - y0) / 2.6
        for sgn in (-1, 1):
            pts = []
            for k in range(60):
                t = k / 59.0
                a = sgn * (t * 3.4 * math.pi) + (0 if sgn > 0 else math.pi)
                r = sc * (0.95 - 0.8 * t)
                pts.append((cx + sgn * sc * 0.5 + math.cos(a) * r * 0.6, cy - sgn * sc * 0.7 + math.sin(a) * r))
            d.line(pts, fill=gold_d, width=12, joint='curve')
            d.line(pts, fill=gold, width=7, joint='curve')
        d.line([(cx - sc * 0.2, cy - sc * 1.1), (cx, cy), (cx + sc * 0.2, cy + sc * 1.1)], fill=gold, width=7)
        d.ellipse((cx - 10, cy - 10, cx + 10, cy + 10), fill=gold, outline=gold_d, width=3)
    im = im.filter(ImageFilter.SMOOTH)
    return np.asarray(im)


def tex_glass(w=128, h=256):
    """A lantern's pane, unlit: dark glass, a little of the night in it, its frame."""
    yy, xx = np.mgrid[0:h, 0:w]
    img = np.zeros((h, w, 3)) + (22, 28, 40)
    img += (np.clip(1 - np.abs(xx - yy * 0.5 - 20) / 18.0, 0, 1) * 30)[:, :, None]
    img[:, :8] = img[:, -8:] = (20, 20, 22)
    img[:8] = img[-8:] = (20, 20, 22)
    img[h // 2 - 3:h // 2 + 3] = (20, 20, 22)
    return np.clip(img, 0, 255).astype(np.uint8)


def tex_iron(w=16, h=16):
    return np.zeros((h, w, 3), np.uint8) + np.array((26, 26, 28), np.uint8)


# ---------------------------------------------------------------- geometry
class Mesh:
    def __init__(self):
        self.mats = []      # (name, rgb array)
        self.index = {}
        self.tris = []      # (mat, [(x, y, z, u, v, r, g, b) x3])

    def mat(self, name, img):
        if name not in self.index:
            self.index[name] = len(self.mats)
            self.mats.append((name, img))
        return self.index[name]

    def quad(self, m, p, uv, shade=(1.0, 1.0, 1.0, 1.0)):
        """Four corners (in order round the quad) and their (u, v)."""
        c = [(*p[i], *uv[i], shade[i], shade[i], shade[i]) for i in range(4)]
        self.tris.append((m, [c[0], c[1], c[2]]))
        self.tris.append((m, [c[0], c[2], c[3]]))

    def wall(self, m, a, b, y0, y1, size=1.0, u0=0.0, top=None, shade_foot=0.75):
        """A vertical rectangle from (a.x, a.z) to (b.x, b.z), y0..y1: u along it, v down from `top` (world units / size)."""
        ax, az = a; bx, bz = b
        L = math.hypot(bx - ax, bz - az)
        top = y1 if top is None else top
        v0, v1 = (top - y1) / size, (top - y0) / size
        sh = (1.0, 1.0, 1.0, 1.0) if shade_foot >= 1 else (shade_foot, shade_foot, 1.0, 1.0)
        self.quad(m, [(ax, y0, az), (bx, y0, bz), (bx, y1, bz), (ax, y1, az)],
                  [(u0 / size, v1), ((u0 + L) / size, v1), ((u0 + L) / size, v0), (u0 / size, v0)], sh)

    def flat(self, m, x0, x1, z0, z1, y, size=1.0, down=False):
        p = [(x0, y, z0), (x1, y, z0), (x1, y, z1), (x0, y, z1)]
        uv = [(x0 / size, z0 / size), (x1 / size, z0 / size), (x1 / size, z1 / size), (x0 / size, z1 / size)]
        if down:
            p = p[::-1]; uv = uv[::-1]
        self.quad(m, p, uv)

    def box(self, m, lo, hi, size=1.0, faces='nsewtb', mtop=None, shade_foot=1.0):
        x0, y0, z0 = lo; x1, y1, z1 = hi
        if 'n' in faces: self.wall(m, (x1, z0), (x0, z0), y0, y1, size, shade_foot=shade_foot)
        if 's' in faces: self.wall(m, (x0, z1), (x1, z1), y0, y1, size, shade_foot=shade_foot)
        if 'w' in faces: self.wall(m, (x0, z0), (x0, z1), y0, y1, size, u0=z0, shade_foot=shade_foot)
        if 'e' in faces: self.wall(m, (x1, z1), (x1, z0), y0, y1, size, u0=z0, shade_foot=shade_foot)
        if 't' in faces: self.flat(m if mtop is None else mtop, x0, x1, z0, z1, y1, size)
        if 'b' in faces: self.flat(m, x0, x1, z0, z1, y0, size, down=True)

    def write(self, path):
        with open(path, 'wb') as f:
            f.write(b'TRI1'); f.write(struct.pack('<i', len(self.mats)))
            for name, img in self.mats:
                h, w, _ = img.shape
                rgba = np.concatenate([img, np.full((h, w, 1), 255, np.uint8)], 2)
                f.write(struct.pack('<3B2i', 128, 128, 128, w, h)); f.write(rgba.tobytes())
            f.write(struct.pack('<i', len(self.tris)))
            for m, cs in self.tris:
                f.write(struct.pack('<i', m))
                for c in cs:
                    f.write(struct.pack('<8f', *c))


def build(folder):
    """Writes the lighthouse's top as .tri files into folder (if not there yet); returns {name: (path, spec, shin, smooth)}."""
    out = {'stone': (os.path.join(folder, 'lh_stone.tri'), 0.12, 16), 'wet': (os.path.join(folder, 'lh_wet.tri'), 0.55, 70),
           'iron': (os.path.join(folder, 'lh_iron.tri'), 0.5, 50), 'glass': (os.path.join(folder, 'lh_glass.tri'), 0.9, 120),
           'door': (os.path.join(folder, 'lh_door.tri'), 0.3, 30)}
    if all(os.path.exists(p) for p, _, _ in out.values()):
        return out
    st, wet, iron, glass, door = Mesh(), Mesh(), Mesh(), Mesh(), Mesh()
    BR = st.mat('bricks', tex_bricks())
    PL = st.mat('plaster', tex_plaster())
    CP = st.mat('cap', tex_cap())
    QN = st.mat('quoin', tex_bricks(rows=4, per=1, stone=(176, 176, 170), mortar=(100, 100, 96), seed=21, var=10))
    SL = st.mat('slate', tex_slate())
    FL = wet.mat('slabs', tex_slabs())
    WC = wet.mat('cap', tex_cap(seed=17))
    IR = iron.mat('iron', tex_iron())
    GL = glass.mat('glass', tex_glass())
    DR = door.mat('door', tex_door())
    tx0, tx1, tz0, tz1 = TOWER
    lx0, lx1, lz0, lz1, ltop = LAMP
    # the tower: white walls with grey quoins at its corners, a stone band under the parapet
    st.wall(PL, (tx1, tz0), (tx0, tz0), TOWER_BASE, FLOOR - 0.12, 2.0, shade_foot=1)
    st.wall(PL, (tx0, tz1), (tx1, tz1), TOWER_BASE, FLOOR - 0.12, 2.0, shade_foot=1)
    st.wall(PL, (tx0, tz0), (tx0, tz1), TOWER_BASE, FLOOR - 0.12, 2.0, shade_foot=1)
    st.wall(PL, (tx1, tz1), (tx1, tz0), TOWER_BASE, FLOOR - 0.12, 2.0, shade_foot=1)
    y = TOWER_BASE; k = 0
    while y < FLOOR - 0.12:
        h = min(0.24, FLOOR - 0.12 - y)
        a, b = (0.36, 0.2) if k % 2 == 0 else (0.2, 0.36)
        for (cx, cz, sx, sz) in ((tx0, tz0, 1, 1), (tx1, tz0, -1, 1), (tx0, tz1, 1, -1), (tx1, tz1, -1, -1)):
            xa, xb = sorted((cx - sx * 0.012, cx + sx * a)); za, zb = sorted((cz - sz * 0.012, cz + sz * b))
            st.box(QN, (xa, y + 0.01, za), (xb, y + h - 0.01, zb), 0.5, faces='nsew')
        y += 0.25; k += 1
    st.box(CP, (tx0 - 0.04, FLOOR - 0.14, tz0 - 0.04), (tx1 + 0.04, FLOOR + 0.0, tz1 + 0.04), 0.6, faces='nsewb')
    # the walkway's floor (wet), round the lamp room
    wet.flat(FL, tx0 + WALL, lx0, tz0 + WALL, tz1 - WALL, FLOOR, 1.0)
    wet.flat(FL, lx0, tx1 - WALL, lz1, tz1 - WALL, FLOOR, 1.0)
    # the parapets: grey brick, a stone cap
    ph = PARAPET_TOP - 0.05
    def parapet(x0, x1, z0, z1, faces):
        st.box(BR, (x0, FLOOR, z0), (x1, ph, z1), 1.0, faces=faces, shade_foot=0.7)
        wet.box(WC, (x0 - 0.025, ph, z0 - 0.025), (x1 + 0.025, PARAPET_TOP, z1 + 0.025), 0.6, faces='nsewtb')
    parapet(tx0, lx0, tz0, tz0 + WALL, 'nsew')                 # north
    parapet(tx0, tx0 + WALL, tz0 + WALL, tz1 - WALL, 'nsew')   # west
    parapet(tx0, tx1, tz1 - WALL, tz1, 'nsew')                 # south
    parapet(tx1 - WALL, tx1, lz1, tz1 - WALL, 'nsew')          # east, by the lamp room
    # the lamp room: grey brick; its door on the west face, in a stone frame, set back
    dz0, dz1, dtop = DOOR
    rec = 0.07
    st.wall(BR, (lx0, lz0), (lx0, dz0 - 0.06), FLOOR, ltop, 1.0, u0=lz0, shade_foot=0.7)
    st.wall(BR, (lx0, dz1 + 0.06), (lx0, lz1), FLOOR, ltop, 1.0, u0=dz1 + 0.06, shade_foot=0.7)
    st.wall(BR, (lx0, dz0 - 0.06), (lx0, dz1 + 0.06), dtop + 0.08, ltop, 1.0, u0=dz0 - 0.06)
    st.box(CP, (lx0 - 0.03, FLOOR, dz0 - 0.08), (lx0 + 0.0, dtop + 0.1, dz0 - 0.0), 0.5, faces='nsewt')          # the frame's jambs
    st.box(CP, (lx0 - 0.03, FLOOR, dz1 + 0.0), (lx0 + 0.0, dtop + 0.1, dz1 + 0.08), 0.5, faces='nsewt')
    st.box(CP, (lx0 - 0.03, dtop, dz0 - 0.08), (lx0 + 0.0, dtop + 0.1, dz1 + 0.08), 0.5, faces='nsewtb')         # its lintel
    st.wall(CP, (lx0, dz0), (lx0 + rec, dz0), FLOOR, dtop, 0.5)                                                   # the reveal
    st.wall(CP, (lx0 + rec, dz1), (lx0, dz1), FLOOR, dtop, 0.5)
    st.flat(CP, lx0, lx0 + rec, dz0, dz1, dtop, 0.5, down=True)
    mid = (dz0 + dz1) / 2
    door.quad(DR, [(lx0 + rec, FLOOR, dz1), (lx0 + rec, FLOOR, mid), (lx0 + rec, dtop, mid), (lx0 + rec, dtop, dz1)], [(0, 1), (1, 1), (1, 0), (0, 0)])
    door.quad(DR, [(lx0 + rec, FLOOR, mid), (lx0 + rec, FLOOR, dz0), (lx0 + rec, dtop, dz0), (lx0 + rec, dtop, mid)], [(1, 1), (0, 1), (0, 0), (1, 0)])
    st.wall(BR, (lx1, lz1), (lx1, lz0), FLOOR, ltop, 1.0)      # east
    st.wall(BR, (lx1, lz0), (lx0, lz0), FLOOR, ltop, 1.0)      # north
    st.wall(BR, (lx0, lz1), (lx1, lz1), FLOOR, ltop, 1.0, shade_foot=0.7)   # south
    # the gallery's deck over it: a band of stone, plaster under it, its railing; the lantern on it
    gx0, gx1, gz0, gz1, gy0, gy1 = GALLERY
    st.box(BR, (gx0, gy0, gz0), (gx1, gy1 - 0.1, gz1), 1.0, faces='nsew')
    st.flat(PL, gx0, gx1, gz0, gz1, gy0, 2.0, down=True)
    st.box(CP, (gx0 - 0.05, gy1 - 0.1, gz0 - 0.05), (gx1 + 0.05, gy1, gz1 + 0.05), 0.6, faces='nsewtb')
    def bar(a, b, r=0.018):
        (ax, ay, az), (bx, by, bz) = a, b
        lo = (min(ax, bx) - r, min(ay, by) - r, min(az, bz) - r); hi = (max(ax, bx) + r, max(ay, by) + r, max(az, bz) + r)
        iron.box(IR, lo, hi, 1.0)
    corners = [(gx0 - 0.02, gz0 - 0.02), (gx1 + 0.02, gz0 - 0.02), (gx1 + 0.02, gz1 + 0.02), (gx0 - 0.02, gz1 + 0.02)]
    for (ax, az), (bx, bz) in zip(corners, corners[1:] + corners[:1]):
        L = math.hypot(bx - ax, bz - az); n = max(2, int(L / 0.28))
        for i in range(n):
            t = i / n
            px, pz = ax + (bx - ax) * t, az + (bz - az) * t
            bar((px, gy1, pz), (px, gy1 + 0.42, pz), 0.014)
        bar((ax, gy1 + 0.42, az), (bx, gy1 + 0.42, bz), 0.02)
        bar((ax, gy1 + 0.2, az), (bx, gy1 + 0.2, bz), 0.012)
    cx, cz, ap, b0, g0, g1, apex = LANTERN
    R = ap / math.cos(math.pi / 8)
    ring = [(cx + R * math.cos(math.pi / 8 + i * math.pi / 4), cz + R * math.sin(math.pi / 8 + i * math.pi / 4)) for i in range(8)]
    for a, b in zip(ring, ring[1:] + ring[:1]):
        st.wall(BR, b, a, b0, g0, 1.0)
        glass.wall(GL, b, a, g0, g1, g1 - g0)
        iron.wall(IR, b, a, g1, g1 + 0.06, 1.0)
    Rr = R * 1.18
    roof = [(cx + Rr * math.cos(math.pi / 8 + i * math.pi / 4), cz + Rr * math.sin(math.pi / 8 + i * math.pi / 4)) for i in range(8)]
    for (ax, az), (bx, bz) in zip(roof, roof[1:] + roof[:1]):
        L = math.hypot(bx - ax, bz - az)
        sl = math.hypot(Rr, apex - g1)
        st.quad(SL, [(bx, g1 + 0.06, bz), (ax, g1 + 0.06, az), (cx + (ax - cx) * 0.02, apex, cz + (az - cz) * 0.02), (cx + (bx - cx) * 0.02, apex, cz + (bz - cz) * 0.02)],
                [(0, sl / 0.8), (L / 0.8, sl / 0.8), (L / 0.8 * 0.52, 0), (L / 0.8 * 0.48, 0)])
    st.write(out['stone'][0]); wet.write(out['wet'][0]); iron.write(out['iron'][0]); glass.write(out['glass'][0]); door.write(out['door'][0])
    return out


def island_without_top(src, dst):
    """The island (Export/'s .tri, game units) less the lighthouse above its base -- film 2 builds that itself."""
    import sys
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
    from scenelib import read_tri, write_tri_raw
    mats, tris = read_tri(src)
    v = tris['v'][:, :, :3]
    c = v.mean(1) / 1000.0
    x = c[:, 0] - ORIGIN[0]; z = c[:, 2] - ORIGIN[2]; y = c[:, 1]
    tx0, tx1, tz0, tz1 = TOWER
    cut = (x > tx0 - 0.4) & (x < tx1 + 0.4) & (z > tz0 - 0.5) & (z < tz1 + 0.4) & (y > TOWER_BASE + 0.05)
    write_tri_raw(dst, mats, tris[~cut])
    return int(cut.sum())
