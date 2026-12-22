"""The ferry film's models, built from rounded solids (scenelib): the car ferry (after the mod's own, Terrain/Citadel/
CitadelProps.Ferry.cs: the same hull, deck, ramps, wheelhouse and colours, at film detail), Twinsen (after the game's films:
the tall egg of a head, the big eyes, the pony tail in its red ring -- in the mod's green racing overalls), his
car parked on the deck (the game's own buggy, as triangles), his rod and float, and the shark's fin on
its wooden post and wheels (LBA1's "shark": a navy fin on a tall post, a cross-bar half-way down, four chunky wheels on a
cross-shaped base).

Units: a game unit / 1000 (Twinsen stands about 1.2 tall). The ferry's own frame: x across, y up from the waterline, z along,
the wheelhouse at +z -- the bow -- and the stern at -z."""
import math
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
    m('post_dark', srgb(88, 50, 24), 0.12, 12)
    m('wheel', srgb(190, 136, 62), 0.2, 20)
    m('wheel_rim', srgb(110, 66, 30), 0.2, 20)
    m('nail', srgb(70, 70, 74), 0.7, 60)


# ---------------------------------------------------------------- the ferry
def ferry(s, clutter=True, gate_open=True):
    """The car ferry in the current frame (origin at the waterline under its middle)."""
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
        b = 'barrel'
        bx, bz = -1.13, 1.22
        s.ellipsoid(b, 'wood', (bx, DECK + 0.21, bz), (0.15, 0.26, 0.15))
        s.box(b, 'wood', (bx, DECK + 0.47, bz), (0.3, 0.06, 0.3), op=SUB)
        s.box(b, 'wood', (bx, DECK - 0.05, bz), (0.3, 0.06, 0.3), op=SUB)
        for y in (0.08, 0.21, 0.34):
            s.torus(b, 'iron', (bx, DECK + y, bz), 0.14 + (0.012 if y == 0.21 else 0), 0.012)
        rp = 'rope'
        for i in range(4):
            s.torus(rp, 'rope', (-1.17, DECK + 0.025 + i * 0.04, -2.05), 0.13 - i * 0.012, 0.022)
        for x in (-0.44, 0.44):                    # bollards by the stern's gate
            s.cyl('bollard', 'iron', (x * 1.25, DECK, -2.36), (x * 1.25, DECK + 0.14, -2.36), 0.035, rnd=0.01)
            s.cyl('bollard', 'iron', (x * 1.25, DECK + 0.13, -2.36), (x * 1.25, DECK + 0.16, -2.36), 0.05, rnd=0.012)


# ---------------------------------------------------------------- his car
def car_mesh(src, out):
    """Twinsen's car, empty: the game's buggy (entity 12's body while he drives, BODY.HQR 14, written by Export's `body`) with
    its driver taken out -- there is no body of the car alone, and he is at the stern with his rod. The driver is told from
    the car by his colours and his place: his skin, his hair, his eyes, the cord and the medallion, and the faces of his
    tunic and legs, which share the seat's green but stand over its middle. Game units; the car's nose at +z."""
    mats, tris = read_tri(src)
    skin, hair, cord, gold, seat = (204, 188, 164), (96, 68, 48), (192, 164, 104), (180, 156, 96), (76, 112, 88)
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
    # its colours as the game shows them in the sun: the paint a little richer than the palette's middle step, the tyres dark
    def paint(m):
        r, g, b = m[:3]
        if (r, g, b) == (136, 136, 120):
            return (62, 62, 58) + tuple(m[3:])
        mean = (r + g + b) / 3
        return tuple(int(max(0, min(255, mean + (c - mean) * 1.45))) for c in (r, g, b)) + tuple(m[3:])
    write_tri_raw(out, [paint(m) for m in mats], np.array(keep, dtype=tris.dtype))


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
                  foot_len=0.13, show_thigh=True, show_shin=True):
    """Two legs standing: from the hips (the current frame's origin is the hips' middle) down to feet on the ground at
    y = -HIP_H (lifted by foot_*_lift), knees bent forward. Returns the ankles' places (world)."""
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
    if not sitting:
        standing_legs(s, p, 'tw_legs', 'tw_shoe_l', 'tw_shoe_r', 'suit', 'shoe', 'sole', stripe=True)
    # the legs: thighs along the seat, shins hanging
    lg = 'tw_legs'
    for side, sw in (((-1, p['leg_l']), (1, p['leg_r'])) if sitting else ()):
        hip = vec(side * 0.078, 0.075, 0.0)
        knee = vec(side * 0.094, 0.07, 0.27)
        a = math.radians(sw)
        ankle = knee + vec(0, -0.27 * math.cos(a), 0.27 * math.sin(a))
        toe = ankle + vec(side * 0.012, -0.045 * math.cos(a) + 0.11 * math.sin(a) * 0.3, 0.11 * math.cos(a) * 0.9 + 0.045 * math.sin(a))
        cuff = ankle + (knee - ankle) * 0.1
        s.rcone(lg, 'suit', hip, knee, 0.074, 0.06, k=0.03)
        s.rcone(lg, 'suit', knee, cuff, 0.057, 0.047, k=0.03)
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
        s.rcone(bd, 'suit', (0, 0.0, 0.0), (0, 0.25, 0.0), 0.132, 0.112, k=0.04)
        s.ellipsoid(bd, 'suit', (0, 0.0, 0.03), (0.158, 0.088, 0.13), k=0.05)                # his hips, on the seat
        s.capsule(bd, 'suit', (-0.115, sy, 0), (0.115, sy, 0), 0.066, k=0.06)
        s.torus(bd, 'suit_dark', (0, sy + 0.05, 0.0), 0.05, 0.012, k=0.012)                  # the collar
        # the white belt: a shallow V, front and back
        for sgn in (-1, 1):
            s.box(bd, 'suit_white', (sgn * 0.1, 0.092, 0), (0.105, 0.0125, 0.3), rot=Rz(sgn * 11), rnd=0.004, op=PAINT, k=0.003)
        # the patch on his back, on the shoulder blade: white, "LBRA" in dark letters (four marks, at this size)
        with s.push(T(-0.062, sy - 0.055, -0.1) @ Rz(-8)):
            s.box(bd, 'suit_white', (0, 0, 0), (0.046, 0.019, 0.08), rnd=0.004, op=PAINT, k=0.002)
            for j in range(4):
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
            s.rcone(arm, 'suit', sh, elbow, 0.058, 0.047, k=0.035)
            s.rcone(arm, 'suit', elbow, cuff, 0.046, 0.036, k=0.03)
            _stripe(s, arm, sh + (elbow - sh) * 0.12, elbow, 0.052, (side, 0.2, 0.6))
            _stripe(s, arm, elbow, cuff, 0.041, (side, 0.2, 0.6))
            hname = 'tw_hand_l' if side < 0 else 'tw_hand_r'
            s.capsule(hname, 'skin', cuff - unit(wrist - elbow) * 0.02, palm - fw * 0.02, 0.024, k=0.012)   # the wrist
            hand(s, hname, side, palm, fw, pn, p[key + '_curl'], p[key + '_spread'])
            out[key] = s.world(palm)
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
