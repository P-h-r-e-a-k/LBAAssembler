"""The set of the lift's two films (film8.py: LIFTD, the ride down from the Elevator Platform to the undergas, and LIFTU, the ride
up again): the lift's tower from its head frame over the platform's deck down through the sea of gas to the rock the Wannies' hall
stands on, and its cab.

After the game's own (scene 120, the platform: red columns, teal plating, yellow-and-black edges, the red-and-yellow striped tanks
with their holed collars, grey posts with orange rails; scene 98, the tower over Wannies Island: four red columns round a pale
lattice, a dark housing with a hazard band at its foot; scene 123, the hall at the lift's foot: the cab a cage of teal tubes
with ball joints and wire mesh). Only finer: everything round is round here.

One unit is a metre of the films' Twinsen (he stands 1.2 high). The tower stands on the y axis; the cab's open side, its gate,
faces +z. Heights: the platform's deck TOP, the gas from GAS down to GAS_LOW, the landing LAND, the lava LAVA.

The tower, the head frame and the rock are triangle files, made once into the assets folder (`build`); the cab is a triangle file
(its tubes and mesh) and a few solids, placed each frame (`cab`)."""
import math
import os
import numpy as np
from scenelib import *

TOP, GAS, GAS_LOW, LAND, LAVA = 30.0, 0.0, -42.0, -64.0, -78.0
COL_X, COL_Z, COL_R = 2.45, 2.75, 0.24          # the four columns
RAIL_X = 1.98                                   # the cab's two guide rails
BAY = 4.0                                       # a girder every so far up the tower
CAB_X, CAB_Z, CAB_H = 1.6, 1.9, 2.5             # the cab: half its width and depth, its height (a car's lift: the buggy is 1.2 by 1.7)
GATE_H = 0.64                                   # the gate's top rail (Twinsen's waist)
LAMP_AT = (-0.22, CAB_H - 0.34, 1.74)           # the cab's lamp, hung under its roof frame just inside the gate
SHEAVE_Y = TOP + 6.2                            # the winding drum over the shaft: its axle's height, its radius, how far back it sits
DRUM_R, DRUM_Z = 0.5, -0.5
VERSION = 9


class Mesh:
    """Triangles in a few colours, written as a .tri file."""

    def __init__(self):
        self.cols = []; self.tris = []

    def mat(self, rgb):
        rgb = tuple(int(v) for v in rgb)
        if rgb not in self.cols:
            self.cols.append(rgb)
        return self.cols.index(rgb)

    def add(self, m, pts):
        pts = np.asarray(pts, np.float32).reshape(-1, 3, 3)
        self.tris.append((np.full(len(pts), self.mat(m) if not isinstance(m, int) else m, np.int32), pts))

    def quads(self, m, a, b, c, d):
        """Quads a b c d (arrays of corners, counter-clockwise seen from outside)."""
        a, b, c, d = (np.asarray(v, np.float32).reshape(-1, 3) for v in (a, b, c, d))
        self.add(m, np.concatenate([np.stack([a, b, c], 1), np.stack([a, c, d], 1)]))

    def lathe(self, m, a, b, profile, sides=16, mats=None):
        """A turned shape on the axis a -> b: profile [(distance along the axis, radius), ...]; mats: colours by turn round it
        (a striped tank), each taking as many sides as it is given."""
        a = np.asarray(a, float); b = np.asarray(b, float)
        ax = unit(b - a)
        u = unit(np.cross(ax, (0.31, 0.2, 0.93))); w = np.cross(ax, u)
        ang = np.arange(sides + 1) * 2 * math.pi / sides
        ring = np.outer(np.cos(ang), u) + np.outer(np.sin(ang), w)
        for (h0, r0), (h1, r1) in zip(profile, profile[1:]):
            p0 = a + ax * h0 + ring * r0; p1 = a + ax * h1 + ring * r1
            if mats:
                for j in range(sides):
                    self.quads(mats[j % len(mats)], p0[j:j + 1], p0[j + 1:j + 2], p1[j + 1:j + 2], p1[j:j + 1])
            else:
                self.quads(m, p0[:-1], p0[1:], p1[1:], p1[:-1])

    def tube(self, m, a, b, r, sides=12, r2=None, caps=True):
        h = float(np.linalg.norm(np.asarray(b, float) - np.asarray(a, float)))
        r2 = r if r2 is None else r2
        self.lathe(m, a, b, ([(0, 0)] if caps else []) + [(0, r), (h, r2)] + ([(h, 0)] if caps else []), sides)

    def ball(self, m, c, r, n=8):
        c = np.asarray(c, float)
        prof = [(-r * math.cos(math.pi * i / n), r * math.sin(math.pi * i / n)) for i in range(n + 1)]
        self.lathe(m, c, c + vec(0, 1, 0), prof, 2 * n)

    def ring(self, m, c, axis, R, r, sides=24, n=8):
        """A torus."""
        c = np.asarray(c, float); ax = unit(axis)
        u = unit(np.cross(ax, (0.31, 0.2, 0.93))); w = np.cross(ax, u)
        A = np.arange(sides + 1) * 2 * math.pi / sides; B = np.arange(n + 1) * 2 * math.pi / n
        out = np.outer(np.cos(A), u) + np.outer(np.sin(A), w)
        P = c + out[:, None, :] * (R + r * np.cos(B))[None, :, None] + ax[None, None, :] * (r * np.sin(B))[None, :, None]
        self.quads(m, P[:-1, :-1].reshape(-1, 3), P[1:, :-1].reshape(-1, 3), P[1:, 1:].reshape(-1, 3), P[:-1, 1:].reshape(-1, 3))

    def bar(self, m, a, b, w, h, up=(0, 1, 0), rnd=0.25):
        """A beam from a to b, w wide and h high (up: its height's way), its four edges rounded."""
        a = np.asarray(a, float); b = np.asarray(b, float)
        ax = unit(b - a); side = unit(np.cross(ax, up)); upv = np.cross(side, ax)
        k = min(w, h) * rnd
        prof = []
        for cx, cy, a0 in ((w / 2 - k, h / 2 - k, 0), (-w / 2 + k, h / 2 - k, 90), (-w / 2 + k, -h / 2 + k, 180), (w / 2 - k, -h / 2 + k, 270)):
            for j in range(4):
                an = math.radians(a0 + 30 * j)
                prof.append(side * (cx + k * math.cos(an)) + upv * (cy + k * math.sin(an)))
        prof = np.array(prof); nxt = np.roll(prof, -1, 0)
        self.quads(m, a + prof, a + nxt, b + nxt, b + prof)
        for end, flip in ((a, 1), (b, 0)):
            fan = [(end, end + nxt[j], end + prof[j]) if flip else (end, end + prof[j], end + nxt[j]) for j in range(len(prof))]
            self.add(m, fan)

    def grid(self, m, P, C=None):
        """A sheet of points P[i, j] (C: each point's colour factor)."""
        P = np.asarray(P, np.float32)
        a, b, c, d = P[:-1, :-1], P[1:, :-1], P[1:, 1:], P[:-1, 1:]
        pts = np.concatenate([np.stack([a, b, c], 2).reshape(-1, 3, 3), np.stack([a, c, d], 2).reshape(-1, 3, 3)])
        self.tris.append((np.full(len(pts), self.mat(m), np.int32), pts) if C is None else
                         (np.full(len(pts), self.mat(m), np.int32), pts,
                          np.concatenate([np.stack([C[:-1, :-1], C[1:, :-1], C[1:, 1:]], 2).reshape(-1, 3, 3),
                                          np.stack([C[:-1, :-1], C[1:, 1:], C[:-1, 1:]], 2).reshape(-1, 3, 3)])))

    def write(self, path):
        n = sum(len(t[0]) for t in self.tris)
        rec = np.zeros(n, np.dtype([('m', '<i4'), ('v', '<f4', (3, 8))]))
        at = 0
        for t in self.tris:
            k = len(t[0])
            rec['m'][at:at + k] = t[0]; rec['v'][at:at + k, :, :3] = t[1]
            rec['v'][at:at + k, :, 5:8] = t[2] if len(t) > 2 else 1.0
            at += k
        write_tri_raw(path, [(r, g, b, 0, 0, b'') for r, g, b in self.cols], rec)


RED, RED_DARK = (176, 40, 30), (120, 26, 22)
PALE, PALE_DARK = (150, 172, 186), (104, 124, 140)
TEAL, TEAL_LIGHT, TEAL_DARK = (58, 128, 136), (92, 164, 170), (36, 84, 92)
STEEL, IRON = (128, 132, 138), (62, 64, 70)
YELLOW, BLACK, ORANGE = (232, 184, 44), (30, 28, 28), (226, 110, 50)
STONE = (150, 146, 138)


def _truss(me, a, b, up=0.42, r=0.05, n=6, col=PALE, web=PALE_DARK):
    """A girder between two columns: two chords and a zigzag web between them, a small ball at every joint."""
    a = np.asarray(a, float); b = np.asarray(b, float)
    u = vec(0, up, 0)
    me.tube(col, a, b, r, 10); me.tube(col, a + u, b + u, r, 10)
    for i in range(n):
        p = a + (b - a) * (i / n); q = a + (b - a) * ((i + 1) / n); mid = (p + q) / 2 + u
        me.tube(web, p, mid, r * 0.6, 8, caps=False); me.tube(web, mid, q, r * 0.6, 8, caps=False)
        me.ball(col, mid, r * 1.5, 5)
        if i:
            me.ball(col, p, r * 1.5, 5)


def tower_mesh(path):
    """The tower from under the lava to the head frame: the four red columns (a flange with its bolts at every bay), the pale
    girders on all four sides, crossed braces on the back and the two sides with a round plate where they cross, the two rails
    the cab rides, a ladder up the back."""
    me = Mesh()
    y0, y1 = LAVA - 2.0, TOP + 7.0
    corners = [(-COL_X, -COL_Z), (COL_X, -COL_Z), (COL_X, COL_Z), (-COL_X, COL_Z)]
    levels = np.arange(math.ceil(y0 / BAY) * BAY, y1 + 0.01, BAY)
    for x, z in corners:
        me.tube(RED, (x, y0, z), (x, y1, z), COL_R, 20)
        for y in levels:
            me.lathe(RED_DARK, (x, y - 0.09, z), (x, y + 0.09, z), [(0, COL_R), (0, COL_R + 0.1), (0.02, COL_R + 0.12), (0.16, COL_R + 0.12), (0.18, COL_R + 0.1), (0.18, COL_R)], 20)
            for j in range(8):
                a = j * math.pi / 4 + 0.39
                me.ball(IRON, (x + (COL_R + 0.06) * math.cos(a), y + 0.1, z + (COL_R + 0.06) * math.sin(a)), 0.03, 4)
    for y in levels:
        for i in (0, 1, 3):                     # (the back and the two sides: the front, the gate's side, is open all the way up)
            (xa, za), (xb, zb) = corners[i], corners[(i + 1) % 4]
            d = unit(vec(xb - xa, 0, zb - za)) * (COL_R + 0.02)
            _truss(me, (xa + d[0], y - 0.2, za + d[2]), (xb - d[0], y - 0.2, zb - d[2]), n=6)
    for y in levels[:-1]:
        for i in (0, 1, 3):
            (xa, za), (xb, zb) = corners[i], corners[(i + 1) % 4]
            a0 = vec(xa, y + 0.3, za); b0 = vec(xb, y + 0.3, zb); a1 = a0 + vec(0, BAY - 0.6, 0); b1 = b0 + vec(0, BAY - 0.6, 0)
            me.tube(PALE_DARK, a0, b1, 0.035, 8); me.tube(PALE_DARK, b0, a1, 0.035, 8)
            c = (a0 + b1) / 2; nrm = unit(np.cross(b0 - a0, (0, 1, 0)))
            me.lathe(PALE, c - nrm * 0.03, c + nrm * 0.03, [(0, 0), (0, 0.2), (0.06, 0.2), (0.06, 0)], 16)
    for sx in (-1, 1):
        me.tube(STEEL, (sx * RAIL_X, y0, 0), (sx * RAIL_X, y1, 0), 0.06, 12)
        for y in levels:                        # (each rail held off its side's girder by a bracket)
            me.tube(IRON, (sx * RAIL_X, y, 0), (sx * COL_X, y, 0), 0.035, 8)
            me.ball(IRON, (sx * RAIL_X, y, 0), 0.085, 6)
    # the ladder up the back, outside the braces
    for sx in (-0.22, 0.22):
        me.tube(STEEL, (1.2 + sx, y0, -COL_Z - 0.2), (1.2 + sx, y1, -COL_Z - 0.2), 0.025, 8)
    for y in np.arange(y0, y1, 0.3):
        me.tube(STEEL, (0.98, y, -COL_Z - 0.2), (1.42, y, -COL_Z - 0.2), 0.016, 6)
    me.write(path)


def head_mesh(path):
    """The top: the head frame over the shaft (the sheaves the cables run over, their axle, a striped roof ring), the platform's
    deck round three sides of the shaft with its yellow-and-black edge, grey posts with orange rails, and a striped tank with a
    holed collar at each back corner."""
    me = Mesh()
    yt = TOP + 7.0
    # the head frame: a ring of red beams on the columns' tops, the axle across, two sheaves
    for (xa, za, xb, zb) in ((-COL_X, -COL_Z, COL_X, -COL_Z), (COL_X, -COL_Z, COL_X, COL_Z), (COL_X, COL_Z, -COL_X, COL_Z), (-COL_X, COL_Z, -COL_X, -COL_Z)):
        me.bar(RED_DARK, (xa, yt, za), (xb, yt, zb), 0.34, 0.4)
    for x, z in ((-COL_X, -COL_Z), (COL_X, -COL_Z), (COL_X, COL_Z), (-COL_X, COL_Z)):
        me.ball(RED, (x, yt + 0.1, z), 0.36, 8)
    me.tube(IRON, (-COL_X, SHEAVE_Y, DRUM_Z), (COL_X, SHEAVE_Y, DRUM_Z), 0.09, 12)
    for sx in (-1, 1):
        me.bar(RED_DARK, (sx * COL_X, yt, DRUM_Z), (sx * COL_X, SHEAVE_Y, DRUM_Z), 0.2, 0.2, up=(0, 0, 1))
    # the deck: three slabs round the shaft, teal plates, a yellow-and-black edge to the shaft and to the sea
    hole_x, hole_z = COL_X + 0.45, COL_Z + 0.45
    out_x, back_z, front_z = 17.0, -22.0, COL_Z + 0.45
    slabs = [(-out_x, -hole_x, back_z, front_z), (hole_x, out_x, back_z, front_z), (-hole_x, hole_x, back_z, -hole_z)]
    for x0, x1, z0, z1 in slabs:
        me.bar(TEAL_DARK, ((x0 + x1) / 2, TOP - 0.3, z0), ((x0 + x1) / 2, TOP - 0.3, z1), x1 - x0, 0.6, rnd=0.12)
        # plates: a grid of slightly domed tiles
        # under it: beams across
        for z in np.arange(z0 + 1.0, z1, 3.0):
            me.bar(TEAL_DARK, (x0 + 0.3, TOP - 0.85, z), (x1 - 0.3, TOP - 0.85, z), 0.3, 0.5)
    # the deck hangs on the tower: a red strut from each column, two bays down, out to its underside
    for sx in (-1, 1):
        for z in (-COL_Z, COL_Z):
            a = vec(sx * COL_X, TOP - 2 * BAY, z); b = vec(sx * (COL_X + 7.0), TOP - 0.9, z)
            me.tube(RED_DARK, a, b, 0.13, 14)
            me.ball(RED, a, 0.3, 8); me.ball(RED, b, 0.24, 8)
    for x in (-COL_X, COL_X):
        a = vec(x, TOP - 2 * BAY, -COL_Z); b = vec(x, TOP - 0.9, -COL_Z - 7.0)
        me.tube(RED_DARK, a, b, 0.13, 14); me.ball(RED, b, 0.24, 8)
    for x0, x1, z0, z1 in slabs:
        nx, nz = max(1, round((x1 - x0) / 1.4)), max(1, round((z1 - z0) / 1.4))
        for i in range(nx):
            for j in range(nz):
                ax0, ax1 = x0 + (x1 - x0) * i / nx + 0.04, x0 + (x1 - x0) * (i + 1) / nx - 0.04
                az0, az1 = z0 + (z1 - z0) * j / nz + 0.04, z0 + (z1 - z0) * (j + 1) / nz - 0.04
                u = np.linspace(0, 1, 5)
                X, Z = np.meshgrid(ax0 + (ax1 - ax0) * u, az0 + (az1 - az0) * u, indexing='ij')
                Y = TOP + 0.03 * (np.sin(np.pi * u)[:, None] * np.sin(np.pi * u)[None, :]) ** 0.35
                me.grid(TEAL if (i + j) % 2 else TEAL_LIGHT, np.stack([X, Y, Z], 2)[:, ::-1])
    # hazard edges: round the shaft and along the front
    def hazard(a, b, n):
        a = np.asarray(a, float); b = np.asarray(b, float)
        for i in range(n):
            me.bar(YELLOW if i % 2 == 0 else BLACK, a + (b - a) * i / n, a + (b - a) * (i + 1) / n, 0.3, 0.16, rnd=0.3)
    hazard((-hole_x, TOP + 0.04, front_z), (-hole_x, TOP + 0.04, -hole_z), 14); hazard((hole_x, TOP + 0.04, -hole_z), (hole_x, TOP + 0.04, front_z), 14)
    hazard((-hole_x, TOP + 0.04, -hole_z), (hole_x, TOP + 0.04, -hole_z), 14)
    hazard((-out_x, TOP + 0.04, front_z), (-hole_x - 0.2, TOP + 0.04, front_z), 20); hazard((hole_x + 0.2, TOP + 0.04, front_z), (out_x, TOP + 0.04, front_z), 20)
    # posts and rails along the front edge, each side of the shaft
    for sx in (-1, 1):
        xs = np.linspace(hole_x + 0.5, out_x - 0.4, 8)
        for x in xs:
            me.lathe(STONE, (sx * x, TOP, front_z - 0.25), (sx * x, TOP + 0.9, front_z - 0.25), [(0, 0.14), (0.06, 0.17), (0.12, 0.13), (0.7, 0.11), (0.78, 0.15), (0.86, 0.13), (0.9, 0.0)], 12)
        for y in (TOP + 0.4, TOP + 0.72):
            me.tube(ORANGE, (sx * xs[0], y, front_z - 0.25), (sx * xs[-1], y, front_z - 0.25), 0.045, 10)
    # the striped tanks: a red-and-yellow drum on a holed grey collar, a domed top
    for sx in (-1, 1):
        c = vec(sx * 8.2, TOP, -7.5)
        me.lathe(STEEL, c, c + vec(0, 1, 0), [(0, 1.5), (1.0, 1.5), (1.0, 1.42)], 28)
        for j in range(14):                    # the collar's holes: dark dimples set into it
            a = j * 2 * math.pi / 14
            p = c + vec(1.5 * math.cos(a), 0.5, 1.5 * math.sin(a)); nrm = vec(math.cos(a), 0, math.sin(a))
            me.lathe(BLACK, p - nrm * 0.02, p + nrm * 0.012, [(0, 0.0), (0.0, 0.19), (0.03, 0.17), (0.032, 0.0)], 12)
        prof = [(1.0, 1.42), (1.15, 1.75), (1.6, 2.0), (4.6, 2.0), (5.1, 1.8), (5.5, 1.3), (5.75, 0.6), (5.8, 0.0)]
        me.lathe(RED, c, c + vec(0, 1, 0), prof, 28, mats=[RED, RED, YELLOW, YELLOW])
        me.ring(IRON, c + vec(0, 1.6, 0), (0, 1, 0), 2.02, 0.05, 28, 6); me.ring(IRON, c + vec(0, 4.6, 0), (0, 1, 0), 2.02, 0.05, 28, 6)
    me.write(path)


def drum_mesh(path):
    """The winding drum (its axle the x axis, its middle the origin): the barrel the two cables wind onto, a flange at each end
    and one between them, round holes through the flanges -- so that its turning shows."""
    me = Mesh()
    me.lathe(IRON, (-0.62, 0, 0), (0.62, 0, 0), [(0, 0.0), (0, DRUM_R - 0.03), (1.24, DRUM_R - 0.03), (1.24, 0.0)], 32)
    for x in (-0.62, 0.0, 0.62):
        me.lathe(STEEL, (x - 0.03, 0, 0), (x + 0.03, 0, 0), [(0, 0.0), (0, DRUM_R + 0.28), (0.02, DRUM_R + 0.3), (0.04, DRUM_R + 0.3), (0.06, DRUM_R + 0.28), (0.06, 0.0)], 40)
        for j in range(5):
            a = j * 2 * math.pi / 5
            c = vec(x, (DRUM_R + 0.13) * math.cos(a), (DRUM_R + 0.13) * math.sin(a))
            me.lathe(BLACK, c - vec(0.036, 0, 0), c + vec(0.036, 0, 0), [(0, 0.0), (0, 0.09), (0.072, 0.09), (0.072, 0.0)], 12)
    for sx in (-0.3, 0.3):                       # the cable's turns on the barrel
        for k in range(-4, 5):
            me.ring((40, 40, 44), (sx + k * 0.045, 0, 0), (1, 0, 0), DRUM_R, 0.022, 32, 6)
    me.lathe(YELLOW, (-0.74, 0, 0), (0.74, 0, 0), [(0, 0.0), (0, 0.13), (1.48, 0.13), (1.48, 0.0)], 16)
    me.write(path)


def _fbm(X, Z, seed=1, oct=5):
    """Smooth noise 0..1 over a grid of points (value noise, summed)."""
    rng = np.random.RandomState(seed)
    out = np.zeros_like(X, float); amp = 1.0; tot = 0.0
    for o in range(oct):
        f = 2 ** o
        tab = rng.rand(64, 64)
        x = X * f; z = Z * f
        xi = np.floor(x).astype(int); zi = np.floor(z).astype(int)
        fx = x - xi; fz = z - zi
        fx = fx * fx * (3 - 2 * fx); fz = fz * fz * (3 - 2 * fz)
        v = (tab[xi % 64, zi % 64] * (1 - fx) + tab[(xi + 1) % 64, zi % 64] * fx) * (1 - fz) + \
            (tab[xi % 64, (zi + 1) % 64] * (1 - fx) + tab[(xi + 1) % 64, (zi + 1) % 64] * fx) * fz
        out += v * amp; tot += amp; amp *= 0.5
    return out / tot


def foot_mesh(path):
    """The foot: the rock the tower stands on, rising out of the lava (dark basalt, glowing at the lava's edge), and the housing
    the cab goes down into -- the hall's roof: dark plates, a yellow-and-black band, an open hatch under the shaft."""
    me = Mesh()
    n = 220
    half = 60.0
    u = np.linspace(-1, 1, n)
    u = np.sign(u) * np.abs(u) ** 1.6 * half                       # (finer near the tower)
    X, Z = np.meshgrid(u, u, indexing='ij')
    R = np.sqrt((X * 0.8) ** 2 + (Z + 4) ** 2)
    ang = np.arctan2(Z + 4, X)
    edge = 20.0 + 7.0 * np.sin(ang * 3 + 1.0) + 4.0 * np.sin(ang * 7 + 2.0)
    rough = _fbm(X / 14 + 7.3, Z / 14 + 2.1, 3, 6)
    top = LAND - 4.6
    h = top + (LAVA - 1.0 - top) * np.clip((R - 9.0) / np.maximum(edge - 9.0, 1.0), 0, 1.25) ** 1.7 + (rough - 0.5) * 5.0 * np.clip(R / 9.0, 0.15, 1.0)
    # far spires: a few stacks of rock out in the lava
    crag = _fbm(X / 3.1 + 1.7, Z / 3.1 + 9.2, 8, 5)
    for cx, cz, hh, rr in ((-34, -30, 26, 5.0), (30, -42, 34, 6.0), (44, 6, 18, 4.0), (-46, 14, 22, 4.5), (-18, -50, 40, 6.5), (12, 40, 10, 3.0)):
        # (a stack of rock: steep, leaning, stepped, its sides broken -- not a cone)
        d = np.sqrt(((X - cx) * (1.0 + 0.25 * np.sin(cz))) ** 2 + (Z - cz + 0.12 * (X - cx)) ** 2) * (0.75 + 0.6 * crag)
        prof = 1.0 / (1.0 + (d / rr) ** 3.2)
        prof = np.floor(prof * 6 + 0.5 * crag) / 6 * 0.55 + prof * 0.45
        h = np.maximum(h, LAVA - 1 + hh * prof * (0.75 + 0.5 * rough))
    h = h + (crag - 0.5) * 1.2 * np.clip((h - LAVA) / 4.0, 0, 1) * np.clip(R / 9.0, 0.1, 1.0)
    P = np.stack([X, h, Z], 2)
    hot = np.clip(1 - (h - LAVA) / 2.2, 0, 1) ** 2                 # the glow at the lava's edge
    shade = 0.75 + 0.5 * rough
    C = np.stack([shade * (1 + 5.0 * hot), shade * (1 + 0.9 * hot), shade * (1 + 0.1 * hot)], 2)
    me.grid((58, 46, 46), P[:, ::-1], C[:, ::-1])
    # the housing: a broad low drum with a domed rim, the hatch open in its roof
    c = vec(0, LAND - 4.8, 0)
    wall = [(0.0, 8.6), (0.5, 8.8), (3.6, 8.6), (4.3, 8.2), (4.6, 7.4)]
    me.lathe(IRON, c, c + vec(0, 1, 0), wall, 48)
    band = [(3.0, 8.66), (3.6, 8.62)]
    me.lathe(YELLOW, c, c + vec(0, 1, 0), band, 48, mats=[YELLOW, YELLOW, BLACK, BLACK])
    # the roof: a ring of plates from the rim in to the hatch (the hatch a rounded square round the shaft)
    k = 64
    a = np.arange(k + 1) * 2 * math.pi / k
    sq = 1.0 / np.maximum(np.abs(np.cos(a)) / (COL_X + 0.9), np.abs(np.sin(a)) / (COL_Z + 0.9))
    sq = np.minimum(sq, 4.4)
    rs = np.linspace(0, 1, 7)
    Rr = sq[None, :] + (7.4 - sq[None, :]) * rs[:, None]
    Pr = np.stack([Rr * np.cos(a)[None, :], np.broadcast_to(c[1] + 4.6 + 0.25 * np.sin(np.pi * rs)[:, None], Rr.shape), Rr * np.sin(a)[None, :]], 2)
    me.grid((84, 96, 104), Pr[:, ::-1])
    # the hatch's coaming and its hazard edge
    for i in range(k):
        p = vec(sq[i] * math.cos(a[i]), c[1] + 4.66, sq[i] * math.sin(a[i])); q = vec(sq[i + 1] * math.cos(a[i + 1]), c[1] + 4.66, sq[i + 1] * math.sin(a[i + 1]))
        me.bar(YELLOW if (i // 2) % 2 == 0 else BLACK, p, q, 0.26, 0.2, rnd=0.3)
    # the shaft's well below the hatch: dark walls and the landing's floor
    well = [(0.0, 4.2), (4.6, 4.2)]
    me.lathe((30, 34, 38), c, c + vec(0, 1, 0), well, 32)
    # four lamps on the roof, by the hatch (small domes: lit in the film by lamps of the scene)
    for x, z in ((-5.2, 5.0), (5.2, 5.0), (-5.2, -5.0), (5.2, -5.0)):
        me.lathe(STEEL, (x, c[1] + 4.7, z), (x, c[1] + 5.2, z), [(0, 0.16), (0.42, 0.08), (0.44, 0.2), (0.5, 0.2)], 12)
    # ribs up the housing's wall, a round frame for each window between them
    for j in range(20):
        a = j * 2 * math.pi / 20 + 0.1
        nrm = vec(math.cos(a), 0, math.sin(a))
        me.ring(STEEL, c + nrm * 8.7 + vec(0, 1.9, 0), nrm, 0.4, 0.07, 20, 6)
        b = (j + 0.5) * 2 * math.pi / 20 + 0.1
        nb = vec(math.cos(b), 0, math.sin(b))
        me.tube((52, 56, 62), c + nb * 8.75 + vec(0, 0.2, 0), c + nb * 8.66 + vec(0, 3.6, 0), 0.13, 10)
    me.write(path)


def foot_glow_mesh(path):
    """What gives light at the foot: the hall's round windows in the housing's wall, the lamps' glasses on its roof."""
    me = Mesh()
    c = vec(0, LAND - 4.8, 0)
    for j in range(20):
        a = j * 2 * math.pi / 20 + 0.1
        nrm = vec(math.cos(a), 0, math.sin(a))
        p = c + nrm * 8.72 + vec(0, 1.9, 0)
        me.lathe((255, 206, 128), p - nrm * 0.05, p + nrm * 0.04, [(0, 0.0), (0.0, 0.34), (0.06, 0.3), (0.09, 0.0)], 16)
    for x, z in ((-5.2, 5.0), (5.2, 5.0), (-5.2, -5.0), (5.2, -5.0)):
        me.ball((255, 226, 170), (x, c[1] + 5.32, z), 0.17, 6)
    me.write(path)


def cab_mesh(path, drive=False):
    """The cab (its floor's top at y 0, the gate toward +z): teal tubes with ball joints, wire mesh on its back and sides, a low
    gate in front (two rails and mesh under them), a roof frame with the cables' hitch, guide shoes on the rails, the underframe.
    drive: the cab as he rides it in his car, driven in at one end and out at the other -- a gate at its back as well, in the
    place of the mesh there."""
    me = Mesh()
    X, Z, H = CAB_X, CAB_Z, CAB_H
    posts = [(-X, -Z), (X, -Z), (X, Z), (-X, Z)]
    for x, z in posts:
        me.tube(TEAL, (x, -0.1, z), (x, H, z), 0.055, 14)
        me.ball(TEAL_LIGHT, (x, H, z), 0.1, 8); me.ball(TEAL_LIGHT, (x, 0.02, z), 0.1, 8)
    for i in range(4):
        (xa, za), (xb, zb) = posts[i], posts[(i + 1) % 4]
        me.tube(TEAL, (xa, H, za), (xb, H, zb), 0.05, 12)
        me.tube(TEAL_DARK, (xa, 0.0, za), (xb, 0.0, zb), 0.06, 12)
        if i != 2 and not (drive and i == 0):         # a waist rail on the back and the sides
            me.tube(TEAL, (xa, 1.15, za), (xb, 1.15, zb), 0.035, 10)
    # the roof frame: two beams fore and aft, one across, the hitch on it
    for sx in (-0.55, 0.55):
        me.tube(TEAL, (sx, H, -Z), (sx, H, Z), 0.045, 12)
    me.tube(TEAL_DARK, (-X, H, 0), (X, H, 0), 0.06, 12)
    me.lathe(IRON, (0, H, 0), (0, H + 0.4, 0), [(0, 0.2), (0.1, 0.2), (0.16, 0.1), (0.4, 0.08)], 12)
    # the wire mesh: diamonds of thin wire, on the back and the two sides (to the roof), and on the gate (to its rail)
    def mesh_wall(a, b, y0, y1, step=0.2, r=0.009):
        a = np.asarray(a, float); b = np.asarray(b, float)
        L = float(np.linalg.norm(b - a)); d = (b - a) / L; hgt = y1 - y0
        for s0 in np.arange(-hgt, L, step):
            for sgn in (1, -1):
                # a wire rising one for one: from (s0, 0) to (s0 + hgt, hgt), or leaning the other way
                # clip to 0..L along the wall
                pa = np.array([s0 if sgn > 0 else s0 + hgt, 0.0]); pb = np.array([s0 + hgt if sgn > 0 else s0, hgt])
                dv = pb - pa
                t0, t1 = 0.0, 1.0
                if dv[0] > 0:
                    t0 = max(t0, (0 - pa[0]) / dv[0]); t1 = min(t1, (L - pa[0]) / dv[0])
                else:
                    t0 = max(t0, (L - pa[0]) / dv[0]); t1 = min(t1, (0 - pa[0]) / dv[0])
                if t1 - t0 < 0.02:
                    continue
                qa = pa + dv * t0; qb = pa + dv * t1
                me.tube(STEEL, a + d * qa[0] + vec(0, y0 + qa[1], 0), a + d * qb[0] + vec(0, y0 + qb[1], 0), r, 5, caps=False)
    if not drive:
        mesh_wall((-X, 0, -Z), (X, 0, -Z), 0.06, H - 0.05)
    mesh_wall((-X, 0, -Z), (-X, 0, Z), 0.06, H - 0.05)
    mesh_wall((X, 0, -Z), (X, 0, Z), 0.06, H - 0.05)
    # the gate: two leaves that meet in the middle, each a frame of orange tube (the game's orange handles) with mesh in it
    for gz in ((Z, -Z) if drive else (Z,)):
        for sx in (-1, 1):
            x0, x1 = sx * (X - 0.08), sx * 0.03
            me.tube(ORANGE, (x0, GATE_H, gz), (x1, GATE_H, gz), 0.04, 12)
            me.tube(ORANGE, (x0, 0.12, gz), (x1, 0.12, gz), 0.03, 10)
            me.tube(ORANGE, (x1, 0.12, gz), (x1, GATE_H, gz), 0.03, 10)
            me.ball(ORANGE, (x1, GATE_H, gz), 0.05, 6)
            mesh_wall((min(x0, x1), 0, gz), (max(x0, x1), 0, gz), 0.14, GATE_H - 0.02, step=0.13, r=0.007)
    # guide shoes: a fork round each rail, top and bottom
    for sx in (-1, 1):
        for y in (0.15, H - 0.1):
            me.tube(IRON, (sx * X, y, 0), (sx * (RAIL_X - 0.1), y, 0), 0.05, 10)
            for dz in (-0.12, 0.12):
                me.tube(IRON, (sx * (RAIL_X - 0.12), y, dz), (sx * (RAIL_X + 0.1), y, dz), 0.04, 10)
            me.tube(IRON, (sx * (RAIL_X - 0.12), y, -0.14), (sx * (RAIL_X - 0.12), y, 0.14), 0.045, 10)
    # the underframe: two beams and their ties, a buffer under each corner
    for sz in (-1.2, 1.2):
        me.bar(IRON, (-X, -0.22, sz), (X, -0.22, sz), 0.14, 0.2)
    for sx in (-1.1, 0, 1.1):
        me.tube(IRON, (sx, -0.22, -1.2), (sx, -0.22, 1.2), 0.04, 8)
    for x, z in posts:
        me.lathe(BLACK, (x * 0.85, -0.5, z * 0.85), (x * 0.85, -0.12, z * 0.85), [(0, 0.0), (0, 0.09), (0.1, 0.12), (0.38, 0.1)], 12)
    # the lamp's cage: a ring, four wires under it, a stem to the roof frame
    lx, ly, lz = LAMP_AT
    me.tube(IRON, (lx, ly + 0.1, lz), (lx, CAB_H, lz), 0.014, 6)
    me.lathe(IRON, (lx, ly + 0.05, lz), (lx, ly + 0.13, lz), [(0, 0.075), (0.05, 0.06), (0.08, 0.02)], 12)
    me.ring(IRON, (lx, ly - 0.02, lz), (0, 1, 0), 0.085, 0.006, 16, 4)
    for j in range(6):
        a = j * math.pi / 3
        pts = [(lx + 0.07 * math.cos(a), ly + 0.06, lz + 0.07 * math.sin(a)), (lx + 0.085 * math.cos(a), ly - 0.02, lz + 0.085 * math.sin(a)),
               (lx + 0.05 * math.cos(a), ly - 0.1, lz + 0.05 * math.sin(a)), (lx, ly - 0.12, lz)]
        for p, q in zip(pts, pts[1:]):
            me.tube(IRON, p, q, 0.005, 4, caps=False)
    me.write(path)


def build(assets):
    """The set's files (made if they aren't there): {name: path}."""
    os.makedirs(assets, exist_ok=True)
    out = {}
    for name, fn in (('tower', tower_mesh), ('head', head_mesh), ('foot', foot_mesh), ('foot_glow', foot_glow_mesh), ('cab', cab_mesh), ('drum', drum_mesh),
                     ('cabc', lambda p: cab_mesh(p, drive=True))):
        p = os.path.join(assets, 'lift_%s_v%d.tri' % (name, VERSION))
        if not os.path.exists(p):
            fn(p)
        out[name] = p
    return out


def materials(s):
    m = s.mat
    m('cab_floor', srgb(74, 80, 86), 0.35, 30)
    m('cab_tread', srgb(98, 106, 112), 0.5, 40)
    m('cab_edge', srgb(232, 184, 44), 0.3, 30)
    m('cable', srgb(40, 40, 44), 0.5, 40)
    m('lamp_glass', (3.2, 2.5, 1.5), 0, 1, flags=GLOW)
    m('lamp_off', srgb(150, 140, 110), 0.6, 60)


def place(s, files, top=True, foot=True):
    """The tower and what stands at its ends."""
    s.mesh(files['tower'], np.eye(4), smooth_deg=50, spec=0.25, shin=30)
    if top:
        s.mesh(files['head'], np.eye(4), smooth_deg=50, spec=0.2, shin=24)
    if foot:
        s.mesh(files['foot'], np.eye(4), smooth_deg=60, spec=0.08, shin=10)
        s.mesh(files['foot_glow'], np.eye(4), smooth_deg=50, flags=GLOW, gain=1.6)


def drum(s, files, cab_y):
    """The drum, turned as far as the cable it has paid out."""
    s.mesh(files['drum'], T(0, SHEAVE_Y, DRUM_Z) @ Rx(math.degrees((TOP - cab_y) / DRUM_R)), smooth_deg=50, spec=0.4, shin=40)


def cab(s, files, y, lamp=1.0, sway=0.0, drive=False):
    """The cab with its floor's top at height y: its tubes and mesh (the file), its floor (a plate with raised treads, a yellow
    edge at the gate), its lamp's glass, the two cables up to the sheaves. sway: a tilt, degrees (a jolt)."""
    m = T(0, y, 0) @ Rz(sway)
    s.mesh(files['cabc' if drive else 'cab'], m, smooth_deg=50, spec=0.4, shin=40)
    with s.push(m):
        g = 'cab_floor'
        s.rbox(g, 'cab_floor', (0, -0.06, 0), (CAB_X + 0.02, 0.06, CAB_Z + 0.02), R=0.08, rnd=0.02)
        for i in range(9):                       # treads: low rounded ribs across the floor
            z = -CAB_Z + 0.3 + i * (2 * CAB_Z - 0.6) / 8
            s.capsule(g, 'cab_tread', (-CAB_X + 0.25, -0.012, z), (CAB_X - 0.25, -0.012, z), 0.018, k=0.01)
        s.rbox('cab_edge', 'cab_edge', (0, 0.0, CAB_Z - 0.1), (CAB_X - 0.12, 0.012, 0.07), R=0.03, rnd=0.008)
        if drive:
            s.rbox('cab_edge', 'cab_edge', (0, 0.0, -CAB_Z + 0.1), (CAB_X - 0.12, 0.012, 0.07), R=0.03, rnd=0.008)
        s.ellipsoid('cab_lamp', 'lamp_glass' if lamp > 0.5 else 'lamp_off', (LAMP_AT[0], LAMP_AT[1] - 0.02, LAMP_AT[2]), (0.05, 0.07, 0.05))
    for sx in (-0.3, 0.3):
        a = (m @ np.array([sx, CAB_H, 0, 1.0]))[:3]
        s.capsule('cables', 'cable', a, (sx, SHEAVE_Y, 0.0), 0.022)
    return (m @ np.array([LAMP_AT[0], LAMP_AT[1] - 0.02, LAMP_AT[2], 1.0]))[:3]
