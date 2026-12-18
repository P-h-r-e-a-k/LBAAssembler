"""The ferry film's models, built from rounded solids (scenelib): the car ferry (after the mod's own, Terrain/Citadel/
CitadelProps.Ferry.cs: the same hull, deck, ramps, wheelhouse and colours, at film detail), Twinsen (after the game's films:
the big head and eyes, the pony tail in its red ring, the blue tunic, the medallion), his rod and float, and the shark's fin on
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
    m('skin', srgb(228, 164, 120), 0.18, 22, flags=SKIN)
    m('nose', srgb(222, 150, 112), 0.25, 26, flags=SKIN)
    m('skin_dark', srgb(196, 128, 92), 0.15, 20, flags=SKIN)
    m('lip', srgb(120, 40, 36), 0.2, 20)
    m('mouth', srgb(70, 16, 18), 0.1, 10)
    m('tongue', srgb(210, 90, 90), 0.3, 30)
    m('hair', srgb(104, 56, 28), 0.35, 26)
    m('band', srgb(214, 34, 30), 0.5, 50)
    m('tunic', srgb(118, 168, 232), 0.12, 14)
    m('tunic_trim', srgb(70, 112, 190), 0.12, 14)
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
        c = 'crates'
        s.box(c, 'wood', (0.72, DECK + 0.17, 0.75), (0.17, 0.17, 0.17), rot=Ry(12), rnd=0.012)
        s.box(c, 'wood', (0.98, DECK + 0.14, 0.42), (0.14, 0.14, 0.14), rot=Ry(-20), rnd=0.012)
        s.box(c, 'wood_light', (0.76, DECK + 0.45, 0.74), (0.12, 0.11, 0.12), rot=Ry(35), rnd=0.012)
        for dx, dz, ry, hh in ((0.72, 0.75, 12, 0.17), (0.98, 0.42, -20, 0.14)):
            with s.push(T(dx, DECK + hh, dz) @ Ry(ry)):
                for a in (-1, 1):
                    s.box(c, 'wood_dark', (a * hh * 0.72, 0, 0), (0.022, hh + 0.012, hh + 0.012), rnd=0.004)
        b = 'barrel'
        bx, bz = -0.86, 0.86
        s.ellipsoid(b, 'wood', (bx, DECK + 0.21, bz), (0.17, 0.26, 0.17))
        s.box(b, 'wood', (bx, DECK + 0.47, bz), (0.3, 0.06, 0.3), op=SUB)
        s.box(b, 'wood', (bx, DECK - 0.05, bz), (0.3, 0.06, 0.3), op=SUB)
        for y in (0.08, 0.21, 0.34):
            s.torus(b, 'iron', (bx, DECK + y, bz), 0.16 + (0.012 if y == 0.21 else 0), 0.012)
        rp = 'rope'
        for i in range(4):
            s.torus(rp, 'rope', (-0.95, DECK + 0.025 + i * 0.04, -1.9), 0.15 - i * 0.012, 0.024)
        for x in (-0.44, 0.44):                    # bollards by the stern's gate
            s.cyl('bollard', 'iron', (x * 1.25, DECK, -2.36), (x * 1.25, DECK + 0.14, -2.36), 0.035, rnd=0.01)
            s.cyl('bollard', 'iron', (x * 1.25, DECK + 0.13, -2.36), (x * 1.25, DECK + 0.16, -2.36), 0.05, rnd=0.012)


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
    head_yaw=0.0, head_pitch=0.0, head_roll=0.0,       # degrees: + yaw to his left, + pitch down
    gaze=(0.0, 0.0),                                    # where the irises sit: x to his left, y up (-1..1)
    lids=0.12, lids_low=0.0,                            # the upper lids' fall (0 open, 1 shut), the lower lids' rise
    pupil=1.0, eye_big=1.0,                             # the pupils' size, the eyes' (wide with fright)
    brow_raise=0.0, brow_tilt=0.0,                      # brows up (+) or down, tilted (+: worried, inner ends up; -: cross)
    mouth_open=0.0, mouth_wide=1.0, smile=0.3,          # the mouth
    tail_lift=0.0, tail_sway=0.0,                       # the pony tail: 1 standing on end; swung to his side (degrees)
    lean=0.0, twist=0.0, hunch=0.0,                     # the body: leant forward (degrees), turned, shoulders up
    leg_l=0.0, leg_r=0.0,                               # the shins' swing (degrees forward of hanging)
    hand_r=None, hand_l=None,                           # the hands' places in his own frame (None: on his knees)
    hands_fist=1.0,
)


def twinsen(s, pose=None, sitting=True):
    """Twinsen in the current frame: sitting, his seat at the origin, facing +z, his legs hanging over the edge in front
    of him. Returns the places of his hands (world)."""
    p = dict(DEFAULT_POSE)
    if pose:
        p.update(pose)
    out = {}
    body_m = Rx(p['lean']) @ Ry(p['twist'])
    # the legs: thighs along the seat, shins hanging
    lg = 'tw_legs'
    for side, sw in ((-1, p['leg_l']), (1, p['leg_r'])):
        hip = vec(side * 0.075, 0.075, 0.0)
        knee = vec(side * 0.085, 0.07, 0.27)
        a = math.radians(sw)
        ankle = knee + vec(0, -0.27 * math.cos(a), 0.27 * math.sin(a))
        toe = ankle + vec(side * 0.012, -0.045 * math.cos(a) + 0.11 * math.sin(a) * 0.3, 0.11 * math.cos(a) * 0.9 + 0.045 * math.sin(a))
        s.rcone(lg, 'trousers', hip, knee, 0.078, 0.062, k=0.03)
        s.rcone(lg, 'trousers', knee, ankle + (knee - ankle) * 0.25, 0.058, 0.05, k=0.03)
        b = 'tw_boot_l' if side < 0 else 'tw_boot_r'
        s.rcone(b, 'boot', ankle + (knee - ankle) * 0.32, ankle, 0.058, 0.052, k=0.02)
        s.rcone(b, 'boot', ankle, toe, 0.054, 0.05, k=0.025)
        s.torus(b, 'boot', ankle + (knee - ankle) * 0.34, 0.056, 0.014, rot=align_y((0, 0, 0), knee - ankle), k=0.01)
        sole_dir = unit(toe - ankle)
        down = unit(np.cross(np.cross(sole_dir, knee - ankle), sole_dir)) * -1
        s.rcone(b, 'sole', ankle + down * 0.05 - sole_dir * 0.02, toe + down * 0.045, 0.02, 0.02, k=0.006)
    with s.push(T(0, 0.06, 0) @ body_m):
        bd = 'tw_body'
        hu = p['hunch']
        s.rcone(bd, 'tunic', (0, 0.0, 0.0), (0, 0.27, 0.0), 0.135, 0.105, k=0.04)
        s.ellipsoid(bd, 'tunic', (0, -0.01, 0.06), (0.165, 0.085, 0.18), k=0.05)           # the tunic's skirt over his lap
        s.capsule(bd, 'tunic', (-0.105, 0.30 + hu * 0.03, 0), (0.105, 0.30 + hu * 0.03, 0), 0.062, k=0.05)
        s.torus(bd, 'tunic_trim', (0, 0.345, 0.0), 0.07, 0.018, k=0.012)                     # the collar
        s.torus('tw_belt', 'belt', (0, 0.075, 0.0), 0.128, 0.017, rot=np.diag([1, 1, 1.0, 1]))
        s.box('tw_belt', 'gold', (0, 0.075, 0.13), (0.022, 0.022, 0.008), rnd=0.006)
        # the necklace: a red cord, the medallion on his chest
        nk = 'tw_necklace'
        s.torus(nk, 'cord', (0, 0.31, 0.055), 0.085, 0.009, rot=Rx(62))
        s.cyl(nk, 'gold', (0, 0.235, 0.118), (0, 0.24, 0.136), 0.034, rnd=0.006)
        s.torus(nk, 'gold', (0, 0.2375, 0.137), 0.022, 0.004, rot=Rx(80))
        # the arms: sleeves widening to the cuff, the hands
        arm = 'tw_arms'
        hands = {}
        for side, key in ((-1, 'hand_l'), (1, 'hand_r')):
            sh = vec(side * 0.15, 0.295 + hu * 0.04, 0.0)
            tgt = p[key]
            if tgt is None:
                tgt = vec(side * 0.1, 0.06, 0.24)
            else:      # given in his seat's frame: into the body's
                tgt = (np.linalg.inv(T(0, 0.06, 0) @ body_m) @ np.array([tgt[0], tgt[1], tgt[2], 1.0]))[:3]
            elbow, wrist = ik(sh, tgt, 0.17, 0.17, (side * 0.9, -0.8, -0.35))
            s.rcone(arm, 'tunic', sh, elbow, 0.058, 0.05, k=0.03)
            s.rcone(arm, 'tunic', elbow, wrist - (wrist - elbow) * 0.12, 0.05, 0.062, k=0.03)
            fw = unit(wrist - elbow)
            hname = 'tw_hand_l' if side < 0 else 'tw_hand_r'
            palm = wrist + fw * 0.03
            s.ellipsoid(hname, 'skin', palm, (0.042, 0.05, 0.042), k=0.012)
            # fingers curled round what he holds: four knuckles and a thumb
            up = unit(np.cross(fw, (side, 0, 0)))
            sd = unit(np.cross(up, fw))
            for i in range(4):
                base = palm + fw * 0.03 + sd * (i - 1.5) * 0.02 * 1.0
                tip = base + fw * 0.012 - up * 0.04 * p['hands_fist'] + fw * 0.03 * (1 - p['hands_fist'])
                s.capsule(hname, 'skin', base, tip, 0.0125, k=0.008)
            s.capsule(hname, 'skin', palm - sd * side * 0.0 + up * 0.02 + sd * (-side) * 0.035, palm + fw * 0.035 + up * 0.035 + sd * (-side) * 0.02, 0.014, k=0.01)
            hands[key] = s.world(palm)
        out.update(hands)
        # the head
        with s.push(T(0, 0.345, 0.0) @ Ry(p['head_yaw']) @ Rx(p['head_pitch']) @ Rz(p['head_roll']) @ T(0, 0.215, 0.015)):
            out['head'] = s.world((0, 0, 0))
            hd = 'tw_head'
            s.capsule(hd, 'skin', (0, -0.225, -0.02), (0, -0.12, -0.01), 0.05, k=0.02)        # the neck
            s.ellipsoid(hd, 'skin', (0, 0.0, 0.0), (0.172, 0.176, 0.172), k=0.03)
            s.ellipsoid(hd, 'skin', (0, -0.062, 0.022), (0.142, 0.112, 0.138), k=0.06)          # cheeks and chin
            s.sphere(hd, 'nose', (0, -0.040, 0.172), 0.025, k=0.024)                         # the nose
            for side in (-1, 1):
                s.ellipsoid(hd, 'skin', (side * 0.168, -0.02, -0.012), (0.022, 0.046, 0.036), k=0.012)
                s.ellipsoid(hd, 'skin_dark', (side * 0.184, -0.02, -0.006), (0.012, 0.026, 0.02), op=SUB, k=0.008)
            # the mouth: a cut, wider with a smile, taller open
            mo, mw = p['mouth_open'], p['mouth_wide']
            my = -0.105
            s.ellipsoid(hd, 'mouth', (0, my - mo * 0.02, 0.135), (0.05 * mw, 0.006 + mo * 0.045, 0.06), op=SUB, k=0.006)
            if mo > 0.3:
                s.ellipsoid(hd, 'tongue', (0, my - mo * 0.05, 0.085), (0.032 * mw, 0.014, 0.04), k=0.0)
            if p['smile'] > 0.01 and mo < 0.5:      # the corners turned up
                for side in (-1, 1):
                    s.sphere(hd, 'mouth', (side * 0.05 * mw, my + 0.008 * p['smile'], 0.128), 0.01 + 0.006 * p['smile'], op=SUB, k=0.008)
            # the brows
            def on_brow(x, y):      # a place on his forehead's skin
                return vec(x, y, 0.172 * math.sqrt(max(0.05, 1 - (x / 0.172) ** 2 - (y / 0.176) ** 2)) + 0.003)
            for side in (-1, 1):
                by = 0.100 + min(1.0, p['brow_raise']) * 0.024
                inner = on_brow(side * 0.026, by + p['brow_tilt'] * 0.016)
                outer = on_brow(side * 0.108, by - p['brow_tilt'] * 0.014 - 0.006)
                mid = on_brow(side * 0.07, (inner[1] + outer[1]) / 2 + 0.012)
                s.capsule(hd, 'brow', inner, mid, 0.011, k=0.004)
                s.capsule(hd, 'brow', mid, outer, 0.010, k=0.004)
            # the hair: a cap over the top and back of his head, the pony tail up through its red ring
            hr = 'tw_hair'
            s.ellipsoid(hr, 'hair', (0, 0.03, -0.035), (0.176, 0.168, 0.17))
            s.ellipsoid(hr, 'hair', (0, 0.035, 0.3), (0.3, 0.125, 0.3), op=SUB, k=0.02)           # the hairline over his brow
            for side in (-1, 1):                                                                  # sideburns
                s.ellipsoid(hr, 'hair', (side * 0.158, 0.02, 0.03), (0.02, 0.06, 0.035), k=0.02)
            lift, sway = p['tail_lift'], p['tail_sway']
            with s.push(T(0, 0.165, -0.055) @ Rz(sway) @ Rx(-18 * (1 - lift))):
                s.rcone(hr, 'hair', (0, -0.02, 0), (0, 0.075, 0), 0.05, 0.042, k=0.02)
                s.torus('tw_band', 'band', (0, 0.05, 0), 0.046, 0.019)
                # the tail: a fat curl falling back, or -- frightened -- standing straight up
                pts = [(0.075, 0.0, 0.046), (0.17, -0.03, 0.074), (0.25, -0.12, 0.08), (0.24, -0.23, 0.064), (0.16, -0.31, 0.04), (0.07, -0.34, 0.012)]
                up_pts = [(0.075, 0.0, 0.046), (0.18, 0.0, 0.07), (0.30, -0.005, 0.066), (0.41, 0.005, 0.05), (0.50, 0.0, 0.03), (0.57, 0.0, 0.01)]
                prev = None
                for (y0, z0, r0), (y1, z1, r1) in zip(pts, up_pts):
                    q = (0.0, lerp(y0, y1, lift), lerp(z0, z1, lift), lerp(r0, r1, lift))
                    if prev:
                        s.rcone(hr, 'hair', prev[:3], q[:3], prev[3], q[3], k=0.03)
                    prev = q
            # the eyes: big, close together; the iris and pupil painted on, the lids skin over the top
            big = p['eye_big']
            for side in (-1, 1):
                e = 'tw_eye_l' if side < 0 else 'tw_eye_r'
                c = vec(side * 0.064, 0.028, 0.118)
                rad = vec(0.056 * (0.92 + 0.08 * big), 0.068 * big, 0.05)
                s.ellipsoid(e, 'eye', c, rad)
                gx, gy = p['gaze']
                gdir = unit(vec(-gx * 0.75 + side * 0.03, gy * 0.6, 1.0))
                ic = c + gdir * rad * 1.0
                s.sphere(e, 'iris', ic, 0.03, op=PAINT, k=0.002)
                s.sphere(e, 'pupil', ic + gdir * 0.004, 0.015 * p['pupil'], op=PAINT, k=0.002)
                s.sphere(e, 'glint', ic + vec(0.011, 0.014, 0.006), 0.0065, op=PAINT, k=0.001)
                # lids: a dark edge, skin above it
                lid = p['lids']
                ly = c[1] + rad[1] * (1 - 2 * lid)
                if lid > 0.02:
                    s.box(e, 'brow', (c[0], ly + 0.25, c[2]), (0.2, 0.25, 0.2), rnd=0, op=PAINT, k=0.003)
                    s.box(e, 'skin_dark', (c[0], ly + 0.25 + 0.007, c[2]), (0.2, 0.25, 0.2), rnd=0, op=PAINT, k=0.002)
                low = p['lids_low']
                if low > 0.02:
                    lly = c[1] - rad[1] * (1 - 2 * low * 0.5)
                    s.box(e, 'skin_dark', (c[0], lly - 0.25, c[2]), (0.2, 0.25, 0.2), rnd=0, op=PAINT, k=0.003)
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
