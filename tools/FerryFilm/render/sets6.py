"""Sets of the opening film (tools/OpeningFilm/film6.py): the title's sign, Twinsen's carport, the far workshop, and the rough
places of the animatic. Film units as the other films': the game's / 1000, y up."""
import math
import os
import numpy as np
from scenelib import *

FONT = os.environ.get('OPENINGFILM_FONT', 'C:/Windows/Fonts/impact.ttf')     # the mod's title is set in Impact (LBRA's make_art.ps1)
SLANT = 0.18                                                                 # ... leaning forward by this much, as there


# ---------------------------------------------------------------- lettering
def text_mask(text, px, slant=SLANT, track=0):
    """The word as a mask (rows from the top), leaning forward as the mod's title does."""
    from PIL import Image, ImageDraw, ImageFont
    font = ImageFont.truetype(FONT, px)
    l, t, r, b = font.getbbox(text)
    w = r - l + track * (len(text) - 1)
    pad = px // 3
    im = Image.new('L', (w + 2 * pad + int(px * slant), b - t + 2 * pad), 0)
    d = ImageDraw.Draw(im)
    if track:
        x = pad - l
        for ch in text:
            d.text((x, pad - t), ch, 255, font=font); x += font.getlength(ch) + track
    else:
        d.text((pad - l, pad - t), text, 255, font=font)
    a = np.asarray(im) > 127
    h = a.shape[0]
    out = np.zeros_like(a)
    for y in range(h):                       # the shear: a row moves along by how high it is over the bottom
        sh = int(round((h - 1 - y) * slant))
        if sh:
            out[y, sh:] = a[y, :a.shape[1] - sh]
        else:
            out[y] = a[y]
    ys, xs = np.where(out)
    return out[ys.min() - 2:ys.max() + 3, xs.min() - 2:xs.max() + 3]


def inset(mask, n):
    """How deep each cell lies inside the mask, in cells, up to n (0 outside)."""
    d = np.zeros(mask.shape, np.int32)
    cur = mask.copy()
    for i in range(n):
        d += cur
        p = np.pad(cur, 1)
        if i % 2 == 0:
            cur = cur & p[:-2, 1:-1] & p[2:, 1:-1] & p[1:-1, :-2] & p[1:-1, 2:]
        else:
            cur = cur & p[:-2, 1:-1] & p[2:, 1:-1] & p[1:-1, :-2] & p[1:-1, 2:] & p[:-2, :-2] & p[:-2, 2:] & p[2:, :-2] & p[2:, 2:]
    return d


def letters_mesh(path, text, height, depth, bevel=5, px=150, top=(255, 236, 120), bottom=(240, 128, 20), side=None, track=0):
    """A word in relief as a triangle file: its face (z = 0, toward -z... the viewer) with a bevelled edge, its sides back to
    z = depth. x from 0, y from 0 up to about `height`. The face's colour runs from `top` to `bottom`; returns its width."""
    m = text_mask(text, px, track=track)
    H, W = m.shape
    d = inset(m, bevel)
    u = height / px                                  # a cell's size
    zf = np.where(d > 0, -depth * 0.0 - (np.minimum(d, bevel) - 1) / max(1, bevel - 1) * (bevel * u * 0.6), 0.0)   # the face's rise
    tris = []
    sidec = side if side is not None else tuple(int(c * 0.55) for c in bottom)

    def P(x, y, z):
        return (x * u, (H - 1 - y) * u, z)

    def col(y):
        t = y / (H - 1)
        return tuple(((top[k] + (bottom[k] - top[k]) * t) / 255.0) ** 1.0 for k in range(3))
    quad = (d[:-1, :-1] > 0) & (d[:-1, 1:] > 0) & (d[1:, :-1] > 0) & (d[1:, 1:] > 0)
    flat = quad & (d[:-1, :-1] >= bevel) & (d[:-1, 1:] >= bevel) & (d[1:, :-1] >= bevel) & (d[1:, 1:] >= bevel)
    out = []        # (material, [(x, y, z, r, g, b) * 3])

    def add(mat, a, b, c):
        out.append((mat, a, b, c))
    zt = float(zf.min())
    for y in range(H - 1):
        x = 0
        row = flat[y]
        while x < W - 1:
            if row[x]:
                x1 = x
                while x1 < W - 1 and row[x1]:
                    x1 += 1
                c0, c1 = col(y), col(y + 1)
                a, b, c, e = P(x, y, zt) + c0, P(x1, y, zt) + c0, P(x1, y + 1, zt) + c1, P(x, y + 1, zt) + c1
                add(0, a, b, c); add(0, a, c, e)
                x = x1
            else:
                x += 1
    ys, xs = np.where(quad & ~flat)
    for y, x in zip(ys, xs):
        c0, c1 = col(y), col(y + 1)
        a, b, c, e = P(x, y, zf[y, x]) + c0, P(x + 1, y, zf[y, x + 1]) + c0, P(x + 1, y + 1, zf[y + 1, x + 1]) + c1, P(x, y + 1, zf[y + 1, x]) + c1
        add(0, a, b, c); add(0, a, c, e)
    # the sides: every edge of the face that has no face beyond it, taken back to the wall
    q = np.pad(quad, 1)
    sc = tuple(c / 255.0 for c in sidec)
    for y, x in zip(*np.where(quad)):
        for dy, dx, e0, e1 in ((-1, 0, (x, y), (x + 1, y)), (1, 0, (x + 1, y + 1), (x, y + 1)), (0, -1, (x, y + 1), (x, y)), (0, 1, (x + 1, y), (x + 1, y + 1))):
            if not q[y + 1 + dy, x + 1 + dx]:
                a, b = P(e0[0], e0[1], 0.0) + sc, P(e1[0], e1[1], 0.0) + sc
                c, e = P(e1[0], e1[1], depth) + sc, P(e0[0], e0[1], depth) + sc
                add(0, a, b, c); add(0, a, c, e)
    import struct
    with open(path, 'wb') as f:
        f.write(b'TRI1'); f.write(struct.pack('<i', 1)); f.write(struct.pack('<3B2i', 255, 255, 255, 0, 0))
        f.write(struct.pack('<i', len(out)))
        for mat, a, b, c in out:
            f.write(struct.pack('<i', mat))
            for p in (a, b, c):
                f.write(struct.pack('<8f', p[0], p[1], p[2], 0, 0, p[3], p[4], p[5]))
    return (W - 1) * u, len(out)


# ---------------------------------------------------------------- relief as triangles
def _write_grid(path, X, Y, Z, C, flip=False):
    """A grid of points (arrays n x m) with a colour each (n x m x 3, 0..1) as a triangle file, one white material."""
    import struct
    n, m = X.shape
    P = np.stack([X, Y, Z, np.zeros_like(X), np.zeros_like(X), C[:, :, 0], C[:, :, 1], C[:, :, 2]], -1).astype('<f4')
    a, b, c, d = P[:-1, :-1], P[:-1, 1:], P[1:, 1:], P[1:, :-1]
    t1 = np.stack([a, b, c], 2).reshape(-1, 24); t2 = np.stack([a, c, d], 2).reshape(-1, 24)
    tr = np.concatenate([t1, t2], 0)
    rec = np.zeros(len(tr), np.dtype([('m', '<i4'), ('v', '<f4', 24)]))
    rec['v'] = tr
    with open(path, 'wb') as f:
        f.write(b'TRI1'); f.write(struct.pack('<i', 1)); f.write(struct.pack('<3B2i', 255, 255, 255, 0, 0))
        f.write(struct.pack('<i', len(rec))); f.write(rec.tobytes())
    return len(rec)


def _voronoi(U, V, cell, seed, jitter=0.8):
    """For each point: the distance to its nearest and second nearest seeds (one a cell, jittered), and the nearest's number."""
    gu, gv = np.floor(U / cell).astype(np.int64), np.floor(V / cell).astype(np.int64)
    f1 = np.full(U.shape, 1e9); f2 = np.full(U.shape, 1e9); ident = np.zeros(U.shape, np.int64)
    for du in (-1, 0, 1):
        for dv in (-1, 0, 1):
            cu, cv = gu + du, gv + dv
            h = ((cu * 73856093) ^ (cv * 19349663) ^ (seed * 83492791)) & 0x7fffffff
            r1 = (((h * 1103515245 + 12345) >> 8) & 0xffff) / 65535.0
            r2 = (((h * 69069 + 987654321) >> 6) & 0xffff) / 65535.0
            su = (cu + 0.5 + (r1 - 0.5) * jitter) * cell; sv = (cv + 0.5 + (r2 - 0.5) * jitter) * cell
            d = np.hypot((U - su), (V - sv) * 1.25)
            closer = d < f1
            f2 = np.where(closer, f1, np.minimum(f2, d)); ident = np.where(closer, h & 0xffff, ident); f1 = np.where(closer, d, f1)
    return f1, f2, ident


def _vnoise(U, V, scale, seed):
    """Smooth value noise 0..1."""
    u, v = U / scale, V / scale
    iu, iv = np.floor(u).astype(np.int64), np.floor(v).astype(np.int64)
    fu, fv = u - iu, v - iv
    fu = fu * fu * (3 - 2 * fu); fv = fv * fv * (3 - 2 * fv)

    def h(a, b):
        x = (a * 374761393 + b * 668265263 + seed * 1274126177) & 0xffffffff
        x = ((x ^ (x >> 13)) * 1274126177) & 0xffffffff
        return ((x ^ (x >> 16)) & 0xffff) / 65535.0
    return (h(iu, iv) * (1 - fu) + h(iu + 1, iv) * fu) * (1 - fv) + (h(iu, iv + 1) * (1 - fu) + h(iu + 1, iv + 1) * fu) * fv


def stone_wall(path, x0, x1, height, step=0.012, cell=0.12, seed=3, stone=((58, 60, 68), (112, 108, 102)), mortar=(150, 144, 128)):
    """A wall of rounded flint cobbles in pale mortar, as the island's houses have: x x0..x1, y 0..height, its face toward +z
    (pieces made with different steps join: the stones are placed by x and y)."""
    nu, nv = int((x1 - x0) / step) + 1, int(height / step) + 1
    U, V = np.meshgrid(np.linspace(x0, x1, nu), np.linspace(0, height, nv))
    f1, f2, ident = _voronoi(U + 0.03 * _vnoise(U, V, 0.21, seed + 2), V + 0.03 * _vnoise(U, V, 0.17, seed + 3), cell, seed, jitter=0.62)
    edge = np.clip((f2 - f1) / (cell * 0.30), 0, 1)
    bulge = edge * (2 - edge)
    z = 0.020 * bulge * (0.7 + 0.6 * (ident % 7) / 7.0) + 0.003 * _vnoise(U, V, 0.03, seed)
    tone = (ident % 97) / 96.0
    lo, hi = np.array(stone[0]) / 255.0, np.array(stone[1]) / 255.0
    col = lo[None, None, :] + (hi - lo)[None, None, :] * tone[:, :, None]
    col = col * (0.82 + 0.36 * _vnoise(U, V, 0.025, seed + 5))[:, :, None]
    mo = (np.array(mortar) / 255.0)[None, None, :] * (0.85 + 0.3 * _vnoise(U, V, 0.05, seed + 9))[:, :, None]
    w = np.clip(edge * 3.0 - 0.3, 0, 1)[:, :, None]
    w = w * w * (3 - 2 * w)
    col = (mo * (1 - w) + col * w) ** 2.2          # (the renderer takes a corner's colour as light: linear)
    return _write_grid(path, U, V, z, col)


def ground_mesh(path, x0, x1, z0, z1, step=0.04, seed=11, base=(104, 72, 52), dark=(70, 48, 36), stains=()):
    """Trodden earth, the island's brown: a little uneven, darker in patches; stains [(x, z, radius)] of oil."""
    nx, nz = int((x1 - x0) / step) + 1, int((z1 - z0) / step) + 1
    X, Z = np.meshgrid(np.linspace(x0, x1, nx), np.linspace(z0, z1, nz))
    n1 = _vnoise(X, Z, 0.6, seed); n2 = _vnoise(X, Z, 0.13, seed + 1); n3 = _vnoise(X, Z, 0.045, seed + 2)
    Y = 0.03 * (n1 - 0.5) + 0.012 * (n2 - 0.5) + 0.006 * (n3 - 0.5)
    b, d = np.array(base) / 255.0, np.array(dark) / 255.0
    w = np.clip(0.5 + 0.9 * (n1 - 0.5) + 0.5 * (n2 - 0.5), 0, 1)[:, :, None]
    col = d[None, None] * (1 - w) + b[None, None] * w
    col = col * (0.85 + 0.3 * n3)[:, :, None]
    for sx, sz, r in stains:
        k = np.clip(1.25 - np.hypot(X - sx, Z - sz) / r - 0.5 * n2, 0, 1)[:, :, None]
        col = col * (1 - 0.85 * k)
    return _write_grid(path, X, Y, Z, col ** 2.2)


def thatch_mesh(path, length, run, rise, step=0.03, seed=5, top=(214, 184, 110), low=(150, 118, 62)):
    """A slope of thatch: x 0..length, from (y 0, z 0) up to (y rise, z -run), its reeds running down the slope."""
    slope = math.hypot(run, rise)
    nu, nv = int(length / step) + 1, int(slope / step) + 1
    U, V = np.meshgrid(np.linspace(0, length, nu), np.linspace(0, slope, nv))
    reed = _vnoise(U, V * 0.08, 0.02, seed)
    layer = (V / 0.34) % 1.0
    h = 0.02 * reed + 0.03 * layer
    nrm = np.array([0, run, rise]) / slope
    Y = V / slope * rise + nrm[1] * h; Z = -V / slope * run + nrm[2] * h
    a, b = np.array(top) / 255.0, np.array(low) / 255.0
    w = (0.35 + 0.65 * reed)[:, :, None]
    col = (b[None, None] * (1 - w) + a[None, None] * w) * (0.72 + 0.28 * layer)[:, :, None]
    return _write_grid(path, U, Y, Z, col ** 2.2)


def set_materials(s):
    m = s.mat
    m('timber', srgb(94, 60, 38), 0.12, 12)
    m('timber_dark', srgb(58, 38, 26), 0.1, 10)
    m('plank_a', srgb(70, 46, 30), 0.15, 14)
    m('plank_b', srgb(60, 40, 27), 0.15, 14)
    m('plank_c', srgb(78, 52, 33), 0.15, 14)
    m('strap', srgb(30, 30, 34), 0.6, 40)
    m('asphalt', srgb(34, 34, 38), 0.5, 40)
    m('kerb_red', srgb(176, 36, 32), 0.3, 30)
    m('kerb_white', srgb(226, 224, 214), 0.3, 30)
    m('pole', srgb(150, 152, 160), 0.8, 60)
    m('thatch', srgb(206, 176, 100), 0.05, 8)
    m('thatch_under', srgb(120, 96, 56), 0.05, 8)
    m('shutter', srgb(46, 130, 112), 0.25, 20)
    m('frame_gold', srgb(190, 150, 70), 0.3, 30)
    m('pane', (2.6, 1.7, 0.75), 0, 1, flags=GLOW)
    m('pane_dark', srgb(14, 20, 34), 1.0, 120, refl=0.4)
    m('pot_clay', srgb(170, 96, 60), 0.15, 14)
    m('leaf', srgb(52, 110, 50), 0.2, 16)
    m('flower', srgb(210, 60, 70), 0.2, 16)
    m('fence', srgb(222, 220, 206), 0.2, 20)
    m('pegboard', srgb(150, 110, 70), 0.1, 10)
    m('bench_top', srgb(132, 92, 54), 0.2, 20)
    m('bench_leg', srgb(84, 56, 34), 0.12, 12)
    m('conc', srgb(92, 92, 96), 0.1, 10)
    m('conc_dark', srgb(52, 52, 58), 0.1, 10)
    m('lamp_shade', srgb(40, 60, 52), 0.5, 40)
    m('bulb', (9.0, 7.6, 4.6), 0, 1, flags=GLOW)
    m('bulb_dim', (0.5, 0.36, 0.16), 0, 1, flags=GLOW)


# ---------------------------------------------------------------- the title
TITLE_SCALE = 1.0


def title_meshes(assets):
    """The sign's two words, made once: 'Little Big Racing' in the title's gold, 'ADVENTURE' in its white."""
    a, b = os.path.join(assets, 'title_gold.tri'), os.path.join(assets, 'title_white.tri')
    meta = os.path.join(assets, 'title_widths.txt')
    if not (os.path.exists(a) and os.path.exists(b) and os.path.exists(meta)):
        w1, _ = letters_mesh(a, 'Little Big Racing', 1.0, 0.17, bevel=6, px=170)
        w2, _ = letters_mesh(b, 'ADVENTURE', 0.40, 0.11, bevel=4, px=110, top=(250, 250, 255), bottom=(196, 204, 230), side=(70, 80, 120), track=7)
        open(meta, 'w').write('%f %f' % (w1, w2))
    w1, w2 = (float(v) for v in open(meta).read().split())
    return a, w1, b, w2


def title_set(s, assets, t, flags=True):
    """The wall of dark planks with the mod's name on it in relief, a kerb at its foot, a chequered flag either side. The
    wall's face is z = 0, toward +z; the ground y = 0."""
    for i in range(-16, 16):
        x = (i + 0.5) * 0.46
        h = 2.6
        s.box('planks', ('plank_a', 'plank_b', 'plank_c')[(i * 7 + (i // 3)) % 3], (x, h, -0.05 - 0.008 * ((i * 5) % 3)), (0.222, h, 0.04), rnd=0.012)
    for y in (0.62, 3.25):
        s.box('straps', 'strap', (0, y, 0.0), (7.4, 0.07, 0.014), rnd=0.008)
        for i in range(-16, 16):
            s.sphere('straps', 'strap', ((i + 0.5) * 0.46, y, 0.016), 0.022, k=0.004)
    s.box('ground', 'asphalt', (0, -0.5, 6), (16, 0.5, 14), rnd=0.0)
    for i in range(-14, 14):
        s.box('kerb', 'kerb_red' if i % 2 else 'kerb_white', ((i + 0.5) * 0.55, 0.05, 0.22), (0.27, 0.06, 0.2), rnd=0.02)
    a, w1, b, w2 = title_meshes(assets)
    flipz = np.diag([1.0, 1.0, -1.0, 1.0])
    k = TITLE_SCALE
    s.mesh(a, T(-w1 * k / 2, 1.78, 0.17 * k) @ Sc(k) @ flipz, smooth_deg=50, spec=0.9, shin=50)
    s.mesh(b, T(-w2 * k / 2 + 0.14, 1.06, 0.11 * k) @ Sc(k) @ flipz, smooth_deg=50, spec=0.7, shin=50)
    if flags:
        import models6 as M6
        for sx in (-1, 1):
            f = os.path.join(assets, 'tmp_flag_%d_%04d.tri' % (sx, int(round(t * 15))))
            M6.flag_mesh(f, t + (0.7 if sx > 0 else 0.0), w=0.95, h=0.62, wave=0.55)
            base = vec(3.72 * sx, 1.25, 0.05); tip = vec(4.0 * sx, 3.0, 0.42)
            s.capsule('flagpole', 'pole', base, tip, 0.018)
            s.sphere('flagpole', 'gold', tip, 0.035)
            d = unit(tip - base)
            m = np.eye(4); m[:3, 1] = d; m[:3, 0] = unit(np.cross(d, vec(0, 0, 1))) * sx; m[:3, 2] = np.cross(m[:3, 0], m[:3, 1]); m[:3, 3] = tip - d * 0.68
            s.mesh(f, m, smooth_deg=40, spec=0.1, shin=10)
            s.tmp_files = getattr(s, 'tmp_files', []) + [f]


# ---------------------------------------------------------------- 2. Twinsen's carport
# The house's long wall is z = 0, its face toward +z; x runs along it (the glide's way), the ground is y = 0. After the game's
# (scene 49): flint cobbles in pale mortar between dark timbers, a thatched roof, a lean-to on posts beside the house with the
# buggy under it, a green-shuttered window.
WALL_X0, WALL_X1, EAVES = -4.2, 10.2, 2.4
PORT_X0, PORT_X1, PORT_Z = 1.3, 9.7, 3.6
CAR_AT = (6.75, 0.0, 1.25)
PEG_Y = 1.36
FINE_X0, FINE_X1 = 1.2, 5.7        # (the wall the glide passes close to: its stones made finer)
BENCH_X, BENCH_H = 4.42, 0.78


def carport_meshes(assets):
    wall = os.path.join(assets, 'port_wall.tri'); ground = os.path.join(assets, 'port_ground.tri')
    roof = os.path.join(assets, 'port_roof.tri'); lean = os.path.join(assets, 'port_lean.tri')
    if not os.path.exists(wall):
        stone_wall(wall, WALL_X0, FINE_X0, EAVES, step=0.02)
        stone_wall(wall[:-4] + '_fine.tri', FINE_X0, FINE_X1, EAVES, step=0.009)
        stone_wall(wall[:-4] + '_east.tri', FINE_X1, WALL_X1, EAVES, step=0.02)
    if not os.path.exists(ground):
        ground_mesh(ground, -8, 14, -0.2, 12, step=0.05, stains=((6.3, 1.5, 0.35), (6.9, 1.1, 0.28), (5.9, 2.2, 0.16), (7.3, 1.9, 0.12)))
    if not os.path.exists(roof):
        thatch_mesh(roof, WALL_X1 - WALL_X0 + 0.6, 2.9, 1.75)
    if not os.path.exists(lean):
        thatch_mesh(lean, PORT_X1 - PORT_X0, PORT_Z + 0.25, 0.5, seed=8)
    return wall, ground, roof, lean


def window(s, x, y, w=0.9, h=0.8, lit=1.0, name='win'):
    """A window in the wall at z = 0: its frame, four panes (alight or dark), green shutters folded back either side."""
    pane = 'pane' if lit > 0.5 else 'pane_dark'
    s.box(name + '_pane', pane, (x, y, 0.03), (w / 2, h / 2, 0.012), rnd=0.002)
    fr = 0.035
    for dx in (-w / 2, w / 2):
        s.box(name, 'frame_gold', (x + dx, y, 0.035), (fr, h / 2 + fr, 0.035), rnd=0.008)
    for dy in (-h / 2, h / 2):
        s.box(name, 'frame_gold', (x, y + dy, 0.035), (w / 2 + fr, fr, 0.035), rnd=0.008)
    s.box(name, 'frame_gold', (x, y, 0.03), (0.016, h / 2, 0.02), rnd=0.004)
    s.box(name, 'frame_gold', (x, y, 0.03), (w / 2, 0.016, 0.02), rnd=0.004)
    s.box(name, 'timber', (x, y - h / 2 - 0.07, 0.06), (w / 2 + 0.1, 0.03, 0.07), rnd=0.01)
    for sx in (-1, 1):
        cx = x + sx * (w / 2 + fr + w / 4 + 0.01)
        s.box(name + '_sh', 'shutter', (cx, y, 0.045), (w / 4, h / 2 + 0.02, 0.016), rnd=0.008)
        for j in range(7):
            s.box(name + '_sh', 'shutter', (cx, y - h / 2 + 0.08 + j * (h - 0.12) / 6, 0.062), (w / 4 - 0.03, 0.022, 0.012), rot=Rx(-25), rnd=0.004)


def flower_pot(s, at, name='pot6', r=0.16):
    x, y, z = at
    s.ccone(name, 'pot_clay', (x, y, z), (x, y + r * 1.1, z), r * 0.7, r, rnd=0.01)
    rg = np.random.default_rng(int(abs(x * 100)) + 3)
    for i in range(9):
        a = rg.random() * 6.28; d = rg.random() * r * 0.8
        p = (x + d * math.cos(a), y + r * 1.25 + rg.random() * r * 0.5, z + d * math.sin(a))
        s.ellipsoid(name + '_leaf', 'leaf', p, (r * 0.5, r * 0.3, r * 0.5), k=0.03)
        if i % 3 == 0:
            s.sphere(name + '_fl', 'flower', (p[0], p[1] + r * 0.3, p[2] + r * 0.2), r * 0.17)


def carport(s, assets, lit_window=1.0, car=True, props=True, gloves=True, buckets=None, t=0.0, far=True):
    """The whole set. buckets: [(x, z, fill, ripple)] under the roof's leaks (the rain's shot)."""
    import models as M
    import models6 as M6
    wall, ground, roof, lean = carport_meshes(assets)
    for w in (wall, wall[:-4] + '_fine.tri', wall[:-4] + '_east.tri'):
        s.mesh(w, np.eye(4), smooth_deg=60, spec=0.06, shin=10)
    s.mesh(ground, np.eye(4), smooth_deg=60, spec=0.02, shin=8)
    s.mesh(roof, T(WALL_X0 - 0.3, EAVES + 0.02, 0.35), smooth_deg=50, spec=0.03, shin=8)
    # the wall's timbers, the plate under the eaves
    for x in (WALL_X0 + 0.1, -1.95, PORT_X0 + 0.15, 5.3, PORT_X1 - 0.3):
        s.box('timbers', 'timber_dark', (x, EAVES / 2, 0.02), (0.085, EAVES / 2, 0.05), rnd=0.012)
    s.box('timbers', 'timber_dark', ((WALL_X0 + WALL_X1) / 2, EAVES - 0.07, 0.03), ((WALL_X1 - WALL_X0) / 2, 0.08, 0.07), rnd=0.012)
    s.box('eaves', 'thatch_under', ((WALL_X0 + WALL_X1) / 2, EAVES + 0.03, 0.14), ((WALL_X1 - WALL_X0) / 2 + 0.3, 0.035, 0.24), rnd=0.02)
    window(s, -0.8, 1.38, lit=lit_window)
    if lit_window > 0.5:
        s.lamp(vec(-0.8, 1.38, 0.35), vec(2.4, 1.5, 0.6) * lit_window, radius=0.2, rng=0.9, shadow=False)
    flower_pot(s, (-1.75, 0.0, 0.35), 'pot_a', 0.17)
    flower_pot(s, (0.2, 0.0, 0.30), 'pot_b', 0.13)
    # the lean-to: its thatch from the wall down to the beam on its posts, rafters under it
    y0, y1 = EAVES - 0.12, EAVES - 0.62
    s.mesh(lean, T(PORT_X0, y1 + 0.06, PORT_Z + 0.2), smooth_deg=50, spec=0.03, shin=8)
    rise = (y0 - y1) / PORT_Z
    n = 15
    for i in range(n):
        x = PORT_X0 + 0.12 + i * (PORT_X1 - PORT_X0 - 0.24) / (n - 1)
        s.capsule('rafters', 'timber', (x, y0 - 0.02, 0.05), (x, y1 - 0.02, PORT_Z + 0.1), 0.04)
    s.box('lean_under', 'thatch_under', ((PORT_X0 + PORT_X1) / 2, (y0 + y1) / 2 + 0.035, PORT_Z / 2 + 0.1),
          ((PORT_X1 - PORT_X0) / 2, 0.012, math.hypot(PORT_Z, y0 - y1) / 2 + 0.1), rot=Rx(math.degrees(math.atan(rise))), rnd=0.004)
    s.box('port_beam', 'timber_dark', ((PORT_X0 + PORT_X1) / 2, y1 - 0.12, PORT_Z - 0.1), ((PORT_X1 - PORT_X0) / 2, 0.07, 0.07), rnd=0.015)
    for x in (PORT_X0 + 0.1, 5.4, PORT_X1 - 0.1):
        s.box('port_posts', 'timber_dark', (x, (y1 - 0.12) / 2, PORT_Z - 0.1), (0.075, (y1 - 0.12) / 2, 0.075), rnd=0.015)
        s.capsule('port_posts', 'timber', (x, y1 - 0.5, PORT_Z - 0.1), (x + 0.38, y1 - 0.16, PORT_Z - 0.1), 0.035)
        s.capsule('port_posts', 'timber', (x, y1 - 0.5, PORT_Z - 0.1), (x - 0.38, y1 - 0.16, PORT_Z - 0.1), 0.035)
    if props:
        # a rail of pegs by the door's side: the medallion (a cobweb on it), a sun hat; his rod leant in the corner
        s.box('pegrail', 'timber', (2.45, PEG_Y - 0.01, 0.045), (0.62, 0.05, 0.022), rnd=0.01)
        M6.medallion(s, (2.12, PEG_Y, 0.07))
        M6.cobweb(s, (2.12, PEG_Y + 0.012, 0.12), (1.96, PEG_Y + 0.03, 0.07), (2.07, PEG_Y - 0.3, 0.085), name='web_a')
        M6.cobweb(s, (2.14, PEG_Y - 0.01, 0.11), (2.30, PEG_Y + 0.035, 0.07), (2.24, PEG_Y - 0.17, 0.08), name='web_b', strands=4)
        M6.straw_hat(s, (2.72, PEG_Y, 0.07), tilt=6)
        M.rod(s, vec(3.22, 0.02, 0.22), unit(vec(-0.04, 1.0, -0.085)), length=1.75)
        # Zoe's bench: a board of spanners over it (one hook empty), a cup, an oil can, a rag; her toolbox under it
        bx = BENCH_X
        s.box('bench', 'bench_top', (bx, BENCH_H - 0.025, 0.27), (0.84, 0.025, 0.27), rnd=0.01)
        for dx in (-0.76, 0.76):
            for z in (0.06, 0.48):
                s.box('bench', 'bench_leg', (bx + dx, (BENCH_H - 0.05) / 2, z), (0.035, (BENCH_H - 0.05) / 2, 0.035), rnd=0.008)
        s.box('bench', 'bench_leg', (bx, 0.28, 0.27), (0.76, 0.015, 0.24), rnd=0.008)
        s.box('pegboard', 'pegboard', (bx, 1.33, 0.035), (0.72, 0.30, 0.012), rnd=0.008)
        for i, (dx, ln) in enumerate(((-0.56, 0.40), (-0.33, 0.34), (-0.12, 0.29), (0.26, 0.21), (0.43, 0.17))):
            with s.push(T(bx + dx, 1.56, 0.062)):
                s.capsule('hooks', 'steel_dark', (0, 0, -0.02), (0, 0.004, 0.012), 0.005)
                M6.spanner(s, 'spanner%d' % i, ln, tilt=(-2, 1.5, -1, 2, -1.5)[i])
        with s.push(T(bx + 0.07, 1.56, 0.062)):          # (the hook of the one she has with her)
            s.capsule('hooks', 'steel_dark', (0, 0, -0.02), (0, 0.004, 0.012), 0.005)
        # between the bench and the car, what she had by her: an upturned crate with her cup on it, a spare tyre against the
        # wall, the jack
        cx, cz = 5.82, 0.82
        s.box('crate', 'bench_top', (cx, 0.17, cz), (0.21, 0.17, 0.17), rot=Ry(14), rnd=0.012)
        for dy in (0.07, 0.17, 0.27):
            s.box('crate', 'bench_leg', (cx, dy, cz), (0.216, 0.008, 0.176), rot=Ry(14), rnd=0.002)
        M6.cup(s, (cx - 0.03, 0.34, cz + 0.02), turn=-40)
        s.torus('spare_tyre', 'tyre', (5.72, 0.3, 0.2), 0.2, 0.095, rot=Rx(72) @ Rz(6))
        with s.push(T(6.0, 0, 1.42) @ Ry(-25)):
            s.box('jack', 'oilcan', (0, 0.03, 0), (0.16, 0.03, 0.07), rnd=0.01)
            s.capsule('jack', 'steel_dark', (-0.12, 0.06, 0), (0.06, 0.17, 0), 0.016)
            s.capsule('jack', 'steel_dark', (0.12, 0.06, 0), (-0.06, 0.17, 0), 0.016)
            s.cyl('jack', 'steel_dark', (0, 0.17, 0), (0, 0.2, 0), 0.05, rnd=0.006)
            s.capsule('jack', 'steel_dark', (0.14, 0.05, 0), (0.42, 0.2, 0.05), 0.011)
        M6.oil_can(s, (bx - 0.55, BENCH_H, 0.22), turn=200)
        s.ellipsoid('bench_rag', 'rag', (bx + 0.12, BENCH_H + 0.012, 0.33), (0.11, 0.014, 0.075), rot=Ry(20))
        s.ellipsoid('bench_rag', 'rag', (bx + 0.19, BENCH_H + 0.02, 0.29), (0.05, 0.02, 0.06), rot=Ry(-30), k=0.02)
        with s.push(T(bx + 0.2, BENCH_H + 0.024, 0.36) @ Ry(70) @ Rx(90)):
            M6.spanner(s, 'spanner_loose', 0.24)
        M6.toolbox(s, (bx - 0.2, 0.295, 0.27), turn=4)
        with s.push(T(CAR_AT[0] + 0.03, 0, CAR_AT[2] + 0.72) @ Ry(4)):
            M6.creeper(s)
    if car:
        with s.push(T(*CAR_AT) @ Ry(90)):
            M6.buggy(s)
            if gloves:
                s.glove_at = M6.gloves_on_seat(s)
    for k, (x, z, fill, ripple) in enumerate(buckets or ()):
        M6.bucket(s, (x, 0.0, z), fill, name='bucket%d' % k, ripple=ripple)
    if far:
        # the garden's fence beyond the posts
        for i in range(40):
            x = -8 + i * 0.5
            s.box('fence', 'fence', (x, 0.42, 8.6), (0.06, 0.42, 0.025), rnd=0.02)
        for y in (0.3, 0.62):
            s.box('fence', 'fence', (2, y, 8.57), (10.2, 0.04, 0.02), rnd=0.01)


# ---------------------------------------------------------------- 6. the far workshop
LAMP_R = 0.035         # the lamp's size (its shadows' softness): nothing is modelled nearer to it than this
SHOP_CAR = T(0, 0, 0) @ Ry(32)
SHOP_LAMP = (0.35, 1.95, 0.55)
SHOP_FIGURE = (1.55, 0.0, -0.15)


def shop_lamp_at(t):
    """The hanging lamp, swinging a little on its flex: (its bulb's place, the flex's top)."""
    top = np.array([SHOP_LAMP[0], 3.6, SHOP_LAMP[2]])
    a = math.radians(3.2 * math.sin(t * 1.9) + 1.1 * math.sin(t * 3.1 + 1.0)); b = math.radians(1.6 * math.sin(t * 1.3 + 0.5))
    ln = 3.6 - SHOP_LAMP[1]
    return top + np.array([math.sin(a) * ln, -math.cos(a) * math.cos(b) * ln, math.sin(b) * ln]), top


def workshop(s, t, lamp=1.0, sheet=True, figure=None, car=True):
    """A workshop somewhere far off, at night: a concrete floor, shelves and a barred window in the dark behind, one lamp on a
    flex over a long black car, a dust sheet still over its tail. figure: (glint 0..1, head's rise) puts the watcher there --
    black against the window, only his glasses seen."""
    import models6 as M6
    s.box('floor', 'conc', (0, -0.25, 0), (9, 0.25, 9), rnd=0.0)
    for i in range(-3, 4):           # the floor's joints
        s.box('floor_j', 'conc_dark', (i * 1.5, 0.0, 0), (0.012, 0.003, 9), rnd=0.0)
        s.box('floor_j', 'conc_dark', (0, 0.0, i * 1.5), (9, 0.003, 0.012), rnd=0.0)
    s.box('backwall', 'conc_dark', (0, 2.5, -3.6), (9, 2.5, 0.2), rnd=0.0)
    s.box('sidewall', 'conc_dark', (-4.6, 2.5, 0), (0.2, 2.5, 9), rnd=0.0)
    # a tall barred window in the back wall, the night's blue in it
    wx = 1.9
    s.mat('shop_pane', (0.05, 0.085, 0.16), 0, 1, flags=GLOW)
    s.box('shopwin', 'shop_pane', (wx, 2.25, -3.42), (0.62, 0.95, 0.02), rnd=0.0)
    for i in range(-2, 3):
        s.box('shopwin_bars', 'strap', (wx + i * 0.25, 2.25, -3.38), (0.02, 0.97, 0.02), rnd=0.004)
    for y in (1.3, 2.25, 3.2):
        s.box('shopwin_bars', 'strap', (wx, y, -3.37), (0.66, 0.025, 0.025), rnd=0.004)
    s.lamp(vec(wx + 0.4, 2.9, -3.0), vec(0.5, 0.8, 1.5) * 0.75, radius=0.4, rng=2.4, shadow=True)
    # shelves along the back wall: tins, jars, a row of tools
    for y in (0.95, 1.6, 2.25):
        s.box('shelves', 'bench_leg', (-1.7, y, -3.2), (1.6, 0.025, 0.2), rnd=0.008)
    rg = np.random.default_rng(12)
    for y in (0.975, 1.625, 2.275):
        x = -3.1
        while x < -0.2:
            w = 0.07 + 0.08 * rg.random(); h = 0.1 + 0.22 * rg.random()
            s.cyl('tins', ('steel_dark', 'oilcan', 'bucket6', 'strap')[int(rg.random() * 4)], (x + w, y, -3.2), (x + w, y + h, -3.2), w, rnd=0.01)
            x += 2 * w + 0.03 + 0.12 * rg.random()
    for sx in (-3.35, -0.05):
        s.box('shelves', 'bench_leg', (sx, 1.25, -3.2), (0.03, 1.25, 0.2), rnd=0.008)
    # oil drums by the side wall, a tyre against them
    for k, (x, z) in enumerate(((-3.9, -2.6), (-3.85, -1.75), (-3.2, -2.75))):
        s.cyl('drums', 'steel_dark', (x, 0, z), (x, 1.0, z), 0.33, rnd=0.03)
        for y in (0.33, 0.66):
            s.torus('drums', 'steel_dark', (x, y, z), 0.335, 0.016)
    s.torus('tyre_spare', 'tyre', (-3.15, 0.36, -1.7), 0.25, 0.11, rot=Rz(78) @ Rx(12))
    # a chain hoist's hook hanging at the right
    hx, hz = 2.7, -1.2
    for i in range(16):
        s.torus('chain', 'steel_dark', (hx, 3.9 - i * 0.085, hz), 0.03, 0.009, rot=Ry(90 * (i % 2)) @ Rx(90))
    s.torus('hook', 'steel', (hx, 2.47, hz), 0.07, 0.016, rot=Rx(90))
    s.box('hook', 'steel', (hx - 0.07, 2.52, hz), (0.05, 0.05, 0.03), rnd=0.0, op=SUB)
    # the lamp: a flex, an enamel shade, the bulb in it
    bulb, top = shop_lamp_at(t)
    d = unit(bulb - top)
    # the shade: an enamel dome about the lamp, its rim what bounds the pool of light on the floor
    c = bulb - d * 0.06
    s.capsule('flex', 'strap', top, c - d * 0.25, 0.008)
    s.sphere('shade', 'lamp_shade', c, 0.265)
    s.sphere('shade', 'lamp_shade', c, 0.245, op=SUB)
    s.box('shade', 'lamp_shade', c + d * (0.13 + 0.6), (0.7, 0.6, 0.7), rot=M6._axis_rot(d), rnd=0.0, op=SUB)
    s.cyl('shade_cap', 'strap', c - d * 0.29, c - d * 0.25, 0.04, rnd=0.008)
    # (no bulb is modelled: anything nearer the lamp than its own size stands in every shadow ray's end, and what it hides
    # changes with the ray's last step -- rings over the whole pool. The dome's lit inside is the lamp one sees.)
    if lamp > 0:
        s.lamp(c, vec(30.0, 24.0, 13.5) * 0.55 * lamp, radius=LAMP_R, rng=1.1)
    if car:
        with s.push(SHOP_CAR):
            M6.black_car(s)
            if sheet:
                g = 'dust_sheet'
                s.ellipsoid(g, 'sheet', (0, 0.50, -0.95), (0.66, 0.34, 0.62), k=0.1)
                s.ellipsoid(g, 'sheet', (0.42, 0.72, -1.05), (0.12, 0.2, 0.3), k=0.12)
                s.ellipsoid(g, 'sheet', (-0.42, 0.72, -1.05), (0.12, 0.2, 0.3), k=0.12)
                s.rcone(g, 'sheet', (0, 0.3, -1.0), (0, 0.02, -1.08), 0.62, 0.78, k=0.2)
                for a in range(9):              # its folds on the floor
                    an = math.radians(-100 + a * 25)
                    s.ellipsoid(g, 'sheet', (0.74 * math.sin(an), 0.03, -1.1 - 0.62 * math.cos(an) * 0.6 - 0.2), (0.14, 0.05, 0.1), rot=Ry(a * 40), k=0.09)
    if figure is not None:
        watcher(s, SHOP_FIGURE, **figure)


def watcher(s, at, glint=0.0, rise=0.0, face=(0.0, 0.0, 1.0), name='watcher', refl=None, refl_gain=1.0, turn=0.0):
    """Somebody tall in a long coat, seen as a black shape and no more: no light falls on him (his colour is black, lit by
    nothing); his round glasses are all that shows -- their rims, and the lamp small in each lens. turn: his head's, degrees."""
    import models6 as M6
    s.mat('void', (0.0, 0.0, 0.0), 0, 1, flags=GLOW)
    x, y, z = at
    g = name
    h = 1.86 + rise
    # FunFrock as the first game has him, as a shape: a barrel of a body in a robe with wide sleeves, round shoulders and no
    # neck, a bald head broadest at its jowls, the lower jaw jutting, small ears, a small tuft of hair tied on his crown
    s.rcone(g, 'void', (x, 0.0, z), (x, h - 0.70, z), 0.42, 0.38, k=0.05)
    s.ellipsoid(g, 'void', (x, h - 0.60, z), (0.49, 0.33, 0.32), k=0.08)
    for sx in (-1, 1):
        s.rcone(g, 'void', (x + 0.45 * sx, h - 0.50, z), (x + 0.53 * sx, h - 1.05, z + 0.02), 0.12, 0.15, k=0.06)   # the arms at his sides, the sleeves wide
    with s.push(T(x, h - 0.14, z + 0.02) @ Ry(turn)):
        s.ellipsoid(g + '_head', 'void', (0, 0.03, 0), (0.112, 0.12, 0.122), k=0.03)           # the crown: bald
        s.ellipsoid(g + '_head', 'void', (0, -0.075, 0.02), (0.14, 0.09, 0.115), k=0.05)       # the jowls: broader than the crown
        s.ellipsoid(g + '_head', 'void', (0, -0.115, 0.075), (0.105, 0.045, 0.085), k=0.03)    # the lower jaw, jutting
        for sx in (-1, 1):
            s.ellipsoid(g + '_head', 'void', (0.118 * sx, 0.03, -0.015), (0.019, 0.034, 0.026), k=0.01)   # his ears
        s.rcone(g + '_tuft', 'void', (0, 0.135, -0.02), (0.035, 0.30, -0.07), 0.009, 0.03, k=0.0)   # the tuft, tied at its foot: a brush
        s.rcone(g + '_tuft', 'void', (0.035, 0.30, -0.07), (0.05, 0.345, -0.085), 0.03, 0.004, k=0.0)
        f = unit(face)
        M6.glasses(s, vec(0, 0.02, 0) + f * 0.132, f, glint=glint, r=0.03, gap=0.078, dark=True, refl=refl, refl_gain=refl_gain, name=name + '_gl')
    return vec(x, h - 0.10, z + 0.02)


# ---------------------------------------------------------------- 3. the Tavern, as the game has it
TAVERN_BOX = (275.2, 282.2, 297.6, 302.9)          # its place on the 1997 island (film units): x0, x1, z0, z1
TAVERN_GROUND = 0.25


def tavern_mesh(retail_tri, out_tri):
    """The Tavern's own triangles (walls, roof, awnings, door, the pots by it) out of the 1997 island's mesh, which has it where
    the mod's track now runs: everything inside its footprint that stands above the ground. Written about the footprint's
    middle, the ground at 0 (game units: place it with Sc(0.001)). The game's data stays where it is: this is a film asset."""
    if os.path.exists(out_tri):
        return
    mats, tris = read_tri(retail_tri)
    v = tris['v'][:, :, :3] / 1000.0
    x0, x1, z0, z1 = TAVERN_BOX
    inside = ((v[:, :, 0] > x0) & (v[:, :, 0] < x1) & (v[:, :, 2] > z0) & (v[:, :, 2] < z1)).all(1)
    above = v[:, :, 1].max(1) > TAVERN_GROUND + 0.06
    sel = np.array(tris[inside & above])
    sel['v'][:, :, 0] -= (x0 + x1) / 2 * 1000; sel['v'][:, :, 2] -= (z0 + z1) / 2 * 1000; sel['v'][:, :, 1] -= TAVERN_GROUND * 1000
    write_tri_raw(out_tri, mats, sel)
