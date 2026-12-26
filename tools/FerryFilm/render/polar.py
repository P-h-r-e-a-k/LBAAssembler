"""Film 3's set (the Polar dream's two endings): Polar Island as the game has it -- brown rock terraces, cart tracks, the race's
road on its piers, a blue sea, no snow and no ice -- and on it the rocky peak, a tower of dark teal crystal with a plateau on
top; the crystal that stands on the plateau (it lights up; it opens in light); the two cars (the digger the grobo lends
Twinsen, BODY.HQR 2081, and FunFrock's blood-red car, 1084); FunFrock whole, for the far shots and the giant; Twinsen in what
he wears in the dream; the bed, the pillow, the candle and Zoe's hand of the last shots.

The island comes from the game (Export/: `island <game> POLAR.ILE polar.tri`, and once more with --no-objects as
polar_ground.tri, which tells its ground from what stands on it). The export draws the peak's boxes with the wrong pieces of
the island's texture pages, so the peak is built again here from the game's own heights (`build_assets`): a column a cell
(1.024 units; a unit is a metre, 1000 of the game's), its walls and tops in a crystal texture of our own, finer than the
game's 32 pixels a cell. The world's middle is the peak's, at the sea's level; +z is the game's south, where the race's ramp
comes from.

Day scenes with lamps: render.c reads lamps from an SCN2 (night) file only, and only its sky asks whether it is night, so
`DayScene` writes an SCN2 file whose night switch is off -- the crystal's light on the plateau, under the day's sky."""
import math
import os
import struct
import numpy as np
from scenelib import *
import models as M
import models2 as M2

ASSETS = os.environ.get('DREAMFILM_ASSETS', 'E:/dump/TEMP/films/dreamset/assets')       # what the game's data was exported to (read only)
# what build_assets makes of it (the island without the peak, the peak at each fineness of its texture)
GEN = os.environ.get('DREAMFILM_GEN', os.path.join(os.environ.get('DREAMFILM_WORK', 'E:/dump/TEMP/films/dreamset/work'), 'gen'))
PEAK_TEX = (2048, 1024, 512, 256, 128, 64)     # the peak's texture: its fineness (pixels across 4.1 m), one file each
PEAK_AT = (231000.0, 202000.0)          # the peak's middle in the island's own units
CELL = 1.024
HM_X0, HM_Z0 = -11.864, -13.584         # the height map's corner (cell 0, 0), from the middle
HM_W, HM_H = 24, 28
PEAK_RECT = (-7.80, 11.75, -9.55, 10.0)  # x0, x1, z0, z1: what stands here is the peak
LOW, HIGH = 22.016, 24.064              # the plateau's two terraces (the game's layers)
ISLAND_M = Sc(0.001) @ T(-PEAK_AT[0], 0, -PEAK_AT[1])


class DayScene(Scene):
    """A scene with lamps under the day's sky (see the module's note)."""
    def __init__(self, w=640, h=400, ss=2):
        super().__init__(w, h, ss)
        self.night = dict(self.NIGHT)

    def write(self, path):
        super().write(path)
        with open(path, 'r+b') as f:
            f.seek(4 + 12 + 40 + 4 + 60 + 12 + 20 + 24 + 8)
            f.write(struct.pack('<i', 0))


# ---------------------------------------------------------------- the island and the peak
def _crystal_tex(n, seed, base, light, dark, streak):
    """A crystal face's texture, n x n, that tiles: angular shards (cells round random points, each its own shade, a pale edge
    between them), a fine speckle as the game's own crystal has, upright streaks on a wall. The pattern is laid out on a grid of
    256 (a wall of 4.1 m: 1.6 cm a step) and drawn at n: at 2048, for a picture 1080 high with the camera a metre or two off,
    each shard is a facet (its light running across it, as a cut face's does), finer splinters lie inside it, the edges are thin
    bright lines with a soft foot, and the speckle is in grains of several sizes down to 2 mm -- none of it at a single pixel,
    which would crawl from frame to frame."""
    rng = np.random.default_rng(seed)
    pts = rng.random((46, 2)) * 256
    shade = rng.random(46)
    u = (np.arange(n, dtype=np.float32) + 0.5) * (256.0 / n)
    yy, xx = np.meshgrid(u, u, indexing='ij')
    ax, ay = (1.9, 0.55) if streak else (1.0, 1.0)             # (a wall's shards stand tall)

    def cells(pts):
        """Each pixel's nearest point, its distance to it and to the next, and where it lies from it (the pattern's steps)."""
        d1 = np.full((n, n), 1e9, np.float32); d2 = np.full((n, n), 1e9, np.float32); who = np.zeros((n, n), np.int16)
        ox = np.zeros((n, n), np.float32); oy = np.zeros((n, n), np.float32)
        for i, (px, py) in enumerate(pts):
            dx = xx - np.float32(px); dx -= 256 * np.round(dx / 256)
            dy = yy - np.float32(py); dy -= 256 * np.round(dy / 256)
            d = np.abs(dx) * ax + np.abs(dy) * ay
            closer = d < d1
            d2 = np.where(closer, d1, np.minimum(d2, d)); who = np.where(closer, np.int16(i), who)
            ox = np.where(closer, dx, ox); oy = np.where(closer, dy, oy); d1 = np.where(closer, d, d1)
        return who, d1, d2, ox, oy

    def grain(cell, seed2):
        """Noise in grains `cell` steps across, smooth between them, that tiles."""
        m = max(1, int(round(256 / cell)))
        g = np.random.default_rng(seed2).random((m, m)).astype(np.float32)
        fx = xx[0] / 256 * m; fy = yy[:, 0] / 256 * m
        x0 = np.floor(fx).astype(int); y0 = np.floor(fy).astype(int)
        tx = fx - x0; ty = fy - y0
        tx = tx * tx * (3 - 2 * tx); ty = ty * ty * (3 - 2 * ty)
        x0 %= m; y0 %= m; x1 = (x0 + 1) % m; y1 = (y0 + 1) % m
        top = g[y0][:, x0] * (1 - tx) + g[y0][:, x1] * tx
        bot = g[y1][:, x0] * (1 - tx) + g[y1][:, x1] * tx
        return top * (1 - ty)[:, None] + bot * ty[:, None]

    who, d1, d2, ox, oy = cells(pts)
    gap = d2 - d1
    if n <= 256:
        edge = np.clip(1 - gap / 2.2, 0, 1)
        v = shade[who] * 0.75 + rng.random((n, n)) * 0.45 - 0.3
    else:
        edge = 0.55 * np.clip(1 - gap / 0.55, 0, 1) + 0.45 * np.clip(1 - gap / 2.6, 0, 1) ** 2
        # the facet: its light runs across it, its own way; splinters inside it, their own shades and faint edges
        r2 = np.random.default_rng(seed + 100)
        ang = r2.random(46) * 2 * np.pi; run = 0.004 + 0.006 * r2.random(46)
        v = shade[who] * 0.75 + (ox * np.cos(ang)[who] + oy * np.sin(ang)[who]) * run[who]
        pts2 = r2.random((330, 2)) * 256; shade2 = r2.random(330)
        who2, e1, e2, _, _ = cells(pts2)
        inner = np.clip(gap / 5.0, 0, 1)                     # (the splinters stop short of the shard's own edge)
        v = v + (shade2[who2] - 0.5) * 0.2 * inner + 0.16 * np.clip(1 - (e2 - e1) / 0.5, 0, 1) * inner
        # the game's speckle: grains of 6, 2.4, 1 and 0.4 steps (10 cm .. 6 mm; at 2048 the finest is three pixels)
        sp = 0.34 * grain(6.0, seed + 1) + 0.3 * grain(2.4, seed + 2) + 0.22 * grain(1.0, seed + 3) + 0.14 * grain(0.4, seed + 4)
        v = v + (sp - 0.5) * 0.62 - 0.075
    if streak:
        v = v + 0.25 * np.sin(xx * 2 * np.pi * 7 / 256 + 3 * np.sin(yy * 2 * np.pi / 256))
        if n > 256:        # (fine upright threads, as a crystal's wall has down its length)
            v = v + 0.05 * np.sin(xx * 2 * np.pi * 61 / 256 + 2.0 * np.sin(yy * 2 * np.pi * 2 / 256) + 6 * grain(9.0, seed + 5))
    v = np.clip(v, 0, 1)[:, :, None]
    col = np.where(v < 0.5, dark + (base - dark) * (v * 2), base + (light - base) * (v * 2 - 1))
    col = col + (light * 1.25 - col) * (edge[:, :, None] * 0.55)
    rgba = np.concatenate([np.clip(col, 0, 255), np.full((n, n, 1), 255.0)], 2).astype(np.uint8)
    return rgba


def _half(rgba):
    """A texture at half its fineness (four pixels to one, in light)."""
    a = (rgba[:, :, :3].astype(np.float32) / 255.0) ** 2.2
    a = (a[0::2, 0::2] + a[1::2, 0::2] + a[0::2, 1::2] + a[1::2, 1::2]) / 4
    out = np.full((a.shape[0], a.shape[1], 4), 255, np.uint8)
    out[:, :, :3] = np.clip(a ** (1 / 2.2) * 255 + 0.5, 0, 255).astype(np.uint8)
    return out


def peak_heights(tris, ground_count):
    """The peak's height a cell (metres; 0: none), from the tops of the boxes the game builds it of."""
    P = tris['v'][ground_count:, :, :3].astype(np.float64) / 1000.0
    P[:, :, 0] -= PEAK_AT[0] / 1000.0; P[:, :, 2] -= PEAK_AT[1] / 1000.0
    c = P.mean(1)
    nrm = np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]); ln = np.linalg.norm(nrm, axis=1)
    up = (ln > 0) & (np.abs(nrm[:, 1]) > 0.99 * ln)
    x0, x1, z0, z1 = PEAK_RECT
    sel = up & (c[:, 0] > x0) & (c[:, 0] < x1) & (c[:, 2] > z0) & (c[:, 2] < z1)
    hm = np.zeros((HM_H, HM_W))
    ix = ((c[sel, 0] - HM_X0) / CELL).astype(int); iz = ((c[sel, 2] - HM_Z0) / CELL).astype(int)
    np.maximum.at(hm, (iz, ix), P[sel][:, 0, 1])
    return hm


def film_heights(hm):
    """The film's peak from the game's: the plateau's cells on its two terraces (the game has them a layer or two apart, steps
    a car can't land on), holes closed, and the cells that stand over the plateau -- its rim's pillars and walls -- taken down to
    the terrace beside them and given back as places for the pillars. Returns the heights and [(row, column)]."""
    out = hm.copy()
    top = hm >= 21.0
    pillars = []
    for r in range(HM_H):
        for c in range(HM_W):
            near = hm[max(0, r - 1):r + 2, max(0, c - 1):c + 2]
            if hm[r, c] < 1.0 and (near >= 21.0).sum() >= 6:       # a hole in the plateau
                out[r, c] = LOW; top[r, c] = True
    for r in range(HM_H):
        for c in range(HM_W):
            if not top[r, c]:
                continue
            h = out[r, c]
            if h >= 24.9:
                pillars.append((r, c))
                near = [out[rr, cc] for rr in range(max(0, r - 1), min(HM_H, r + 2)) for cc in range(max(0, c - 1), min(HM_W, c + 2)) if 21.0 <= out[rr, cc] < 24.9]
                h = max(near) if near else HIGH
            out[r, c] = HIGH if h >= 23.3 else LOW
    return out, pillars


def cell_at(r, c):
    """A cell's middle (x, z)."""
    return HM_X0 + (c + 0.5) * CELL, HM_Z0 + (r + 0.5) * CELL


def build_assets(force=False):
    """The film's own triangle files from the exported island, into GEN: polar_film.tri (the island without the peak's boxes),
    peak2_<n>.tri (the peak, see the module's note, its texture at each fineness of PEAK_TEX: the renderer takes a texture's
    nearest pixels, so a shot is given the one that is about a pixel to a pixel where it looks -- `island`), peak_hm.npy /
    peak_pillars.npy. Each is written beside its place and moved into it whole, so that a second film started while the
    first is still building never reads half a file (about a minute, once)."""
    os.makedirs(GEN, exist_ok=True)
    out_isl = os.path.join(GEN, 'polar_film.tri')
    peaks = [os.path.join(GEN, 'peak2_%d.tri' % n) for n in PEAK_TEX]
    if not force and all(os.path.exists(p) for p in [out_isl, os.path.join(GEN, 'peak_hm.npy'), os.path.join(GEN, 'peak_pillars.npy')] + peaks):
        return
    mats, tris = read_tri(os.path.join(ASSETS, 'polar.tri'))
    _, ground = read_tri(os.path.join(ASSETS, 'polar_ground.tri'))
    ng = len(ground)
    hm = peak_heights(tris, ng)
    hf, pillars = film_heights(hm)
    tmp = '.%d.tmp' % os.getpid()
    for name, arr in (('peak_hm.npy', hf), ('peak_pillars.npy', np.array(pillars))):
        with open(os.path.join(GEN, name) + tmp, 'wb') as f:
            np.save(f, arr)
        os.replace(os.path.join(GEN, name) + tmp, os.path.join(GEN, name))
    c = tris['v'][:, :, :3].mean(1) / 1000.0
    cx = c[:, 0] - PEAK_AT[0] / 1000.0; cz = c[:, 2] - PEAK_AT[1] / 1000.0
    x0, x1, z0, z1 = PEAK_RECT
    is_peak = (np.arange(len(tris)) >= ng) & (cx > x0) & (cx < x1) & (cz > z0) & (cz < z1)
    write_tri_raw(out_isl + tmp, mats, tris[~is_peak]); os.replace(out_isl + tmp, out_isl)
    # the peak: a top a cell, a wall wherever the cell beside it is lower (down to it; to under the sea at the foot)
    rec = []

    def quad(m, a, b, c_, d, uv):
        for tri in ((a, b, c_), (a, c_, d)):
            rec.append((m, [(p[0], p[1], p[2], uv(p)[0], uv(p)[1], 1, 1, 1) for p in tri]))
    S = 1 / 4.1
    for r in range(HM_H):
        for cc in range(HM_W):
            h = hf[r, cc]
            if h < 0.5:
                continue
            xa = HM_X0 + cc * CELL; xb = xa + CELL; za = HM_Z0 + r * CELL; zb = za + CELL
            quad(1, (xa, h, za), (xa, h, zb), (xb, h, zb), (xb, h, za), lambda p: (p[0] * S, p[2] * S))
            for dr, dc, e in ((-1, 0, ((xb, za), (xa, za))), (1, 0, ((xa, zb), (xb, zb))), (0, -1, ((xa, za), (xa, zb))), (0, 1, ((xb, zb), (xb, za)))):
                rr, c2 = r + dr, cc + dc
                hn = hf[rr, c2] if 0 <= rr < HM_H and 0 <= c2 < HM_W else 0.0
                if hn >= h:
                    continue
                lo = hn if hn >= 0.5 else -1.5
                (ax, az), (bx, bz) = e
                quad(0, (ax, h, az), (ax, lo, az), (bx, lo, bz), (bx, h, bz), lambda p: ((p[0] + p[2]) * S, p[1] * S))
    wall = _crystal_tex(PEAK_TEX[0], 3, np.array([22.0, 88, 80]), np.array([60.0, 168, 146]), np.array([6.0, 36, 38]), True)
    topt = _crystal_tex(PEAK_TEX[0], 5, np.array([34.0, 112, 100]), np.array([86.0, 190, 164]), np.array([12.0, 58, 56]), False)
    for n, out_peak in zip(PEAK_TEX, peaks):
        while wall.shape[0] > n:
            wall = _half(wall); topt = _half(topt)
        with open(out_peak + tmp, 'wb') as f:
            f.write(b'TRI1'); f.write(struct.pack('<i', 2))
            for rgba in (wall, topt):
                f.write(struct.pack('<3B2i', 255, 255, 255, n, n)); f.write(rgba.tobytes())
            f.write(struct.pack('<i', len(rec)))
            for m, pts in rec:
                f.write(struct.pack('<i', m))
                for p in pts:
                    f.write(struct.pack('<8f', *p))
        os.replace(out_peak + tmp, out_peak)


def materials(s):
    """This file's materials (after models.materials and models2.materials)."""
    m = s.mat
    m('pillar', srgb(40, 128, 110), 0.5, 40)
    m('pillar_dark', srgb(14, 52, 50), 0.4, 30)
    m('core', (9.0, 10.0, 9.0), 0, 1, flags=GLOW)
    m('core_soft', (3.0, 4.2, 3.4), 0, 1, flags=GLOW)
    m('tyre', srgb(34, 32, 36), 0.25, 18)
    m('tyre_grey', srgb(120, 122, 120), 0.3, 24)
    m('hub_red', srgb(170, 30, 28), 0.6, 50)
    m('hub_gold', srgb(226, 180, 70), 1.0, 90, refl=0.2)
    m('digger_tyre', srgb(112, 88, 36), 0.25, 18)
    m('chrome', srgb(200, 204, 210), 1.0, 90, refl=0.4)
    m('digger_glass', srgb(150, 194, 222), 1.0, 160, refl=0.5)      # (the digger's panes: the game's pale blue, as glass)
    # FunFrock whole (the game's body 313: the pale grey robe, the dark cloak down his back, the brown sash)
    m('ffs_robe', srgb(172, 168, 178), 0.15, 14)                  # (the second game's plain grey-mauve robe: body 313)
    m('ffs_cloak', srgb(172, 168, 178), 0.15, 14)                 # (no dark collar: the robe's own colour)
    m('ffs_sash', srgb(62, 56, 62), 0.2, 18)                      # (a thin dark belt)
    m('ffs_skin', srgb(222, 188, 146), 0.25, 30, flags=SKIN)       # (tan)
    m('ffs_dark', srgb(52, 30, 18), 0.15, 14)
    m('ffs_hair', srgb(96, 56, 28), 0.8, 40)                       # (the dark topknot)
    # Twinsen in the dream (the game's everyday body: a dark flecked jumper, blue jeans)
    m('dj_jumper', srgb(40, 42, 52), 0.08, 10)
    m('dj_jeans', srgb(44, 84, 150), 0.12, 12)
    # the bedroom (the game's scene 0: teal paper, a wooden bed, a teal duvet, a cream pillow, a brass candlestick)
    m('bed_wood', srgb(128, 82, 44), 0.3, 26)
    m('bed_wood_dark', srgb(84, 50, 26), 0.25, 22)
    m('bed_pillow', srgb(238, 232, 214), 0.08, 10)
    m('bed_sheet', srgb(226, 222, 206), 0.08, 10)
    m('bed_duvet', srgb(30, 120, 124), 0.14, 14)
    m('bed_duvet_dark', srgb(18, 84, 92), 0.1, 12)
    m('wallpaper', srgb(34, 78, 96), 0.05, 8)
    m('wallpaper_dark', srgb(24, 58, 74), 0.05, 8)
    m('wall_wood', srgb(110, 70, 44), 0.2, 20)
    m('bed_grain', srgb(110, 68, 35), 0.28, 24)                    # (the wood's grain, a shade under bed_wood)
    m('bed_grain_dark', srgb(88, 52, 27), 0.25, 22)
    m('bed_quilt', srgb(20, 92, 100), 0.1, 12)                    # (the duvet's stitching)
    m('bed_quilt_light', srgb(52, 150, 150), 0.16, 16)
    m('bed_hem', srgb(206, 200, 180), 0.08, 10)                   # (the linen's seams)
    m('wallpaper_spot', srgb(16, 44, 58), 0.05, 8)
    m('tile', srgb(170, 104, 84), 0.25, 30)                       # (the game's floor: terracotta tiles laid cornerwise)
    m('tile_b', srgb(150, 86, 70), 0.25, 30)
    m('grout', srgb(84, 56, 48), 0.05, 8)
    m('brass', srgb(214, 164, 62), 1.0, 80, refl=0.2)
    m('wax', srgb(244, 236, 206), 0.3, 30)
    m('wick', srgb(30, 22, 18), 0.1, 10)
    m('flame_hot', (11.0, 7.5, 2.6), 0, 1, flags=GLOW)
    m('flame_out', (6.0, 2.6, 0.6), 0, 1, flags=GLOW)


def peak_fineness(s, near):
    """The fineness of the peak's texture for a shot that sees the peak from `near` metres at the nearest that matters: the
    coarsest of PEAK_TEX that still has a pixel of its own for each of the picture's there."""
    want = s.h / (2 * math.tan(math.radians(s.fov) / 2) * max(near, 0.05)) * 4.1       # the picture's pixels across the texture's 4.1 m
    for n in reversed(PEAK_TEX):
        if n >= want * 0.8:
            return n
    return PEAK_TEX[0]


def island(s, far=True, near=2.0, spec=0.35):
    """The island and the peak (near: see peak_fineness; call after the shot's camera is set, or the 2 m is taken at fov 50)."""
    if far:
        s.mesh(os.path.join(GEN, 'polar_film.tri'), ISLAND_M, flags=PRELIT, gain=1.15)
    s.mesh(os.path.join(GEN, 'peak2_%d.tri' % peak_fineness(s, near)), np.eye(4), spec=spec, shin=30)


def heights():
    return np.load(os.path.join(GEN, 'peak_hm.npy'))


def pillar(s, name, x, y, z, h=3.0, turn=0.0):
    """One of the plateau's twisted pillars: a column wound round with a thick spiral, a dark cap."""
    s.cyl(name, 'pillar', (x, y - 0.05, z), (x, y + h, z), 0.2, rnd=0.03)
    n = 9
    for i in range(n):
        a = turn + i * 1.25
        yy = y + 0.2 + (h - 0.45) * i / (n - 1)
        s.sphere(name, 'pillar', (x + 0.17 * math.cos(a), yy, z + 0.17 * math.sin(a)), 0.17, k=0.12)
    s.ccone(name, 'pillar_dark', (x, y + h, z), (x, y + h + 0.3, z), 0.26, 0.4, rnd=0.04)
    s.ccone(name, 'pillar_dark', (x, y - 0.02, z), (x, y + 0.22, z), 0.36, 0.26, rnd=0.04)


def pillars(s, skip=()):
    """The pillars round the plateau's rim (every other one of the game's high cells: its arches' feet)."""
    hf = heights()
    for n, (r, c) in enumerate(np.load(os.path.join(GEN, 'peak_pillars.npy'))):
        if (r + c) % 2 or (r, c) in skip:
            continue
        x, z = cell_at(r, c)
        pillar(s, 'pillar%d' % n, x, hf[r, c], z, 2.9, turn=n * 0.7)


# ---------------------------------------------------------------- the crystal
CRYSTAL_AT = (0.5, HIGH, 1.3)          # its foot: at the upper terrace's edge, over the lower one where the cars come to rest
CRYSTAL_H, CRYSTAL_R = 4.6, 0.82
_SUN = None


def _lit(n, base, sun_dir, glow, glow_col):
    """A crystal face's colour as it is drawn (the face gives light, so its shading is worked out here): the sun and the sky
    on its facet while it is dark, its own light as it glows."""
    d = max(0.0, float(np.dot(n, sun_dir)))
    sky = 0.5 + 0.5 * n[1]
    lit = base * (1.9 * d + 0.28 + 0.3 * sky) + (0.55 * d ** 6)
    # (lit from inside: each facet its own brightness, so the spire keeps its edges; white-hot only past 1)
    hot = max(0.0, glow - 1.0)
    return lit * (1 - min(1.0, glow)) + np.asarray(glow_col) * min(1.25, glow) * (0.62 + 0.3 * sky + 0.3 * n[0] + 0.25 * d) + hot * np.array([0.5, 0.7, 0.55])


def crystal_mesh(path, sun_dir, glow=0.0, open_=0.0, seed=0, flicker=0.0):
    """The crystal as triangles (written anew for a frame: its faces carry their own light): a six-sided spire of dark green
    glass coming to a point, smaller shards leaning out round its foot. glow 0..1.5: dark, lit from inside, blazing. open_ 0..1:
    its six sides part from the point down and lean out like petals (the hinge at each one's foot), the faces between them and
    what is inside white with light.
    A side is not one colour (in a large picture that is a flat green shape): it is deeper at its foot and paler toward the
    point, a little lighter down its middle than toward its edges, crossed by two or three slanting breaks where the glass
    inside changes shade (each side its own), and every edge is a narrow pale bevel, as cut glass catches the light."""
    base = np.array(srgb(18, 110, 84)) * 1.4
    gcol = np.array([0.14, 0.82, 0.42]) * (1.0 + flicker)
    inner = np.array([0.7, 1.2, 0.9])
    tris = []
    H, R = CRYSTAL_H, CRYSTAL_R

    def add(pts, cols):
        tris.append([(p[0], p[1], p[2], 0, 0, c[0], c[1], c[2]) for p, c in zip(pts, cols)])

    def flat(pts, col_fn):
        a, b, c = (np.asarray(p, float) for p in pts)
        col = col_fn(unit(np.cross(b - a, c - a)))
        add((a, b, c), (col, col, col))

    def spire(m, R, Hs, H, open_deg, g, shade=1.0, key=0, breaks=3):
        rs = np.random.default_rng(1000 + key)
        pale = np.array([0.5, 0.95, 0.75]) * (0.1 + 0.16 * min(1.0, g))            # what an edge adds
        for i in range(6):
            a0, a1 = math.radians(60 * i), math.radians(60 * i + 60)
            am = (a0 + a1) / 2
            # the petal's own frame: its foot's outer edge the hinge
            hinge = np.array([R * math.cos(math.radians(30)) * math.cos(am), 0, R * math.cos(math.radians(30)) * math.sin(am)])
            ax = np.array([-math.sin(am), 0, math.cos(am)])
            ang = math.radians(open_deg) * (1.0 + 0.12 * math.sin(i * 2.4))
            ca, sa = math.cos(ang), math.sin(ang)

            def turn(p):
                v = np.asarray(p, float) - hinge
                v = v * ca + np.cross(ax, v) * sa + ax * np.dot(ax, v) * (1 - ca)       # (Rodrigues, about the hinge)
                q = hinge + v
                return (m @ np.array([q[0], q[1], q[2], 1.0]))[:3]
            b0 = np.array((R * math.cos(a0), 0, R * math.sin(a0))); b1 = np.array((R * math.cos(a1), 0, R * math.sin(a1)))
            s0 = np.array((R * 0.92 * math.cos(a0), Hs, R * 0.92 * math.sin(a0))); s1 = np.array((R * 0.92 * math.cos(a1), Hs, R * 0.92 * math.sin(a1)))
            tip = np.array((0.0, H, 0.0)); c0 = (0, 0, 0); cs = (0, Hs, 0)
            nrm = unit(np.cross(turn(s0) - turn(b0), turn(s1) - turn(b0)))
            nrm_tip = unit(np.cross(turn(tip) - turn(s0), turn(s1) - turn(s0)))
            # (each face's own light, as it was; then what the picture's size asks for)
            face = _lit(nrm, base * shade, sun_dir, g, gcol); face_tip = _lit(nrm_tip, base * shade, sun_dir, g, gcol)
            out = lambda n: _lit(n, base * shade, sun_dir, g, gcol)
            ins = (lambda n: inner * min(1.0, g) * (0.8 + 0.5 * abs(n[1]) + 0.25 * n[0])) if open_deg > 0.5 else out

            def col(c, y, across, mult=1.0, edge=0.0):
                """A point's colour: c the face's, y its height (0 the foot .. 1 the point), across 0 an edge .. 1 the middle."""
                k = (0.8 + 0.34 * y) * (0.93 + 0.14 * across) * mult
                return c * k + pale * edge * (0.7 + 0.5 * y)
            # the side: bands between slanting breaks, each its own shade; a bevel down each edge, a line down the middle
            bev = 0.085
            ys = [(0.0, 0.0)] + sorted(((rs.uniform(0.12, 0.9), rs.uniform(-0.1, 0.1)) for _ in range(breaks)), key=lambda q: q[0]) + [(1.0, 0.0)]
            mult = [rs.uniform(0.84, 1.16) for _ in ys]
            for j in range(len(ys) - 1):
                (y_a, sl_a), (y_b, sl_b) = ys[j], ys[j + 1]

                def at(f, y, sl):       # a point of the side: f across it (0 .. 1), y up it, the break's slant
                    yy = min(1.0, max(0.0, y + sl * (f - 0.5))) if 0 < y < 1 else y
                    return (b0 + (b1 - b0) * f) * (1 - yy) + (s0 + (s1 - s0) * f) * yy, yy
                fs = (0.0, bev, 0.5, 1 - bev, 1.0)
                for q in range(4):
                    fa, fb = fs[q], fs[q + 1]
                    (pa, ya), (pb, yb) = at(fa, y_a, sl_a), at(fb, y_a, sl_a)
                    (pc, yc), (pd, yd) = at(fb, y_b, sl_b), at(fa, y_b, sl_b)
                    e = [1.0 if f in (0.0, 1.0) else 0.0 for f in (fa, fb, fb, fa)]
                    acr = [1.0 if f == 0.5 else 0.0 for f in (fa, fb, fb, fa)]
                    hh = [yy * Hs / H for yy in (ya, yb, yc, yd)]
                    cc = [col(face, hh[v], acr[v], mult[j], e[v]) for v in range(4)]
                    P4 = [turn(p_) for p_ in (pa, pb, pc, pd)]
                    add((P4[0], P4[3], P4[2]), (cc[0], cc[3], cc[2])); add((P4[0], P4[2], P4[1]), (cc[0], cc[2], cc[1]))
            # the point's face: its two edges bevelled too, the point itself pale
            sm = (s0 + s1) / 2; sa_ = s0 + (s1 - s0) * bev; sb_ = s1 + (s0 - s1) * bev
            y0 = Hs / H
            k_tip = col(face_tip, 1.0, 0.5, 1.0, 1.0)
            for pa, pb, ea, eb, aa, ab in ((s0, sa_, 1, 0, 0, 0), (sa_, sm, 0, 0, 0, 1), (sm, sb_, 0, 0, 1, 0), (sb_, s1, 0, 1, 0, 0)):
                add((turn(pa), turn(tip), turn(pb)), (col(face_tip, y0, aa, 1.04, ea), k_tip, col(face_tip, y0, ab, 1.04, eb)))
            if open_deg > 0.5:                # the faces that were inside
                T_ = [turn(p_) for p_ in (b0, b1, s0, s1, tip, c0, cs)]
                tb0, tb1, ts0, ts1, ttip, tc0, tcs = T_
                flat((tc0, tcs, ts0), ins); flat((tc0, ts0, tb0), ins); flat((tc0, tb1, ts1), ins); flat((tc0, ts1, tcs), ins)
                flat((tcs, ttip, ts0), ins); flat((tcs, ts1, ttip), ins)
    base_m = T(*CRYSTAL_AT)
    spire(base_m, R, H * 0.72, H, 50.0 * open_, glow)
    rng = np.random.default_rng(11)
    for k in range(7):               # the shards round its foot
        a = k * 0.9 + 0.3; rr = R * (1.15 + 0.25 * rng.random())
        hh = 0.9 + 1.5 * rng.random()
        m = base_m @ T(rr * math.cos(a), -0.1, rr * math.sin(a)) @ Ry(-math.degrees(a)) @ Rz(-(18 + 22 * rng.random())) @ Ry(40 * k)
        spire(m, 0.2 + 0.16 * rng.random(), hh * 0.7, hh, 0.0, glow * 0.8, 0.85, key=k + 1, breaks=1)
    write_tri_colour(path, tris)


def write_tri_colour(path, tris):
    """A .tri of one white material, the triangles' corners carrying their colours."""
    with open(path, 'wb') as f:
        f.write(b'TRI1'); f.write(struct.pack('<i', 1)); f.write(struct.pack('<3B2i', 255, 255, 255, 0, 0))
        f.write(struct.pack('<i', len(tris)))
        for t in tris:
            f.write(struct.pack('<i', 0))
            for p in t:
                f.write(struct.pack('<8f', *p))


def crystal(s, tri_path, glow=0.0, open_=0.0, flicker=0.0, lamp=1.0):
    """The crystal in the scene: its mesh (crystal_mesh), the light inside it once it opens, and its light on the plateau
    (lamp: that light's strength, times what the glow gives; the crystal's own faces don't stand in it: render.c meshHit)."""
    crystal_mesh(tri_path, np.asarray(s.sun_dir, float), glow, open_, flicker=flicker)
    s.mesh(tri_path, np.eye(4), flags=GLOW)
    x, y, z = CRYSTAL_AT
    if open_ > 0.02:
        s.sphere('core', 'core', (x, y + CRYSTAL_H * 0.3, z), 0.2 + 0.35 * open_)
        s.ellipsoid('core', 'core_soft', (x, y + CRYSTAL_H * 0.2, z), (0.2 + 0.15 * open_, CRYSTAL_H * 0.26, 0.2 + 0.15 * open_))
    if glow > 0.01 and isinstance(s, DayScene):
        g = glow * (1 + flicker) * lamp
        col = (2.2 * g, 4.6 * g, 3.2 * g) if open_ < 0.3 else (3.4 * g, 4.6 * g, 3.6 * g)
        s.lamp((x - 1.5, y + CRYSTAL_H * 0.55, z + 0.9), col, radius=0.6, rng=4.5 + 3 * open_, shadow=True)


# ---------------------------------------------------------------- the cars
# The game's two bodies are a few hundred flat faces each: the digger's wheels are balls of 120 faces, the red car's are
# six-sided prisms, its radar dish and steering wheel eight-sided. On a large screen the film's cars are those bodies made
# round (car_assets): every part of the shell cut into small faces and evened out, so that its edges are soft and its
# outline, place and colours the game's; the wheels, the dish, the steering wheel and the digger's blade turned or drawn
# afresh where the game's stand; the thin square rods round ones. The digger's glass is glass (car: solids over the
# shell's panes, in the frame the game's rods draw), the red car's bumper bright metal.
CARS = dict(digger='body2081.tri', digger_empty='body2083.tri', ff='body1084.tri', ff_empty='body1141.tri')
DIGGER_BALLS = [(526, 225, 0, 225), (526, 225, -525, 225)]                       # x (each side), y, z, radius: game units
FF_WHEELS = [(453, 165, 400, 165, 66), (482, 185, -330, 185, 75)]                # x (each side), y, z, radius, half width
# the digger's panes (the game's, game units): the windscreen's two and the cab's sides
DIGGER_PANES = [[(-225, 976, 376), (225, 976, 376), (300, 1427, 225), (-300, 1427, 225)],
                [(-150, 526, 225), (150, 526, 225), (225, 976, 376), (-225, 976, 376)]] + \
               [[(sx * 300, 1427, 225), (sx * 225, 901, -225), (sx * 225, 976, 376)] for sx in (-1, 1)] + \
               [[(sx * 225, 976, 376), (sx * 225, 901, -225), (sx * 150, 526, 225)] for sx in (-1, 1)]


def _parts(tris):
    """A body's faces in the parts that hang together (they share corners): lists of indices, the largest first."""
    V = np.round(np.array([t['v'][:, :3] for t in tris])).astype(int)
    par = list(range(len(V)))

    def find(a):
        while par[a] != a:
            par[a] = par[par[a]]; a = par[a]
        return a
    seen = {}
    for i, tri in enumerate(V):
        for q in tri:
            k = tuple(q)
            if k in seen:
                par[find(i)] = find(seen[k])
            else:
                seen[k] = i
    g = {}
    for i in range(len(V)):
        g.setdefault(find(i), []).append(i)
    return V.astype(float), sorted(g.values(), key=lambda l: -len(l))


def _soften(faces, cell, times):
    """Faces [(material, 3 corners)] cut until no edge is longer than `cell` -- always an edge at its middle, the longest
    first, so two faces cut the edge they share alike and no gap opens -- and then evened out `times`: each corner drawn
    half way to the middle of its neighbours. A flat face stays flat; an edge or a corner between faces becomes round,
    the more the more often. Corners on an open rim stay."""
    out, todo = [], [(m, [np.asarray(p, float) for p in tri]) for m, tri in faces]
    while todo:
        m, (a, b, c) = todo.pop()
        la, lb, lc = np.linalg.norm(b - a), np.linalg.norm(c - b), np.linalg.norm(a - c)
        if max(la, lb, lc) <= cell:
            out.append((m, (a, b, c))); continue
        if la >= lb and la >= lc:
            h = (a + b) / 2; todo.append((m, [a, h, c])); todo.append((m, [h, b, c]))
        elif lb >= lc:
            h = (b + c) / 2; todo.append((m, [a, b, h])); todo.append((m, [a, h, c]))
        else:
            h = (c + a) / 2; todo.append((m, [a, b, h])); todo.append((m, [h, b, c]))
    ids, pos, fs = {}, [], []
    for _, tri in out:
        f = []
        for q in tri:
            k = (int(round(q[0] * 16)), int(round(q[1] * 16)), int(round(q[2] * 16)))
            if k not in ids:
                ids[k] = len(pos); pos.append(q)
            f.append(ids[k])
        fs.append(f)
    pos = np.array(pos)
    edges = {}
    for f in fs:
        for a, b in ((f[0], f[1]), (f[1], f[2]), (f[2], f[0])):
            if a != b:
                edges[min(a, b), max(a, b)] = edges.get((min(a, b), max(a, b)), 0) + 1
    e = np.array(list(edges.keys())); cnt = np.array(list(edges.values()))
    fixed = np.zeros(len(pos), bool)
    fixed[e[cnt == 1].ravel()] = True
    deg = np.zeros(len(pos)); np.add.at(deg, e[:, 0], 1); np.add.at(deg, e[:, 1], 1)
    for _ in range(times):
        sm = np.zeros_like(pos); np.add.at(sm, e[:, 0], pos[e[:, 1]]); np.add.at(sm, e[:, 1], pos[e[:, 0]])
        avg = sm / np.maximum(deg, 1)[:, None]
        pos = np.where(fixed[:, None], pos, pos + 0.5 * (avg - pos))
    return [(m, tuple(pos[i] for i in f)) for (m, _), f in zip(out, fs) if len(set(f)) == 3]


def _turn(out, frame, section, n=72, cut_every=0, cut_depth=0.0):
    """A turned thing: `section` [(along the axle, radius, material, on the tread?)] swept round the frame's x axis in n
    steps (the frame: a 4x4 matrix, the axle's middle its origin). cut_every: the tread's faces of every such step lie
    cut_depth lower (a tyre's cross cuts), in material 1 of the file."""
    frame = np.asarray(frame, float)

    def ring(j, cut):
        a = 2 * math.pi * j / n
        return [(frame @ np.array([u, (r - cut_depth if (cut and len(sc) > 3 and sc[3]) else r) * math.cos(a),
                                   (r - cut_depth if (cut and len(sc) > 3 and sc[3]) else r) * math.sin(a), 1.0]))[:3]
                for sc in section for u, r in [sc[:2]]]
    for j in range(n):
        cut = bool(cut_every) and j % cut_every == 0
        A, B = ring(j, cut), ring(j + 1, cut)
        for q in range(len(section) - 1):
            mt = section[q + 1][2]
            if cut and len(section[q]) > 3 and section[q][3] and section[q + 1][3]:
                mt = 1
            if section[q][1] > 1e-6:
                out.append((mt, (A[q], B[q], A[q + 1])))
            if section[q + 1][1] > 1e-6:
                out.append((mt, (A[q + 1], B[q], B[q + 1])))
        if cut_every and (((j + 1) % cut_every == 0) != cut):        # the cut's wall
            W = ring(j + 1, not cut)
            for q in range(len(section) - 1):
                if len(section[q]) > 3 and section[q][3] and section[q + 1][3]:
                    out.append((1, (B[q], W[q], B[q + 1]))); out.append((1, (B[q + 1], W[q], W[q + 1])))


def _axle(c, axis, u=None):
    """A frame at c whose x is `axis`."""
    x = unit(np.asarray(axis, float))
    y = unit(np.cross((0.31, 0.2, 0.93) if u is None else u, x)); z = np.cross(x, y)
    f = np.eye(4); f[:3, 0], f[:3, 1], f[:3, 2], f[:3, 3] = x, y, z, c
    return f


def _rod(out, mat, a, b, r, sides=14):
    """A round rod from a to b with domed ends."""
    a, b = np.asarray(a, float), np.asarray(b, float)
    L = np.linalg.norm(b - a)
    sec = [(-L / 2 - r * math.cos(t), r * math.sin(t), mat) for t in np.linspace(0, math.pi / 2, 4)] + \
          [(L / 2 + r * math.sin(t), r * math.cos(t), mat) for t in np.linspace(0, math.pi / 2, 4)]
    _turn(out, _axle((a + b) / 2, b - a), sec, sides)


def _ball_wheel(out, c, r, side, mats):
    """One of the digger's ball wheels, turned about its axle: a true ball with three seams round it and, at the outer end
    of the axle, a hub -- a dished ring and a cap. mats: (the ball, a seam, the hub's dish, its cap)."""
    ball, seam, dish, cap = mats
    h = 0.30                                   # the hub's half angle
    rc, rs = r * math.cos(h), r * math.sin(h)
    sec = [(rc + 14, 0.0, cap), (rc + 12, rs * 0.3, cap), (rc + 4, rs * 0.52, cap), (rc - 7, rs * 0.6, cap),
           (rc - 9, rs * 0.64, dish), (rc - 9, rs * 0.9, dish), (rc - 4, rs * 0.96, dish), (rc, rs, ball)]
    seams = (math.pi / 2 - 0.44, math.pi / 2, math.pi / 2 + 0.44)
    w, d = 0.022, r * 0.022
    a = h
    for sm in seams:
        for t in np.linspace(a, sm - w, max(2, int((sm - w - a) / 0.05)))[1:]:
            sec.append((r * math.cos(t), r * math.sin(t), ball))
        sec += [((r - d) * math.cos(sm - w * 0.45), (r - d) * math.sin(sm - w * 0.45), seam), ((r - d) * math.cos(sm + w * 0.45), (r - d) * math.sin(sm + w * 0.45), seam),
                (r * math.cos(sm + w), r * math.sin(sm + w), seam)]
        a = sm + w
    for t in np.linspace(a, math.pi, max(2, int((math.pi - a) / 0.05)))[1:]:
        sec.append((r * math.cos(t), r * math.sin(t), ball))
    _turn(out, _axle(c, (side, 0, 0), (0, 1, 0)), sec, 96)


def _tyre(tyres, bright, c, r, hw, side, tm, bm):
    """One of the red car's wheels about its axle: a tyre -- a flat tread with three grooves round it and cuts across,
    round shoulders, side walls -- on a dished red hub with a gold cap where the game's gold ball sits. tm: the tyre's
    two materials (rubber, groove), bm: the bright file's (hub, cap, the inner face)."""
    rub, groove = tm
    hub, cap, inner = bm
    cr = r * 0.26
    b = [(hw * 0.8 + cr * 0.9 * math.cos(t), cr * math.sin(t), cap) for t in np.linspace(0, math.pi / 2, 8)]         # (a half ball on the hub's face)
    b += [(hw * 0.78, cr * 1.04, hub), (hw * 0.7, r * 0.36, hub), (hw * 0.66, r * 0.5, hub), (hw * 0.76, r * 0.585, hub), (hw * 0.86, r * 0.6, hub), (hw * 0.84, r * 0.63, hub)]
    wall = [(0.8, 0.64), (0.95, 0.71), (1.0, 0.8), (0.985, 0.89), (0.9, 0.955), (0.78, 0.992), (0.7, 1.0)]
    t = [(u * hw, f * r, rub, False) for u, f in wall]
    d = r * 0.045
    for g in (0.4, 0.0, -0.4):
        t += [((g + 0.07) * hw, r, rub, True), ((g + 0.05) * hw, r - d, groove, True), ((g - 0.05) * hw, r - d, rub, True), ((g - 0.07) * hw, r, rub, True)]
    t += [(-u * hw, f * r, rub, False) for u, f in reversed(wall)]
    f = _axle(c, (side, 0, 0), (0, 1, 0))
    _turn(bright, f, b + [(hw * 0.8, r * 0.64, hub)], 60)
    _turn(tyres, f, t, 84, cut_every=6, cut_depth=d)
    _turn(bright, f, [(-hw * 0.8, r * 0.64, inner), (-hw * 0.7, r * 0.3, inner), (-hw * 0.7, 0.0, inner)], 40)


def _write_whole(path, mats, faces):
    write_tri(path + '.%d' % os.getpid(), mats, faces)
    os.replace(path + '.%d' % os.getpid(), path)


def car_assets(force=False):
    """The film's cars from the game's bodies, into GEN (see the note above): digger_soft / _bright .tri; ff_soft / _raw /
    _tyres / _bright .tri and ff_wheel_tyres / _bright .tri (one front wheel alone, its middle the origin). Game units."""
    names = ['digger_soft', 'digger_bright', 'ff_soft', 'ff_raw', 'ff_tyres', 'ff_bright', 'ff_wheel_tyres', 'ff_wheel_bright']
    if not force and all(os.path.exists(os.path.join(GEN, n + '.tri')) for n in names):
        return
    os.makedirs(GEN, exist_ok=True)
    small = lambda V, c: sorted((V[c].reshape(-1, 3).max(0) - V[c].reshape(-1, 3).min(0)).tolist())
    box = lambda V, c: (V[c].reshape(-1, 3).min(0), V[c].reshape(-1, 3).max(0))

    # -- the digger (the empty body: the game's Twinsen sits behind panes nothing is seen through)
    mats, tris = read_tri(os.path.join(ASSETS, CARS['digger_empty']))
    cols = [m[:3] for m in mats]
    yellow, blue, red = (224, 172, 80), (56, 140, 176), (188, 56, 52)
    V, parts = _parts(tris)
    soft, rods = [], []
    bright = [(224, 172, 80), (150, 108, 44), (132, 96, 40), (200, 146, 60), blue, (40, 112, 146), yellow]
    wheels = []
    for c in parts:
        lo, hi = box(V, c)
        dims = small(V, c)
        col = cols[int(tris[c[0]]['m'])]
        if len(c) == 120 and dims[2] < 460:
            continue                                                    # a ball wheel: turned below
        if lo[2] >= 600 and hi[1] <= 460:
            continue                                                    # the blade and its two rods: drawn below
        if dims[1] <= 16:                                               # a thin square rod: a round one
            pts = V[c].reshape(-1, 3)
            ax = int(np.argmax(hi - lo))
            a, b = pts[pts[:, ax] < lo[ax] + 1].mean(0), pts[pts[:, ax] > hi[ax] - 1].mean(0)
            rods.append((a, b))
            continue
        # the cab loses what stands inside it (its grey lining, the driver's stub): an edge three faces meet at stays sharp
        faces = [(int(tris[i]['m']), V[i]) for i in c if cols[int(tris[i]['m'])] not in ((140, 140, 132), (116, 128, 84), (220, 192, 148))]
        soft += _soften(faces, 9.0, 22)
    wm = []
    for x, y, z, r in DIGGER_BALLS:
        for side in (-1, 1):
            _ball_wheel(wm, (side * x, y, z), r, side, (0, 1, 2, 3))
    for a, b in rods:
        _rod(wm, 6, a, b, 10.0)
    # the blade: the game's section (four points, hollow to the front) drawn as a curve, with a back, ends, a round blue
    # lip along its top and the yellow cutting edge along its foot
    prof = [(75.0, 677.0), (225.0, 602.0), (375.0, 602.0), (450.0, 677.0)]
    ext = [(2 * prof[0][0] - prof[1][0], 2 * prof[0][1] - prof[1][1])] + prof + [(2 * prof[3][0] - prof[2][0], 2 * prof[3][1] - prof[2][1])]
    curve = []
    for k in range(3):
        p0, p1, p2, p3 = (np.array(q) for q in ext[k:k + 4])
        for t in np.linspace(0, 1, 9)[(1 if k else 0):]:
            curve.append(0.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (-p0 + 3 * p1 - 3 * p2 + p3) * t ** 3))
    curve = np.array(curve)                                             # (y, z) up the blade's front
    tang = np.gradient(curve, axis=0); tang /= np.linalg.norm(tang, axis=1)[:, None]
    back = curve + np.stack([tang[:, 1], -tang[:, 0]], 1) * 26.0        # 26 behind the front
    if back[:, 1].mean() > curve[:, 1].mean():
        back = curve - np.stack([tang[:, 1], -tang[:, 0]], 1) * 26.0
    X0, X1 = -601.0, 601.0
    P3 = lambda x, q: np.array([x, q[0], q[1]])
    for i in range(len(curve) - 1):
        for (qa, qb), mt, flip in (((curve[i], curve[i + 1]), 4, False), ((back[i], back[i + 1]), 5, True)):
            xs = np.linspace(X0, X1, 13)
            for xa, xb in zip(xs, xs[1:]):
                q = [P3(xa, qa), P3(xb, qa), P3(xb, qb), P3(xa, qb)]
                if flip:
                    q = q[::-1]
                wm.append((mt, (q[0], q[1], q[2]))); wm.append((mt, (q[0], q[2], q[3])))
        for x in (X0, X1):
            wm.append((5, (P3(x, curve[i]), P3(x, curve[i + 1]), P3(x, back[i])))); wm.append((5, (P3(x, curve[i + 1]), P3(x, back[i + 1]), P3(x, back[i]))))
    _rod(wm, 4, P3(X0, (curve[-1] + back[-1]) / 2), P3(X1, (curve[-1] + back[-1]) / 2), 15.0, 16)
    _rod(wm, 6, P3(X0, (curve[0] + back[0]) / 2), P3(X1, (curve[0] + back[0]) / 2), 15.0, 16)
    _write_whole(os.path.join(GEN, 'digger_soft.tri'), cols, soft)
    _write_whole(os.path.join(GEN, 'digger_bright.tri'), bright, wm)

    # -- FunFrock's red car (the empty body)
    mats, tris = read_tri(os.path.join(ASSETS, CARS['ff_empty']))
    cols = [m[:3] for m in mats]
    V, parts = _parts(tris)
    soft, raw = [], []
    tm = [(104, 106, 104), (44, 44, 46)]
    bm = [(176, 34, 30), (236, 184, 76), (70, 70, 72), (24, 120, 128), (224, 172, 80), (18, 96, 104)]
    tyres, br = [], []
    for c in parts:
        lo, hi = box(V, c)
        dims = small(V, c)
        col = cols[int(tris[c[0]]['m'])]
        faces = [(int(tris[i]['m']), V[i]) for i in c]
        mid = (lo + hi) / 2
        if len(c) == 30 and lo[1] < 30:
            continue                                                    # a wheel: turned below
        if len(c) == 120 and col == (244, 184, 84):
            if abs(mid[0]) > 400:
                continue                                                # the gold ball on a wheel's hub: the hub's cap
            _turn(br, _axle(mid, (0, 0, 1)), [(30.0 * math.cos(t), 30.0 * math.sin(t), 1) for t in np.linspace(0, math.pi, 13)], 28)       # the gold ball at a tail pipe's end: a true ball
            continue
        if len(c) == 120:
            raw += faces; continue                                      # the lamps: as they are
        if len(c) == 48:                                                # the dish behind the seat: turned, a gold rim round a hollow face
            f = _axle(mid, (0, 0, 1), (0, 1, 0))
            R = (hi[0] - lo[0]) / 2
            sec = [(5.0, 0.0, 3), (7.0, 60.0, 3), (11.0, 120.0, 3), (15.0, R - 52, 3)]
            for t in np.linspace(0.75 * math.pi, -0.75 * math.pi, 15):   # the rim's round: from its inner front edge over its outside to its inner back
                sec.append((22 * math.sin(t), (R - 25) + 25 * math.cos(t), 4))
            sec += [(-15.0, R - 52, 5), (-11.0, 120.0, 5), (-7.0, 60.0, 5), (-5.0, 0.0, 5)]
            _turn(br, f, sec, 72)
            continue
        if len(c) == 32 and dims[0] > 80:                               # the steering wheel: a round ring where the game's eight-sided one is
            pts = V[c].reshape(-1, 3)
            top, bot = pts[np.argmax(pts[:, 1])], pts[np.argmin(pts[:, 1])]
            n = unit(np.cross((1, 0, 0), top - bot))
            Rm, rm = 95.0, 14.0
            _turn(br, _axle(mid, n), [(rm * math.sin(t), Rm + rm * math.cos(t), 4) for t in np.linspace(0, 2 * math.pi, 13)], 56)
            continue
        if dims[1] <= 16 and len(c) == 8:                               # a thin square rod: a round one
            pts = V[c].reshape(-1, 3)
            ax = int(np.argmax(hi - lo))
            _rod(br, 4, pts[pts[:, ax] < lo[ax] + 1].mean(0), pts[pts[:, ax] > hi[ax] - 1].mean(0), 7.0, 10)
            continue
        if len(c) == 8 and col == (224, 172, 80):                       # a tail pipe
            pts = V[c].reshape(-1, 3)
            _rod(br, 4, pts[pts[:, 2] > hi[2] - 3].mean(0), pts[pts[:, 2] < lo[2] + 6].mean(0), 19.0, 14)
            continue
        if len(c) <= 8:
            raw += faces; continue                                      # the struts' plates and the side strips: as they are
        if len(c) == 30:
            soft += _soften(faces, 12.0, 4); continue                   # the seat's plate
        soft += _soften(faces, 16.0, 10)                                # the shell
    wt, wb = [], []
    for n, (x, y, z, r, hw) in enumerate(FF_WHEELS):
        for side in (-1, 1):
            _tyre(tyres, br, (side * x, y, z), r, hw, side, (0, 1), (0, 1, 2))
    x, y, z, r, hw = FF_WHEELS[0]
    _tyre(wt, wb, (0, 0, 0), r, hw, 1, (0, 1), (0, 1, 2))
    _write_whole(os.path.join(GEN, 'ff_soft.tri'), cols, soft)
    _write_whole(os.path.join(GEN, 'ff_raw.tri'), cols, raw)
    _write_whole(os.path.join(GEN, 'ff_tyres.tri'), tm, tyres)
    _write_whole(os.path.join(GEN, 'ff_bright.tri'), bm, br)
    _write_whole(os.path.join(GEN, 'ff_wheel_tyres.tri'), tm, wt)
    _write_whole(os.path.join(GEN, 'ff_wheel_bright.tri'), bm, wb)


def _pane(s, group, mat, pts, inset=0.02, thick=0.006, out=(0, 0.9, 0)):
    """A flat pane of glass over the corners pts (metres, in order round it), drawn in from its edges by `inset` and
    standing a little proud of them on the side away from `out` (a point inside the cab)."""
    pts = [np.asarray(p, float) for p in pts]
    c = sum(pts) / len(pts)
    n = unit(np.cross(pts[1] - pts[0], pts[2] - pts[0]))
    if np.dot(n, c - np.asarray(out, float)) < 0:
        n = -n
    e1 = unit(pts[1] - pts[0]); e2 = np.cross(n, e1)
    f = np.eye(4); f[:3, 0], f[:3, 1], f[:3, 2], f[:3, 3] = e1, n, e2, c + n * 0.002
    hx = max(abs(np.dot(p - c, e1)) for p in pts); hz = max(abs(np.dot(p - c, e2)) for p in pts)
    s.box(group, mat, (0, 0, 0), (hx, thick, hz), rot=f, rnd=0.002)
    W = 0.7
    for a, b in zip(pts, pts[1:] + pts[:1]):
        d = unit(np.cross(b - a, n))
        if np.dot(d, (a + b) / 2 - c) < 0:
            d = -d
        g = np.eye(4); g[:3, 0], g[:3, 1], g[:3, 2], g[:3, 3] = d, n, np.cross(d, n), (a + b) / 2 + d * (W - inset)
        s.box(group, mat, (0, 0, 0), (W, W, W), rot=g, rnd=0.0, op=SUB)


def car(s, which, m, round_wheels=False, spin=0.0, bumper=True):
    """A car at m (its origin the ground under its middle, facing +z, the game's size): car_assets' files and, of solids,
    the digger's glass and the red car's bumper (bumper=False: the one it has lost). 'ff' is the game's body as it is, its
    own FunFrock at the wheel: only a film drawn without FACES' FunFrock uses it."""
    if which == 'ff':
        s.mesh(os.path.join(ASSETS, CARS[which]), m @ Sc(0.001), smooth_deg=28, spec=0.35, shin=40)
        return
    car_assets()
    g = lambda n: os.path.join(GEN, n + '.tri')
    mm = m @ Sc(0.001)
    if which.startswith('digger'):
        s.mesh(g('digger_soft'), mm, smooth_deg=50, spec=0.35, shin=40)
        s.mesh(g('digger_bright'), mm, smooth_deg=50, spec=0.45, shin=50)
        with s.push(m):
            for n, pane in enumerate(DIGGER_PANES):
                _pane(s, 'dg_pane%d' % n, 'digger_glass', [np.array(p) / 1000.0 for p in pane])
        return
    s.mesh(g('ff_soft'), mm, smooth_deg=60, spec=0.5, shin=60)
    s.mesh(g('ff_raw'), mm, smooth_deg=28, spec=0.35, shin=40)
    s.mesh(g('ff_tyres'), mm, smooth_deg=40, spec=0.22, shin=14)
    s.mesh(g('ff_bright'), mm, smooth_deg=50, spec=0.9, shin=70)
    if bumper:
        with s.push(m):         # the bumper it hangs by: a chrome bar across its nose on two stays
            s.capsule('ffbump', 'chrome', (-0.4, 0.3, 0.76), (0.4, 0.3, 0.76), 0.035)
            for sx in (-0.3, 0.3):
                s.capsule('ffbump', 'chrome', (sx, 0.3, 0.6), (sx, 0.3, 0.76), 0.025, k=0.02)


def loose_wheel(s, m):
    """One of the red car's wheels alone: its middle at m's origin, its axle m's x."""
    car_assets()
    s.mesh(os.path.join(GEN, 'ff_wheel_tyres.tri'), m @ Sc(0.001), smooth_deg=40, spec=0.22, shin=14)
    s.mesh(os.path.join(GEN, 'ff_wheel_bright.tri'), m @ Sc(0.001), smooth_deg=50, spec=0.9, shin=70)


# ---------------------------------------------------------------- FunFrock whole
FFS_POSE = dict(lean=0.0, twist=0.0, head_yaw=0.0, head_pitch=0.0, head_roll=0.0, shoulders=0.0,
                hand_l=None, hand_l_fw=None, hand_l_palm=None, hand_l_curl=0.4, hand_l_spread=0.3, hand_l_point=0.0,
                hand_r=None, hand_r_fw=None, hand_r_palm=None, hand_r_curl=0.4, hand_r_spread=0.3, hand_r_point=0.0,
                laugh=0.0)
FFS_H = 1.52          # his height, as the game's body
FFS_SHOULDER = 1.1


def funfrock(s, pose=None, head=None, face=None):
    """FunFrock whole, standing, the origin between his feet, facing +z, the game's size (1.52 high): the bell of his robe, the
    dark cloak down his back, the sash, huge shoulders, big pale hands. head(s, face): his head at its frame (its middle the
    origin; FACES' models3.funfrock_head) -- left out, a block with the game's scowl. Returns his hands' places (world)."""
    p = dict(FFS_POSE)
    if pose:
        p.update(pose)
    out = {}
    bd = 'ffs_body'
    s.ccone(bd, 'ffs_robe', (0, 0.03, 0), (0, 0.62, 0), 0.36, 0.3, rnd=0.05, k=0.05)
    with s.push(T(0, 0.6, 0) @ Rx(p['lean']) @ Ry(p['twist'])):
        sy = 0.5 + 0.035 * p['shoulders']
        s.rcone(bd, 'ffs_robe', (0, -0.02, 0), (0, 0.36, 0.0), 0.3, 0.27, k=0.06)
        s.ellipsoid(bd, 'ffs_robe', (0, 0.08, 0.07), (0.27, 0.22, 0.2), k=0.08)                 # his belly
        for side in (-1, 1):
            s.ellipsoid(bd, 'ffs_robe', (side * 0.25, sy - 0.04, -0.01), (0.17, 0.13, 0.17), k=0.09)
        # the cloak: dark, over his back and shoulders' rear (painted), its ragged hem; the sash
        s.ellipsoid(bd, 'ffs_cloak', (0, 0.05, -0.33), (0.5, 0.75, 0.3), op=PAINT, k=0.004)
        s.ellipsoid(bd, 'ffs_cloak', (0, sy + 0.1, 0.0), (0.27, 0.2, 0.3), op=PAINT, k=0.004)
        for sgn in (-1, 1):
            s.box(bd, 'ffs_sash', (sgn * 0.15, 0.2, 0), (0.17, 0.02, 0.5), rot=Rz(sgn * 14), rnd=0.004, op=PAINT, k=0.003)
        inv = np.linalg.inv(T(0, 0.6, 0) @ Rx(p['lean']) @ Ry(p['twist']))
        for side, key in ((-1, 'hand_l'), (1, 'hand_r')):
            sh = vec(side * 0.36, sy - 0.03, 0.0)
            tgt, fw, pn = p[key], p[key + '_fw'], p[key + '_palm']
            if tgt is None:
                tgt = sh + vec(side * 0.1, -0.46, 0.06); fw = vec(0, -1, 0.15) if fw is None else fw; pn = vec(-side, 0, 0.2) if pn is None else pn
            else:
                tgt = (inv @ np.append(np.asarray(tgt, float), 1.0))[:3]
                fw = None if fw is None else (inv @ np.append(np.asarray(fw, float), 0.0))[:3]
                pn = None if pn is None else (inv @ np.append(np.asarray(pn, float), 0.0))[:3]
            if fw is None:
                fw = unit(tgt - sh)
            if pn is None:
                pn = vec(0, -1, 0.2)
            palm, el, wr = M2.arm(s, 'ffs_arms', 'ffs_hand_l' if side < 0 else 'ffs_hand_r', side, sh, tgt, fw, pn, 0.3, 0.3, 0.13, 0.11, 0.075,
                                  'ffs_robe', 'ffs_skin', p[key + '_curl'], p[key + '_spread'], hand_size=1.75, point=p[key + '_point'],
                                  pole=(side * 0.9, -0.5, -0.5))
            out[key] = palm
        s.rcone('ffs_neck', 'ffs_skin', (0, sy + 0.04, 0.0), (0, sy + 0.16, 0.03), 0.11, 0.1)
        with s.push(T(0, sy + 0.33, 0.05) @ Sc(1.25) @ T(0, -0.12, 0) @ Ry(p['head_yaw']) @ Rx(p['head_pitch']) @ Rz(p['head_roll']) @ T(0, 0.12, 0)):
            out['head'] = s.world((0, 0, 0))
            if head is not None:
                head(s, face)
            else:
                hd = 'ffs_head'
                lg = p['laugh']
                s.rbox(hd, 'ffs_skin', (0, 0.03, 0), (0.11, 0.13, 0.11), R=0.05, rnd=0.03, k=0.03)
                s.ellipsoid(hd, 'ffs_skin', (0, -0.09 - 0.03 * lg, 0.03), (0.14, 0.07, 0.13), k=0.04)       # the jaw
                s.ellipsoid(hd, 'ffs_skin', (0, -0.02, 0.12), (0.035, 0.04, 0.04), k=0.02)
                for side in (-1, 1):
                    s.ellipsoid(hd, 'ffs_dark', (side * 0.05, 0.045, 0.1), (0.04, 0.022, 0.03), rot=Rz(-side * 22), op=PAINT, k=0.003)
                s.ellipsoid(hd, 'ffs_dark', (0, -0.085 - 0.02 * lg, 0.13), (0.075, 0.008 + 0.035 * lg, 0.05), op=PAINT, k=0.003)
                s.rcone('ffs_tuft', 'ffs_hair', (0, 0.15, 0), (0.01, 0.3, -0.02), 0.03, 0.05)
    return out


# ---------------------------------------------------------------- Twinsen in the dream
def dream_materials(s):
    """Twinsen's everyday clothes on models.twinsen's body (call BEFORE models.materials: the suit's materials are given the
    jeans' blue, and `dress_dream` paints his jumper over his body and arms)."""
    s.mat('suit', srgb(44, 84, 150), 0.12, 12)
    s.mat('suit_white', srgb(44, 84, 150), 0.12, 12)
    s.mat('suit_dark', srgb(30, 32, 40), 0.08, 10)


def dress_dream(s):
    """(after models.twinsen in the same frame) his jumper over the overalls' top."""
    for g in ('tw_body', 'tw_arms'):
        if g in s.groups:
            c = s.world((0, 0.2, 0))
            # (the painter is in the world's frame: a ball that takes in his whole top)
            s.groups[g].append((SPHERE, s.mat_ids['dj_jumper'], PAINT, 0.002, [0.75 * float(np.linalg.svd(s.M[:3, :3], compute_uv=False).max())] + [0.0] * 7, T(*c)))


# ---------------------------------------------------------------- the bedroom
PILLOW = (0.0, 0.0, 0.0)       # the bed's frame: its origin where his head lies on the pillow, +y up, +z toward the foot, +x his left


def _grain(s, group, at, along, across, into, n, seed, length=(0.05, 0.2), width=(0.0008, 0.0022)):
    """Wood grain painted on a face: n fine streaks along `along` (a unit way), scattered over the face from its middle `at`
    by up to `across` = (half its length along the grain, half its width); into: the way through the face. Most a shade
    under the wood, a few dark; they are paint (no solid's shape changes), so they cost nothing but where the wood is seen."""
    rng = np.random.default_rng(seed)
    a = unit(along); d = unit(into); b = np.cross(d, a)
    rot = np.eye(4); rot[:3, 0] = b; rot[:3, 1] = a; rot[:3, 2] = d
    for i in range(n):
        ln = rng.uniform(*length); w = rng.uniform(*width)
        c = np.asarray(at, float) + a * rng.uniform(-1, 1) * max(0.0, across[0] - ln * 0.5) + b * rng.uniform(-1, 1) * across[1]
        bow = np.eye(4) if rng.random() < 0.7 else Rz(rng.uniform(-4, 4))            # (some run a little off true)
        s.ellipsoid(group, 'bed_grain_dark' if i % 6 == 0 else 'bed_grain', c, (w, ln, 0.02), rot=rot @ bow, op=PAINT, k=0.002)


def bed(s, lump=1.0):
    """The bed's head end (the game's scene 0): the wooden headboard, the cream pillow, the teal duvet up to his chest, the
    bedside table by his head with the candle on it, the papered wall behind. His head lies at the origin, his feet toward +z.
    Made to be seen large: the headboard is planks in a frame (grooves between them, the grain down them, a moulding under
    the top rail, knobs on the posts), the duvet is quilted in lozenges as the game's is, the linen has its seams, the paper
    its close dark spots, the floor is the game's terracotta tiles laid cornerwise."""
    b = 'bed'
    hb = 'bedhead'
    s.rbox(hb, 'bed_wood', (0, 0.12, -0.42), (0.62, 0.42, 0.035), R=0.03, rnd=0.02)
    for i in range(1, 7):                    # the planks' joints: shallow grooves
        x = -0.62 + i * 1.24 / 7
        s.box(hb, 'bed_wood_dark', (x, 0.12, -0.385), (0.0035, 0.44, 0.006), rnd=0.002, op=SUB, k=0.004)
    s.rbox(hb, 'bed_wood_dark', (0, 0.56, -0.42), (0.66, 0.035, 0.05), R=0.03, rnd=0.02, k=0.02)
    s.capsule(hb, 'bed_wood_dark', (-0.6, 0.5, -0.378), (0.6, 0.5, -0.378), 0.012, k=0.012)            # the moulding under the rail
    s.capsule(hb, 'bed_wood', (-0.6, 0.468, -0.38), (0.6, 0.468, -0.38), 0.007, k=0.008)
    for sx in (-0.62, 0.62):
        s.rbox(hb, 'bed_wood_dark', (sx, 0.1, -0.42), (0.045, 0.5, 0.05), R=0.02, rnd=0.02, k=0.02)
        s.sphere(hb, 'bed_wood_dark', (sx, 0.655, -0.42), 0.05, k=0.03)                                 # the post's knob
        s.torus(hb, 'bed_wood_dark', (sx, 0.6, -0.42), 0.045, 0.012, k=0.01)
    for i in range(7):                       # the grain: down each plank, each plank's own
        x = -0.62 + (i + 0.5) * 1.24 / 7
        _grain(s, hb, (x, 0.1, -0.385), (0, 1, 0), (0.4, 0.075), (0, 0, 1), 9, 40 + i, length=(0.1, 0.36))
    _grain(s, hb, (0, 0.56, -0.37), (1, 0, 0), (0.64, 0.028), (0, 0, 1), 14, 60, length=(0.1, 0.4))
    _grain(s, hb, (0, 0.595, -0.42), (1, 0, 0), (0.64, 0.04), (0, 1, 0), 14, 61, length=(0.1, 0.4))
    for sx in (-0.62, 0.62):
        _grain(s, hb, (sx, 0.1, -0.37), (0, 1, 0), (0.48, 0.035), (0, 0, 1), 7, 62 + int(sx > 0), length=(0.08, 0.3))
        _grain(s, hb, (sx + (0.045 if sx < 0 else -0.045), 0.1, -0.42), (0, 1, 0), (0.48, 0.04), (1, 0, 0), 7, 64 + int(sx > 0), length=(0.08, 0.3))
    s.rbox(b, 'bed_sheet', (0, -0.26, 0.55), (0.58, 0.1, 1.0), R=0.05, rnd=0.05)
    s.box(b, 'bed_hem', (0, -0.215, 0.55), (0.7, 0.0035, 1.2), op=PAINT, k=0.003)                         # the sheet's edge: a seam round the mattress
    # the pillow: plump, dented where his head lies; its seam round its edge, a hemmed border at each end
    s.ellipsoid('pillow', 'bed_pillow', (0, -0.115, -0.12), (0.42, 0.095, 0.25), k=0.04)
    s.ellipsoid('pillow', 'bed_pillow', (-0.26, -0.1, -0.12), (0.17, 0.1, 0.22), k=0.08)
    s.ellipsoid('pillow', 'bed_pillow', (0.26, -0.1, -0.12), (0.17, 0.1, 0.22), k=0.08)
    s.ellipsoid('pillow', 'bed_pillow', (0, 0.03, -0.02), (0.15, 0.1, 0.16), op=SUB, k=0.05)
    s.box('pillow', 'bed_hem', (0, -0.118, -0.12), (0.6, 0.003, 0.4), op=PAINT, k=0.003)
    for sx in (-1, 1):
        s.box('pillow', 'bed_hem', (sx * 0.375, -0.1, -0.12), (0.003, 0.2, 0.4), op=PAINT, k=0.003)
    # the duvet: over him from the chest down, its folded edge, a lump for his body and knees
    d = 'duvet'
    s.rbox(d, 'bed_duvet', (0, -0.15, 0.95), (0.6, 0.07, 0.62), R=0.08, rnd=0.06, k=0.05)
    s.ellipsoid(d, 'bed_duvet', (0, -0.08, 0.72), (0.27 * lump, 0.15 * lump, 0.42), k=0.12)
    s.ellipsoid(d, 'bed_duvet', (0.02, -0.06, 1.2), (0.2 * lump, 0.17 * lump, 0.3), k=0.12)
    s.capsule(d, 'bed_duvet_dark', (-0.55, -0.075, 0.36), (0.55, -0.075, 0.36), 0.045, k=0.05)
    # (quilted in lozenges: the stitching's lines are paint on whatever the duvet's shape is there, a paler line beside
    # each where the padding catches the light, a button where they cross)
    step = 0.21
    for sgn in (-1, 1):
        for i in range(-7, 8):
            rot = Ry(sgn * 45)
            c = (i * step, 0.0, 0.98)
            s.box(d, 'bed_quilt', c, (0.0045, 0.4, 1.4), rot=rot, op=PAINT, k=0.004)
            s.box(d, 'bed_quilt_light', (c[0] + 0.016, 0.0, c[2]), (0.004, 0.4, 1.4), rot=rot, op=PAINT, k=0.006)
    s.box(d, 'bed_duvet', (0, 0.0, 0.33), (0.7, 0.4, 0.085), op=PAINT, k=0.01)                             # (the fold over its edge is plain)
    s.box(d, 'bed_duvet_dark', (0, -0.075, 0.345), (0.7, 0.2, 0.05), op=PAINT, k=0.02)
    s.box(d, 'bed_quilt_light', (0, 0.0, 0.412), (0.7, 0.4, 0.004), op=PAINT, k=0.004)                     # its piping
    # the wall: teal paper, its close dark spots (the game's), a wooden rail and a skirting
    s.box('wall', 'wallpaper', (0, 0.6, -0.56), (3.0, 1.6, 0.05))
    rng = np.random.default_rng(4)
    for i in range(110):
        x, y = rng.uniform(-2.2, 2.2), rng.uniform(-0.6, 1.7)
        s.ellipsoid('wall', 'wallpaper_dark', (x, y, -0.5), (rng.uniform(0.025, 0.05), rng.uniform(0.02, 0.04), 0.04), rot=Rz(rng.uniform(0, 180)), op=PAINT, k=0.002)
    for i in range(300):                     # (smaller ones between them, and darker)
        x, y = rng.uniform(-2.2, 2.2), rng.uniform(-0.4, 1.7)
        s.ellipsoid('wall', 'wallpaper_spot' if i % 3 else 'wallpaper_dark', (x, y, -0.5), (rng.uniform(0.01, 0.024), rng.uniform(0.008, 0.018), 0.04), rot=Rz(rng.uniform(0, 180)), op=PAINT, k=0.002)
    s.box('wallrail', 'wall_wood', (0, -0.42, -0.5), (3.0, 0.06, 0.03), rnd=0.01)
    s.capsule('wallrail', 'wall_wood', (-3.0, -0.355, -0.475), (3.0, -0.355, -0.475), 0.012, k=0.01)
    _grain(s, 'wallrail', (0, -0.42, -0.47), (1, 0, 0), (2.4, 0.05), (0, 0, 1), 36, 70, length=(0.15, 0.5))
    s.box('floor', 'tile', (0, -0.75, 1.0), (3.0, 0.03, 2.0))
    ts = 0.3                                  # a tile's side; laid cornerwise, every other one a shade darker, grout between
    for i in range(-9, 10):
        for j in range(-9, 10):
            cx, cz = (i - j) * ts * 0.7071, 1.0 + (i + j) * ts * 0.7071
            if (i + j) % 2 or abs(cx) > 3.0 or abs(cz - 1.0) > 2.0:
                continue
            s.box('floor', 'tile_b', (cx, -0.72, cz), (ts * 0.5, 0.02, ts * 0.5), rot=Ry(45), op=PAINT, k=0.002)
    for sgn in (-1, 1):
        for i in range(-12, 12):
            s.box('floor', 'grout', ((i + 0.5) * ts * 1.4142, -0.72, 1.0), (0.004, 0.02, 4.5), rot=Ry(sgn * 45), op=PAINT, k=0.003)


TABLE_AT = (-0.98, -0.22, -0.2)      # the bedside table's top (his right, as he lies: the game's is at the bed's head)


def candle(s, t=0.0, lit=1.0, at=None):
    """The bedside table and the candle in its brass stick; the flame leans and gutters with t. Returns the flame's place."""
    x, y, z = at if at is not None else TABLE_AT
    s.rbox('table', 'bed_wood', (x, y - 0.26, z), (0.24, 0.25, 0.22), R=0.02, rnd=0.015)
    s.rbox('table', 'bed_wood_dark', (x, y, z), (0.27, 0.02, 0.25), R=0.02, rnd=0.012, k=0.01)
    # (seen large: its top's grain, a drawer in its front with a brass knob, the grain of its front and side)
    _grain(s, 'table', (x, y + 0.02, z), (1, 0, 0), (0.25, 0.23), (0, 1, 0), 26, 80, length=(0.08, 0.3))
    s.box('table', 'bed_wood_dark', (x, y - 0.11, z + 0.22), (0.2, 0.07, 0.004), rnd=0.002, op=SUB, k=0.004)
    s.box('table', 'bed_wood', (x, y - 0.11, z + 0.215), (0.185, 0.056, 0.006), rnd=0.004, k=0.004)
    s.sphere('table', 'brass', (x, y - 0.11, z + 0.232), 0.014, k=0.004)
    _grain(s, 'table', (x, y - 0.26, z + 0.22), (1, 0, 0), (0.22, 0.23), (0, 0, 1), 18, 81, length=(0.08, 0.3))
    _grain(s, 'table', (x + 0.24, y - 0.26, z), (0, 1, 0), (0.24, 0.2), (1, 0, 0), 18, 82, length=(0.08, 0.3))
    c = 'candle'
    s.ccone(c, 'brass', (x, y + 0.02, z), (x, y + 0.035, z), 0.075, 0.07, rnd=0.008)
    s.torus(c, 'brass', (x, y + 0.04, z), 0.07, 0.01)
    s.ccone(c, 'brass', (x, y + 0.035, z), (x, y + 0.15, z), 0.018, 0.014, rnd=0.004, k=0.01)
    s.sphere(c, 'brass', (x, y + 0.09, z), 0.026, k=0.01)
    s.ccone(c, 'brass', (x, y + 0.15, z), (x, y + 0.175, z), 0.02, 0.034, rnd=0.004, k=0.01)
    s.torus(c, 'brass', (x + 0.085, y + 0.06, z), 0.022, 0.006, rot=Rx(90))                 # its finger ring
    top = y + 0.33
    s.cyl('wax', 'wax', (x, y + 0.17, z), (x, top, z), 0.019, rnd=0.006)
    s.sphere('wax', 'wax', (x + 0.014, top - 0.03, z + 0.008), 0.009, k=0.008)              # a run of wax
    # (the candle stands under its own flame and shades the table round its foot. The renderer follows a lamp's shadow
    # only through the boxes of the groups its ray meets, and the candle's own is as narrow as the candle -- the shade was
    # cut off square at that box's outline. Four grains of wax sunk in the table's wood make the box the table's width.)
    for sx in (-0.26, 0.26):
        for sz in (-0.24, 0.24):
            s.sphere('wax', 'wax', (x + sx, y - 0.05, z + sz), 0.0005)
    s.capsule('wick', 'wick', (x, top, z), (x + 0.002, top + 0.018, z), 0.0025)
    fx = 0.006 * math.sin(t * 7.3) + 0.004 * math.sin(t * 13.1)
    fl = (x + fx, top + 0.05, z)
    if lit > 0.02:
        h = 0.045 * lit * (1 + 0.12 * math.sin(t * 17.0) + 0.08 * math.sin(t * 29.0))
        s.rcone('flame', 'flame_out', (x, top + 0.022, z), (x + fx * 2, top + 0.022 + h * 1.5, z), 0.014 * lit, 0.003)
        s.rcone('flame2', 'flame_hot', (x, top + 0.024, z), (x + fx, top + 0.02 + h * 0.9, z), 0.009 * lit, 0.002)
    return fl


def zoe_arm(s, palm, fw, pn, from_=(0.9, 0.7, 0.5), curl=0.3, spread=0.25, scale=1.0, mat='zoe_skin', sleeve=None, name='zo'):
    """An arm reaching in to put its hand at palm (the fingers along fw, the palm facing pn), from a shoulder at from_ out of the
    picture: Zoe's, bare, slender (her colours: models2) -- or with scale and a sleeve another's (the giant's)."""
    palm = np.asarray(palm, float); sh = np.asarray(from_, float)
    return M2.arm(s, name + '_arm', name + '_hand', 1, sh, palm, fw, pn, 0.36 * scale, 0.36 * scale, 0.042 * scale, 0.034 * scale, 0.028 * scale,
                  sleeve or mat, mat, curl, spread, hand_size=0.9 * scale, pole=(0.2, 1.0, -0.2))
