"""What the last film (film9.py, ENDLB) adds: the pram -- a coach-built one, as the Francos' nurse's (Terrain/NursePram.cs: a tub, a
folding hood at its far end, the handle at the pusher's end), made a racer: fat slick tyres, a little engine slung under the tub, two
exhausts under the handle, British racing green with white stripes and a number, a small steering wheel inside -- and the two mittens
that take it. The baby is never drawn: the game's own last film showed none of it."""
import math
import zlib
import numpy as np
from scenelib import *

K = 0.8                    # the pram's size: Twinsen is a short man (his hips 0.53 m up), and its handle comes to his elbows
EYE = (0.0, 0.725, -0.26)  # the baby's eyes, in the pram's own measures (before K): its head on the pillow under the hood
WHEEL_C = (0.0, 0.80, 0.13)        # the steering wheel's middle
WHEEL_R = 0.075
HANDLE = (0.0, 0.97, 0.64)         # the handle's bar: its middle
STEP = (0.0, 0.24, 0.5)            # the bar between the exhausts that a grown man can stand on
AXLES = (-0.27, 0.29)              # the wheels' axles along the pram (the hood's end first)
TYRE_R = 0.165
TRACK = 0.31                       # a wheel's middle from the pram's
HOOD_Z = -0.17                     # the hood's mouth: its first hoop


def materials(s):
    m = s.mat
    m('p9_green', srgb(22, 92, 52), 0.45, 60, refl=0.06)          # coach paint: British racing green, as his overalls
    m('p9_green_dark', srgb(12, 54, 32), 0.3, 40)
    m('p9_white', srgb(240, 238, 230), 0.4, 50)
    m('p9_cream', srgb(236, 226, 200), 0.05, 8)                   # the lining
    m('p9_quilt', srgb(46, 112, 196), 0.12, 14)                   # the blanket: the old film's blue ...
    m('p9_gold', srgb(232, 190, 80), 0.5, 40)                     # ... with its gold specks
    m('p9_pillow', srgb(244, 242, 236), 0.04, 8)
    m('p9_zo_lid', srgb(226, 150, 164), 0.02, 6)                  # Zoe's painted lids seen from a hand's breadth: a softer pink
    m('p9_chrome', srgb(196, 200, 208), 0.9, 120, refl=0.35)
    m('p9_steel', srgb(120, 124, 132), 0.6, 60)
    m('p9_tyre', srgb(20, 20, 22), 0.12, 12)
    m('p9_hub', srgb(244, 200, 40), 0.5, 50)                      # (the yellow of his car)
    m('p9_black', srgb(14, 14, 16), 0.2, 20)
    m('p9_leather', srgb(92, 50, 28), 0.25, 24)
    m('p9_wheel', srgb(120, 70, 36), 0.5, 60)                     # the steering wheel's wooden rim
    m('p9_mitt', srgb(26, 104, 58), 0.03, 6)                      # knitted, the overalls' green
    m('p9_mitt_white', srgb(238, 236, 226), 0.03, 6)
    m('p9_red', srgb(200, 36, 30), 0.3, 30)
    m('p9_cup', srgb(240, 196, 64), 0.8, 90, refl=0.25)
    m('p9_lining', srgb(232, 222, 198), 0.04, 8)                  # the hood's lining
    m('p9_lining_dark', srgb(176, 164, 140), 0.04, 8)
    m('p9_hoop', srgb(150, 156, 166), 0.7, 70)                    # the hood's hoops: bright steel, as the old film's
    m('p9_smoke', (0.42, 0.42, 0.45), 0.0, 1)


def _ring(s, group, mat, c, rx, rz, r, n=28, a0=0.0, a1=360.0, k=0.004):
    """A rail along an ellipse in plan (rx by rz) at c."""
    pts = [(c[0] + rx * math.sin(math.radians(a0 + (a1 - a0) * i / n)), c[1], c[2] + rz * math.cos(math.radians(a0 + (a1 - a0) * i / n))) for i in range(n + 1)]
    for a, b in zip(pts, pts[1:]):
        s.capsule(group, mat, a, b, r, k=k)


def number_one(s, group, at, right, up, out, size=0.07):
    """A white roundel with a black 1 on it, painted on a group's skin at a place: right / up / out are the roundel's own axes."""
    R = np.eye(4); R[:3, 0] = unit(right); R[:3, 1] = unit(up); R[:3, 2] = unit(out); R[:3, 3] = at
    with s.push(R):
        s.ellipsoid(group, 'p9_white', (0, 0, 0), (size, size, 0.06), op=PAINT, k=0.002)
        s.box(group, 'p9_black', (0.004, 0, 0), (0.011, size * 0.6, 0.07), rnd=0.003, op=PAINT, k=0.001)
        s.box(group, 'p9_black', (-0.013, size * 0.38, 0), (0.017, 0.010, 0.07), rot=Rz(38), rnd=0.003, op=PAINT, k=0.001)
        s.box(group, 'p9_black', (0.004, -size * 0.58, 0), (0.03, 0.008, 0.07), rnd=0.003, op=PAINT, k=0.001)


def wheel(s, name, c, side, turn=0.0, R=TYRE_R, w=0.058):
    """A fat slick on a yellow dished hub, its axis along x; side: which way its face looks."""
    with s.push(T(*c) @ Rx(turn)):
        s.torus(name + '_tyre', 'p9_tyre', (0, 0, 0), R - w, w, rot=Rz(90))
        s.cyl(name + '_tyre', 'p9_tyre', (-w * 0.9, 0, 0), (w * 0.9, 0, 0), R - w * 0.55, rnd=0.02, k=0.02)
        s.cyl(name + '_hub', 'p9_hub', (side * (w * 0.9 - 0.004), 0, 0), (side * (w * 0.9 + 0.008), 0, 0), R - w * 1.25, rnd=0.006)
        s.ellipsoid(name + '_hub', 'p9_hub', (side * (w * 0.9 + 0.004), 0, 0), (0.022, 0.05, 0.05), k=0.01)
        s.sphere(name + '_nut', 'p9_chrome', (side * (w * 0.9 + 0.024), 0, 0), 0.016)
        for j in range(5):                      # five holes round the hub: so that it is seen to turn
            a = math.radians(72 * j)
            s.sphere(name + '_hub', 'p9_black', (side * (w * 0.9 + 0.008), 0.068 * math.cos(a), 0.068 * math.sin(a)), 0.016, op=PAINT, k=0.002)


SPRING_Y = 0.3                     # the height (pram's measures) its body rocks about on its springs


def sprung(dy=0.0, pitch=0.0, roll=0.0):
    """The body's place on its springs, in the pram's frame (metres): sunk dy, its handle's end down by pitch, rolled (degrees)."""
    return T(0, -dy, 0) @ T(0, SPRING_Y * K, 0) @ Rx(pitch) @ Rz(roll) @ T(0, -SPRING_Y * K, 0)


def pram(s, roll=0.0, steer=0.0, shake=0.0, hood=True, inside=True, name='pram', spring=(0.0, 0.0, 0.0)):
    """The pram, the current frame its place: the ground under its middle, the hood's end toward -z (the way it drives), the handle
    toward +z. roll: how far its wheels have turned (degrees); steer: the little wheel's turn; shake: the engine's shiver (0..1);
    spring: the body on its springs (sprung's dy, pitch, roll): the tub, the hood, the handle and the step, not the wheels."""
    g = name
    with s.push(Sc(K)):
        s.kmul = K
        sp = T(0, -spring[0] / K, 0) @ T(0, SPRING_Y, 0) @ Rx(spring[1]) @ Rz(spring[2]) @ T(0, -SPRING_Y, 0)
        bob = sp @ T(0, 0.004 * shake * math.sin(roll * 0.9 + 1.0), 0)
        with s.push(bob):
            # the tub: a boat of a body on its springs, hollow, its rim a white rail
            s.ellipsoid(g + '_tub', 'p9_green', (0, 0.60, 0.0), (0.255, 0.205, 0.50))
            s.box(g + '_tub', 'p9_cream', (0, 0.66 + 0.3, 0), (0.4, 0.3, 0.7), rnd=0, op=SUB)
            if inside:
                s.ellipsoid(g + '_tub', 'p9_cream', (0, 0.62, 0.0), (0.225, 0.185, 0.465), op=SUB)
            for sgn in (-1, 1):                                  # two white stripes along it, bow to stern
                s.box(g + '_tub', 'p9_white', (sgn * 0.035, 0.4, 0), (0.016, 0.4, 0.7), rnd=0, op=PAINT, k=0.002)
            s.box(g + '_tub', 'p9_white', (0, 0.615, 0), (0.4, 0.012, 0.7), rnd=0, op=PAINT, k=0.002)          # a coach line under the rim
            for sgn in (-1, 1):
                number_one(s, g + '_tub', (sgn * 0.25, 0.535, 0.03), (0, 0, -sgn), (0, 1, 0), (sgn, 0, 0), 0.066)
            _ring(s, g + '_rim', 'p9_white', (0, 0.662, 0), 0.243, 0.478, 0.014)
            if inside:
                # the blanket (the old film's blue, quilted, gold specks) and the pillow under the hood
                s.ellipsoid(g + '_quilt', 'p9_quilt', (0, 0.585, 0.1), (0.215, 0.05, 0.35), k=0.02)
                for i in range(-2, 3):
                    for j in range(-1, 7):
                        x, z = i * 0.085 + (0.0425 if j % 2 else 0), -0.12 + j * 0.075
                        if (x / 0.2) ** 2 + ((z - 0.1) / 0.34) ** 2 < 0.85:
                            y = 0.585 + 0.05 * math.sqrt(max(0.0, 1 - (x / 0.215) ** 2 - ((z - 0.1) / 0.35) ** 2))
                            s.ellipsoid(g + '_quilt', 'p9_quilt', (x, y - 0.012, z), (0.05, 0.022, 0.045), k=0.03)
                            s.sphere(g + '_quilt', 'p9_gold', (x + 0.0425, y + 0.004, z + 0.0375), 0.007, op=PAINT, k=0.002)
                s.ellipsoid(g + '_pillow', 'p9_pillow', (0, 0.60, -0.31), (0.17, 0.05, 0.11), k=0.03)
                s.ellipsoid(g + '_pillow', 'p9_pillow', (0, 0.615, -0.37), (0.15, 0.05, 0.07), k=0.05)
            if hood:
                # the hood: cloth over three hoops, open toward the handle; a white stripe over its crown
                hc = (0, 0.655, HOOD_Z)
                s.ellipsoid(g + '_hood', 'p9_green', hc, (0.262, 0.27, 0.36))
                s.ellipsoid(g + '_hood', 'p9_cream', hc, (0.25, 0.258, 0.348), op=SUB)
                s.box(g + '_hood', 'p9_green_dark', (0, 0.3, -0.1), (0.5, 0.355, 0.6), rnd=0, op=SUB)
                s.box(g + '_hood', 'p9_green_dark', (0, 0.9, HOOD_Z + 0.5), (0.5, 0.6, 0.5), rnd=0, op=SUB)
                for sgn in (-1, 1):
                    s.box(g + '_hood', 'p9_white', (sgn * 0.035, 0.9, -0.3), (0.016, 0.4, 0.4), rnd=0, op=PAINT, k=0.002)
                s.ellipsoid(g + '_lining', 'p9_lining', hc, (0.2505, 0.2585, 0.3485))
                s.ellipsoid(g + '_lining', 'p9_lining', hc, (0.246, 0.254, 0.344), op=SUB)
                s.box(g + '_lining', 'p9_lining', (0, 0.3, -0.1), (0.5, 0.355, 0.6), rnd=0, op=SUB)
                s.box(g + '_lining', 'p9_lining', (0, 0.9, HOOD_Z + 0.5), (0.5, 0.6, 0.5), rnd=0, op=SUB)
                for j in range(1, 6):                    # the lining's seams, from the hinge over the crown
                    a = math.radians(j * 30)
                    s.box(g + '_lining', 'p9_lining_dark', (0.6 * math.cos(a), 0.655 + 0.6 * math.sin(a), -0.3), (0.6, 0.0012, 0.4), rot=Rz(j * 30), rnd=0, op=PAINT, k=0.0005)
                for z, rr, rt in ((HOOD_Z + 0.004, 0.258, 0.02), (HOOD_Z - 0.15, 0.236, 0.008), (HOOD_Z - 0.27, 0.18, 0.008)):          # the hoops, seen from inside
                    s.torus(g + '_hoops', 'p9_hoop', (0, 0.655, z), rr, rt)
                s.box(g + '_hoops', 'p9_hoop', (0, 0.3, -0.2), (0.5, 0.35, 0.3), rnd=0, op=SUB)
                for sgn in (-1, 1):
                    s.sphere(g + '_hinge', 'p9_chrome', (sgn * 0.262, 0.662, HOOD_Z), 0.024)
            # the little steering wheel on its column, up from the floor between the baby's knees
            wc = vec(*WHEEL_C)
            tilt = Rx(-52)
            s.capsule(g + '_column', 'p9_chrome', (0, 0.62, 0.30), tuple(wc + (tilt @ np.array([0, 0, -0.012, 0]))[:3]), 0.011)
            with s.push(T(*wc) @ tilt @ Rz(steer)):
                s.torus(g + '_swheel', 'p9_wheel', (0, 0, 0), WHEEL_R, 0.0115, rot=Rx(90))
                for a in (90, 210, 330):
                    r = math.radians(a)
                    s.capsule(g + '_spokes', 'p9_chrome', (0, 0, 0), (WHEEL_R * math.cos(r), WHEEL_R * math.sin(r), 0), 0.006)
                s.ellipsoid(g + '_spokes', 'p9_red', (0, 0, 0.004), (0.02, 0.02, 0.01))
            # the handle: two chromed tubes swept up from the tub's end to a leather-bound bar
            hb = vec(*HANDLE)
            for sgn in (-1, 1):
                pts = [(sgn * 0.17, 0.60, 0.40), (sgn * 0.2, 0.70, 0.52), (sgn * 0.21, 0.86, 0.61), (sgn * 0.2, hb[1], hb[2])]
                for a, b in zip(pts, pts[1:]):
                    s.capsule(g + '_handle', 'p9_chrome', a, b, 0.013, k=0.01)
            s.capsule(g + '_handle', 'p9_chrome', (-0.2, hb[1], hb[2]), (0.2, hb[1], hb[2]), 0.013, k=0.01)
            s.capsule(g + '_grip', 'p9_leather', (-0.14, hb[1], hb[2]), (0.14, hb[1], hb[2]), 0.02)
        # the chassis: two leaf springs, the axles, the engine with its fins and its two pipes, the step between them
        for sgn in (-1, 1):
            pts = [(sgn * 0.2, 0.27, AXLES[0] - 0.05), (sgn * 0.2, 0.33, -0.12), (sgn * 0.2, 0.36, 0.01), (sgn * 0.2, 0.33, 0.14), (sgn * 0.2, 0.27, AXLES[1] + 0.05)]
            for a, b in zip(pts, pts[1:]):
                s.capsule(g + '_springs', 'p9_steel', a, b, 0.012, k=0.008)
            s.capsule(g + '_springs', 'p9_steel', (sgn * 0.2, 0.36, 0.01), (sgn * 0.2, 0.42, 0.01), 0.014)
            for z in AXLES:
                s.capsule(g + '_springs', 'p9_steel', (sgn * 0.2, 0.27, z + (0.05 if z > 0 else -0.05)), (sgn * 0.2, TYRE_R, z), 0.012, k=0.008)
        for z in AXLES:
            s.capsule(g + '_axles', 'p9_steel', (-TRACK, TYRE_R, z), (TRACK, TYRE_R, z), 0.014)
        with s.push(T(0, 0.29, 0.03) @ T(0, 0.003 * shake * math.sin(roll * 2.3), 0)):
            s.box(g + '_engine', 'p9_steel', (0, 0, 0), (0.085, 0.06, 0.1), rnd=0.02)
            for j in range(6):
                s.cyl(g + '_fins', 'p9_chrome', (0.0, 0.05, -0.07 + j * 0.028), (0.0, 0.05, -0.062 + j * 0.028), 0.075, rnd=0.003)
            s.box(g + '_fins', 'p9_steel', (0, -0.2 + 0.05, 0), (0.2, 0.2, 0.2), rnd=0, op=SUB)
            s.cyl(g + '_fly', 'p9_red', (0.09, 0.0, 0.0), (0.105, 0.0, 0.0), 0.05, rnd=0.005)
            for sgn in (-1, 1):
                pts = [(sgn * 0.06, -0.01, 0.1), (sgn * 0.1, -0.03, 0.26), (sgn * 0.12, -0.03, 0.44), (sgn * 0.125, 0.03, 0.56)]
                for a, b in zip(pts, pts[1:]):
                    s.capsule(g + '_pipes', 'p9_chrome', a, b, 0.017, k=0.012)
                s.ccone(g + '_pipes', 'p9_chrome', pts[-1], (sgn * 0.128, 0.075, 0.635), 0.019, 0.03)
                s.cyl(g + '_pipes', 'p9_black', (sgn * 0.128, 0.07, 0.628), (sgn * 0.128, 0.078, 0.642), 0.022, op=SUB)
        # (the step hangs from the body: it sinks with it under a man's weight)
        st = [(sp @ np.array([sgn * 0.2, STEP[1], STEP[2], 1.0]))[:3] for sgn in (-1, 1)]
        s.capsule(g + '_step', 'p9_steel', st[0], st[1], 0.016)
        for q, sgn in zip(st, (-1, 1)):
            s.capsule(g + '_step', 'p9_steel', q, (sgn * 0.2, 0.27, AXLES[1] + 0.05), 0.012)
        k = 0
        for z in AXLES:
            for sgn in (-1, 1):
                wheel(s, '%s_w%d' % (g, k), (sgn * TRACK, TYRE_R, z), sgn, turn=roll)
                k += 1
        s.kmul = 1.0


def P(q):
    """A place given in the pram's own measures, in its frame (metres)."""
    return vec(q[0] * K, q[1] * K, q[2] * K)


def mitten(s, name, at, fw, up, size=1.0):
    """A knitted mitten, its wrist at a place, pointing fw, the thumb toward up."""
    fw = unit(fw); up = unit(up)
    r = 0.03 * size
    s.ellipsoid(name, 'p9_mitt', tuple(np.asarray(at) + fw * r * 1.15), (r * 0.92, r * 0.8, r * 1.25), rot=align_y((0, 0, 0), np.cross(fw, up)) @ np.eye(4), k=0.01)
    s.sphere(name, 'p9_mitt', tuple(np.asarray(at) + fw * r * 0.9 + up * r * 0.85), r * 0.42, k=0.012)
    s.torus(name + '_cuff', 'p9_mitt_white', tuple(np.asarray(at) + fw * r * 0.1), r * 0.72, r * 0.3, rot=align_y((0, 0, 0), fw), k=0.004)


def baby_arms(s, wheel_m, on=1.0, steer=0.0, eye=None, wave=None, name='baby'):
    """The two arms seen from the baby's own eyes: short sleeves of a green suit with a white stripe, mittens. wheel_m: the steering
    wheel's frame (pram's, metres); on: 0 down out of sight .. 1 on the wheel at ten to two; wave: (side, place) one mitten elsewhere."""
    out = {}
    for side in (-1, 1):
        a = math.radians(90 + side * 62 + steer)
        grip = (wheel_m @ np.array([WHEEL_R * K * math.cos(a), WHEEL_R * K * math.sin(a), 0.004, 1.0]))[:3]
        sh = eye + vec(side * -0.105, -0.15, 0.2)             # (its elbow, in truth: the upper arm is never in the picture)           # (looking toward +z, the baby's right is -x)
        rest = sh + vec(side * -0.02, -0.03, 0.1)
        tgt = rest + (grip - rest) * on
        if wave is not None and wave[0] == side:
            tgt = np.asarray(wave[1], float)
        el = (sh + tgt) / 2 + vec(side * -0.02, -0.02, -0.005)
        fw = unit(tgt - el)
        wrist = tgt - fw * 0.024
        s.rcone(name + '_arm%d' % side, 'p9_mitt', sh, el, 0.027, 0.023, k=0.02)
        s.rcone(name + '_arm%d' % side, 'p9_mitt', el, wrist, 0.023, 0.019, k=0.02)
        ax = align_y(el, wrist)
        with s.push(ax):
            s.box(name + '_arm%d' % side, 'p9_mitt_white', (0, 0.1, 0), (0.0045, 0.3, 0.06), rot=Ry(side * 35.0), rnd=0, op=PAINT, k=0.001)
        mitten(s, name + '_mitt%d' % side, wrist, fw, vec(-side * 0.5, 0.6, -0.4), size=0.74)
        out[side] = tgt
    return out


def rattle(s, at, up, name='rattle', size=1.0):
    """The rattle: a little golden cup with two handles on a stick, a red bow under it."""
    up = unit(up)
    with s.push(align_y(at, np.asarray(at) + up) @ Sc(size)):
        s.kmul = size
        s.capsule(name + '_stick', 'p9_white', (0, -0.05, 0), (0, 0.035, 0), 0.007)
        s.ellipsoid(name, 'p9_cup', (0, 0.04, 0), (0.02, 0.008, 0.02), k=0.004)
        s.rcone(name, 'p9_cup', (0, 0.045, 0), (0, 0.06, 0), 0.006, 0.01, k=0.006)
        s.ellipsoid(name, 'p9_cup', (0, 0.095, 0), (0.034, 0.04, 0.034), k=0.008)
        s.box(name, 'p9_black', (0, 0.105 + 0.1, 0), (0.1, 0.1, 0.1), rnd=0, op=SUB)
        s.ellipsoid(name, 'p9_black', (0, 0.105, 0), (0.028, 0.03, 0.028), op=SUB)
        for sgn in (-1, 1):
            s.torus(name + '_ears', 'p9_cup', (sgn * 0.04, 0.085, 0), 0.016, 0.0045, rot=Rx(90))
        s.sphere(name + '_bow', 'p9_red', (0, 0.03, 0.008), 0.008)
        for sgn in (-1, 1):
            s.ellipsoid(name + '_bow', 'p9_red', (sgn * 0.014, 0.031, 0.008), (0.012, 0.008, 0.005), k=0.003)
        s.kmul = 1.0


def puff(s, name, at, r, age):
    """One puff of the exhaust: a few soft grey balls, thinner as it ages (0..1)."""
    rng = np.random.RandomState(zlib.crc32(name.encode()) % 9999)
    for j in range(5):
        o = rng.uniform(-1, 1, 3) * r * 0.55
        s.sphere(name, 'p9_smoke', tuple(np.asarray(at) + o), r * (0.55 + 0.25 * rng.uniform()) * (1 - 0.5 * age), k=r * 0.5)


def zoe_torso(s, p, dress, sy):
    """Zoe's body from the shoulders' line (y = sy) down to her hips, the baby born: models3._zoe_torso's red one-piece suit, its V
    and its green necklace, but with a waist -- the shared figure's is the expecting one, round whatever its belly is set to. In
    its place while film9 draws her (film9.zoe); standing and leaning are the same solids in her chest's frame."""
    bd = 'zo_body'
    cloth = 'zo_suit'
    s.rcone(bd, cloth, (0, sy - 0.34, 0.0), (0, sy - 0.215, 0.004), 0.112, 0.077, k=0.05)                  # hips up to the waist
    s.rcone(bd, cloth, (0, sy - 0.215, 0.004), (0, sy - 0.06, 0.0), 0.077, 0.09, k=0.05)                   # the waist up to the ribs
    s.capsule(bd, cloth, (-0.085, sy - 0.012, 0), (0.085, sy - 0.012, 0), 0.05, k=0.06)                    # slim shoulders
    for side in (-1, 1):
        s.sphere(bd, cloth, (side * 0.048, sy - 0.1, 0.058), 0.054, k=0.04)
    s.ellipsoid(bd, cloth, (0, sy - 0.31, 0.012), (0.118, 0.07, 0.092), k=0.05)                            # her hips, flat in front
    s.box(bd, 'zoe_skin', (0, sy + 0.035, 0.1), (0.05, 0.05, 0.09), rot=Rz(45), rnd=0, op=PAINT, k=0.003)  # the V of the neck
    s.torus('zo_necklace', 'zo_green', (0, sy + 0.022, 0.006), 0.05, 0.0065, rot=Rx(-24))
    s.ellipsoid('zo_necklace', 'zo_green', (0, sy - 0.03, 0.072), (0.013, 0.015, 0.007), rot=Rx(-20))


# ---------------------------------------------------------------- legs that run
# The shared bodies' legs stand: a foot is level, wherever it is. These take each ankle's place and the way its foot points (heel up
# or down), so that a foot can land, roll over its toe and fold up behind. A leg's measures: the hips' half width, thigh and shin, the
# ankle over the ground on a level foot, and the two balls its sole rolls on (along the foot from the ankle, radius).
TW_LEG = dict(hip_w=0.078, l1=0.25, l2=0.245, ankle_h=0.075, heel=(-0.02, 0.02), toe=(0.125, 0.02))
ZO_LEG = dict(hip_w=0.07, l1=0.218, l2=0.212, ankle_h=0.085, heel=(-0.01, 0.043), toe=(0.1, 0.04))


def foot_axes(way, pitch):
    """A foot's own axes (forward, up) from the way it points on the ground (a unit (x, 0, z)) and its pitch (degrees: + heel up)."""
    a = math.radians(pitch)
    way = np.asarray(way, float)
    f = way * math.cos(a) - vec(0, 1, 0) * math.sin(a)
    u = way * math.sin(a) + vec(0, 1, 0) * math.cos(a)
    return f, u


def planted_ankle(leg, heel_at, way, pitch):
    """The ankle of a foot that stands on the ground: heel_at is the place under its heel's ball when the foot is level. Heel up
    (pitch > 0) it rolls on the toe's ball, toe up on the heel's: no slip in either."""
    f, u = foot_axes(way, pitch)
    a = math.radians(pitch)
    up = vec(0, 1, 0)
    heel_at = np.asarray(heel_at, float)
    if pitch >= 0:
        z, r = leg['toe']
        c = heel_at + np.asarray(way, float) * (leg['toe'][0] - leg['heel'][0] + r * a) + up * r
    else:
        z, r = leg['heel']
        c = heel_at + np.asarray(way, float) * (r * a) + up * r
    return c - f * z + u * (leg['ankle_h'] - r)


def sole_low(leg, ankle, f, u):
    """The lowest point of a foot's sole (world) and which ball it is on."""
    best = None
    for key in ('heel', 'toe'):
        z, r = leg[key]
        c = np.asarray(ankle, float) + f * z - u * (leg['ankle_h'] - r)
        p = c - vec(0, r, 0)
        if best is None or p[1] < best[0][1]:
            best = (p, key, c)
    return best


def knee_of(leg, hip, ankle, pole):
    """The knee of a leg from hip to ankle, bent toward pole; the ankle where the leg can reach; how far short it fell."""
    hip = np.asarray(hip, float); ankle = np.asarray(ankle, float)
    d = ankle - hip; L = float(np.linalg.norm(d))
    l1, l2 = leg['l1'], leg['l2']
    L2 = min(L, (l1 + l2) * 0.998)
    dn = d / max(L, 1e-9)
    a = (l1 * l1 - l2 * l2 + L2 * L2) / (2 * L2)
    h = math.sqrt(max(0.0, l1 * l1 - a * a))
    pl = np.asarray(pole, float); pl = unit(pl - dn * np.dot(pl, dn))
    return hip + dn * a + pl * h, hip + dn * L2, L - L2


def legs(s, leg, who, feet, hip_drop=0.0, joints=None):
    """Two legs in the current frame (the hips' middle at its origin, facing +z) down to feet given in the world: feet = {'l': (ankle,
    the foot's forward, its up), 'r': ...}. who: 'tw' (jeans, his shoes) or 'zo' (the red suit, her boots). hip_drop: the 'r' hip
    this much lower than the 'l' (metres). joints gets hip, knee, ankle, the foot's axes and how far a leg fell short (world)."""
    inv = np.linalg.inv(s.M)
    out = {}
    for side, key in ((-1, 'l'), (1, 'r')):
        ank_w, f_w, u_w = (np.asarray(v, float) for v in feet[key])
        ankle = (inv @ np.append(ank_w, 1.0))[:3]
        f = unit((inv @ np.append(f_w, 0.0))[:3]); u = unit((inv @ np.append(u_w, 0.0))[:3])
        hip = vec(side * leg['hip_w'], -side * hip_drop * 0.5, 0.0)
        knee, ankle, short = knee_of(leg, hip, ankle, (side * 0.12, 0.0, 1.0))
        hz, hr = leg['heel']; tz, tr = leg['toe']
        hc = ankle + f * hz - u * (leg['ankle_h'] - hr)
        tc = ankle + f * tz - u * (leg['ankle_h'] - tr)
        if who == 'tw':
            lg = 'tw_legs'; b = 'tw_shoe_' + key
            thigh, shin = 0.074, 0.057
            cuff = ankle + (knee - ankle) * 0.12
            s.rcone(lg, 'jeans', hip, knee, thigh, thigh * 0.81, k=0.03)
            s.rcone(lg, 'jeans', knee, cuff, shin, shin * 0.83, k=0.03)
            s.torus(lg, 'jeans_dark', tuple(cuff + unit(knee - cuff) * 0.012), shin * 0.83 - 0.003, 0.008, rot=align_y((0, 0, 0), knee - cuff), k=0.006)
            s.rcone(b, 'shoe', cuff, ankle, shin * 0.72, shin * 0.82, k=0.02)
            s.rcone(b, 'shoe', ankle - u * 0.012 - f * 0.02, ankle + f * 0.128 - u * 0.031, 0.05, 0.044, k=0.025)
            s.rcone(b, 'sole', hc, tc, hr, tr, k=0.006)
        else:
            lg = 'zo_leg_' + key
            s.rcone(lg, 'zo_suit', hip, knee, 0.07, 0.054, k=0.03)
            s.rcone(lg, 'zo_suit', knee, ankle, 0.054, 0.044, k=0.03)
            s.rcone('zo_boot_' + key, 'zo_boot', hc, tc, hr, tr, k=0.02)
            s.sphere('zo_boot_' + key, 'zo_boot', ankle - u * 0.012, 0.046, k=0.03)
        out[key] = dict(hip=s.world(hip), knee=s.world(knee), ankle=s.world(ankle), f=f_w, u=u_w, short=short)
    if joints is not None:
        joints.update(out)
    return out
