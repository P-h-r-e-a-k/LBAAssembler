"""Film 3, the Polar dream's two endings (DREAMF.SMK: FunFrock lands on the peak first; DREAMT.SMK: Twinsen does). The game's
first chapter is a dream: Twinsen chases FunFrock up Polar Island to a ramp that leaps onto the rocky peak; the race fades to
white, one of these plays, and he is in his bed at home, Zoe shaking him awake. No words. Each opens on white (the race has
just faded to it) and ends on a picture that holds (the engine fades the last frame out itself).

    film3.py faces                                   (FACES' heads, render/models3.py of the branch dream-films-1, into the work folder)
    film3.py still F|T <frame> <out.png> [--size WxH] [--ss n]
    film3.py frames F|T <out folder> [--only a-b] [--step n] [--size WxH] [--ss n] [--jobs n]
    film3.py animatic F|T <out folder> [--step n]    (320x200, one sample, every n-th frame held; an .mp4 with the sound)
    film3.py mp4 F|T <frames folder> <out.mp4> [--only a-b]     (the frames with the film's sound, to look at)
    film3.py sheet F|T <frames folder> <out.png>     (a contact sheet: four frames a shot, named)
    film3.py table                                   (the storyboard)

The finished film: `make_film.py <frames> <out> DREAMF --film film3f --pack-sound --block-hold 16 --sheet --mp4` (film3t for
DREAMT: film3f.py / film3t.py and sound3f.py / sound3t.py give make_film one film each).

DREAMF, "a big man in a big car": his red car lands first; he throws up his arms at the crystal and it lights; he grows -- a
giant over the island, laughing; his face comes down to peer at the digger, tiny on the plateau; a finger as thick as the
digger flicks it off the edge; Twinsen falls into white; a giant hand comes down on his shoulder -- and it is Zoe's, on his
shoulder in his bed, shaking him.
DREAMT, "smiling, and steering": the digger lands first; the crystal opens in light and he reaches out to it; FunFrock's car
hangs from the plateau's edge by its bumper, his grin fading as it slips; the light fills the picture, and what is left of it
is the candle by the bed: Twinsen asleep, smiling, steering.

The storyboard is SHOTS (a film's shots: name, frames); frame(film, i) builds a frame's scene and what is drawn over it (`post`:
the white, the crystal's glow and rays, dust, the fall's streaks). The set is render/polar.py. The faces come from FACES
(models3.py): `tw_face` and `ff_face` give a face's settings at the film's time, `twinsen_head` / `funfrock_head` are the one
place each head is chosen.
"""
import importlib
import math
import os
import subprocess
import sys
from concurrent.futures import ThreadPoolExecutor
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, 'render'))
from scenelib import *     # noqa: E402
import models as M         # noqa: E402
import models2 as M2       # noqa: E402
import polar as P          # noqa: E402

FPS = 15
WORK = os.environ.get('DREAMFILM_WORK', 'E:/dump/TEMP/films/dreamset/work')
RENDER = os.environ.get('DREAMFILM_RENDER', os.path.join(WORK, 'render.exe'))
FACES_DIR = os.path.join(WORK, 'faces')
LOW, HIGH = P.LOW, P.HIGH

SHOTS = {
    'F': [
        ('leap', 27),      # from white: both cars in the air between the ramp and the peak, the red one ahead
        ('land', 27),      # on the plateau: the red car slams down, bounces, slides to a stop under the crystal; the digger behind it
        ('crystal', 21),   # FunFrock at the crystal, his arms thrown up: it lights; he begins to grow
        ('giant', 33),     # from far off: he rises over the island, three times the peak's height, and laughs
        ('look', 27),      # from beside the digger: his face comes down out of the sky to peer at it
        ('flick', 27),     # the plateau's edge from the side: a finger cocked against its thumb -- flick -- the digger sails off
        ('fall', 21),      # Twinsen and the digger falling past the peak's wall, into white
        ('hand', 42),      # white: a giant hand comes down on his shoulder -- the bed, Zoe's hand on his shoulder, shaking him
    ],
    'T': [
        ('leap', 27),      # from white: both cars in the air, the digger ahead
        ('land', 27),      # the digger lands and slides to a stop under the crystal; behind it the red car comes down short
        ('crystal', 33),   # Twinsen before the crystal: it lights, opens like a flower, white inside; he reaches out
        ('edge', 36),      # the edge: the red car hangs by its bumper, FunFrock looking up, his grin fading as it slips
        ('light', 24),     # his hand against the light; the light fills the picture
        ('bed', 48),       # ... and is the candle by his bed: he sleeps, smiling, steering; Zoe's hand comes to his shoulder
    ],
}
NAMES = {'F': 'DREAMF', 'T': 'DREAMT'}


def total(film):
    return sum(n for _, n in SHOTS[film])


def shot_of(film, i):
    for name, n in SHOTS[film]:
        if i < n:
            return name, i, n
        i -= n
    name, n = SHOTS[film][-1]
    return name, n - 1, n


def mark(film, name, u=0.0):
    """The film's time at u seconds into a shot (the sound is timed to these)."""
    at = 0
    for nm, n in SHOTS[film]:
        if nm == name:
            return at / FPS + u
        at += n
    raise KeyError(name)


# the marks the acting and the sound share (seconds into their shots)
TOUCH1, TOUCH2 = 0.0, 11 / FPS           # land: the first car's wheels down, the second's
STOP1 = 15 / FPS
LIGHT_UP = 6 / FPS                       # crystal: it lights
OPEN = (10 / FPS, 24 / FPS)              # crystal (T): it opens
GROW = (0.0, 18 / FPS)                   # giant: he grows
LAUGH = 19 / FPS                         # giant: he laughs, to the shot's end
FACE_DOWN = (2 / FPS, 16 / FPS)          # look: his face comes down
COCK, FLICK = 9 / FPS, 15 / FPS          # flick: the finger cocked, let go
TOUCH = 18 / FPS                         # hand: the giant hand lands on his shoulder; the bed from the frame after
SHAKES = (23 / FPS, 29 / FPS, 35 / FPS)  # hand: Zoe shakes him
SLIPS = (12 / FPS, 24 / FPS)             # edge: the bumper slips
WHITE_T = (8 / FPS, 20 / FPS)            # light: the light fills the picture
PAN = (10 / FPS, 24 / FPS)               # bed: from the candle to his face
ZOE_IN = 36 / FPS                        # bed: her hand comes in


# ---------------------------------------------------------------- the faces (FACES' lane: models3.py)
_F3 = False


def faces():
    """FACES' module (models3), or None while it has not been fetched (`film3.py faces`)."""
    global _F3
    if _F3 is False:
        _F3 = None
        if os.path.exists(os.path.join(FACES_DIR, 'models3.py')):
            sys.path.insert(0, FACES_DIR)
            _F3 = importlib.import_module('models3')
    return _F3


def twinsen_head(s, p):
    """Twinsen's head, wherever he is drawn whole (the one place it is chosen)."""
    f3 = faces()
    return f3.twinsen_head(s, p) if f3 else M2.twinsen_head(s, p)


def funfrock_head():
    """FunFrock's head for polar.funfrock (None: polar's own block of a head)."""
    f3 = faces()
    return f3.funfrock_head if f3 else None


def _expr(table, name):
    f3 = faces()
    return dict(getattr(f3, table)[name]) if f3 else {}


def _mix(a, b, t):
    f3 = faces()
    if not f3:
        return dict(a if t < 0.5 else b)
    out = f3.blend(a, b, ease(t))
    return out if out is not None else dict(a if t < 0.5 else b)


def ff_face(film, t):
    """FunFrock's face at the film's time: FACES' settings (FF_POSE's names)."""
    grin, laugh = _expr('FF_EXPR', 'grin'), _expr('FF_EXPR', 'laugh')
    if film == 'F':
        tl = mark('F', 'giant', LAUGH)
        if t < tl:
            return grin
        if t < mark('F', 'look'):
            f = _mix(grin, laugh, (t - tl) / 0.25)
            f['mouth_open'] = f.get('mouth_open', 0.1) * (0.75 + 0.25 * math.sin((t - tl) * 2 * math.pi * 5))
            return f
        f = dict(grin)                       # peering at the digger: one brow up, his eyes down on it
        f.update(gaze=(0.25, -0.5), lids=0.2, brow_asym=0.8)
        return f
    t0 = mark('T', 'edge')
    uneasy, worried, alarm = _expr('FF_EXPR', 'uneasy'), _expr('FF_EXPR', 'worried'), _expr('FF_EXPR', 'alarm')
    u = t - t0
    if u < SLIPS[0]:
        return _mix(grin, uneasy, (u - SLIPS[0] + 0.3) / 0.3)
    if u < SLIPS[1]:
        return _mix(uneasy, worried, (u - SLIPS[0]) / 0.5)
    return _mix(worried, alarm, (u - SLIPS[1]) / 0.2)


def tw_face(film, t):
    """Twinsen's face at the film's time: FACES' settings (models.DEFAULT_POSE's names and models3's)."""
    if film == 'F':
        if t < mark('F', 'fall'):
            return dict(lids=0.02, eye_big=1.15, mouth_open=0.35, smile=-0.6, lid_tilt=12, gaze=(0, 0.6))      # looking up at him
        if t < mark('F', 'hand', TOUCH + 1 / FPS):
            return _expr('TW_EXPR', 'falling')
        # asleep, a bad dream: his eyes shut tight, his mouth working
        u = t - mark('F', 'hand', TOUCH)
        return dict(lids=1.0, lid_tilt=16, smile=-0.8, mouth_open=0.25 + 0.2 * math.sin(u * 9), mouth_wide=0.8, cheeks=0.0)
    if t < mark('T', 'bed'):
        return _expr('TW_EXPR', 'wonder')
    return _expr('TW_EXPR', 'asleep_smiling')


# ---------------------------------------------------------------- the places
RUN_X = -3.0                              # the line the cars come in on (the plateau's lower terrace, open at its south edge)
EDGE_Z = P.HM_Z0 + 22 * P.CELL            # the south edge there
ARC_A = vec(RUN_X, 14.5, 27.0)            # the leap: from over the ramp ...
ARC_B = vec(RUN_X, LOW, 6.9)              # ... to the plateau
STOP = vec(-3.2, LOW, 0.7)                # where the first car stops, under the crystal
STOP2 = vec(-4.6, LOW, 4.6)               # the second
FF_STAND = vec(-1.9, LOW, 1.5)            # where the winner stands before the crystal (it is east of him, +x)
GIANT_AT = vec(-1.0, -4.0, -26.0)         # the giant's feet: in the sea north of the peak
GIANT = 46.0                              # his size, times the game's
LIP = vec(RUN_X + 0.35, LOW, EDGE_Z)       # where the red car's bumper catches the edge (DREAMT)
SUN = unit(vec(-0.5, 0.62, 0.6))


def arc(p):
    """The leap: a place p of the way (0 over the ramp .. 1 the wheels down) and the car's pitch there (degrees, nose up)."""
    q = ARC_A + (ARC_B - ARC_A) * p
    q[1] += 5.6 * 4 * p * (1 - p)
    dy = (ARC_B[1] - ARC_A[1]) + 5.6 * 4 * (1 - 2 * p)
    dz = ARC_B[2] - ARC_A[2]
    return q, math.degrees(math.atan2(dy, abs(dz)))


def car_m(pos, yaw=180.0, pitch=0.0, roll=0.0):
    """A car's matrix: its wheels' ground point at pos, heading yaw (180: north, into the plateau), pitched nose up, rolled --
    about its middle."""
    return T(*pos) @ Ry(yaw) @ T(0, 0.45, 0) @ Rx(-pitch) @ Rz(roll) @ T(0, -0.45, 0)


def base_scene(size, ss, t, lamps=True):
    s = P.DayScene(size[0], size[1], ss) if lamps else Scene(size[0], size[1], ss)
    P.dream_materials(s)
    M.materials(s); M2.materials(s)
    f3 = faces()
    if f3:
        f3.materials(s)
    P.materials(s)
    s.time = t
    s.sun_dir = SUN
    s.fog_density = 0.0006; s.wave_scale = 3.0; s.cloud_cover = 0.5
    s.post = dict(white=0.0, glows=[], rays=None, puffs=[], streaks=0.0, bloom=0.35, tint=None)
    return s


def set_peak(s, glow=0.0, open_=0.0, far=True, pillars=True, flicker=0.0):
    P.island(s, far)
    if pillars:
        P.pillars(s)
    P.crystal(s, os.path.join(WORK, 'crystal_%d_%d_%d_%d.tri' % (os.getpid(), int(glow * 1000), int(open_ * 1000), int(flicker * 1000))), glow, open_, flicker)
    if glow > 0.02:
        c = vec(P.CRYSTAL_AT[0], P.CRYSTAL_AT[1] + P.CRYSTAL_H * 0.5, P.CRYSTAL_AT[2])
        s.post['glows'].append((c, 0.16 - 0.08 * open_, (0.75, 1.0, 0.82) if open_ < 0.4 else (1.0, 1.0, 0.92), (0.5 - 0.3 * open_) * min(1.5, glow) * (1 + flicker)))


def twinsen_standing(s, m, pose, film, t):
    """Twinsen whole (models.twinsen's body in the dream's clothes), his feet at m's origin; the head by twinsen_head."""
    p = dict(pose); p.update(tw_face(film, t)); p.update({k: v for k, v in pose.items() if k.startswith('head_') or k.startswith('tail_')})
    with s.push(m @ T(0, M.HIP_H, 0)):
        out = M.twinsen(s, p, sitting=False, head=twinsen_head)
        P.dress_dream(s)
    return out


def hs(pos, fw, palm, curl=0.4, spread=0.3):
    return dict(pos=vec(*pos), fw=unit(fw), palm=unit(palm), curl=curl, spread=spread)


def put_hand(pose, key, h):
    pose[key] = h['pos']; pose[key + '_fw'] = h['fw']; pose[key + '_palm'] = h['palm']; pose[key + '_curl'] = h['curl']; pose[key + '_spread'] = h['spread']


def dust(s, at, t0, t, n=5, size=0.5, seed=0, col=(0.62, 0.8, 0.74)):
    """Puffs kicked up at `at` at time t0 (the plateau's crystal dust: pale green), spreading and thinning."""
    a = t - t0
    if a < 0 or a > 1.2:
        return
    rng = np.random.default_rng(seed)
    for _ in range(n):
        d = rng.uniform(-1, 1, 3) * (0.3, 0.1, 0.3)
        v = rng.uniform(-1, 1, 3) * (1.3, 0.0, 1.3) + (0, rng.uniform(0.3, 0.9), 0)
        s.post['puffs'].append((np.asarray(at, float) + d + v * (1 - math.exp(-a * 2.2)) * 0.6, size * (0.5 + 1.2 * a ** 0.6), col, 0.55 * max(0.0, 1 - a / 1.2)))


# ---------------------------------------------------------------- the shots
def shot_leap(s, film, u, k, n):
    first, second = ('ff', 'digger') if film == 'F' else ('digger', 'ff')
    p1 = lerp(0.30, 0.985, u / (n / FPS)); p2 = p1 - 0.25
    q1, pt1 = arc(p1); q2, pt2 = arc(max(0.0, p2))
    if p2 < 0:
        q2 = q2 + vec(0, 0, 1) * (-p2) * 20 + vec(0, -1, 0) * (-p2) * 8
    s.post['white'] = 1 - ease(k / 7.0)
    P.car(s, first, car_m(q1, 180, pt1 * 0.6, 4 * math.sin(u * 5)))
    P.car(s, second, car_m(q2 + vec(0.9 if film == 'F' else -0.9, 0, 0), 180 + (6 if film == 'T' else -4), pt2 * 0.6 - (10 * ease((u - 0.9) / 0.6) if film == 'T' else 0), 5 * math.sin(u * 4 + 1)))
    set_peak(s)
    look = q1 * 0.55 + q2 * 0.45
    s.look((-12.0 + 0.4 * u, 23.2 + 0.3 * u, 13.5 - 0.5 * u), look + vec(0.5, 0.3, -1.2), 36)


def land_path(u, t0, a, b, slide):
    """A car's place and attitude coming down at a at time t0 and sliding to b: (pos, yaw, pitch, roll, in the air?)."""
    w = u - t0
    if w < 0:                                 # still coming in
        p = 1 + w * 0.42
        q, pt = arc(p)
        q = q + (np.asarray(a) - ARC_B)
        return q, 180.0, pt * 0.6, 0.0, True
    d = 1 - math.exp(-w * 3.2)                # the slide: fast, then spent
    q = np.asarray(a, float) + (np.asarray(b, float) - a) * min(1.0, d * 1.04)
    hop = 0.38 * max(0.0, math.sin(math.pi * w / 0.36)) if w < 0.36 else 0.1 * max(0.0, math.sin(math.pi * (w - 0.36) / 0.2)) if w < 0.56 else 0.0
    q = q + vec(0, hop, 0)
    yaw = 180 + slide * math.sin(min(1.0, w / 0.9) * math.pi) * (1 - 0.3 * w) + slide * 0.35 * ease(w / 0.9)
    pitch = -7 * math.exp(-w * 5) * math.cos(w * 14) + (6 if hop > 0.05 else 0)
    roll = slide * 0.25 * math.exp(-w * 2.5) * math.sin(w * 9)
    return q, yaw, pitch, roll, hop > 0.02


def shot_land(s, film, u, k, n, t):
    first, second = ('ff', 'digger') if film == 'F' else ('digger', 'ff')
    q, yaw, pt, rl, air = land_path(u, TOUCH1, ARC_B, STOP, 26.0)
    P.car(s, first, car_m(q, yaw, pt, rl), round_wheels=True)
    t0 = t - u
    dust(s, ARC_B, t0 + TOUCH1, t, 6, 0.55, 1)
    dust(s, ARC_B + (STOP - ARC_B) * 0.5, t0 + TOUCH1 + 0.36, t, 6, 0.6, 2)
    if film == 'F':
        a2 = ARC_B + vec(-0.8, 0, 0.4)
        q2, yaw2, pt2, rl2, _ = land_path(u, TOUCH2, a2, STOP2, -34.0)
        P.car(s, second, car_m(q2, yaw2, pt2, rl2))
        dust(s, a2, t0 + TOUCH2, t, 6, 0.55, 3)
    else:
        # the red car comes down short: its nose meets the plateau's lip, its tail drops away
        w = u - TOUCH2
        lip = LIP
        if w < 0:
            q2, pt2 = arc(1 + w * 0.42)
            q2 = q2 + vec(LIP[0] - RUN_X, -1.35 * (1 + w * 0.42) ** 6, EDGE_Z - ARC_B[2] + 0.75)
            P.car(s, second, car_m(q2, 180, pt2 * 0.6))
        else:
            sw = 86 * (1 - math.exp(-w * 5)) + 7 * math.exp(-w * 2) * math.sin(w * 13)
            P.car(s, second, edge_car_m(lip, sw, 0.0), round_wheels=True)
            dust(s, lip, t0 + TOUCH2, t, 9, 0.7, 4)
            # (one of its wheels, knocked off, sails up over the lip and drops back out of sight)
            wy = 0.4 + 5.6 * w - 0.5 * 12.0 * w * w
            if wy > -0.6:
                with s.push(T(lip[0] + 0.75 + 0.5 * w, LOW + wy, lip[2] - 0.2 - 0.9 * w) @ Ry(25) @ Rx(560 * w) @ Rz(90)):
                    s.torus('loose_wheel', 'tyre_grey', (0, 0, 0), 0.145, 0.075)
                    s.cyl('loose_wheel', 'hub_red', (0, -0.05, 0), (0, 0.05, 0), 0.11, rnd=0.01)
                    s.sphere('loose_wheel', 'hub_gold', (0, 0.06, 0), 0.05)
    set_peak(s)
    shake = 0.05 * math.exp(-(u - TOUCH1) * 7) * math.sin(u * 60) + (0.04 * math.exp(-(u - TOUCH2) * 7) * math.sin(u * 60) if u > TOUCH2 else 0)
    s.look((-4.9, LOW + 0.5 + shake, -2.3), (-3.6, LOW + 0.95 + shake, 4.0), 50)


def edge_car_m(lip, swing, slip):
    """The red car hanging by its bumper from the plateau's lip (lip: a point of the edge, the wall below facing +z): swung
    down by `swing` degrees from level (90: hanging nose up, its wheels to the wall), `slip` how far the bumper has let go."""
    # the bumper's bar: at the car's (0, 0.3, 0.76); it stays on the lip, the car turns down round it
    return T(lip[0], lip[1] + 0.03 - slip, lip[2] + 0.02) @ Ry(180) @ Rx(-swing) @ T(0, -0.3, -0.76)


def shot_crystal_f(s, u, k, n, t):
    g = keys(u, [(LIGHT_UP - 0.1, 0.0), (LIGHT_UP + 0.25, 1.25), (LIGHT_UP + 0.5, 0.95), (1.4, 1.1)])
    fl = 0.08 * math.sin(u * 31) * (g > 0.1)
    grow = keys(u, [(14 / FPS, 1.0), (n / FPS, 2.4)])
    up = ease((u - 0.15) / 0.3)
    pose = dict(lean=-6 * up, head_pitch=-22 * up, shoulders=up)
    put_hand(pose, 'hand_l', hs((-0.62, 1.2 + 0.62 * up, 0.12), (-0.3, 1, 0.1), (0, 0, 1), 0.95, 0.0))
    put_hand(pose, 'hand_r', hs((0.62, 1.2 + 0.62 * up, 0.12), (0.3, 1, 0.1), (0, 0, 1), 0.95, 0.0))
    for key in ('hand_l', 'hand_r'):      # (shaking his fists)
        pose[key] = pose[key] + vec(0, 0.03 * math.sin(u * 22) * up, 0)
    with s.push(T(*FF_STAND) @ Ry(90) @ Sc(grow)):
        P.funfrock(s, pose, funfrock_head(), ff_face('F', t))
    P.car(s, 'ff_empty', car_m(STOP, 206), round_wheels=True)
    P.car(s, 'digger', car_m(STOP2, 152))
    set_peak(s, g, 0.0, flicker=fl)
    if g > 0.05:
        s.post['rays'] = (vec(P.CRYSTAL_AT[0], HIGH + 2.6, P.CRYSTAL_AT[2]), 0.5 * min(1.0, g), u * 0.7, (0.7, 1.0, 0.8))
    s.look((-5.6, LOW + 0.45, 2.7), (-0.6, LOW + 2.6 + 1.0 * (grow - 1), 1.4), 50)


def giant_pose(u_laugh):
    """The giant's laugh: his head back, his shoulders heaving, fists on his hips."""
    pose = dict(shoulders=0.0)
    if u_laugh > 0:
        b = math.sin(u_laugh * 2 * math.pi * 5)
        on = ease(u_laugh / 0.25)
        pose.update(lean=-9 * on + 1.5 * b * on, head_pitch=-24 * on + 4 * b * on, shoulders=on * (0.5 + 0.5 * b), laugh=on)
    put_hand(pose, 'hand_l', hs((-0.4, 0.78, 0.14), (0.5, -0.3, 1), (0, 0, -1), 0.9, 0.0))
    put_hand(pose, 'hand_r', hs((0.4, 0.78, 0.14), (-0.5, -0.3, 1), (0, 0, -1), 0.9, 0.0))
    return pose


def shot_giant(s, u, k, n, t):
    g = ease((u - GROW[0]) / (GROW[1] - GROW[0]))
    sc = 2.4 * (GIANT / 2.4) ** g * (1 + 0.05 * math.sin(math.pi * min(1.0, max(0.0, (u - GROW[1]) / 0.3))))
    at = lerp(FF_STAND + vec(0, 0, 0), GIANT_AT, ease(g * 1.15))
    with s.push(T(*at) @ Sc(sc)):
        P.funfrock(s, giant_pose(u - LAUGH), funfrock_head(), ff_face('F', t))
    P.car(s, 'ff_empty', car_m(STOP, 206)); P.car(s, 'digger', car_m(STOP2, 152))
    set_peak(s, 1.0, 0.0, flicker=0.1 * math.sin(u * 29))
    sh = 0.25 * math.sin(u * 2 * math.pi * 5) * ease((u - LAUGH) / 0.3)
    top = at[1] + sc * 1.45
    s.look((-58.0 - 6 * u, 16.0, 92.0 + 6 * u), (-2.0, max(20.0, top * 0.62) + sh, 0.0), 44)


def shot_look(s, u, k, n, t):
    d = ease((u - FACE_DOWN[0]) / (FACE_DOWN[1] - FACE_DOWN[0]))
    lean = lerp(6, 35, d)
    at = lerp(GIANT_AT, vec(-4.0, -21.5, -34.0), d)
    pose = dict(lean=lean, head_pitch=lerp(14, 32, d), head_yaw=6 * math.sin(u * 1.2) * d, head_roll=lerp(0, -9, d))
    put_hand(pose, 'hand_l', hs((-0.45, 0.7, 0.1), (0, -1, 0.2), (1, 0, 0), 0.5, 0.2))
    put_hand(pose, 'hand_r', hs((0.45, 0.7, 0.1), (0, -1, 0.2), (-1, 0, 0), 0.5, 0.2))
    with s.push(T(*at) @ Sc(GIANT)):
        head = P.funfrock(s, pose, funfrock_head(), ff_face('F', t))['head']
    digger_with_twinsen(s, car_m(STOP2, 152), 'F', t, up=1.0, shake=d)
    P.car(s, 'ff_empty', car_m(STOP, 206))
    set_peak(s, 1.0, 0.0)
    eye = vec(-3.3, LOW + 0.35, 7.7)
    s.look(eye, lerp(STOP2 + vec(0, 1.0, 0), eye + unit(head - eye) * 8.0, 0.62), 62)


def digger_with_twinsen(s, m, film, t, up=0.0, shake=0.0):
    """The digger with Twinsen leaning out of its cab's side to look (the game's has him behind its glass): his head and
    shoulders at the door, turned up by `up`."""
    P.car(s, 'digger_empty', m)
    f3 = faces()
    face = tw_face(film, t)
    face.update(head_pitch=-38 * up, head_yaw=30, head_roll=6 * math.sin(t * 23) * shake * 0.3)
    with s.push(m @ T(-0.5, 0.78, 0.0) @ Ry(-70) @ Rz(14) @ Sc(0.8)):
        if f3:
            f3.twinsen_bust(s, face, 'jumper')
        else:
            with s.push(T(0, -0.36, 0)):
                M.twinsen(s, face, sitting=True, head=twinsen_head); P.dress_dream(s)


def giant_hand(s, palm, fw, pn, curl, point, spread=0.1, from_=None, scale=GIANT, name='gi'):
    """The giant's hand and sleeve reaching in from his shoulder, far out of the picture."""
    sh = np.asarray(from_ if from_ is not None else GIANT_AT + vec(12, 50, 10), float)
    palm = np.asarray(palm, float)
    return M2.arm(s, name + '_arm', name + '_hand', 1, sh, palm, fw, pn, 0.3 * scale, 0.3 * scale, 0.13 * scale, 0.11 * scale, 0.075 * scale,
                  'ffs_robe', 'ffs_skin', curl, spread, hand_size=1.75 * scale, point=point, pole=(0.3, 1.0, -0.3))


FLICK_HAND = 21.0      # the hand's size in the flick (smaller than the giant's own: a finger as thick as the digger, and the whole hand in the picture)


def flick_car(u):
    """The digger's flight once flicked: (matrix, gone over the edge?)."""
    w = u - FLICK
    if w < 0:
        return car_m(STOP2, 152), False
    q = STOP2 + vec(-0.2 * w, 0.15 + 6.5 * w - 0.5 * 20 * w * w, 9.0 * w)
    if q[2] < EDGE_Z - 1.0:
        q[1] = max(q[1], LOW)
    spin = 620 * w
    return T(*q) @ Ry(152 + spin * 0.4) @ T(0, 0.6, 0) @ Rx(spin) @ Rz(spin * 0.3) @ T(0, -0.6, 0), True


def shot_flick(s, u, k, n, t):
    # the hand: in from the north, its index finger curled down against the thumb beside the digger; cocked back; let go
    arrive = ease(u / 0.5)
    cock = ease((u - COCK) / 0.25) * (1 - ease((u - FLICK) / 0.05))
    done = ease((u - FLICK) / 0.06)
    tremble = 0.05 * math.sin(u * 55) * cock
    base = STOP2 + vec(-0.1, 1.55, -2.45)
    palm = base + vec(0, 4 * (1 - arrive), -6 * (1 - arrive)) + vec(tremble, 0, -0.3 * cock + 0.45 * done)
    giant_hand(s, palm, (0.05, -0.38, 1), (0, -1, -0.25), curl=lerp(0.9, 0.78, cock), point=done, spread=0.1,
               from_=palm + vec(-1.5, 6.5, -7.5), scale=FLICK_HAND)
    m, flying = flick_car(u)
    if flying:
        P.car(s, 'digger', m)
        dust(s, STOP2, t - u + FLICK, t, 7, 0.6, 9)
    else:
        digger_with_twinsen(s, m, 'F', t, up=1.0, shake=cock)
    P.car(s, 'ff_empty', car_m(STOP, 206))
    set_peak(s, 1.0, 0.0)
    sh = 0.08 * math.exp(-max(0.0, u - FLICK) * 6) * math.sin(u * 50) * (u > FLICK)
    s.look((0.9, HIGH + 0.75 + sh, 5.3), (-4.4, LOW + 1.25, 5.0), 52)


def flail(u, ph=0.0):
    """Twinsen's limbs as he falls: arms and legs thrown wide, wheeling."""
    pose = dict(lean=-12 + 6 * math.sin(u * 7 + ph), hunch=0.6, tail_lift=0.9, tail_sway=10 * math.sin(u * 13))
    for side, key in ((-1, 'hand_l'), (1, 'hand_r')):
        a = u * 9 + ph + (0 if side < 0 else 2.1)
        put_hand(pose, key, hs((side * (0.33 + 0.05 * math.sin(a)), 0.42 + 0.14 * math.sin(a), 0.2 + 0.1 * math.cos(a)), (side * 0.6, 0.8, 0.3), (0, 0, 1), 0.05, 1.0))
    pose.update(foot_l=(-0.2, 0.12 + 0.12 * math.sin(u * 8 + ph)), foot_r=(0.2, 0.12 - 0.12 * math.sin(u * 8 + ph)), foot_l_lift=0.1 + 0.05 * math.sin(u * 8), foot_r_lift=0.1 - 0.05 * math.sin(u * 8),
                foot_l_turn=-30, foot_r_turn=30, knees=0.6)
    return pose


def shot_fall(s, u, k, n, t):
    # seen from above, falling with him: the peak's wall rushing up past, the sea far below coming white
    y = 19.0 - 5.0 * u - 4.0 * u * u
    c = vec(RUN_X - 0.3, y, EDGE_Z + 3.4)
    m = T(*c) @ Ry(20 + 50 * u) @ Rx(-78 + 14 * math.sin(u * 5)) @ Rz(12 * math.sin(u * 4)) @ T(0, -0.6, 0)
    twinsen_standing(s, m, flail(u), 'F', t)
    dq = c + vec(1.5 + 0.5 * u, -1.9 - 1.6 * u, 0.5)
    P.car(s, 'digger_empty', T(*dq) @ Ry(300 * u) @ Rx(240 * u + 40) @ T(0, -0.6, 0))
    set_peak(s, 1.0, 0.0, pillars=False)
    w = ease((u - 0.45) / 0.8)
    s.post['white'] = w
    s.post['streaks'] = 0.5 + 0.5 * w
    s.look(c + vec(0.4, 2.7 - 0.3 * u, 1.5), c + vec(0.15, -0.5, -0.1), 50)


# -- the bed (its own little world: polar.bed's frame, his head on the pillow at the origin)
BED_EYE = vec(0.42, 0.86, 0.78)
BED_AT = vec(0.02, 0.02, 0.1)
SHOULDER = vec(0.19, 0.09, 0.27)          # his left shoulder (toward +x, where Zoe stands), where the hand comes down


def sleeper(s, film, t, arms=None, dress='pyjamas', extra=None):
    """Twinsen on his back, his head on the pillow, in his striped pyjamas and night cap (the game's, as he wakes)."""
    f3 = faces()
    face = tw_face(film, t)
    if extra:
        face.update(extra)
    with s.push(T(0, -0.035, 0.26) @ Rx(-80)):
        if f3:
            f3.twinsen_bust(s, face, dress, arms)
        else:
            with s.push(T(0, -0.36, 0)):
                p = dict(face)
                if arms:
                    for key, a in (('hand_l', arms.get('l')), ('hand_r', arms.get('r'))):
                        if a:
                            p[key] = vec(*a[0]) + vec(0, 0.3, 0); p[key + '_fw'] = a[1]; p[key + '_palm'] = a[2]; p[key + '_curl'] = a[3]; p[key + '_spread'] = a[4]
                M.twinsen(s, p, sitting=True, head=twinsen_head)


def room(s, t, warm=1.0, flame=None):
    """The bedroom by candle light: the night outside the frame, the flame's lamp, a little cool light from the window."""
    s.sea = 0
    s.set_night(cover=1.0, cloud_dark=(0.004, 0.006, 0.01), cloud_lit=(0.004, 0.006, 0.01), town_glow=(0, 0, 0), amb_add=(0.035, 0.05, 0.075))
    s.sun_dir = unit(vec(0.5, 0.7, 0.5)); s.sun_col = vec(0.16, 0.2, 0.3)
    s.fog_density = 0.0
    s.exposure = 0.9
    P.bed(s)
    fl = P.candle(s, t)
    fk = 1 + 0.07 * math.sin(t * 17) + 0.05 * math.sin(t * 29.3)
    s.lamp((fl[0], fl[1] + 0.03, fl[2]), (2.3 * warm * fk, 1.25 * warm * fk, 0.5 * warm * fk), radius=0.03, rng=0.75, shadow=True)
    s.post['glows'].append((np.asarray(fl), 0.055, (1.0, 0.75, 0.4), 0.55 * warm))
    return fl


def shot_hand(s, u, k, n, t, size, ss):
    if u < TOUCH + 0.5 / FPS:
        # the white: he falls on his back, small; the hand, as big as he is, comes down on his shoulder
        s.sea = 0; s.cloud_cover = 0.0
        s.zenith = s.horizon = vec(6.0, 6.0, 6.0); s.fog_col = vec(1, 1, 1); s.fog_density = 0.0
        s.sun_dir = unit(vec(0.3, 0.8, 0.5)); s.sun_col = vec(1.7, 1.7, 1.7); s.exposure = 0.8
        c = vec(0, 0, 0)
        m = T(*c) @ Rx(-80 + 5 * math.sin(u * 6)) @ Rz(5 * math.sin(u * 5)) @ T(0, -0.75, 0)
        twinsen_standing(s, m, flail(u + 2.0), 'F', t)
        down = ease(u / TOUCH) ** 1.6
        sh = (m @ np.array([0.2, 0.92, 0.1, 1.0]))[:3]
        palm = sh + vec(0.5, 0.25, 0.1) + vec(1.2, 3.4, 0.6) * (1 - down)
        P.zoe_arm(s, palm, (-1, -0.42, -0.12), (0.15, -1, 0.1), from_=palm + vec(2.7, 3.0, 0.7), curl=0.22, spread=0.3, scale=7.5, name='gz')
        s.post['white'] = max(0.0, 1 - u / 0.2) * 0.9 + (0.75 if k == round(TOUCH * FPS) else 0.0)
        s.post['bloom'] = 0.2
        s.look(vec(0.5, 3.3, 1.5), vec(0.4, 0.2, 0.0), 46)
        return
    w = u - TOUCH - 1 / FPS
    room(s, t)
    shake = sum(math.exp(-max(0.0, u - a) * 9) * math.sin((u - a) * 30) * (u >= a) for a in SHAKES)
    ex = dict(head_roll=3.5 * shake, head_yaw=10 + 4 * shake, head_pitch=4)
    arms = {'l': ((0.2 + 0.01 * shake, -0.2, 0.2), (0.2, -1, 0.5), (0, 0, 1), 0.5, 0.2)}
    with s.push(T(0.012 * shake, 0, 0)):
        sleeper(s, 'F', t, arms=arms, extra=ex)
    palm = SHOULDER + vec(0.035 + 0.014 * shake, 0.085, 0.0)
    P.zoe_arm(s, palm, (-1, -0.3, -0.1), (0.1, -1, 0.1), from_=palm + vec(0.6, 0.26, 0.2), curl=0.42, spread=0.2)
    s.ellipsoid('zo_dress', 'dress', (1.25, 0.55, 0.55), (0.28, 0.6, 0.25))          # her, at the picture's edge
    s.post['white'] = max(0.0, 0.8 - w * 5)
    s.look(BED_EYE + vec(0, 0, 0.0), BED_AT, 46)


def reach_pose(u, r0, r1):
    """Twinsen before the crystal (it is at his front right, above): a step, then his arm out to it."""
    r = ease((u - r0) / (r1 - r0))
    step = ease((u - r0 + 0.5) / 0.4)
    pose = dict(lean=3 + 5 * r, head_pitch=-20 - 6 * r, head_yaw=4, tail_sway=6 * math.sin(u * 6) * (0.3 + r), tail_nod=-10 * r,
                foot_r=(0.1, 0.16 * step), foot_l=(-0.1, -0.05 * step), knees=0.1)
    # (the arm on the camera's side, his left)
    put_hand(pose, 'hand_l', hs((lerp(-0.215, -0.4, r), lerp(0.0, 0.95, r), lerp(0.03, 0.34, r)), lerp(vec(-0.1, -1, 0.1), vec(0, 0.75, 1), r), lerp(vec(1, 0, 0.1), vec(0, -0.6, 1), r), lerp(0.35, 0.05, r), r))
    return pose


def crystal_t(u):
    """DREAMT's crystal over the `crystal` shot: (glow, how far open)."""
    g = keys(u, [(LIGHT_UP - 0.1, 0.0), (LIGHT_UP + 0.25, 1.1), (OPEN[0], 0.95), (OPEN[1], 1.5)])
    o = ease((u - OPEN[0]) / (OPEN[1] - OPEN[0]))
    return g, o


def shot_crystal_t(s, u, k, n, t):
    g, o = crystal_t(u)
    twinsen_standing(s, T(*FF_STAND) @ Ry(78), reach_pose(u, 14 / FPS, 26 / FPS), 'T', t)
    P.car(s, 'digger_empty', car_m(STOP, 206))
    set_peak(s, g, o, flicker=0.06 * math.sin(u * 31) * (g > 0.1))
    if g > 0.05:
        s.post['rays'] = (vec(P.CRYSTAL_AT[0], HIGH + 2.2, P.CRYSTAL_AT[2]), 0.35 * min(1.0, g) + 0.1 * o, u * 0.7, (0.7, 1.0, 0.8) if o < 0.3 else (1.0, 1.0, 0.9))
    s.post['bloom'] = 0.3
    s.look(FF_STAND + vec(-2.7 + 0.12 * u, 1.0, 1.7 - 0.1 * u), (-0.9, LOW + 2.0 + 0.1 * u, 1.4), 58)


def shot_edge(s, u, k, n, t):
    lip = LIP
    slip = sum(0.11 * (1 - math.exp(-max(0.0, u - a) * 14)) for a in SLIPS)
    jolt = sum(math.exp(-max(0.0, u - a) * 6) * math.sin((u - a) * 26) * (u >= a) for a in SLIPS)
    swing = 88 + 2.0 * math.sin(u * 2.6) + 3.5 * jolt
    m = edge_car_m(lip, swing, slip)
    f3 = faces()
    if f3:
        # FACES' FunFrock at the wheel of the empty car: looking up at the lip
        P.car(s, 'ff_empty', m, round_wheels=True)
        face = ff_face('T', t)
        face.update(head_pitch=-22 + 3 * jolt, head_yaw=4 * math.sin(u * 1.7), gaze=(0.0, 0.35), tuft_sway=8 * jolt)
        with s.push(m @ T(0, 0.74, -0.14) @ Sc(0.6)):
            f3.funfrock(s, face)
    else:
        P.car(s, 'ff', m, round_wheels=True)
    set_peak(s, 1.4, 1.0, flicker=0.05 * math.sin(u * 31))
    for a in SLIPS:
        dust(s, lip + vec(0, 0.02, -0.1), t - u + a, t, 3, 0.12, int(a * 100))
    s.post['rays'] = (vec(P.CRYSTAL_AT[0], HIGH + 2.2, P.CRYSTAL_AT[2]), 0.5, u * 0.7, (1.0, 1.0, 0.9))
    push = ease(u / 2.2)
    # from the plateau, over the lip: the bumper on the edge, his face turned up to us, the ramp and the sea far below
    s.look((lip[0] + 0.3 - 0.1 * push, LOW + 2.6 - 0.45 * push, EDGE_Z - 0.3), (lip[0] + 0.02, LOW - 1.0 - slip * 0.6, lip[2] + 0.5), 46)


def shot_light(s, u, k, n, t):
    out = twinsen_standing(s, T(*FF_STAND) @ Ry(78), reach_pose(u + 2.0, 0, 0.1), 'T', t)
    w = ease((u - WHITE_T[0]) / (WHITE_T[1] - WHITE_T[0]))
    set_peak(s, 1.5 + w, 1.0, flicker=0.05 * math.sin(u * 31), pillars=False)
    s.post['rays'] = (vec(P.CRYSTAL_AT[0], HIGH + 2.0, P.CRYSTAL_AT[2]), 0.3 + w, u * 0.9, (1.0, 1.0, 0.92))
    s.post['bloom'] = 0.3 + 0.5 * w
    s.post['white'] = w
    s.post['tint'] = (1.0, 0.97, 0.88)
    # over his shoulder, close on his hand against the light, pushing in
    core = vec(P.CRYSTAL_AT[0], HIGH + 1.5, P.CRYSTAL_AT[2])
    hand = np.asarray(out['hand_l'], float)
    d = unit(core - hand)
    away = hand - np.asarray(out['head'], float); away[1] = 0          # (his head out of the picture's side)
    s.look(hand - d * (0.62 - 0.1 * u) + vec(0, -0.08, 0) + unit(away) * 0.34, hand + d * 1.5 + vec(0, 0.1, 0), 50)


def wheel_hands(u, on=1.0):
    """His hands up on a wheel that isn't there, steering: left a little, right, left (the bust's frame)."""
    a = math.radians(24 * math.sin(u * 2.6) * on + 6 * math.sin(u * 7.1) * on)
    arms = {}
    for side, key in ((-1, 'l'), (1, 'r')):
        x = side * 0.15 * math.cos(a) ; y = side * 0.15 * math.sin(a)
        arms[key] = ((x, -0.2 + y, 0.34), (-side * 0.25 * math.cos(a) - 0.3 * math.sin(a) * side, 1.0, 0.25), (-side, 0, 0.3), 0.9, 0.0)
    return arms


def shot_bed(s, u, k, n, t):
    fl = room(s, t)
    pan = ease((u - PAN[0]) / (PAN[1] - PAN[0]))
    steer = ease((u - 0.9) / 0.5)
    zin = ease((u - ZOE_IN) / 0.45)
    ex = dict(head_yaw=-8 + 5 * math.sin(u * 2.6) * steer, head_roll=4 * math.sin(u * 2.6 + 0.4) * steer, head_pitch=2)
    sleeper(s, 'T', t, arms=wheel_hands(u, steer), extra=ex)
    if zin > 0.01:
        palm = SHOULDER + vec(0.035, 0.085, 0.0) + vec(0.7, 0.45, 0.25) * (1 - zin)
        P.zoe_arm(s, palm, (-1, -0.3, -0.1), (0.1, -1, 0.1), from_=palm + vec(0.6, 0.26, 0.2), curl=0.42 - 0.2 * (1 - zin), spread=0.25)
        s.ellipsoid('zo_dress', 'dress', (1.25 + 0.4 * (1 - zin), 0.55, 0.55), (0.28, 0.6, 0.25))
    # from white: the light draws in to the candle's flame; then across to his face
    w = 1 - ease(u / 0.6)
    s.post['white'] = w
    s.post['tint'] = (1.0, 0.97, 0.88)
    s.post['glows'].append((np.asarray(fl), 0.05 + 0.5 * w, (1.0, 0.85, 0.55), 0.4 + 1.2 * w))
    eye0 = vec(fl[0] + 0.25, fl[1] + 0.12, fl[2] + 0.85); at0 = vec(fl[0], fl[1] - 0.02, fl[2])
    eye1 = vec(-0.42, 0.8, 0.82); at1 = vec(0.0, 0.07, 0.16)
    s.look(lerp(eye0, eye1, pan), lerp(at0, at1, pan), lerp(38, 48, pan))


def frame(film, i, size=(640, 400), ss=2):
    """A frame's scene; scene.post says what is drawn over the rendered picture."""
    name, k, n = shot_of(film, i)
    t = i / FPS
    u = k / FPS
    bed = name == 'bed' or (name == 'hand' and u >= TOUCH + 0.5 / FPS)
    s = base_scene(size, ss, t, lamps=not bed)
    if bed:
        s.night = None
    if name == 'leap':
        shot_leap(s, film, u, k, n)
    elif name == 'land':
        shot_land(s, film, u, k, n, t)
    elif name == 'crystal':
        (shot_crystal_f if film == 'F' else shot_crystal_t)(s, u, k, n, t)
    elif name == 'giant':
        shot_giant(s, u, k, n, t)
    elif name == 'look':
        shot_look(s, u, k, n, t)
    elif name == 'flick':
        shot_flick(s, u, k, n, t)
    elif name == 'fall':
        shot_fall(s, u, k, n, t)
    elif name == 'hand':
        shot_hand(s, u, k, n, t, size, ss)
    elif name == 'edge':
        shot_edge(s, u, k, n, t)
    elif name == 'light':
        shot_light(s, u, k, n, t)
    elif name == 'bed':
        shot_bed(s, u, k, n, t)
    if i == 0:
        s.post['white'] = 1.0
    return s


# ---------------------------------------------------------------- what is drawn over the rendered picture
def project(s, pts):
    """World points to the picture's pixels (x, y) and their distance along the view; render.c's camera."""
    pts = np.atleast_2d(np.asarray(pts, float))
    fw = unit(s.target - s.eye); rt = unit(np.cross(fw, s.up)); up = np.cross(rt, fw)
    th = math.tan(math.radians(s.fov) / 2)
    d = pts - s.eye
    z = d @ fw
    x = (d @ rt) / np.maximum(z, 1e-6) / (th * s.w / s.h)
    y = (d @ up) / np.maximum(z, 1e-6) / th
    return np.stack([(x + 1) * 0.5 * s.w, (1 - y) * 0.5 * s.h], 1), z


def blur(img, sigma):
    """A Gaussian blur (through the FFT; the picture padded so nothing wraps round)."""
    H, W = img.shape[:2]
    p = int(sigma * 3)
    a = np.pad(img, ((p, p), (p, p), (0, 0)), mode='edge')
    fy = np.fft.fftfreq(a.shape[0])[:, None]; fx = np.fft.rfftfreq(a.shape[1])[None, :]
    g = np.exp(-2 * (math.pi * sigma) ** 2 * (fx * fx + fy * fy))
    out = np.stack([np.fft.irfft2(np.fft.rfft2(a[:, :, c]) * g, a.shape[:2]) for c in range(a.shape[2])], 2)
    return out[p:p + H, p:p + W]


def post(s, rgb, depth, t):
    """The rendered picture (0..1) finished: dust (hidden behind what is nearer), the light's spill, the crystal's glow and
    rays, the fall's streaks, the white."""
    H, W = rgb.shape[:2]
    q = s.post
    img = rgb.copy()
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    sc = H / 400.0
    for at, size, col, alpha in q['puffs']:
        (px, py), z = project(s, at)[0][0], project(s, at)[1][0]
        if z < 0.2:
            continue
        r = size / z / math.tan(math.radians(s.fov) / 2) * H / 2
        if r < 0.7 or px < -r * 2 or px > W + r * 2:
            continue
        a = np.exp(-((xx - px) ** 2 + (yy - py) ** 2) / (r * r * 0.55)) * alpha * (depth > z - size * 0.5)
        img = img * (1 - a[:, :, None]) + np.asarray(col) * a[:, :, None]
    if q['bloom'] > 0:
        bright = np.clip(img - 0.7, 0, None)
        img = img + (blur(bright, 3 * sc) * 0.6 + blur(bright, 12 * sc) * 0.5 + blur(bright, 30 * sc) * 0.35) * q['bloom'] * 1.6 if not os.environ.get('DREAMFILM_NOPOST') else img
    for at, rad, col, strength in q['glows']:
        (px, py), z = project(s, at)[0][0], project(s, at)[1][0]
        if z < 0.05:
            continue
        r2 = (xx - px) ** 2 + (yy - py) ** 2
        R = rad * H
        g = np.exp(-r2 / (R * R)) * 0.8 + np.exp(-r2 / (R * R * 9)) * 0.35
        img = img + g[:, :, None] * np.asarray(col) * strength
    if q['rays'] is not None:
        at, strength, turn, col = q['rays']
        (px, py), z = project(s, at)[0][0], project(s, at)[1][0]
        if z > 0.05:
            ang = np.arctan2(yy - py, xx - px); rr = np.sqrt((xx - px) ** 2 + (yy - py) ** 2) / H
            ray = (0.5 + 0.5 * np.sin(ang * 7 + turn)) ** 3 * 0.6 + (0.5 + 0.5 * np.sin(ang * 13 - turn * 1.7 + 1.0)) ** 4 * 0.5 + (0.5 + 0.5 * np.sin(ang * 5 + turn * 0.6 + 2.0)) ** 2 * 0.25
            fall = np.exp(-rr * 2.6) * np.clip(rr * 14, 0, 1)
            img = img + (ray * fall)[:, :, None] * np.asarray(col) * strength
    if q['streaks'] > 0:
        rng = np.random.default_rng(5)
        st = np.zeros((H, W), np.float32)
        for _ in range(70):
            x = rng.uniform(0, W); sp = rng.uniform(500, 1100) * sc; ln = rng.uniform(30, 90) * sc
            y = (rng.uniform(0, H + 200 * sc) - t * sp) % (H + 200 * sc) - 100 * sc
            wd = rng.uniform(0.6, 1.6) * sc
            st += np.exp(-((xx - x) / wd) ** 2) * np.clip(1 - np.abs(yy - y) / ln, 0, 1) * rng.uniform(0.25, 0.7)
        img = img + st[:, :, None] * q['streaks']
    w = q['white']
    if w > 0:
        tint = np.asarray(q['tint'] if q['tint'] is not None else (1.0, 1.0, 1.0))
        tint = tint + (1 - tint) * max(0.0, (w - 0.8) / 0.2)       # (full white is white)
        img = img * (1 - w) + tint * w
    return np.clip(img, 0, 1)


def render_frame(film, i, out_png, size, ss, work):
    from PIL import Image
    if os.path.exists(out_png) and os.environ.get('DREAMFILM_KEEP'):
        return
    s = frame(film, i, size, ss)
    base = os.path.join(work, '%s%04d_%d' % (film, i, os.getpid()))
    scn, ppm, dep = base + '.scn', base + '.ppm', base + '.dep'
    s.write(scn)
    subprocess.run([RENDER, scn, ppm, dep], check=True)
    rgb = np.asarray(Image.open(ppm).convert('RGB'), float) / 255.0
    dep_a = np.fromfile(dep, np.float32).reshape(size[1], size[0])
    out = post(s, rgb, dep_a, i / FPS)
    Image.fromarray((out * 255 + 0.5).astype(np.uint8)).save(out_png)
    for f in (ppm, scn, dep):
        if os.path.exists(f):
            os.remove(f)
    for path, *_ in s.meshes:
        if os.path.basename(path).startswith('crystal_%d_' % os.getpid()) and os.path.exists(path):
            os.remove(path)


def table():
    out = []
    for film in 'FT':
        at = 0
        out.append('%s (%d frames, %.1f s)' % (NAMES[film], total(film), total(film) / FPS))
        for name, n in SHOTS[film]:
            out.append('  %-8s frames %3d-%3d  %4.1f s' % (name, at, at + n - 1, n / FPS))
            at += n
    return '\n'.join(out)


def main(argv):
    def opt(name, default):
        return argv[argv.index(name) + 1] if name in argv else default
    if not argv:
        print(__doc__); return
    if argv[0] == 'table':
        print(table()); return
    if argv[0] == 'faces':
        os.makedirs(FACES_DIR, exist_ok=True)
        src = subprocess.run(['git', '-C', HERE, 'show', opt('--from', 'dream-films-1') + ':tools/FerryFilm/render/models3.py'], check=True, capture_output=True).stdout
        open(os.path.join(FACES_DIR, 'models3.py'), 'wb').write(src)
        print('wrote', os.path.join(FACES_DIR, 'models3.py'), len(src), 'bytes'); return
    film = argv[1]
    if argv[0] == 'mp4':
        import wave
        import imageio_ffmpeg
        import sound3
        a, b = (int(v) for v in opt('--only', '0-%d' % (total(film) - 1)).split('-'))
        pcm = sound3.soundtrack(film).reshape(-1, 2)[int(a / FPS * sound3.RATE):int((b + 1) / FPS * sound3.RATE)]
        wav = argv[3][:-4] + '.wav'
        with wave.open(wav, 'wb') as w:
            w.setnchannels(2); w.setsampwidth(2); w.setframerate(sound3.RATE); w.writeframes(pcm.tobytes())
        subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(), '-y', '-loglevel', 'error', '-framerate', str(FPS), '-start_number', str(a), '-i', os.path.join(argv[2], 'f%04d.png'),
                        '-i', wav, '-frames:v', str(b - a + 1), '-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-crf', '16', '-vf', 'scale=1280:800:flags=neighbor' if '--pixels' in argv else 'scale=1280:800:flags=lanczos',
                        '-c:a', 'aac', '-b:a', '160k', argv[3]], check=True)
        os.remove(wav)
        print('wrote', argv[3]); return
    if argv[0] == 'sheet':
        from PIL import Image, ImageDraw
        shots = SHOTS[film]
        sheet = Image.new('RGB', (4 * 324 + 4, len(shots) * 204 + 4), (24, 24, 24))
        at = 0
        for r, (name, n) in enumerate(shots):
            for c in range(4):
                i = at + round(c * (n - 1) / 3)
                im = Image.open(os.path.join(argv[2], 'f%04d.png' % i)).convert('RGB').resize((320, 200), Image.BOX)
                ImageDraw.Draw(im).text((4, 2), '%s %d' % (name, i), fill=(255, 255, 0))
                sheet.paste(im, (4 + c * 324, 4 + r * 204))
            at += n
        sheet.save(argv[3]); print('wrote', argv[3]); return
    P.build_assets()
    if argv[0] == 'still':
        size = tuple(int(v) for v in opt('--size', '640x400').split('x'))
        render_frame(film, int(argv[2]), argv[3], size, int(opt('--ss', '2')), WORK)
        return
    animatic = argv[0] == 'animatic'
    size = (320, 200) if animatic else tuple(int(v) for v in opt('--size', '640x400').split('x'))
    ss = 1 if animatic else int(opt('--ss', '3'))
    step = int(opt('--step', '2' if animatic else '1'))
    out = argv[2]
    os.makedirs(out, exist_ok=True)
    a, b = (int(v) for v in opt('--only', '0-%d' % (total(film) - 1)).split('-'))
    starts = set(); at = 0
    for _, n_ in SHOTS[film]:
        starts.add(at); at += n_
    todo = [i for i in range(a, b + 1) if i % step == 0 or i == total(film) - 1 or i in starts]
    with ThreadPoolExecutor(int(opt('--jobs', '1'))) as ex:
        list(ex.map(lambda i: render_frame(film, i, os.path.join(out, 'f%04d.png' % i), size, ss, WORK), todo))
    print('rendered', len(todo), 'frames to', out)
    if animatic:
        import shutil
        last = None
        for i in range(a, b + 1):          # a frame not drawn holds the one before
            dst = os.path.join(out, 'f%04d.png' % i)
            if i in todo:
                last = dst
            else:
                shutil.copyfile(last, dst)


if __name__ == '__main__':
    main(sys.argv[1:])
