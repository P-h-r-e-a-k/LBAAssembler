"""Scene building for the ferry film's renderer (render.c): rounded solids placed with matrices, triangle files, the camera,
the sea and the sky -- and the frame file render.c reads."""
import math
import os
import struct
import subprocess
import numpy as np

SPHERE, RCONE, BOX, TORUS, CYL, ELLIPSOID, CCONE, RBOX = range(8)
UNION, SUB, PAINT = range(3)
SKIN, PRELIT, GLOW, BARE = 1, 2, 4, 8          # (BARE: casts no shadow)


def T(x, y, z):
    m = np.eye(4); m[:3, 3] = (x, y, z); return m


def Sc(s):
    m = np.eye(4); m[0, 0] = m[1, 1] = m[2, 2] = s; return m


def Rx(deg):
    a = math.radians(deg); c, s = math.cos(a), math.sin(a)
    m = np.eye(4); m[1, 1] = c; m[1, 2] = -s; m[2, 1] = s; m[2, 2] = c; return m


def Ry(deg):
    a = math.radians(deg); c, s = math.cos(a), math.sin(a)
    m = np.eye(4); m[0, 0] = c; m[0, 2] = s; m[2, 0] = -s; m[2, 2] = c; return m


def Rz(deg):
    a = math.radians(deg); c, s = math.cos(a), math.sin(a)
    m = np.eye(4); m[0, 0] = c; m[0, 1] = -s; m[1, 0] = s; m[1, 1] = c; return m


def vec(*a):
    return np.array(a, dtype=float)


def unit(v):
    v = np.asarray(v, float); n = np.linalg.norm(v)
    return v / n if n > 1e-12 else np.array([0.0, 1.0, 0.0])


def align_y(a, b):
    """A matrix taking the origin to a and the +y axis along a -> b (no scale)."""
    a = np.asarray(a, float); b = np.asarray(b, float)
    y = unit(b - a)
    ref = np.array([1.0, 0, 0]) if abs(y[0]) < 0.9 else np.array([0, 0, 1.0])
    x = unit(np.cross(ref, y)); z = np.cross(x, y)
    m = np.eye(4); m[:3, 0] = x; m[:3, 1] = y; m[:3, 2] = z; m[:3, 3] = a
    return m


def srgb(r, g=None, b=None):
    """An sRGB colour (0..255 or '#rrggbb') as linear light."""
    if isinstance(r, str):
        h = r.lstrip('#'); r, g, b = int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16)
    return tuple((c / 255.0) ** 2.2 for c in (r, g, b))


def ease(t):
    t = min(1.0, max(0.0, t)); return t * t * (3 - 2 * t)


def lerp(a, b, t):
    return a + (b - a) * t


def keys(t, pts):
    """A value at time t from [(time, value), ...], eased between the keys."""
    if t <= pts[0][0]:
        return pts[0][1]
    for (t0, v0), (t1, v1) in zip(pts, pts[1:]):
        if t <= t1:
            return lerp(np.asarray(v0, float), np.asarray(v1, float), ease((t - t0) / (t1 - t0))) if not np.isscalar(v0) else lerp(v0, v1, ease((t - t0) / (t1 - t0)))
    return pts[-1][1]


class Scene:
    def __init__(self, w=640, h=400, ss=2):
        self.w, self.h, self.ss = w, h, ss
        self.eye, self.target, self.up, self.fov = vec(0, 2, -8), vec(0, 1, 0), vec(0, 1, 0), 40.0
        self.time = 0.0
        self.sun_dir = unit(vec(-0.45, 0.62, -0.5)); self.sun_col = vec(2.6, 2.35, 2.0)
        self.zenith = vec(*srgb(74, 128, 214)); self.horizon = vec(*srgb(196, 214, 236)); self.fog_col = vec(*srgb(200, 214, 232))
        self.fog_density = 0.0016; self.cloud_cover = 0.52; self.cloud_speed = 0.006
        self.sea = 1; self.wave_amp = 1.0; self.wave_scale = 1.0; self.sea_drift = (0.0, 0.0)
        self.sea_deep = vec(*srgb(10, 44, 90)); self.sea_scatter = vec(*srgb(20, 92, 122))
        self.exposure = 0.52; self.fade = 1.0
        self.mats = []; self.mat_ids = {}
        self.groups = {}       # name -> list of prim tuples, kept in the order first named
        self.foams = []; self.meshes = []
        self.stack = [np.eye(4)]
        # a night's (film 2): the storm's sky, lamps, the lights over the clouds, a bolt -- written as an SCN2 file when `night` is set
        self.night = None
        self.lamps = []; self.sky_lights = []; self.bolt = []
        self.kmul = 1.0        # a solid's blend radius is written times this (a figure drawn at another size: its own size factor)

    NIGHT = dict(cover=0.75, churn=0.0, scale=0.9, speed=0.02, cloud_dark=(0.004, 0.005, 0.009), cloud_lit=(0.03, 0.034, 0.05),
                 town_glow=(0.03, 0.016, 0.006), flash_dir=(0, 1, 0), flash_col=(0, 0, 0), flash_spread=0.5,
                 gap_dir=(0, 1, 0), gap_size=0.3, gap_open=0.0, stars=0.0, amb_add=(0, 0, 0))

    def set_night(self, **kw):
        """The storm's sky (render.c Night): any of NIGHT's keys."""
        self.night = dict(self.NIGHT)
        for k, v in kw.items():
            if k not in self.NIGHT:
                raise KeyError(k)
            self.night[k] = v

    def lamp(self, pos, col, radius=0.05, rng=1.0, shadow=True, clear=0.0):
        """A point light: its place, colour (linear, any brightness), size (its shadows' softness), range (where its light is down
        to half), whether it casts shadows (2: shadows as soft as its size makes them, for a picture large enough to show the
        plain ones' rings); clear: nothing nearer the lamp than this shades it (its own glass; its size, if that is more)."""
        self.lamps.append((tuple(pos), tuple(col), radius, rng, int(shadow), clear))

    def sky_light(self, direction, col, size=0.01, halo=3.0):
        """A light in the sky (behind the clouds): its direction, colour, angular radius, its halo's spread (in sizes)."""
        self.sky_lights.append((tuple(unit(direction)), tuple(col), size, halo))

    def bolt_path(self, dirs, col, width=0.002):
        """A bolt of lightning in the sky: a run of directions (a branch is another call)."""
        if self.bolt:
            self.bolt.append(((0, 1, 0), -1.0, (0, 0, 0)))
        for i, d in enumerate(dirs):
            w = width * (1 - 0.6 * i / max(1, len(dirs) - 1)) if not np.isscalar(width) else width * (1 - 0.6 * i / max(1, len(dirs) - 1))
            self.bolt.append((tuple(unit(d)), w, tuple(col)))

    # -- materials
    def mat(self, name, rgb=None, spec=0.15, shin=24.0, flags=0, refl=0.0):
        if name in self.mat_ids:
            return self.mat_ids[name]
        self.mat_ids[name] = len(self.mats)
        self.mats.append((rgb[0], rgb[1], rgb[2], spec, shin, float(flags), refl, 0.0))
        return self.mat_ids[name]

    # -- the transform stack
    def push(self, m):
        scene = self

        class _P:
            def __enter__(self_inner):
                scene.stack.append(scene.stack[-1] @ m)

            def __exit__(self_inner, *a):
                scene.stack.pop()
        return _P()

    @property
    def M(self):
        return self.stack[-1]

    def world(self, p):
        return (self.M @ np.array([p[0], p[1], p[2], 1.0]))[:3]

    # -- solids
    def _prim(self, kind, group, mat, params, local, k=0.0, op=UNION):
        m = self.M @ local
        if isinstance(mat, str):
            mat = self.mat_ids[mat]
        self.groups.setdefault(group, []).append((kind, mat, op, k * self.kmul, list(params) + [0.0] * (8 - len(params)), m))

    def sphere(self, group, mat, c, r, k=0.0, op=UNION):
        self._prim(SPHERE, group, mat, [r], T(*c), k, op)

    def ellipsoid(self, group, mat, c, radii, rot=None, k=0.0, op=UNION):
        self._prim(ELLIPSOID, group, mat, list(radii), T(*c) @ (rot if rot is not None else np.eye(4)), k, op)

    def rcone(self, group, mat, a, b, r1, r2, k=0.0, op=UNION):
        h = float(np.linalg.norm(np.asarray(b, float) - np.asarray(a, float)))
        if h < 1e-6:
            return self.sphere(group, mat, a, max(r1, r2), k, op)
        if abs(r1 - r2) >= h:      # one end inside the other: the bigger ball
            return self.sphere(group, mat, a if r1 > r2 else b, max(r1, r2), k, op)
        self._prim(RCONE, group, mat, [r1, r2, h], align_y(a, b), k, op)

    def capsule(self, group, mat, a, b, r, k=0.0, op=UNION):
        self.rcone(group, mat, a, b, r, r, k, op)

    def box(self, group, mat, c, half, rot=None, rnd=0.01, k=0.0, op=UNION):
        self._prim(BOX, group, mat, [half[0], half[1], half[2], rnd], T(*c) @ (rot if rot is not None else np.eye(4)), k, op)

    def rbox(self, group, mat, c, half, R=0.1, rnd=0.01, rot=None, k=0.0, op=UNION):
        """A box whose plan (x, z) has its corners rounded by R, its edges by rnd."""
        self._prim(RBOX, group, mat, [half[0], half[1], half[2], R, rnd], T(*c) @ (rot if rot is not None else np.eye(4)), k, op)

    def torus(self, group, mat, c, R, r, rot=None, k=0.0, op=UNION):
        self._prim(TORUS, group, mat, [R, r], T(*c) @ (rot if rot is not None else np.eye(4)), k, op)

    def cyl(self, group, mat, a, b, r, rnd=0.005, k=0.0, op=UNION):
        """A cylinder with flat ends from a to b."""
        a = np.asarray(a, float); b = np.asarray(b, float)
        h = float(np.linalg.norm(b - a)) / 2
        self._prim(CYL, group, mat, [r, h, rnd], align_y((a + b) / 2, b), k, op)

    def ccone(self, group, mat, a, b, r1, r2, rnd=0.0, k=0.0, op=UNION):
        """A cone with flat ends from a (radius r1) to b (radius r2)."""
        a = np.asarray(a, float); b = np.asarray(b, float)
        h = float(np.linalg.norm(b - a)) / 2
        self._prim(CCONE, group, mat, [r1 - rnd, r2 - rnd, h - rnd, rnd], align_y((a + b) / 2, b), k, op)

    # -- foam on the sea, triangle files
    def foam(self, a, b, r0, r1, strength=1.0, freq=2.2):
        self.foams.append((a[0], a[1], b[0], b[1], r0, r1, strength, freq))

    def mesh(self, path, m=None, smooth_deg=0.0, flags=0, spec=0.0, shin=10.0, gain=1.0):
        self.meshes.append((path, m if m is not None else np.eye(4), math.cos(math.radians(smooth_deg)), flags, spec, shin, gain))

    def look(self, eye, target, fov=None):
        self.eye, self.target = np.asarray(eye, float), np.asarray(target, float)
        if fov:
            self.fov = fov

    def write(self, path):
        with open(path, 'wb') as f:
            f.write(b'SCN2' if self.night is not None else b'SCN1')
            f.write(struct.pack('<3i', self.w, self.h, self.ss))
            f.write(struct.pack('<10f', *self.eye, *self.target, *self.up, self.fov))
            f.write(struct.pack('<f', self.time))
            f.write(struct.pack('<15f', *self.sun_dir, *self.sun_col, *self.zenith, *self.horizon, *self.fog_col))
            f.write(struct.pack('<3f', self.fog_density, self.cloud_cover, self.cloud_speed))
            f.write(struct.pack('<i4f', self.sea, self.wave_amp, self.wave_scale, *self.sea_drift))
            f.write(struct.pack('<6f', *self.sea_deep, *self.sea_scatter))
            f.write(struct.pack('<2f', self.exposure, self.fade))
            if self.night is not None:
                n = self.night
                f.write(struct.pack('<i4f', 1, n['cover'], n['churn'], n['scale'], n['speed']))
                f.write(struct.pack('<9f', *n['cloud_dark'], *n['cloud_lit'], *n['town_glow']))
                f.write(struct.pack('<7f', *n['flash_dir'], *n['flash_col'], n['flash_spread']))
                f.write(struct.pack('<5f', *n['gap_dir'], n['gap_size'], n['gap_open']))
                f.write(struct.pack('<4f', n['stars'], *n['amb_add']))
                f.write(struct.pack('<4f', 0, 0, 0, 0))
            f.write(struct.pack('<i', len(self.mats)))
            for m in self.mats:
                f.write(struct.pack('<8f', *m))
            n = sum(len(v) for v in self.groups.values())
            f.write(struct.pack('<i', n))
            for gi, (name, prims) in enumerate(self.groups.items()):
                for kind, mat, op, k, params, m in prims:
                    inv = np.linalg.inv(m)
                    scale = float(np.linalg.svd(m[:3, :3], compute_uv=False).min())
                    f.write(struct.pack('<4i2f8f', kind, gi, mat, op, k, scale, *params))
                    f.write(struct.pack('<12f', *inv[:3].reshape(-1)))
                    f.write(struct.pack('<12f', *m[:3].reshape(-1)))
            f.write(struct.pack('<i', len(self.foams)))
            for fo in self.foams:
                f.write(struct.pack('<8f', *fo))
            f.write(struct.pack('<i', len(self.meshes)))
            for path_, m, sc, flags, spec, shin, gain in self.meshes:
                b = path_.encode('utf-8')
                f.write(struct.pack('<i', len(b))); f.write(b)
                f.write(struct.pack('<12f', *m[:3].reshape(-1)))
                f.write(struct.pack('<fifff', sc, flags, spec, shin, gain))
            if self.night is not None:
                f.write(struct.pack('<i', len(self.lamps)))
                for pos, col, radius, rng, sh, clear in self.lamps:
                    f.write(struct.pack('<8f', *pos, *col, radius, rng)); f.write(struct.pack('<if', sh, clear))
                f.write(struct.pack('<i', len(self.sky_lights)))
                for d, col, size, halo in self.sky_lights:
                    f.write(struct.pack('<8f', *d, *col, size, halo))
                f.write(struct.pack('<i', len(self.bolt)))
                for d, w, col in self.bolt:
                    f.write(struct.pack('<8f', *d, w, *col, 0.0))


def write_tri(path, materials, triangles):
    """A .tri file (see Export/Program.cs): materials [(r, g, b) 0..255], triangles [(material, [(x, y, z), ...3])]."""
    with open(path, 'wb') as f:
        f.write(b'TRI1'); f.write(struct.pack('<i', len(materials)))
        for r, g, b in materials:
            f.write(struct.pack('<3B2i', int(r), int(g), int(b), 0, 0))
        f.write(struct.pack('<i', len(triangles)))
        for mat, pts in triangles:
            f.write(struct.pack('<i', mat))
            for p in pts:
                f.write(struct.pack('<8f', p[0], p[1], p[2], 0, 0, 1, 1, 1))


def read_tri(path):
    """A .tri file's materials [(r, g, b, w, h, rgba bytes)] and triangles (a numpy record array: 'm' the material, 'v' its three
    corners, each x y z u v r g b)."""
    d = open(path, 'rb').read()
    pos = 4
    nm = struct.unpack_from('<i', d, pos)[0]; pos += 4
    mats = []
    for _ in range(nm):
        r, g, b, w, h = struct.unpack_from('<3B2i', d, pos); pos += 11
        mats.append((r, g, b, w, h, d[pos:pos + w * h * 4])); pos += w * h * 4
    n = struct.unpack_from('<i', d, pos)[0]; pos += 4
    return mats, np.frombuffer(d, np.dtype([('m', '<i4'), ('v', '<f4', (3, 8))]), n, pos)


def write_tri_raw(path, mats, tris):
    """read_tri's two back to a file."""
    with open(path, 'wb') as f:
        f.write(b'TRI1'); f.write(struct.pack('<i', len(mats)))
        for r, g, b, w, h, rgba in mats:
            f.write(struct.pack('<3B2i', r, g, b, w, h)); f.write(rgba)
        f.write(struct.pack('<i', len(tris))); f.write(np.ascontiguousarray(tris).tobytes())


def render(scene, scn_path, ppm_path, exe):
    scene.write(scn_path)
    subprocess.run([exe, scn_path, ppm_path], check=True)
