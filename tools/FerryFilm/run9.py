"""A run on the ground, for the last film (film9.py): where each foot lands, stands and leaves, and the hips over them.

A runner is given the way its body goes over the ground (a place at each time); the steps follow from the ground's speed. A foot
that is down stands still in the world: it lands a little ahead of the hips, heel first, lies flat, and rolls over its toe as
the hips pass on (models9.planted_ankle: rolling, no slip); between two landings it folds up behind, comes through under the
body with the knee lifted and reaches forward. At speed both feet are off the ground between a foot's leaving and the other's
landing; the hips fall on to each landing and rise off it. A run can begin from two standing feet (the first step short) and
end on two (the last steps short, the feet side by side).

    Run(leg, path, t0, t1, hip_h, ...).at(t) -> the hips' place, the way he faces, each foot (ankle, forward, up), the step's
                                                phase and the run's vigour
"""
import math
import numpy as np
import models9 as M9

UP = np.array([0.0, 1.0, 0.0])
DT = 1.0 / 240


def hermite(x, xs, ps, m0=None, m1=None):
    """A smooth curve through ps at xs (Catmull-Rom over uneven xs); m0, m1: its slope at the two ends (None: from rest)."""
    ps = [np.asarray(p, float) for p in ps]
    if x <= xs[0]:
        return ps[0] + (m0 if m0 is not None else 0.0) * (x - xs[0])
    if x >= xs[-1]:
        return ps[-1] + (m1 if m1 is not None else 0.0) * (x - xs[-1])
    k = max(j for j in range(len(xs) - 1) if xs[j] <= x)
    x0, x1 = xs[k], xs[k + 1]
    p1, p2 = ps[k], ps[k + 1]
    if k > 0:
        a = (p2 - ps[k - 1]) / (x1 - xs[k - 1])
    else:
        a = np.zeros_like(p1) if m0 is None else np.asarray(m0, float)
    if k + 2 < len(xs):
        b = (ps[k + 2] - p1) / (xs[k + 2] - x0)
    else:
        b = np.zeros_like(p1) if m1 is None else np.asarray(m1, float)
    d = x1 - x0; u = (x - x0) / d
    return (2 * u ** 3 - 3 * u ** 2 + 1) * p1 + (u ** 3 - 2 * u ** 2 + u) * d * a + (-2 * u ** 3 + 3 * u ** 2) * p2 + (u ** 3 - u ** 2) * d * b


def smooth(x):
    x = min(1.0, max(0.0, x)); return x * x * (3 - 2 * x)


class Run:
    def __init__(self, leg, path, t0, t1, hip_h, ground, feet0=None, first='l', cadence=None, phase0=0.0, last_td=None, last_lift=None,
                 stop=None, width=0.055, ahead=None, behind=0.34, vig=1.0, toe_out=4.0, shift=None, yfix=None, go=None, swing_ext=None,
                 lift0=None, sink=0.008, bob=1.0, fold=1.0):
        """leg: models9's measures. path(t) -> ((x, z), the way's heading (x, z)): the place on the ground under the hips.
        ground(x, z) -> its height. feet0: {'l': (place under the heel, the way the foot points (x, z)), 'r': ...}: standing at t0
        (None: already running); first: the foot that steps first; go: when the first foot leaves the ground. cadence(v): steps
        a second at a ground speed. last_td / last_lift: the last landing's time and its leaving (a leap follows: its foot is the
        other's affair after). stop: (time, {'l': (heel place, way), 'r': ...}): the run ends standing there. shift(t) -> the hips'
        (forward, up) off their plain place (weight going back before a start). yfix: (ta, tlow, ylow, tb, yb, vyb): the hips'
        height over the ground from ta to tb, down to ylow and up to yb rising at vyb (the crouch and spring of a leap).
        swing_ext(key, t, t_lift, ankle, vel, pitch) -> (ankle, way, pitch) of a foot after its last leaving."""
        self.leg, self.path, self.t0, self.t1, self.hip_h, self.ground = leg, path, t0, t1, hip_h, ground
        self.width, self.behind, self.vig, self.toe_out = width, behind, vig, toe_out
        self.ahead = ahead or (lambda v: 0.05 + 0.02 * min(v, 4.0))
        self.cadence = cadence or (lambda v: 2.45 + 0.15 * min(v, 5.0))
        self.shift, self.yfix, self.swing_ext, self.sink, self.bob, self.fold = shift, yfix, swing_ext, sink, bob, fold
        self.scale = (leg['l1'] + leg['l2']) / 0.495
        self.warm = feet0 is None
        pre = 1.2 if self.warm else 0.0
        self.ta = t0 - pre
        n = int(round((t1 + 0.6 - self.ta) / DT)) + 1
        self.ts = self.ta + np.arange(n) * DT
        pts = np.array([self._path(t)[0] for t in self.ts])
        way = np.array([self._path(t)[1] for t in self.ts])
        vel = np.gradient(pts, DT, axis=0)
        # (the speed evened over a tenth of a second: a step's length does not follow a wobble of the way)
        ker = np.ones(25) / 25.0
        vel = np.stack([np.convolve(np.pad(vel[:, j], 12, mode='edge'), ker, mode='valid') for j in range(2)], 1)
        spd = np.linalg.norm(vel, axis=1)
        w = np.clip(spd / 0.6, 0, 1)[:, None]
        hd = way * (1 - w) + vel / np.maximum(spd, 1e-6)[:, None] * w
        hd /= np.linalg.norm(hd, axis=1)[:, None]
        self.pts, self.vel, self.spd, self.hd = pts, vel, spd, hd
        gy = np.array([ground(p[0], p[1]) for p in pts[::24]])
        gy = np.interp(np.arange(n), np.arange(len(gy)) * 24, gy)
        ker = np.ones(97) / 97.0
        self.gy = np.convolve(np.pad(gy, 48, mode='edge'), ker, mode='valid')
        # the steps: a landing each time the phase passes a whole number
        t_go = (go if go is not None else t0) if not self.warm else self.ta
        f = np.array([self.cadence(v) for v in spd])
        f[self.ts < t_go] = 0.0
        ph = np.concatenate([[0.0], np.cumsum((f[1:] + f[:-1]) / 2 * DT)]) + phase0
        t_end = last_td if last_td is not None else (stop[0] - 0.30 if stop else t1 + 0.5)
        if last_td is not None:           # (a whole number of steps up to the last landing: the cadence a little faster or slower)
            pe = float(np.interp(last_td, self.ts, ph))
            ph = ph * (round(pe) / pe)
        tds = []
        k = 1
        while True:
            if ph[-1] < k:
                break
            t = float(np.interp(k, ph, self.ts))
            if t > t_end + 1e-6:
                break
            tds.append(t); k += 1
        sides = ['l', 'r']
        i0 = sides.index(first)
        # the plants of each foot: [landing, leaving, heel place (x, y, z), way (x, z)]
        self.plants = {'l': [], 'r': []}
        if feet0:
            for key in sides:
                p, g = feet0[key]
                self.plants[key].append(self._plant(-1e9, p, g))
        self.steps = []                 # (landing time, foot)
        for j, t in enumerate(tds):
            key = sides[(i0 + j) % 2]
            sgn = -1 if key == 'l' else 1
            i = self._i(t)
            h = hd[i]; right = np.array([h[1], -h[0]])
            v = spd[i]
            p = pts[i] + h * self.ahead(v) * self.scale + right * sgn * self.width
            a = math.radians(sgn * -self.toe_out)          # (toes a little out)
            g = np.array([h[0] * math.cos(a) - h[1] * math.sin(a), h[0] * math.sin(a) + h[1] * math.cos(a)])
            self.plants[key].append(self._plant(t, p, g))
            self.steps.append((t, key))
        if stop:                        # the two last landings: the feet side by side where he stands
            ts_, ends = stop
            last = self.steps[-1][1] if self.steps else sides[1 - i0]
            other = 'r' if last == 'l' else 'l'
            t_prev = self.steps[-1][0] if self.steps else t0
            ta_ = max(t_prev + 0.22, ts_ - 0.26)
            for t, key in ((ta_, other), (max(ts_, ta_ + 0.24), last)):
                p, g = ends[key]
                self.plants[key].append(self._plant(t, p, g))
                self.steps.append((t, key))
        # when each plant is left: as the hips have passed it by `behind`, and before the other foot lands by a flight that grows with the speed
        allp = sorted([(pl[0], key, n_) for key in sides for n_, pl in enumerate(self.plants[key])])
        for idx, (t, key, n_) in enumerate(allp):
            pl = self.plants[key][n_]
            nxt_same = self.plants[key][n_ + 1][0] if n_ + 1 < len(self.plants[key]) else None
            nxt_other = next((tt for tt, kk, _ in allp[idx + 1:] if kk != key and tt > -1e8), None)
            if last_td is not None and abs(t - last_td) < 1e-6:
                pl[1] = last_lift                      # (the foot he leaps from)
                continue
            if nxt_same is None and stop:
                pl[1] = 1e9                            # (he stands on it)
                continue
            if True:
                # by the hips' passing
                lo = max(t, self.ta)
                g = pl[3]
                tt = lo
                i = self._i(lo)
                lim = self.behind * self.scale
                while i < len(self.ts) - 1 and (self.pts[i] - pl[2][[0, 2]]) @ g < lim:
                    i += 1
                t_pass = self.ts[i] if i < len(self.ts) - 1 else 1e9
                if t <= -1e8:           # a standing foot: the first leaves when told, the other as its turn comes
                    if key == first:
                        t_pass = min(t_pass, lift0 if lift0 is not None else t_go + 0.04)
                if nxt_other is not None:
                    step_t = (nxt_other - max(t, nxt_other - 0.5))
                    v = self.spd[self._i(nxt_other)]
                    fl = min(0.34, max(-0.14, 0.07 + 0.11 * (v - 1.6)))
                    t_pass = min(t_pass, nxt_other - fl * step_t)
                if nxt_same is not None:
                    t_pass = min(t_pass, nxt_same - 0.13)
                pl[1] = t_pass
        # the phase: whole at each landing (before the first, as if a step had gone before)
        st = [s_[0] for s_ in self.steps]
        if len(st) >= 2:
            st = [st[0] - (st[1] - st[0])] + st + [st[-1] + (st[-1] - st[-2])]
        elif len(st) == 1:
            st = [st[0] - 0.35, st[0], st[0] + 0.35]
        else:
            st = [t0 - 0.35, t0]
        self.st = st
        self.sig0 = (-1 if (self.steps[0][1] if self.steps else first) == 'l' else 1)

    # ------------------------------------------------------------
    def _plant(self, t, p, g):
        """A landing: [when, when it is left, the place under the heel, the way the foot points, the ground's slope along the foot
        (degrees: + uphill)]."""
        g = np.asarray(g, float) / np.linalg.norm(g)
        L = self.leg['toe'][0] - self.leg['heel'][0]
        yh = self.ground(p[0], p[1]); yt = self.ground(p[0] + g[0] * L, p[1] + g[1] * L)
        return [t, None, np.array([p[0], yh, p[1]]), g, max(-22.0, min(22.0, math.degrees(math.atan2(yt - yh, L))))]

    def _on(self, pl, g3, a):
        """The ankle of a foot standing on a plant, its heel up by a (on sloping ground the whole of it tipped with the slope),
        and the foot's pitch from the level."""
        ank = M9.planted_ankle(self.leg, pl[2], g3, a)
        sl = math.radians(pl[4])
        if sl:
            d = ank - pl[2]
            x, y = float(d @ g3), d[1]
            side = d - g3 * x - UP * y
            ank = pl[2] + g3 * (x * math.cos(sl) - y * math.sin(sl)) + UP * (x * math.sin(sl) + y * math.cos(sl)) + side
        return ank, a - pl[4]

    def _path(self, t):
        if self.warm and t < self.t0:            # (before the shot: as it goes at its start)
            p0, w0 = self.path(self.t0); p1, _ = self.path(self.t0 + 0.02)
            v = (np.asarray(p1, float) - np.asarray(p0, float)) / 0.02
            return np.asarray(p0, float) + v * (t - self.t0), np.asarray(w0, float)
        if t > self.t1:
            p0, w0 = self.path(self.t1); p1, _ = self.path(self.t1 - 0.02)
            v = (np.asarray(p0, float) - np.asarray(p1, float)) / 0.02
            return np.asarray(p0, float) + v * (t - self.t1), np.asarray(w0, float)
        p, w = self.path(t)
        return np.asarray(p, float), np.asarray(w, float)

    def _i(self, t):
        return int(min(len(self.ts) - 1, max(0, round((t - self.ta) / DT))))

    def _lin(self, arr, t):
        x = (t - self.ta) / DT
        i = int(min(len(self.ts) - 2, max(0, math.floor(x)))); f = min(1.0, max(0.0, x - i))
        return arr[i] * (1 - f) + arr[i + 1] * f

    def phase(self, t):
        """The steps' phase: k at the k-th landing, even between."""
        return float(np.interp(t, self.st, np.arange(len(self.st)) - 1.0))

    def body(self, t):
        """The hips' middle (world), the way he faces (x, z), the ground's speed, the vigour of the run (0 standing .. 1)."""
        p = self._lin(self.pts, t); h = self._lin(self.hd, t); h = h / np.linalg.norm(h)
        v = float(self._lin(self.spd, t))
        gy = float(self._lin(self.gy, t))
        ph = self.phase(t)
        u = ph - math.floor(ph)
        q = smooth(v / 3.0)
        amp = min(0.024, 0.008 * v) * self.bob
        y = self.hip_h - self.sink * smooth(v / 2.0) - amp * math.cos(2 * math.pi * (u - 0.15))
        fwd = 0.0
        if self.shift:
            dz, dy = self.shift(t)
            fwd += dz; y += dy
        if self.yfix:
            ta, tl, yl, tb, yb, vyb = self.yfix
            if ta <= t <= tb:
                if not hasattr(self, '_yfix0'):
                    self._yfix0 = None
                    y0 = self.body(ta)[0][1] - float(self._lin(self.gy, ta))
                    y1 = self.body(ta - 0.01)[0][1] - float(self._lin(self.gy, ta - 0.01))
                    self._yfix0 = (y0, (y0 - y1) / 0.01)
                if self._yfix0 is not None:
                    y0, vy0 = self._yfix0
                    y = float(hermite(t, [ta, tl, tb], [np.array([y0]), np.array([yl]), np.array([yb])], np.array([vy0]), np.array([vyb]))[0])
        # (a little toward the foot that stands)
        k = int(math.floor(ph))
        sig = self.sig0 * (1 if k % 2 == 0 else -1)
        right = np.array([h[1], -h[0]])
        lat = 0.012 * q * sig * math.sin(math.pi * u)
        pos = np.array([p[0] + h[0] * fwd + right[0] * lat, gy + y, p[1] + h[1] * fwd + right[1] * lat])
        return pos, h, v, q

    def _planted(self, key, pl, t):
        """A standing foot at time t: (ankle, way (x, 0, z), pitch)."""
        pos, h, v, q = self.body(t)
        g3 = np.array([pl[3][0], 0.0, pl[3][1]])
        x = float((pos - pl[2]) @ g3)                      # the hips past the heel's place
        sc = self.scale
        a = 0.0
        if pl[0] > -1e8:
            a = -11.0 * smooth((-x - 0.025 * sc) / (0.07 * sc)) * min(1.0, v / 2.0)
        if x > 0.05 * sc:
            a = max(a, 58.0 * smooth((x - 0.05 * sc) / (self.behind * sc - 0.05 * sc)) ** 1.25)
        if pl[1] < 1e8:
            a = max(a, 26.0 * smooth((t - (pl[1] - 0.09)) / 0.09))
        sgn = -1 if key == 'l' else 1
        hip = pos + np.array([h[1], 0, -h[0]]) * sgn * self.leg['hip_w']
        lim = (self.leg['l1'] + self.leg['l2']) * 0.992
        far = lambda b_: np.linalg.norm(self._on(pl, g3, b_)[0] - hip) > lim
        if far(a) and a >= 0:                              # (the heel higher until the leg reaches)
            lo = hi = a
            while hi < 84 and far(hi):
                lo = hi; hi += 3.0
            for _ in range(14):
                mid = (lo + hi) / 2
                if far(mid):
                    lo = mid
                else:
                    hi = mid
            a = hi
        ank, a = self._on(pl, g3, a)
        return ank, g3, a

    def _rel(self, t, world):
        """A place (world) in the runner's own frame on the ground at time t: (across, up, forward)."""
        p = self._lin(self.pts, t); h = self._lin(self.hd, t); h = h / np.linalg.norm(h)
        gy = float(self._lin(self.gy, t))
        d = np.asarray(world, float) - np.array([p[0], gy, p[1]])
        return np.array([d[0] * h[1] - d[2] * h[0], d[1], d[0] * h[0] + d[2] * h[1]])

    def _world(self, t, rel):
        p = self._lin(self.pts, t); h = self._lin(self.hd, t); h = h / np.linalg.norm(h)
        gy = float(self._lin(self.gy, t))
        return np.array([p[0] + h[1] * rel[0] + h[0] * rel[2], gy + rel[1], p[1] - h[0] * rel[0] + h[1] * rel[2]])

    def foot(self, key, t):
        """A foot at time t: (ankle, way, pitch, down?)."""
        pls = self.plants[key]
        cur = None
        for n_, pl in enumerate(pls):
            if pl[0] <= t:
                cur = n_
        if cur is not None and t <= pls[cur][1]:
            ank, g3, a = self._planted(key, pls[cur], t)
            return ank, g3, a, True
        if cur is None:                     # (before its first landing, already running: as if it had left a plant a step ago)
            nxt = pls[0]
            T1 = nxt[0]
            L0 = T1 - 0.25
            a1, g1, p1 = self._planted(key, nxt, T1)
            r1 = self._rel(T1, a1)
            r0 = np.array([r1[0], 0.16 * self.scale, -self.behind * self.scale])
            return self._swing(key, t, L0, T1, r0, 50.0, None, r1, p1, self._rel(T1 + 0.004, self._planted(key, nxt, T1 + 0.004)[0]), g1, g1)
        pl = pls[cur]
        L0 = pl[1]
        a0, g0, p0 = self._planted(key, pl, L0)
        if cur + 1 >= len(pls):
            e = 0.004
            vel = (a0 - self._planted(key, pl, L0 - e)[0]) / e
            if self.swing_ext:
                ank, g3, a = self.swing_ext(key, t, L0, a0, vel, p0, g0)
                return ank, g3, a, False
            return a0 + vel * 0.0, g0, p0, False
        nxt = pls[cur + 1]
        T1 = nxt[0]
        a1, g1, p1 = self._planted(key, nxt, T1)
        e = 0.004
        r0 = self._rel(L0, a0); r0b = self._rel(L0 - e, self._planted(key, pl, L0 - e)[0])
        r1 = self._rel(T1, a1); r1b = self._rel(T1 + e, self._planted(key, nxt, T1 + e)[0])
        return self._swing(key, t, L0, T1, r0, p0, r0b, r1, p1, r1b, g0, g1)

    def _swing(self, key, t, L0, T1, r0, p0, r0b, r1, p1, r1b, g0, g1):
        dur = T1 - L0
        w = min(1.0, max(0.0, (t - L0) / dur))
        e = 0.004
        # (a foot leaves the ground and meets it with a snatch: a third of the ground's speed carried into the swing, or the
        #  curve would throw it far out behind and before)
        m0 = (r0 - r0b) / e * dur * 0.3 if r0b is not None else None
        m1 = (r1b - r1) / e * dur * 0.3
        v = float(self._lin(self.spd, (L0 + T1) / 2))
        q = smooth((v - 0.5) / 2.6) * self.vig
        sc = self.scale
        hh = self.hip_h - 0.03
        # (folded up behind as the other foot comes down, under the body and the knee coming through as it stands, the knee high in
        #  front as it leaves the ground, then the shin swung out and the foot brought back on to the ground)
        full = [(0.20, np.array([0, hh - 0.14 * sc * self.fold, -0.27 * sc])), (0.41, np.array([0, hh - 0.25 * sc, -0.10 * sc])),
                (0.60, np.array([0, hh - 0.275 * sc + 0.04 * sc * (self.fold - 1), 0.16 * sc])), (0.82, np.array([0, hh - 0.385 * sc, 0.25 * sc]))]
        ws, ps = [0.0], [r0]
        for wk, fk in full:
            low = r0 + (r1 - r0) * wk + np.array([0, 0.05 * math.sin(math.pi * wk), 0])
            k_ = low + (fk - low) * q
            k_[0] = r0[0] + (r1[0] - r0[0]) * smooth(wk)
            ws.append(wk); ps.append(k_)
        ws.append(1.0); ps.append(r1)
        rel = hermite(w, ws, ps, m0, m1)
        ank = self._world(t, rel)
        pk = [p0, p0 + (100.0 * self.fold - p0) * q + (18 - p0) * (1 - q) * 0.5, 80.0 * q + 10 * (1 - q), 28.0 * q + 4 * (1 - q), -6.0 * q, p1]
        a = float(hermite(w, ws, [np.array([x]) for x in pk])[0])
        g = g0 * (1 - smooth(w)) + g1 * smooth(w); g = g / np.linalg.norm(g)
        # (never under the ground)
        f, u = M9.foot_axes(g, a)
        low, _, _ = M9.sole_low(self.leg, ank, f, u)
        gy = self.ground(low[0], low[2])
        if low[1] < gy + 0.004 * math.sin(math.pi * w):
            ank = ank + UP * (gy + 0.004 * math.sin(math.pi * w) - low[1])
        return ank, g, a, False

    def at(self, t):
        pos, h, v, q = self.body(t)
        ph = self.phase(t)
        out = dict(pelvis=pos, heading=h, speed=v, q=q, phase=ph, sig0=self.sig0, feet={}, down={}, pitch={})
        for key in ('l', 'r'):
            ank, g, a, down = self.foot(key, t)
            f, u = M9.foot_axes(g, a)
            out['feet'][key] = (ank, f, u); out['down'][key] = down; out['pitch'][key] = a
        return out
