"""What is drawn over the opening film's rendered frames: lamps' beams in the dusty air, glow, rain, a glint."""
import math
import numpy as np


def rays(s):
    """Each pixel's ray, as render.c casts it: (eye, directions h x w x 3)."""
    W, H = s.w, s.h
    fw = s.target - s.eye; fw = fw / np.linalg.norm(fw)
    rt = np.cross(fw, s.up); rt = rt / np.linalg.norm(rt)
    up = np.cross(rt, fw)
    th = math.tan(math.radians(s.fov) / 2); asp = W / H
    x = ((np.arange(W) + 0.5) / W * 2 - 1) * th * asp
    y = (1 - (np.arange(H) + 0.5) / H * 2) * th
    d = fw[None, None, :] + rt[None, None, :] * x[None, :, None] + up[None, None, :] * y[:, None, None]
    return s.eye, d / np.linalg.norm(d, axis=2, keepdims=True)


def project(s, p):
    """A world point on the picture: (x, y, depth along the ray), pixels."""
    W, H = s.w, s.h
    fw = s.target - s.eye; fw = fw / np.linalg.norm(fw)
    rt = np.cross(fw, s.up); rt = rt / np.linalg.norm(rt)
    up = np.cross(rt, fw)
    v = np.asarray(p, float) - s.eye
    z = float(np.dot(v, fw))
    if z <= 1e-6:
        return None
    th = math.tan(math.radians(s.fov) / 2); asp = W / H
    return ((np.dot(v, rt) / z / (th * asp) + 1) / 2 * W, (1 - np.dot(v, up) / z / th) / 2 * H, float(np.linalg.norm(v)))


def blur(img, sigma):
    """A separable Gaussian blur (h x w or h x w x c)."""
    if sigma <= 0.3:
        return img
    r = max(1, int(sigma * 2.5))
    k = np.exp(-0.5 * (np.arange(-r, r + 1) / sigma) ** 2); k /= k.sum()
    out = img
    for ax in (0, 1):
        pad = [(0, 0)] * out.ndim; pad[ax] = (r, r)
        p = np.pad(out, pad, mode='edge')
        acc = np.zeros_like(out)
        for j, w in enumerate(k):
            sl = [slice(None)] * out.ndim; sl[ax] = slice(j, j + out.shape[ax])
            acc = acc + p[tuple(sl)] * w
        out = acc
    return out


def glow(img, strength=0.55, thresh=0.72):
    """Light spilling round what is bright."""
    scale = max(1, img.shape[1] // 320)
    hot = np.clip(img - thresh, 0, None) / (1 - thresh)
    return img + (blur(hot, 3.0 * scale) * 0.6 + blur(hot, 9.0 * scale) * 0.4) * strength


def beams(s, img, depth, lamps, steps=28, density=0.05, seed=0, t=0.0, motes=False):
    """The lamps' beams in dusty air: each (place, direction, the cosine of its cone's half angle, colour). The light a ray
    gathers on its way to what it hits, in each cone, falling off with the square of the distance from the lamp."""
    if not lamps:
        return img
    eye, rd = rays(s)
    far = np.minimum(depth, 14.0)
    acc = np.zeros(img.shape)
    for k in range(steps):
        f = (k + 0.5) / steps
        tt = far * f
        p = eye[None, None, :] + rd * tt[:, :, None]
        for pos, d, cosa, col in lamps:
            v = p - np.asarray(pos)[None, None, :]
            dist = np.linalg.norm(v, axis=2) + 1e-6
            c = (v @ np.asarray(d)) / dist
            inside = np.clip((c - cosa) / (1 - cosa), 0, 1)
            inside = inside * inside * (3 - 2 * inside) * (0.35 + 0.65 * inside)
            acc += (inside / (0.25 + dist * dist) * (far / steps))[:, :, None] * np.asarray(col)[None, None, :]
    out = img + acc * density
    if motes:
        # dust in the beams: a few specks drifting up through them, each a pixel or two
        r = np.random.default_rng(seed + 77)
        n = 70
        base = r.random((n, 3)) * np.array([5.0, 2.6, 4.2]) + np.array([-2.5, 0.1, 0.2])
        ph = r.random(n) * 6.28
        scale = max(1, img.shape[1] // 320)
        for j in range(n):
            q = base[j] + np.array([0.12 * math.sin(t * 0.5 + ph[j]), 0.05 * t + 0.04 * math.sin(t * 0.8 + ph[j] * 2), 0.08 * math.cos(t * 0.4 + ph[j])])
            q[1] = 0.1 + (q[1] - 0.1) % 2.6
            lit = 0.0
            for pos, d, cosa, col in lamps:
                v = q - np.asarray(pos); dist = np.linalg.norm(v)
                c = float(v @ np.asarray(d)) / dist
                if c > cosa:
                    lit += (c - cosa) / (1 - cosa) / (0.4 + dist * dist) * float(np.mean(col))
            if lit <= 0.004:
                continue
            pr = project(s, q)
            if pr is None:
                continue
            x, y, dd = pr
            xi, yi = int(x), int(y)
            if 0 <= xi < img.shape[1] - scale and 0 <= yi < img.shape[0] - scale and dd < depth[yi, xi]:
                tw = 0.6 + 0.4 * math.sin(t * 3.0 + ph[j] * 5)
                out[yi:yi + scale, xi:xi + scale] += min(0.5, lit * 2.2) * tw * np.array([1.0, 0.9, 0.7])
    return out


def sparkle(img, x, y, size, strength, col=(1.0, 0.96, 0.85)):
    """A four-pointed glint at a pixel."""
    if strength <= 0:
        return img
    H, W = img.shape[:2]
    yy, xx = np.mgrid[0:H, 0:W]
    dx, dy = (xx - x) / size, (yy - y) / size
    core = np.exp(-(dx * dx + dy * dy) * 6)
    star = np.exp(-np.abs(dx) * 2.2 - dy * dy * 90) + np.exp(-np.abs(dy) * 2.2 - dx * dx * 90)
    return img + ((core + 0.7 * star) * strength)[:, :, None] * np.asarray(col)[None, None, :]


def rain(s, img, depth, t, amount=1.0, seed=7, fall=(0.8, -8.0, 0.3), count=2600, trail=0.5, faintest=0.28, tint=(0.62, 0.68, 0.78)):
    """Rain as streaks in the view's volume, hidden behind what stands nearer (as film 2's)."""
    if amount <= 0:
        return img
    H, W = img.shape[:2]
    r = np.random.default_rng(seed)
    n = int(count * amount)
    fw = s.target - s.eye; fw = fw / np.linalg.norm(fw)
    rt = np.cross(fw, s.up); rt = rt / np.linalg.norm(rt)
    up = np.cross(rt, fw)
    th = math.tan(math.radians(s.fov) / 2); asp = W / H
    # drops in a box before the eye, falling and wrapping
    box = np.array([8.0, 7.0, 9.0])
    p0 = r.random((n, 3)) * box
    v = np.asarray(fall, float)
    p = (p0 + v[None, :] * t) % box
    local = p - box * np.array([0.5, 0.5, 0.0]) + np.array([0, 0, 0.4])
    wpos = s.eye[None, :] + rt[None, :] * local[:, 0:1] + np.array([0, 1.0, 0])[None, :] * local[:, 1:2] + fw[None, :] * local[:, 2:3]
    w2 = wpos + v[None, :] * (trail / 15.0)
    layer = np.zeros((H, W))
    for a, b in zip(wpos, w2):
        va, vb = a - s.eye, b - s.eye
        za, zb = va @ fw, vb @ fw
        if za < 0.3 or zb < 0.3:
            continue
        xa, ya = (va @ rt / za / (th * asp) + 1) / 2 * W, (1 - va @ up / za / th) / 2 * H
        xb, yb = (vb @ rt / zb / (th * asp) + 1) / 2 * W, (1 - vb @ up / zb / th) / 2 * H
        br = min(1.0, 1.6 / za)
        if br < faintest:
            continue
        steps = int(max(abs(xb - xa), abs(yb - ya))) + 1
        for q in range(steps + 1):
            f = q / steps
            x, y = int(xa + (xb - xa) * f), int(ya + (yb - ya) * f)
            if 0 <= x < W and 0 <= y < H and depth[y, x] > za:
                layer[y, x] = max(layer[y, x], br * 0.5)
    return img * (1 - layer[:, :, None] * 0.3) + layer[:, :, None] * np.asarray(tint)[None, None, :] * 0.55


def post(s, rgb, depth, beams=(), glow=0.5, motes=False, t=0.0, rain=0.0, rain_seed=7, sparkles=(), rain_kw=None, grade=None, glint_at=None, glint=0.0, beam_density=0.05, **_):
    img = rgb
    sparkles = list(sparkles)
    if glint_at is not None and glint > 0:
        pr = project(s, glint_at)
        if pr is not None:
            sparkles.append((pr[0], pr[1], 14.0 * s.w / 640, glint * 0.9))
    if beams:
        img = globals()['beams'](s, img, depth, beams, t=t, motes=motes, density=beam_density)
    if glow:
        img = globals()['glow'](img, glow)
    for x, y, size, st in sparkles:
        img = sparkle(img, x, y, size, st)
    if rain:
        img = globals()['rain'](s, img, depth, t, rain, rain_seed, **(rain_kw or {}))
    if grade is not None:
        img = grade(img)
    return np.clip(img, 0, 1)
