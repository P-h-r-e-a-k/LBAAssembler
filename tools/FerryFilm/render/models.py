"""The ferry film's models, built from rounded solids (scenelib): the car ferry (after the mod's own, Terrain/Citadel/
CitadelProps.Ferry.cs: the same hull, deck, ramps, wheelhouse and colours, at film detail), Twinsen (after the game's films:
the tall egg of a head, the big eyes, the pony tail in its red ring -- in the mod's green racing overalls), his
car parked on the deck (the game's own buggy, as triangles), his rod and float, and the shark's fin on
its wooden post and wheels (LBA1's "shark": a navy fin on a tall post, a cross-bar half-way down, four chunky wheels on a
cross-shaped base).

Units: a game unit / 1000 (Twinsen stands about 1.2 tall). The ferry's own frame: x across, y up from the waterline, z along,
the wheelhouse at +z -- the bow -- and the stern at -z."""
import math
import os
import numpy as np
from scenelib import *

DECK = 0.746          # the deck over the waterline, as the game's
HW, HL = 1.45, 2.70   # the hull's half width and half length, as the game's


def materials(s):
    m = s.mat
    m('hull_red', srgb(150, 28, 26), 0.35, 40)
    m('hull_dark', srgb(52, 10, 10), 0.2, 20)
    m('hull_white', srgb(226, 222, 206), 0.3, 40)
    m('deck', srgb(84, 86, 70), 0.08, 12)
    m('deck_dark', srgb(62, 64, 52), 0.08, 12)
    m('deck_line', srgb(214, 178, 60), 0.1, 12)
    m('rail', srgb(168, 170, 160), 0.6, 60)
    m('ramp', srgb(170, 146, 92), 0.15, 16)
    m('ramp_dark', srgb(70, 62, 44), 0.1, 12)
    m('house', srgb(222, 214, 184), 0.2, 30)
    m('house_trim', srgb(150, 144, 120), 0.2, 30)
    m('glass', srgb(40, 110, 96), 0.9, 120, refl=0.55)
    m('door', srgb(140, 26, 24), 0.3, 40)
    m('brass', srgb(212, 170, 70), 0.9, 80, refl=0.25)
    m('roof', srgb(110, 16, 16), 0.25, 30)
    m('funnel_black', srgb(22, 22, 20), 0.3, 30)
    m('belt_white', srgb(236, 232, 222), 0.3, 40)
    m('belt_red', srgb(204, 36, 30), 0.3, 40)
    m('lamp_red', srgb(255, 60, 50), 0.8, 60)
    m('lamp_green', srgb(60, 235, 80), 0.8, 60)
    m('lamp_white', srgb(250, 250, 240), 0.8, 60)
    m('wood', srgb(150, 104, 58), 0.12, 14)
    m('wood_dark', srgb(96, 62, 34), 0.12, 14)
    m('wood_light', srgb(196, 150, 86), 0.15, 18)
    m('rope', srgb(196, 172, 120), 0.05, 8)
    m('iron', srgb(60, 62, 66), 0.5, 40)
    m('bucket', srgb(120, 140, 160), 0.7, 60, refl=0.15)
    # Twinsen
    m('skin', srgb(208, 142, 96), 0.22, 26, flags=SKIN)
    m('nose', srgb(206, 136, 92), 0.3, 30, flags=SKIN)
    m('skin_dark', srgb(150, 92, 62), 0.15, 20, flags=SKIN)
    m('lid', srgb(198, 132, 90), 0.22, 26, flags=SKIN)
    m('lid_edge', srgb(120, 70, 48), 0.1, 10)
    m('lip', srgb(96, 36, 30), 0.2, 20)
    m('mouth', srgb(70, 16, 18), 0.1, 10)
    m('tongue', srgb(210, 90, 90), 0.3, 30)
    m('hair', srgb(116, 58, 26), 0.95, 46)
    m('band', srgb(214, 34, 30), 0.5, 50)
    m('suit', srgb(17, 70, 40), 0.22, 20)
    m('suit_dark', srgb(9, 36, 22), 0.15, 14)
    m('suit_white', srgb(234, 236, 228), 0.2, 18)
    # his everyday clothes, as the game draws its body 0: a long-sleeved jumper, a grey-mauve marl (the body's one texture, a
    # 32 x 32 patch of the palette's greys at 208 and 224, flecked dark and light), blue jeans (the ramp at 192), a tan belt (96)
    m('jumper', srgb(110, 101, 114), 0.04, 8)
    m('jumper_dark', srgb(62, 55, 68), 0.04, 8)
    m('jumper_light', srgb(160, 149, 156), 0.04, 8)
    m('jumper_pale', srgb(200, 190, 190), 0.04, 8)
    m('jumper_rib', srgb(84, 76, 90), 0.04, 8)
    m('jeans', srgb(50, 108, 152), 0.06, 10)
    m('jeans_dark', srgb(24, 62, 98), 0.05, 10)
    m('belt_tan', srgb(192, 148, 70), 0.4, 30)
    m('shoe', srgb(74, 24, 22), 0.35, 30)
    m('tunic', srgb(140, 180, 236), 0.12, 14)
    m('tunic_in', srgb(86, 120, 184), 0.05, 8)
    m('tunic_trim', srgb(108, 150, 214), 0.12, 14)
    m('belt', srgb(110, 70, 38), 0.3, 30)
    m('trousers', srgb(92, 100, 132), 0.1, 12)
    m('boot', srgb(112, 66, 36), 0.3, 28)
    m('sole', srgb(50, 32, 20), 0.1, 10)
    m('eye', srgb(250, 250, 246), 0.9, 140)
    m('iris', srgb(52, 86, 200), 0.9, 140)
    m('pupil', srgb(8, 8, 14), 0.9, 140)
    m('glint', (4.0, 4.0, 4.0), 0, 1, flags=GLOW)
    m('brow', srgb(84, 44, 22), 0.2, 20)
    m('cord', srgb(206, 34, 30), 0.4, 40)
    m('gold', srgb(232, 180, 52), 1.0, 90, refl=0.3)
    m('gold_dark', srgb(150, 100, 24), 0.6, 60)
    # the rod
    m('cane', srgb(186, 140, 66), 0.4, 40)
    m('cane_ring', srgb(96, 60, 30), 0.4, 40)
    m('line', srgb(235, 235, 225), 0.2, 20)
    m('float_red', srgb(226, 40, 32), 0.8, 90)
    m('float_white', srgb(245, 245, 240), 0.8, 90)
    # the fin
    m('fin', srgb(26, 62, 104), 0.55, 46)
    m('fin_edge', srgb(16, 40, 72), 0.5, 40)
    m('post', srgb(124, 74, 36), 0.14, 14)
    m('post_grain', srgb(104, 60, 28), 0.14, 14)
    m('post_dark', srgb(88, 50, 24), 0.12, 12)
    m('wheel', srgb(190, 136, 62), 0.2, 20)
    m('wheel_rim', srgb(110, 66, 30), 0.2, 20)
    m('nail', srgb(70, 70, 74), 0.7, 60)


# ---------------------------------------------------------------- the ferry
def ferry(s, clutter=True, gate_open=True, wood=None):
    """The car ferry in the current frame (origin at the waterline under its middle). wood: a folder for the pictures of
    its planks (ferry_wood) -- without one its deck and its ramps are plain colours."""
    if wood:
        _wood_later(s, wood)
    g = 'hull'
    hull_lo = -0.30
    s.rbox(g, 'hull_red', (0, (DECK + hull_lo) / 2, 0), (HW, (DECK - hull_lo) / 2, HL), R=0.34, rnd=0.035)
    # the bands up the side: the dark boot-top at the water, the white stripe (the game's 476-556)
    s.box(g, 'hull_dark', (0, -0.2, 0), (HW + 0.1, 0.27, HL + 0.1), rnd=0, k=0.004, op=PAINT)
    s.box(g, 'hull_white', (0, 0.516, 0), (HW + 0.1, 0.04, HL + 0.1), rnd=0, k=0.003, op=PAINT)
    # the deck's top: its plating, darker toward the bow as the game's, and its yellow lines
    top = DECK + 0.02
    s.rbox(g, 'deck', (0, top, 0), (HW - 0.07, 0.03, HL - 0.07), R=0.28, rnd=0.002, k=0.004, op=PAINT)
    s.rbox(g, 'deck_dark', (0, top, 1.9), (HW - 0.07, 0.03, 0.8), R=0.2, rnd=0.002, k=0.01, op=PAINT)
    for i in range(-9, 10):      # the planks' seams
        s.box(g, 'deck_dark', (i * 0.145, top, -0.3), (0.006, 0.03, 2.3), rnd=0, k=0.003, op=PAINT)
    lw = 0.022
    for x in (-0.95, 0.95):
        s.box(g, 'deck_line', (x, top, -0.62), (lw, 0.03, 1.75), rnd=0, k=0.004, op=PAINT)
    for z in (-2.37, 1.13):
        s.box(g, 'deck_line', (0, top, z), (0.95 + lw, 0.03, lw), rnd=0, k=0.004, op=PAINT)
    # a low kerb round the deck's edge (the stern's middle left open for the gangway -- and for a fisherman)
    kerb = 'kerb'
    kh = 0.07
    for x in (-1, 1):
        s.box(kerb, 'hull_red', (x * (HW - 0.06), DECK + kh / 2, -0.05), (0.05, kh / 2 + 0.01, HL - 0.42), rnd=0.02)
        s.box(kerb, 'hull_red', (x * 0.98, DECK + kh / 2, -(HL - 0.06)), (0.36, kh / 2 + 0.01, 0.05), rnd=0.02)
    # the rails: posts with a ball on top, two bars -- along the stern either side of its gate, and the sides aft and
    # forward of the ramps
    def rail(name, a, b, posts, top=0.52):
        a = np.array(a, float); b = np.array(b, float)
        for i in range(posts):
            p = a + (b - a) * (i / max(1, posts - 1))
            s.capsule(name, 'rail', (p[0], DECK, p[2]), (p[0], DECK + top, p[2]), 0.022)
            s.sphere(name, 'rail', (p[0], DECK + top + 0.015, p[2]), 0.034)
        for h in (top, top * 0.52):
            s.capsule(name, 'rail', (a[0], DECK + h, a[2]), (b[0], DECK + h, b[2]), 0.017)
    zs = -(HL - 0.10)
    rail('rail_stern_l', (-1.30, 0, zs), (-0.62, 0, zs), 3)
    rail('rail_stern_r', (0.62, 0, zs), (1.30, 0, zs), 3)
    for x, n in ((-1, 'l'), (1, 'r')):
        rail('rail_aft_' + n, (x * (HW - 0.10), 0, zs + 0.12), (x * (HW - 0.10), 0, -2.42), 2)
        rail('rail_fwd_' + n, (x * (HW - 0.10), 0, 1.16), (x * (HW - 0.10), 0, 1.40), 2)
    # the ramps, raised for the crossing: a bulwark of planks each side (the game's ramps, z -2.36 .. 1.09)
    for x, n in ((-1, 'l'), (1, 'r')):
        gname = 'ramp_' + n
        zc, zh, h = -0.635, 1.72, 0.74
        with s.push(T(x * (HW - 0.05), DECK, zc) @ Rz(-x * 7)):
            s.box(gname, 'ramp', (0, h / 2, 0), (0.035, h / 2, zh), rnd=0.012)
            for i in range(-5, 6):
                s.box(gname, 'ramp_dark', (0, h / 2, i * 0.31), (0.06, h / 2 + 0.02, 0.008), rnd=0, k=0.004, op=PAINT)
            s.box(gname, 'deck_line', (0, h - 0.03, 0), (0.06, 0.035, zh + 0.02), rnd=0, k=0.004, op=PAINT)
            for z in (-zh + 0.06, 0, zh - 0.06):     # its ribs, inside and out
                s.box(gname, 'ramp_dark', (0, h / 2, z), (0.05, h / 2 - 0.02, 0.03), rnd=0.01)
            for z in (-zh, zh):                      # the chains' posts
                s.capsule(gname, 'rail', (0, 0, z), (0, h + 0.1, z), 0.024)
                s.sphere(gname, 'rail', (0, h + 0.12, z), 0.036)
    # the wheelhouse: the game's, z 1.42 .. 2.70, to 1.65 up; its windows green glass, a red door with a porthole between
    # two lifebelts on the deck's side
    w = 'house'
    z0, z1, yt = 1.42, 2.66, 1.66
    zc, zh = (z0 + z1) / 2, (z1 - z0) / 2
    hw = 1.30
    s.rbox(w, 'house', (0, (DECK + yt) / 2, zc), (hw, (yt - DECK) / 2, zh), R=0.16, rnd=0.02)
    s.box(w, 'house_trim', (0, DECK + 0.07, zc), (hw + 0.1, 0.07, zh + 0.1), rnd=0, k=0.004, op=PAINT)
    wy, whh = 1.34, 0.16
    for x in (-0.98, -0.62, 0.62, 0.98):             # the deck side's windows
        s.box(w, 'glass', (x, wy, z0), (0.13, whh, 0.02), rnd=0.02, op=SUB, k=0.004)
    for z in (1.78, 2.14):                            # the sides'
        for x in (-hw, hw):
            s.box(w, 'glass', (x, wy, z), (0.02, whh, 0.13), rnd=0.02, op=SUB, k=0.004)
    for x in (-0.84, -0.42, 0, 0.42, 0.84):           # the bow's
        s.box(w, 'glass', (x, wy, z1), (0.16, whh, 0.02), rnd=0.02, op=SUB, k=0.004)
    d = 'door'
    s.box(d, 'door', (0, DECK + 0.40, z0 - 0.012), (0.21, 0.40, 0.02), rnd=0.015)
    s.sphere(d, 'glass', (0, DECK + 0.56, z0 - 0.03), 0.075, op=PAINT, k=0.003)
    s.torus(d, 'brass', (0, DECK + 0.56, z0 - 0.034), 0.08, 0.014, rot=Rx(90))
    s.sphere(d, 'brass', (0.15, DECK + 0.38, z0 - 0.04), 0.022)
    for x, n in ((-0.42, 'l'), (0.42, 'r')):
        b = 'belt_' + n
        s.torus(b, 'belt_white', (x, DECK + 0.48, z0 - 0.035), 0.105, 0.036, rot=Rx(90))
        for a in (45, 135, 225, 315):
            c = (x + 0.105 * math.cos(math.radians(a)), DECK + 0.48 + 0.105 * math.sin(math.radians(a)), z0 - 0.035)
            s.sphere(b, 'belt_red', c, 0.05, op=PAINT, k=0.004)
    r = 'roof'
    s.rbox(r, 'roof', (0, yt + 0.04, zc + 0.01), (hw + 0.09, 0.045, zh + 0.10), R=0.2, rnd=0.03)
    # the funnel (red, a black top, as the game's), the mast and its lights
    fz = zc + 0.1
    s.ccone(r, 'hull_red', (0, yt + 0.06, fz), (0, yt + 0.66, fz), 0.21, 0.185, rnd=0.012)
    s.cyl(r, 'funnel_black', (0, yt + 0.52, fz), (0, yt + 0.70, fz), 0.2, rnd=0.02)
    s.cyl(r, 'hull_white', (0, yt + 0.44, fz), (0, yt + 0.50, fz), 0.2, rnd=0.01)
    s.cyl(r, 'funnel_black', (0, yt + 0.62, fz), (0, yt + 0.72, fz), 0.15, rnd=0.01, op=SUB)
    m = 'mast'
    s.capsule(m, 'rail', (0, yt + 0.05, 2.36), (0, yt + 0.92, 2.36), 0.018)
    s.capsule(m, 'rail', (-0.34, yt + 0.62, 2.36), (0.34, yt + 0.62, 2.36), 0.012)
    s.sphere(m, 'lamp_white', (0, yt + 0.95, 2.36), 0.04)
    s.sphere(m, 'lamp_red', (0.34, yt + 0.62, 2.36), 0.035)
    s.sphere(m, 'lamp_green', (-0.34, yt + 0.62, 2.36), 0.035)
    if clutter:
        # (the bay between the yellow lines is the car's: what else is aboard stands outside them, by the wheelhouse)
        c = 'crates'
        s.box(c, 'wood', (1.13, DECK + 0.13, 1.24), (0.13, 0.13, 0.13), rot=Ry(6), rnd=0.012)
        s.box(c, 'wood_light', (1.14, DECK + 0.35, 1.25), (0.09, 0.09, 0.09), rot=Ry(30), rnd=0.012)
        with s.push(T(1.13, DECK + 0.13, 1.24) @ Ry(6)):
            for a in (-1, 1):
                s.box(c, 'wood_dark', (a * 0.094, 0, 0), (0.02, 0.142, 0.142), rnd=0.004)
            for y in (-0.044, 0.044):                # its boards
                s.box(c, 'wood_dark', (0, y, 0), (0.07, 0.0035, 0.16), rnd=0, k=0.002, op=PAINT)
        with s.push(T(1.14, DECK + 0.35, 1.25) @ Ry(30)):
            for y in (-0.03, 0.03):
                s.box(c, 'wood', (0, y, 0), (0.12, 0.003, 0.12), rnd=0, k=0.002, op=PAINT)
        b = 'barrel'
        bx, bz = -1.13, 1.22
        s.ellipsoid(b, 'wood', (bx, DECK + 0.21, bz), (0.15, 0.26, 0.15))
        s.box(b, 'wood', (bx, DECK + 0.47, bz), (0.3, 0.06, 0.3), op=SUB)
        s.box(b, 'wood', (bx, DECK - 0.05, bz), (0.3, 0.06, 0.3), op=SUB)
        for a in range(0, 180, 30):                  # its staves
            s.box(b, 'wood_dark', (bx, DECK + 0.21, bz), (0.2, 0.3, 0.003), rot=Ry(a + 10), rnd=0, k=0.002, op=PAINT)
        for y in (0.08, 0.21, 0.34):
            s.torus(b, 'iron', (bx, DECK + y, bz), 0.14 + (0.012 if y == 0.21 else 0), 0.012)
        rp = 'rope'
        for i in range(4):
            s.torus(rp, 'rope', (-1.17, DECK + 0.025 + i * 0.04, -2.05), 0.13 - i * 0.012, 0.022)
        for x in (-0.44, 0.44):                    # bollards by the stern's gate
            s.cyl('bollard', 'iron', (x * 1.25, DECK, -2.36), (x * 1.25, DECK + 0.14, -2.36), 0.035, rnd=0.01)
            s.cyl('bollard', 'iron', (x * 1.25, DECK + 0.13, -2.36), (x * 1.25, DECK + 0.16, -2.36), 0.05, rnd=0.012)


# ---------------------------------------------------------------- the ferry's wood
# The solids have one colour each: close to, on a large screen, the deck and the ramps' planks are flat paint. Their grain is a
# picture on a sheet of triangles laid a few millimetres over the solid: each plank its own tone, streaks along it, the
# seams between, the butts' nails. The renderer reads a picture as it is (no smaller copies for far away), so the pictures
# are made at eight sizes, each half the one before, and each frame takes the one whose dots are about a pixel where the wood is nearest (so the grain
# never crawls).
_WOOD_SIZES = 8
_DECK_TILE = (1.16, 2.32)         # eight planks across, by this much along
_RAMP_TILE = 1.24                 # four planks along the ramp
_RAMP_SHEET = (0.02, 0.672)       # a ramp's sheet: from just over the deck to under its yellow top
_RAMP = (-0.635, 1.72, 0.74)      # a ramp: its middle along the ferry, its half length, its height


def _grain(rng, h, w, across, along):
    """Noise drawn out along a plank (rows), wrapping at every edge: unit spread."""
    f = np.fft.rfft2(rng.standard_normal((h, w)))
    ky = np.fft.fftfreq(h)[:, None]; kx = np.fft.rfftfreq(w)[None, :]
    f *= np.exp(-2 * math.pi ** 2 * ((kx * across) ** 2 + (ky * along) ** 2))
    g = np.fft.irfft2(f, (h, w))
    return g / g.std()


def _planks(seed, w, h, n, colour, seam, seam_w, butts, grey=0.0):
    """A picture of n planks side by side (each running down the picture, w x h dots, wrapping), 0..1 sRGB."""
    rng = np.random.default_rng(seed)
    fine = _grain(rng, h, w, 2.2, 70) * 0.6 + _grain(rng, h, w, 5.0, 160) * 0.5
    broad = _grain(rng, h, w, 26, 90)
    pw = w // n
    img = np.zeros((h, w, 3))
    x = np.arange(w)
    for k in range(n):
        sl = slice(k * pw, (k + 1) * pw if k < n - 1 else w)
        g = np.roll(fine[:, sl], int(rng.integers(0, h)), axis=0) * 0.055 + np.roll(broad[:, sl], int(rng.integers(0, h)), axis=0) * 0.04
        tone = 1.0 + rng.uniform(-0.09, 0.09)
        tint = np.array([1 + rng.uniform(-0.025, 0.025), 1.0, 1 + rng.uniform(-0.03, 0.03)])
        c = np.array(colour) / 255.0 * tone * tint
        img[:, sl] = c[None, None, :] * (1.0 + g[:, :, None])
        if grey:                                   # worn pale down a plank's middle
            mid = 1 - np.abs((x[sl] - x[sl].mean()) / (pw / 2.0)) ** 2
            img[:, sl] *= (1 + grey * mid)[None, :, None]
        for _ in range(butts):                     # where two lengths meet end to end, and their nails
            y = int(rng.integers(0, h)); t = max(2, int(round(seam_w * 0.5)))
            yy = (np.arange(y - t, y + t + 1)) % h
            img[yy, sl] = np.array(seam) / 255.0
            for dy in (-5 * t, 5 * t):
                for fx in (0.25, 0.75):
                    cy, cx = (y + dy) % h, k * pw + int(pw * fx)
                    r = max(2.0, seam_w * 0.45)
                    Y, X = np.ogrid[-int(r) - 2:int(r) + 3, -int(r) - 2:int(r) + 3]
                    m = np.clip(r - np.sqrt(X * X + Y * Y) + 0.5, 0, 1)
                    ys = (cy + np.arange(-int(r) - 2, int(r) + 3)) % h; xs = (cx + np.arange(-int(r) - 2, int(r) + 3)) % w
                    img[np.ix_(ys, xs)] = img[np.ix_(ys, xs)] * (1 - 0.75 * m[:, :, None]) + 0.75 * m[:, :, None] * np.array(seam) / 255.0 * 0.6
    # the seams between planks: dark, soft at the edge, and the planks' own edges a little worn dark beside them
    d = np.minimum((x - 0) % pw, (-x) % pw).astype(float)        # dots from the nearest seam (seams at k * pw)
    line = np.clip(seam_w * 0.5 - d + 0.5, 0, 1)
    worn = np.exp(-d / (seam_w * 1.2)) * 0.18
    img *= (1 - worn)[None, :, None]
    img = img * (1 - line)[None, :, None] + (np.array(seam) / 255.0)[None, None, :] * line[None, :, None]
    return np.clip(img, 0, 1)


def _halve(img):
    h, w = img.shape[0] // 2 * 2, img.shape[1] // 2 * 2
    return (img[0:h:2, 0:w:2] + img[1:h:2, 0:w:2] + img[0:h:2, 1:w:2] + img[1:h:2, 1:w:2]) / 4.0


def _wood_tri(path, img, colour, tris, plain=None):
    """A sheet's file: its picture (0..1, rows from v = 0), its triangles [((x, y, z, u, v, shade) x 3) or, with plain's
    material, those of a plain colour]."""
    rgba = np.concatenate([np.round(img * 255).astype(np.uint8), np.full(img.shape[:2] + (1,), 255, np.uint8)], axis=2)
    mats = [(int(colour[0]), int(colour[1]), int(colour[2]), img.shape[1], img.shape[0], rgba.tobytes())]
    if plain:
        mats.append((plain[0], plain[1], plain[2], 0, 0, b''))
    rec = np.zeros(len(tris), np.dtype([('m', '<i4'), ('v', '<f4', (3, 8))]))
    for i, (mat, pts) in enumerate(tris):
        rec['m'][i] = mat
        for j, (px, py, pz, u, v, sh) in enumerate(pts):
            rec['v'][i, j] = (px, py, pz, u, v, sh, sh, sh)
    write_tri_raw(path + '.%d' % os.getpid(), mats, rec)
    os.replace(path + '.%d' % os.getpid(), path)


def _clip(poly, z, keep_below):
    out = []
    for i, a in enumerate(poly):
        b = poly[(i + 1) % len(poly)]
        ina, inb = (a[1] <= z) == keep_below, (b[1] <= z) == keep_below
        if ina:
            out.append(a)
        if ina != inb:
            t = (z - a[1]) / (b[1] - a[1]); out.append((a[0] + (b[0] - a[0]) * t, z))
    return out


def ferry_wood(folder):
    """The pictures and sheets of the ferry's planks, at every size: deck_<n>.tri (the deck's top with its yellow lines,
    in the ferry's frame at the deck's height) and ramp_<n>.tri (one face of a ramp's planks: in its own plane x = 0,
    y up from the deck, z along)."""
    os.makedirs(folder, exist_ok=True)
    deck_c, deck_d, ramp_c, ramp_d, line_c = (84, 86, 70), (62, 64, 52), (170, 146, 92), (70, 62, 44), (214, 178, 60)
    # the deck: its outline (the solid's painted top, inside the kerb), in two parts -- it is darker toward the bow
    hw, hl, R = HW - 0.085, HL - 0.085, 0.27
    outline = []
    for cx, cz, a0 in ((hw - R, hl - R, 0), (-(hw - R), hl - R, 90), (-(hw - R), -(hl - R), 180), (hw - R, -(hl - R), 270)):
        for j in range(9):
            a = math.radians(a0 + 90 * j / 8.0)
            outline.append((cx + R * math.cos(a), cz + R * math.sin(a)))
    dark = (62 / 84.0) ** 2.2
    tris = []
    for part, shade in ((_clip(outline, 1.1, True), 1.0), (_clip(outline, 1.1, False), dark)):
        cx = sum(p[0] for p in part) / len(part); cz = sum(p[1] for p in part) / len(part)

        def vx(p):
            return (p[0], 0.0, p[1], p[0] / _DECK_TILE[0], p[1] / _DECK_TILE[1], shade)
        for i, a in enumerate(part):
            tris.append((0, (vx((cx, cz)), vx(a), vx(part[(i + 1) % len(part)]))))
    lw, up = 0.022, 0.002
    for x0, x1, z0, z1 in [(x - lw, x + lw, -0.62 - 1.75, -0.62 + 1.75) for x in (-0.95, 0.95)] + [(-0.95 - lw, 0.95 + lw, z - lw, z + lw) for z in (-2.37, 1.13)]:
        q = [(x0, up, z0, 0, 0, 1), (x1, up, z0, 0, 0, 1), (x1, up, z1, 0, 0, 1), (x0, up, z1, 0, 0, 1)]
        tris.append((1, (q[0], q[1], q[2]))); tris.append((1, (q[0], q[2], q[3])))
    img = _planks(11, 1024, 1024, 8, deck_c, deck_d, 0.012 / (_DECK_TILE[0] / 1024), 2, grey=0.06)
    for n in range(_WOOD_SIZES):
        _wood_tri(os.path.join(folder, 'deck_%d.tri' % n), img, deck_c, tris, line_c)
        img = _halve(img)
    # a ramp's planks stand upright: the picture's planks run up it; darker and damp toward the deck
    y0, y1 = _RAMP_SHEET; zh = _RAMP[1] - 0.02
    img = _planks(23, 1024, 512, 4, ramp_c, ramp_d, 0.016 / (_RAMP_TILE / 1024), 0)
    rows = np.linspace(0, 1, 512)[:, None, None]       # (row 0 at the deck)
    img = img * (0.86 + 0.14 * np.clip(rows / 0.3, 0, 1) ** 0.7)

    def rv(z, y):
        return (0.0, y, z, z / _RAMP_TILE, 0.02 + 0.96 * (y - y0) / (y1 - y0), 1.0)
    tris = [(0, (rv(-zh, y0), rv(zh, y0), rv(zh, y1))), (0, (rv(-zh, y0), rv(zh, y1), rv(-zh, y1)))]
    for n in range(_WOOD_SIZES):
        _wood_tri(os.path.join(folder, 'ramp_%d.tri' % n), img, ramp_c, tris)
        img = _halve(img)


def _wood_size(s, pts, n, a, dot):
    """Which size of picture a sheet takes in this frame's view -- pts: places on it (world), n: its normal, a: the way
    across its grain, dot: a dot of its largest picture -- and how far its farthest place is; (None, far) out of view."""
    eye = np.asarray(s.eye, float)
    f = unit(np.asarray(s.target, float) - eye); r = unit(np.cross(f, np.asarray(s.up, float))); u = np.cross(r, f)
    th = math.tan(math.radians(s.fov) / 2); pix = 2 * th / s.h
    got = []; far = 0.0
    for p in pts:
        v = p - eye; d = float(v @ f)
        far = max(far, float(np.linalg.norm(v)))
        if d < 0.05 or abs(v @ r) > d * th * s.w / s.h * 1.05 or abs(v @ u) > d * th * 1.05:
            continue
        v = unit(v); vn = float(v @ n)
        if abs(vn) < 1e-3:
            continue
        got.append(max(abs(float((w - v * (w @ n) / vn) @ a)) for w in (r * pix * d, u * pix * d)))
    if not got:
        return None, far
    got.sort()
    return max(0, int(math.ceil(math.log2(max(got[len(got) * 3 // 10], 1e-6) / dot) - 0.5))), far


def _wood_later(s, folder):
    """The ferry's sheets of wood go into the scene as it is written: which size they take hangs on the view, set after."""
    if os.environ.get('FERRYFILM_PLAIN'):
        return
    Mf = s.M.copy(); write = s.write

    def late(path):
        if not all(os.path.exists(os.path.join(folder, '%s_%d.tri' % (nm, _WOOD_SIZES - 1))) for nm in ('deck', 'ramp')):
            ferry_wood(folder)
        rot = Mf[:3, :3]

        def place(nm, local, pts, n, a, dot, spec, shin):
            m = Mf @ local
            size, far = _wood_size(s, [(m @ np.array([p[0], p[1], p[2], 1.0]))[:3] for p in pts], unit(m[:3, :3] @ np.array(n, float)), unit(m[:3, :3] @ np.array(a, float)), dot)
            if size is None or far > 24.0 or (np.asarray(s.eye, float) - m[:3, 3]) @ (m[:3, :3] @ np.array(n, float)) < 0:
                return       # (out of view, too far for it to tell, or seen from behind: the solid hides it)
            size = min(size, _WOOD_SIZES - 1)
            # (clear of the solid under it by more than the renderer's step can miss at that distance)
            s.mesh(os.path.join(folder, '%s_%d.tri' % (nm, size)), m @ T(*(np.array(n, float) * min(0.012, max(0.004, 0.0008 * far)))), 0.0, 0, spec, shin)
        place('deck', T(0, DECK, 0), [(x, 0, z) for x in np.linspace(-1.3, 1.3, 9) for z in np.linspace(-2.6, 1.4, 15)], (0, 1, 0), (1, 0, 0), _DECK_TILE[0] / 1024, 0.08, 12)
        zc, zh, h = _RAMP
        for x in (-1, 1):
            for face in (-1, 1):
                local = T(x * (HW - 0.05), DECK, zc) @ Rz(-x * 7) @ T(face * 0.035, 0, 0)
                place('ramp', local, [(0, y, z) for y in (0.1, 0.35, 0.6) for z in np.linspace(-zh, zh, 12)], (face, 0, 0), (0, 0, 1), _RAMP_TILE / 1024, 0.15, 16)
        write(path)
    s.write = late


# ---------------------------------------------------------------- his car
# The game's buggy (BODY.HQR 14) has 451 faces: on a large screen its shell is a folded-paper one and its wheels are grey
# prisms. The film's car is that body made round -- every face cut into small ones that bulge the way its corners' normals
# say (Phong tessellation), the same outline and the same yellow, green and red -- with a dark bead along every join of two
# colours, and what a car has that the game's faces only stand for built on it from solids (car): tyres with a tread and
# dished hubs, axles and springs, a windscreen in a frame, a steering wheel, dials, an exhaust.
CAR_WHEELS = [(0.5325, 0.199, -0.333, 0.200, 0.133), (0.5165, 0.133, 0.400, 0.133, 0.1165)]     # x (each side), y, z, radius, half width
_CAR_FINE = 6            # each face in 6 x 6
_CAR_EVEN = 4            # how many times it is evened out
_CAR_ROUND = 0.7         # how far toward the round shape (0: the game's flat faces)


def car_mesh(src, out):
    """Twinsen's car, empty: the game's buggy (entity 12's body while he drives, BODY.HQR 14, written by Export's `body`) with
    its driver taken out -- there is no body of the car alone, and he is at the stern with his rod. The driver is told from
    the car by his colours and his place: his skin, his hair, his eyes, the cord and the medallion, and the faces of his
    tunic and legs, which share the seat's green but stand over its middle. Its wheels, struts, lamps, windscreen and steering
    wheel are left out too (car builds them), and the shell is made round. Game units; the car's nose at +z. Writes `out`
    and, beside it, `<out>_trim.tri`: the beads along the colours' joins."""
    mats, tris = read_tri(src)
    skin, hair, cord, gold, seat = (204, 188, 164), (96, 68, 48), (192, 164, 104), (180, 156, 96), (76, 112, 88)
    tyre, hub, strut, lamp, screen, wheel = (136, 136, 120), (164, 164, 180), None, (184, 188, 196), None, None
    keep = []
    for t in tris:
        col = mats[t['m']][:3]
        v = t['v'][:, :3]
        ax, y0, y1 = np.abs(v[:, 0]).max(), v[:, 1].min(), v[:, 1].max()
        mid = ax <= 150
        driver = (col == skin
                  or (col == hair and y0 > 700)
                  or col == cord
                  or (col == gold and mid and y0 > 420 and y1 < 540 and np.abs(v[:, 2]).max() < 30)      # the medallion
                  or (mid and y0 > 780)                                                                   # his eyes
                  or (col == seat and mid and y1 > 420))                                                  # his tunic, his legs
        if not driver:
            keep.append(t)
    # what car() builds: the wheels (every face that reaches out to them) and their struts, the lamps on the nose, the
    # windscreen (the arch at z 200, x within 233), the steering wheel (the flat piece at z 166)
    body = []
    SCREEN = {(sx * x, y, z) for sx in (-1, 1) for x, y, z in ((233, 499, 200), (166, 632, 200), (66, 665, 200), (100, 532, 266))}
    shell = [i for i, mt in enumerate(mats) if mt[:3] == (180, 156, 96)][0]
    for t in keep:
        v = np.round(t['v'][:, :3])
        ax = np.abs(v[:, 0])
        grey = len(set(mats[t['m']][:3])) == 1 or max(mats[t['m']][:3]) - min(mats[t['m']][:3]) < 30
        if grey and ax.max() >= 399:
            continue
        if grey and ax.min() >= 140 and v[:, 1].max() <= 266 and (v[:, 2].min() >= 386 or v[:, 2].max() <= -133) and ax.max() > 240:
            continue                                                                                     # the struts
        if (v[:, 2] == 166).all() and ax.max() <= 66:
            continue                                                                                     # the steering wheel
        if all(tuple(q) in SCREEN for q in v):
            continue                                                                                     # the windscreen
        if grey and v[:, 2].min() >= 533:
            t = t.copy(); t['m'] = shell                                                                 # the lamps' faces: the nose's skin under car()'s lamps
        body.append(t)

    # its colours as the game shows them in the sun: the paint a little richer than the palette's middle step
    def paint(m):
        r, g, b = m[:3]
        if max(r, g, b) - min(r, g, b) < 30:
            return (58, 58, 56)
        mean = (r + g + b) / 3
        return tuple(int(max(0, min(255, mean + (c - mean) * 1.45))) for c in (r, g, b))
    cols = [paint(m) for m in mats]
    # the corners' normals: all the faces at a corner, by their angle there (a thin sheet's two sides cancel: it stays flat)
    P = np.array([np.round(t['v'][:, :3]) for t in body], float)
    mi = [int(t['m']) for t in body]
    acc = {}
    for tri in P:
        fn = np.cross(tri[1] - tri[0], tri[2] - tri[0])
        if np.linalg.norm(fn) < 1e-6:
            continue
        fn = fn / np.linalg.norm(fn)
        for k in range(3):
            e1, e2 = unit(tri[(k + 1) % 3] - tri[k]), unit(tri[(k + 2) % 3] - tri[k])
            w = math.acos(max(-1.0, min(1.0, float(np.dot(e1, e2)))))
            a = acc.setdefault(tuple(tri[k]), [np.zeros(3), 0.0])
            a[0] += fn * w; a[1] += w
    nrm = {}
    for key, (sm, w) in acc.items():
        L = np.linalg.norm(sm)
        nrm[key] = sm / L if L > 0.45 * w else np.zeros(3)

    def bulge(tri, b):
        p = b[0] * tri[0] + b[1] * tri[1] + b[2] * tri[2]
        q = np.zeros(3)
        for k in range(3):
            n = nrm.get(tuple(tri[k]), np.zeros(3))
            q += b[k] * (p - np.dot(p - tri[k], n) * n)
        return p + _CAR_ROUND * (q - p)
    n = _CAR_FINE
    out_t = []
    for tri, m in zip(P, mi):
        g = {}
        for i in range(n + 1):
            for j in range(n + 1 - i):
                g[i, j] = bulge(tri, (1 - (i + j) / n, i / n, j / n))
        for i in range(n):
            for j in range(n - i):
                out_t.append((m, (g[i, j], g[i + 1, j], g[i, j + 1])))
                if i + j < n - 1:
                    out_t.append((m, (g[i + 1, j], g[i + 1, j + 1], g[i, j + 1])))
    # ... and evened out: each corner of the small faces drawn toward the middle of its neighbours and back (Taubin's two
    # steps, which don't shrink it), but for those on an open rim; the bulge alone leaves a dent at every corner of the game's
    key = lambda q: (int(round(q[0] * 20)), int(round(q[1] * 20)), int(round(q[2] * 20)))
    ids, pos = {}, []
    faces = []
    for _, tri in out_t:
        f = []
        for q in tri:
            kq = key(q)
            if kq not in ids:
                ids[kq] = len(pos); pos.append(np.array(q, float))
            f.append(ids[kq])
        faces.append(f)
    pos = np.array(pos)
    ecount = {}
    for f in faces:
        for a, b in ((f[0], f[1]), (f[1], f[2]), (f[2], f[0])):
            if a != b:
                ecount[min(a, b), max(a, b)] = ecount.get((min(a, b), max(a, b)), 0) + 1
    fixed = np.zeros(len(pos), bool)
    nb = [[] for _ in pos]
    for (a, b), c in ecount.items():
        nb[a].append(b); nb[b].append(a)
        if c != 2:
            fixed[a] = fixed[b] = True
    for it in range(2 * _CAR_EVEN):
        lam = 0.5 if it % 2 == 0 else -0.53
        avg = np.array([pos[n_].mean(0) if n_ else pos[i] for i, n_ in enumerate(nb)])
        pos = np.where(fixed[:, None], pos, pos + lam * (avg - pos))
    even = lambda q: pos[ids[key(q)]]
    out_t = [(m, tuple(pos[i] for i in f)) for (m, _), f in zip(out_t, faces) if len(set(f)) == 3]
    write_tri(out + '.%d' % os.getpid(), cols, out_t)
    # the beads: along every edge two faces of different colours share
    edges = {}
    for tri, m in zip(P, mi):
        for k in range(3):
            a, b = tuple(tri[k]), tuple(tri[(k + 1) % 3])
            edges.setdefault((min(a, b), max(a, b)), []).append((cols[m], tri, k))
    trim = []
    r, sides = 5.0, 6
    for (a, b), fs in edges.items():
        if len(fs) != 2 or fs[0][0] == fs[1][0]:
            continue
        _, tri, k = fs[0]
        pts = []
        for i in range(n + 1):
            bc = [0.0, 0.0, 0.0]; bc[k] = 1 - i / n; bc[(k + 1) % 3] = i / n
            pts.append(even(bulge(tri, bc)))
        for p0, p1 in zip(pts, pts[1:]):
            ax = unit(p1 - p0)
            u = unit(np.cross(ax, (0.31, 0.2, 0.93))); w = np.cross(ax, u)
            ring = [u * math.cos(2 * math.pi * j / sides) * r + w * math.sin(2 * math.pi * j / sides) * r for j in range(sides)]
            for j in range(sides):
                c0, c1 = ring[j], ring[(j + 1) % sides]
                trim.append((0, (p0 + c0, p1 + c0, p0 + c1))); trim.append((0, (p1 + c0, p1 + c1, p0 + c1)))
    write_tri(out[:-4] + '_trim.tri.%d' % os.getpid(), [(44, 38, 30)], trim)
    os.replace(out[:-4] + '_trim.tri.%d' % os.getpid(), out[:-4] + '_trim.tri')       # (whole files only: several frames may be drawn at once)
    tyres, metal = _car_running_gear()
    for nm, cl, tr in (('_tyres.tri', [(34, 34, 36), (13, 13, 14)], tyres), ('_metal.tri', [(190, 192, 200), (104, 106, 116), (210, 212, 216), (46, 46, 50)], metal)):
        write_tri(out[:-4] + nm + '.%d' % os.getpid(), cl, tr)
        os.replace(out[:-4] + nm + '.%d' % os.getpid(), out[:-4] + nm)
    os.replace(out + '.%d' % os.getpid(), out)


def _tube(tris, mat, a, b, r, sides=10, r2=None):
    a = np.asarray(a, float); b = np.asarray(b, float)
    ax = unit(b - a)
    u = unit(np.cross(ax, (0.31, 0.2, 0.93))); w = np.cross(ax, u)
    r2 = r if r2 is None else r2
    ring = [u * math.cos(2 * math.pi * j / sides) + w * math.sin(2 * math.pi * j / sides) for j in range(sides)]
    for j in range(sides):
        c0, c1 = ring[j], ring[(j + 1) % sides]
        tris.append((mat, (a + c0 * r, b + c0 * r2, a + c1 * r))); tris.append((mat, (b + c0 * r2, b + c1 * r2, a + c1 * r)))
        tris.append((mat, (a, a + c0 * r, a + c1 * r))); tris.append((mat, (b, b + c1 * r2, b + c0 * r2)))


def _ball(tris, mat, c, r, n=8):
    c = np.asarray(c, float)
    P = lambda i, j: c + r * vec(math.cos(math.pi * i / n), math.sin(math.pi * i / n) * math.cos(2 * math.pi * j / (2 * n)), math.sin(math.pi * i / n) * math.sin(2 * math.pi * j / (2 * n)))
    for i in range(n):
        for j in range(2 * n):
            tris.append((mat, (P(i, j), P(i + 1, j), P(i, j + 1)))); tris.append((mat, (P(i + 1, j), P(i + 1, j + 1), P(i, j + 1))))


def _car_running_gear():
    """The wheels, axles and springs as triangles (game units): (the rubber, the metal). A tyre is turned from its section -- a
    flat tread with three grooves round it, round shoulders, a side wall -- with a cut across the tread every few steps
    round; a hub is a dish with a rim, a cap in its middle and five nuts."""
    tyres, metal = [], []
    for wx, wy, wz, r, hw in CAR_WHEELS:
        wx, wy, wz, r, hw = wx * 1000, wy * 1000, wz * 1000, r * 1000, hw * 1000
        N = 84 if r > 150 else 60
        every = 6
        d = r * 0.05
        # the section, from the inner face's middle round to the outer's: (along the axle, radius, material, on the tread)
        hubp = [(0.62, 0.0, 2), (0.68, 0.1, 2), (0.66, 0.19, 2), (0.5, 0.2, 1), (0.5, 0.36, 1), (0.62, 0.4, 0), (0.7, 0.5, 0), (0.86, 0.54, 0), (0.93, 0.6, 0), (0.9, 0.63, 0)]
        tread = [(0.9, 0.64), (1.0, 0.76), (0.985, 0.88), (0.9, 0.955), (0.78, 0.992), (0.7, 1.0)]
        sec = [(-u * hw, f * r, 'm', mt, False) for u, f, mt in hubp]
        sec += [(-u * hw, f * r, 't', 0, False) for u, f in tread]
        for g in (-0.4, 0.0, 0.4):
            sec += [((g - 0.06) * hw, r, 't', 0, True), ((g - 0.045) * hw, r - d, 't', 1, True), ((g + 0.045) * hw, r - d, 't', 0, True), ((g + 0.06) * hw, r, 't', 0, True)]
        sec += [(u * hw, f * r, 't', 0, False) for u, f in reversed(tread)]
        sec += [(u * hw, f * r, 'm', mt, False) for u, f, mt in reversed(hubp)]
        for side in (-1, 1):
            c = vec(side * wx, wy, wz)

            def ring(j, cut):
                a = 2 * math.pi * j / N
                out = []
                for u, rad, _, _, on in sec:
                    rr = min(rad, r - d) if (cut and on) else rad
                    out.append(c + vec(side * u, rr * math.cos(a), rr * math.sin(a)))
                return out
            for j in range(N):
                cut = j % every == 0
                A, B = ring(j, cut), ring(j + 1, cut)
                for q in range(len(sec) - 1):
                    kind, mt = sec[q + 1][2], sec[q + 1][3]
                    if sec[q][2] != kind:
                        kind, mt = 't', 0
                    if cut and sec[q][4] and sec[q + 1][4]:
                        mt = 1
                    lst = tyres if kind == 't' else metal
                    lst.append((mt, (A[q], A[q + 1], B[q]))); lst.append((mt, (A[q + 1], B[q + 1], B[q])))
                nxt = (j + 1) % every == 0
                if nxt != cut:                    # the cut's wall
                    W = ring(j + 1, nxt)
                    for q in range(len(sec) - 1):
                        tyres.append((1, (B[q], B[q + 1], W[q]))); tyres.append((1, (B[q + 1], W[q + 1], W[q])))
            for e in (-1, 1):                     # the nuts, on each face
                for j in range(5):
                    a = 2 * math.pi * j / 5 + 0.3
                    _ball(metal, 2, c + vec(e * hw * 0.5, r * 0.28 * math.cos(a), r * 0.28 * math.sin(a)), r * 0.055, 6)
    for side in (-1, 1):
        X = lambda x, y, z: vec(side * x, y, z)
        _tube(metal, 3, X(150, 195, -333), X(480, 199, -333), 22)
        _tube(metal, 3, X(170, 140, -140), X(440, 210, -320), 14)
        _tube(metal, 3, X(130, 165, 400), X(470, 133, 400), 17)
        _tube(metal, 3, X(200, 270, 400), X(420, 138, 400), 10)
        _tube(metal, 3, X(210, 200, 200), X(440, 160, 370), 9)             # the steering rod
        a, b = X(200, 270, 400), X(420, 138, 400)                           # the spring on the front strut: a coil round it
        ax = unit(b - a); u = unit(np.cross(ax, (0.31, 0.2, 0.93))); w = np.cross(ax, u)
        turns, n = 6, 96
        P = lambda i: a + (b - a) * (0.14 + 0.62 * i / n) + (u * math.cos(2 * math.pi * turns * i / n) + w * math.sin(2 * math.pi * turns * i / n)) * 21
        for i in range(n):
            _tube(metal, 2, P(i), P(i + 1), 5.5, 6)
    return tyres, metal


def car_materials(s):
    m = s.mat
    m('tyre', srgb(34, 34, 36), 0.25, 14)
    m('tyre_groove', srgb(12, 12, 13), 0.05, 8)
    m('hub', srgb(186, 188, 196), 0.9, 70, refl=0.25)
    m('hub_dark', srgb(70, 72, 80), 0.5, 40)
    m('chrome', srgb(206, 208, 212), 1.0, 110, refl=0.45)
    m('car_iron', srgb(46, 46, 50), 0.5, 40)
    m('screen', srgb(120, 196, 176), 1.0, 160, refl=0.6)
    m('car_black', srgb(22, 22, 24), 0.5, 50)
    m('car_dial', srgb(238, 236, 224), 0.4, 40)
    m('car_red', srgb(196, 44, 40), 0.5, 50)
    m('car_seat', srgb(96, 58, 34), 0.25, 22)
    m('car_seat_dark', srgb(58, 34, 20), 0.2, 18)


def car(s, tri, m):
    """Twinsen's car, m its frame (a world matrix; the game's units: the nose at +z, the wheels on y 0): car_mesh's shell
    and beads (tri: the shell's file) and, on them, the solids. Parked: its wheels don't turn."""
    car_materials(s)
    s.mesh(tri, m, smooth_deg=42, spec=0.5, shin=60)
    s.mesh(tri[:-4] + '_trim.tri', m, smooth_deg=80, spec=0.1, shin=10)
    s.mesh(tri[:-4] + '_tyres.tri', m, smooth_deg=40, spec=0.22, shin=14)
    s.mesh(tri[:-4] + '_metal.tri', m, smooth_deg=50, spec=0.9, shin=70)
    with s.push(np.linalg.inv(s.M) @ m @ Sc(1000.0)):          # (metres from here)
        # the bumper: a bright bar round the nose's lip
        lip = [(sx * x, 0.252, z) for sx, x, z in ((-1, 0.272, 0.5), (-1, 0.24, 0.612), (-1, 0.19, 0.662), (-1, 0.13, 0.703), (-1, 0.07, 0.722), (1, 0.0, 0.73),
                                               (1, 0.07, 0.722), (1, 0.13, 0.703), (1, 0.19, 0.662), (1, 0.24, 0.612), (1, 0.272, 0.5))]
        for q0, q1 in zip(lip, lip[1:]):
            s.capsule('car_bumper', 'chrome', q0, q1, 0.017)
        # the windscreen: green glass in a bright frame, standing where the game's arch does
        w = 'car_screen'
        lean = T(0, 0.49, 0.205) @ Rx(-12)
        s.rbox(w, 'chrome', (0, 0, 0), (0.236, 0.0075, 0.094), R=0.085, rnd=0.006, rot=lean @ T(0, 0.092, 0) @ Rx(90))
        s.rbox(w + '_glass', 'screen', (0, 0, 0), (0.22, 0.011, 0.079), R=0.07, rnd=0.004, rot=lean @ T(0, 0.092, 0) @ Rx(90))
        s.box(w, 'chrome', (0, 0, 0), (0.25, 0.1, 0.03), rot=lean @ T(0, -0.1, 0), rnd=0, op=SUB)       # (cut off at the scuttle)
        for side in (-1, 1):                                                         # its stays
            s.capsule(w, 'chrome', (side * 0.2, 0.5, 0.215), (side * 0.13, 0.5, 0.3), 0.008)
        # the steering wheel on its column, the dials
        c = 'car_cockpit'
        hub_ = vec(0, 0.475, 0.13)
        s.capsule(c, 'car_iron', hub_, (0, 0.42, 0.24), 0.012)
        tilt = T(*hub_) @ Rx(64)
        s.torus(c, 'car_black', (0, 0, 0), 0.068, 0.011, rot=tilt)
        for j in range(3):
            d = (tilt @ np.array([math.sin(2 * math.pi * j / 3), 0, math.cos(2 * math.pi * j / 3), 0]))[:3]
            s.capsule(c, 'chrome', hub_, hub_ + d * 0.066, 0.006)
        s.sphere(c, 'car_red', hub_ + (tilt @ np.array([0, -0.006, 0, 0]))[:3], 0.017)
        # the exhaust: two pipes out under the tail
        e = 'car_exhaust'
        for side in (-1, 1):
            s.cyl(e, 'chrome', (side * 0.1, 0.2, -0.47), (side * 0.11, 0.19, -0.585), 0.022, rnd=0.004)
            s.cyl(e, 'car_black', (side * 0.1, 0.2, -0.5), (side * 0.111, 0.189, -0.6), 0.015, rnd=0.002, op=SUB)


def ferry_foam(s, x, z, heading_deg, speed=1.0):
    """The ferry's foam on the sea: along its sides, and its wake astern. x, z its middle, heading the way its bow points
    (degrees from +z toward +x)."""
    a = math.radians(heading_deg)
    fx, fz = math.sin(a), math.cos(a)
    rx, rz = math.cos(a), -math.sin(a)

    def P(lx, lz):
        return (x + rx * lx + fx * lz, z + rz * lx + fz * lz)
    s.foam(P(-HW, HL), P(-HW - 0.25, -HL), 0.28, 0.5, 1.1 * speed, 3.0)
    s.foam(P(HW, HL), P(HW + 0.25, -HL), 0.28, 0.5, 1.1 * speed, 3.0)
    s.foam(P(-HW, HL + 0.1), P(HW, HL + 0.1), 0.4, 0.4, 1.2 * speed, 3.0)
    s.foam(P(0, -HL + 0.3), P(0, -HL - 26), 1.5, 4.2, 1.25 * speed, 1.5)
    s.foam(P(-HW, -HL), P(-HW - 5.0, -HL - 26), 0.5, 1.5, 0.9 * speed, 2.0)
    s.foam(P(HW, -HL), P(HW + 5.0, -HL - 26), 0.5, 1.5, 0.9 * speed, 2.0)


# ---------------------------------------------------------------- Twinsen
def ik(shoulder, target, l1, l2, pole):
    """The elbow (or knee) of a two-bone limb from shoulder to target, bent toward pole; the hand where it can reach."""
    sh = np.asarray(shoulder, float); tg = np.asarray(target, float)
    d = tg - sh; L = np.linalg.norm(d)
    L2 = min(L, (l1 + l2) * 0.999)
    dn = d / max(L, 1e-9)
    a = (l1 * l1 - l2 * l2 + L2 * L2) / (2 * L2)
    h = math.sqrt(max(0.0, l1 * l1 - a * a))
    pl = np.asarray(pole, float); pl = pl - dn * np.dot(pl, dn)
    pl = unit(pl)
    elbow = sh + dn * a + pl * h
    return elbow, sh + dn * L2


DEFAULT_POSE = dict(
    head_yaw=0.0, head_pitch=0.0, head_roll=0.0,       # degrees: + yaw toward +x, + pitch down
    gaze=(0.0, 0.0),                                    # where the irises sit: x toward -x of his own frame, y up (-1..1)
    lids=0.14, lids_low=0.0,                            # the upper lids' fall (0 open, 1 shut), the lower lids' rise
    lid_tilt=0.0,                                       # the lids' slant, degrees: + worried (outer ends down), - cross
    pupil=1.0, eye_big=1.0,                             # the pupils' size, the eyes' (wide with fright)
    mouth_open=0.0, mouth_wide=1.0, smile=0.3,          # the mouth: smile -1 (corners down) .. 1 (up)
    tail_lift=0.0, tail_sway=0.0, tail_nod=0.0,         # the pony tail: 1 standing on end; swung to his side, tipped forward (degrees)
    tail_turn=-48.0,                                    # the side it sweeps back to (degrees round its ring: 0 straight back)
    lean=0.0, twist=0.0, hunch=0.0,                     # the body: leant forward (degrees), turned, shoulders up
    leg_l=0.0, leg_r=0.0,                               # the shins' swing (degrees forward of hanging)
    # the hands (l: the one at -x, r: at +x): the palm's place in his seat's frame (None: on his knee), the way its
    # fingers point and the way its palm faces (None: along the forearm, palm down), how far the fingers are curled
    # (0 flat .. 1 a fist) and spread
    hand_l=None, hand_l_fw=None, hand_l_palm=None, hand_l_curl=0.35, hand_l_spread=0.3,
    hand_r=None, hand_r_fw=None, hand_r_palm=None, hand_r_curl=0.35, hand_r_spread=0.3,
)


HAND = 1.25      # his hands' size: big, as the films'


def _rot_toward(a, b, deg):
    """Unit vector a turned by deg toward unit vector b (b square to a)."""
    r = math.radians(deg)
    return a * math.cos(r) + b * math.sin(r)


def hand(s, name, side, palm, fw, pn, curl=0.3, spread=0.3, mat='skin', size=1.0, fingers=4, point=0.0):
    """A hand: a palm, four fingers of two joints and a thumb. palm its middle, fw the way the fingers point, pn the way
    the palm faces (the fingers curl that way); side -1 / 1 which hand (the thumb's side). (mat, size, fingers: another
    character's -- film 2's rabbibunnies have fur and three fingers. point: 1 the index finger out straight, the others and
    the thumb curled in.)"""
    palm = np.asarray(palm, float)
    fw = unit(fw)
    pn = unit(np.asarray(pn, float) - fw * np.dot(pn, fw))
    th = unit(np.cross(fw, pn)) * -side          # toward the thumb
    rot = np.eye(4); rot[:3, 0] = th; rot[:3, 1] = pn; rot[:3, 2] = fw
    H = HAND * size
    s.ellipsoid(name, mat, palm, (0.040 * H, 0.019 * H, 0.044 * H), rot=rot, k=0.01)
    lens = (0.047 * H, 0.055 * H, 0.052 * H, 0.042 * H)
    curl_all = curl
    for i in range(fingers):
        curl = curl_all * (1 - point) if i == 0 else curl_all + (0.95 - curl_all) * point
        off = 1.5 - i if fingers == 4 else (1.0 - i) * 1.4     # the index finger nearest the thumb
        base = palm + (fw * 0.034 + th * off * 0.0195 - fw * abs(off) * 0.004) * H
        d0 = unit(fw + th * off * 0.16 * spread * (1 - 0.8 * curl))
        d1 = _rot_toward(d0, pn, 78 * curl)
        d2 = _rot_toward(d0, pn, 78 * curl + 95 * curl + 6)
        mid = base + d1 * lens[i] * 0.55
        tip = mid + d2 * lens[i] * 0.5
        s.rcone(name, mat, base, mid, 0.0118 * H, 0.0108 * H, k=0.008)
        s.rcone(name, mat, mid, tip, 0.0108 * H, 0.0096 * H, k=0.004)
    curl = curl_all + (0.9 - curl_all) * point
    tb = palm + (th * 0.03 - fw * 0.012 + pn * 0.004) * H
    td = unit(th * (0.95 - 0.5 * curl) + fw * (0.55 - 0.15 * curl) + pn * (0.15 + 0.85 * curl))
    tm = tb + td * 0.03 * H
    tt = tm + unit(td + fw * 0.3 * (1 - curl) + pn * 0.6 * curl - th * 0.5 * curl) * 0.026 * H
    s.rcone(name, mat, tb, tm, 0.0135 * H, 0.012 * H, k=0.01)
    s.rcone(name, mat, tm, tt, 0.012 * H, 0.0105 * H, k=0.004)


# standing (film 2): his hips HIP_H over the ground, the seat's frame there; each foot where the pose puts it (on the ground, in the
# hips' frame: x across, z forward), the knees bent toward his front by IK
HIP_H = 0.53
STAND_POSE = dict(foot_l=(-0.1, 0.0), foot_r=(0.1, 0.0), foot_l_lift=0.0, foot_r_lift=0.0, foot_l_turn=-8.0, foot_r_turn=8.0, knees=0.0)


def standing_legs(s, p, lg, shoe_l, shoe_r, cloth, shoe, sole, stripe=False, thigh=0.074, shin=0.057, hip_w=0.078, l1=0.25, l2=0.245,
                  foot_len=0.13, show_thigh=True, show_shin=True, joints=None, hem=None):
    """Two legs standing: from the hips (the current frame's origin is the hips' middle) down to feet on the ground at
    y = -HIP_H (lifted by foot_*_lift), knees bent forward. Returns the ankles' places (world). joints: a list that gets each leg's
    (hip, knee, ankle) in the current frame, for clothes that hang over them."""
    q = dict(STAND_POSE); q.update({k: v for k, v in p.items() if k in STAND_POSE})
    out = []
    for side, key in ((-1, 'foot_l'), (1, 'foot_r')):
        fx, fz = q[key]
        lift = q[key + '_lift']
        hip = vec(side * hip_w, 0.0, 0.0)
        ankle = vec(fx, -HIP_H + 0.075 + lift, fz)
        # (a little forward bend always, more with `knees`: the knee goes forward of the line hip-ankle)
        d = np.linalg.norm(ankle - hip)
        reach = (l1 + l2) * (0.985 - 0.06 * q['knees'])
        if d > reach:
            ankle = hip + (ankle - hip) / d * reach
        knee, ankle = ik(hip, ankle, l1, l2, (side * 0.15, 0.0, 1.0))
        if joints is not None:
            joints.append((hip, knee, ankle))
        t = math.radians(q[key + '_turn'])
        fwd = vec(math.sin(t), 0, math.cos(t))
        toe = ankle + fwd * foot_len + vec(0, -0.035, 0)
        heel = ankle - fwd * 0.03 + vec(0, -0.045, 0)
        cuff = ankle + (knee - ankle) * 0.12
        if show_thigh:
            s.rcone(lg, cloth, hip, knee, thigh, thigh * 0.81, k=0.03)
        if show_shin:
            s.rcone(lg, cloth, knee, cuff, shin, shin * 0.83, k=0.03)
        if stripe:
            _stripe(s, lg, hip + (knee - hip) * 0.2, knee, thigh * 0.9, (side, 0, 0))
            _stripe(s, lg, knee, cuff, shin * 0.92, (side, 0, 0))
        if hem:                 # (trousers of their own: a hem round each leg's end)
            s.torus(lg, hem, tuple(cuff + unit(knee - cuff) * 0.012), shin * 0.83 - 0.003, 0.008, rot=align_y((0, 0, 0), knee - cuff), k=0.006)
        b = shoe_l if side < 0 else shoe_r
        s.rcone(b, shoe, cuff, ankle, shin * 0.72, shin * 0.82, k=0.02)
        s.rcone(b, shoe, ankle + vec(0, -0.012, 0) - fwd * 0.02, toe, 0.05, 0.045, k=0.025)
        s.rcone(b, sole, heel + fwd * 0.01 + vec(0, -0.002, 0), toe + vec(0, -0.028, 0), 0.02, 0.02, k=0.006)
        out.append(s.world(ankle))
    return out


def body_matrix(pose):
    """His body's frame in his seat's (the hands' places are given in the seat's: this takes a place by his face there)."""
    return T(0, 0.06, 0) @ Rx(pose.get('lean', 0.0)) @ Ry(pose.get('twist', 0.0))


def _stripe(s, group, a, b, r, out):
    """The suit's white stripe down the outside (out) of a limb from a to b, r thick: painted on the group's skin."""
    a = np.asarray(a, float); b = np.asarray(b, float)
    y = unit(b - a)
    z = np.asarray(out, float) - y * np.dot(out, y)
    z = unit(z) if np.linalg.norm(z) > 0.2 else unit(np.cross(y, (0, 0, 1)))
    rot = np.eye(4); rot[:3, 0] = np.cross(y, z); rot[:3, 1] = y; rot[:3, 2] = z; rot[:3, 3] = (a + b) / 2 + z * r
    s.box(group, 'suit_white', (0, 0, 0), (r * 0.42, np.linalg.norm(b - a) / 2 + r * 0.3, r * 0.75), rot=rot, rnd=0.004, op=PAINT, k=0.003)


def _sd_rcone(p, a, b, r1, r2):
    """How far p is from a round cone (render.c's): for placing things on a body's skin."""
    ba = b - a; l2 = float(ba @ ba); rr = r1 - r2; a2 = l2 - rr * rr; il2 = 1.0 / l2
    pa = p - a; y = float(pa @ ba); z = y - l2
    w = pa * l2 - ba * y; x2 = float(w @ w); y2 = y * y * l2; z2 = z * z * l2
    k = math.copysign(1.0, rr) * rr * rr * x2
    if math.copysign(1.0, z) * a2 * z2 > k:
        return math.sqrt(x2 + z2) * il2 - r2
    if math.copysign(1.0, y) * a2 * y2 < k:
        return math.sqrt(x2 + y2) * il2 - r1
    return (math.sqrt(x2 * a2 * il2) + y * rr) * il2 - r1


def _sd_ellipsoid(p, c, r):
    q = (p - c) / r; k0 = float(np.linalg.norm(q)); k1 = float(np.linalg.norm(q / r))
    return k0 * (k0 - 1.0) / k1 if k1 > 1e-9 else -float(min(r))


def _flecks(s, group, solids, rays, rng, lo=None):
    """A marl's flecks painted on a group's skin: for each ray (from, toward, how far out at most) the place where it leaves
    the solids (each a distance function and its blend, in the group's order, in the current frame) gets a small blob, dark or
    light. The places are the same from frame to frame in the body's own frame: the flecks stay on the cloth as he moves."""
    def field(q):
        d = None
        for fn, k in solids:
            di = fn(q)
            if d is None:
                d = di
            else:
                h = min(1.0, max(0.0, 0.5 + 0.5 * (d - di) / k))
                d = d + (di - d) * h - k * h * (1 - h)
        return d
    for o, dr, far in rays:
        # (the same numbers for a ray whether or not it finds the skin: a fleck keeps its look as the body bends)
        size = 0.0016 + 0.0034 * rng.uniform() ** 1.8
        tone = rng.uniform()
        long_, tw = rng.uniform(), rng.uniform(0, math.pi)
        t = far + 0.12
        hit = None
        for _ in range(40):
            d = field(o + dr * t)
            if d < 0.0006:
                hit = o + dr * t
                break
            t -= d
            if t <= 0:
                break
        if hit is None or t > far or (lo is not None and hit[1] < lo):
            continue
        mat = 'jumper_dark' if tone < 0.5 else 'jumper_light' if tone < 0.92 else 'jumper_pale'
        if long_ < 0.4:         # (some a short streak along the cloth, not a dot)
            side_ = unit(np.cross(dr, (0.3, 1.0, 0.2)))
            up_ = np.cross(dr, side_)
            along = (side_ * math.cos(tw) + up_ * math.sin(tw)) * size * 1.6
            s.capsule(group, mat, tuple(hit - along), tuple(hit + along), size * 0.62, k=0.0012, op=PAINT)
        else:
            s.sphere(group, mat, tuple(hit), size, k=0.0012, op=PAINT)


def twinsen(s, pose=None, sitting=True, head=None):
    """Twinsen in the current frame, his head as the game's films draw it: a tall egg, bare but for the pony tail in its
    red ring on his crown; big white eyes close together, their lids heavy, and no brows -- the lids do the brows' work; a
    ball of a nose, a small mouth; a thin neck; hands with fingers. He wears what he wears in the mod, not the films' tunic
    and medallion: his racing overalls (Terrain/Citadel/CitadelOveralls.cs, BODY.HQR 1) -- one piece, British racing green,
    snug sleeves and long legs, a white stripe down the outside of each arm and leg, a white belt in a shallow V, a small
    white LBRA patch on his shoulder blade, dark red-brown shoes. Sitting, his seat at the origin, facing +z, his legs hanging over the edge in front of him.
    Returns the places of his head and hands (world)."""
    p = dict(DEFAULT_POSE)
    if pose:
        p.update(pose)
    out = {}
    body_m = Rx(p['lean']) @ Ry(p['twist'])
    # (pose['outfit'] 'everyday': what he wears until the overalls are his again -- the game's body 0: the marl jumper, its
    # sleeves to his wrists, blue jeans, a tan belt with a brass buckle; the same shoes)
    everyday = p.get('outfit') == 'everyday'
    cloth, top = ('jeans', 'jumper') if everyday else ('suit', 'suit')
    if not sitting:
        standing_legs(s, p, 'tw_legs', 'tw_shoe_l', 'tw_shoe_r', cloth, 'shoe', 'sole', stripe=not everyday, hem='jeans_dark' if everyday else None)
    # the legs: thighs along the seat, shins hanging
    lg = 'tw_legs'
    for side, sw in (((-1, p['leg_l']), (1, p['leg_r'])) if sitting else ()):
        hip = vec(side * 0.078, 0.075, 0.0)
        knee = vec(side * 0.094, 0.07, 0.27)
        a = math.radians(sw)
        ankle = knee + vec(0, -0.27 * math.cos(a), 0.27 * math.sin(a))
        toe = ankle + vec(side * 0.012, -0.045 * math.cos(a) + 0.11 * math.sin(a) * 0.3, 0.11 * math.cos(a) * 0.9 + 0.045 * math.sin(a))
        cuff = ankle + (knee - ankle) * 0.1
        s.rcone(lg, cloth, hip, knee, 0.074, 0.06, k=0.03)
        s.rcone(lg, cloth, knee, cuff, 0.057, 0.047, k=0.03)
        if not everyday:
            _stripe(s, lg, hip + (knee - hip) * 0.25, knee, 0.066, (side, 0, 0))
            _stripe(s, lg, knee, cuff, 0.052, (side, 0, 0))
        b = 'tw_shoe_l' if side < 0 else 'tw_shoe_r'
        s.rcone(b, 'shoe', cuff, ankle, 0.04, 0.046, k=0.02)
        s.rcone(b, 'shoe', ankle, toe, 0.05, 0.047, k=0.025)
        sole_dir = unit(toe - ankle)
        down = unit(np.cross(np.cross(sole_dir, knee - ankle), sole_dir)) * -1
        s.rcone(b, 'sole', ankle + down * 0.046 - sole_dir * 0.02, toe + down * 0.042, 0.02, 0.02, k=0.006)
    body = T(0, 0.06, 0) @ body_m
    with s.push(body):
        bd = 'tw_body'
        hu = p['hunch']
        sy = 0.305 + hu * 0.03                       # the shoulders' height
        s.rcone(bd, top, (0, 0.0, 0.0), (0, 0.25, 0.0), 0.132, 0.112, k=0.04)
        s.ellipsoid(bd, top, (0, 0.0, 0.03), (0.158, 0.088, 0.13), k=0.05)                   # his hips, on the seat
        s.capsule(bd, top, (-0.115, sy, 0), (0.115, sy, 0), 0.066, k=0.06)
        s.torus(bd, 'jumper_rib' if everyday else 'suit_dark', (0, sy + 0.05, 0.0), 0.05, 0.012, k=0.012)   # the collar
        trunk = [(lambda q: _sd_rcone(q, vec(0, 0, 0), vec(0, 0.25, 0), 0.132, 0.112), 0.04),
                 (lambda q: _sd_ellipsoid(q, vec(0, 0.0, 0.03), vec(0.158, 0.088, 0.13)), 0.05),
                 (lambda q: _sd_rcone(q, vec(-0.115, sy, 0), vec(0.115, sy, 0), 0.066, 0.066), 0.06)]
        # the white belt: a shallow V, front and back
        for sgn in (() if everyday else (-1, 1)):
            s.box(bd, 'suit_white', (sgn * 0.1, 0.092, 0), (0.105, 0.0125, 0.3), rot=Rz(sgn * 11), rnd=0.004, op=PAINT, k=0.003)
        # the patch on his back, on the shoulder blade: white, "LBRA" in dark letters (four marks, at this size)
        with s.push(T(-0.062, sy - 0.055, -0.1) @ Rz(-8)):
            for j in (() if everyday else (-1, 0, 1, 2, 3)):
                if j < 0:
                    s.box(bd, 'suit_white', (0, 0, 0), (0.046, 0.019, 0.08), rnd=0.004, op=PAINT, k=0.002)
                else:
                    s.box(bd, 'suit_dark', (-0.03 + j * 0.02, 0, 0), (0.0055, 0.011, 0.08), rnd=0.002, op=PAINT, k=0.0015)
        # the arms: the suit's sleeves snug to the wrists, a white stripe down the outside of each; bare hands
        arm = 'tw_arms'
        inv_body = np.linalg.inv(body)

        def to_body(v, w=1.0):
            return (inv_body @ np.array([v[0], v[1], v[2], w]))[:3]
        for side, key in ((-1, 'hand_l'), (1, 'hand_r')):
            sh = vec(side * 0.172, sy - 0.005, 0.0)
            tgt, fw, pn = p[key], p[key + '_fw'], p[key + '_palm']
            if tgt is None and not sitting:     # (standing: hanging at his side)
                tgt = vec(side * 0.215, 0.0, 0.03); fw = vec(side * 0.15, -1, 0.1) if fw is None else fw; pn = vec(-side, 0, 0.1) if pn is None else pn
            if tgt is None:
                tgt = vec(side * 0.1, 0.085, 0.25); fw = vec(0, -0.15, 1) if fw is None else fw; pn = vec(0, -1, 0) if pn is None else pn
            tgt = to_body(tgt)
            if fw is None:
                fw = unit(tgt - sh)
            else:
                fw = unit(to_body(fw, 0.0))
            pn = vec(0, -1, 0.2) if pn is None else to_body(pn, 0.0)
            elbow, wrist = ik(sh, tgt - fw * 0.06, 0.18, 0.18, (side * 0.9, -0.8, -0.35))
            palm = wrist + fw * 0.06
            cuff = wrist - (wrist - elbow) * 0.06
            s.rcone(arm, top, sh, elbow, 0.058, 0.047, k=0.035)
            s.rcone(arm, top, elbow, cuff, 0.046, 0.036, k=0.03)
            if everyday:
                # (the shoulder rounded into the body, as film 2's round_shoulders does it for the suit: here, so that the
                # jumper's flecks are painted over it; the cuff a ribbed band; the flecks along the sleeve)
                half = sh + (elbow - sh) * 0.5
                s.rcone(bd, top, sh, half, 0.052, 0.0465, k=0.05)
                trunk.append((lambda q, a=sh, b=half: _sd_rcone(q, a, b, 0.052, 0.0465), 0.05))
                s.rcone(arm, 'jumper_rib', cuff + unit(elbow - cuff) * 0.034, cuff, 0.039, 0.0375, k=0.004)
                sleeve = [(lambda q, a=sh, b=elbow: _sd_rcone(q, a, b, 0.058, 0.047), 0.035),
                          (lambda q, a=elbow, b=cuff: _sd_rcone(q, a, b, 0.046, 0.036), 0.03)]
                rays = []
                rng = np.random.RandomState(11 if side < 0 else 12)
                for a, b, f0, f1, n in ((sh, elbow, 0.1, 1.0, 560), (elbow, cuff, 0.0, 0.8, 440)):
                    y = unit(b - a)
                    z = vec(side, 0.2, 0.6); z = unit(z - y * np.dot(z, y)) if np.linalg.norm(z - y * np.dot(z, y)) > 0.2 else unit(np.cross(y, (0, 0, 1)))
                    x = np.cross(y, z)
                    for _ in range(n):
                        f, ph = rng.uniform(f0, f1), rng.uniform(0, 2 * math.pi)
                        rays.append((a + (b - a) * f, x * math.cos(ph) + z * math.sin(ph), 0.085))
                _flecks(s, arm, sleeve, rays, rng)
            else:
                _stripe(s, arm, sh + (elbow - sh) * 0.12, elbow, 0.052, (side, 0.2, 0.6))
                _stripe(s, arm, elbow, cuff, 0.041, (side, 0.2, 0.6))
            hname = 'tw_hand_l' if side < 0 else 'tw_hand_r'
            s.capsule(hname, 'skin', cuff - unit(wrist - elbow) * 0.02, palm - fw * 0.02, 0.024, k=0.012)   # the wrist
            hand(s, hname, side, palm, fw, pn, p[key + '_curl'], p[key + '_spread'])
            out[key] = s.world(palm)
        if everyday:
            # the jeans from the belt down, the belt and its buckle, the jumper's ribbed hem over it; then the flecks
            s.box(bd, 'jeans', (0, -0.21, 0), (0.4, 0.3, 0.4), rnd=0, op=PAINT, k=0.002)
            s.box(bd, 'belt_tan', (0, 0.1, 0), (0.4, 0.0135, 0.4), rnd=0, op=PAINT, k=0.0015)
            s.box(bd, 'brass', (0, 0.1, 0.2), (0.019, 0.0165, 0.2), rnd=0.004, op=PAINT, k=0.0015)
            s.box(bd, 'belt_tan', (0, 0.1, 0.2), (0.009, 0.007, 0.2), rnd=0.002, op=PAINT, k=0.0015)
            s.box(bd, 'jumper_rib', (0, 0.127, 0), (0.4, 0.0125, 0.4), rnd=0, op=PAINT, k=0.002)
            rng = np.random.RandomState(10)
            rays = []
            for _ in range(2400):                      # round the trunk
                ph = rng.uniform(0, 2 * math.pi)
                rays.append((vec(0, rng.uniform(0.146, sy + 0.02), 0), vec(math.sin(ph), 0, math.cos(ph)), 0.26))
            for _ in range(700):                       # over the shoulders (the trunk's own flecks reach their fronts and backs)
                ph = rng.uniform(0.25, math.pi - 0.25)
                rays.append((vec(rng.uniform(-0.19, 0.19), sy, 0), vec(0, math.sin(ph), math.cos(ph)), 0.14))
            _flecks(s, bd, trunk, rays, rng, lo=0.142)
        # the head
        with s.push(T(0, sy + 0.04, 0.0) @ Ry(p['head_yaw']) @ Rx(p['head_pitch']) @ Rz(p['head_roll']) @ T(0, 0.205, 0.012)):
            out['head'] = s.world((0, 0, 0))
            if head is not None:            # (another head: film 2's, models2.twinsen_head)
                head(s, p)
                return out
            hd = 'tw_head'
            s.capsule(hd, 'skin', (0, -0.235, -0.022), (0, -0.13, -0.012), 0.037, k=0.02)           # the neck
            s.ellipsoid(hd, 'skin', (0, 0.012, 0.0), (0.111, 0.158, 0.121), k=0.03)                 # the egg
            s.ellipsoid(hd, 'skin', (0, -0.05, 0.008), (0.117, 0.108, 0.117), k=0.05)               # cheeks and chin
            s.sphere(hd, 'nose', (0, -0.034, 0.126), 0.0265, k=0.012)                               # the nose: a ball
            mo, mw, sm = p['mouth_open'], p['mouth_wide'], p['smile']
            my = -0.098
            s.ellipsoid(hd, 'skin', (0, my - 0.02 - mo * 0.03, 0.103), (0.03, 0.011, 0.014), k=0.014)   # the lower lip
            for side in (-1, 1):                                                                    # the ears
                s.ellipsoid(hd, 'skin', (side * 0.116, -0.022, -0.012), (0.02, 0.04, 0.03), k=0.008)
                s.ellipsoid(hd, 'skin_dark', (side * 0.134, -0.02, -0.006), (0.012, 0.024, 0.017), op=SUB, k=0.008)
            # the mouth: a dark line, its corners up or down; open, a hole with his tongue in it
            if mo > 0.04:
                s.ellipsoid(hd, 'mouth', (0, my - mo * 0.022, 0.118), (0.034 * mw + 0.008 * mo, 0.004 + mo * 0.04, 0.05), op=SUB, k=0.005)
                if mo > 0.3:
                    s.ellipsoid(hd, 'tongue', (0, my - mo * 0.05, 0.078), (0.024 * mw, 0.012, 0.034))
            w = 0.036 * mw * (1.0 if mo <= 0.04 else max(0.0, 1 - mo * 4))
            if w > 0.004:
                n = 6
                pts = []
                for i in range(n + 1):
                    x = -w + 2 * w * i / n
                    pts.append((x, my + sm * 0.016 * ((x / w) ** 2 - 0.4)))
                for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
                    L = math.hypot(x1 - x0, y1 - y0) / 2
                    s.box(hd, 'lip', ((x0 + x1) / 2, (y0 + y1) / 2, 0.1), (L + 0.003, 0.0042, 0.05),
                          rot=Rz(math.degrees(math.atan2(y1 - y0, x1 - x0))), rnd=0.004, op=PAINT, k=0.0025)
            # the pony tail: a thick tuft up through the red ring on his crown, swept back and over like a comma, its
            # round tip drooping behind his head; about his head's own height. With a fright the same tuft stands
            # stiff. (y up the ring's axis, z, radius; three strands side by side give the tuft its lobes.)
            lift, sway = p['tail_lift'], p['tail_sway']
            with s.push(T(0, 0.158, -0.022) @ Rz(sway) @ Ry(p['tail_turn'] * (1 - lift)) @ Rx(-16 * (1 - lift) + p['tail_nod'])):
                s.torus('tw_band', 'band', (0, 0.0, 0), 0.05, 0.0175)
                hr = 'tw_hair'
                rest = [(-0.03, 0.0, 0.042), (0.05, -0.002, 0.06), (0.118, -0.026, 0.07), (0.172, -0.078, 0.07), (0.196, -0.145, 0.064),
                        (0.18, -0.212, 0.054), (0.132, -0.258, 0.04)]
                up = [(-0.03, 0.0, 0.042), (0.045, 0.0, 0.058), (0.105, 0.0, 0.066), (0.165, 0.004, 0.067), (0.22, 0.0, 0.061),
                      (0.265, -0.008, 0.05), (0.296, -0.018, 0.036)]
                ctl = [np.array([lerp(a, b, lift) for a, b in zip(q0, q1)]) for q0, q1 in zip(rest, up)]
                ctl = [ctl[0]] + ctl + [ctl[-1]]
                path = []
                for j in range(len(ctl) - 3):          # a smooth curve through them
                    for st in range(3):
                        w = st / 3.0
                        a, b, c, d = ctl[j:j + 4]
                        path.append(0.5 * ((2 * b) + (-a + c) * w + (2 * a - 5 * b + 4 * c - d) * w * w + (-a + 3 * b - 3 * c + d) * w ** 3))
                path.append(ctl[-1])
                for sx, rr in ((0.0, 1.0), (-1.0, 0.8), (1.0, 0.8)):
                    prev = None
                    for n, (y, z, r) in enumerate(path):
                        out = math.sin(math.pi * n / (len(path) - 1)) ** 0.6      # (the strands part in its middle only)
                        q = (sx * r * 0.3 * out, y - abs(sx) * 0.006, z + abs(sx) * r * 0.1 * out, r * (rr + (1 - rr) * (1 - out)))
                        if prev:
                            s.rcone(hr, 'hair', prev[:3], q[:3], prev[3], q[3], k=0.012)
                        prev = q
            # the eyes: big, white, close together, standing out of his face; the iris and pupil painted on; the lids
            # caps of skin over them, slanted for a worried or a cross look
            big = p['eye_big']
            gx, gy = p['gaze']
            for side in (-1, 1):
                e = 'tw_eye_l' if side < 0 else 'tw_eye_r'
                c = vec(side * 0.0495, 0.046, 0.083)
                rad = vec(0.0455 * (0.94 + 0.06 * big), 0.06 * big, 0.045)
                s.ellipsoid(e, 'eye', c, rad)
                gdir = unit(vec(-gx * 0.7 - side * 0.05, gy * 0.55 - 0.05, 1.0))
                ic = c + gdir * rad
                s.sphere(e, 'iris', ic, 0.021, op=PAINT, k=0.002)
                s.sphere(e, 'pupil', ic + gdir * 0.003, 0.0105 * p['pupil'], op=PAINT, k=0.002)
                s.sphere(e, 'glint', ic + vec(0.008, 0.011, 0.004), 0.005, op=PAINT, k=0.001)
                lid, low = p['lids'], p['lids_low']
                slant = Rz(-side * p['lid_tilt'])
                lr = rad * 1.07 + 0.0035
                if lid > 0.01:
                    ly = rad[1] * (1 - 2 * lid)
                    g = e + '_lid'
                    s.ellipsoid(g, 'lid', c, lr)
                    s.box(g, 'lid_edge', (0, 0, 0), (0.3, 0.3, 0.3), rot=T(*c) @ slant @ T(0, ly - 0.3, 0), rnd=0, op=SUB)
                if low > 0.01:
                    ly = -rad[1] * (1 - 2 * low * 0.5)
                    g = e + '_lid2'
                    s.ellipsoid(g, 'lid', c, lr)
                    s.box(g, 'lid_edge', (0, 0, 0), (0.3, 0.3, 0.3), rot=T(*c) @ Rz(side * p['lid_tilt'] * 0.4) @ T(0, ly + 0.3, 0), rnd=0, op=SUB)
    return out


def rod(s, butt, tip_dir, length=1.55, bend=0.0, float_at=None, slack=0.0):
    """The fishing rod: a cane from butt along tip_dir, bent down by `bend` at its tip (a fish on); its line to the float
    (world place) on the water. All in the current frame. Returns the tip's place."""
    butt = np.asarray(butt, float); d = unit(tip_dir)
    g = 'rod'
    n = 7
    prev = butt
    side = unit(np.cross(d, (0, 1, 0)))
    dn = unit(np.cross(side, d))      # the way a bend takes the tip: "down" across the cane
    if dn[1] > 0:
        dn = -dn
    for i in range(1, n + 1):
        t = i / n
        q = butt + d * (length * t) + dn * (bend * t * t * length * 0.35)
        s.rcone(g, 'cane', prev, q, lerp(0.013, 0.004, (i - 1) / n), lerp(0.013, 0.004, t), k=0.002)
        if i < n:
            s.sphere(g, 'cane_ring', q, lerp(0.013, 0.004, t) * 1.35)
        prev = q
    s.capsule(g, 'wood_dark', butt - d * 0.02, butt + d * 0.26, 0.017)        # the grip
    reel = butt + d * 0.33 + dn * 0.035
    s.cyl(g, 'iron', reel - side * 0.02, reel + side * 0.02, 0.035, rnd=0.008)
    s.capsule(g, 'brass', reel + side * 0.02, reel + side * 0.05 + d * 0.02, 0.006)
    tip = prev
    if float_at is not None:
        f = np.asarray(float_at, float)
        # the line: a sag between the tip and the float
        ln = 'line'
        segs = 6
        pp = tip
        for i in range(1, segs + 1):
            t = i / segs
            q = tip + (f + vec(0, 0.09, 0) - tip) * t + vec(0, -slack * math.sin(math.pi * t), 0)
            s.capsule(ln, 'line', pp, q, 0.0035)
            pp = q
    return tip


def fishing_float(s, at, tilt=0.0):
    """The float: red over white, a little mast, at a world place on the water (current frame)."""
    with s.push(T(*at) @ Rz(tilt)):
        g = 'float'
        s.sphere(g, 'float_white', (0, -0.01, 0), 0.04)
        s.box(g, 'float_red', (0, 0.06, 0), (0.1, 0.05, 0.1), rnd=0, op=PAINT, k=0.002)
        s.capsule(g, 'float_red', (0, 0.03, 0), (0, 0.1, 0), 0.007)


# ---------------------------------------------------------------- the shark's fin on its post
def fin_mesh(path):
    """The fin as triangles: a swept blade, thick at its root and its leading edge, thin at its tip and trailing edge.
    Its own frame: z the way it swims (+z forward), y up from its root."""
    H = 0.56
    rows, seg = 28, 20
    rings = []
    for j in range(rows + 1):
        t = j / rows
        y = H * t
        # leading edge sweeps back with height; the trailing edge hooks back a little under the tip
        zf = 0.20 - 0.40 * t ** 1.7
        zb = -0.19 + 0.09 * math.sin(t * math.pi) - 0.03 * t
        if zb > zf - 0.012:
            zb = zf - 0.012
        chord = zf - zb
        thick = 0.036 * (1 - t) ** 0.7 + 0.004
        ring = []
        for i in range(seg):
            a = 2 * math.pi * i / seg
            # an aerofoil-like section: blunt at the front, drawn out behind
            cz = math.cos(a); sx = math.sin(a)
            zz = zb + chord * (0.5 + 0.5 * cz)
            xx = thick * sx * (0.35 + 0.65 * (0.5 + 0.5 * cz)) ** 0.8
            ring.append((xx, y, zz))
        rings.append(ring)
    tris = []
    for j in range(rows):
        for i in range(seg):
            a, b = rings[j][i], rings[j][(i + 1) % seg]
            c, d = rings[j + 1][i], rings[j + 1][(i + 1) % seg]
            tris.append((0, (a, c, b))); tris.append((0, (b, c, d)))
    top = (0.0, H + 0.004, (rings[-1][0][2] + rings[-1][seg // 2][2]) / 2)
    for i in range(seg):
        tris.append((0, (rings[-1][i], top, rings[-1][(i + 1) % seg])))
    bot = (0.0, 0.0, 0.0)
    for i in range(seg):
        tris.append((0, (rings[0][i], rings[0][(i + 1) % seg], bot)))
    write_tri(path, [(30, 66, 112)], tris)


def fin_post(s, fin_tri, m, wheel_turn=0.0, depth=1.05, wobble=0.0):
    """The fin on its post: m places its frame (origin: the post's top, where the fin sits). The post goes down `depth`
    to the cross-shaped base and its four wheels."""
    with s.push(m):
        s.mesh(fin_tri, s.M @ Rz(wobble) @ T(0, 0.0, 0), smooth_deg=62, spec=0.55, shin=46, gain=1.0)
        g = 'post'
        pw = 0.042
        s.box(g, 'post', (0, -depth / 2, 0), (pw, depth / 2, pw), rnd=0.008)
        for i in range(1, 9):       # the grain's bands
            s.box(g, 'post_dark', (0, -depth * i / 9 + 0.02, 0), (pw + 0.02, 0.004, pw + 0.02), rnd=0, op=PAINT, k=0.003)
        for x, w in ((-0.024, 0.0025), (-0.009, 0.0015), (0.006, 0.003), (0.021, 0.0015), (0.03, 0.002)):      # and its streaks, down every side
            s.box(g, 'post_grain', (x, -depth / 2, 0), (w, depth / 2, pw + 0.02), rnd=0, op=PAINT, k=0.002)
            s.box(g, 'post_grain', (0, -depth / 2, -x), (pw + 0.02, depth / 2, w), rnd=0, op=PAINT, k=0.002)
        s.box(g, 'post', (0, 0.0, 0), (pw + 0.016, 0.022, 0.12), rnd=0.008)                   # the cap the fin stands on
        s.sphere(g, 'nail', (pw + 0.004, -0.06, 0), 0.01); s.sphere(g, 'nail', (pw + 0.004, -0.12, 0), 0.01)
        # the cross-bar half-way down: a thin stick through the post
        s.capsule(g, 'wood_light', (-0.2, -depth * 0.52, 0.0), (0.2, -depth * 0.52 + 0.012, 0.0), 0.011)
        # the base: a cross of two beams, a wheel at each end
        b = 'post_base'
        by = -depth
        arm = 0.24
        s.box(b, 'post', (0, by, 0), (arm, 0.035, 0.045), rnd=0.008)
        s.box(b, 'post', (0, by, 0), (0.045, 0.035, arm), rnd=0.008)
        s.box(b, 'post_dark', (0, by + 0.05, 0), (0.07, 0.03, 0.07), rnd=0.01)
        k = 0
        for dx, dz in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            w = 'wheel%d' % k; k += 1
            c = vec(dx * (arm + 0.035), by - 0.02, dz * (arm + 0.035))
            # every wheel rolls the way the fin swims: its axle across (x)
            ax = vec(1, 0, 0)
            s.cyl(w, 'wheel', c - ax * 0.04, c + ax * 0.04, 0.088, rnd=0.016)
            s.cyl(w, 'wheel_rim', c - ax * 0.047, c + ax * 0.047, 0.03, rnd=0.008)
            for j in range(4):      # the boards' seams, turning with the wheel
                a = math.radians(wheel_turn + j * 45)
                with s.push(T(*c) @ Rx(math.degrees(a))):
                    s.box(w, 'wheel_rim', (0, 0, 0), (0.06, 0.1, 0.004), rnd=0, op=PAINT, k=0.002)
