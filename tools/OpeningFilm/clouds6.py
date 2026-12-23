"""Above the storm (the opening film's scene 5): a sea of cloud tops by moonlight, lightning inside it, and one ship's lights
coming down to it and turning back. Drawn here, not by the ray tracer: the cloud tops are a height field marched per pixel.

    clouds6.py <shot: above|try|back> <seconds into it> <out.png> [WxH]
"""
import math
import sys
import numpy as np

A = 1.7            # the cloud tops' height over their valleys
PERIOD = 7.0       # a big billow's size
_TEX = None


def _fbm_tex(n=512, seed=4):
    """A tiling field of billows 0..1 (n x n): smooth noise in octaves, its ridges turned into round tops."""
    r = np.random.default_rng(seed)
    out = np.zeros((n, n))
    amp, tot = 1.0, 0.0
    for o in range(6):
        k = 4 * 2 ** o
        g = r.random((k, k))
        # bicubic-ish: upsample by FFT-free tiling interpolation (smoothstep bilinear)
        x = np.arange(n) * k / n
        i0 = np.floor(x).astype(int); f = x - i0; f = f * f * (3 - 2 * f); i1 = (i0 + 1) % k
        rows = g[i0][:, i0] * (1 - f)[None, :] + g[i0][:, i1] * f[None, :]
        rows2 = g[i1][:, i0] * (1 - f)[None, :] + g[i1][:, i1] * f[None, :]
        layer = rows * (1 - f)[:, None] + rows2 * f[:, None]
        if o < 3:
            layer = 1 - np.abs(layer * 2 - 1) ** 1.6          # billows: round tops, creased valleys
        out += layer * amp; tot += amp; amp *= 0.5
    out /= tot
    out = (out - out.min()) / (out.max() - out.min())
    return out


def _sample(tex, u, v):
    n = tex.shape[0]
    x = (u % 1.0) * n; y = (v % 1.0) * n
    x0 = np.floor(x).astype(int) % n; y0 = np.floor(y).astype(int) % n
    fx = x - np.floor(x); fy = y - np.floor(y)
    x1 = (x0 + 1) % n; y1 = (y0 + 1) % n
    return (tex[y0, x0] * (1 - fx) + tex[y0, x1] * fx) * (1 - fy) + (tex[y1, x0] * (1 - fx) + tex[y1, x1] * fx) * fy


def height(x, z, t):
    """The cloud tops' height at a place and time: two fields drifting through each other."""
    global _TEX
    if _TEX is None:
        _TEX = (_fbm_tex(512, 4), _fbm_tex(512, 9))
    a = _sample(_TEX[0], (x + 0.22 * t) / (PERIOD * 4), (z + 0.05 * t) / (PERIOD * 4))
    b = _sample(_TEX[1], (x - 0.10 * t) / (PERIOD * 1.7) + 0.3, (z + 0.16 * t) / (PERIOD * 1.7))
    c = _sample(_TEX[1], (x + 0.3 * t) / (PERIOD * 0.55) + 0.7, (z - 0.12 * t) / (PERIOD * 0.55) + 0.2)
    h = 0.60 * a + 0.28 * b + 0.12 * c
    h = np.clip((h - 0.22) / 0.74, 0, 1)
    return A * (0.5 * h + 0.5 * h * h * (3 - 2 * h))


MOON = np.array([-0.50, 0.30, -0.81]); MOON = MOON / np.linalg.norm(MOON)


def _blur(img, sigma):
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


def render(eye, target, fov, t, size=(640, 400), flashes=(), ship=None, fade=1.0, stars=True):
    """One frame. flashes: [(x, z, strength, radius)] of lightning inside the cloud; ship: dict(pos, heading, lights 0..1,
    size) or None."""
    W, H = size
    eye = np.asarray(eye, float); target = np.asarray(target, float)
    fw = target - eye; fw /= np.linalg.norm(fw)
    rt = np.cross(fw, [0, 1, 0]); rt /= np.linalg.norm(rt)
    up = np.cross(rt, fw)
    th = math.tan(math.radians(fov) / 2); asp = W / H
    px = ((np.arange(W) + 0.5) / W * 2 - 1) * th * asp
    py = (1 - (np.arange(H) + 0.5) / H * 2) * th
    rd = fw[None, None, :] + rt[None, None, :] * px[None, :, None] + up[None, None, :] * py[:, None, None]
    rd /= np.linalg.norm(rd, axis=2, keepdims=True)
    dy = rd[:, :, 1]
    # ---- the sky: night blue, paler at the horizon; stars; the moon and its halo
    yy = np.clip(dy, 0, 1)
    zen = np.array([0.003, 0.006, 0.02]); hor = np.array([0.02, 0.036, 0.08])
    sky = zen[None, None, :] + (hor - zen)[None, None, :] * (np.exp(-yy * 5.5))[:, :, None]
    md = np.clip((rd @ MOON), -1, 1)
    ang = np.arccos(md)
    moon = (ang < 0.035).astype(float) * 1.0 + np.exp(-ang / 0.012) * 0.0
    sky = sky + (np.exp(-ang / 0.06) * 0.22 + np.exp(-ang / 0.35) * 0.06)[:, :, None] * np.array([0.75, 0.85, 1.0])[None, None, :]
    sky = sky * (1 - moon[:, :, None]) + moon[:, :, None] * np.array([0.92, 0.94, 0.88])[None, None, :] * (0.92 + 0.08 * np.cos(ang / 0.035 * 9))[:, :, None]
    if stars:
        az = np.arctan2(rd[:, :, 0], -rd[:, :, 2]); el = np.arcsin(np.clip(dy, -1, 1))
        cs = 0.02
        ix = np.floor(az / cs).astype(np.int64); iy = np.floor(el / cs).astype(np.int64)
        hsh = ((ix * 73856093) ^ (iy * 19349663)) & 0xffff
        on = hsh > 0xffff * 0.955
        jx = (ix + 0.2 + 0.6 * ((hsh >> 3) & 0xff) / 255.0) * cs; jy = (iy + 0.2 + 0.6 * ((hsh >> 7) & 0xff) / 255.0) * cs
        d2 = ((az - jx) * np.cos(el)) ** 2 + (el - jy) ** 2
        br = ((hsh & 0x3f) / 63.0) ** 2
        sky = sky + (on * br * np.exp(-d2 / (0.0013 ** 2)) * (dy > 0.02))[:, :, None] * np.array([0.8, 0.86, 1.0])[None, None, :] * 0.8
    img = sky.copy()
    depth = np.full((H, W), 1e9)
    # ---- the cloud tops: marched from where a ray comes under their highest to where it would reach their lowest
    down = dy < -1e-4
    t0 = np.where(down, (eye[1] - A) / np.maximum(-dy, 1e-4), 0.0); t0 = np.maximum(t0, 0.0)
    t1 = np.where(down, eye[1] / np.maximum(-dy, 1e-4), 0.0)
    FAR = 140.0
    t1 = np.minimum(t1, FAR)
    N = 72
    hit = np.zeros((H, W), bool); th_ = np.zeros((H, W))
    prev_t = t0.copy(); prev_g = np.full((H, W), 1.0)
    for k in range(1, N + 1):
        f = (k / N) ** 1.6
        tt = t0 + (t1 - t0) * f
        x = eye[0] + rd[:, :, 0] * tt; y = eye[1] + dy * tt; z = eye[2] + rd[:, :, 2] * tt
        g = y - height(x, z, t)
        new = down & ~hit & (g < 0) & (t1 > t0)
        if new.any():
            w = prev_g / np.maximum(prev_g - g, 1e-6)
            th_ = np.where(new, prev_t + (tt - prev_t) * np.clip(w, 0, 1), th_)
            hit |= new
        prev_t = np.where(hit, prev_t, tt); prev_g = np.where(hit, prev_g, g)
    far_hit = down & ~hit                       # (the far cloud deck, past the march: flat with the haze)
    th_ = np.where(far_hit, np.minimum(eye[1] / np.maximum(-dy, 1e-4), 400.0), th_)
    cl = hit | far_hit
    x = eye[0] + rd[:, :, 0] * th_; z = eye[2] + rd[:, :, 2] * th_
    e = 0.06 + th_ * 0.004
    h0 = height(x, z, t)
    hx = height(x + e, z, t); hz = height(x, z + e, t)
    n = np.stack([-(hx - h0) / e, np.ones_like(h0), -(hz - h0) / e], -1)
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    ndl = np.clip(n @ MOON, -1, 1)
    occ = 0.35 + 0.65 * np.clip(h0 / A, 0, 1) ** 0.8             # the valleys are darker
    lit = np.clip(ndl * 0.62 + 0.38, 0, 1) ** 1.1
    # a shadow's worth: is the way to the moon clear of the next billow?
    sh = np.ones_like(h0)
    for d_ in (0.5, 1.1, 2.0, 3.2):
        sh = np.minimum(sh, np.clip((h0 + MOON[1] * d_ + 0.16 - height(x + MOON[0] * d_, z + MOON[2] * d_, t)) / 0.5, 0, 1))
    base = np.array([0.42, 0.52, 0.74])
    col = base[None, None, :] * (lit * (0.10 + 0.90 * sh) * (0.5 + 0.5 * occ) * 0.42 + 0.022 * occ)[:, :, None] + np.array([0.002, 0.004, 0.010])[None, None, :]
    detail = np.clip(0.55 + 3.0 * (hx - h0) / e * 0.2 + 3.0 * (hz - h0) / e * 0.2, 0.15, 1.3)
    # lightning inside: the cloud glows from within, most where it is thin (its valleys)
    for fx, fz, st, rad in flashes:
        d2 = (x - fx) ** 2 + (z - fz) ** 2
        gl = 0.6 * st * np.exp(-d2 / (rad * rad * 0.5)) * (1.15 - 0.95 * np.clip(h0 / A, 0, 1)) * detail
        col = col + gl[:, :, None] * np.array([0.62, 0.72, 1.0])[None, None, :]
    if ship is not None and ship.get('glow', 0) > 0:
        sp = np.asarray(ship['pos'], float)
        v = sp[None, None, :] - np.stack([x, h0, z], -1)
        d2 = (v ** 2).sum(2)
        ndl2 = np.clip((n * v).sum(2) / np.sqrt(d2 + 1e-6), 0, 1)
        col = col + (ship['glow'] * (0.3 + 0.7 * ndl2) / (0.6 + d2 * 0.9))[:, :, None] * np.array([1.0, 0.82, 0.5])[None, None, :]
    fog = 1 - np.exp(-th_ * 0.016)
    hz_col = np.array([0.02, 0.036, 0.08])
    col = col * (1 - fog)[:, :, None] + hz_col[None, None, :] * fog[:, :, None]
    # (clouds have no hard edges: the near ones softened a little)
    soft = _blur(col, 1.3 * W / 640)
    wsoft = np.clip(1.2 - th_ / 30.0, 0.35, 1.0)[:, :, None]
    col = col * (1 - wsoft) + soft * wsoft
    img = np.where(cl[:, :, None], col, img)
    depth = np.where(cl, th_, depth)
    # ---- the ship: a dark hull, a ring of lights chasing round its rim, a lamp under it
    if ship is not None:
        img = draw_ship(img, depth, eye, fw, rt, up, th, asp, ship, t)
    img = img * fade
    # tone: a soft shoulder, sRGB
    img = 1 - np.exp(-img * 2.3)
    return np.clip(img, 0, 1) ** (1 / 2.2)


def draw_ship(img, depth, eye, fw, rt, up, th, asp, ship, t):
    H, W = img.shape[:2]
    sp = np.asarray(ship['pos'], float); R = ship.get('size', 0.5); lights = ship.get('lights', 1.0)
    tilt = math.radians(ship.get('tilt', 0.0))
    yy, xx = np.mgrid[0:H, 0:W]

    def proj(p):
        v = p - eye; zc = v @ fw
        return ((v @ rt) / zc / (th * asp) + 1) / 2 * W, (1 - (v @ up) / zc / th) / 2 * H, zc
    cx, cy, zc = proj(sp)
    if zc <= 0.1:
        return img
    dist = np.linalg.norm(sp - eye)
    pr = R / zc / th * H / 2                    # the hull's radius on the picture
    # how much of it the cloud hides: the cloud nearer than the ship along its pixels
    xi, yi = int(np.clip(cx, 0, W - 1)), int(np.clip(cy, 0, H - 1))
    x0, x1, y0, y1 = max(0, int(cx - pr)), min(W, int(cx + pr) + 1), max(0, int(cy - pr * 0.5)), min(H, int(cy + pr * 0.5) + 1)
    hidden = float((depth[y0:y1, x0:x1] < dist).mean()) if x1 > x0 and y1 > y0 else (1.0 if depth[yi, xi] < dist else 0.0)
    vis = 1 - hidden
    # the hull: seen from a little above or below, an ellipse; darker than the sky
    el = (sp[1] - eye[1]) / dist
    sq = max(0.16, abs(el) * 0.9 + 0.14)
    ca, sa = math.cos(tilt), math.sin(tilt)
    dx, dy = (xx - cx), (yy - cy)
    ux, uy = dx * ca + dy * sa, -dx * sa + dy * ca
    e = (ux / pr) ** 2 + (uy / (pr * sq)) ** 2
    hull = np.clip((1.0 - e) * pr * 0.5, 0, 1) * vis
    dome = np.clip((1.0 - ((ux / (pr * 0.42)) ** 2 + ((uy + pr * sq * 0.55) / (pr * 0.36)) ** 2)) * pr * 0.4, 0, 1) * vis
    hull = np.maximum(hull, dome)
    img = img * (1 - hull[:, :, None] * 0.93) + hull[:, :, None] * np.array([0.012, 0.016, 0.028])[None, None, :]
    # a faint moonlit edge along its top
    rim = np.clip(1 - np.abs(e - 0.82) * 5, 0, 1) * (uy < 0) * vis * 0.10
    img = img + rim[:, :, None] * np.array([0.5, 0.6, 0.8])[None, None, :]
    add = np.zeros((H, W))
    warm = np.zeros((H, W))
    n = 12
    for k in range(n):
        a = k / n * 2 * math.pi
        lx, ly = math.cos(a) * pr * 0.93, math.sin(a) * pr * sq * 0.93
        px_, py_ = cx + lx * ca - ly * sa, cy + lx * sa + ly * ca
        chase = 0.45 + 0.55 * max(0.0, math.cos(a - t * 5.0)) ** 3
        front = 1.0 if math.sin(a) > -0.25 else 0.35          # (those on its far side dimmer)
        s = max(0.9, pr * 0.045)
        b = lights * chase * front
        g = np.exp(-((xx - px_) ** 2 + (yy - py_) ** 2) / (2 * s * s))
        add += g * b * (0.25 + 0.75 * vis) + np.exp(-((xx - px_) ** 2 + (yy - py_) ** 2) / (2 * (s * 3.5) ** 2)) * b * 0.16
    # the lamp under it, and its light in the cloud when it is in it
    bl = lights * ship.get('lamp', 1.0)
    s2 = max(1.5, pr * 0.16)
    by = cy + pr * sq * 0.5
    warm += np.exp(-((xx - cx) ** 2 + (yy - by) ** 2) / (2 * s2 * s2)) * bl * (0.3 + 0.7 * vis)
    warm += np.exp(-((xx - cx) ** 2 + (yy - by) ** 2) / (2 * (pr * 1.3) ** 2)) * bl * 0.22 * (0.4 + 0.6 * hidden)
    img = img + add[:, :, None] * np.array([0.75, 0.9, 1.0])[None, None, :] * 1.1 + warm[:, :, None] * np.array([1.0, 0.8, 0.45])[None, None, :] * 0.9
    return img


def ease(x):
    x = min(1.0, max(0.0, x)); return x * x * (3 - 2 * x)


def lerp(a, b, f):
    return np.asarray(a, float) + (np.asarray(b, float) - np.asarray(a, float)) * f


def path(u, pts):
    if u <= pts[0][0]:
        return np.asarray(pts[0][1], float)
    for (a, p), (b, q) in zip(pts, pts[1:]):
        if u <= b:
            return lerp(p, q, ease((u - a) / (b - a)))
    return np.asarray(pts[-1][1], float)


# The three shots, on one clock (seconds from the scene's start, 57.4 s into the film): the ship's way down and back.
T_TRY, T_BACK, T_END = 2.0, 6.0, 8.2
# lightning: (time, x, z, strength, radius): under the ship as it tries (the timpani's roll, 2.6 .. 6.2), flickering on after
STRIKES = [(2.75, 3.0, -17.0, 0.9, 3.5), (3.25, -1.5, -13.0, 1.5, 4.5), (3.4, -1.0, -13.5, 0.8, 4.0), (4.05, 1.5, -15.5, 2.0, 5.5), (4.2, 1.2, -15.0, 1.1, 5.0),
           (4.85, -3.5, -16.5, 1.3, 4.5), (5.3, 0.5, -14.0, 2.2, 6.0), (5.45, 0.8, -14.5, 1.0, 5.0), (6.3, -6.0, -24.0, 0.9, 6.0), (7.1, 7.0, -30.0, 0.8, 7.0), (7.7, -2.0, -22.0, 0.6, 5.0),
           (0.9, -14.0, -46.0, 0.5, 8.0), (1.6, 12.0, -52.0, 0.4, 8.0)]
SHIP_AT = (0.3, 0.0, -14.5)        # where it tries the clouds


def flashes_at(c):
    out = []
    for ts, x, z, st, rad in STRIKES:
        d = c - ts
        if -0.01 <= d < 0.5:
            k = int(round(d * 15))
            f = {0: 1.0, 1: 0.35, 2: 0.8, 3: 0.3}.get(k, max(0.0, 0.22 - 0.05 * (k - 4)))
            if f > 0:
                out.append((x, z, st * f, rad))
    return out


def ship_at(c):
    """The ship on the scene's clock: down out of the high dark to the cloud tops, into them, held there shaking in the
    lightning, then up and away."""
    x0, _, z0 = SHIP_AT
    p = path(c, [(0.0, (x0 + 7.5, 6.2, z0 - 16.0)), (2.4, (x0 + 0.6, 2.6, z0 - 0.6)), (3.3, (x0, 1.7, z0)), (4.0, (x0 - 0.05, 1.15, z0 + 0.1)),
                 (5.3, (x0 + 0.05, 1.1, z0 + 0.1)), (6.1, (x0 - 0.5, 2.2, z0 - 0.8)), (T_END, (x0 - 9.0, 6.5, z0 - 19.0))])
    shake = 0.0
    for ts, *_ in STRIKES[:8]:
        d = c - ts
        if 0 <= d < 0.45:
            shake = max(shake, 1 - d / 0.45)
    p = p + np.array([math.sin(c * 47.0), 0.6 * math.sin(c * 61.0 + 1.0), 0.0]) * 0.035 * shake
    tilt = 7.0 * math.sin(c * 2.2) * (1 if 3.0 < c < 6.0 else 0.3) + 10 * shake * math.sin(c * 33.0)
    lights = 1.0 - 0.45 * shake * (0.5 + 0.5 * math.sin(c * 90.0))
    return dict(pos=p, size=0.95, tilt=tilt, lights=lights, glow=0.22 * lights, lamp=1.0)


def shot(name, u, size=(640, 400)):
    """A frame of one of the scene's three shots, u seconds into it."""
    c = {'above': 0.0, 'try': T_TRY, 'back': T_BACK}[name] + u
    ship = ship_at(c)
    fl = flashes_at(c)
    if name == 'above':
        # wide, drifting forward over the tops: the moon, and far off to the right a cluster of lights coming down
        eye = lerp((0.0, 3.3, 6.0), (0.0, 3.15, 4.8), u / T_TRY)
        return render(eye, eye + np.array([0.02, -0.06, -1.0]), 50, c, size, fl, ship)
    if name == 'try':
        # a long lens on the ship as it goes in: the cloud lit from inside under it
        eye = lerp((-2.6, 2.75, -5.6), (-2.2, 2.6, -6.6), u / (T_BACK - T_TRY))
        tg = lerp(np.asarray(ship_at(T_TRY + 1.3)['pos']) + np.array([0, 0.45, 0]), np.asarray(SHIP_AT) + np.array([0, 0.8, 0]), ease(u / 1.4))
        return render(eye, tg, 30, c, size, fl, ship)
    # back: wide again, it climbs away; the storm flickers on under it
    eye = lerp((1.2, 3.3, -2.0), (1.5, 3.7, -1.2), u / (T_END - T_BACK))
    tg = lerp(np.asarray(SHIP_AT) + np.array([-0.5, 1.4, -1.0]), np.asarray(SHIP_AT) + np.array([-3.5, 2.6, -6.0]), ease(u / (T_END - T_BACK)))
    return render(eye, tg, 44, c, size, fl, ship)


if __name__ == '__main__':
    from PIL import Image
    name, u, out = sys.argv[1], float(sys.argv[2]), sys.argv[3]
    size = tuple(int(v) for v in sys.argv[4].split('x')) if len(sys.argv) > 4 else (640, 400)
    Image.fromarray((shot(name, u, size) * 255 + 0.5).astype(np.uint8)).save(out)
