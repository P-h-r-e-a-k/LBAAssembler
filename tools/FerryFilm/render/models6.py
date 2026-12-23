"""Models of the opening film (tools/OpeningFilm/film6.py): Twinsen's buggy as a rounded solid (after the game's body, BODY.HQR 14),
with the headlamps the title needs; what the glide passes (the medallion on its peg, Zoe's spanners, the cup, the driving gloves);
the far workshop's black car, the gloved hand and the glasses. Film units: the game's / 1000."""
import math
import struct
import numpy as np
from scenelib import *
import models as M
import models2 as M2


def materials(s):
    m = s.mat
    m('buggy', srgb(226, 178, 44), 0.55, 50)
    m('buggy_red', srgb(190, 34, 30), 0.5, 50)
    m('seat', srgb(22, 80, 54), 0.2, 16)
    m('seat_dark', srgb(18, 66, 44), 0.15, 12)
    m('tyre', srgb(26, 26, 28), 0.25, 14)
    m('hub', srgb(150, 152, 160), 0.8, 60)
    m('chrome', srgb(190, 194, 204), 1.0, 90, refl=0.3)
    m('lens_off', srgb(120, 116, 96), 0.9, 90, refl=0.3)
    m('lamp_shell', srgb(88, 92, 102), 0.9, 80, refl=0.2)
    m('lens_on', (9.0, 8.2, 6.0), 0, 1, flags=GLOW)
    m('lens_warm', (0.9, 0.42, 0.1), 0, 1, flags=GLOW)
    m('steel', srgb(150, 156, 166), 0.9, 70, refl=0.12)
    m('steel_dark', srgb(70, 74, 82), 0.7, 50)
    m('enamel', srgb(232, 232, 224), 0.8, 80, refl=0.08)
    m('enamel_blue', srgb(40, 70, 150), 0.8, 80)
    m('tea', srgb(84, 44, 20), 0.6, 60)
    m('glove', srgb(44, 150, 84), 0.3, 24)
    m('glove_white', srgb(232, 232, 222), 0.3, 24)
    m('glove_dark', srgb(40, 34, 30), 0.25, 20)
    m('oil', srgb(14, 12, 12), 0.9, 90, refl=0.2)
    m('rag', srgb(170, 60, 50), 0.05, 8)
    m('straw', srgb(214, 180, 104), 0.1, 10)
    m('peg', srgb(120, 78, 44), 0.2, 20)
    m('web', srgb(150, 150, 150), 0.0, 4)
    m('board', srgb(112, 80, 50), 0.1, 12)
    m('oilcan', srgb(160, 44, 36), 0.7, 60)
    m('black_car', srgb(7, 7, 9), 1.0, 110, refl=0.1)
    m('black_matt', srgb(10, 10, 11), 0.2, 14)
    m('black_glove', srgb(13, 12, 13), 0.75, 50)
    m('coat', srgb(44, 40, 54), 0.04, 8)
    m('sleeve_in', srgb(6, 5, 8), 0.0, 4)        # (his robe: plain, grey-mauve)
    m('sheet', srgb(96, 92, 84), 0.05, 8)
    m('lens_glass', srgb(10, 14, 18), 1.0, 160, refl=0.2)
    m('glint6', (7.0, 7.4, 8.0), 0, 1, flags=GLOW)
    m('bucket6', srgb(132, 146, 160), 0.8, 60, refl=0.12)
    m('water', srgb(40, 60, 76), 1.0, 120, refl=0.5)


# ---------------------------------------------------------------- Twinsen's buggy
WHEELS = ((-0.52, 0.17, 0.44), (0.52, 0.17, 0.44), (-0.54, 0.19, -0.33), (0.54, 0.19, -0.33))
LAMPS = ((-0.2, 0.40, 0.50), (0.2, 0.40, 0.50))


def buggy(s, lamps=0.0, name='buggy', seat=True):
    """The buggy in the current frame: its nose at +z, its wheels on y = 0. lamps: 0 off, up to 1 the headlamps' glass alight
    (below 0.2 a filament's orange). Returns the two lamps' places and the way they shine (world)."""
    g = name
    s.ellipsoid(g, 'buggy', (0, 0.27, 0.04), (0.35, 0.15, 0.60), k=0.03)
    s.ellipsoid(g, 'buggy', (0, 0.30, -0.28), (0.36, 0.17, 0.30), k=0.06)
    s.rcone(g, 'buggy', (0, 0.24, 0.30), (0, 0.19, 0.60), 0.17, 0.10, k=0.08)
    s.ellipsoid(g, 'buggy', (0, 0.44, -0.10), (0.25, 0.16, 0.31), op=SUB, k=0.03)          # the cockpit
    s.box(g, 'buggy_red', (0, 0.17, 0.0), (0.37, 0.012, 0.56), rnd=0.01, k=0.01, op=PAINT)   # a red line along its flanks
    with s.push(T(0, 0.405, -0.10) @ Rx(-4)):                                                # the cockpit's red rim
        m = np.eye(4); m[0, 0] = 0.84; m[2, 2] = 1.06
        with s.push(m):
            s.torus(g + '_rim', 'buggy_red', (0, 0, 0), 0.285, 0.024)
    # the roll hoop behind the seat
    with s.push(T(0, 0.38, -0.40) @ Rx(-12)):
        s.torus(g + '_hoop', 'buggy_red', (0, 0, 0), 0.21, 0.028, rot=Rx(90))
    if seat:
        s.rbox(g + '_seat', 'seat', (0, 0.30, -0.08), (0.185, 0.04, 0.17), R=0.07, rnd=0.03)
        s.rbox(g + '_seat', 'seat', (0, 0.44, -0.30), (0.185, 0.15, 0.045), R=0.02, rnd=0.04, rot=Rx(-14), k=0.03)
        for x in (-0.09, 0.0, 0.09):          # its seams
            s.capsule(g + '_seat', 'seat_dark', (x, 0.342, -0.20), (x, 0.342, 0.06), 0.004, op=PAINT, k=0.004)
    # the wheel: a column and a small black wheel on it
    s.capsule(g + '_col', 'steel_dark', (0, 0.33, 0.30), (0, 0.47, 0.13), 0.014)
    with s.push(T(0, 0.475, 0.125) @ Rx(-40)):
        s.torus(g + '_wheel', 'tyre', (0, 0, 0), 0.085, 0.014)
        s.capsule(g + '_wheel', 'steel_dark', (-0.08, 0, 0), (0.08, 0, 0), 0.008)
    for i, (x, y, z) in enumerate(WHEELS):
        sx = 1 if x > 0 else -1
        s.cyl(g + '_w%d' % i, 'tyre', (x - 0.1 * sx, y, z), (x + 0.1 * sx, y, z), y, rnd=0.05)
        s.cyl(g + '_h%d' % i, 'hub', (x + 0.06 * sx, y, z), (x + 0.108 * sx, y, z), y * 0.5, rnd=0.012)
        s.sphere(g + '_h%d' % i, 'buggy_red', (x + 0.108 * sx, y, z), 0.035)
        s.capsule(g + '_ax', 'steel_dark', (0.2 * sx, 0.2, z), (x - 0.1 * sx, y, z), 0.022)
    # the bumper bar
    s.capsule(g + '_bar', 'chrome', (-0.24, 0.15, 0.66), (0.24, 0.15, 0.66), 0.02)
    for sx in (-1, 1):
        s.capsule(g + '_bar', 'chrome', (0.24 * sx, 0.15, 0.66), (0.2 * sx, 0.18, 0.5), 0.02)
    out = []
    for i, (x, y, z) in enumerate(LAMPS):
        s.capsule(g + '_stalk', 'chrome', (x, 0.3, z - 0.04), (x, y - 0.05, z - 0.02), 0.014)
        d = unit(vec(0.16 * (1 if x > 0 else -1), 0.17, 1.0))
        a = vec(x, y, z) - d * 0.07; b = vec(x, y, z) + d * 0.055
        s.cyl(g + '_lamp%d' % i, 'lamp_shell', a, b, 0.066, rnd=0.02)
        s.sphere(g + '_lamp%d' % i, 'lamp_shell', a, 0.064, k=0.02)
        s.cyl(g + '_lamp%d' % i, 'lamp_shell', vec(x, y, z) - d * 0.045, b + d * 0.02, 0.054, rnd=0.0, op=SUB)
        lens = 'lens_off' if lamps <= 0 else ('lens_warm' if lamps < 0.2 else 'lens_on')
        s.cyl(g + '_lens%d' % i, lens, vec(x, y, z) - d * 0.05, vec(x, y, z) - d * 0.04, 0.052, rnd=0.002)
        out.append((s.world(vec(x, y, z) + d * 0.012), unit(s.world(vec(x, y, z) + d) - s.world(vec(x, y, z)))))
    return out


# ---------------------------------------------------------------- what the glide passes
def medallion(s, at, swing=0.0, name='medal'):
    """Twinsen's medallion on its red cord, hung from a peg at `at` (the wall behind it at -z of the current frame... the peg
    points along +z)."""
    x, y, z = at
    s.capsule(name + '_peg', 'peg', (x, y, z - 0.06), (x, y + 0.012, z + 0.07), 0.013)
    s.sphere(name + '_peg', 'peg', (x, y + 0.012, z + 0.07), 0.019, k=0.01)
    with s.push(T(x, y + 0.012, z + 0.045) @ Rz(swing)):
        for sx in (-1, 1):                 # the cord's two sides, down to the medallion's ring
            pts = [(0.0, 0.012, 0.0), (0.035 * sx, -0.06, 0.004), (0.03 * sx, -0.16, 0.006), (0.006 * sx, -0.245, 0.008)]
            for a, b in zip(pts, pts[1:]):
                s.capsule(name + '_cord', 'cord', a, b, 0.0045, k=0.003)
        with s.push(T(0, -0.30, 0.008)):
            s.torus(name + '_ring', 'gold', (0, 0.052, 0), 0.010, 0.0035, rot=Rx(90))
            s.cyl(name, 'gold', (0, 0, -0.006), (0, 0, 0.006), 0.05, rnd=0.004)
            s.torus(name, 'gold', (0, 0, 0.004), 0.043, 0.006, rot=Rx(90), k=0.004)
            s.sphere(name, 'gold_dark', (0, 0, 0.004), 0.017, k=0.004)
            for k in range(8):             # the sun's rays round its middle
                a = k * math.pi / 4
                s.capsule(name, 'gold', (0.022 * math.cos(a), 0.022 * math.sin(a), 0.006), (0.034 * math.cos(a), 0.034 * math.sin(a), 0.006), 0.0035, k=0.002)


def cobweb(s, a, b, c, name='web', strands=5):
    """A cobweb in the corner a (its middle), spun out to b and c."""
    a, b, c = (np.asarray(v, float) for v in (a, b, c))
    for i in range(strands):
        f = i / (strands - 1)
        e = b + (c - b) * f
        e = e + (a - e) * 0.08 * math.sin(f * math.pi)
        s.capsule(name, 'web', a, e, 0.0007)
    for r in (0.3, 0.52, 0.76):
        prev = None
        for i in range(strands):
            f = i / (strands - 1)
            e = a + ((b + (c - b) * f) - a) * (r - 0.05 * math.sin(f * math.pi))
            if prev is not None:
                s.capsule(name, 'web', prev, e, 0.0006)
            prev = e


def spanner(s, name, length, tilt=0.0):
    """A spanner hung by its ring end at the frame's origin, down along -y."""
    with s.push(Rz(tilt)):
        w = length * 0.075
        s.torus(name, 'steel', (0, -w * 1.3, 0), w * 1.25, w * 0.5, rot=Rx(90))
        s.box(name, 'steel', (0, -length * 0.5, 0), (w * 0.55, length * 0.36, w * 0.28), rnd=w * 0.2, k=w * 0.5)
        s.cyl(name, 'steel', (0, -length + w * 1.6, -w * 0.3), (0, -length + w * 1.6, w * 0.3), w * 1.9, rnd=w * 0.15, k=w * 0.5)
        s.box(name, 'steel', (0, -length + w * 0.6, 0), (w * 0.95, w * 1.2, w), rnd=0.0, op=SUB)      # its open jaw


def cup(s, at, name='cup', tea=True, turn=0.0):
    x, y, z = at
    with s.push(T(x, y, z) @ Ry(turn)):
        s.ccone(name, 'enamel', (0, 0, 0), (0, 0.085, 0), 0.036, 0.044, rnd=0.006)
        s.ccone(name, 'enamel', (0, 0.012, 0), (0, 0.1, 0), 0.030, 0.039, op=SUB)
        s.torus(name, 'enamel_blue', (0, 0.085, 0), 0.044, 0.005)
        s.torus(name + '_h', 'enamel', (0.05, 0.045, 0), 0.024, 0.0065, rot=Rx(90))
        if tea:
            s.cyl(name + '_tea', 'tea', (0, 0.06, 0), (0, 0.066, 0), 0.036, rnd=0.001)


def glove(s, name, side, palm, fw, pn, curl=0.25, spread=0.25, mat='glove', size=1.3):
    """A driving glove lying empty (the game's: the suit's green, white stripes on its back, a white cuff, dark at the strap):
    palm its middle, fw the way the fingers point, pn the way its palm faces."""
    palm = np.asarray(palm, float); fw = unit(fw); pn = unit(pn)
    M.hand(s, name, side, palm, fw, pn, curl=curl, spread=spread, mat=mat, size=size)
    k = size / 1.12
    s.rcone(name + '_cuff', 'glove_white', palm - fw * 0.05 * k, palm - fw * 0.125 * k, 0.031 * k, 0.043 * k, k=0.006)
    s.rcone(name, mat, palm - fw * 0.03 * k, palm - fw * 0.055 * k, 0.03 * k, 0.03 * k, k=0.01)
    th = unit(np.cross(fw, pn))
    back = -pn
    for j in (-1, 0, 1):                # the stripes over its knuckles
        c = palm + th * j * 0.024 * k + back * 0.021 * k
        s.capsule(name + '_stripe', 'glove_white', c - fw * 0.018 * k, c + fw * 0.03 * k, 0.0075 * k)
    s.capsule(name + '_strap', 'glove_dark', palm - fw * 0.036 * k - th * 0.04 * k + back * 0.02 * k, palm - fw * 0.036 * k + th * 0.04 * k + back * 0.02 * k, 0.008 * k)
    s.sphere(name + '_stud', 'chrome', palm - fw * 0.036 * k + back * 0.03 * k + th * 0.03 * k * side, 0.009 * k)
    return palm - fw * 0.036 * k + back * 0.03 * k + th * 0.03 * k * side


def gloves_on_seat(s, name='gloves'):
    """The pair left on the buggy's seat (the buggy's frame): one flat on the cushion, the other across its wrist, its fingers
    over the seat's edge. Returns the top one's stud (world), for the glint."""
    y = 0.342
    glove(s, name + 'a', 1, (0.065, y + 0.024, -0.10), (0.35, 0.0, 1.0), (0.0, -1.0, 0.0), curl=0.12, spread=0.55)
    stud = glove(s, name + 'b', -1, (-0.055, y + 0.05, -0.04), (-0.55, 0.02, 0.85), (0.08, -1.0, 0.1), curl=0.3, spread=0.35)
    return s.world(stud)


def straw_hat(s, at, name='hat6', tilt=0.0):
    """A sun hat hung on a peg at `at` (the peg along +z)."""
    x, y, z = at
    s.capsule(name + '_peg', 'peg', (x, y, z - 0.06), (x, y + 0.012, z + 0.09), 0.013)
    s.sphere(name + '_peg', 'peg', (x, y + 0.012, z + 0.09), 0.019, k=0.01)
    with s.push(T(x, y - 0.10, z + 0.075) @ Rz(tilt) @ Rx(82)):
        s.cyl(name, 'straw', (0, 0, 0), (0, 0.012, 0), 0.21, rnd=0.005)
        s.ellipsoid(name, 'straw', (0, 0.02, 0), (0.10, 0.075, 0.10), k=0.02)
        s.torus(name + '_band', 'cord', (0, 0.03, 0), 0.098, 0.011)


def oil_can(s, at, name='oilcan', turn=0.0):
    x, y, z = at
    with s.push(T(x, y, z) @ Ry(turn)):
        s.ccone(name, 'oilcan', (0, 0, 0), (0, 0.07, 0), 0.045, 0.04, rnd=0.008)
        s.ccone(name, 'oilcan', (0, 0.07, 0), (0, 0.10, 0), 0.04, 0.012, rnd=0.004, k=0.01)
        s.capsule(name + '_sp', 'steel', (0, 0.10, 0), (0.10, 0.165, 0), 0.006)
        s.torus(name + '_h', 'steel', (-0.05, 0.05, 0), 0.028, 0.006, rot=Rx(90))


def toolbox(s, at, name='toolbox', turn=0.0):
    x, y, z = at
    with s.push(T(x, y, z) @ Ry(turn)):
        s.box(name, 'buggy_red', (0, 0.07, 0), (0.17, 0.07, 0.085), rnd=0.012)
        s.box(name, 'steel_dark', (0, 0.142, 0), (0.172, 0.006, 0.087), rnd=0.004)
        s.torus(name + '_h', 'steel', (0, 0.155, 0), 0.05, 0.008, rot=Ry(90) @ Rx(90))


def creeper(s, name='creeper'):
    """Zoe's board on its little wheels (the current frame: its length along z, the ground at y = 0), a rag on it."""
    s.rbox(name, 'board', (0, 0.07, 0), (0.2, 0.014, 0.42), R=0.04, rnd=0.008)
    s.rbox(name, 'seat_dark', (0, 0.10, 0.31), (0.13, 0.022, 0.085), R=0.04, rnd=0.018)
    for x in (-0.16, 0.16):
        for z in (-0.34, 0.0, 0.34):
            s.cyl(name + '_w', 'tyre', (x - 0.012, 0.03, z), (x + 0.012, 0.03, z), 0.03, rnd=0.008)
    s.ellipsoid(name + '_rag', 'rag', (0.05, 0.095, -0.12), (0.10, 0.016, 0.07), rot=Ry(25))
    s.ellipsoid(name + '_rag', 'rag', (-0.02, 0.10, -0.16), (0.06, 0.02, 0.05), rot=Ry(-30), k=0.02)


def bucket(s, at, fill=0.5, name='bucket6', ripple=0.0):
    x, y, z = at
    with s.push(T(x, y, z)):
        s.ccone(name, 'bucket6', (0, 0, 0), (0, 0.26, 0), 0.105, 0.14, rnd=0.008)
        s.ccone(name, 'bucket6', (0, 0.015, 0), (0, 0.28, 0), 0.094, 0.13, op=SUB)
        s.torus(name, 'bucket6', (0, 0.26, 0), 0.14, 0.008)
        h = 0.03 + 0.21 * fill
        s.cyl(name + '_w', 'water', (0, h - 0.004, 0), (0, h, 0), 0.094 + 0.036 * (h / 0.26), rnd=0.001)
        if ripple > 0:
            s.torus(name + '_r', 'enamel', (0, h + 0.001, 0), 0.02 + 0.07 * ripple, 0.003 * (1 - ripple) + 0.0005)
        with s.push(Rz(62)):
            s.torus(name + '_h', 'steel_dark', (0, 0.26, 0), 0.142, 0.005, rot=Rx(90))


def flag_mesh(path, t, w=1.0, h=0.66, nx=20, ny=8, cols=6, rows=4, wave=1.0):
    """A chequered flag as a triangle file: its hoist along y at x = 0, flying toward +x, waving with the time t."""
    tris = []

    def P(i, j):
        u, v = i / nx, j / ny
        x = u * w
        z = wave * 0.07 * u * math.sin(u * 7.0 - t * 5.0 + v * 1.3) + wave * 0.03 * u * math.sin(u * 13.0 - t * 8.3)
        y = v * h - 0.10 * u * u * wave + 0.02 * u * math.sin(u * 5 - t * 4.0)
        return (x, y, z)
    for j in range(ny):
        for i in range(nx):
            m = (int(i * cols / nx) + int(j * rows / ny)) % 2
            a, b, c, d = P(i, j), P(i + 1, j), P(i + 1, j + 1), P(i, j + 1)
            tris.append((m, [a, b, c])); tris.append((m, [a, c, d]))
    write_tri(path, [(238, 238, 232), (22, 22, 26)], tris)


# ---------------------------------------------------------------- the far workshop
def black_car(s, name='bcar', sheet=0.0):
    """The black car (the story's: no number, nobody seen at its wheel), long and low: the current frame, its nose at +z, its
    wheels on y = 0. sheet: how much of its tail a dust sheet still covers."""
    g = name
    s.ellipsoid(g, 'black_car', (0, 0.36, 0.1), (0.50, 0.19, 1.25), k=0.05)
    s.ellipsoid(g, 'black_car', (0, 0.40, -0.55), (0.52, 0.24, 0.62), k=0.12)
    s.rcone(g, 'black_car', (0, 0.34, 0.8), (0, 0.30, 1.42), 0.22, 0.13, k=0.14)
    s.ellipsoid(g, 'black_car', (0, 0.62, -0.25), (0.30, 0.16, 0.36), op=SUB, k=0.04)
    for sx in (-1, 1):
        # the wings over the front wheels, the fins at its tail
        s.ellipsoid(g, 'black_car', (0.56 * sx, 0.40, 0.72), (0.17, 0.12, 0.36), k=0.08)
        s.ellipsoid(g, 'black_car', (0.58 * sx, 0.44, -0.78), (0.18, 0.15, 0.42), k=0.08)
        with s.push(T(0.44 * sx, 0.62, -1.02) @ Rz(-12 * sx) @ Rx(-24)):
            s.box(g, 'black_car', (0, 0.10, 0), (0.014, 0.17, 0.22), rnd=0.012, k=0.05)
        for z, r in ((0.72, 0.23), (-0.78, 0.26)):
            s.cyl(g + '_w', 'black_matt', (0.50 * sx, r, z), (0.70 * sx, r, z), r, rnd=0.06)
            s.cyl(g + '_hub', 'chrome', (0.69 * sx, r, z), (0.712 * sx, r, z), r * 0.42, rnd=0.008)
        s.sphere(g + '_lamp', 'lens_glass', (0.26 * sx, 0.40, 1.30), 0.075)
        s.torus(g + '_lamp', 'chrome', (0.26 * sx, 0.40, 1.32), 0.07, 0.012, rot=Rx(90))
    # a low screen, a chrome line along its flank and round its nose
    with s.push(T(0, 0.60, 0.16) @ Rx(-38)):
        s.rbox(g + '_scr', 'lens_glass', (0, 0.07, 0), (0.27, 0.085, 0.008), R=0.004, rnd=0.004)
    for sx in (-1, 1):
        s.capsule(g + '_trim', 'chrome', (0.505 * sx, 0.36, -0.4), (0.44 * sx, 0.35, 0.55), 0.008)
    for i in range(5):                       # the grille's bars
        y = 0.24 + i * 0.03
        s.capsule(g + '_grille', 'chrome', (-0.10, y, 1.385 + 0.012 * (2 - abs(i - 2))), (0.10, y, 1.385 + 0.012 * (2 - abs(i - 2))), 0.006)


def _axis_rot(d):
    """A rotation that takes y to d."""
    d = unit(d); a = unit(np.cross(d, (1.0, 0.0, 0.0) if abs(d[0]) < 0.9 else (0.0, 0.0, 1.0))); b = np.cross(a, d)
    m = np.eye(4); m[:3, 0] = a; m[:3, 1] = d; m[:3, 2] = b
    return m


def gloved_hand(s, palm, fw, pn, curl=0.2, spread=0.35, name='bhand', sleeve_from=None, point=0.0, tap=0.0, elbow=None):
    """A black leather glove on a big hand, a coat's cuff behind it."""
    palm = np.asarray(palm, float); fw = unit(fw); pn = unit(pn)
    M.hand(s, name, 1, palm, fw, pn, curl=curl, spread=spread, mat='black_glove', size=1.5)
    wrist = palm - fw * 0.085
    s.capsule(name, 'black_glove', wrist, palm - fw * 0.03, 0.036, k=0.02)
    s.rcone(name + '_cuff', 'black_glove', wrist + fw * 0.01, wrist - fw * 0.07, 0.04, 0.052, k=0.01)
    if sleeve_from is not None:
        # his robe's sleeve: wide and straight, open at its end, the glove coming out of the dark inside it; three folds
        sh = np.asarray(sleeve_from, float)
        a = unit(sh - wrist); end = wrist + a * 0.035; L = float(np.linalg.norm(sh - end))
        g = name + '_sleeve'
        r0, r1 = 0.112, 0.16
        s.ccone(g, 'coat', end, sh, r0, r1, rnd=0.02, k=0.03)
        rot = _axis_rot(a)
        s.torus(g, 'coat', end + a * 0.012, r0 - 0.004, 0.013, rot=rot, k=0.02)                 # the hem
        # three folds down its length, as cloth hanging from an arm has them: shallow ridges, no rings round it
        px, pz = rot[:3, 0], rot[:3, 2]
        for an, fat in ((35, 0.016), (150, 0.02), (265, 0.014)):
            d = px * math.cos(math.radians(an)) + pz * math.sin(math.radians(an))
            s.rcone(g, 'coat', end + a * (0.06 * L) + d * (r0 - 0.008), end + a * (0.97 * L) + d * (r1 - 0.006), fat * 0.7, fat * 1.5, k=0.05)
        s.ccone(g, 'sleeve_in', end - a * 0.03, end + a * 0.2, 0.098, 0.085, op=SUB, k=0.004)
        s.capsule(name, 'black_glove', wrist, wrist + a * 0.2, 0.04, k=0.02)                   # his wrist, into the sleeve


def glasses(s, at, fw, up=(0, 1, 0), glint=0.0, name='glasses', r=0.05, gap=0.118, dark=False, refl=None, refl_gain=1.0, thin=1.0):
    """Round glasses at `at` (their bridge), looking along fw: two dark lenses in thin frames; glint 0..1 the light they catch.
    dark: on somebody no light falls on -- the frames a faint ring, the lenses a shade off black, and in each (refl: where in
    the lens, -1 .. 1 across and up) a thin streak of the lamp they reflect, near the rim; glint then floods the lens for a moment."""
    at = np.asarray(at, float); fw = unit(fw)
    rt = unit(np.cross(up, fw)); upv = np.cross(fw, rt)
    rot = np.eye(4); rot[:3, 0] = rt; rot[:3, 1] = fw; rot[:3, 2] = upv      # the lens's axis (y of its frame) along fw
    rim = 'chrome'
    if dark:
        rim = s.mat('rim_' + name, (0.075, 0.08, 0.09), 0, 1, flags=GLOW)       # (pale, silvery: what little of them shows)
        s.mat('lens_' + name, (0.004, 0.006, 0.011), 0, 1, flags=GLOW)
    for sx in (-1, 1):
        c = at + rt * gap * 0.5 * sx
        with s.push(T(*c) @ rot):
            s.torus(name, rim, (0, 0, 0), r, (0.0035 if dark else 0.005) * thin)
            if glint > 0.02:
                # (the lens alight: its own material, its brightness this frame's)
                mid = s.mat('glint_%s_%d' % (name, int(glint * 1000)), tuple(vec(3.0, 3.4, 4.0) * glint * glint + vec(0.004, 0.005, 0.007)), 0, 1, flags=GLOW)
                s.cyl(name + '_l%d' % sx, mid, (0, -0.002, 0), (0, 0.002, 0), r - 0.003, rnd=0.001)
                if not dark:
                    s.sphere(name + '_d%d' % sx, 'glint6', (-0.3 * r, 0.004, 0.35 * r), r * 0.28 * min(1.0, glint * 3))
            else:
                s.cyl(name + '_l%d' % sx, ('lens_' + name) if dark else 'lens_glass', (0, -0.002, 0), (0, 0.002, 0), r - 0.003, rnd=0.001)
            if dark and refl is not None and refl_gain > 0 and glint < 0.5:
                # the lamp in the lens: its shade's bright mouth, small, a little further out in the outer lens
                lm = s.mat('refl_%s_%d' % (name, int(refl_gain * 1000)), tuple(vec(2.6, 2.1, 1.2) * refl_gain), 0, 1, flags=GLOW)
                rx, ry = refl[0] + 0.12 * sx, refl[1]
                d = math.hypot(rx, ry)
                if d < 0.82:
                    s.ellipsoid(name + '_r%d' % sx, lm, (rx * r, 0.004, ry * r), (r * 0.42, 0.002, r * 0.075))
    s.capsule(name, rim, at - rt * (gap * 0.5 - r), at + rt * (gap * 0.5 - r), (0.003 if dark else 0.004) * thin)
    for sx in (-1, 1):
        s.capsule(name, rim, at + rt * (gap * 0.5 + r) * sx, at + rt * (gap * 0.5 + r + 0.01) * sx - fw * 0.12, 0.003 if dark else 0.004)
