"""Film 3, the Polar dream's two endings (DREAMF.SMK: FunFrock lands on the peak first; DREAMT.SMK: Twinsen does). The game's
first chapter is a dream: Twinsen chases FunFrock up Polar Island to a ramp that leaps onto the rocky peak; the race fades to
white, one of these plays, and he is in his bed at home, Zoe shaking him awake. No words. Each opens on white (the race has
just faded to it) and ends on a picture that holds (the engine fades the last frame out itself).

    film3.py faces                                   (another branch's render/models3.py into the work folder's faces: DREAMFILM_FACES names
                                                      that folder to draw with it; without it the heads are render/models3.py beside this file)
    film3.py still F|T <frame> <out.png> [--size WxH] [--ss n]
    film3.py frames F|T <out folder> [--only a-b] [--step n] [--size WxH] [--ss n] [--jobs n]
    film3.py animatic F|T <out folder> [--step n]    (320x200, one sample, every n-th frame held; an .mp4 with the sound)
    film3.py mp4 F|T <frames folder> <out.mp4> [--only a-b]     (the frames with the film's sound, to look at)
    film3.py sheet F|T <frames folder> <out.png>     (a contact sheet: four frames a shot, named)
    film3.py table                                   (the storyboard)

The finished film: `make_film.py <frames> <out> DREAMF --film film3f --pack-sound --block-hold 16 --sheet --mp4` (film3t for
DREAMT: film3f.py / film3t.py and sound3f.py / sound3t.py give make_film one film each).

DREAMF, "a big man in a big car": his red car lands first; he stands before the crystal, raises a hand, and it lights; he
grows -- a giant over the island, still, the light behind him; his face comes down, slowly, to look at the digger, tiny on the
plateau; a finger as thick as the digger, held back by the thumb, flicks it off the edge; Twinsen falls into white; a giant
hand comes down on his shoulder -- and it is Zoe's, on his shoulder in his bed, shaking him.
DREAMT, "smiling, and steering": the digger lands first; the red car comes down short, its nose into the edge, and drops away
-- FunFrock left hanging from its bumper, caught on the lip; the crystal opens in light and Twinsen reaches out to it, the
light on his face; FunFrock, in cold fury, hauls himself up -- the bumper bends, he understands, and is gone; the light fills
the picture, and what is left of it is the candle by the bed: Twinsen asleep, smiling, steering.
FunFrock is played straight (the user's word on the first faces: too cartoony, not serious enough): he towers, he is still, he
moves slowly; the humour is Twinsen's, the tiny digger's and Zoe's hand's.

The storyboard is SHOTS (a film's shots: name, frames); frame(film, i) builds a frame's scene and what is drawn over it (`post`:
the white, the crystal's glow and rays, dust, the fall's streaks). The set is render/polar.py. The faces come from FACES
(models3.py): `tw_face` and `ff_face` give a face's settings at the film's time, `twinsen_head` / `funfrock_head` are the one
place each head is chosen.
"""
import contextlib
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
        ('crystal', 21),   # FunFrock before the crystal, still; he raises a hand: it lights; he begins to grow
        ('giant', 33),     # from far off and low: he rises over the island, the light behind him; his head comes down toward the peak
        ('look', 27),      # from beside the digger: his face comes down out of the sky to peer at it
        ('flick', 27),     # the plateau's edge from the side: a finger cocked against its thumb -- flick -- the digger sails off
        ('fall', 21),      # Twinsen and the digger falling past the peak's wall, into white
        ('hand', 42),      # white: a giant hand comes down on his shoulder -- the bed, Zoe's hand on his shoulder, shaking him
    ],
    'T': [
        ('leap', 27),      # from white: both cars in the air, the digger ahead
        ('land', 27),      # the digger lands and slides away to the crystal; the red car comes down short: its nose into the
                           # edge, and it drops away -- its bumper caught on the lip, FunFrock hanging from it
        ('crystal', 27),   # Twinsen before the crystal: it lights, opens like a flower, white inside; he reaches out
        ('wonder', 15),    # his face, lit by it
        ('edge', 48),      # the edge, close: FunFrock hangs from his bumper by both hands; cold fury, he hauls himself up; the
                           # bumper bends; he understands; gone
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
OPEN = (10 / FPS, 22 / FPS)              # crystal (T): it opens
GROW = (0.0, 22 / FPS)                   # giant: he grows, slowly
TURN = 20 / FPS                          # giant: his head comes down toward the peak, to the shot's end (a deep rumble)
FACE_DOWN = (3 / FPS, 15 / FPS)          # look: his face comes down, slowly (his eyes first), and stops; the corner of his
                                         # mouth lifts, and it is held to the shot's end
COCK, FLICK = 9 / FPS, 15 / FPS          # flick: the finger cocked, let go
TOUCH = 18 / FPS                         # hand: the giant hand lands on his shoulder; the bed from the frame after
SHAKES = (23 / FPS, 29 / FPS, 35 / FPS)  # hand: Zoe shakes him
PULLS = (4 / FPS, 22 / FPS)              # edge: he hauls himself up by the bumper, slowly
SLIPS = (24 / FPS, 38 / FPS)             # edge: the bumper bends; it breaks, and he is gone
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
        # (render/models3.py, beside this file; DREAMFILM_FACES=<folder> names another, as `film3.py faces` fetches one)
        if os.environ.get('DREAMFILM_FACES'):
            sys.path.insert(0, os.environ['DREAMFILM_FACES'])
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


_FACE_KEYS = ('smile', 'mouth_open', 'mouth_wide', 'cheeks', 'lids', 'lids_low', 'brow_in', 'brow_up', 'brow_asym', 'lid_tilt', 'eye_big', 'pupil',
              'sneer', 'jaw', 'shoulders', 'teeth', 'tuft_droop', 'gaze')


def ffx(name):
    """One of FACES' faces for FunFrock (FF_EXPR: stare, satisfied, contempt, anger, dread), every setting of the face named so
    that two of them mix without a jump; the head's own turns are the shot's."""
    f3 = faces()
    if not f3:
        return {}
    d = {k: f3.FF_POSE[k] for k in _FACE_KEYS if k in f3.FF_POSE}
    d.update({k: v for k, v in f3.FF_EXPR[name].items() if k in d})
    return d


def ff_face(film, t):
    """FunFrock's face at the film's time: FACES' settings (FF_POSE's names). He is played straight: the stare he has, cold
    satisfaction at one corner of his mouth, contempt down his nose; in DREAMT anger, and dread when he understands."""
    if film == 'F':
        c0 = mark('F', 'crystal', LIGHT_UP + 0.3)
        if t < mark('F', 'giant'):
            return _mix(ffx('stare'), ffx('satisfied'), (t - c0) / 0.4)
        lk = mark('F', 'look', FACE_DOWN[1] + 0.1)
        if t < lk:
            return _mix(ffx('satisfied'), ffx('contempt'), (t - mark('F', 'giant')) / 0.6)
        return _mix(ffx('contempt'), ffx('satisfied'), (t - lk) / 0.35)                 # over the digger: one corner of his mouth
    u = t - mark('T', 'edge')
    if u < 0:
        return ffx('stare')
    fury = dict(ffx('anger'), lids=0.35, lids_low=0.2, brow_up=-1.0, eye_big=0.95, pupil=0.5, gaze=(0.0, 0.5))      # (seen from above: lids any lower shut his eyes)
    return _mix(fury, ffx('dread'), (u - SLIPS[0] - 0.3) / 0.3)                # the bumper has bent: he understands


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
        f = _expr('TW_EXPR', 'wonder')
        u = t - mark('T', 'wonder')
        if 0 <= u < 1.0:                     # (close: the wonder comes over his face, the eyes first, the smile after)
            f = _mix(dict(f, eye_big=1.0, lids=0.12, mouth_open=0.08, smile=0.2, cheeks=0.1), f, u / 0.5)
            f['smile'] = lerp(0.2, 0.8, ease((u - 0.2) / 0.5))
        return f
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


def base_scene(size, ss, t, lamps=True, dark=False):
    s = P.DayScene(size[0], size[1], ss) if lamps else Scene(size[0], size[1], ss)
    P.dream_materials(s)
    if dark:        # (his robe darker under the dark sky, named before FACES' materials: faces.py's ff2_giant)
        s.mat('ff_robe', srgb(108, 100, 122), 0.1, 10); s.mat('ff_robe_dark', srgb(52, 46, 62), 0.1, 10)
    s.mat('ff_steel', srgb(46, 50, 58), 0.5, 50, refl=0.1)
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


SUN_BEHIND = unit(vec(0.82, 0.42, -0.4))    # the giant's light: low, from behind him and to one side


def gloom(s, g):
    """The day dies as he grows (g 0..1): the sky dark and violet-grey, the sun a dim low light from behind him, the sea black
    -- the crystal's green the only colour left, his face lit by its own lamp (face_light)."""
    g = min(1.0, max(0.0, g))
    if g <= 0:
        return
    s.zenith = lerp(s.zenith, vec(0.014, 0.016, 0.042), g); s.horizon = lerp(s.horizon, vec(0.07, 0.05, 0.085), g)
    s.fog_col = lerp(s.fog_col, vec(0.035, 0.026, 0.045), g)
    s.sun_col = lerp(s.sun_col, vec(0.42, 0.3, 0.36), g)
    s.sun_dir = unit(lerp(SUN, SUN_BEHIND, g))
    s.sea_deep = lerp(s.sea_deep, s.sea_deep * 0.1, g); s.sea_scatter = lerp(s.sea_scatter, s.sea_scatter * 0.1, g)


def face_light(s, head, sc, tilt, k=1.0, yaw=0.0, side=-1, aside=0.5):
    """His face's own light in the gloom (faces.py's ff2_giant, at his size): one soft lamp above, in front and to one side of
    the head, a dim warm one behind for the edge of him. head: its middle; sc: his scale; tilt: how far the face is tipped
    down (degrees); yaw: the way he faces (0: +z); aside: how far to his side the lamp is (more: the other side of his face,
    the jaw and the crease from his nose, in shadow)."""
    if k <= 0.01:
        return
    a = math.radians(tilt)
    R = Ry(yaw)[:3, :3]
    fw = R @ vec(0, -math.sin(a), math.cos(a)); up = R @ vec(0, math.cos(a), math.sin(a)); rt = R @ vec(1, 0, 0)
    s.lamp(head + (fw * (0.75 - 0.35 * (aside - 0.5)) + up * 0.45 + rt * side * aside) * sc, (8.2 * k, 7.8 * k, 7.3 * k), radius=0.15 * sc, rng=0.5 * sc)
    s.lamp(head + (-rt * side * 1.4 + up * 1.1 - fw * 1.4) * sc, (1.5 * k, 1.05 * k, 1.05 * k), radius=0.06 * sc, rng=2.0 * sc)


@contextlib.contextmanager
def sized(s, m, size):
    """A figure drawn at another size: the frame m scaled by size, and the solids' blend radii with it (scenelib writes them
    as they are given: without this a giant is made of separate balls, and a small man is a blob)."""
    old = s.kmul
    s.kmul = old * size
    with s.push(m @ Sc(size)):
        yield
    s.kmul = old


def car(s, which, m, round_wheels=False):
    """A car (polar.car); the red one with FunFrock in it is the empty body and FACES' FunFrock at its wheel, so that he is the
    same man far off as close."""
    f3 = faces()
    if which != 'ff' or not f3:
        return P.car(s, which, m, round_wheels)
    P.car(s, 'ff_empty', m, round_wheels)
    p = ffx('stare')
    ff_hands(p, ((-0.17, -0.22, 0.4), (0.2, 0.4, 1), (1, 0, 0), 0.8, 0.7, 0.2), ((0.17, -0.22, 0.4), (-0.2, 0.4, 1), (-1, 0, 0), 0.8, 0.7, 0.2))
    with sized(s, m @ T(0, 0.74, -0.14), 0.6):
        f3.funfrock(s, p)


def set_peak(s, glow=0.0, open_=0.0, far=True, pillars=True, flicker=0.0, near=2.0, lamp=1.0, spec=0.35):
    """The island, the peak, its pillars and the crystal. near: how far off the nearest of the peak that matters is in this
    shot (metres): its texture's fineness is chosen by it once the camera is known (frame, polar.peak_fineness)."""
    s.peak = (far, near, spec)
    if pillars:
        P.pillars(s)
    P.crystal(s, os.path.join(WORK, 'crystal_%d_%d_%d_%d.tri' % (os.getpid(), int(glow * 1000), int(open_ * 1000), int(flicker * 1000))), glow, open_, flicker, lamp)
    if glow > 0.02:
        c = vec(P.CRYSTAL_AT[0], P.CRYSTAL_AT[1] + P.CRYSTAL_H * 0.5, P.CRYSTAL_AT[2])
        s.post['glows'].append((c, 0.16 - 0.08 * open_, (0.75, 1.0, 0.82) if open_ < 0.4 else (1.0, 1.0, 0.92), (0.5 - 0.3 * open_) * min(1.5, glow) * (1 + flicker)))


def twinsen_standing(s, m, pose, film, t):
    """Twinsen whole (models.twinsen's body in the dream's clothes), his feet at m's origin; the head by twinsen_head."""
    p = dict(pose); p.update(tw_face(film, t)); p.update({k: v for k, v in pose.items() if k.startswith('head_') or k.startswith('tail_')})
    with s.push(m @ T(0, M.HIP_H, 0)):
        out = M.twinsen(s, p, sitting=False, head=twinsen_head)
        P.dress_dream(s)
        flecks(s, s.M.copy())
    return out


def hs(pos, fw, palm, curl=0.4, spread=0.3):
    return dict(pos=vec(*pos), fw=unit(fw), palm=unit(palm), curl=curl, spread=spread)


def put_hand(pose, key, h):
    pose[key] = h['pos']; pose[key + '_fw'] = h['fw']; pose[key + '_palm'] = h['palm']; pose[key + '_curl'] = h['curl']; pose[key + '_spread'] = h['spread']


def ff_whole(s, pose, face, chest=None):
    """FunFrock whole at the current frame (the ground between his feet, facing +z): FACES' body and head (pose: FF_POSE's
    names, over the face's), or polar's stand-in while there is none. Returns the head's place."""
    f3 = faces()
    p = dict(face); p.update(pose)
    if f3 and hasattr(f3, 'funfrock_body'):
        return np.asarray(f3.funfrock_body(s, p, chest), float)
    q = {k: v for k, v in p.items() if k in P.FFS_POSE and not k.startswith('hand')}
    return np.asarray(P.funfrock(s, q, funfrock_head(), face)['head'], float)


def ff_hands(pose, l=None, r=None):
    """His hands into a pose: each (place in the chest's frame, fingers' way, palm's way, curls, thumb, spread)."""
    for key, h in (('hand_l', l), ('hand_r', r)):
        if h:
            pose[key] = vec(*h[0]); pose[key + '_fw'] = vec(*h[1]); pose[key + '_palm'] = vec(*h[2])
            pose[key + '_curls'] = h[3]; pose[key + '_thumb'] = h[4]; pose[key + '_spread'] = h[5]
    return pose


def flecks(s, m, n=420, r=0.012):
    """The light flecks of his jumper on models.twinsen's body (FACES' bust has them): dots of paint scattered through his
    top, the ones that meet its surface showing. m: the frame models.twinsen was drawn in."""
    if 'jumper_fleck' not in s.mat_ids:
        return
    rng = np.random.RandomState(11)
    sc = float(np.linalg.svd(m[:3, :3], compute_uv=False).max())
    for g, lo, hi, cnt in (('tw_body', (-0.19, -0.06, -0.13), (0.19, 0.42, 0.15), n), ('tw_arms', (-0.5, -0.2, -0.2), (0.5, 0.75, 0.5), n)):
        if g not in s.groups:
            continue
        for _ in range(cnt):
            q = (m @ np.append(rng.uniform(lo, hi), 1.0))[:3]
            s.groups[g].append((SPHERE, s.mat_ids['jumper_fleck'], PAINT, 0.002 * sc, [r * sc] + [0.0] * 7, T(*q)))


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
    car(s, first, car_m(q1, 180, pt1 * 0.6, 4 * math.sin(u * 5)))
    car(s, second, car_m(q2 + vec(0.9 if film == 'F' else -0.9, 0, 0), 180 + (6 if film == 'T' else -4), pt2 * 0.6 - (10 * ease((u - 0.9) / 0.6) if film == 'T' else 0), 5 * math.sin(u * 4 + 1)))
    set_peak(s, near=12.0)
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
    car(s, first, car_m(q, yaw, pt, rl), round_wheels=True)
    t0 = t - u
    dust(s, ARC_B, t0 + TOUCH1, t, 6, 0.55, 1)
    dust(s, ARC_B + (STOP - ARC_B) * 0.5, t0 + TOUCH1 + 0.36, t, 6, 0.6, 2)
    if film == 'F':
        a2 = ARC_B + vec(-0.8, 0, 0.4)
        q2, yaw2, pt2, rl2, _ = land_path(u, TOUCH2, a2, STOP2, -34.0)
        P.car(s, second, car_m(q2, yaw2, pt2, rl2))
        dust(s, a2, t0 + TOUCH2, t, 6, 0.55, 3)
    else:
        # the red car comes down short: its nose into the plateau's lip; it drops away, its bumper left caught on the lip and
        # FunFrock, thrown out over its nose, hanging from the bumper by both hands
        w = u - TOUCH2
        lip = LIP
        if -0.1 < w < 0.34:      # (the crash's burst of dust over the car's nose: he goes from his seat to the bumper inside it)
            for j, d in enumerate((vec(0, 0.1, 0.5), vec(0.35, 0.35, 0.7), vec(-0.3, -0.25, 0.75), vec(0.1, -0.5, 0.9), vec(-0.1, 0.5, 0.3))):
                a_ = max(0.0, w)
                s.post['puffs'].append((lip + d * (1 + 1.6 * a_), 0.75 + 1.6 * a_ + 0.1 * j, (0.62, 0.8, 0.74), 0.97 * min(1.0, (w + 0.1) / 0.09) * (1 - a_ / 0.34) ** 0.7))
        if w <= 1.5 / FPS:
            q2, pt2 = arc(1 + min(0.0, w) * 0.42)
            q2 = q2 + vec(LIP[0] - RUN_X, -0.5 * (1 + min(0.0, w) * 0.42) ** 6, EDGE_Z - ARC_B[2] + 0.8)
            car(s, second, car_m(q2, 180, pt2 * 0.6 + 60 * max(0.0, w)))
        else:
            q2, pt2 = arc(1.0)
            q2 = q2 + vec(LIP[0] - RUN_X + 0.25 * w, -0.5 - 1.5 * w - 12.0 * w * w, EDGE_Z - ARC_B[2] + 0.8 + 2.4 * w)
            P.car(s, 'ff_empty', car_m(q2, 180 + 30 * w, pt2 * 0.6 + 190 * w, 40 * w))
            sw = 40 * math.exp(-w * 1.8) * math.cos(w * 4.0) ** 2
            hanging(s, BAR0 + vec(0, 0.03 * math.exp(-w * 8) * math.sin(w * 40), 0), sw, ff_face('T', t), u)
            dust(s, lip, t0 + TOUCH2, t, 6, 0.42, 4)
            # (one of its wheels, knocked off, sails up over the lip and drops back out of sight)
            wy = 0.4 + 5.6 * w - 0.5 * 12.0 * w * w
            if wy > -0.6:
                with s.push(T(lip[0] + 0.75 + 0.5 * w, LOW + wy, lip[2] - 0.2 - 0.9 * w) @ Ry(25) @ Rx(560 * w) @ Rz(90)):
                    s.torus('loose_wheel', 'tyre_grey', (0, 0, 0), 0.145, 0.075)
                    s.cyl('loose_wheel', 'hub_red', (0, -0.05, 0), (0, 0.05, 0), 0.11, rnd=0.01)
                    s.sphere('loose_wheel', 'hub_gold', (0, 0.06, 0), 0.05)
    set_peak(s, near=2.0 if film == 'F' else 6.0)
    shake = 0.05 * math.exp(-(u - TOUCH1) * 7) * math.sin(u * 60) + (0.04 * math.exp(-(u - TOUCH2) * 7) * math.sin(u * 60) if u > TOUCH2 else 0)
    if film == 'F':
        s.look((-4.9, LOW + 0.5 + shake, -2.3), (-3.6, LOW + 0.95 + shake, 4.0), 50)
    else:       # from the air off the peak's corner: the wall and its lip, the digger down on the plateau, the red car's nose into the lip
        cam = [float(v) for v in os.environ.get('DREAM_TLAND', '-7.5 0.8 13.5 -2.8 -0.3 8.6 44').split()]
        s.look((cam[0], LOW + cam[1] + shake, cam[2]), (cam[3], LOW + cam[4] + shake, cam[5]), cam[6])


BAR0 = LIP + vec(0, 0.05, 0.44)            # the bumper's bar, caught on the lip by its stays: out over the drop


def hanging(s, bar, swing, face, u, tilt=0.0, bend=0.0, torn=False, pose=None, pull=0.0):
    """FunFrock hanging by both hands from his car's bumper, his face to the peak's wall (FACES' hanging pose): the chrome
    bar at `bar`, its two stays hooked over the plateau's lip (bend: sagging, 0..1; torn: broken off, the bar his alone).
    swing: his feet swung out from the wall (degrees); pull: how far he has hauled himself up. Returns his head's place."""
    f3 = faces()
    bar = np.asarray(bar, float)
    tl = math.tan(math.radians(tilt))
    s.capsule('ffbump', 'ff_steel', bar + vec(-0.42, -0.42 * tl, 0), bar + vec(0.42, 0.42 * tl, 0), 0.021)
    for sx in (-0.3, 0.3):
        a = vec(LIP[0] + sx, LOW + 0.035, EDGE_Z - 0.24); b = vec(LIP[0] + sx, LOW + 0.04 - 0.03 * bend, EDGE_Z + 0.04)
        e = bar + vec(sx, sx * tl, 0)
        s.capsule('ffstay', 'ff_steel', a, b, 0.013, k=0.01)
        if torn:        # (a stub left on the lip, bent down; the other half gone with the bar)
            s.capsule('ffstay', 'ff_steel', b, b + vec(0.02 * sx, -0.16, 0.1), 0.013, k=0.01)
            s.capsule('ffstay', 'ff_steel', e, e + vec(0, 0.14, -0.12), 0.013, k=0.01)
        else:
            s.capsule('ffstay', 'ff_steel', b, e, 0.013, k=0.01)
    if not f3 or not hasattr(f3, 'funfrock_body'):
        return bar - vec(0, 0.45, -0.24)
    p = dict(face)
    p.update(shoulders=1.0, tip=4 * math.sin(u * 2.1), lean=-4, skirt=(0.1 * math.sin(u * 3.1), -0.12 + 0.05 * math.sin(u * 4.3)),
             foot_l=(0.0, 0.03 * math.sin(u * 2.3), 0.04), foot_r=(0.04, -0.03 * math.sin(u * 2.3), 0.02))
    # (the bar is before his chest, a little over his shoulders: his arms out to it, his hands over it from above -- so that
    # from over the lip his whole face is clear of it; hauling himself up brings his chest to the bar)
    hy, hz = 0.5 - 0.5 * pull, 0.42 - 0.5 * pull
    ff_hands(p, ((-0.24, hy + 0.03, hz), (0.03, 0.1, 1), (0, -1, 0.15), 0.8, 0.7, 0.3), ((0.24, hy + 0.03, hz), (-0.03, 0.1, 1), (0, -1, 0.15), 0.8, 0.7, 0.3))
    if pose:
        p.update(pose)
    with s.push(T(*bar) @ Ry(180) @ Rz(tilt * 0.6) @ Rx(swing) @ T(0, -(f3.FF_CHEST + hy), -hz)):
        return np.asarray(f3.funfrock_body(s, p), float)


def shot_crystal_f(s, u, k, n, t):
    # from three quarters behind him: his profile, the jaw, and his raised hand against the crystal's light; as he begins to
    # grow the day dies
    g = keys(u, [(LIGHT_UP - 0.1, 0.0), (LIGHT_UP + 0.25, 1.25), (LIGHT_UP + 0.5, 0.95), (1.4, 1.1)])
    fl = 0.08 * math.sin(u * 31) * (g > 0.1)
    grow = keys(u, [(14 / FPS, 1.0), (n / FPS, 2.4)])
    dark = ease((k - 12) / 8.0)
    up = ease((u - 0.02) / 0.42)          # (he stands still before it; one hand comes up, slowly, open: and it lights)
    pose = dict(lean=-3 * up, head_pitch=-12 * up, head_yaw=-8)
    ff_hands(pose, l=(lerp(vec(-0.43, -0.42, 0.05), vec(-0.3, 0.3, 0.42), up), lerp(vec(-0.1, -1, 0.1), vec(0, 0.55, 1), up), lerp(vec(1, 0, 0.2), vec(0, -0.7, 0.6), up), 0.12, 0.2, 0.7))
    with sized(s, T(*FF_STAND) @ Ry(90), grow):
        head = ff_whole(s, pose, ff_face('F', t))
    P.car(s, 'ff_empty', car_m(STOP, 206), round_wheels=True)
    P.car(s, 'digger', car_m(STOP2, 152))
    set_peak(s, g, 0.0, flicker=fl)
    if g > 0.05:
        s.post['rays'] = (vec(P.CRYSTAL_AT[0], HIGH + 2.6, P.CRYSTAL_AT[2]), 0.5 * min(1.0, g), u * 0.7, (0.7, 1.0, 0.8))
    gloom(s, dark)
    face_light(s, head, grow, 10, k=0.35 * dark, yaw=90, side=1)
    cam = [float(v) for v in os.environ.get('DREAM_FCRY', '-2.9 0.3 4.3 -0.8 2.3 1.4 56').split()]
    s.look((cam[0] - 0.25 * (grow - 1), LOW + cam[1], cam[2] + 0.9 * (grow - 1)), (cam[3], LOW + cam[4] + 1.15 * (grow - 1), cam[5]), cam[6])


def shot_giant(s, u, k, n, t):
    # from low and near: he rises against the dark sky, the island at his chest; still; then his head comes down toward the
    # peak, slowly, and for a moment the light is on one lens of his glasses
    g = lerp(0.42, 1.0, ease((u - GROW[0]) / (GROW[1] - GROW[0])))     # (the shot opens with him already over the peak's top)
    sc = 2.4 * (GIANT / 2.4) ** (g ** 0.55)        # (fast at first: he is over the peak's top within half a second)
    at = lerp(FF_STAND + vec(0, 0, 0), GIANT_AT, ease(g * 1.6))
    on = ease((u - TURN) / 0.8)
    pose = dict(lean=6 * on, head_pitch=6 + 20 * on, head_yaw=-4 * on, glare=1 if 0.3 < u - TURN < 0.5 else 0)
    with sized(s, T(*at) @ Ry(90 * (1 - ease(g * 2.5))), sc):
        head = ff_whole(s, pose, ff_face('F', t))
    P.car(s, 'ff_empty', car_m(STOP, 206)); P.car(s, 'digger', car_m(STOP2, 152))
    set_peak(s, 1.0, 0.0, flicker=0.1 * math.sin(u * 29), near=70.0)
    gloom(s, 1.0)
    face_light(s, head, sc, 10 + 20 * on, yaw=90 * (1 - ease(g * 2.5)))
    cr = vec(P.CRYSTAL_AT[0], HIGH + 3.0, P.CRYSTAL_AT[2])          # (the crystal's green on the side of his face that is to it)
    s.lamp(head + unit(cr - head) * 0.9 * sc + vec(0.5, 0, 0) * sc, (0.9, 3.4, 2.0), radius=0.1 * sc, rng=0.55 * sc)
    cam = [float(v) for v in os.environ.get('DREAM_GIANT', '-40 14 64 -1.5 34 -8 50').split()]
    s.look((cam[0] - 2 * u, cam[1], cam[2] + 2 * u), (cam[3], lerp(24.0, cam[4], g), cam[5]), cam[6])


LOOK_EYE = vec(-3.3, LOW + 0.35, 7.7)      # the look's camera: low on the plateau behind the digger


def look_dir(bearing, elev):
    """A way from the look's camera: bearing degrees right of north, elev up."""
    b, e = math.radians(bearing), math.radians(elev)
    return vec(math.sin(b) * math.cos(e), math.sin(e), -math.cos(b) * math.cos(e))


def shot_look(s, u, k, n, t):
    # the film's moment: his eyes go down to the digger, then his face comes down out of the dark sky, slowly, and stops over
    # it -- the whole face in the upper half of the picture, the digger small under it; the light crosses one lens; one
    # corner of his mouth lifts, and it is held
    d = ease((u - FACE_DOWN[0]) / (FACE_DOWN[1] - FACE_DOWN[0]))
    lk = [float(v) for v in os.environ.get('DREAM_LOOK', '5 33 40 56 -24 -5 17').split()]
    eyes = ease(u / 0.3)
    w = u - FACE_DOWN[1]
    pose = dict(lean=lerp(6, lk[3], d), head_pitch=lerp(26, lk[4], d), head_yaw=lerp(-4, 8, d), head_roll=lerp(0, -8, d),
                gaze=(0.12 * d, -0.85 * eyes + 0.4 * d), glare=1 if -0.02 < w < 0.2 else 0)
    face = ff_face('F', t)
    # (where the head is to be: found by drawing him once aside, then moving his feet)
    tmp = base_scene((8, 8), 1, t)
    with sized(tmp, np.eye(4), GIANT):
        h0 = ff_whole(tmp, pose, face)
    up = GIANT_AT + vec(0, 1.27 * GIANT, 2.0)
    head = lerp(up, LOOK_EYE + look_dir(lk[0], lk[1]) * lk[2], d)
    with sized(s, T(*(head - h0)), GIANT):
        ff_whole(s, pose, face)
    digger_with_twinsen(s, car_m(STOP2, 152), 'F', t, up=1.0, shake=d)
    P.car(s, 'ff_empty', car_m(STOP, 206))
    set_peak(s, 1.0, 0.0, pillars=False)       # (no pillars here: two of them stood across his chin)
    gloom(s, 1.0)
    face_light(s, head, GIANT, lerp(30, 34, d), aside=1.15)
    s.lamp(STOP2 + vec(1.2, 2.4, 2.6), (3.2, 3.0, 2.8), radius=0.3, rng=3.0)          # (the digger and Twinsen, to be seen)
    eye = LOOK_EYE
    s.look(eye, lerp(eye + unit(head + vec(0, 0.1 * GIANT, 0) - eye) * 8.0, eye + look_dir(lk[5], lk[6]) * 8.0, d ** 3), 62)


def digger_with_twinsen(s, m, film, t, up=0.0, shake=0.0):
    """The digger with Twinsen leaning out of its cab's side to look (the game's has him behind its glass): his head and
    shoulders at the door, turned up by `up`."""
    P.car(s, 'digger_empty', m)
    f3 = faces()
    face = tw_face(film, t)
    face.update(head_pitch=-38 * up, head_yaw=30, head_roll=6 * math.sin(t * 23) * shake * 0.3)
    with sized(s, m @ T(-0.5, 0.78, 0.0) @ Ry(-70) @ Rz(14), 0.8):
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


FLICK_HAND = 16.0      # the hand's size in the flick (smaller than the giant's own: a finger as thick as the digger, and the whole hand in the picture)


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
    f3 = faces()
    if f3 and hasattr(f3, 'arm3'):
        # FACES' hand: its side to us, the index finger lowest, curled into the palm and held there by the thumb's tip; the
        # others fanned up out of the way. Held (it trembles, the hand draws back a little); let go: the finger whips straight
        fp = [float(v) for v in os.environ.get('DREAM_FLICK', '0.0 1.5 -2.7 0.0 0.04 1.0').split()]
        base = STOP2 + vec(fp[0], fp[1], fp[2])
        palm = base + vec(0, 4 * (1 - arrive), -6 * (1 - arrive)) + vec(0, tremble, -0.3 * cock + 0.5 * done)
        idx = lerp(lerp(0.9, 1.0, cock), 0.0, done)
        curls = (idx, 0.72, 0.78, 0.84)          # (the others shut: a fist with one finger to let fly)
        with sized(s, T(*palm), FLICK_HAND):
            f3.arm3(s, 'gi_arm', 'gi_hand', 1, vec(-1.5, 6.5, -7.5) / FLICK_HAND * 1.05, vec(0, 0, 0), vec(fp[3], fp[4], fp[5]), vec(1, 0.1, 0), 0.27, 0.27,
                    (0.125, 0.105, 0.075), 'ff_robe', 'ff_skin', curls=curls, spread=1.0, thumb=lerp(1.0, 0.25, done), hand_size=f3.FF_HAND,
                    cuff='bell', cuff_mat='ff_robe_dark', pole=(0.3, 1.0, -0.3))
    else:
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
    set_peak(s, 0.7, 0.0, spec=0.06)        # (matt here: the hand's lamp stands by the camera, and its sheen lay over the wall behind the digger as a pale sheet)
    gloom(s, 1.0)
    s.lamp(STOP2 + vec(4.5, 5.0, 0.5), (9.0, 8.6, 8.0), radius=0.6, rng=6.0)          # (the hand's own light, from our side)
    s.lamp(STOP2 + vec(1.6, 2.4, 1.6), (2.6, 2.5, 2.3), radius=0.3, rng=3.0)          # (and the digger's)
    sh = 0.08 * math.exp(-max(0.0, u - FLICK) * 6) * math.sin(u * 50) * (u > FLICK)
    s.look((0.9, HIGH + 0.75 + sh, 5.3), (-4.4, LOW + 1.25, 4.0), 52)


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
    gloom(s, 1.0)
    s.lamp(c + vec(0.9, 2.3, 1.3), (5.0, 4.8, 4.5), radius=0.2, rng=2.6)              # (he falls through the dark in a light of his own)
    w = ease((u - 0.45) / 0.8)
    s.post['white'] = w
    s.post['streaks'] = 0.5 + 0.5 * w
    s.look(c + vec(0.3, 2.05 - 0.2 * u, 1.15), c + vec(0.12, -0.4, -0.05), 50)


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
    # (the lamp's size takes in the whole flame and the wick: a shadow's ray stops at its edge, and a flame that reached past it,
    # at the tall end of its flicker, put rings of shadow over the whole room. And the candle's top under it: at 0.075 the
    # rays from the table's top ended beside the wax, and drew faint rings round the candlestick, seen at 1080 lines)
    s.lamp((fl[0], fl[1] + 0.01, fl[2]), (2.3 * warm * fk, 1.25 * warm * fk, 0.5 * warm * fk), radius=0.16, rng=0.75, shadow=True)
    s.post['glows'].append((np.asarray(fl), 0.055, (1.0, 0.75, 0.4), 0.55 * warm))
    return fl


def shot_hand(s, u, k, n, t, size, ss):
    if u < TOUCH + 0.5 / FPS:
        # the white: he falls on his back, small; the hand, as big as he is, comes down on his shoulder
        s.sea = 0; s.cloud_cover = 0.0
        s.zenith = s.horizon = vec(6.0, 6.0, 6.0); s.fog_col = vec(1, 1, 1); s.fog_density = 0.0
        s.sun_dir = unit(vec(0.3, 0.8, 0.5)); s.sun_col = vec(1.7, 1.7, 1.7); s.exposure = 0.8
        # (the bed's own frame and, at the touch, its camera: the hand is Zoe's already, where it will lie on his shoulder in
        # the bed -- it is he who is small, a sixth of himself, falling on his back under it)
        down = ease(u / TOUCH) ** 1.6
        palm1 = SHOULDER + vec(0.035, 0.085, 0.0)
        palm = palm1 + vec(0.26, 0.52, 0.1) * (1 - down)
        P.zoe_arm(s, palm, (-1, -0.3, -0.1), (0.1, -1, 0.1), from_=palm + vec(0.6, 0.26, 0.2), curl=lerp(0.2, 0.42, down), spread=0.2)
        small = 0.17
        m0 = Rx(-80 + 5 * math.sin(u * 6)) @ Rz(5 * math.sin(u * 5)) @ Sc(small) @ T(0, -0.75, 0)
        sh = (m0 @ np.array([0.2, 0.92, 0.1, 1.0]))[:3]
        c = palm1 - vec(0, 0.022, 0) - sh + vec(0.01 * math.sin(u * 7), -0.07 * (1 - down), 0.0)
        s.kmul = small
        twinsen_standing(s, T(*c) @ m0, flail(u + 2.0), 'F', t)
        s.kmul = 1.0
        s.post['white'] = max(0.0, 1 - u / 0.2) * 0.9 + (0.75 if k == round(TOUCH * FPS) else 0.0)
        s.post['bloom'] = 0.2
        mid = c + vec(0, 0, 0.02)
        near = 1 - ease(u / (TOUCH - 2 / FPS))            # from close on him, back to the bed's view
        s.look(lerp(BED_EYE, mid + (BED_EYE - mid) * 0.5, near), lerp(BED_AT, mid, near), 46)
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
    twinsen_standing(s, T(*FF_STAND) @ Ry(78), reach_pose(u, 13 / FPS, 24 / FPS), 'T', t)
    P.car(s, 'digger_empty', car_m(STOP, 206))
    set_peak(s, g, o, flicker=0.06 * math.sin(u * 31) * (g > 0.1))
    if g > 0.05:
        s.post['rays'] = (vec(P.CRYSTAL_AT[0], HIGH + 2.2, P.CRYSTAL_AT[2]), 0.35 * min(1.0, g) + 0.1 * o, u * 0.7, (0.7, 1.0, 0.8) if o < 0.3 else (1.0, 1.0, 0.9))
    s.post['bloom'] = 0.3
    s.look(FF_STAND + vec(-2.7 + 0.12 * u, 1.0, 1.7 - 0.1 * u), (-0.9, LOW + 2.0 + 0.1 * u, 1.4), 58)


def shot_wonder(s, u, k, n, t):
    """Close on his face, the crystal's light on it (FACES' bust, as its still tw_reach): the eyes widen, then the smile; his
    hand comes up into the picture toward the light."""
    f3 = faces()
    set_peak(s, 1.5, 1.0, flicker=0.05 * math.sin(u * 31), lamp=0.15)
    m = T(FF_STAND[0], LOW + 0.9, FF_STAND[2]) @ Ry(78)
    up = ease((u - 0.1) / 0.6)
    pose = tw_face('T', t)
    pose.update(gaze=(0.25, 0.25), head_yaw=-10, head_pitch=lerp(-4, -12, up), head_roll=5, tail_sway=-6 + 4 * math.sin(u * 6), tail_turn=-40)
    arms = dict(l=(lerp(vec(-0.26, -0.22, 0.2), vec(-0.25, 0.1, 0.42), up), vec(-0.4, lerp(-0.4, 0.1, up), 1.0), vec(0.0, -1, 0.5), 0.08, 0.9))
    with s.push(m @ Ry(6) @ Rx(-6)):
        if f3:
            f3.twinsen_bust(s, pose, 'jumper', arms)
        else:
            with s.push(T(0, -0.36, 0)):
                M.twinsen(s, pose, sitting=True, head=twinsen_head); P.dress_dream(s)
    fl = 1 + 0.07 * math.sin(u * 31)
    lit = 0.55 + 0.45 * ease(u / 0.5)
    s.lamp((m @ np.array([-0.36, 0.34, 0.62, 1.0]))[:3], (3.3 * fl * lit, 4.4 * fl * lit, 3.5 * fl * lit), radius=0.06, rng=0.45)
    s.exposure = getattr(s, 'exposure', 1.0) * 0.8
    eye = (m @ np.array([0.12 - 0.02 * u, 0.24, 1.0 - 0.06 * u, 1.0]))[:3]
    s.look(eye, (m @ np.array([-0.06, 0.29, 0.05, 1.0]))[:3], 36)
    s.post['bloom'] = 0.25


def shot_edge(s, u, k, n, t):
    """Close, from the plateau over its lip: FunFrock hanging from his bumper by both hands, the drop and the sea behind him.
    Cold fury: his eyes on us, he hauls himself up, slowly; a creak, the bumper bends -- his eyes go to it, and back to us:
    he has understood; it breaks, and he is gone."""
    b1, b2 = SLIPS
    bend = (1 - math.exp(-max(0.0, u - b1) * 16)) * (u >= b1)
    jolt = math.exp(-max(0.0, u - b1) * 6) * math.sin((u - b1) * 26) * (u >= b1)
    w = max(0.0, u - b2)
    gone = w > 0
    bar = BAR0 + vec(0, -0.14 * bend - 0.025 * jolt - (0.3 * w + 15.0 * w * w), 0.04 * bend + 0.9 * w)
    pull = 0.2 * ease((u - PULLS[0]) / (PULLS[1] - PULLS[0])) * (1 - 0.7 * bend)
    # his eyes: on us; to the bent stay as it goes (his right); back on us as he understands
    side = ease((u - b1 - 0.05) / 0.12) * (1 - ease((u - b1 - 0.45) / 0.15))
    pose = dict(head_pitch=-50 + 6 * side + 3 * jolt, head_yaw=14 * side, head_roll=2 * jolt, gaze=(0.7 * side, lerp(0.3, 0.6, ease((u - b1 - 0.3) / 0.3)) - 0.2 * side), tuft_sway=8 * jolt)
    if gone:            # (his hands still on the bar, the robe flying up past him)
        pose.update(skirt=(0.0, -0.3))
    hanging(s, bar, 2 * math.sin(u * 1.6) + 6 * jolt + 22 * min(1.0, w * 3), ff_face('T', t), u, tilt=8 * bend + 3 * jolt, bend=bend, torn=gone, pose=pose, pull=pull)
    set_peak(s, 0.35, 1.0)                 # (the crystal is behind us: its lamp low, or his face would be lit flat)
    s.sun_dir = unit(vec(-0.85, 0.36, 0.25))   # the light from one side, low: half his face in shadow
    for a in SLIPS:
        dust(s, LIP + vec(0, 0.02, -0.1), t - u + a, t, 4, 0.1, int(a * 100))
    push = ease(u / 2.4)
    sh = 0.02 * jolt + 0.03 * math.exp(-w * 7) * math.sin(w * 50) * gone
    cam = [float(v) for v in os.environ.get('DREAM_EDGE', '0.1 1.12 0.1 0.0 -0.38 0.98 46').split()]
    s.look((LIP[0] + cam[0], LOW + cam[1] - 0.1 * push + sh, EDGE_Z + cam[2] + 0.05 * push), (LIP[0] + cam[3], LOW + cam[4] - 0.14 * bend * 0.5 - min(0.35, 0.8 * w), EDGE_Z + cam[5]), cam[6])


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
    s.look(hand - d * (0.62 - 0.1 * u) + vec(0, -0.08, 0) + unit(away) * 0.5, hand + d * 1.5 + vec(0, 0.1, 0), 46)       # (16:9: further aside and a little longer, or his eye stands in the picture's left edge)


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
    s = base_scene(size, ss, t, lamps=not bed, dark=film == 'F' and name in ('crystal', 'giant', 'look', 'flick'))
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
    elif name == 'wonder':
        shot_wonder(s, u, k, n, t)
    elif name == 'edge':
        shot_edge(s, u, k, n, t)
    elif name == 'light':
        shot_light(s, u, k, n, t)
    elif name == 'bed':
        shot_bed(s, u, k, n, t)
    if getattr(s, 'peak', None):
        P.island(s, *s.peak)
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
        from PIL import Image
        fw, fh = Image.open(os.path.join(argv[2], 'f%04d.png' % a)).size
        big = '%d:%d' % ((fw, fh) if fw >= 1280 else (1280, 1280 * fh // fw // 2 * 2))        # (small frames are shown at 1280 across, in their own shape)
        with wave.open(wav, 'wb') as w:
            w.setnchannels(2); w.setsampwidth(2); w.setframerate(sound3.RATE); w.writeframes(pcm.tobytes())
        subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(), '-y', '-loglevel', 'error', '-framerate', str(FPS), '-start_number', str(a), '-i', os.path.join(argv[2], 'f%04d.png'),
                        '-i', wav, '-frames:v', str(b - a + 1), '-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-crf', '16', '-vf', 'scale=%s:flags=%s' % (big, 'neighbor' if '--pixels' in argv else 'lanczos'),
                        '-c:a', 'aac', '-b:a', '160k', argv[3]], check=True)
        os.remove(wav)
        print('wrote', argv[3]); return
    if argv[0] == 'sheet':
        from PIL import Image, ImageDraw
        shots = SHOTS[film]
        fw, fh = Image.open(os.path.join(argv[2], 'f0000.png')).size
        th = 320 * fh // fw        # (a row's height follows the frames' shape: 200 at 16:10, 180 at 16:9)
        sheet = Image.new('RGB', (4 * 324 + 4, len(shots) * (th + 4) + 4), (24, 24, 24))
        at = 0
        for r, (name, n) in enumerate(shots):
            for c in range(4):
                i = at + round(c * (n - 1) / 3)
                im = Image.open(os.path.join(argv[2], 'f%04d.png' % i)).convert('RGB').resize((320, th), Image.BOX)
                ImageDraw.Draw(im).text((4, 2), '%s %d' % (name, i), fill=(255, 255, 0))
                sheet.paste(im, (4 + c * 324, 4 + r * (th + 4)))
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
