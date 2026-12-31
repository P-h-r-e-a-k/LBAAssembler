"""The second opening film's own rooms and things (tools/OpeningFilm/film7.py): pictures on sheets, the house's wallpaper
and its wall of mementos, the Tavern's door left standing, the quay's lamp."""
import math
import os
import numpy as np
from scenelib import *


def materials(s):
    m = s.mat
    m('s7_wood', srgb(124, 78, 44), 0.25, 30)
    m('s7_wood_dark', srgb(74, 44, 24), 0.25, 30)
    m('s7_wood_red', srgb(150, 84, 44), 0.35, 40)
    m('s7_gilt', srgb(214, 164, 58), 0.9, 60, refl=0.15)
    m('s7_gilt_dark', srgb(150, 104, 30), 0.6, 40)
    m('s7_plaster', srgb(70, 108, 150), 0.02, 6)
    m('s7_brass', srgb(206, 168, 70), 0.9, 70, refl=0.2)
    m('s7_iron', srgb(40, 40, 46), 0.5, 40)
    m('s7_stone', srgb(150, 146, 136), 0.05, 10)
    m('s7_stone_dark', srgb(100, 98, 94), 0.05, 10)
    m('s7_white', srgb(238, 236, 228), 0.1, 16)
    m('s7_cream', srgb(232, 220, 190), 0.05, 10)
    m('s7_red', srgb(190, 40, 36), 0.3, 30)
    m('s7_glass', srgb(150, 190, 170), 0.9, 120, refl=0.4)
    m('s7_froth', srgb(250, 246, 232), 0.05, 6)
    m('s7_ale', srgb(196, 130, 30), 0.6, 60)
    m('s7_tile', srgb(170, 92, 60), 0.15, 20)
    m('s7_tile_dark', srgb(120, 62, 42), 0.1, 16)
    m('s7_teal', srgb(34, 130, 136), 0.08, 12)
    m('s7_teal_dark', srgb(22, 92, 100), 0.08, 12)
    m('s7_pillow', srgb(240, 230, 204), 0.03, 6)
    m('s7_sheet', srgb(236, 236, 240), 0.03, 6)
    m('s7_wax', srgb(238, 228, 198), 0.3, 20)
    m('s7_black', srgb(20, 20, 24), 0.3, 30)
    m('s7_spider', srgb(26, 22, 22), 0.4, 30)
    m('s7_sun', (3.0, 2.4, 1.5), 0, 1, flags=GLOW)
    m('s7_skyglow', (1.5, 1.75, 2.1), 0, 1, flags=GLOW)
    m('s7_rainglow', (0.42, 0.47, 0.55), 0, 1, flags=GLOW)
    m('s7_nightglow', (0.05, 0.07, 0.12), 0, 1, flags=GLOW)
    m('s7_lampglow', (2.6, 1.9, 0.9), 0, 1, flags=GLOW)
    m('s7_cal', srgb(240, 238, 226), 0.02, 6)
    m('s7_ink', srgb(170, 30, 30), 0.02, 6)
    m('s7_dust', srgb(214, 190, 150), 0.0, 4)
    m('s7_rope', srgb(190, 160, 110), 0.02, 6)
    m('s7_cloth', srgb(246, 240, 226), 0.02, 6)
    m('s7_check', srgb(200, 50, 44), 0.02, 6)


def sheet_tri(path, img, w, h, shade=1.0):
    """A picture on a flat sheet: w by h in the xy plane about the origin, its face toward +z. img: h x w x 3, 0..1, its first
    row the top."""
    img = np.clip(np.asarray(img, float), 0, 1)
    rgba = np.concatenate([np.round(img * 255).astype(np.uint8), np.full(img.shape[:2] + (1,), 255, np.uint8)], axis=2)
    mats = [(128, 128, 128, img.shape[1], img.shape[0], rgba.tobytes())]
    rec = np.zeros(2, np.dtype([('m', '<i4'), ('v', '<f4', (3, 8))]))
    c = [(-w / 2, -h / 2, 0, 0, 1), (w / 2, -h / 2, 0, 1, 1), (w / 2, h / 2, 0, 1, 0), (-w / 2, h / 2, 0, 0, 0)]
    for i, ix in enumerate(((0, 1, 2), (0, 2, 3))):
        for j, q in enumerate(ix):
            x, y, z, u, v = c[q]
            rec['v'][i, j] = (x, y, z, u, v, shade, shade, shade)
    tmp = path + '.%d' % os.getpid()
    write_tri_raw(tmp, mats, rec)
    os.replace(tmp, path)


def wallpaper(path, w=6.0, h=2.2, px=260):
    """The house's paper, as the game's rooms have it: a deep blue with a scatter of paler leaves."""
    if os.path.exists(path):
        return path
    from PIL import Image, ImageDraw, ImageFilter
    W, H = int(w * px), int(h * px)
    im = Image.new('RGB', (W, H), (38, 78, 124))
    d = ImageDraw.Draw(im)
    rng = np.random.RandomState(7)
    step = int(0.13 * px)
    for j in range(-1, H // step + 2):
        for i in range(-1, W // step + 2):
            x = i * step + (step // 2 if j % 2 else 0) + rng.randint(-6, 7); y = j * step + rng.randint(-6, 7)
            a = rng.uniform(0, math.pi); L = step * rng.uniform(0.30, 0.42); wd = L * 0.5
            col = [(74, 124, 164), (58, 104, 150), (96, 150, 180), (28, 60, 104)][rng.randint(0, 4)]
            layer = Image.new('L', (int(L * 2.4), int(L * 2.4)), 0)
            ImageDraw.Draw(layer).ellipse([L * 0.2, L * 1.2 - wd, L * 2.2, L * 1.2 + wd], fill=255)
            layer = layer.rotate(math.degrees(a), resample=Image.BICUBIC)
            im.paste(col, (int(x - L * 1.2), int(y - L * 1.2)), layer)
    im = im.filter(ImageFilter.GaussianBlur(1.2))
    n = np.asarray(im, float) / 255.0
    n = n * (0.93 + 0.07 * rng.rand(H, W, 1))
    sheet_tri(path, n ** 2.2 if False else n, w, h)
    return path


def frame_rect(s, name, c, w, h, mat='s7_gilt', t=0.05, d=0.035):
    """A picture's frame round a sheet w by h at c (on a wall whose face is +z)."""
    x, y, z = c
    for sy in (-1, 1):
        s.box(name, mat, (x, y + sy * (h / 2 + t / 2), z), (w / 2 + t, t / 2, d), rnd=0.012)
    for sx in (-1, 1):
        s.box(name, mat, (x + sx * (w / 2 + t / 2), y, z), (t / 2, h / 2 + t, d), rnd=0.012)
    for sx in (-1, 1):
        for sy in (-1, 1):
            s.sphere(name, 's7_gilt_dark', (x + sx * (w / 2 + t / 2), y + sy * (h / 2 + t / 2), z + d), t * 0.42, k=0.006)


def spider(s, at, name='spider', legs=0.0):
    x, y, z = at
    s.capsule(name + '_thread', 'web', (x, y + 0.0, z), (x, y + 0.6, z), 0.0006)
    s.ellipsoid(name, 's7_spider', (x, y - 0.012, z), (0.011, 0.014, 0.011))
    s.sphere(name, 's7_spider', (x, y + 0.004, z + 0.004), 0.007, k=0.003)
    for sx in (-1, 1):
        for j in range(4):
            a = math.radians(-40 + j * 28 + 8 * math.sin(legs + j))
            k1 = vec(x + sx * 0.02, y + 0.012 + 0.006 * math.sin(a), z + 0.014 * math.sin(a))
            s.capsule(name + '_legs', 's7_spider', (x + sx * 0.006, y - 0.004, z), k1, 0.0016)
            s.capsule(name + '_legs', 's7_spider', k1, k1 + vec(sx * 0.012, -0.03, 0.004 * math.sin(a)), 0.0013)


def door_frame(s, open_deg=0.0, fall=0.0, name='tdoor'):
    """The Tavern's front door in its frame, left standing on the doorstep (the current frame: the threshold's middle, the
    street at +z). open_deg: the door swung in on its hinges (at -x); fall: the whole of it tipped over backward (degrees)."""
    W, H = 0.50, 1.42
    with s.push(Rx(-fall)):
        for sx in (-1, 1):
            s.box(name + '_frame', 's7_wood_dark', (sx * (W + 0.05), H / 2, 0), (0.05, H / 2 + 0.05, 0.07), rnd=0.012)
        s.box(name + '_frame', 's7_wood_dark', (0, H + 0.05, 0), (W + 0.1, 0.05, 0.07), rnd=0.012)
        s.box(name + '_sign', 's7_wood_red', (0, H + 0.26, 0), (0.36, 0.12, 0.025), rnd=0.02)
        s.ellipsoid(name + '_sign', 's7_brass', (0, H + 0.26, 0.022), (0.2, 0.06, 0.012))
        with s.push(T(-W, 0, 0) @ Ry(open_deg) @ T(W, 0, 0)):
            s.box(name, 's7_wood_red', (0, H / 2, 0), (W - 0.008, H / 2 - 0.008, 0.028), rnd=0.012)
            for j in range(-1, 2):
                s.box(name, 's7_wood_dark', (j * 0.3, H / 2, 0.0), (0.006, H / 2 - 0.02, 0.031), rnd=0.002, op=PAINT, k=0.002)
            for y in (0.22, H - 0.22):
                s.box(name + '_iron', 's7_iron', (-0.16, y, 0.03), (0.3, 0.022, 0.006), rnd=0.004)
            for sz in (-1, 1):
                s.sphere(name + '_knob', 's7_brass', (W - 0.1, 0.68, sz * 0.05), 0.03)
            s.box(name + '_pane', 's7_glass', (0, H - 0.3, 0), (0.17, 0.12, 0.03), rnd=0.01)


def tankard(s, at, froth=1.0, name='tankard'):
    x, y, z = at
    s.ccone(name, 's7_glass', (x, y, z), (x, y + 0.11, z), 0.034, 0.04, rnd=0.004)
    s.cyl(name + '_ale', 's7_ale', (x, y + 0.012, z), (x, y + 0.096, z), 0.03, rnd=0.002)
    s.torus(name, 's7_glass', (x + 0.045, y + 0.055, z), 0.028, 0.007, rot=Rx(90))
    if froth > 0:
        s.ellipsoid(name + '_froth', 's7_froth', (x, y + 0.108 + 0.016 * froth, z), (0.04, 0.024 * froth + 0.004, 0.04), k=0.01)
        s.sphere(name + '_froth', 's7_froth', (x - 0.018, y + 0.125 * froth + 0.0, z + 0.012), 0.02 * froth, k=0.02)


def table_cloth(s, at, name='ttable', flap=0.0):
    """A small round tavern table under a checked cloth, a chair by it."""
    x, y, z = at
    s.cyl(name, 's7_wood_dark', (x, y, z), (x, y + 0.03, z), 0.2, rnd=0.01)
    s.capsule(name, 's7_wood_dark', (x, y, z), (x, y + 0.56, z), 0.035)
    s.cyl(name, 's7_wood', (x, y + 0.56, z), (x, y + 0.59, z), 0.36, rnd=0.01)
    s.cyl(name + '_cloth', 's7_cloth', (x, y + 0.588, z), (x, y + 0.6, z), 0.372, rnd=0.006)
    for j in range(12):
        a = j * math.pi / 6
        lift = flap * 0.09 * max(0.0, math.sin(a + 0.6))
        p0 = vec(x + 0.37 * math.cos(a), y + 0.59, z + 0.37 * math.sin(a))
        p1 = p0 + vec(0.03 * math.cos(a), -0.15 + lift, 0.03 * math.sin(a))
        s.rcone(name + '_cloth', 's7_cloth' if j % 2 else 's7_check', p0, p1, 0.085, 0.07, k=0.03)


def chair(s, at, turn=0.0, name='tchair'):
    with s.push(T(*at) @ Ry(turn)):
        for sx in (-1, 1):
            s.box(name, 's7_wood_dark', (sx * 0.15, 0.17, 0.15), (0.02, 0.17, 0.02), rnd=0.006)
            s.box(name, 's7_wood_dark', (sx * 0.15, 0.37, -0.15), (0.02, 0.37, 0.02), rnd=0.006)
        s.box(name, 's7_wood', (0, 0.35, 0), (0.18, 0.02, 0.18), rnd=0.012)
        for y in (0.5, 0.66):
            s.box(name, 's7_wood', (0, y, -0.15), (0.15, 0.03, 0.012), rnd=0.008)


def quay_lamp(s, at, lit=0.0, name='qlamp'):
    x, y, z = at
    s.rcone(name, 's7_iron', (x, y, z), (x, y + 0.25, z), 0.07, 0.04, k=0.02)
    s.capsule(name, 's7_iron', (x, y + 0.2, z), (x, y + 2.3, z), 0.03)
    s.box(name, 's7_iron', (x, y + 2.33, z), (0.11, 0.015, 0.11), rnd=0.008)
    s.box(name + '_glass', 's7_lampglow' if lit > 0.5 else 's7_glass', (x, y + 2.47, z), (0.085, 0.12, 0.085), rnd=0.02)
    s.ccone(name, 's7_iron', (x, y + 2.59, z), (x, y + 2.7, z), 0.13, 0.02, rnd=0.004)
    s.sphere(name, 's7_iron', (x, y + 2.72, z), 0.025)


def calendar(s, at, crossed=9, name='cal'):
    """A wall calendar's page (on a wall facing +z): a grid of days, the first `crossed` crossed out in red."""
    x, y, z = at
    s.box(name, 's7_cal', (x, y, z), (0.2, 0.26, 0.006), rnd=0.004)
    s.box(name, 's7_red', (x, y + 0.215, z + 0.003), (0.2, 0.045, 0.006), rnd=0.004)
    s.capsule(name, 's7_iron', (x, y + 0.27, z), (x, y + 0.3, z + 0.012), 0.006)
    n = 0
    for r in range(4):
        for c in range(6):
            cx, cy = x - 0.15 + c * 0.06, y + 0.12 - r * 0.085
            s.box(name + '_sq', 's7_stone', (cx, cy, z + 0.004), (0.022, 0.03, 0.004), rnd=0.002)
            if n < crossed:
                for sgn in (-1, 1):
                    s.box(name + '_x', 's7_ink', (cx, cy, z + 0.008), (0.03, 0.005, 0.002), rot=Rz(45 * sgn), rnd=0.001)
            n += 1


# ---------------------------------------------------------------- the bed for two
BED2_ZOE_X = 0.68          # her pillow's middle (his at 0: polar.PILLOW)


def bed2(s):
    """The dream films' bed (polar.bed: the game's scene 0, his head at the origin, his feet toward +z) made a bed for two:
    the same headboard, linen, quilted duvet, papered wall and tiled floor, wider to his left (+x), a second pillow there
    and her shape under the duvet. Zoe's head lies at (BED2_ZOE_X, 0, 0)."""
    import polar as P
    x0, x1 = -0.62, BED2_ZOE_X + 0.62
    cx, hw = (x0 + x1) / 2, (x1 - x0) / 2
    b = 'bed'
    hb = 'bedhead'
    s.rbox(hb, 'bed_wood', (cx, 0.12, -0.42), (hw, 0.42, 0.035), R=0.03, rnd=0.02)
    n = 11
    for i in range(1, n):                    # the planks' joints: shallow grooves
        x = x0 + i * 2 * hw / n
        s.box(hb, 'bed_wood_dark', (x, 0.12, -0.385), (0.0035, 0.44, 0.006), rnd=0.002, op=SUB, k=0.004)
    s.rbox(hb, 'bed_wood_dark', (cx, 0.56, -0.42), (hw + 0.04, 0.035, 0.05), R=0.03, rnd=0.02, k=0.02)
    s.capsule(hb, 'bed_wood_dark', (x0 + 0.02, 0.5, -0.378), (x1 - 0.02, 0.5, -0.378), 0.012, k=0.012)       # the moulding under the rail
    s.capsule(hb, 'bed_wood', (x0 + 0.02, 0.468, -0.38), (x1 - 0.02, 0.468, -0.38), 0.007, k=0.008)
    for sx in (x0, x1):
        s.rbox(hb, 'bed_wood_dark', (sx, 0.1, -0.42), (0.045, 0.5, 0.05), R=0.02, rnd=0.02, k=0.02)
        s.sphere(hb, 'bed_wood_dark', (sx, 0.655, -0.42), 0.05, k=0.03)                                 # the post's knob
        s.torus(hb, 'bed_wood_dark', (sx, 0.6, -0.42), 0.045, 0.012, k=0.01)
    for i in range(n):                       # the grain: down each plank, each plank's own
        x = x0 + (i + 0.5) * 2 * hw / n
        P._grain(s, hb, (x, 0.1, -0.385), (0, 1, 0), (0.4, 0.075), (0, 0, 1), 9, 40 + i, length=(0.1, 0.36))
    P._grain(s, hb, (cx, 0.56, -0.37), (1, 0, 0), (hw + 0.02, 0.028), (0, 0, 1), 22, 60, length=(0.1, 0.4))
    P._grain(s, hb, (cx, 0.595, -0.42), (1, 0, 0), (hw + 0.02, 0.04), (0, 1, 0), 22, 61, length=(0.1, 0.4))
    s.rbox(b, 'bed_sheet', (cx, -0.26, 0.55), (hw - 0.04, 0.1, 1.0), R=0.05, rnd=0.05)
    s.box(b, 'bed_hem', (cx, -0.215, 0.55), (hw + 0.1, 0.0035, 1.2), op=PAINT, k=0.003)                   # the sheet's edge: a seam round the mattress
    # the pillows: plump, each dented where a head lies; a seam round the edge, a hemmed border at each end
    for j, px in enumerate((0.0, BED2_ZOE_X)):
        pl = 'pillow%d' % j
        s.ellipsoid(pl, 'bed_pillow', (px, -0.115, -0.12), (0.33, 0.095, 0.25), k=0.04)
        s.ellipsoid(pl, 'bed_pillow', (px - 0.2, -0.1, -0.12), (0.14, 0.1, 0.22), k=0.08)
        s.ellipsoid(pl, 'bed_pillow', (px + 0.2, -0.1, -0.12), (0.14, 0.1, 0.22), k=0.08)
        s.ellipsoid(pl, 'bed_pillow', (px, 0.03, -0.02), (0.15, 0.1, 0.16), op=SUB, k=0.05)
        s.box(pl, 'bed_hem', (px, -0.118, -0.12), (0.5, 0.003, 0.4), op=PAINT, k=0.003)
        for sx in (-1, 1):
            s.box(pl, 'bed_hem', (px + sx * 0.295, -0.1, -0.12), (0.003, 0.2, 0.4), op=PAINT, k=0.003)
    # the duvet: over them from the chest down, its folded edge, a lump for each body and its knees
    d = 'duvet'
    s.rbox(d, 'bed_duvet', (cx, -0.15, 0.95), (hw - 0.02, 0.07, 0.62), R=0.08, rnd=0.06, k=0.05)
    s.ellipsoid(d, 'bed_duvet', (0, -0.08, 0.72), (0.27, 0.15, 0.42), k=0.12)
    s.ellipsoid(d, 'bed_duvet', (0.02, -0.06, 1.2), (0.2, 0.17, 0.3), k=0.12)
    s.ellipsoid(d, 'bed_duvet', (BED2_ZOE_X, -0.09, 0.7), (0.22, 0.13, 0.42), k=0.12)
    s.ellipsoid(d, 'bed_duvet', (BED2_ZOE_X - 0.03, -0.08, 1.2), (0.17, 0.14, 0.3), k=0.12)
    s.ellipsoid(d, 'bed_duvet', (BED2_ZOE_X, -0.03, 0.57), (0.17, 0.18, 0.19), k=0.12)                # (her belly's small hill)
    s.capsule(d, 'bed_duvet_dark', (x0 + 0.07, -0.075, 0.36), (x1 - 0.07, -0.075, 0.36), 0.045, k=0.05)
    step = 0.21
    for sgn in (-1, 1):
        for i in range(-7, 13):
            rot = Ry(sgn * 45)
            c = (i * step, 0.0, 0.98)
            s.box(d, 'bed_quilt', c, (0.0045, 0.4, 1.4), rot=rot, op=PAINT, k=0.004)
            s.box(d, 'bed_quilt_light', (c[0] + 0.016, 0.0, c[2]), (0.004, 0.4, 1.4), rot=rot, op=PAINT, k=0.006)
    s.box(d, 'bed_duvet', (cx, 0.0, 0.33), (hw + 0.1, 0.4, 0.085), op=PAINT, k=0.01)                       # (the fold over its edge is plain)
    s.box(d, 'bed_duvet_dark', (cx, -0.075, 0.345), (hw + 0.1, 0.2, 0.05), op=PAINT, k=0.02)
    s.box(d, 'bed_quilt_light', (cx, 0.0, 0.412), (hw + 0.1, 0.4, 0.004), op=PAINT, k=0.004)               # its piping
    # the wall: teal paper, its close dark spots (the game's), a wooden rail and a skirting
    s.box('wall', 'wallpaper', (0, 0.6, -0.56), (3.4, 1.6, 0.05))
    rng = np.random.default_rng(4)
    for i in range(130):
        x, y = rng.uniform(-2.2, 3.0), rng.uniform(-0.6, 1.7)
        s.ellipsoid('wall', 'wallpaper_dark', (x, y, -0.5), (rng.uniform(0.025, 0.05), rng.uniform(0.02, 0.04), 0.04), rot=Rz(rng.uniform(0, 180)), op=PAINT, k=0.002)
    for i in range(360):                     # (smaller ones between them, and darker)
        x, y = rng.uniform(-2.2, 3.0), rng.uniform(-0.4, 1.7)
        s.ellipsoid('wall', 'wallpaper_spot' if i % 3 else 'wallpaper_dark', (x, y, -0.5), (rng.uniform(0.01, 0.024), rng.uniform(0.008, 0.018), 0.04), rot=Rz(rng.uniform(0, 180)), op=PAINT, k=0.002)
    s.box('wallrail', 'wall_wood', (0, -0.42, -0.5), (3.4, 0.06, 0.03), rnd=0.01)
    s.capsule('wallrail', 'wall_wood', (-3.0, -0.355, -0.475), (3.4, -0.355, -0.475), 0.012, k=0.01)
    P._grain(s, 'wallrail', (0, -0.42, -0.47), (1, 0, 0), (2.4, 0.05), (0, 0, 1), 36, 70, length=(0.15, 0.5))
    s.box('floor', 'tile', (0, -0.75, 1.0), (3.4, 0.03, 2.0))
    ts = 0.3                                  # a tile's side; laid cornerwise, every other one a shade darker, grout between
    for i in range(-10, 11):
        for j in range(-10, 11):
            tx, tz = (i - j) * ts * 0.7071, 1.0 + (i + j) * ts * 0.7071
            if (i + j) % 2 or abs(tx) > 3.3 or abs(tz - 1.0) > 2.0:
                continue
            s.box('floor', 'tile_b', (tx, -0.72, tz), (ts * 0.5, 0.02, ts * 0.5), rot=Ry(45), op=PAINT, k=0.002)
    for sgn in (-1, 1):
        for i in range(-13, 13):
            s.box('floor', 'grout', ((i + 0.5) * ts * 1.4142, -0.72, 1.0), (0.004, 0.02, 4.5), rot=Ry(sgn * 45), op=PAINT, k=0.003)
