"""The last film (ENDLB), played once after the credits in the place of the game's BABY: "Look where you are going".

    film9.py still <frame> <out.png> [--size WxH] [--ss n]
    film9.py frames <out folder> [--only a-b] [--step n] [--size WxH] [--ss n] [--jobs n] [--redo]
    film9.py keys <out folder> [--size WxH]             one still a shot, for the contact sheet
    film9.py sheet <frames folder> <out.png>            the contact sheet
    film9.py mp4 <frames folder> <sound.wav> <out.mp4> [--only a-b]
    film9.py table                                      the shot table

The game's own last film is one shot from inside a pram: Twinsen and Zoe lean in over it and coo. Ours begins and ends with that
picture -- he in his jumper, no medallion -- and in between the pram is seen at last from outside: a racer, with a number, fat
tyres and a little engine, and the baby drives it off across the yard, hood first, looking back at them. 26 s, 390 frames at 15 a
second, no word spoken; the opening film's waltz comes home at the end (sound9.py). The baby is never drawn: two mittens.

The people and the renderer are the other films' (render/models*.py, render.c), the house is the intro's (sets6.carport) set down
on the island where the game's stands (sets9.py); the pram is models9.py.
"""
import math
import os
import subprocess
import sys
import zlib

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, 'render'))
sys.path.insert(0, HERE)
sys.path.insert(0, os.path.join(HERE, '..', 'OpeningFilm'))
os.environ.setdefault('OPENINGFILM_ASSETS', 'E:/dump/TEMP/films/ending/assets')
os.environ.setdefault('OPENINGFILM_RENDER', 'E:/dump/TEMP/films/ending/work/render.exe')
os.environ.setdefault('OPENINGFILM_WORK', 'E:/dump/TEMP/films/ending/work')
from scenelib import *     # noqa: E402
import models as M         # noqa: E402
import models2 as M2       # noqa: E402
import models3 as M3       # noqa: E402
import models6 as M6       # noqa: E402
import models9 as M9       # noqa: E402
import sets6 as S6         # noqa: E402
import sets9 as S9         # noqa: E402
import post6 as P6         # noqa: E402
import film2 as F2         # noqa: E402  (the heads with their brows)
import film6 as F6         # noqa: E402
import run9 as R9          # noqa: E402
import contextlib          # noqa: E402
from film6 import spline, recolour, mix, zoe_face   # noqa: E402

FPS = 15
ASSETS, RENDER, WORK = F6.ASSETS, F6.RENDER, F6.WORK
FFMPEG = os.environ.get('FFMPEG', 'E:/dump/tools/ffmpeg_dl/ffmpeg-master-latest-win64-gpl/bin/ffmpeg.exe')
TOTAL = 390

# the storyboard: (name, its first frame, what is seen)
SHOTS = [
    ('coo', 0, 'From inside the pram, as the old film: the hood\'s hoop, blue sky. Twinsen leans in, then Zoe; they coo. Two mittens take a '
               'little steering wheel: "brrm". They laugh. An engine catches: their smiles freeze, and they slide away'),
    ('off', 96, 'The yard of the house: the pram, a racer, putters off hood first; the two of them left bent over nothing; then they run'),
    ('chase', 138, 'From the pram: the two of them after us. His hand misses the handle; a bump; he leaps and lands on the back: terror, '
                   'the wind in his pony tail, a giggle from below, the grin; he leans into the bend'),
    ('line', 234, 'The town circuit\'s start line: the pram under the chequered gantry, he riding its step, a fist in the air, two mittens '
                  'on the wheel; she runs through after them'),
    ('home', 288, 'From the pram, stopped under the gantry: his face, out of breath and delighted; hers arrives, cross; a mitten holds up '
                  'the rattle like a cup; they melt, cheek to cheek, as the old film ended. It holds two seconds; black'),
]
# what happens when (film time, seconds): the pictures and the sound (sound9.py) are both timed to these
TW_IN, ZO_IN = 0.45, 1.25          # their faces come in over the pram
COO = (1.9, 3.2)                   # they coo
MITTS = 3.35                       # the mittens come up and take the wheel
BRRM = 3.8                         # "brrm": the baby's own engine
LAUGH = 4.25                       # they laugh, look at each other
COUGH = 4.95                       # the real engine coughs ...
CATCH = 5.3                        # ... and catches
GO = 5.7                           # the pram moves off
LOOK = 7.25                        # (outside) they look at each other
RUN = 7.6                          # they run
REACH = 10.3                       # his hand goes for the handle
BUMP = 11.05                       # the kerb: the pram hops, his hand misses
LEAP = 12.0                        # he leaps
LAND = 12.35                       # ... and is on the step
GIGGLE = 13.3                      # a giggle from below
GRIN = 13.9                        # his grin
BEND = 14.5                        # he leans into the bend
CROSS = 17.5                       # the pram crosses the line
STOP = 19.0                        # it has stopped; the engine cuts
TW_UP = 19.5                       # his face comes up over the handle
ZO_BACK = 20.6                     # hers arrives
GLARE = 21.0                       # she glares at him
CUP = 21.9                         # the mitten comes up with the rattle
MELT = 22.5                        # they melt
LAST = 23.5                        # the last picture is there: it holds
FADE = (25.5, 25.9)                # to black


def shot_of(i):
    for k, (name, a, _) in enumerate(SHOTS):
        b = SHOTS[k + 1][1] if k + 1 < len(SHOTS) else TOTAL
        if a <= i < b:
            return name, i - a, b - a
    return SHOTS[-1][0], TOTAL - 1 - SHOTS[-1][1], TOTAL - SHOTS[-1][1]


def shot_start(name):
    return next(a for n, a, _ in SHOTS if n == name)


# ---------------------------------------------------------------- the day, the place
def base_scene(size, ss):
    s = F6.dark_scene(size, ss)
    M3.zoe_materials(s); M9.materials(s); S9.materials(s); F6.rough_materials(s)
    # his jumper's marl: the game's flecks, nearer to one another (the intro's values)
    for name, rgb in (('jumper_dark', (84, 76, 92)), ('jumper_light', (132, 122, 134)), ('jumper_pale', (154, 146, 150))):
        i = s.mat_ids.get(name)
        if i is not None:
            s.mats[i] = tuple(srgb(*rgb)) + tuple(s.mats[i][3:])
    return s


def day(s):
    """A fine late afternoon: the sun warm and fairly low, on the faces of people who look the way the pram goes."""
    s.night = None
    s.sea = 1
    s.zenith = vec(*srgb(58, 116, 214)); s.horizon = vec(*srgb(204, 218, 236)); s.fog_col = vec(*srgb(206, 216, 232)); s.fog_density = 0.0025
    s.cloud_cover = 0.44; s.cloud_speed = 0.006
    s.sun_dir = unit(vec(-0.62, 0.55, 0.56)); s.sun_col = vec(3.0, 2.6, 2.05)
    s.exposure = 0.56
    s.wave_amp = 0.8


def place(s, t, house=True, island=True):
    day(s)
    if getattr(s, 'dry', False) or getattr(s, 'bare', False):
        return
    if house:
        n = len(s.meshes)
        with s.push(T(0, S9.YARD, 0)):
            S6.carport(s, ASSETS, lit_window=0.0, car=False, gloves=False, t=t, far=False)      # (Baldino kept the car: the lean-to is empty)
        s.meshes[n:] = [(q[0], T(0, S9.YARD, 0) @ q[1]) + tuple(q[2:]) for q in s.meshes[n:]]
        for k in [k for k in s.groups if k.startswith('creeper')]:
            del s.groups[k]
    if island:
        s.mesh(S9.island_mesh(ASSETS), S9.island_matrix(), flags=PRELIT, gain=1.1)
        S9.gantry(s)


# ---------------------------------------------------------------- the pram's way
# from the yard, round the house's end, onto the circuit at its top bend (the kerb: BUMP) and down the straight under the gantry
WAY = [(-1.0, 5.5), (-4.0, 5.9), (-6.6, 8.2), (-7.4, 12.0), (-7.3, 18.0), (-7.3, 26.0), (-7.3, S9.GANTRY_Z), (-7.3, S9.GANTRY_Z + 5.0)]
_WAY_S = [0.0]
for _a, _b in zip(WAY, WAY[1:]):
    _WAY_S.append(_WAY_S[-1] + math.hypot(_b[0] - _a[0], _b[1] - _a[1]))
WAY_LEN = _WAY_S[-1]
S_LINE = _WAY_S[6]                 # how far along the gantry is
S_KERB = _WAY_S[3] + 3.0           # ... the kerb it hops (z 15)


def gone(t):
    """How far the pram has gone along its way at film time t (metres)."""
    return float(keys_lin(t, [(GO, 0.0), (6.4, 0.45), (7.6, 2.4), (9.2, 6.6), (BUMP, S_KERB), (15.6, S_LINE - 5.6), (CROSS, S_LINE), (18.3, WAY_LEN - 0.9), (STOP, WAY_LEN)]))


def keys_lin(t, pts):
    """A value through [(time, value)] with no stop at the keys between its ends (a smooth run)."""
    return spline(t, [(a, vec(b)) for a, b in pts])[0]


def way_at(d):
    """The place (x, z) and the heading (a unit (x, z)) a distance along the way, the corners rounded."""
    d = min(max(d, 0.0), WAY_LEN)
    p = spline(d, [(sd, vec(*q)) for sd, q in zip(_WAY_S, WAY)])
    e = 0.05
    q0 = spline(max(0.0, d - e), [(sd, vec(*q)) for sd, q in zip(_WAY_S, WAY)])
    q1 = spline(min(WAY_LEN, d + e), [(sd, vec(*q)) for sd, q in zip(_WAY_S, WAY)])
    h = q1 - q0
    if np.linalg.norm(h) < 1e-6:
        h = vec(WAY[1][0] - WAY[0][0], WAY[1][1] - WAY[0][1])
    return p, unit(vec(h[0], 0, h[1]))[[0, 2]]


_GROUND = {}


def ground(x, z):
    """The ground's height under a place (looked up once for each centimetre)."""
    key = (int(round(x * 100)), int(round(z * 100)))
    if key not in _GROUND:
        if -8.0 <= x <= 14.0 and -0.2 <= z <= 12.0:      # the yard's own earth
            _GROUND[key] = S9.YARD
        else:
            _GROUND[key] = S9.ground_y(ASSETS, key[0] / 100.0, key[1] / 100.0)
    return _GROUND[key]


_ARC = []


def arc_of(d):
    """The true length of the way up to d: its corners are rounded and it eases out of its first mark and into its last, so that a
    metre of `gone` is not everywhere a metre of ground."""
    if not _ARC:
        ds = np.linspace(0.0, WAY_LEN, 1501)
        pts = np.array([spline(x, [(sd, vec(*q)) for sd, q in zip(_WAY_S, WAY)]) for x in ds])
        # (both at once: frames drawn side by side ask for it together, and one found only the first)
        _ARC.extend([ds, np.concatenate([[0.0], np.cumsum(np.linalg.norm(np.diff(pts, axis=0), axis=1))])])
    return float(np.interp(d, _ARC[0], _ARC[1]))


def way_arc(a):
    """The place and heading a true length along the way (before its start: straight back from it)."""
    arc_of(0.0)
    if a < 0:
        p0, h = way_at(0.0)
        return p0 + h * a, h
    return way_at(float(np.interp(a, _ARC[1], _ARC[0])))


def garc(t):
    """How far the pram has truly come over the ground at film time t (metres)."""
    return arc_of(gone(t))


_PRAM = {}


def pram_at(t):
    """The pram at film time t: its frame (the hood toward the way it goes; on its four wheels: the ground under each lifts and
    tips it), how far its wheels have turned, its speed (m/s)."""
    key = round(t * 2400)
    if key in _PRAM:
        m, roll, v = _PRAM[key]
        return m.copy(), roll, v
    d = gone(t)
    p, h = way_at(d)
    v = (garc(t + 0.03) - garc(t - 0.03)) / 0.06
    yaw = math.degrees(math.atan2(-h[0], -h[1]))
    m0 = T(p[0], 0, p[1]) @ Ry(yaw)
    ys = {}
    for ax in (0, 1):
        for sgn in (-1, 1):
            q = (m0 @ np.array([sgn * M9.TRACK * M9.K, 0, M9.AXLES[ax] * M9.K, 1.0]))[:3]
            # (a tyre's footprint: the ground a hand's breadth before and behind the axle too)
            ys[ax, sgn] = float(np.mean([ground(q[0] + h[0] * e, q[2] + h[1] * e) for e in (-0.08, 0.0, 0.08)]))
    y = sum(ys.values()) / 4
    wb = (M9.AXLES[1] - M9.AXLES[0]) * M9.K
    tilt = -math.degrees(math.atan2((ys[1, -1] + ys[1, 1]) / 2 - (ys[0, -1] + ys[0, 1]) / 2, wb))
    lean = math.degrees(math.atan2((ys[0, 1] + ys[1, 1]) / 2 - (ys[0, -1] + ys[1, -1]) / 2, 2 * M9.TRACK * M9.K))
    hop = 0.0
    if BUMP <= t < BUMP + 0.42:         # over the kerb: up and down again
        x = (t - BUMP) / 0.42
        hop = 0.09 * 4 * x * (1 - x)
    pitch = 5.0 * math.sin((t - BUMP) / 0.42 * 2 * math.pi) if BUMP <= t < BUMP + 0.42 else 0.0
    m = T(p[0], y + hop, p[1]) @ Ry(yaw) @ Rx(pitch + tilt) @ Rz(lean)
    roll = -math.degrees((arc_of(d) + weave_more(t)) / (M9.TYRE_R * M9.K))       # (its wheels turn as far as the ground they cover, the weaving too)
    _PRAM[key] = (m, roll, v)
    return m.copy(), roll, v


# ---------------------------------------------------------------- the people
def blinks(t, seed, every=(2.4, 4.4)):
    r = np.random.RandomState(seed)
    at = np.cumsum(r.uniform(every[0], every[1], 30)) - r.uniform(0.5, 2.0)
    return max(M2.blink(t, a, 0.2) for a in at)


def live(p, t, seed, breath=0.1, sway=1.0, noblink=False):
    """A pose with what moves of itself: a breath, a little sway, a blink now and then (as the intro's)."""
    p = dict(p)
    br = math.sin(2 * math.pi * t / 3.4 + seed)
    p['hunch'] = p.get('hunch', 0.0) + breath * br
    p['head_pitch'] = p.get('head_pitch', 0.0) + 1.0 * br + 0.6 * math.sin(t * 1.7 + seed * 2)
    p['head_yaw'] = p.get('head_yaw', 0.0) + 0.8 * sway * math.sin(t * 0.9 + seed)
    p['head_roll'] = p.get('head_roll', 0.0) + 0.7 * sway * math.sin(t * 0.7 + seed * 3)
    p['lean'] = p.get('lean', 0.0) + 0.8 * sway * math.sin(t * 0.83 + seed * 2)
    p['twist'] = p.get('twist', 0.0) + 1.2 * sway * math.sin(t * 0.61 + seed * 3)
    if not noblink:
        base = p.get('lids', 0.14)
        p['lids'] = min(1.0, base + (1 - base) * blinks(t, seed * 7 + 3))
    return p


def local(m, q, w=1.0):
    return (np.linalg.inv(m) @ np.array([q[0], q[1], q[2], w]))[:3]


def note(s, who, **kw):
    """What is where in a picture (world), for measuring a movement afterwards: s.joints[who][name]."""
    if not hasattr(s, 'joints'):
        s.joints = {}
    j = s.joints.setdefault(who, {})
    for k, v in kw.items():
        if v is not None:
            j[k] = v if isinstance(v, (bool, int, float, str, dict)) else np.asarray(v, float).copy()


def twinsen9(s, pelvis, yaw, pose, feet, hands=None, poles=None, hip_drop=0.0, tip=0.0, mode='run', down=None):
    """Twinsen by his hips' place (world) and his feet (world: {'l': (ankle, the foot's forward, its up), 'r': ...}): the shared
    body over legs that run (models9.legs). hands: as twinsen's; poles: {'hand_l': the way his elbow points out of the line
    from shoulder to hand, in his body's frame}; tip: leant to his side (degrees)."""
    p = dict(outfit='everyday'); p.update(pose)
    m = T(*pelvis) @ Ry(yaw) @ Rz(tip)
    for key, h in (hands or {}).items():
        p[key] = local(m, h[0]); p[key + '_fw'] = unit(local(m, h[1], 0.0)); p[key + '_palm'] = unit(local(m, h[2], 0.0))
        p[key + '_curl'] = h[3]; p[key + '_spread'] = h[4] if len(h) > 4 else 0.3
    J = {}
    legs0, ik0 = M.standing_legs, M.ik
    order = ['l', 'r']

    def legs(s_, p_, *a, **k):
        M9.legs(s_, M9.TW_LEG, 'tw', feet, hip_drop, J)
        return []

    def ik(sh, tg, l1, l2, pole):
        key = order.pop(0) if order else 'x'
        pl = (poles or {}).get('hand_' + key)
        el, wr = ik0(sh, tg, l1, l2, pole if pl is None else pl)
        J['elbow_' + key] = s.world(el); J['wrist_' + key] = s.world(wr)
        J['armshort_' + key] = float(np.linalg.norm(np.asarray(tg, float) - np.asarray(sh, float)) - np.linalg.norm(wr - np.asarray(sh, float)))
        return el, wr
    M.standing_legs, M.ik = legs, ik
    try:
        with s.push(m):
            out = M.twinsen(s, p, sitting=False, head=F2.tw_head)
    finally:
        M.standing_legs, M.ik = legs0, ik0
    out['m'] = m
    note(s, 'tw', pelvis=pelvis, yaw=yaw, head=out['head'], hand_l=out.get('hand_l'), hand_r=out.get('hand_r'), mode=mode, down=down or {},
         elbow_l=J.get('elbow_l'), elbow_r=J.get('elbow_r'), armshort=max(J.get('armshort_l', 0.0), J.get('armshort_r', 0.0)),
         **{'%s_%s' % (n_, k): J[k][n_] for k in ('l', 'r') for n_ in ('knee', 'ankle', 'f', 'u', 'short')})
    return out


def tw_body(pelvis, yaw, pose, tip=0.0):
    """His body's frame (world): the shoulders' line is at y = 0.305 + 0.03 hunch in it."""
    return T(*pelvis) @ Ry(yaw) @ Rz(tip) @ T(0, 0.06, 0) @ Rx(pose.get('lean', 0.0)) @ Ry(pose.get('twist', 0.0))


def stand_feet(leg, at, yaw, fl=(-0.1, 0.0), fr=(0.1, 0.0), turn=8.0):
    """Two feet standing level about a place on the ground, as the shared bodies stand: (for a run's start or end: {'l': (the
    place under the heel, the way the foot points (x, z))}, for a body: {'l': (ankle, forward, up)})."""
    m = T(*at) @ Ry(yaw)
    plants, feet = {}, {}
    for sgn, key, f_ in ((-1, 'l', fl), (1, 'r', fr)):
        a = math.radians(sgn * turn)
        way = (m @ np.array([math.sin(a), 0, math.cos(a), 0]))[:3]
        ank = (m @ np.array([f_[0], leg['ankle_h'], f_[1], 1.0]))[:3]
        heel = ank + way * leg['heel'][0]
        plants[key] = ((heel[0], heel[2]), (way[0], way[2]))
        feet[key] = (ank, way, vec(0, 1, 0))
    return plants, feet


@contextlib.contextmanager
def zoe_look():
    """Her face from the pram, a hand's breadth away, for this film only: thinner lids of a softer pink, a mouth's curve of more
    pieces (the shared head is left as it is)."""
    shared = M3.eyes3, M3.mouth_curve
    def eyes(s_, prefix, c, r, gaze, lids, low, tilt, iris, lidm, **kw):
        shared[0](s_, prefix, c, r, gaze, lids, low, tilt, iris, 'p9_zo_lid', **dict(kw, thick=0.003))
        # (a lid that is half down is a big pink plate from below: its paint is kept to a band over the lashes, skin above it, and
        #  the lashes' dark line runs along its edge -- an eyelid, with an edge to it)
        two = lambda v: v if isinstance(v, (tuple, list)) else (v, v)
        rad = np.asarray(r, float)
        for k, (side, cc) in enumerate(zip((-1, 1), c)):
            lid, tl = two(lids)[k], two(tilt)[k]
            if not 0.01 < lid < 0.97 or not int(os.environ.get('ZO_LID_EDGE', '1')):
                continue
            g = '%s_eye_%s_lid' % (prefix, 'l' if side < 0 else 'r')
            ly = rad[1] * (1 - 2 * lid)
            fr = T(*np.asarray(cc, float)) @ Rz(-side * tl)
            band = rad[1] * (0.34 + 0.3 * lid)
            s_.box(g, 'zoe_skin', (0, 0, 0), (0.3, 0.3, 0.3), rot=fr @ T(0, ly + band + 0.3, 0), rnd=0, op=PAINT, k=0.012)
            s_.box(g, 'zo_lash', (0, 0, 0), (0.3, 0.0017, 0.3), rot=fr @ T(0, ly + 0.0012, 0), rnd=0, op=PAINT, k=0.0008)
    M3.eyes3 = eyes
    M3.mouth_curve = lambda my, w, sm, op, **kw: shared[1](my, w, sm, op, **dict(kw, n=int(os.environ.get('ZO_MOUTH_N', '22'))))
    try:
        yield
    finally:
        M3.eyes3, M3.mouth_curve = shared


def zoe9(s, pelvis, yaw, pose, feet, hands=None, poles=None, hip_drop=0.0, mode='run', down=None):
    """Zoe in her red suit, the baby born (her figure: models9.zoe_torso), by her hips' place (world) and her feet (world, as
    twinsen9's). hands: {'hand_l': (world place, fingers' way, palm's way, curls, spread, thumb)}; poles: her elbows' way (her
    chest's frame)."""
    p = dict(M3.ZOE_POSE); p.update(pose); p['belly'] = 0.0
    m = T(*pelvis) @ Ry(yaw)
    sy = 0.30 + p.get('hunch', 0.0) * 0.025
    chest = m @ T(0, 0.02, 0) @ Ry(p.get('twist', 0.0)) @ Rx(p.get('lean', 0.0)) @ Rz(p.get('tip', 0.0))
    J, out = {}, {}
    with zoe_look():
        with s.push(m):
            M9.legs(s, M9.ZO_LEG, 'zo', feet, hip_drop, J)
            s.ellipsoid('zo_seat', 'zo_suit', (0, 0.0, 0.0), (0.13, 0.09, 0.112))
        with s.push(chest):
            M9.zoe_torso(s, p, 'red', sy)
            for side, key in ((-1, 'l'), (1, 'r')):
                sh = vec(side * 0.13, sy - 0.01, 0.0)
                h = (hands or {}).get('hand_' + key)
                if h is None:
                    tgt, fw, pn = vec(side * 0.2, sy - 0.36, 0.04), vec(side * 0.1, -1, 0.1), vec(-side, 0, 0.2)
                    curls, spread, thumb = 0.3, 0.3, 0.2
                else:
                    tgt, fw, pn = local(chest, h[0]), unit(local(chest, h[1], 0.0)), unit(local(chest, h[2], 0.0))
                    curls = h[3]; spread = h[4] if len(h) > 4 else 0.3; thumb = h[5] if len(h) > 5 else 0.2
                pole = (poles or {}).get('hand_' + key)
                out['hand_' + key] = s.world(M3.zoe_arm(s, side, sh, tgt, fw, pn, curls, spread, thumb, 'red', pole=(side * 0.45, -0.4, -0.9) if pole is None else pole))
            with s.push(T(0, sy + 0.04, 0.0) @ Ry(p['head_yaw']) @ Rx(p['head_pitch']) @ Rz(p['head_roll']) @ T(0, 0.19, 0.012)):
                out['head'] = s.world((0, 0, 0))
                zoe_head9(s, p, M3.zoe_head)
    out['m'] = m
    note(s, 'zo', pelvis=pelvis, yaw=yaw, head=out['head'], hand_l=out.get('hand_l'), hand_r=out.get('hand_r'), mode=mode, down=down or {},
         **{'%s_%s' % (n_, k): J[k][n_] for k in ('l', 'r') for n_ in ('knee', 'ankle', 'f', 'u', 'short')})
    return out


def zo_chest(pelvis, yaw, pose):
    return T(*pelvis) @ Ry(yaw) @ T(0, 0.02, 0) @ Ry(pose.get('twist', 0.0)) @ Rx(pose.get('lean', 0.0)) @ Rz(pose.get('tip', 0.0))


def zoe(s, at, yaw, pose, hands=None, feet=None):
    """Zoe standing, her feet at a place (feet: where they stand, if not under her: stand_feet's)."""
    if feet is None:
        q = dict(M.STAND_POSE); q.update({k: v for k, v in pose.items() if k in M.STAND_POSE})
        m = T(*at) @ Ry(yaw)
        feet = {}
        for sgn, key in ((-1, 'l'), (1, 'r')):
            fx, fz = q['foot_' + key]
            a = math.radians(q['foot_%s_turn' % key])
            way = (m @ np.array([math.sin(a), 0, math.cos(a), 0]))[:3]
            feet[key] = ((m @ np.array([fx, M9.ZO_LEG['ankle_h'] + q['foot_%s_lift' % key], fz - 0.01, 1.0]))[:3], way, vec(0, 1, 0))
    return zoe9(s, np.asarray(at, float) + vec(0, M3.ZOE_HIP, 0), yaw, pose, feet, hands, mode='stand')


def zoe_head9(s, p, head):
    q = dict(M3.ZOE_POSE); q.update(p or {})
    head(s, q)
    big = q['eye_big']
    ec = [vec(-0.041, 0.03, 0.074), vec(0.041, 0.03, 0.074)]
    er = vec(0.04 * (0.94 + 0.06 * big), 0.046 * big, 0.036)
    M2.brows(s, 'zo', ec, er, 'zo_hair_dark', q.get('brow_up', 0.0), q.get('brow_in', 0.0), q.get('brow_asym', 0.0), r=0.0036, gap=-0.003,
             dz=F2.brow_dz(er, 0.003, -0.003, q.get('brow_up', 0.0), 0.6), flick=0.0, amp=0.6)


# ---------------------------------------------------------------- the camera in the pram
def pov(s, pm, pitch=34.0, yaw=0.0, fov=62.0, roll=0.0, shake=(0.0, 0.0), slid=0.0):
    """The baby's eyes: on the pillow under the hood, looking up and out toward the handle (slid: down the pillow, as the
    kerb leaves it, 0..1)."""
    eye = (pm @ np.append(M9.P(M9.EYE) + vec(0, -0.025, 0.055) * slid, 1.0))[:3]
    d = Ry(yaw) @ Rx(-pitch) @ np.array([0, 0, 1.0, 0])
    d = (pm @ d)[:3]
    up = (pm @ Rz(roll) @ np.array([0, 1.0, 0, 0]))[:3]
    e = eye + vec(shake[0], shake[1], 0)
    s.look(e, e + d, fov)
    s.up = up
    return eye


def the_pram(s, t, pm, roll, steer=0.0, running=0.0, inside=True):
    with s.push(pm):
        M9.pram(s, roll=roll, steer=steer, shake=running, inside=inside, spring=spring_at(t))
    note(s, 'pram', at=pm[:3, 3], roll=roll)
    return pm


def wheel_frame(pm, steer=0.0):
    """The little steering wheel's frame (world)."""
    return pm @ T(*M9.P(M9.WHEEL_C)) @ Rx(-52) @ Rz(steer)


def mittens(s, pm, on, steer=0.0, wave=None):
    eye = (pm @ np.append(M9.P(M9.EYE), 1.0))[:3]
    inv = np.linalg.inv(pm)
    with s.push(pm):
        return M9.baby_arms(s, np.linalg.inv(pm) @ wheel_frame(pm, steer), on=on, steer=0.0, eye=M9.P(M9.EYE), wave=wave)


def smoke(s, t, t0, t1=None, every=0.22):
    """The exhaust's puffs since the engine caught: each left where the pipes were, rising, thinning."""
    life = 1.1
    k0 = int(math.ceil((t - life - t0) / every)); k0 = max(k0, 0)
    for k in range(k0, int((t - t0) / every) + 1):
        tk = t0 + k * every
        if tk > t or (t1 is not None and tk > t1):
            continue
        age = (t - tk) / life
        pm, _, _ = pram_at(tk)
        sgn = -1 if k % 2 else 1               # the two pipes fire in turn
        at = (pm @ np.append(M9.P((sgn * 0.128, 0.37, 0.67)), 1.0))[:3] + vec(0, 0.16 * age, 0) - pm[:3, 2] * -0.12 * age
        M9.puff(s, 'puff%d' % k, at, 0.022 + 0.055 * age, age)


# ---------------------------------------------------------------- hands and poses between two states
POSE0 = dict(M.DEFAULT_POSE)
POSE0.update(brow_up=0.0, brow_in=0.0, brow_asym=0.0, cheeks=0.0, fear=0.0, tip=0.0, hair_sway=0.0, hair_nod=0.0, tail_turn=0.0, knees=0.0)


def blend_pose(a, b, w, base=POSE0):
    """Pose a toward pose b by w: every setting of either (one that a pose leaves out is at its rest)."""
    if w <= 0:
        return dict(a)
    out = {}
    for k in set(a) | set(b):
        va, vb = a.get(k, base.get(k, 0.0)), b.get(k, base.get(k, 0.0))
        if va is None or vb is None or isinstance(va, (str, bool)) or isinstance(vb, (str, bool)):
            out[k] = vb if w > 0.5 else va
        elif isinstance(va, (tuple, list, np.ndarray)) or isinstance(vb, (tuple, list, np.ndarray)):
            out[k] = tuple(np.asarray(va, float) * (1 - w) + np.asarray(vb, float) * w)
        else:
            out[k] = va * (1 - w) + vb * w
    return out


def blend_hand(a, b, w):
    """A hand (place, fingers' way, palm's way, curl(s), spread[, thumb]) toward another by w."""
    if w <= 0:
        return a
    if w >= 1:
        return b
    out = [mix(a[0], b[0], w), unit(mix(unit(a[1]), unit(b[1]), w)), unit(mix(unit(a[2]), unit(b[2]), w))]
    for j in range(3, max(len(a), len(b))):
        va = a[j] if j < len(a) else (0.3 if j == 4 else 0.2)
        vb = b[j] if j < len(b) else (0.3 if j == 4 else 0.2)
        if isinstance(va, (tuple, list)) or isinstance(vb, (tuple, list)):
            va = va if isinstance(va, (tuple, list)) else (va,) * 4
            vb = vb if isinstance(vb, (tuple, list)) else (vb,) * 4
            out.append(tuple(x * (1 - w) + y * w for x, y in zip(va, vb)))
        else:
            out.append(va * (1 - w) + vb * w)
    return tuple(out)


def hang(who, pelvis, yaw, pose, key, tip=0.0):
    """A hand hanging at his or her side (world), as the shared bodies let it hang."""
    side = -1 if key == 'hand_l' else 1
    if who == 'tw':
        m = T(*pelvis) @ Ry(yaw) @ Rz(tip)
        return ((m @ np.array([side * 0.215, 0.0, 0.03, 1.0]))[:3], (m @ np.array([side * 0.15, -1, 0.1, 0]))[:3], (m @ np.array([-side, 0, 0.1, 0]))[:3], 0.35, 0.3)
    c = zo_chest(pelvis, yaw, pose)
    sy = 0.30 + pose.get('hunch', 0.0) * 0.025
    return ((c @ np.array([side * 0.2, sy - 0.36, 0.04, 1.0]))[:3], (c @ np.array([side * 0.1, -1, 0.1, 0]))[:3], (c @ np.array([-side, 0, 0.2, 0]))[:3], 0.3, 0.3, 0.2)


TW_POLE = lambda side: vec(side * 0.9, -0.8, -0.35)            # the elbows' way, as the shared bodies bend them
ZO_POLE = lambda side: vec(side * 0.45, -0.4, -0.9)


def weigh_hands(who, pelvis, yaw, pose, hands, tip=0.0):
    """Hands for a standing body: each given one (a hand, or (weight, hand): so far from hanging toward it), the other hanging."""
    out = {}
    for key in ('hand_l', 'hand_r'):
        h0 = hang(who, pelvis, yaw, pose, key, tip)
        h = (hands or {}).get(key)
        if h is None:
            out[key] = h0
        elif len(h) == 2 and np.isscalar(h[0]):
            out[key] = blend_hand(h0, h[1], h[0])
        else:
            out[key] = h
    return out


def tw_stand(s, at, yaw, pose, hands=None, feet_at=None, lift=0.0):
    """Twinsen standing, his hips over a place on the ground (feet_at: where his feet stand, if he has leant off them)."""
    _, feet = stand_feet(M9.TW_LEG, at if feet_at is None else feet_at, yaw)
    up = vec(0, lift, 0)
    feet = {k: (f[0] + up, f[1], f[2]) for k, f in feet.items()}
    pelvis = np.asarray(at, float) + vec(0, M.HIP_H + lift, 0)
    return twinsen9(s, pelvis, yaw, pose, feet, weigh_hands('tw', pelvis, yaw, pose, hands), mode='stand', down=dict(l=lift <= 0, r=lift <= 0))


def zo_stand(s, at, yaw, pose, hands=None, feet_at=None, lift=0.0):
    _, feet = stand_feet(M9.ZO_LEG, at if feet_at is None else feet_at, yaw, fl=(-0.1, -0.01), fr=(0.1, -0.01))
    up = vec(0, lift, 0)
    feet = {k: (f[0] + up, f[1], f[2]) for k, f in feet.items()}
    pelvis = np.asarray(at, float) + vec(0, M3.ZOE_HIP + lift, 0)
    q = dict(M3.ZOE_POSE); q.update(pose)
    return zoe9(s, pelvis, yaw, q, feet, weigh_hands('zo', pelvis, yaw, q, hands), mode='stand', down=dict(l=lift <= 0, r=lift <= 0))


# ---------------------------------------------------------------- 1. from the pram: they coo; the engine
def bent_over(s, t, pm, tw, zo, tw_in=1.0, zo_in=1.0, tw_hands=None, zo_hands=None, tw_at=None, zo_at=None, tw_feet=None, zo_feet=None):
    """The two of them behind the handle, bent over the pram: he on the baby's left (+x of the pram), she on its right."""
    a = (pm @ np.array([0.3, 0, 0.74, 1.0]))[:3] if tw_at is None else tw_at
    b = (pm @ np.array([-0.3, 0, 0.72, 1.0]))[:3] if zo_at is None else zo_at
    yaw = math.degrees(math.atan2(-pm[0, 2], -pm[2, 2]))          # facing the hood
    tw = dict(tw); zo = dict(zo)
    tw['lean'] = tw.get('lean', 0.0) + 8 + 44 * tw_in
    zo['lean'] = zo.get('lean', 0.0) + 6 + 44 * zo_in
    o1 = tw_stand(s, a, yaw + 14, tw, tw_hands, feet_at=tw_feet)
    o2 = zo_stand(s, b, yaw - 14, zo, zo_hands, feet_at=zo_feet)
    return o1, o2


def coo_frame(s, u, L):
    t = s.time
    place(s, t)
    pm, roll, v = pram_at(t)
    pm0, _, _ = pram_at(0.0)
    the_pram(s, t, pm, roll, steer=8 * math.sin(t * 9) * keys(t, [(BRRM - 0.1, 0.0), (BRRM, 1.0), (LAUGH + 0.3, 1.0), (LAUGH + 0.6, 0.0)]),
             running=keys(t, [(COUGH, 0.0), (CATCH, 1.0)]))
    on = keys(t, [(MITTS, 0.0), (MITTS + 0.3, 1.0)])
    mittens(s, pm, on, steer=0.0)
    tw_in = keys(t, [(TW_IN, 0.0), (TW_IN + 0.55, 1.0), (GO + 0.1, 1.0), (GO + 0.7, 0.75)])
    zo_in = keys(t, [(ZO_IN, 0.0), (ZO_IN + 0.55, 1.0), (GO + 0.1, 1.0), (GO + 0.7, 0.8)])
    coo = keys(t, [(COO[0], 0.0), (COO[0] + 0.2, 1.0), (COO[1], 1.0), (COO[1] + 0.2, 0.0)])
    laugh = keys(t, [(LAUGH, 0.0), (LAUGH + 0.25, 1.0), (COUGH, 1.0), (COUGH + 0.12, 0.0)])
    froze = keys(t, [(COUGH, 0.0), (COUGH + 0.15, 0.6), (CATCH, 0.6), (CATCH + 0.15, 1.0)])
    each = keys(t, [(LAUGH + 0.15, 0.0), (LAUGH + 0.45, 1.0), (COUGH, 1.0), (COUGH + 0.12, 0.0)])       # a look at each other
    tw = dict(head_pitch=-6, head_yaw=-6 + 34 * each, head_roll=4 * math.sin(t * 2.1) * coo,
              gaze=(-0.4 * each, -0.25 * (1 - each)), lids=0.16 - 0.14 * froze, eye_big=1.0 + 0.2 * froze, pupil=1.0 - 0.3 * froze,
              smile=0.55 + 0.4 * laugh - 0.9 * froze, cheeks=0.4 + 0.5 * laugh - 0.4 * froze,
              mouth_open=0.3 * coo * (0.5 + 0.5 * math.sin(t * 11.0)) + 0.5 * laugh * (0.7 + 0.3 * math.sin(t * 16)) + 0.35 * froze,
              mouth_wide=1.0 - 0.25 * coo + 0.15 * laugh, brow_up=0.5 * coo + 0.3 * laugh + 1.0 * froze, tail_lift=0.6 * froze, hunch=1.2 * froze)
    zo = zoe_face(('smiling', 0.8 + 0.2 * laugh - 1.0 * froze), ('laugh', 0.6 * laugh), ('worried', 0.9 * froze))
    zo['lids'] = min(zo['lids'], 0.2 + 0.32 * laugh)
    zo['smile'] = zo['smile'] * (2.2 if zo['smile'] > 0 else 1.0)          # (seen from below a smile flattens: more of it)
    zo['lid_tilt'] = zo.get('lid_tilt', 0.0) + 7 * (1 - froze)
    zo['brow_in'] = 0.5 * (1 - froze) + 0.6 * froze
    zo.update(head_pitch=zo.get('head_pitch', 0.0) - 6, head_yaw=6 - 34 * each, head_roll=-5 * math.sin(t * 1.9 + 1) * coo,
              gaze=(0.4 * each, -0.25 * (1 - each)), brow_up=0.4 * coo + 0.9 * froze)
    zo['mouth_open'] = zo.get('mouth_open', 0.0) + 0.3 * coo * (0.5 + 0.5 * math.sin(t * 9.0 + 2))
    # they stay where they stood when it goes: bent over nothing
    a = (pm0 @ np.array([0.3, 0, 0.74, 1.0]))[:3]; b = (pm0 @ np.array([-0.3, 0, 0.72, 1.0]))[:3]
    hb0 = lambda x: (pm0 @ np.append(M9.P((x, M9.HANDLE[1] + 0.02, M9.HANDLE[2])), 1.0))[:3]
    fwd = -pm0[:3, 2]
    hold = keys(t, [(GO, 1.0), (GO + 0.25, 0.0)])
    # (his hand comes to the handle as he bends in, and stays where the handle was when it has gone)
    twh = dict(hand_l=(keys(t, [(TW_IN + 0.1, 0.0), (TW_IN + 0.5, 1.0)]), (hb0(0.18), fwd + vec(0, -0.3, 0), vec(0, -1, 0), 0.7 * hold + 0.15, 0.3)))
    # her near hand: fingers wiggling at the baby while they coo
    c = (pm0 @ np.append(M9.P((-0.1, 0.98, 0.34)), 1.0))[:3]
    zoh = dict(hand_r=(coo, (c + vec(0, 0.015 * math.sin(t * 14), 0), fwd + vec(0, -0.9, 0), fwd * -0.2 + vec(0, -1, 0),
                             tuple(0.35 + 0.3 * math.sin(t * 14 + j * 1.4) for j in range(4)), 0.5, 0.3)))
    bent_over(s, t, pm0, live(tw, t, 1, sway=0.5, noblink=froze > 0.1), live(zo, t, 2, sway=0.5, noblink=froze > 0.1), tw_in, zo_in, tw_hands=twh, zo_hands=zoh, tw_at=a, zo_at=b)
    if t > CATCH:
        smoke(s, t, CATCH)
    sh = keys(t, [(COUGH, 0.0), (COUGH + 0.1, 1.0), (COUGH + 0.3, 0.3), (CATCH, 0.5), (GO + 0.5, 0.5)])
    pov(s, pm, pitch=keys(t, [(0.0, 42.0), (GO, 39.0), (6.4, 30.0)]), fov=62, shake=(0.004 * sh * math.sin(t * 70), 0.004 * sh * math.sin(t * 83 + 1)))
    s.post = dict(glow=0.25, t=t)


# ---------------------------------------------------------------- the two of them after it
TW_SIDE = 0.42             # he runs to this side of the pram's middle (seen from it: on the left), she to the other
GRAV = 9.81
GO_TW = RUN + 0.05         # his weight goes forward (it has gone back and down as he landed from his start of fright)
GO_ZO = RUN + 0.27         # ... and hers, a beat after
X_LEAP = 0.95              # how far behind the pram's middle his hips are as he leaps
O_LEAP = 0.24              # ... and how far to its side
TUCK_TD, CROUCH_TD = 0.14, 0.06     # his hips behind his feet, and how low, as his feet meet the step
ZO_STOP = ZO_BACK + 0.25   # she stands at the pram
SMOOTH = R9.smooth


def weave(t):
    """The baby's steering down the straight: the pram's swerve to its side (metres) once he is aboard and grinning."""
    w = keys(t, [(BEND - 0.3, 0.0), (BEND + 0.2, 1.0), (16.6, 1.0), (17.2, 0.0)])
    return 0.55 * w * math.sin((t - BEND) * 3.3)


def side_xz(d, off):
    """A place beside the way, d metres of ground along it: off metres to the pram's own +x there; and the way's heading."""
    p, h = way_arc(d)
    return np.array([p[0] - h[1] * off, p[1] + h[0] * off]), np.asarray(h, float)


def side_of(d, off):
    q, h = side_xz(d, off)
    return vec(q[0], ground(q[0], q[1]), q[1]), h


class Along:
    """How far along the way a runner is at a time, from the speeds he runs at: [(time, m/s)], eased between; d1: where he is at
    the end (the speeds are all made a little more or less for it)."""
    def __init__(self, t0, t1, d0, speeds, d1=None):
        self.ts = np.arange(t0, t1 + 1e-9, 1.0 / 240)
        v = np.array([keys(t, speeds) for t in self.ts])
        d = np.concatenate([[0.0], np.cumsum((v[1:] + v[:-1]) / 2 / 240)])
        if d1 is not None:
            d = d * ((d1 - d0) / d[-1])
        self.d = d0 + d

    def __call__(self, t):
        return float(np.interp(t, self.ts, self.d))


_RUNS = {}


def tw_rel(t):
    """In the chase: how far behind the pram's middle he runs, and how far to its side (he gains on it, reaches, is shaken off by
    the kerb, falls back a pace, and comes on again to leap)."""
    v1 = ((garc(LAND) - 0.416 - TUCK_TD) - (garc(LEAP) - X_LEAP)) / (LAND - LEAP)             # the speed that carries him on to the step
    vp = (garc(LEAP + 0.02) - garc(LEAP - 0.02)) / 0.04
    rel = R9.hermite(t, [9.2, REACH, BUMP, 11.55, LEAP], [vec(-1.9), vec(-1.12), vec(-1.14), vec(-1.3), vec(-X_LEAP)], vec(0.9), vec(v1 - vp))[0]
    off = R9.hermite(t, [9.2, REACH - 0.2, REACH + 0.35, BUMP + 0.3, LEAP], [vec(1.0), vec(0.78), vec(0.56), vec(0.5), vec(O_LEAP)], vec(-0.2), vec(-O_LEAP / (LAND - LEAP)))[0]
    return float(rel), float(off)


def runs():
    """The film's runs, worked out once: his and hers out of the yard, his after the pram up to his leap, hers all the way to
    the gantry."""
    if 'zo' in _RUNS:
        return _RUNS
    p0, h0 = way_at(0.0)
    yaw0 = math.degrees(math.atan2(h0[0], h0[1]))
    cad_zo = lambda v: 2.9 + 0.11 * min(v, 5.0)
    # 2. out of the yard, from standing
    a0, _ = side_of(-0.74, 0.3); b0, _ = side_of(-0.72, -0.3)
    d_tw = Along(6.4, 9.3, -0.74, [(GO_TW, 0.0), (GO_TW + 1.0, 4.6)])
    d_zo = Along(6.4, 9.3, -0.72, [(GO_ZO, 0.0), (GO_ZO + 0.9, 3.7)])
    # (the weight back and down before it goes forward: he a good deal, she hardly)
    back = lambda t0, k: (lambda t: (keys(t, [(t0 - 0.12, 0.0), (t0 + 0.02, -0.04 * k), (t0 + 0.3, 0.0)]), keys(t, [(t0 - 0.12, 0.0), (t0 + 0.02, -0.032 * k), (t0 + 0.3, -0.01 * k), (t0 + 0.5, 0.0)])))
    _RUNS['tw_off'] = R9.Run(M9.TW_LEG, lambda t: side_xz(d_tw(t), keys(t, [(GO_TW, 0.3), (GO_TW + 1.2, TW_SIDE)])), 6.4, 9.25, M.HIP_H, ground,
                             feet0=stand_feet(M9.TW_LEG, a0, yaw0 + 14)[0], first='r', go=GO_TW, lift0=GO_TW + 0.05, phase0=0.45, shift=back(GO_TW, 1.0))
    _RUNS['zo_off'] = R9.Run(M9.ZO_LEG, lambda t: side_xz(d_zo(t), keys(t, [(GO_ZO, -0.3), (GO_ZO + 1.2, -0.42)])), 6.4, 9.25, M3.ZOE_HIP, ground,
                             feet0=stand_feet(M9.ZO_LEG, b0, yaw0 - 14, fl=(-0.1, -0.01), fr=(0.1, -0.01))[0], first='l', go=GO_ZO, lift0=GO_ZO + 0.05, phase0=0.4,
                             shift=back(GO_ZO, 0.35), cadence=cad_zo, vig=0.85, fold=0.85, width=0.045)
    # 3. his chase, up to the leap: the last landing is the foot he leaps from, after a low stride
    def tw_path(t):
        rel, off = tw_rel(t)
        return side_xz(garc(t) + rel, off)
    q0, _ = tw_path(LEAP)
    pmL = pram_at(LAND)[0] @ M9.sprung(*spring_at(LAND))
    y1 = (step_feet(pmL) + pmL[:3, 1] * (M.HIP_H - CROUCH_TD))[1]
    yb = 0.52
    vy = (y1 - (ground(q0[0], q0[1]) + yb)) / (LAND - LEAP) + 0.5 * GRAV * (LAND - LEAP)
    _RUNS['tw_chase'] = R9.Run(M9.TW_LEG, tw_path, 9.2, LEAP, M.HIP_H, ground, first='l', last_td=LEAP - 0.115, last_lift=LEAP,
                               yfix=(LEAP - 0.3, LEAP - 0.075, 0.44, LEAP, yb, vy), swing_ext=leap_foot)
    # 3-5. her run behind them, from the yard's end to where she stops at the pram under the gantry
    pmE = pram_at(STOP + 1.0)[0]
    bE = (pmE @ np.array([-0.3, 0, 0.72, 1.0]))[:3]
    yawE = math.degrees(math.atan2(-pmE[0, 2], -pmE[2, 2]))
    d_z2 = Along(9.2, ZO_STOP, garc(9.2) - 3.4, [(9.2, 3.5), (LEAP, 3.4), (13.5, 3.0), (15.6, 2.9), (17.5, 3.0), (19.2, 2.9), (19.9, 2.3), (20.4, 1.1), (ZO_STOP, 0.0)],
                 d1=arc_of(WAY_LEN) - 0.72)
    _RUNS['zo'] = R9.Run(M9.ZO_LEG, lambda t: side_xz(d_z2(t), keys(t, [(19.2, -0.42), (ZO_STOP - 0.1, -0.3)])), 9.2, ZO_STOP, M3.ZOE_HIP, ground, first='r',
                         stop=(ZO_STOP, stand_feet(M9.ZO_LEG, bE, yawE - 14, fl=(-0.1, -0.01), fr=(0.1, -0.01))[0]), cadence=cad_zo, vig=0.85, fold=0.85,
                         width=0.045, phase0=0.37)
    _RUNS['zo_end'] = (bE, yawE)
    return _RUNS


def run_pose(who, R, t, st):
    """What the body does over a run's legs at time t: the hips turn with the legs and the shoulders against them, the body
    leans into its speed (and more as it gathers it), the head stays to the front, the hair comes after. Returns the pose, the
    arms' swing ({'l': -1 back .. 1 forward}), the way the hips face (degrees), the 'r' hip's drop."""
    q, ph, sg, v = st['q'], st['phase'], st['sig0'], st['speed']
    c = lambda lag: sg * math.cos(math.pi * ph - lag)
    acc = (R.body(t + 0.16)[2] - R.body(t - 0.16)[2]) / 0.32      # (over a third of a second: the lean must not twitch)
    yaw = math.degrees(math.atan2(st['heading'][0], st['heading'][1]))
    bobl = math.cos(2 * math.pi * (ph - 0.15) - 1.0)            # (what follows the body's rise and fall, late)
    if who == 'tw':
        lean = (5 + 2.5 * min(v, 4.5)) * SMOOTH(v / 1.5) + max(-8.0, min(12.0, 3.0 * acc))
        pose = dict(lean=lean, twist=20 * q * c(0.25), hunch=0.3 * q, tail_nod=-18 * q + 9 * q * bobl, tail_sway=5 * q * c(0.9), tail_turn=0.0, tail_lift=0.0)
        pose['head_pitch'] = -0.55 * lean + 2.0 * q * math.cos(2 * math.pi * (ph - 0.15) - 0.4)
        pose['head_yaw'] = -0.8 * pose['twist']
        yaw_p = -9.0 * q * c(0.0)
        swing = {'l': c(0.3) * q, 'r': -c(0.3) * q}
    else:
        lean = (4 + 2.6 * min(v, 4.5)) * SMOOTH(v / 1.5) + max(-8.0, min(10.0, 3.0 * acc))
        pose = zoe_face(('worried', 0.8))
        pose.update(lean=lean, twist=22 * q * c(0.3), tip=2.5 * q * c(0.5), hair_sway=10 * q * c(1.0), hair_nod=5 * q + 8 * q * bobl, brow_up=0.5, mouth_open=0.3)
        pose['head_pitch'] = pose.get('head_pitch', 0.0) - 0.5 * lean + 2.5 * q * math.cos(2 * math.pi * (ph - 0.15) - 0.4)
        pose['head_yaw'] = -0.8 * pose['twist']
        pose['head_roll'] = -pose['tip']
        yaw_p = -11.0 * q * c(0.0)
        swing = {'l': c(0.2) * q, 'r': -c(0.2) * q}
    return pose, swing, yaw + yaw_p, -0.012 * q * sg * math.sin(math.pi * ph)


def run_arms(who, bm, pose, swing, back=0.0):
    """A runner's arms: bent at the elbow, swung from the shoulder against the legs, the hand coming up before the chest and going
    back past the hip. bm: the body's frame (world); back: both arms thrown back (before a leap). Returns hands and the elbows' poles."""
    hands, poles = {}, {}
    W = lambda q_, w_=1.0: (bm @ np.array([q_[0], q_[1], q_[2], w_]))[:3]
    for side, key in ((-1, 'l'), (1, 'r')):
        sw = swing[key] * (1 - back) - 1.15 * back
        if who == 'tw':
            sy = 0.305 + pose.get('hunch', 0.0) * 0.03
            sh = vec(side * 0.172, sy - 0.005, 0.0)
            th = math.radians(-8 + 47 * sw); be = math.radians(98 - 12 * sw - 30 * back)
            ua = unit(vec(side * 0.10, -math.cos(th), math.sin(th)))
            el = sh + ua * 0.18
            fa = unit(vec(-side * (0.2 + 0.14 * max(sw, 0.0)), -math.cos(th + be), math.sin(th + be)))
            palm = el + fa * 0.24
            hands['hand_' + key] = (W(palm), W(fa, 0.0), W(vec(-side, 0, 0), 0.0), 0.8, 0.1)
        else:
            sy = 0.30 + pose.get('hunch', 0.0) * 0.025
            sh = vec(side * 0.13, sy - 0.01, 0.0)
            th = math.radians(-6 + 40 * sw); be = math.radians(104 - 8 * sw)
            ua = unit(vec(side * 0.12, -math.cos(th), math.sin(th)))
            el = sh + ua * 0.195
            fa = unit(vec(-side * (0.3 + 0.25 * max(sw, 0.0)), -math.cos(th + be), math.sin(th + be)))
            palm = el + fa * (0.19 + 0.0528)
            hands['hand_' + key] = (W(palm), W(fa, 0.0), W(vec(-side, 0, 0.2), 0.0), 0.75, 0.1, 0.5)
        poles['hand_' + key] = el - sh
    return hands, poles


def runner(s, who, t, R, face=None, stand=None, yaw_add=0.0, lift=0.0, move=None, arms=None, back=0.0, feet=None, mode='run'):
    """One of them on a run's legs (who: 'tw' / 'zo'). face: settings laid over the run's pose (a lean is added to its own).
    stand: (weight, pose, hands) -- the standing acting the run comes out of or goes into (hands: {'hand_l': a hand or (weight,
    hand)}, the others hanging); lift: both feet and the hips up off the ground (a start of fright); move: the hips moved off
    their place (leaning in over feet that stay); arms: a function (hands, poles, state) -> hands, poles that has the last word
    on the hands; back: both arms thrown back."""
    st = R.at(t)
    pose, swing, yaw, hip_drop = run_pose(who, R, t, st)
    for k, v in (face or {}).items():
        pose[k] = pose.get(k, 0.0) + v if k == 'lean' else v
    w = 0.0
    if stand:
        w, sp, sh = stand
        pose = blend_pose(pose, sp, w, POSE0 if who == 'tw' else dict(POSE0, **M3.ZOE_POSE))
    yaw += yaw_add
    up = vec(0, lift, 0)
    pelvis = st['pelvis'] + up + (0 if move is None else move)
    ft = feet or {k: (f[0] + up, f[1], f[2]) for k, f in st['feet'].items()}
    down = {k: bool(st['down'][k] and lift <= 0) for k in ('l', 'r')}
    bm = tw_body(pelvis, yaw, pose) if who == 'tw' else zo_chest(pelvis, yaw, pose)
    hands, poles = run_arms(who, bm, pose, {k: v * (1 - w) for k, v in swing.items()}, back)
    if stand and w > 0:
        sh = weigh_hands(who, pelvis, yaw, pose, sh)
        for key in ('hand_l', 'hand_r'):
            side = -1 if key == 'hand_l' else 1
            hands[key] = blend_hand(hands[key], sh[key], w)
            poles[key] = mix(unit(poles[key]), unit((TW_POLE if who == 'tw' else ZO_POLE)(side)), w)
    if arms:
        hands, poles = arms(hands, poles, dict(st, pelvis=pelvis, yaw=yaw, pose=pose, bm=bm))
    if who == 'tw':
        return twinsen9(s, pelvis, yaw, pose, ft, hands, poles, hip_drop * (1 - w), mode=mode, down=down), st
    return zoe9(s, pelvis, yaw, pose, ft, hands, poles, hip_drop * (1 - w), mode=mode, down=down), st


def weave_more(t):
    """How much farther the wheels roll for the pram's weaving than its way is long (metres)."""
    if 'weave' not in _RUNS:
        ts = np.arange(BEND - 0.4, 17.3, 1.0 / 240)
        v = np.array([(garc(x + 0.01) - garc(x - 0.01)) / 0.02 for x in ts]); dw = np.array([(weave(x + 0.01) - weave(x - 0.01)) / 0.02 for x in ts])
        _RUNS['weave'] = (ts, np.concatenate([[0.0], np.cumsum((np.hypot(v, dw) - v)[1:] / 240)]))
    ts, ex = _RUNS['weave']
    return float(np.interp(t, ts, ex))


def spring_at(t):
    """The pram's body on its springs at time t (models9.sprung's dy, pitch, roll): it takes his weight as he lands on the step --
    down, back up, and a little lower while he rides -- and rolls out of the baby's bends on its four wheels."""
    dy = pitch = roll = 0.0
    tau = t - LAND
    if 0 < tau and t < STOP + 0.15:
        k = math.sin(2 * math.pi * tau / 0.42) * math.exp(-tau / 0.16)
        rides = keys(t, [(LAND, 0.0), (LAND + 0.3, 1.0), (STOP - 0.1, 1.0), (STOP + 0.15, 0.0)])
        dy = 0.055 * k + 0.008 * rides; pitch = 4.5 * k + 0.8 * rides
    if BEND - 0.3 < t < 17.2:
        roll = -3 * (weave(t + 0.03) - weave(t - 0.03)) / 0.06
    return dy, pitch, roll


def pram_now(s, t, inside=True):
    """The pram where it is, running: its engine's shiver, its smoke, the wheel in the mittens. Returns its frame on the ground,
    its body's frame on the springs, the little wheel's turn, its speed."""
    pm, roll, v = pram_at(t)
    w = weave(t)
    if BEND - 0.3 < t < 17.2:
        dw = (weave(t + 0.03) - weave(t - 0.03)) / 0.06
        pm = pm @ T(w, 0, 0) @ Ry(math.degrees(math.atan2(dw, max(v, 0.5))))
    steer = 60 * (weave(t + 0.25) - weave(t)) + 6 * math.sin(t * 7.0)
    running = 1.0 if CATCH <= t < STOP else 0.0
    the_pram(s, t, pm, roll, steer=steer, running=running, inside=inside)
    if t > CATCH:
        smoke(s, t, CATCH, STOP)
    return pm, pm @ M9.sprung(*spring_at(t)), steer, v


def pram_body(t):
    """The pram's body's frame at time t (the weave and the springs in it), without drawing it."""
    pm, roll, v = pram_at(t)
    if BEND - 0.3 < t < 17.2:
        dw = (weave(t + 0.03) - weave(t - 0.03)) / 0.06
        pm = pm @ T(weave(t), 0, 0) @ Ry(math.degrees(math.atan2(dw, max(v, 0.5))))
    return pm @ M9.sprung(*spring_at(t))


def step_feet(pm):
    """Where he stands on the pram's step (the middle of his feet, world)."""
    return (pm @ np.append(M9.P((0.0, M9.STEP[1] + 0.016, M9.STEP[2] + 0.02)), 1.0))[:3]


def handle_at(pm, x, up=0.0, back=0.0):
    return (pm @ np.append(M9.P((x, M9.HANDLE[1] + up, M9.HANDLE[2] + back)), 1.0))[:3]


TUCK = 0.1                 # how far behind his feet his hips are, riding the step
FOOT_X = 0.1               # his feet's place on the step, each side of its middle


def ride_foot(pmb, key):
    """A foot on the step: (ankle, forward, up) -- he faces the hood: his 'l' side is the pram's +x."""
    sgn = 1 if key == 'l' else -1
    a = math.radians(-sgn * 14.0)
    fwd = -pmb[:3, 2]; x = pmb[:3, 0]; up = pmb[:3, 1]
    way = unit(fwd * math.cos(a) + x * math.sin(a))
    return step_feet(pmb) + x * sgn * FOOT_X + up * M9.TW_LEG['ankle_h'], way, up


def ride_grips(pmb, curl=0.8):
    fwd = -pmb[:3, 2]
    return dict(hand_l=(handle_at(pmb, 0.13, 0.03), fwd + vec(0, -0.5, 0), vec(0, -1, 0) - fwd * 0.2, curl, 0.2),
                hand_r=(handle_at(pmb, -0.13, 0.03), fwd + vec(0, -0.5, 0), vec(0, -1, 0) - fwd * 0.2, curl, 0.2))


def tw_riding(s, t, pmb, pose, fist=0.0, crouch=0.18, tuck=TUCK, tip=0.0, hands=None):
    """Twinsen on the step, his hands on the handle (fist: one of them up in the air); tip: leant to his side, his feet and his
    hands staying where they are."""
    yaw = math.degrees(math.atan2(-pmb[0, 2], -pmb[2, 2]))
    fwd = -pmb[:3, 2]; up = pmb[:3, 1]
    p = dict(pose)
    p.setdefault('lean', 26.0)
    feet_mid = step_feet(pmb)
    pelvis = feet_mid - fwd * tuck + up * (M.HIP_H - crouch)
    hands = dict(hands or ride_grips(pmb))
    if fist > 0:
        top = feet_mid - fwd * tuck + vec(0, 1.32, 0) + pmb[:3, 0] * -0.3 + fwd * 0.05
        h = hands['hand_r']
        hands['hand_r'] = (mix(h[0], top, fist), unit(mix(h[1], vec(0, 1, 0), fist)), unit(mix(h[2], fwd, fist)), 0.95, 0.1)
    feet = {k: ride_foot(pmb, k) for k in ('l', 'r')}
    note(s, 'tw', grip_l=np.linalg.norm(hands['hand_l'][0] - handle_at(pmb, 0.13, 0.03)), grip_r=np.linalg.norm(hands['hand_r'][0] - handle_at(pmb, -0.13, 0.03)) if fist <= 0 else 0.0)
    return twinsen9(s, pelvis, yaw, p, feet, hands, tip=tip, mode='ride')


# ---------------------------------------------------------------- the leap on to the step
def leap():
    """The leap's numbers: where his hips leave the ground and where they are as his feet meet the step, a throw under gravity
    between the two."""
    if 'leap' not in _RUNS:
        R = runs()['tw_chase']
        p0 = R.body(LEAP)[0]
        pmL = pram_body(LAND)
        fwd = -pmL[:3, 2]
        p1 = step_feet(pmL) - fwd * TUCK_TD + pmL[:3, 1] * (M.HIP_H - CROUCH_TD)
        dt = LAND - LEAP
        vel = (p1 - p0) / dt
        vel[1] += 0.5 * GRAV * dt
        vp = (pram_body(LAND)[:3, 3] - pram_body(LAND - 0.02)[:3, 3]) / 0.02
        h = R.body(LEAP - 1e-4)[1]
        _RUNS['leap'] = dict(p0=p0, vel=vel, p1=p1, vp=vp, yaw0=math.degrees(math.atan2(h[0], h[1])), v_end=vel - vec(0, GRAV * dt, 0))
    return _RUNS['leap']


def leap_hips(t):
    """His hips in the air (LEAP..LAND) and as the step takes him (after): world place, and his hips' frame's yaw."""
    L = leap()
    pmb = pram_body(t)
    yaw1 = math.degrees(math.atan2(-pmb[0, 2], -pmb[2, 2]))
    if t <= LAND:
        tau = t - LEAP
        p = L['p0'] + L['vel'] * tau - vec(0, 0.5 * GRAV * tau * tau, 0)
        return p, L['yaw0'] + (yaw1 - L['yaw0']) * SMOOTH(tau / (LAND - LEAP))
    tau = t - LAND
    fwd = -pmb[:3, 2]; up = pmb[:3, 1]
    rel = L['v_end'] - L['vp']                       # how he comes at the pram
    tuck = float(R9.hermite(tau, [0.0, 0.17, 0.55], [vec(TUCK_TD), vec(-0.01), vec(TUCK)], vec(-float(rel @ fwd)), vec(0.0))[0])
    crouch = float(R9.hermite(tau, [0.0, 0.12, 0.5], [vec(CROUCH_TD), vec(0.2), vec(0.18)], vec(-float(rel[1])), vec(0.0))[0])
    return step_feet(pmb) - fwd * tuck + up * (M.HIP_H - crouch), yaw1


def leap_foot(key, t, t_lift, ankle, vel, pitch, way):
    """A foot of his after it has left the ground for the last time (run9's swing_ext): the first drawn up before him, the one he
    leapt from trailing, both down on to the step."""
    lead = t_lift < LEAP - 0.01
    t_land = LAND - 0.02 if lead else LAND + 0.03
    pmb = pram_body(max(t, t_land))
    if t >= t_land:
        a, f, u = ride_foot(pmb, key)
        return a, f, 0.0
    tm = LEAP + (0.10 if lead else 0.2)
    pel, yaw = leap_hips(tm)
    h = vec(math.sin(math.radians(yaw)), 0, math.cos(math.radians(yaw)))
    right = vec(h[2], 0, -h[0])
    sgn = -1 if key == 'l' else 1
    mid = pel + h * (0.25 if lead else -0.06) + vec(0, -0.26 if lead else -0.24, 0) + right * sgn * 0.085
    end, f_end, _ = ride_foot(pram_body(t_land), key)
    v_end = (ride_foot(pram_body(t_land), key)[0] - ride_foot(pram_body(t_land - 0.02), key)[0]) / 0.02 + h * 0.5 + vec(0, -1.0, 0)
    pos = R9.hermite(t, [t_lift, tm, t_land], [ankle, mid, end], vel, v_end)
    a = float(R9.hermite(t, [t_lift, tm, t_land], [vec(pitch), vec(25.0 if lead else 78.0), vec(4.0)])[0])
    w = SMOOTH((t - t_lift) / (t_land - t_lift))
    g = unit(np.asarray(way, float) * (1 - w) + f_end * w)
    return pos, unit(vec(g[0], 0, g[2])), a


# ---------------------------------------------------------------- 2. the yard: it goes
def off_frame(s, u, L):
    t = s.time
    place(s, t)
    pm, pmb, steer, v = pram_now(s, t)
    mittens(s, pmb, 1.0, steer)
    pm0, _, _ = pram_at(0.0)
    RR = runs()
    look = keys(t, [(LOOK, 0.0), (LOOK + 0.2, 1.0), (RUN, 1.0), (RUN + 0.2, 0.0)])
    st = keys(t, [(6.3, 0.0), (6.9, 1.0)])                   # they straighten, slowly, their hands still out
    hop = lambda t0: max(0.0, 1 - ((t - t0) / 0.13) ** 2)    # a jump of fright as they see each other see it
    ja, jb = hop(RUN - 0.17), hop(RUN - 0.13)
    tw = dict(head_pitch=-6 - 10 * st, head_yaw=40 * look, lids=0.02, eye_big=1.2, pupil=0.7, smile=-0.5, mouth_open=0.4, brow_up=1.0, tail_lift=0.6 + 0.4 * ja,
              hunch=1.2 + 1.2 * ja, gaze=(-0.3 * look, 0.0), lean=52 - 26 * st)
    zo = zoe_face(('worried', 0.9)); zo.update(head_pitch=-6 - 10 * st, head_yaw=-40 * look, brow_up=0.9, mouth_open=0.35, gaze=(0.3 * look, 0.0), lean=50 - 26 * st,
                                               hunch=1.2 * jb)
    a = (pm0 @ np.array([0.3, 0, 0.74, 1.0]))[:3] + vec(0, 0.085 * ja, 0); b = (pm0 @ np.array([-0.3, 0, 0.72, 1.0]))[:3] + vec(0, 0.07 * jb, 0)
    fwd = -pm0[:3, 2]
    twh = dict(hand_l=(a + fwd * 0.42 + vec(0, 0.8, 0) + pm0[:3, 0] * 0.05, fwd + vec(0, -0.2, 0), vec(0, -1, 0), 0.25, 0.5),
               hand_r=(a + fwd * 0.42 + vec(0, 0.8, 0) - pm0[:3, 0] * 0.3, fwd + vec(0, -0.2, 0), vec(0, -1, 0), 0.25, 0.5))
    zoh = dict(hand_r=(b + fwd * 0.4 + vec(0, 0.86, 0) + pm0[:3, 0] * 0.05, fwd + vec(0, -0.3, 0), vec(0, -1, 0), 0.2, 0.5, 0.3),
               hand_l=(b + fwd * 0.4 + vec(0, 0.86, 0) + pm0[:3, 0] * 0.28, fwd + vec(0, -0.3, 0), vec(0, -1, 0), 0.2, 0.5, 0.3))
    # each comes out of the fright into the run: the weight back and down as the feet land, then forward; the first step short
    gt, gz = SMOOTH((t - (GO_TW - 0.1)) / 0.4), SMOOTH((t - (GO_ZO - 0.1)) / 0.4)
    runner(s, 'tw', t, RR['tw_off'], face=dict(lids=0.03, eye_big=1.15, smile=-0.4, mouth_open=0.5, brow_up=0.9),
           stand=(1 - gt, live(tw, t, 1, sway=0.2, noblink=True), twh), yaw_add=14 * (1 - SMOOTH((t - GO_TW) / 0.45)), lift=0.085 * ja)
    runner(s, 'zo', t, RR['zo_off'], stand=(1 - gz, live(zo, t, 2, sway=0.2, noblink=True), zoh), yaw_add=-14 * (1 - SMOOTH((t - GO_ZO) / 0.45)), lift=0.07 * jb)
    e = spline(u, [(0.0, vec(-5.3, 0.5 + S9.YARD, 9.0)), (L, vec(-5.1, 0.56 + S9.YARD, 9.2))])
    tg = spline(u, [(0.0, vec(-1.2, 0.62 + S9.YARD, 5.4)), (1.2, vec(-1.6, 0.62 + S9.YARD, 5.5)), (L, vec(-2.6, 0.6 + S9.YARD, 6.0))])
    s.look(e, tg, 34)
    s.post = dict(glow=0.25, t=t)


# ---------------------------------------------------------------- 3. from the pram: the chase
def chase_frame(s, u, L):
    t = s.time
    place(s, t)
    pm, pmb, steer, v = pram_now(s, t)
    gig = keys(t, [(GIGGLE - 0.1, 0.0), (GIGGLE + 0.1, 1.0), (GIGGLE + 0.7, 1.0), (GIGGLE + 0.95, 0.0)])
    wave = None
    if gig > 0:                # a mitten lets go of the wheel and waves at him
        eye = M9.P(M9.EYE)
        wave = (-1, mix(M9.P(M9.WHEEL_C) + vec(0.06, 0.0, 0.0), eye + vec(0.085, 0.085 + 0.012 * math.sin(t * 22), 0.2), gig))
    mittens(s, pmb, 1.0, steer, wave=wave)
    fwd = -pmb[:3, 2]
    RR = runs(); R = RR['tw_chase']
    rw = keys(t, [(REACH, 0.0), (REACH + 0.45, 1.0), (BUMP + 0.05, 1.0), (BUMP + 0.3, 0.0)])
    miss = keys(t, [(BUMP, 0.0), (BUMP + 0.12, 1.0), (BUMP + 0.6, 1.0), (LEAP - 0.2, 0.0)])
    face = dict(lids=0.05, eye_big=1.12, smile=-0.35 - 0.3 * miss, mouth_open=0.45 + 0.2 * math.sin(t * 9) + 0.3 * miss, brow_up=0.8, brow_in=0.5, gaze=(0.0, -0.35),
                lean=10 * rw + 14 * miss, tail_lift=0.3 * miss)
    prep = keys(t, [(LEAP - 0.32, 0.0), (LEAP - 0.1, 1.0), (LEAP, 0.55)])            # both arms go back as he gathers himself for it
    if t < LEAP:
        hb = handle_at(pmb, 0.1, 0.04 - 0.1 * miss, 0.12 - 0.1 * rw)

        def arms(hands, poles, st):
            hands['hand_l'] = blend_hand(hands['hand_l'], (hb, fwd + vec(0, -0.2, 0), vec(0, -1, 0), 0.3 + 0.6 * miss, 0.3), rw)
            poles['hand_l'] = mix(unit(poles['hand_l']), unit(TW_POLE(-1)), rw)
            return hands, poles
        runner(s, 'tw', t, R, face=face, arms=arms, back=prep)
    else:
        ride = keys(t, [(LEAP, 0.0), (LAND, 1.0)])
        fear = keys(t, [(LEAP, 0.4), (LAND, 1.0), (GIGGLE, 1.0), (GIGGLE + 0.45, 0.25), (GRIN, 0.0)])
        down = keys(t, [(GIGGLE, 0.0), (GIGGLE + 0.3, 1.0), (GRIN - 0.1, 1.0), (GRIN + 0.25, 0.0)])
        grin = keys(t, [(GRIN - 0.1, 0.0), (GRIN + 0.3, 1.0)])
        land = keys(t, [(LAND, 0.0), (LAND + 0.1, 1.0), (LAND + 0.4, 0.0)])           # the squash as he lands
        w = weave(t)
        pose = dict(fear=fear, lids=0.1 - 0.05 * grin, mouth_open=0.75 * fear + 0.45 * grin * (0.8 + 0.2 * math.sin(t * 13)), mouth_wide=1.0 + 0.2 * grin,
                    smile=0.2 + 0.8 * grin, cheeks=0.9 * grin, brow_up=1.0 * fear + 0.6 * grin, brow_in=0.8 * fear,
                    head_pitch=20 + 10 * down - 14 * grin, gaze=(0.0, -0.4 * down + 0.45 * grin - 0.3 * fear),
                    tail_lift=0.75 * fear + 0.35 * grin, tail_turn=0.0, tail_nod=-30 + 6 * math.sin(t * 17), tail_sway=4 * math.sin(t * 13),
                    lean=22 - 3 * grin + 6 * land, hunch=1.4 * fear, head_roll=-14 * w / 0.55)
        pose = blend_pose(pose, live(pose, t, 1, sway=0.2, noblink=fear > 0.3), SMOOTH(ride))
        if t < LAND + 0.5:
            # off the ground: a throw under gravity from his last stride to the step, his feet drawn up and put down on it,
            # his hands out to the handle before they are; then the step takes him: he sinks on it and comes back up
            Lp = leap()
            st0 = R.at(LEAP - 1e-4)
            p0, sw0, yaw0, _ = run_pose('tw', R, LEAP - 1e-4, st0)
            for k_, v_ in face.items():
                p0[k_] = p0.get(k_, 0.0) + v_ if k_ == 'lean' else v_
            pelvis, yaw1 = leap_hips(t)
            ws = SMOOTH((t - LEAP) / 0.22)
            lean = float(R9.hermite(t, [LEAP, LEAP + 0.16, LAND, LAND + 0.12, LAND + 0.5], [vec(p0['lean']), vec(38.0), vec(30.0), vec(36.0), vec(pose['lean'])])[0])
            q = blend_pose(p0, pose, ws)
            q['lean'] = lean
            yaw = yaw0 + (yaw1 - yaw0) * SMOOTH(ride)
            take = R.steps[-1][1]
            lands = {take: LAND + 0.03, ('r' if take == 'l' else 'l'): LAND - 0.02}
            st = R.at(t)
            feet = {k: (ride_foot(pmb, k) if t >= lands[k] else st['feet'][k]) for k in ('l', 'r')}
            bm = tw_body(pelvis, yaw, q)
            wh = SMOOTH((t - (LEAP - 0.02)) / 0.2)                  # his hands: from thrown back to the handle, there before his feet are
            hands, poles = run_arms('tw', bm, q, {k: v_ * (1 - wh) for k, v_ in sw0.items()}, back=0.55 * (1 - wh))
            grips = ride_grips(pmb, curl=0.35 + 0.45 * SMOOTH((t - (LEAP + 0.14)) / 0.1))
            for key in ('hand_l', 'hand_r'):
                hands[key] = blend_hand(hands[key], grips[key], wh)
                poles[key] = mix(unit(poles[key]), unit(TW_POLE(-1 if key == 'hand_l' else 1)), wh)
            if wh >= 1:
                note(s, 'tw', grip_l=np.linalg.norm(hands['hand_l'][0] - handle_at(pmb, 0.13, 0.03)), grip_r=np.linalg.norm(hands['hand_r'][0] - handle_at(pmb, -0.13, 0.03)))
            twinsen9(s, pelvis, yaw, q, feet, hands, poles, mode='leap' if t < LAND - 0.02 else 'ride')
        else:
            tw_riding(s, t, pmb, pose, crouch=0.18, tip=-8 * w / 0.55)
    runner(s, 'zo', t, RR['zo'])
    bump = keys(t, [(BUMP, 0.0), (BUMP + 0.08, 1.0), (BUMP + 0.5, 0.0)])
    sh = (0.004 * math.sin(t * 70) + 0.02 * bump * math.sin(t * 40), 0.004 * math.sin(t * 83 + 1) + 0.03 * bump * math.sin(t * 31))
    pov(s, pmb, slid=keys(t, [(BUMP, 0.0), (BUMP + 0.25, 1.0)]), pitch=keys(t, [(9.2, 27.0), (LEAP, 29.0), (LAND + 0.25, 45.0)]), fov=keys(t, [(9.2, 54.0), (LEAP, 56.0), (LAND + 0.25, 64.0)]), shake=sh,
        yaw=keys(t, [(9.2, 31.0), (LEAP, 27.0), (LAND + 0.25, 0.0)]))
    s.post = dict(glow=0.25, t=t)


# ---------------------------------------------------------------- 4. the start line
def line_frame(s, u, L):
    t = s.time
    place(s, t)
    pm, pmb, steer, v = pram_now(s, t)
    mittens(s, pmb, 1.0, steer)
    fist = keys(t, [(CROSS - 0.5, 0.0), (CROSS - 0.1, 1.0), (CROSS + 0.9, 1.0), (CROSS + 1.3, 0.0)])
    w = weave(t)
    pose = dict(lids=0.08, smile=1.0, cheeks=0.9, mouth_open=0.5, mouth_wide=1.2, brow_up=0.6, head_pitch=-6, tail_lift=0.4, tail_turn=0.0, tail_nod=-30 + 6 * math.sin(t * 17),
                lean=24 - 10 * fist, head_roll=-14 * w / 0.55)
    tw_riding(s, t, pmb, live(pose, t, 1, sway=0.2), fist=fist, tip=-8 * w / 0.55)
    call = 0.5 + 0.5 * math.sin(t * 5.1)
    out = keys(t, [(16.1, 0.0), (16.5, 1.0), (17.5, 1.0), (18.0, 0.0)])               # an arm out after them, as they take the line

    def arms(hands, poles, st):
        m = T(*st['pelvis']) @ Ry(st['yaw'])
        q = (m @ np.array([0.2, 0.52 + 0.06 * math.sin(t * 8.5), 0.3, 1.0]))[:3]
        hands['hand_r'] = blend_hand(hands['hand_r'], (q, (m @ np.array([0.1, 0.5, 1.0, 0]))[:3], (m @ np.array([0, -0.3, 1.0, 0]))[:3], 0.05, 0.7, 0.1), out)
        return hands, poles
    runner(s, 'zo', t, runs()['zo'], face=dict(mouth_open=0.3 + 0.4 * call, lean=3 * math.sin(t * 2.3)), arms=arms)
    e = vec(-8.7, 0.45 + 0.25, S9.GANTRY_Z + 3.4)
    p = pm[:3, 3]
    # (a nearer lens while they are far up the road, opening as they come: the people are a third of the picture's height from the
    #  shot's first frame, not an eighth; the same place for the camera, the same line crossed)
    follow = keys(t, [(15.6, 0.85), (CROSS, 0.8), (18.3, 0.0)])
    tg = mix(vec(-7.3, 1.35, S9.GANTRY_Z - 2.0), p + vec(0, 0.72, 0) - pm[:3, 2] * -0.9 * keys(t, [(15.6, 1.0), (CROSS, 0.0)]), follow)
    s.look(e, tg, float(R9.hermite(t, [15.6, 16.6, CROSS, 18.2], [vec(13.5), vec(19.0), vec(33.0), vec(36.0)])[0]))
    s.post = dict(glow=0.25, t=t)


# ---------------------------------------------------------------- 5. from the pram: home
def home_frame(s, u, L):
    t = s.time
    place(s, t)
    pm, roll, v = pram_at(t)
    the_pram(s, t, pm, roll)
    smoke(s, t, CATCH, STOP)
    cup = keys(t, [(CUP, 0.0), (CUP + 0.35, 1.0)])
    eye = M9.P(M9.EYE)
    rat = keys(t, [(CUP + 0.3, 0.0), (CUP + 0.4, 1.0), (MELT + 0.2, 1.0), (MELT + 0.6, 0.0)])
    held = mix(M9.P(M9.WHEEL_C) + vec(-0.05, 0, 0), eye + vec(-0.012, -0.05, 0.2), cup) + vec(0.012 * math.sin(t * 24) * rat, 0, 0)
    mittens(s, pm, 1.0, 0.0, wave=(1, held) if cup > 0 else None)
    if cup > 0:
        with s.push(pm):
            M9.rattle(s, tuple(held + vec(0, 0.034, 0.0)), vec(0.06 + 0.22 * math.sin(t * 24) * rat, 0.9, -0.5 + 0.72 * cup), size=0.6)
    tw_in = keys(t, [(TW_UP, 0.0), (TW_UP + 0.5, 0.9), (MELT, 0.9), (LAST, 1.0)])
    zo_in = keys(t, [(ZO_BACK, 0.0), (ZO_BACK + 0.45, 0.75), (MELT, 0.75), (LAST, 1.0)])
    pant = lambda k: 0.5 + 0.5 * math.sin(t * 9.5 + k)
    puffed = keys(t, [(TW_UP, 1.0), (MELT, 0.7), (LAST, 0.15)])
    glare = keys(t, [(GLARE, 0.0), (GLARE + 0.25, 1.0), (CUP + 0.25, 1.0), (MELT, 0.0)])
    sheep = keys(t, [(GLARE + 0.2, 0.0), (GLARE + 0.5, 1.0), (CUP + 0.3, 1.0), (MELT, 0.0)])
    melt = keys(t, [(MELT - 0.2, 0.0), (LAST - 0.2, 1.0)])
    seen = keys(t, [(CUP + 0.2, 0.0), (CUP + 0.45, 1.0)])               # they look down at the rattle
    tw = dict(head_pitch=-4 + 5 * sheep - 3 * melt, head_yaw=-6 + 16 * sheep * (1 - seen) + 4 * melt, head_roll=-7 * melt,
              gaze=(-0.5 * sheep * (1 - seen), -0.3 * seen - 0.1), lids=0.1 + 0.25 * sheep * (1 - seen), lid_tilt=6 + 8 * sheep * (1 - seen) + 4 * melt,
              smile=0.9 - 0.75 * sheep * (1 - seen) + 0.1 * melt, cheeks=0.7 - 0.5 * sheep * (1 - seen) + 0.3 * melt,
              mouth_open=0.4 * puffed * pant(0) * (1 - 0.6 * sheep) + 0.12 * melt, mouth_wide=1.1, brow_up=0.5 + 0.4 * sheep, brow_in=0.5 * sheep + 0.8 * melt,
              hunch=1.0 * puffed * pant(0) + 1.2 * sheep * (1 - seen), tail_nod=14 * sheep * (1 - seen))
    zo = zoe_face(('smiling', melt))
    zo.update(head_pitch=-4 + 3 * melt, head_yaw=6 - 44 * glare * (1 - seen) - 4 * melt, head_roll=8 * melt,
              gaze=(0.5 * glare * (1 - seen), -0.3 * seen - 0.1), brow_in=-1.0 * glare * (1 - melt) + 0.6 * melt, brow_up=-0.5 * glare * (1 - melt) + 0.5 * melt,
              lids=0.3 + 0.15 * glare * (1 - melt) - 0.14 * melt, lid_tilt=-10 * glare * (1 - melt) + 8 * melt, smile=-0.5 * (1 - melt) + 2.2 * melt, mouth_wide=1.0 + 0.25 * melt,
              mouth_open=0.35 * (1 - melt) * pant(2) * (1 - 0.7 * glare) + 0.14 * melt, hunch=1.0 * (1 - melt) * pant(2), cheeks=0.0, lids_low=0.0)
    close = keys(t, [(MELT, 0.0), (LAST, 1.0)])                      # cheek to cheek: they lean together over feet that stay where they are
    a0 = (pm @ np.array([0.34, 0, 0.74, 1.0]))[:3]; b0 = (pm @ np.array([-0.3, 0, 0.72, 1.0]))[:3]
    a = a0 - pm[:3, 0] * 0.03 * close; b = b0 + pm[:3, 0] * 0.03 * close
    fwd = -pm[:3, 2]
    yaw = math.degrees(math.atan2(-pm[0, 2], -pm[2, 2]))
    # (a hand comes to the handle as its owner bends in over it)
    twh = dict(hand_l=(SMOOTH((tw_in - 0.1) / 0.78), (handle_at(pm, 0.17, 0.03), fwd + vec(0, -0.3, 0), vec(0, -1, 0), 0.75, 0.3)))
    zoh = dict(hand_r=(SMOOTH((zo_in - 0.1) / 0.62), (handle_at(pm, -0.17, 0.03), fwd + vec(0, -0.3, 0), vec(0, -1, 0), (0.7, 0.7, 0.7, 0.7), 0.3, 0.3)))
    twp = live(tw, t, 1, sway=0.5); twp['lean'] = twp.get('lean', 0.0) + 8 + 44 * tw_in
    tw_stand(s, a, yaw + 14, twp, twh, feet_at=a0)
    # she runs up the last steps, slowing, to her side of the handle, stops on two feet and bends in
    zop = live(zo, t, 2, sway=0.5); zop['lean'] = zop.get('lean', 0.0) + 6 + 44 * zo_in
    aw = keys(t, [(ZO_STOP - 0.6, 0.0), (ZO_STOP + 0.05, 1.0)])
    runner(s, 'zo', t, runs()['zo'], stand=(aw, zop, zoh), yaw_add=-14 * aw, move=b - b0)
    pov(s, pm, pitch=keys(t, [(STOP, 32.0), (TW_UP + 0.5, 35.0)]), fov=62)
    s.post = dict(glow=0.25, t=t)


BUILD = dict(coo=coo_frame, off=off_frame, chase=chase_frame, line=line_frame, home=home_frame)


# ---------------------------------------------------------------- the frames
class Dry(Scene):
    """A scene that draws nothing: for working out where everybody's joints are (measure)."""
    dry = True

    def _prim(self, *a, **k):
        pass

    def mesh(self, *a, **k):
        pass


def frame(i, size=(640, 360), ss=1, dry=False, bare=False):
    """The scene of picture i (a fraction: between two pictures, for measuring)."""
    name, k, n = shot_of(int(i))
    s = base_scene(size, ss)
    if dry:
        s.__class__ = Dry
    s.bare = bare
    s.time = i / FPS
    s.shot = name
    BUILD[name](s, (i - shot_start(name)) / FPS, n / FPS)
    f = FADE
    if s.time >= f[0]:
        s.post['fade'] = max(0.0, 1 - (s.time - f[0]) / (f[1] - f[0]))
    return s


def render_scene(s, out_png, work=WORK, threads=None, tag='g'):
    from PIL import Image
    size = (s.w, s.h)
    scn = os.path.join(work, '%s_%d.scn' % (tag, os.getpid())); ppm = scn[:-4] + '.ppm'; dep = scn[:-4] + '.dep'
    s.write(scn)
    env = dict(os.environ)
    if threads:
        env['OMP_NUM_THREADS'] = str(threads)
    subprocess.run([RENDER, scn, ppm, dep], check=True, env=env)
    rgb = np.asarray(Image.open(ppm).convert('RGB'), float) / 255.0
    dep_a = np.fromfile(dep, np.float32).reshape(size[1], size[0])
    post = dict(getattr(s, 'post', {}))
    fade = post.pop('fade', 1.0)
    over = post.pop('over', None)
    out = P6.post(s, rgb, dep_a, **post)
    if over is not None:
        out = over(s, out, dep_a)
    out = out * fade
    for f in (ppm, scn, dep):
        if os.path.exists(f):
            os.remove(f)
    tmp = out_png + '.tmp.png'
    Image.fromarray((np.clip(out, 0, 1) * 255 + 0.5).astype(np.uint8)).save(tmp)
    os.replace(tmp, out_png)


def render_frame(i, out_png, size=(640, 360), ss=1, work=WORK, threads=None):
    import time
    t0 = time.time()
    s = frame(i, size, ss)
    render_scene(s, out_png, work, threads, tag='g%04d' % i)
    print('frame %d (%s): %.1f s' % (i, shot_of(i)[0], time.time() - t0), flush=True)


def side_view(i, who, out_png, size=(480, 270), front=False, dist=4.2, threads=None, bare=False, fix=None):
    """Picture i seen from beside one of them (who: 'tw' / 'zo'; front: from before him), the camera level with his hips: for
    judging a run, a leap, a stance."""
    s = frame(i, size, 1, bare=bare)
    j = getattr(s, 'joints', {}).get(who)
    if not j:
        return False
    if bare:                    # (a plain floor at the height of the ground under him, a mark on it every half metre: quick to draw)
        day(s)
        gy = ground(j['pelvis'][0], j['pelvis'][2])
        s.box('chk_floor', 'p9_cream', (j['pelvis'][0], gy - 0.5, j['pelvis'][2]), (30, 0.5, 30), rnd=0)
        for kx in range(-8, 9):
            for kz in range(-8, 9):
                s.sphere('chk_floor', 'p9_red', (round(j['pelvis'][0] * 2) / 2 + kx * 0.5, gy, round(j['pelvis'][2] * 2) / 2 + kz * 0.5), 0.02, op=PAINT, k=0.002)
    if fix is not None:         # (the camera stands where it would for another picture)
        j = frame(fix, size, 1, dry=True).joints[who]
    at = j['pelvis']; yaw = math.radians(j['yaw'])
    h = vec(math.sin(yaw), 0, math.cos(yaw)); right = vec(h[2], 0, -h[0])
    s.up = vec(0, 1, 0)
    if front:
        s.look(at + h * dist + right * 0.5 + vec(0, 0.1, 0), at + vec(0, 0.05, 0), 24)
    else:
        s.look(at + right * dist + h * 0.3 + vec(0, 0.0, 0), at + vec(0, 0.05, 0) + h * 0.1, 24)
    s.post = dict(glow=0.2, t=s.time)
    render_scene(s, out_png, threads=threads, tag='sv%s%04d' % (who, i))
    return True


def measure(a=0, b=TOTAL - 1, sub=8, out=print):
    """The movement in numbers, pictures a..b: how far each foot slips while it stands on the ground (the sole's lowest point
    followed between `sub` moments a picture), whether both feet leave it in a run, whether a leg or an arm could not reach
    where it was put, how far a hand is from the handle it holds, and the joints that jump between two pictures."""
    M._flecks = lambda *a_, **k_: None
    rec = {}
    for k in range(a * sub, b * sub + 1):
        i = k / sub
        s = frame(i, (64, 36), 1, dry=True)
        for who, j in getattr(s, 'joints', {}).items():
            rec.setdefault(who, {})[k] = j
    legs = dict(tw=M9.TW_LEG, zo=M9.ZO_LEG)
    worst_slip = 0.0
    for who in ('tw', 'zo'):
        fr = sorted(rec.get(who, {}))
        out('--- %s' % who)
        for key in ('l', 'r'):
            runs_, cur = [], []
            for k in fr:
                j = rec[who][k]
                dn = bool(j.get('down', {}).get(key)) and ('ankle_' + key) in j
                same = cur and k - cur[-1] == 1 and shot_of(k // sub)[0] == shot_of(cur[-1] // sub)[0]
                if dn and (not cur or same):
                    cur.append(k)
                else:
                    if len(cur) > 1:
                        runs_.append(cur)
                    cur = [k] if dn else []
            if len(cur) > 1:
                runs_.append(cur)
            slips = []
            for r in runs_:
                tot, net, hi = 0.0, np.zeros(3), 0.0
                for k0, k1 in zip(r, r[1:]):
                    j0, j1 = rec[who][k0], rec[who][k1]
                    a0, f0, u0 = j0['ankle_' + key], j0['f_' + key], j0['u_' + key]
                    a1, f1, u1 = j1['ankle_' + key], j1['f_' + key], j1['u_' + key]
                    p, _, _ = M9.sole_low(legs[who], a0, f0, u0)
                    d = p - a0
                    q = a1 + f1 * float(d @ f0) + u1 * float(d @ u0) + np.cross(f1, u1) * float(d @ np.cross(f0, u0))
                    tot += float(np.linalg.norm(q - p)); net += q - p
                    hi = max(hi, abs(p[1] - ground(p[0], p[2])))
                slips.append((tot, float(np.linalg.norm(net)), r[0] / sub, r[-1] / sub, hi))
            if slips:
                w = max(slips)
                worst_slip = max(worst_slip, w[0])
                out('foot %s: %d times on the ground; the worst slips %.2f cm along its way (%.2f cm from where it landed), pictures %.1f-%.1f; a sole at most %.1f cm off the ground it stands on'
                    % (key, len(slips), w[0] * 100, w[1] * 100, w[2], w[3], max(x[4] for x in slips) * 100))
                for x in sorted(slips, reverse=True)[:4]:
                    if x[0] > 0.005:
                        out('    %.2f cm, pictures %.1f-%.1f' % (x[0] * 100, x[2], x[3]))
        whole = [k for k in fr if k % sub == 0]
        air = [k // sub for k in whole if rec[who][k].get('mode') == 'run' and not any(rec[who][k].get('down', {}).values())]
        ran = [k // sub for k in whole if rec[who][k].get('mode') == 'run' and rec[who][k].get('down') is not None]
        out('pictures of the run: %d, with both feet off the ground: %d' % (len(ran), len(air)))
        short = max([max(rec[who][k].get('short_l', 0.0), rec[who][k].get('short_r', 0.0)) for k in fr] or [0.0])
        arm = [(rec[who][k].get('armshort', 0.0), k / sub) for k in fr]
        out('a leg at most %.1f cm short of its foot; an arm at most %.1f cm short of its hand (picture %.1f)' % ((short * 100,) + (max(arm)[0] * 100, max(arm)[1]) if arm else (0, 0)))
        grips = [(max(rec[who][k].get('grip_l', 0.0), rec[who][k].get('grip_r', 0.0)), k / sub) for k in fr if 'grip_l' in rec[who][k]]
        if grips:
            out('his hands on the handle: at most %.2f cm from their places on it (picture %.1f), over %d pictures' % (max(grips)[0] * 100, max(grips)[1], len(grips) // sub))
        for name in ('pelvis', 'head', 'hand_l', 'hand_r', 'elbow_l', 'elbow_r', 'knee_l', 'knee_r', 'ankle_l', 'ankle_r'):
            rows = []
            for k in whole:
                k0, k1 = k - sub, k + sub
                if k0 in rec[who] and k1 in rec[who] and all(name in rec[who][x] for x in (k0, k, k1)) and shot_of(k0 // sub)[0] == shot_of(k1 // sub)[0]:
                    acc = float(np.linalg.norm(rec[who][k1][name] - 2 * rec[who][k][name] + rec[who][k0][name]))
                    rows.append((acc, k // sub, float(np.linalg.norm(rec[who][k][name] - rec[who][k0][name]))))
            rows.sort(reverse=True)
            out('%-8s largest changes of step between pictures (cm @picture, its step): %s' % (name, '  '.join('%.0f @%d (%.0f)' % (x[0] * 100, x[1], x[2] * 100) for x in rows[:6])))
    pr = rec.get('pram', {})
    ks = sorted(k for k in pr if k % sub == 0)
    rows = []
    for k in ks:
        if k - sub in pr and k + sub in pr and shot_of((k - sub) // sub)[0] == shot_of((k + sub) // sub)[0]:
            rows.append((float(np.linalg.norm(pr[k + sub]['at'] - 2 * pr[k]['at'] + pr[k - sub]['at'])), k // sub))
    rows.sort(reverse=True)
    out('--- the pram: largest changes of step (cm @picture): %s' % '  '.join('%.0f @%d' % (x[0] * 100, x[1]) for x in rows[:8]))
    # its wheels against the ground it covers
    err = 0.0
    for k0, k1 in zip(ks, ks[1:]):
        if k1 - k0 == sub and shot_of(k0 // sub)[0] == shot_of(k1 // sub)[0]:
            went = float(np.linalg.norm((pr[k1]['at'] - pr[k0]['at'])[[0, 2]]))
            turned = abs(math.radians(pr[k1]['roll'] - pr[k0]['roll'])) * M9.TYRE_R * M9.K
            err = max(err, abs(went - turned))
    out('its wheels: at most %.1f cm between what they turn and the ground covered, in one picture' % (err * 100))
    return worst_slip


def table():
    rows = []
    for k, (name, a, what) in enumerate(SHOTS):
        b = SHOTS[k + 1][1] if k + 1 < len(SHOTS) else TOTAL
        rows.append((name, a, b - 1, a / FPS, (b - a) / FPS, what))
    return rows


KEY = dict(coo=63, off=112, chase=188, line=262, home=352)       # the frame that stands for each shot on the contact sheet
SHEET = (20, 40, 63, 80, 93, 100, 112, 128, 150, 163, 172, 188, 200, 222, 245, 262, 275, 296, 312, 322, 334, 352)


def sheet(folder, out, cols=4, cell=640):
    from PIL import Image, ImageDraw
    w = cell; h = cell * 9 // 16; band = 18
    S = Image.new('RGB', (cols * w, ((len(SHEET) + cols - 1) // cols) * (h + band)), (16, 16, 20))
    d = ImageDraw.Draw(S)
    for k, i in enumerate(SHEET):
        x, y = (k % cols) * w, (k // cols) * (h + band)
        p = os.path.join(folder, 'f%04d.png' % i)
        im = Image.open(p).convert('RGB') if os.path.exists(p) else Image.new('RGB', (640, 360), (40, 0, 0))
        S.paste(im.resize((w, h), Image.LANCZOS), (x, y))
        name = shot_of(i)[0]
        d.text((x + 6, y + h + 3), '%s   %.2f s   frame %d' % (name, i / FPS, i), fill=(235, 235, 215))
    S.save(out)


def mp4(folder, wav, out, a=0, b=TOTAL - 1, crf=18, scale=None):
    cmd = [FFMPEG, '-nostdin', '-v', 'error', '-y', '-framerate', str(FPS), '-start_number', str(a), '-i', os.path.join(folder, 'f%04d.png'),
           '-ss', '%.4f' % (a / FPS), '-t', '%.4f' % ((b - a + 1) / FPS), '-i', wav, '-frames:v', str(b - a + 1), '-r', str(FPS)]
    if scale:
        cmd += ['-vf', 'scale=%s:flags=lanczos' % scale]
    cmd += ['-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-crf', str(crf), '-c:a', 'aac', '-b:a', '192k', out]
    subprocess.run(cmd, check=True)
    print('wrote', out)


def main(argv):
    try:                                # (below the user's own work: the lane's rule)
        import ctypes
        ctypes.windll.kernel32.SetPriorityClass(ctypes.windll.kernel32.GetCurrentProcess(), 0x4000)
    except Exception:
        pass

    def opt(name, default):
        return argv[argv.index(name) + 1] if name in argv else default
    size = tuple(int(v) for v in opt('--size', '640x360').split('x'))
    ss = int(opt('--ss', '1'))
    threads = opt('--threads', os.environ.get('OMP_NUM_THREADS', '3'))
    if argv[0] == 'still':
        render_frame(int(argv[1]), argv[2], size, ss, threads=threads)
    elif argv[0] == 'frames':
        from concurrent.futures import ThreadPoolExecutor
        out = argv[1]; os.makedirs(out, exist_ok=True)
        todo = []
        for part in opt('--only', '0-%d' % (TOTAL - 1)).split(','):
            a, b = (int(v) for v in part.split('-'))
            todo += [i for i in range(a, b + 1, int(opt('--step', '1'))) if '--redo' in argv or not os.path.exists(os.path.join(out, 'f%04d.png' % i))]
        with ThreadPoolExecutor(int(opt('--jobs', '1'))) as ex:
            list(ex.map(lambda i: render_frame(i, os.path.join(out, 'f%04d.png' % i), size, ss, threads=threads), todo))
        print('rendered', len(todo), 'frames to', out)
    elif argv[0] == 'keys':
        out = argv[1]; os.makedirs(out, exist_ok=True)
        for i in SHEET:
            render_frame(i, os.path.join(out, 'f%04d.png' % i), size, ss, threads=threads)
    elif argv[0] == 'sheet':
        sheet(argv[1], argv[2], int(opt('--cols', '4')))
    elif argv[0] == 'mp4':
        a, b = (int(v) for v in opt('--only', '0-%d' % (TOTAL - 1)).split('-'))
        mp4(argv[1], argv[2], argv[3], a, b, crf=int(opt('--crf', '18')), scale=opt('--scale', None))
    elif argv[0] == 'look':             # a debugging view of the place at a film time: look <t> <ex ey ez> <tx ty tz> <fov> <out.png>
        s = base_scene(size, ss); s.time = float(argv[1])
        place(s, s.time)
        pm, roll, v = pram_at(s.time)
        the_pram(s, s.time, pm, roll)
        for d in np.arange(0, WAY_LEN, 1.0):
            p, h = way_at(d)
            s.sphere('waymarks', 'p9_red', (p[0], ground(p[0], p[1]) + 0.05, p[1]), 0.2 if '--top' in argv else 0.06)
        s.look([float(v) for v in argv[2:5]], [float(v) for v in argv[5:8]], float(argv[8]))
        if '--top' in argv:
            s.up = vec(0, 0, 1)
        s.post = dict(glow=0.2, t=s.time)
        render_scene(s, argv[9], threads=threads)
    elif argv[0] == 'side':             # side <tw|zo> <a-b> <folder> [--front] [--dist m]: each picture seen from beside one of them
        out = argv[3]; os.makedirs(out, exist_ok=True)
        a, b = (int(v) for v in argv[2].split('-'))
        for i in range(a, b + 1, int(opt('--step', '1'))):
            q = os.path.join(out, 'f%04d.png' % i)
            if '--redo' in argv or not os.path.exists(q):
                if side_view(i, argv[1], q, size if '--size' in argv else (480, 270), '--front' in argv, float(opt('--dist', '4.2')), threads, '--bare' in argv, int(opt('--fix', '-1')) if '--fix' in argv else None):
                    print(i, flush=True)
    elif argv[0] == 'measure':          # measure [a-b] [--sub n]
        a, b = (int(v) for v in (argv[1] if len(argv) > 1 and '-' in argv[1] and not argv[1].startswith('--') else '0-%d' % (TOTAL - 1)).split('-'))
        measure(a, b, int(opt('--sub', '8')))
    elif argv[0] == 'table':
        for name, a, b, t, d, what in table():
            print('%-6s %4d-%4d  %5.2f s  %4.1f s  %s' % (name, a, b, t, d, what))
    else:
        print(__doc__)


if __name__ == '__main__':
    main(sys.argv[1:])
