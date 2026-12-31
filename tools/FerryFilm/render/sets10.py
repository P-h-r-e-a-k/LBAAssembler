"""The set of the lift's third film (film10.py: LIFTS, the "super up" ride to the cloud): what sets8 has not.

- The head frame without its axle, and the axle by itself: the cab goes on up through the frame and takes the winding drum with
  it, so the two must come apart (the head's file is sets8's, its axle's triangles taken out).
- The cab as it comes out of the cloud: the same cab, the same size, gilded -- the game's lift's top on the cloud (scene 406,
  Terrain/Heaven/HeavenProps.Things.cs BuildLift: a gold cab with a cage door, pearl panels to the waist, bars to a cornice, a
  dome and its finial, a brass plate with UP's and DOWN's lamps on the door post, a carpet). Its gate's two leaves are files of
  their own, so that they can swing.
- The top of the cloud: the gold paving from the lift to the gates, the pearly gates (two posts with a pearl on each, their
  leaves swung open), after HeavenDesign's plan. God, his throne, harp and table are NOT here: the film never shows them.

One unit is a metre of the films' Twinsen. The cloud's place: the cab's landing is the origin, its gate toward +z (the game's
east), +x the game's north (up the path); the cloud's top is y 0."""
import math
import os
import numpy as np
from scenelib import *
import sets8 as S8
from sets8 import Mesh, CAB_X, CAB_Z, CAB_H, GATE_H, COL_X, SHEAVE_Y, DRUM_Z

VERSION = 5

GILT, GILT_DEEP, GILT_PALE = (238, 180, 52), (200, 136, 34), (252, 220, 120)
PEARL, PEARL_SHADE = (240, 236, 244), (206, 204, 226)
CARPET, CARPET_EDGE = (156, 38, 46), (112, 24, 34)
BRASS = (176, 132, 52)

# the cloud's plan (metres): the path of gold up the middle, the gates across it, where the far light stands
PATH_Z, PATH_HALF = 4.65, 1.45            # the paving's middle line and half its width: 0.95 m of cloud between the cab's door and it
PATH_X0, PATH_X1 = -1.0, 12.6             # its foot (south) and its head
GATES_X, GATE_APART = 6.4, 2.05           # the gates across it; each post this far from its middle line
LIGHT = (14.8, 1.9, PATH_Z)               # the far golden light at the path's head
MID, RAD = (5.2, 4.5), (13.6, 9.8)       # the cloud's top: an oval's middle and its radii along x and z
DOME_H = 1.5                              # the gilded cab's dome and finial over its cornice


def head_split(src, head_out, axle_out):
    """sets8's head frame in two files: the axle the drum turns on (a tube across the shaft), and the rest."""
    mats, tris = read_tri(src)
    v = tris['v'][:, :, :3]
    ax = (np.abs(v[:, :, 1] - SHEAVE_Y).max(1) < 0.12) & (np.abs(v[:, :, 2] - DRUM_Z).max(1) < 0.12) & (np.abs(v[:, :, 0]).max(1) < COL_X + 0.01)
    write_tri_raw(head_out, mats, tris[~ax])
    a = tris[ax].copy()
    a['v'][:, :, 1] -= SHEAVE_Y; a['v'][:, :, 2] -= DRUM_Z          # (about its own middle, as the drum's file is)
    write_tri_raw(axle_out, mats, a)


def _post(me, x, z, h, r=0.07):
    """A gilt post: a turned foot, a shaft, a turned cap, a ball on it."""
    me.lathe(GILT, (x, 0.0, z), (x, h, z), [(0, r * 1.9), (0.05, r * 1.9), (0.09, r * 1.45), (0.14, r * 1.6), (0.2, r), (h - 0.22, r), (h - 0.17, r * 1.5),
                                           (h - 0.12, r * 1.25), (h - 0.06, r * 1.7), (h, r * 1.7), (h, 0)], 18)
    me.ball(GILT_PALE, (x, h + r * 1.2, z), r * 1.5, 8)


def gold_cab_mesh(path):
    """The gilded cab without its gate (its floor's top at y 0, its open side toward +z)."""
    me = Mesh()
    X, Z, H = CAB_X, CAB_Z, CAB_H
    # the plinth and the carpet on it (a border round the carpet's edge)
    me.bar(GILT, (0, -0.09, -Z - 0.1), (0, -0.09, Z + 0.1), 2 * X + 0.2, 0.16, rnd=0.2)
    me.bar(GILT_DEEP, (0, -0.2, -Z - 0.02), (0, -0.2, Z + 0.02), 2 * X + 0.04, 0.1, rnd=0.2)
    me.bar(CARPET_EDGE, (0, -0.016, -Z + 0.1), (0, -0.016, Z - 0.1), 2 * X - 0.2, 0.03, rnd=0.3)
    me.bar(CARPET, (0, -0.014, -Z + 0.2), (0, -0.014, Z - 0.2), 2 * X - 0.4, 0.03, rnd=0.3)
    posts = [(-X, -Z), (X, -Z), (X, Z), (-X, Z)]
    for x, z in posts:
        _post(me, x, z, H)
    # the back and the sides: a pearl panel to the waist (a raised field on it), a gilt rail, thin bars up to the cornice, a twist of
    # gilt between each pair half-way up
    for i in (0, 1, 3):
        (xa, za), (xb, zb) = posts[i], posts[(i + 1) % 4]
        a = vec(xa, 0, za); b = vec(xb, 0, zb); d = unit(b - a); L = float(np.linalg.norm(b - a)); nrm = unit(np.cross(d, (0, 1, 0)))
        me.bar(PEARL, a + d * 0.09 + vec(0, 0.52, 0), b - d * 0.09 + vec(0, 0.52, 0), 0.06, 0.96, rnd=0.3)
        n = max(2, round(L / 0.9))
        for k in range(n):
            p = a + d * (0.2 + (L - 0.4) * k / n); q = a + d * (0.2 + (L - 0.4) * (k + 1) / n)
            for sgn in (-1, 1):
                me.bar(PEARL_SHADE, p + d * 0.07 + vec(0, 0.52, 0) + nrm * sgn * 0.02, q - d * 0.07 + vec(0, 0.52, 0) + nrm * sgn * 0.02, 0.05, 0.7, rnd=0.35)
        me.tube(GILT, a + vec(0, 1.04, 0), b + vec(0, 1.04, 0), 0.04, 12)
        me.tube(GILT_DEEP, a + vec(0, 0.06, 0), b + vec(0, 0.06, 0), 0.035, 10)
        nb = max(3, round(L / 0.32))
        for k in range(1, nb):
            p = a + d * (L * k / nb)
            me.tube(GILT_DEEP, p + vec(0, 1.06, 0), p + vec(0, H - 0.04, 0), 0.016, 8, caps=False)
            me.ball(GILT_PALE, p + vec(0, 1.06 + (H - 1.1) * 0.5, 0), 0.03, 5)
    # the cornice: a deep moulding round the top, a pale lip over it
    for i in range(4):
        (xa, za), (xb, zb) = posts[i], posts[(i + 1) % 4]
        a = vec(xa, H + 0.1, za); b = vec(xb, H + 0.1, zb); d = unit(b - a)
        me.bar(GILT, a - d * 0.12, b + d * 0.12, 0.24, 0.2, rnd=0.3)
        me.bar(GILT_PALE, a - d * 0.16 + vec(0, 0.12, 0), b + d * 0.16 + vec(0, 0.12, 0), 0.3, 0.07, rnd=0.45)
    me.bar(GILT_DEEP, (0, H + 0.18, -Z), (0, H + 0.18, Z), 2 * X, 0.05, rnd=0.2)          # (the roof under the dome)
    # the dome and its finial: turned, then drawn out to the cab's plan (it is deeper than it is wide)
    k0 = len(me.tris)
    prof = [(0.0, 1.6), (0.1, 1.55), (0.3, 1.36), (0.5, 1.02), (0.64, 0.62), (0.72, 0.3), (0.78, 0.2), (0.86, 0.14), (0.96, 0.24), (1.04, 0.25), (1.12, 0.13),
            (1.2, 0.07), (1.36, 0.035), (DOME_H, 0.0)]
    me.lathe(GILT, (0, H + 0.2, 0), (0, H + 0.2 + 1, 0), prof, 40)
    for j in range(k0, len(me.tris)):
        me.tris[j][1][:, :, 2] *= Z / X * 0.97
        me.tris[j][1][:, :, 0] *= 0.97
    for j in range(12):                         # ribs up the dome
        a = j * math.pi / 6
        pts = [vec(r * 0.975 * math.cos(a), H + 0.2 + h, r * 0.975 * Z / X * math.sin(a)) for h, r in prof[:6]]
        for p, q in zip(pts, pts[1:]):
            me.tube(GILT_PALE, p, q, 0.022, 6, caps=False)
    # the plate on the right-hand door post: brass, UP's lamp green over DOWN's red
    c = vec(X + 0.02, 1.18, Z + 0.1)
    me.bar(BRASS, c + vec(0, -0.2, 0), c + vec(0, 0.2, 0), 0.22, 0.07, up=(0, 0, 1), rnd=0.25)
    me.ball((60, 200, 90), c + vec(0, 0.08, 0.035), 0.045, 6); me.ball((214, 50, 44), c + vec(0, -0.08, 0.035), 0.045, 6)
    # a small bell under the cornice over the door (it rings as the door opens)
    me.lathe(GILT_PALE, (0, H - 0.24, Z), (0, H - 0.04, Z), [(0, 0.1), (0.02, 0.105), (0.1, 0.07), (0.16, 0.035), (0.2, 0.02)], 14)
    me.ball(GILT_DEEP, (0, H - 0.27, Z), 0.025, 5)
    me.write(path)


def gate_leaf_mesh(path, side):
    """One leaf of the gilded cab's gate, in its own frame: its hinge the y axis, the leaf out along +x (side 1) or -x (side -1),
    its top rail GATE_H high: a frame, upright bars, a cross in it, a ball at its free end."""
    me = Mesh()
    L = CAB_X - 0.11
    x1 = side * L
    me.tube(GILT, (0, GATE_H, 0), (x1, GATE_H, 0), 0.04, 12)
    me.tube(GILT_DEEP, (0, 0.12, 0), (x1, 0.12, 0), 0.03, 10)
    me.tube(GILT, (x1, 0.12, 0), (x1, GATE_H, 0), 0.03, 10)
    me.tube(GILT, (side * 0.05, 0.1, 0), (side * 0.05, GATE_H, 0), 0.03, 10)
    me.ball(GILT_PALE, (x1, GATE_H, 0), 0.055, 6)
    for k in range(1, 7):
        x = side * (0.05 + (L - 0.05) * k / 7)
        me.tube(GILT_DEEP, (x, 0.12, 0), (x, GATE_H, 0), 0.013, 6, caps=False)
    for a, b in (((0.05, 0.14), (L, GATE_H - 0.02)), ((0.05, GATE_H - 0.02), (L, 0.14))):
        me.tube(GILT_PALE, (side * a[0], a[1], 0.012), (side * b[0], b[1], 0.012), 0.012, 6, caps=False)
    me.lathe(GILT_PALE, (side * (0.05 + L) / 2, (GATE_H + 0.12) / 2, -0.02), (side * (0.05 + L) / 2, (GATE_H + 0.12) / 2, 0.035), [(0, 0), (0, 0.07), (0.055, 0.05), (0.055, 0)], 14)
    me.write(path)


def paving_mesh(path):
    """The path of gold: square slabs, each a little domed, laid in two golds, a kerb down each side."""
    me = Mesh()
    n_z = 6
    w = 2 * PATH_HALF / n_z
    n_x = int(round((PATH_X1 - PATH_X0) / w))
    u = np.linspace(0, 1, 5)
    dome = (np.sin(np.pi * u)[:, None] * np.sin(np.pi * u)[None, :]) ** 0.3
    for i in range(n_x):
        for j in range(n_z):
            x0 = PATH_X0 + i * w + 0.012; x1 = PATH_X0 + (i + 1) * w - 0.012
            z0 = PATH_Z - PATH_HALF + j * w + 0.012; z1 = z0 + w - 0.024
            X, Z = np.meshgrid(x0 + (x1 - x0) * u, z0 + (z1 - z0) * u, indexing='ij')
            Y = 0.03 + 0.03 * dome
            me.grid(GILT if (i + j) % 2 else GILT_PALE, np.stack([X, Y, Z], 2)[:, ::-1])
    me.bar(GILT_DEEP, (PATH_X0, 0.0, PATH_Z), (PATH_X1, 0.0, PATH_Z), 2 * PATH_HALF, 0.07, rnd=0.1)      # (the bed the slabs lie on)
    for sz in (-1, 1):
        me.bar(GILT, (PATH_X0 - 0.05, 0.03, PATH_Z + sz * (PATH_HALF + 0.05)), (PATH_X1 + 0.05, 0.03, PATH_Z + sz * (PATH_HALF + 0.05)), 0.12, 0.12, rnd=0.4)
    me.write(path)


def gates_mesh(path):
    """The pearly gates across the path: a pearl post each side with a great pearl on it, and a leaf of gilt bars under an arched
    top rail swung open away up the path."""
    me = Mesh()
    for sz in (-1, 1):
        z = PATH_Z + sz * GATE_APART
        x = GATES_X
        me.lathe(PEARL, (x, -0.3, z), (x, 2.35, z), [(0, 0.3), (0.3, 0.3), (0.42, 0.33), (0.5, 0.26), (0.58, 0.2), (2.3, 0.18), (2.38, 0.25), (2.5, 0.27), (2.58, 0.2), (2.65, 0.0)], 20)
        me.ball(PEARL, (x, 2.62, z), 0.3, 10)
        me.ring(GILT, (x, 2.3, z), (0, 1, 0), 0.23, 0.035, 20, 6)
        # the leaf: hinged on the post, open to the north (up the path), a little short of square
        L = 1.75
        d = unit(vec(1.0, 0, -sz * 0.22))
        a = vec(x, 0, z) + d * 0.22
        top = lambda f: 1.55 + 0.5 * math.sin(math.pi * 0.5 * f)        # (the top rail rises to the leaf's free end)
        n = 9
        for k in range(n + 1):
            f = k / n
            me.tube(GILT_DEEP if k % 2 else GILT, a + d * (L * f) + vec(0, 0.14, 0), a + d * (L * f) + vec(0, top(f), 0), 0.022 if 0 < k < n else 0.035, 8)
            me.ball(GILT_PALE, a + d * (L * f) + vec(0, top(f) + 0.05, 0), 0.04, 5)
        for k in range(n):
            f0, f1 = k / n, (k + 1) / n
            me.tube(GILT, a + d * (L * f0) + vec(0, top(f0), 0), a + d * (L * f1) + vec(0, top(f1), 0), 0.03, 8)
        me.tube(GILT, a + vec(0, 0.14, 0), a + d * L + vec(0, 0.14, 0), 0.03, 8)
        me.tube(GILT, a + vec(0, 0.9, 0), a + d * L + vec(0, 0.9, 0), 0.025, 8)
        me.ring(GILT_PALE, a + d * (L * 0.5) + vec(0, 1.22, 0), np.cross(d, (0, 1, 0)), 0.2, 0.02, 20, 5)
    me.write(path)


def build(assets):
    """The set's files (made if they aren't there): sets8's, and this film's."""
    out = S8.build(assets)
    names = dict(head2='lift10_head_v%d.tri', axle='lift10_axle_v%d.tri', gold='lift10_goldcab_v%d.tri', leaf_r='lift10_leaf_r_v%d.tri',
                 leaf_l='lift10_leaf_l_v%d.tri', paving='lift10_paving_v%d.tri', gates='lift10_gates_v%d.tri')
    for k, v in names.items():
        out[k] = os.path.join(assets, v % VERSION)
    if not (os.path.exists(out['head2']) and os.path.exists(out['axle'])):
        head_split(out['head'], out['head2'], out['axle'])
    for k, fn in (('gold', gold_cab_mesh), ('leaf_r', lambda p: gate_leaf_mesh(p, -1)), ('leaf_l', lambda p: gate_leaf_mesh(p, 1)), ('paving', paving_mesh),
                  ('gates', gates_mesh)):
        if not os.path.exists(out[k]):
            fn(out[k])
    return out


def materials(s):
    S8.materials(s)


def teal_cab(s, files, m, lamp=0.0):
    """sets8's cab with its frame m, without its cables (film10 draws them: here they part)."""
    s.mesh(files['cab'], m, smooth_deg=50, spec=0.4, shin=40)
    with s.push(m):
        g = 'cab_floor'
        s.rbox(g, 'cab_floor', (0, -0.06, 0), (CAB_X + 0.02, 0.06, CAB_Z + 0.02), R=0.08, rnd=0.02)
        for i in range(9):
            z = -CAB_Z + 0.3 + i * (2 * CAB_Z - 0.6) / 8
            s.capsule(g, 'cab_tread', (-CAB_X + 0.25, -0.012, z), (CAB_X - 0.25, -0.012, z), 0.018, k=0.01)
        s.rbox('cab_edge', 'cab_edge', (0, 0.0, CAB_Z - 0.1), (CAB_X - 0.12, 0.012, 0.07), R=0.03, rnd=0.008)
        s.ellipsoid('cab_lamp', 'lamp_glass' if lamp > 0.5 else 'lamp_off', (S8.LAMP_AT[0], S8.LAMP_AT[1] - 0.02, S8.LAMP_AT[2]), (0.05, 0.07, 0.05))


def gold_cab(s, files, m, gate=0.0):
    """The gilded cab with its frame m; gate: how far its two leaves stand open (degrees: 0 shut, across the door; they swing out)."""
    s.mesh(files['gold'], m, smooth_deg=50, spec=0.75, shin=48)
    # (the right-hand leaf, at +x, is hinged on the +x post and reaches to the middle; open, it swings out toward +z)
    s.mesh(files['leaf_r'], m @ T(CAB_X - 0.08, 0, CAB_Z) @ Ry(gate), smooth_deg=50, spec=0.75, shin=48)
    s.mesh(files['leaf_l'], m @ T(-CAB_X + 0.08, 0, CAB_Z) @ Ry(-gate), smooth_deg=50, spec=0.75, shin=48)


def cloud_top_set(s, files):
    """What stands on the cloud: the paving and the gates."""
    s.mesh(files['paving'], np.eye(4), smooth_deg=40, spec=0.8, shin=60)
    s.mesh(files['gates'], np.eye(4), smooth_deg=50, spec=0.7, shin=50)
