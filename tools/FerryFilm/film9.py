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


def ground(x, z):
    if -8.0 <= x <= 14.0 and -0.2 <= z <= 12.0:      # the yard's own earth
        return S9.YARD
    return S9.ground_y(ASSETS, x, z)


def pram_at(t):
    """The pram at film time t: its frame (the hood toward the way it goes), how far its wheels have turned, its speed (m/s)."""
    d = gone(t)
    p, h = way_at(d)
    v = (gone(t + 0.03) - gone(t - 0.03)) / 0.06
    y = ground(p[0], p[1])
    hop = 0.0
    if BUMP <= t < BUMP + 0.42:         # over the kerb: up and down again
        x = (t - BUMP) / 0.42
        hop = 0.09 * 4 * x * (1 - x)
    pitch = 5.0 * math.sin((t - BUMP) / 0.42 * 2 * math.pi) if BUMP <= t < BUMP + 0.42 else 0.0
    yaw = math.degrees(math.atan2(-h[0], -h[1]))
    lean = 0.0
    m = T(p[0], y + hop, p[1]) @ Ry(yaw) @ Rx(pitch) @ Rz(lean)
    roll = -math.degrees(d / (M9.TYRE_R * M9.K))
    return m, roll, v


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


def twinsen(s, at, yaw, pose, hands=None, crouch=0.0):
    """Twinsen in his jumper and jeans, his feet at a place, turned yaw (0: facing +z). hands: {'hand_l': (world place, fingers'
    way, palm's way, curl, spread)}; crouch: his hips this much lower (his knees bend)."""
    p = dict(outfit='everyday'); p.update(pose)
    p['foot_l_lift'] = p.get('foot_l_lift', 0.0) + crouch; p['foot_r_lift'] = p.get('foot_r_lift', 0.0) + crouch
    m = T(*at) @ Ry(yaw) @ T(0, M.HIP_H - crouch, 0)
    for key, h in (hands or {}).items():
        p[key] = local(m, h[0]); p[key + '_fw'] = unit(local(m, h[1], 0.0)); p[key + '_palm'] = unit(local(m, h[2], 0.0))
        p[key + '_curl'] = h[3]; p[key + '_spread'] = h[4] if len(h) > 4 else 0.3
    with s.push(m):
        out = M.twinsen(s, p, sitting=False, head=F2.tw_head)
    out['m'] = m
    return out


def zoe(s, at, yaw, pose, hands=None):
    """Zoe in her red suit, the baby born (belly 0), her feet at a place. hands: {'hand_l': (world place, fingers' way, palm's
    way, curls, spread, thumb)}: taken into her chest's frame."""
    p = dict(pose); p['belly'] = 0.0
    m = T(*at) @ Ry(yaw)
    sy = 0.30 + p.get('hunch', 0.0) * 0.025
    chest = m @ T(0, M3.ZOE_HIP + 0.02, 0) @ Ry(p.get('twist', 0.0)) @ Rx(p.get('lean', 0.0)) @ Rz(p.get('tip', 0.0)) @ T(0, sy, 0)
    for key, h in (hands or {}).items():
        p[key] = local(chest, h[0]); p[key + '_fw'] = unit(local(chest, h[1], 0.0)); p[key + '_palm'] = unit(local(chest, h[2], 0.0))
        p[key + '_curls'] = h[3]; p[key + '_spread'] = h[4] if len(h) > 4 else 0.3; p[key + '_thumb'] = h[5] if len(h) > 5 else 0.2
    shared = M3._zoe_torso, M3.eyes3, M3.zoe_head, M3.mouth_curve
    M3._zoe_torso = M9.zoe_torso             # (her figure after the baby is born: models9; the shared one is left as it is)
    # (her face from the pram, a hand's breadth away: thinner lids of a softer pink, and thin brows as the earlier films' close-ups)
    M3.eyes3 = lambda s_, prefix, c, r, gaze, lids, low, tilt, iris, lidm, **kw: shared[1](s_, prefix, c, r, gaze, lids, low, tilt, iris, 'p9_zo_lid', **dict(kw, thick=0.003))
    M3.zoe_head = lambda s_, q=None: zoe_head9(s_, q, shared[2])
    M3.mouth_curve = lambda my, w, sm, op, **kw: shared[3](my, w, sm, op, **dict(kw, n=int(os.environ.get('ZO_MOUTH_N', '22'))))     # (a wide smile close up: more pieces to its curve)
    try:
        with s.push(m):
            out = M3.zoe_body(s, p)
    finally:
        M3._zoe_torso, M3.eyes3, M3.zoe_head, M3.mouth_curve = shared
    out['m'] = m
    return out


def zoe_head9(s, p, head):
    q = dict(M3.ZOE_POSE); q.update(p or {})
    head(s, q)
    big = q['eye_big']
    ec = [vec(-0.041, 0.03, 0.074), vec(0.041, 0.03, 0.074)]
    er = vec(0.04 * (0.94 + 0.06 * big), 0.046 * big, 0.036)
    M2.brows(s, 'zo', ec, er, 'zo_hair_dark', q.get('brow_up', 0.0), q.get('brow_in', 0.0), q.get('brow_asym', 0.0), r=0.0036, gap=-0.003,
             dz=F2.brow_dz(er, 0.003, -0.003, q.get('brow_up', 0.0), 0.6), flick=0.0, amp=0.6)


def run_legs(ph, stride=0.3, lift=0.16):
    """A running step's feet (models.STAND_POSE's keys) at a phase (radians); the body's bob."""
    q = {}
    for key, o in (('foot_l', 0.0), ('foot_r', math.pi)):
        a = ph + o
        q[key] = ((-0.09 if key == 'foot_l' else 0.09), stride * math.sin(a) - 0.04)
        q[key + '_lift'] = lift * max(0.0, math.cos(a)) ** 0.8 + 0.02
        q[key + '_turn'] = 0.0
    q['knees'] = 0.7
    return q, 0.035 * abs(math.sin(ph))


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
        M9.pram(s, roll=roll, steer=steer, shake=running, inside=inside)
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


# ---------------------------------------------------------------- 1. from the pram: they coo; the engine
def bent_over(s, t, pm, tw, zo, tw_in=1.0, zo_in=1.0, tw_hands=None, zo_hands=None, tw_at=None, zo_at=None):
    """The two of them behind the handle, bent over the pram: he on the baby's left (+x of the pram), she on its right."""
    a = (pm @ np.array([0.3, 0, 0.74, 1.0]))[:3] if tw_at is None else tw_at
    b = (pm @ np.array([-0.3, 0, 0.72, 1.0]))[:3] if zo_at is None else zo_at
    yaw = math.degrees(math.atan2(-pm[0, 2], -pm[2, 2]))          # facing the hood
    tw = dict(tw); zo = dict(zo)
    tw['lean'] = tw.get('lean', 0.0) + 8 + 44 * tw_in
    zo['lean'] = zo.get('lean', 0.0) + 6 + 44 * zo_in
    o1 = twinsen(s, a, yaw + 14, tw, hands=tw_hands)
    o2 = zoe(s, b, yaw - 14, zo, hands=zo_hands)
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
    hb = lambda x: (pm @ np.append(M9.P((x, M9.HANDLE[1] + 0.02, M9.HANDLE[2])), 1.0))[:3]
    hb0 = lambda x: (pm0 @ np.append(M9.P((x, M9.HANDLE[1] + 0.02, M9.HANDLE[2])), 1.0))[:3]
    fwd = -pm0[:3, 2]
    hold = keys(t, [(GO, 1.0), (GO + 0.25, 0.0)])
    twh = dict(hand_l=(hb0(0.18), fwd + vec(0, -0.3, 0), vec(0, -1, 0), 0.7 * hold + 0.15, 0.3)) if tw_in > 0.6 else None
    # her near hand: fingers wiggling at the baby while they coo
    wig = coo
    zoh = None
    if zo_in > 0.6 and wig > 0.01:
        c = (pm0 @ np.append(M9.P((-0.1, 0.98, 0.34)), 1.0))[:3]
        zoh = dict(hand_r=(c + vec(0, 0.015 * math.sin(t * 14), 0), fwd + vec(0, -0.9, 0), fwd * -0.2 + vec(0, -1, 0),
                           tuple(0.35 + 0.3 * math.sin(t * 14 + j * 1.4) for j in range(4)), 0.5, 0.3))
    bent_over(s, t, pm0, live(tw, t, 1, sway=0.5, noblink=froze > 0.1), live(zo, t, 2, sway=0.5, noblink=froze > 0.1), tw_in, zo_in, tw_hands=twh, zo_hands=zoh, tw_at=a, zo_at=b)
    if t > CATCH:
        smoke(s, t, CATCH)
    sh = keys(t, [(COUGH, 0.0), (COUGH + 0.1, 1.0), (COUGH + 0.3, 0.3), (CATCH, 0.5), (GO + 0.5, 0.5)])
    pov(s, pm, pitch=keys(t, [(0.0, 42.0), (GO, 39.0), (6.4, 30.0)]), fov=62, shake=(0.004 * sh * math.sin(t * 70), 0.004 * sh * math.sin(t * 83 + 1)))
    s.post = dict(glow=0.25, t=t)


# ---------------------------------------------------------------- the two of them after it
def runner_d(who, t):
    """How far along the pram's way each of them is (their feet; behind the pram's middle by what they are behind it)."""
    g = gone
    if who == 'tw':
        return keys_lin(t, [(RUN, -0.75), (9.2 - 1e-6, g(9.2) - 2.6), (9.2, g(9.2) - 1.9), (REACH, g(REACH) - 1.12), (BUMP, g(BUMP) - 1.2), (LEAP, g(LEAP) - 1.15)])
    return keys_lin(t, [(RUN + 0.15, -0.75), (9.2, g(9.2) - 3.4), (LEAP, g(LEAP) - 3.2), (15.6, g(15.6) - 6.5), (CROSS, g(CROSS) - 9.0),
                        (ZO_BACK - 0.35, WAY_LEN - 2.0)])


TW_SIDE = 0.42             # he runs to this side of the pram's middle (seen from it: on the left), she to the other


def tw_side(t):
    """... and wider of it as the chase is first seen from the pram, clear of the baby's wheel and sleeves."""
    return keys(t, [(9.2 - 1e-6, TW_SIDE), (9.2, 1.0), (REACH - 0.2, 0.78), (REACH + 0.35, 0.56), (LEAP, 0.5)])


def weave(t):
    """The baby's steering down the straight: the pram's swerve to its side (metres) once he is aboard and grinning."""
    w = keys(t, [(BEND - 0.3, 0.0), (BEND + 0.2, 1.0), (16.6, 1.0), (17.2, 0.0)])
    return 0.55 * w * math.sin((t - BEND) * 3.3)


def side_of(d, off):
    """A place beside the way: off metres to the pram's own +x there (on the ground)."""
    if d < 0:
        p0, h = way_at(0.0)
        p = p0 + h * d
    else:
        p, h = way_at(d)
    zx, zz = -h[0], -h[1]              # the pram's +z (its hood goes first: h)
    xx, xz = zz, -zx                   # ... and its +x
    q = vec(p[0] + xx * off, 0, p[1] + xz * off)
    q[1] = ground(q[0], q[2])
    return q, h


def tw_running(s, t, reach=None, extra=None):
    """Twinsen running after the pram (until he leaps)."""
    d = runner_d('tw', t)
    at, h = side_of(d, tw_side(t))
    yaw = math.degrees(math.atan2(h[0], h[1]))
    ph = d / 1.5 * 2 * math.pi
    legs, bob = run_legs(ph)
    go = keys(t, [(RUN, 0.0), (RUN + 0.3, 1.0)])
    pose = dict(lean=16 * go, hunch=0.5, head_pitch=-10 * go, tail_nod=-20 * go + 8 * math.sin(d * 4.2), tail_turn=0.0)
    if go > 0.05:
        pose.update(legs)
    at = at + vec(0, bob * go, 0)
    m = T(*at) @ Ry(yaw) @ T(0, M.HIP_H, 0)
    hands = {}
    for side, key, o in ((-1, 'hand_l', math.pi), (1, 'hand_r', 0.0)):
        sw = math.sin(ph + o)
        q = (m @ np.array([side * 0.2, 0.2 + 0.06 * sw, 0.1 - 0.17 * sw, 1.0]))[:3]
        hands[key] = (q, (m @ np.array([0, 0.5 + 0.4 * sw, 1.0, 0]))[:3], (m @ np.array([-side, 0, 0, 0]))[:3], 0.85, 0.1)
    if reach is not None:
        for key, (w, q, fw, palm, curl) in reach.items():
            h0 = hands[key]
            hands[key] = (mix(h0[0], q, w), unit(mix(h0[1], fw, w)), unit(mix(h0[2], palm, w)), float(mix(0.85, curl, w)), 0.3)
    if extra:
        for k, v in extra.items():
            pose[k] = pose.get(k, 0.0) + v if k in ('lean',) else v
    return twinsen(s, at, yaw, pose, hands=hands if go > 0.05 else None), d


def zo_running(s, t, extra=None, off=-0.42, wave=0.0):
    d = runner_d('zo', t)
    at, h = side_of(d, off)
    yaw = math.degrees(math.atan2(h[0], h[1]))
    ph = d / 1.4 * 2 * math.pi + wave * 0.5 * math.sin(d * 1.1)           # (wave: out of breath, uneven, an arm out after them)
    legs, bob = run_legs(ph, stride=0.26 - 0.05 * wave * math.sin(d * 0.8), lift=0.14)
    go = keys(t, [(RUN + 0.15, 0.0), (RUN + 0.45, 1.0)]) * keys(t, [(ZO_BACK - 0.2, 1.0), (ZO_BACK + 0.3, 0.0)])
    pose = zoe_face(('worried', 0.8))
    pose.update(lean=14 * go, hair_sway=6 * math.sin(d * 4.0), brow_up=0.5, mouth_open=0.3)
    if go > 0.05:
        pose.update(legs)
    at = at + vec(0, bob * go, 0)
    m = T(*at) @ Ry(yaw)
    hands = {}
    for side, key, o in ((-1, 'hand_l', math.pi), (1, 'hand_r', 0.0)):
        sw = math.sin(ph + o)
        q = (m @ np.array([side * 0.19, 0.74 + 0.05 * sw, 0.1 - 0.14 * sw, 1.0]))[:3]
        hands[key] = (q, (m @ np.array([0, 0.5 + 0.4 * sw, 1.0, 0]))[:3], (m @ np.array([-side, 0, 0, 0]))[:3], 0.8, 0.1, 0.5)
    if wave > 0:
        q = (m @ np.array([0.2, 1.02 + 0.06 * math.sin(t * 8.5), 0.3, 1.0]))[:3]
        hands['hand_r'] = (q, (m @ np.array([0.1, 0.5, 1.0, 0]))[:3], (m @ np.array([0, -0.3, 1.0, 0]))[:3], 0.05, 0.7, 0.1)
    if extra:
        pose.update(extra)
    return zoe(s, at, yaw, pose, hands=hands if go > 0.05 else None), d


def pram_now(s, t, inside=True):
    """The pram where it is, running: its engine's shiver, its smoke, the wheel in the mittens."""
    pm, roll, v = pram_at(t)
    w = weave(t)
    if BEND - 0.3 < t < 17.2:
        dw = (weave(t + 0.03) - weave(t - 0.03)) / 0.06
        pm = pm @ T(w, 0, 0) @ Ry(math.degrees(math.atan2(dw, max(v, 0.5)))) @ Rz(-3 * dw)
    steer = 60 * (weave(t + 0.25) - weave(t)) + 6 * math.sin(t * 7.0)
    running = 1.0 if CATCH <= t < STOP else 0.0
    the_pram(s, t, pm, roll, steer=steer, running=running, inside=inside)
    if t > CATCH:
        smoke(s, t, CATCH, STOP)
    return pm, steer, v


def step_feet(pm):
    """Where he stands on the pram's step (the middle of his feet, world)."""
    return (pm @ np.append(M9.P((0.0, M9.STEP[1] + 0.016, M9.STEP[2] + 0.02)), 1.0))[:3]


def handle_at(pm, x, up=0.0, back=0.0):
    return (pm @ np.append(M9.P((x, M9.HANDLE[1] + up, M9.HANDLE[2] + back)), 1.0))[:3]


TUCK = 0.1                 # how far behind his feet his hips are, riding the step


def tw_riding(s, t, pm, pose, fist=0.0, crouch=0.15):
    """Twinsen on the step, his hands on the handle (fist: one of them up in the air)."""
    feet = step_feet(pm)
    yaw = math.degrees(math.atan2(-pm[0, 2], -pm[2, 2]))
    fwd = -pm[:3, 2]
    p = dict(pose)
    p.setdefault('lean', 26.0)
    p.update(foot_l=(-0.1, TUCK), foot_r=(0.1, TUCK), foot_l_turn=-14.0, foot_r_turn=14.0, knees=0.8)
    feet = feet - fwd * TUCK
    # (he faces the hood: his own -x, hand_l's side, is the pram's +x)
    hands = dict(hand_l=(handle_at(pm, 0.13, 0.03), fwd + vec(0, -0.5, 0), vec(0, -1, 0) - fwd * 0.2, 0.8, 0.2),
                 hand_r=(handle_at(pm, -0.13, 0.03), fwd + vec(0, -0.5, 0), vec(0, -1, 0) - fwd * 0.2, 0.8, 0.2))
    if fist > 0:
        up = feet + vec(0, 1.32, 0) + pm[:3, 0] * -0.3 + fwd * 0.05
        h = hands['hand_r']
        hands['hand_r'] = (mix(h[0], up, fist), unit(mix(h[1], vec(0, 1, 0), fist)), unit(mix(h[2], fwd, fist)), 0.95, 0.1)
    return twinsen(s, feet, yaw, p, hands=hands, crouch=crouch)


# ---------------------------------------------------------------- 2. the yard: it goes
def off_frame(s, u, L):
    t = s.time
    place(s, t)
    pm, steer, v = pram_now(s, t)
    mittens(s, pm, 1.0, steer)
    pm0, _, _ = pram_at(0.0)
    look = keys(t, [(LOOK, 0.0), (LOOK + 0.2, 1.0), (RUN, 1.0), (RUN + 0.2, 0.0)])
    if t < RUN:
        st = keys(t, [(6.3, 0.0), (6.9, 1.0)])                   # they straighten, slowly, their hands still out
        tw = dict(head_pitch=-6 - 10 * st, head_yaw=40 * look, lids=0.02, eye_big=1.2, pupil=0.7, smile=-0.5, mouth_open=0.4, brow_up=1.0, tail_lift=0.6, hunch=1.2,
                  gaze=(-0.3 * look, 0.0), lean=-26 * st)
        zo = zoe_face(('worried', 0.9)); zo.update(head_pitch=-6 - 10 * st, head_yaw=-40 * look, brow_up=0.9, mouth_open=0.35, gaze=(0.3 * look, 0.0), lean=-26 * st)
        a = (pm0 @ np.array([0.3, 0, 0.74, 1.0]))[:3]; b = (pm0 @ np.array([-0.3, 0, 0.72, 1.0]))[:3]
        hop = lambda t0: max(0.0, 1 - ((t - t0) / 0.13) ** 2)         # a jump of fright as they see each other see it
        ja, jb = hop(RUN - 0.17), hop(RUN - 0.13)
        tw.update(hunch=1.2 + 1.2 * ja, tail_lift=0.6 + 0.4 * ja, knees=0.5 * ja); zo.update(hunch=1.2 * jb, knees=0.5 * jb)
        fwd = -pm0[:3, 2]
        a = a + vec(0, 0.085 * ja, 0); b = b + vec(0, 0.07 * jb, 0)
        twh = dict(hand_l=(a + fwd * 0.42 + vec(0, 0.8, 0) + pm0[:3, 0] * 0.05, fwd + vec(0, -0.2, 0), vec(0, -1, 0), 0.25, 0.5),
                   hand_r=(a + fwd * 0.42 + vec(0, 0.8, 0) - pm0[:3, 0] * 0.3, fwd + vec(0, -0.2, 0), vec(0, -1, 0), 0.25, 0.5))
        zoh = dict(hand_r=(b + fwd * 0.4 + vec(0, 0.86, 0) + pm0[:3, 0] * 0.05, fwd + vec(0, -0.3, 0), vec(0, -1, 0), 0.2, 0.5, 0.3),
                   hand_l=(b + fwd * 0.4 + vec(0, 0.86, 0) + pm0[:3, 0] * 0.28, fwd + vec(0, -0.3, 0), vec(0, -1, 0), 0.2, 0.5, 0.3))
        bent_over(s, t, pm0, live(tw, t, 1, sway=0.2, noblink=True), live(zo, t, 2, sway=0.2, noblink=True), tw_hands=twh, zo_hands=zoh, tw_at=a, zo_at=b)
    else:
        tw_running(s, t, extra=dict(lids=0.03, eye_big=1.15, smile=-0.4, mouth_open=0.5, brow_up=0.9))
        zo_running(s, t)
    e = spline(u, [(0.0, vec(-5.3, 0.5 + S9.YARD, 9.0)), (L, vec(-5.1, 0.56 + S9.YARD, 9.2))])
    tg = spline(u, [(0.0, vec(-1.2, 0.62 + S9.YARD, 5.4)), (1.2, vec(-1.6, 0.62 + S9.YARD, 5.5)), (L, vec(-2.6, 0.6 + S9.YARD, 6.0))])
    s.look(e, tg, 34)
    s.post = dict(glow=0.25, t=t)


# ---------------------------------------------------------------- 3. from the pram: the chase
def chase_frame(s, u, L):
    t = s.time
    place(s, t)
    pm, steer, v = pram_now(s, t)
    gig = keys(t, [(GIGGLE - 0.1, 0.0), (GIGGLE + 0.1, 1.0), (GIGGLE + 0.7, 1.0), (GIGGLE + 0.95, 0.0)])
    wave = None
    if gig > 0:                # a mitten lets go of the wheel and waves at him
        eye = M9.P(M9.EYE)
        wave = (-1, mix(M9.P(M9.WHEEL_C) + vec(0.06, 0.0, 0.0), eye + vec(0.085, 0.085 + 0.012 * math.sin(t * 22), 0.2), gig))
    mittens(s, pm, 1.0, steer, wave=wave)
    fwd = -pm[:3, 2]
    if t < LEAP:
        rw = keys(t, [(REACH, 0.0), (REACH + 0.45, 1.0), (BUMP + 0.05, 1.0), (BUMP + 0.3, 0.0)])
        miss = keys(t, [(BUMP, 0.0), (BUMP + 0.12, 1.0), (BUMP + 0.6, 1.0), (LEAP - 0.2, 0.0)])
        hb = handle_at(pm, 0.1, 0.04 - 0.1 * miss, 0.12 - 0.1 * rw)
        tw = dict(lids=0.05, eye_big=1.12, smile=-0.35 - 0.3 * miss, mouth_open=0.45 + 0.2 * math.sin(t * 9) + 0.3 * miss, brow_up=0.8, brow_in=0.5, gaze=(0.0, -0.35),
                  lean=10 * rw + 14 * miss, tail_lift=0.3 * miss)
        tw_running(s, t, reach=dict(hand_l=(rw, hb, fwd + vec(0, -0.2, 0), vec(0, -1, 0), 0.3 + 0.6 * miss)), extra=tw)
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
        if ride < 1:           # in the air: from his last running step to the step
            d0 = runner_d('tw', LEAP)
            at0, h = side_of(d0, tw_side(LEAP))
            at1 = step_feet(pm)
            at = mix(at0 + vec(h[0], 0, h[1]) * (gone(t) - gone(LEAP)), at1, ease(ride)) + vec(0, 0.3 * 4 * ride * (1 - ride), 0)
            yaw = math.degrees(math.atan2(h[0], h[1]))
            pose.update(foot_l=(-0.1, -0.2), foot_r=(0.1, 0.22), foot_l_lift=0.12, foot_r_lift=0.2, knees=0.9, lean=34)
            hands = dict(hand_l=(handle_at(pm, 0.13, 0.03), fwd + vec(0, -0.5, 0), vec(0, -1, 0), 0.5, 0.4),
                         hand_r=(handle_at(pm, -0.13, 0.03), fwd + vec(0, -0.5, 0), vec(0, -1, 0), 0.5, 0.4))
            twinsen(s, at, yaw, pose, hands=hands)
        else:
            tw_riding(s, t, pm @ Rz(8 * w / 0.55), live(pose, t, 1, sway=0.2, noblink=fear > 0.3), crouch=0.18 + 0.05 * land)
    zo_running(s, t)
    bump = keys(t, [(BUMP, 0.0), (BUMP + 0.08, 1.0), (BUMP + 0.5, 0.0)])
    sh = (0.004 * math.sin(t * 70) + 0.02 * bump * math.sin(t * 40), 0.004 * math.sin(t * 83 + 1) + 0.03 * bump * math.sin(t * 31))
    pov(s, pm, slid=keys(t, [(BUMP, 0.0), (BUMP + 0.25, 1.0)]), pitch=keys(t, [(9.2, 27.0), (LEAP, 29.0), (LAND + 0.25, 45.0)]), fov=keys(t, [(9.2, 54.0), (LEAP, 56.0), (LAND + 0.25, 64.0)]), shake=sh,
        yaw=keys(t, [(9.2, 31.0), (LEAP, 27.0), (LAND + 0.25, 0.0)]))
    s.post = dict(glow=0.25, t=t)


# ---------------------------------------------------------------- 4. the start line
def line_frame(s, u, L):
    t = s.time
    place(s, t)
    pm, steer, v = pram_now(s, t)
    mittens(s, pm, 1.0, steer)
    fist = keys(t, [(CROSS - 0.5, 0.0), (CROSS - 0.1, 1.0), (CROSS + 0.9, 1.0), (CROSS + 1.3, 0.0)])
    w = weave(t)
    pose = dict(lids=0.08, smile=1.0, cheeks=0.9, mouth_open=0.5, mouth_wide=1.2, brow_up=0.6, head_pitch=-6, tail_lift=0.4, tail_turn=0.0, tail_nod=-30 + 6 * math.sin(t * 17),
                lean=24 - 10 * fist, head_roll=-14 * w / 0.55)
    tw_riding(s, t, pm @ Rz(8 * w / 0.55), live(pose, t, 1, sway=0.2), fist=fist)
    call = 0.5 + 0.5 * math.sin(t * 5.1)
    zo_running(s, t, extra=dict(mouth_open=0.3 + 0.4 * call, lean=14 + 7 * math.sin(t * 2.3), head_pitch=-8, tip=4 * math.sin(t * 3.7)), wave=1.0)
    e = vec(-8.7, 0.45 + 0.25, S9.GANTRY_Z + 3.4)
    p = pm[:3, 3]
    follow = keys(t, [(15.6, 0.25), (CROSS, 0.8), (18.3, 0.0)])
    tg = mix(vec(-7.3, 1.35, S9.GANTRY_Z - 2.0), p + vec(0, 0.95, 0), follow)
    s.look(e, tg, 36)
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
    close = keys(t, [(MELT, 0.0), (LAST, 1.0)])                      # cheek to cheek
    a = (pm @ np.array([0.34 - 0.03 * close, 0, 0.74, 1.0]))[:3]
    b = (pm @ np.array([-0.3 + 0.03 * close, 0, 0.72, 1.0]))[:3]
    fwd = -pm[:3, 2]
    twh = dict(hand_l=(handle_at(pm, 0.17, 0.03), fwd + vec(0, -0.3, 0), vec(0, -1, 0), 0.75, 0.3)) if tw_in > 0.5 else None
    zoh = dict(hand_r=(handle_at(pm, -0.17, 0.03), fwd + vec(0, -0.3, 0), vec(0, -1, 0), (0.7, 0.7, 0.7, 0.7), 0.3, 0.3)) if zo_in > 0.6 else None
    if t >= ZO_BACK - 0.35:              # she comes up the last steps to her side of the handle, and bends in
        come = keys(t, [(ZO_BACK - 0.35, 0.0), (ZO_BACK + 0.25, 1.0)])
        d = runner_d('zo', ZO_BACK - 0.35)
        b0, _h = side_of(d, -0.42)
        b = mix(b0, b, come)
        if come < 1:
            legs, bob = run_legs(come * 2.2 * math.pi, stride=0.2 * (1 - come), lift=0.1 * (1 - come))
            zo.update(legs)
        bent_over(s, t, pm, live(tw, t, 1, sway=0.5), live(zo, t, 2, sway=0.5), tw_in, zo_in, tw_hands=twh, zo_hands=zoh, tw_at=a, zo_at=b)
    else:
        yaw = math.degrees(math.atan2(-pm[0, 2], -pm[2, 2]))
        q = dict(live(tw, t, 1, sway=0.5)); q['lean'] = q.get('lean', 0.0) + 8 + 44 * tw_in
        twinsen(s, a, yaw + 14, q, hands=twh)
        zo_running(s, t)
    pov(s, pm, pitch=keys(t, [(STOP, 32.0), (TW_UP + 0.5, 35.0)]), fov=62)
    s.post = dict(glow=0.25, t=t)


BUILD = dict(coo=coo_frame, off=off_frame, chase=chase_frame, line=line_frame, home=home_frame)


# ---------------------------------------------------------------- the frames
def frame(i, size=(640, 360), ss=1):
    name, k, n = shot_of(i)
    s = base_scene(size, ss)
    s.time = i / FPS
    s.shot = name
    BUILD[name](s, k / FPS, n / FPS)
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
    elif argv[0] == 'table':
        for name, a, b, t, d, what in table():
            print('%-6s %4d-%4d  %5.2f s  %4.1f s  %s' % (name, a, b, t, d, what))
    else:
        print(__doc__)


if __name__ == '__main__':
    main(sys.argv[1:])
