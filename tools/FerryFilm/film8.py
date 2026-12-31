"""The lift's two films: LIFTD, the ride down from the Elevator Platform through the sea of gas to the Wannies' island, and LIFTU,
the ride up again. They play every time Twinsen takes the lift (the game's own ASCENSEU and ASRETOUR, in which he wears the old
blue tunic), so they are short and have no joke that is funny once: down, the light goes, the gas closes over the cage,
something huge goes by in it, and the lava's glow comes up from below; up, out of the murk into the sun.

He rides on foot, alone, as in the game (scene 120's lift takes him only out of his car; scene 123, the hall at its foot, is a
room): in his green racing overalls, at the cab's gate. No words.

    film8.py still D|U <frame> <out.png> [--size 1920x1080] [--ss 3]
    film8.py frames D|U <folder> [--only a-b] [--step n] [--size 640x360] [--ss 1] [--jobs 1]
    film8.py sheet D|U <out.png> [--size 480x270]          one rough still a shot (its middle), side by side
    film8.py shots                                         the two storyboards' tables

LIFTFILM_ASSETS / LIFTFILM_RENDER / LIFTFILM_WORK name the folders (the set's files are made into the first at the first frame).
The sound is sound8.py's; film8d.py / film8u.py and sound8d.py / sound8u.py are the two for make_film.py.
"""
import math
import os
import subprocess
import sys
import time
from concurrent.futures import ThreadPoolExecutor

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, 'render'))
from scenelib import *     # noqa: E402
import models as M         # noqa: E402
import models2 as M2       # noqa: E402
import models3 as M3       # noqa: E402
import models8 as M8       # noqa: E402
import sets8 as S8         # noqa: E402
import film2 as F2         # noqa: E402   (its springs: Hist, alive, hs, set_hand)

FPS = 15
ASSETS = os.environ.get('LIFTFILM_ASSETS', 'E:/dump/TEMP/films/lift/assets')
RENDER = os.environ.get('LIFTFILM_RENDER', 'E:/dump/TEMP/films/lift/work/render.exe')
WORK = os.environ.get('LIFTFILM_WORK', 'E:/dump/TEMP/films/lift/work')

TOP, GAS, GAS_LOW, LAND, LAVA = S8.TOP, S8.GAS, S8.GAS_LOW, S8.LAND, S8.LAVA

# ---------------------------------------------------------------- the storyboards
SHOTS = {
    'D': [('top', 34),       # the head frame in the sun: the cab jolts and starts down, Twinsen at its gate
          ('sink', 40),      # riding with him: the gas's surface comes up over the cage, the daylight goes, the lamp comes on
          ('murk', 54),      # over his shoulder: a light in the gloom, then what carries it -- the great fish slides by, its eye on him
          ('face', 24),      # his face: the fish's light leaves it; red light from below; he looks down
          ('arrive', 30)],   # the cab comes down out of the gas over the lava, into the hall's roof
    'U': [('leave', 22),     # the cab climbs out of the hall's roof into the gas
          ('rise', 34),      # his face in the murk; a small light keeps him company; then the gas pales from above
          ('sun', 34)],      # the cab bursts out of the gas into the sun and climbs to the head frame
}
NOTES = {
    'top': 'From outside, south-east of the tower: the drum turns, the cab drops away under the head frame; the sea of gas to the horizon.',
    'sink': 'The camera rides outside the gate. He watches the gas come up; it closes over them; he looks up after the light; the lamp flickers on.',
    'murk': 'From inside the cab, behind his shoulder. A cold light far off; he leans to see. Then the jaw, the eye; he steps back. The tail; a small one hurrying after.',
    'face': 'Close, from outside the gate. The cold light slides off his face; he swallows; a red glow from below; he looks down, sets his jaw.',
    'arrive': 'Wide, from the rock: the cab comes out of the gas ceiling, down the red tower into the housing. Lava light.',
    'leave': 'Wide, from the rock: the cab rises out of the housing toward the gas. He looks up.',
    'rise': 'The camera rides outside the gate, close. A small cold light circles in the murk behind him: a glance; then light from above, he lifts his face.',
    'sun': 'From outside, low: the cab bursts out of the gas, dragging wisps of it, up into the sun. He shuts his eyes and breathes.',
}


def total(film):
    return sum(n for _, n in SHOTS[film])


def shot_of(film, i):
    for name, n in SHOTS[film]:
        if i < n:
            return name, i, n
        i -= n
    return SHOTS[film][-1][0], SHOTS[film][-1][1] - 1, SHOTS[film][-1][1]


def mark(film, name, u=0.0):
    a = 0
    for nm, n in SHOTS[film]:
        if nm == name:
            return a / FPS + u
        a += n
    raise KeyError(name)


def shot_at(film, t):
    return shot_of(film, max(0, min(total(film) - 1, int(math.floor(t * FPS + 1e-6)))))


# ---------------------------------------------------------------- the ride: where the cab is
JOLT_D = 0.42                 # the brake lets go (seconds into 'top')
LAMP_ON = (1.75, 1.83, 1.93, 2.0)        # ('sink': the lamp's flickers -- on, off, on, off... on for good at the last)
LAND_AT = 1.62                # ('arrive': the cab's buffers meet the landing)
SEES = 0.65                   # ('murk': he sees what carries the light)
RECOIL = 1.05                  # ('murk': he steps back)
GLOW = 0.75                   # ('face': the red light reaches him)
PALE = 1.05                   # ('rise': the gas begins to pale)
BURST = 0.4                   # ('sun': the cab breaks the surface)


def cab_y(film, t):
    """The cab's floor's height. Each shot has its own stretch of the ride (the film's ride is some twelve seconds of a longer one)."""
    name, k, n = shot_at(film, t)
    u = t - mark(film, name); L = n / FPS
    if film == 'D':
        if name == 'top':
            v = max(0.0, u - JOLT_D)
            return TOP - 0.035 * math.exp(-v * 9) * math.sin(v * 38) * (u > JOLT_D) - 1.7 * v * v
        if name == 'sink':
            return 6.2 - 5.6 * u
        if name == 'murk':
            return -15.0 - 3.6 * u
        if name == 'face':
            return -34.0 - 4.7 * u
        if name == 'arrive':
            x = min(1.0, u / LAND_AT)
            v = max(0.0, u - LAND_AT)
            return lerp(-49.0, LAND - 3.2, 1 - (1 - x) ** 1.7) - 0.03 * math.exp(-v * 10) * math.sin(v * 40) * (v > 0)
    else:
        if name == 'leave':
            return LAND - 3.2 + 0.03 * math.exp(-u * 9) * math.sin(u * 38) + 4.6 * u * u
        if name == 'rise':
            return -34.0 + 14.0 * u
        if name == 'sun':
            x = min(1.0, u / L)
            return lerp(-3.4, 21.0, 1 - (1 - x) ** 1.6)
    return 0.0


def lamp_on(film, t):
    """The cab's lamp: 0 off .. 1 on."""
    name, k, n = shot_at(film, t)
    u = t - mark(film, name)
    if film == 'D':
        if name == 'top':
            return 0.0
        if name == 'sink':
            a, b, c, d = LAMP_ON
            return 1.0 if (a <= u < b or c <= u < c + 0.04 or u >= d) else 0.0
        return 1.0
    if name == 'sun':
        return 0.0
    if name == 'rise':
        return 1.0 if u < PALE + 0.7 else 0.0
    return 1.0


# ---------------------------------------------------------------- the fish
def spline(t, pts):
    """A smooth path through [(time, place), ...] (no stop at a key, as `keys` makes): Hermite pieces, each key's speed the mean
    of the two legs it joins."""
    ts = [q[0] for q in pts]; ps = [np.asarray(q[1], float) for q in pts]
    if t <= ts[0]:
        return ps[0] + (ps[1] - ps[0]) * (t - ts[0]) / (ts[1] - ts[0])
    if t >= ts[-1]:
        return ps[-1] + (ps[-1] - ps[-2]) * (t - ts[-1]) / (ts[-1] - ts[-2])
    i = max(k for k in range(len(ts) - 1) if ts[k] <= t)
    def vel(k):
        if k == 0:
            return (ps[1] - ps[0]) / (ts[1] - ts[0])
        if k == len(ts) - 1:
            return (ps[-1] - ps[-2]) / (ts[-1] - ts[-2])
        return 0.5 * ((ps[k] - ps[k - 1]) / (ts[k] - ts[k - 1]) + (ps[k + 1] - ps[k]) / (ts[k + 1] - ts[k]))
    h = ts[i + 1] - ts[i]; x = (t - ts[i]) / h
    return ((2 * x ** 3 - 3 * x ** 2 + 1) * ps[i] + (x ** 3 - 2 * x ** 2 + x) * h * vel(i)
            + (-2 * x ** 3 + 3 * x ** 2) * ps[i + 1] + (x ** 3 - x ** 2) * h * vel(i + 1))


def swim(path, v, y0, bank=0.0):
    """A fish's frame at time v along a path of (x, height over y0, z): heading the way it goes, its nose up or down with its climb."""
    p0, p1 = spline(v, path), spline(v + 0.05, path)
    vel = (p1 - p0) / 0.05
    hd = math.degrees(math.atan2(-vel[2], vel[0]))
    pitch = max(-40.0, min(40.0, math.degrees(math.atan2(vel[1], math.hypot(vel[0], vel[2]) + 1e-6))))
    return T(p0[0], y0 + p0[1], p0[2]) @ Ry(hd) @ Rz(pitch)


# (x, height over the cab's floor + 0.9, z) by the seconds into 'murk'
BIG_PATH = [(-1.4, (-3.0, -10.0, 64.0)), (-0.3, (-6.5, -6.5, 42.0)), (0.45, (-7.6, -3.8, 26.5)), (0.95, (-7.0, -2.0, 17.0)), (1.4, (-5.2, -0.9, 11.4)),
            (1.8, (-1.4, -0.3, 9.3)), (2.3, (5.2, 0.3, 8.8)), (2.9, (13.0, 1.1, 9.8)), (3.6, (22.0, 2.0, 12.0)), (5.4, (48.0, 5.0, 20.0))]
# the small one, by the seconds after FRY_AT into 'murk'
FRY_PATH = [(-0.6, (-13.0, -1.6, 9.0)), (0.0, (-7.0, -0.6, 6.4)), (0.4, (-2.8, 0.25, 3.9)), (0.7, (-0.3, 0.5, 3.3)), (1.0, (2.4, 0.3, 4.3)), (1.5, (8.0, 0.9, 7.6)), (2.6, (22.0, 2.4, 13.0))]
FRY_AT = 2.2                  # ('murk': the small one's clock starts; it is in sight a moment later, under the great one's tail)
FRY = 0.022                   # the small one's size beside the great one's (some 40 cm of fish)
def fish_state(film, t):
    """The fishes this frame: [(matrix, its own time, size, jaw, lantern on)], in the world. Down, the great one crosses in front
    of the gate from the cab's west to its east through 'murk', a small one after it; up, the small one alone, in 'rise'."""
    name, k, n = shot_at(film, t)
    u = t - mark(film, name)
    y = cab_y(film, t)
    out = []
    if film == 'D' and name in ('sink', 'murk', 'face'):
        v = t - mark('D', 'murk')              # (its path runs on the film's time: before 'murk' it is far off, after it, gone by)
        # the lantern leads: far off and low at first, in sight from the shot's first frame; it comes on in a long curve, and what
        # carries it goes by a few metres before the gate
        m = swim(BIG_PATH, v, cab_y(film, mark('D', 'murk') + max(0.0, min(3.59, v))) + 0.9)
        jaw = keys(v, [(0.8, 0.2), (1.5, 0.55), (2.3, 0.3), (3.4, 0.2)])
        out.append((m, t * 1.0, 1.0, jaw, 1.0, 'fish'))
        # the small one: after the tail, lower, quick, veering to the cab for a look and off again
        w = (v - FRY_AT) * 0.72          # (unhurried: it is in sight to the shot's end)
        if -0.6 < w < 2.6:
            out.append((swim(FRY_PATH, w, y + 0.9, bank=1.0), t * 3.1, FRY, 0.1, 1.0, 'fry'))
    if film == 'U' and name == 'rise':
        # the small one comes round the gate from the east, under his eye line, hangs there a moment looking at him, and drops
        # away as the gas pales
        def at(uu):
            xs = keys(uu, [(-0.2, 3.4), (0.45, 1.5), (0.9, -0.2), (1.3, -0.26), (1.7, -1.4), (2.3, -4.0)])
            zs = keys(uu, [(-0.2, 1.4), (0.45, 2.25), (0.9, 2.12), (1.3, 2.08), (1.7, 2.6), (2.3, 4.0)])
            ys = keys(uu, [(-0.2, 0.1), (0.45, 0.74), (0.9, 0.82), (1.3, 0.86), (1.7, 0.1), (2.3, -7.0)])
            return vec(xs, cab_y(film, mark('U', 'rise') + min(uu, 2.26)) + ys + 0.02 * math.sin(uu * 9), zs)
        p0, p1 = at(u), at(u + 0.03)
        vel = (p1 - p0) / 0.03
        hd = math.degrees(math.atan2(-vel[2], vel[0]))
        pitch = max(-50.0, min(50.0, math.degrees(math.atan2(vel[1], math.hypot(vel[0], vel[2]) + 3.0))))
        if 0.9 <= u <= 1.3:                      # (hanging there: turned to him)
            hd, pitch = lerp(hd, -75.0, 0.8), 18.0
        out.append((T(*p0) @ Ry(hd) @ Rz(pitch), t * 3.1, FRY, 0.1, 1.0, 'fry'))
    return out


# ---------------------------------------------------------------- Twinsen
STAND = vec(0.36, 0.0, 1.58)          # his place in the cab: at the gate's right leaf
RAIL_L = F2.hs(vec(-0.15, S8.GATE_H + 0.035 - M.HIP_H, S8.CAB_Z - STAND[2] - 0.005), vec(0.12, -0.15, 1), vec(0, -1, 0.1), 0.72, 0.1)
RAIL_R = F2.hs(vec(0.17, S8.GATE_H + 0.035 - M.HIP_H, S8.CAB_Z - STAND[2] - 0.005), vec(-0.12, -0.15, 1), vec(0, -1, 0.1), 0.72, 0.1)
SIDE_L = F2.hs(vec(-0.215, 0.0, 0.04), vec(-0.15, -1, 0.1), vec(1, 0, 0.1), 0.35, 0.3)
SIDE_R = F2.hs(vec(0.215, 0.0, 0.04), vec(0.15, -1, 0.1), vec(-1, 0, 0.1), 0.35, 0.3)
GUARD_L = F2.hs(vec(-0.13, 0.2, 0.2), vec(0.25, 0.9, 0.35), vec(0.1, 0.0, 1), 0.15, 0.8)       # palms out before his chest
GUARD_R = F2.hs(vec(0.16, 0.24, 0.19), vec(-0.2, 0.9, 0.35), vec(-0.1, 0.0, 1), 0.2, 0.75)
FIST_L = F2.hs(vec(-0.15, 0.12, 0.13), vec(0.3, 0.5, 0.8), vec(1, 0.0, 0.2), 0.85, 0.05)


def pose_d(t):
    """Twinsen through the ride down: (pose, how far back from his place he stands)."""
    m = lambda name, u=0.0: mark('D', name, u)
    p = dict(smile=0.35, lids=0.1, foot_l=(-0.095, 0.0), foot_r=(0.105, 0.02), tail_sway=4.0, tail_lift=0.0, brow_up=0.0, brow_in=0.0, brow_asym=0.0,
             fear=0.0, mouth_open=0.0, hunch=0.0, lean=3.0, knees=0.0, eye_big=1.0, pupil=1.0, lid_tilt=0.0, lids_low=0.0, twist=0.0)
    calm = 1 - keys(t, [(m('sink', 0.9), 0.0), (m('sink', 1.4), 1.0), (m('face', 1.2), 1.0), (m('face', 1.55), 0.3)])      # (his lids easy, while he is)
    jolt = keys(t, [(m('top', JOLT_D), 0.0), (m('top', JOLT_D + 0.1), 1.0), (m('top', JOLT_D + 0.55), 0.0)])
    # looking: out over the gas, down at it as it comes; up after the light; at the lamp; into the murk
    down = keys(t, [(m('top', 0.9), 0.0), (m('top', 1.6), 1.0), (m('sink', 0.5), 1.0), (m('sink', 1.0), 0.0)])
    up = keys(t, [(m('sink', 0.85), 0.0), (m('sink', 1.3), 1.0), (m('sink', 1.75), 1.0), (m('sink', 2.3), 0.0)])
    lamp = keys(t, [(m('sink', LAMP_ON[0] + 0.05), 0.0), (m('sink', LAMP_ON[0] + 0.3), 1.0), (m('sink', 2.35), 1.0), (m('sink', 2.62), 0.0)])
    uneasy = keys(t, [(m('sink', 0.9), 0.0), (m('sink', 1.8), 0.7), (m('murk', 0.0), 0.8), (m('murk', 0.4), 0.5), (m('murk', SEES), 0.6)])
    peer = keys(t, [(m('murk', 0.05), 0.0), (m('murk', 0.45), 1.0), (m('murk', SEES), 1.0), (m('murk', RECOIL - 0.1), 0.3), (m('murk', RECOIL + 0.1), 0.0)])
    sees = keys(t, [(m('murk', SEES), 0.0), (m('murk', SEES + 0.14), 1.0)])
    recoil = keys(t, [(m('murk', RECOIL - 0.06), 0.0), (m('murk', RECOIL + 0.22), 1.0), (m('face', 0.5), 1.0), (m('face', 1.2), 0.25), (m('arrive', 0.3), 0.0)])
    fright = keys(t, [(m('murk', SEES), 0.0), (m('murk', SEES + 0.15), 0.55), (m('murk', RECOIL), 0.7), (m('murk', RECOIL + 0.2), 1.0), (m('murk', 2.9), 0.8),
                      (m('face', 0.0), 0.7), (m('face', 0.6), 0.45), (m('face', GLOW + 0.2), 0.25), (m('face', 1.45), 0.08), (m('arrive', 0.5), 0.0)])
    # his eyes follow the fish across: from his left (the cab's west, -x) round to his right
    track = keys(t, [(m('murk', 0.05), 0.0), (m('murk', 0.45), -22.0), (m('murk', SEES), -22.0), (m('murk', 1.7), -8.0), (m('murk', 2.5), 24.0), (m('murk', 3.3), 34.0),
                     (m('face', 0.25), 30.0), (m('face', 0.7), 8.0), (m('face', 1.0), 0.0)])
    glow = keys(t, [(m('face', GLOW), 0.0), (m('face', GLOW + 0.35), 1.0), (m('arrive', 0.8), 1.0), (m('arrive', 1.2), 0.6)])
    resolve = keys(t, [(m('face', 1.1), 0.0), (m('face', 1.5), 1.0)])
    gulp = keys(t, [(m('face', 0.42), 0.0), (m('face', 0.56), 1.0), (m('face', 0.74), 0.0)])
    p.update(head_yaw=track - 6 * down, head_pitch=4 + 7 * down - 30 * up - 24 * lamp + 5 * peer - 7 * recoil * (1 - glow) + 8 * glow + 5 * gulp,
             head_roll=-6 * peer + 5 * lamp + 3 * recoil,
             gaze=(0.25 * lamp, -0.4 * down + 0.45 * up + 0.5 * lamp - 0.7 * glow + 0.15 * recoil * (1 - glow)),
             lean=3 + 5 * down + 11 * peer - 9 * recoil * (1 - 0.6 * glow) + 6 * glow - 3 * up, twist=0.35 * track,
             smile=0.35 - 0.3 * up - 0.3 * uneasy - 0.2 * peer - 0.5 * fright - 0.1 * resolve, fear=0.85 * fright,
             brow_up=0.3 * down + 0.8 * up + 0.5 * lamp + 0.6 * peer * (1 - sees) + 1.0 * fright - 0.2 * resolve, brow_in=0.5 * uneasy + 0.5 * fright + 0.25 * resolve,
             brow_asym=0.5 * peer * (1 - sees), lids=0.1 + 0.14 * calm + 0.16 * peer * (1 - sees) - 0.06 * up + 0.12 * gulp + F2.blinks(t, m('top', 1.2), m('sink', 2.5)),
             lids_low=0.25 * peer * (1 - sees) + 0.2 * gulp + 0.1 * resolve, shut_curve=-0.3, mouth_open=0.45 * fright * (1 - gulp) * (1 - glow) + 0.12 * up, hunch=0.5 * jolt + 0.7 * fright + 0.25 * uneasy - 0.2 * resolve,
             tail_lift=0.6 * keys(t, [(m('murk', RECOIL - 0.05), 0.0), (m('murk', RECOIL + 0.12), 1.0), (m('murk', 2.4), 0.8), (m('murk', 3.3), 0.1), (m('face', 0.0), 0.0)]),
             knees=0.9 * jolt + 0.5 * recoil, cheeks=0.0)
    # his hands: on the gate's rail; as he steps back, up before his chest; one back to the rail at the end
    off = keys(t, [(m('murk', RECOIL - 0.05), 0.0), (m('murk', RECOIL + 0.2), 1.0), (m('face', 1.05), 1.0), (m('arrive', 0.0), 0.0)])
    back = 0.2 * keys(t, [(m('murk', RECOIL - 0.04), 0.0), (m('murk', RECOIL + 0.24), 1.0), (m('face', 1.0), 1.0), (m('face', 1.5), 0.45), (m('arrive', 0.2), 0.0)])
    # (his hips go back and his feet with them, one step: the right foot lifts and lands, then the left)
    def step(a, b):
        x = (t - a) / (b - a)
        return (min(1.0, max(0.0, x)), math.sin(math.pi * min(1.0, max(0.0, x))) if 0 < x < 1 else 0.0)
    r0 = m('murk', RECOIL - 0.04)
    sr, lr = step(r0, r0 + 0.16); sl, ll = step(r0 + 0.14, r0 + 0.32)
    f0 = m('face', 1.0)
    br, blr = step(f0, f0 + 0.22); bl, bll = step(f0 + 0.24, f0 + 0.5)
    rb = m('arrive', 0.0)
    cr, clr = step(rb - 0.3, rb); cl, cll = step(rb, rb + 0.2)
    foot_r_back = 0.2 * sr - 0.11 * br - 0.09 * cr
    foot_l_back = 0.2 * sl - 0.11 * bl - 0.09 * cl
    p['foot_r'] = (0.105, 0.02 - foot_r_back + back); p['foot_l'] = (-0.095, 0.0 - foot_l_back + back)
    p['foot_r_lift'] = 0.04 * (lr + blr + clr); p['foot_l_lift'] = 0.04 * (ll + bll + cll)
    reach = vec(0, 0, back)
    grip_l = RAIL_L + np.concatenate([reach, np.zeros(8)]); grip_r = RAIL_R + np.concatenate([reach, np.zeros(8)])
    tremble = 0.006 * math.sin(t * 47) * fright
    gl = GUARD_L + np.concatenate([vec(tremble, 0, 0), np.zeros(8)]); gr = GUARD_R + np.concatenate([vec(-tremble, 0.5 * tremble, 0), np.zeros(8)])
    left = lerp(grip_l, gl, ease(off)); right = lerp(grip_r, gr, ease(off))
    # (the left hand comes back to the rail a moment before the right: he takes hold again)
    off_l = keys(t, [(m('murk', RECOIL - 0.05), 0.0), (m('murk', RECOIL + 0.2), 1.0), (m('face', 0.95), 1.0), (m('face', 1.45), 0.0)])
    left = lerp(grip_l, gl, ease(off_l))
    F2.set_hand(p, 'hand_l', left); F2.set_hand(p, 'hand_r', right)
    p['_back'] = back
    p['_tail_side'] = keys(t, [(m('murk', 3.4), 0.0), (m('face', 0.0), 1.0), (m('arrive', 0.0), 1.0), (m('arrive', 0.6), 0.0)])
    return p


def pose_u(t):
    """Twinsen through the ride up."""
    m = lambda name, u=0.0: mark('U', name, u)
    p = dict(smile=0.2, lids=0.1, foot_l=(-0.095, 0.0), foot_r=(0.105, 0.02), tail_sway=4.0, tail_lift=0.0, brow_up=0.0, brow_in=0.0, brow_asym=0.0,
             fear=0.0, mouth_open=0.0, hunch=0.0, lean=3.0, knees=0.0, eye_big=1.0, pupil=1.0, lid_tilt=0.0, lids_low=0.0, twist=0.0, foot_l_lift=0.0, foot_r_lift=0.0)
    jolt = keys(t, [(0.0, 0.0), (0.1, 1.0), (0.55, 0.0)])
    up0 = keys(t, [(0.3, 0.0), (0.9, 1.0), (m('rise', 0.0), 1.0), (m('rise', 0.3), 0.2)])
    wary = keys(t, [(m('leave', 0.9), 0.0), (m('rise', 0.0), 0.6), (m('rise', PALE), 0.6), (m('rise', PALE + 0.5), 0.0)])
    glance = keys(t, [(m('rise', 0.1), 0.0), (m('rise', 0.4), 0.55), (m('rise', 0.9), 1.0), (m('rise', 1.3), 1.0), (m('rise', 1.6), 0.0)])
    side = keys(t, [(m('rise', 0.1), 1.0), (m('rise', 0.4), 0.9), (m('rise', 0.9), -1.0)])       # (his eyes come round with it: from his right to his left)
    amused = keys(t, [(m('rise', 0.7), 0.0), (m('rise', 1.0), 1.0), (m('rise', 1.5), 0.6)])
    up = keys(t, [(m('rise', PALE + 0.1), 0.0), (m('rise', PALE + 0.6), 1.0), (m('sun', 1.3), 1.0), (m('sun', 1.9), 0.25)])
    bright = keys(t, [(m('rise', PALE + 0.4), 0.0), (m('rise', 2.2), 0.7), (m('sun', BURST), 0.8), (m('sun', BURST + 0.2), 1.0)])
    breath = keys(t, [(m('sun', BURST + 0.25), 0.0), (m('sun', BURST + 0.75), 1.0), (m('sun', 1.25), 1.0), (m('sun', 1.9), 0.0)])
    shut = keys(t, [(m('sun', BURST + 0.1), 0.0), (m('sun', BURST + 0.35), 1.0), (m('sun', 1.35), 1.0), (m('sun', 1.65), 0.0)])
    p.update(head_yaw=20 * glance * side, head_pitch=4 - 22 * up0 - 26 * up - 4 * breath + 9 * glance, head_roll=-5 * glance * side - 3 * up,
             gaze=(-0.6 * glance * side, 0.35 * up0 + 0.3 * up * (1 - shut) - 0.45 * glance), lean=3 - 3 * up0 - 5 * up - 3 * breath + 3 * glance, twist=6 * glance * side,
             smile=0.2 - 0.25 * wary + 0.3 * amused + 0.65 * bright, brow_up=0.3 * up0 + 0.5 * glance + 0.6 * bright, brow_in=0.5 * wary * (1 - amused) - 0.2 * bright,
             brow_asym=0.6 * glance, lids=0.2 + 0.14 * bright * (1 - shut) + 0.8 * shut + F2.blinks(t, m('leave', 0.7), m('rise', 0.2)),
             lids_low=0.35 * bright, cheeks=0.8 * bright, mouth_open=0.1 * breath, hunch=0.5 * jolt + 0.2 * wary + 0.7 * breath * (1 - shut * 0) - 0.3 * bright,
             knees=0.9 * jolt, tail_sway=4.0 + 6 * bright, shut_curve=0.5)
    F2.set_hand(p, 'hand_l', RAIL_L); F2.set_hand(p, 'hand_r', RAIL_R)
    p['_back'] = 0.0
    return p


TAIL_SIDE = float(os.environ.get('LIFTFILM_TAIL', '95'))


def twinsen_alive(film, t):
    fn = pose_d if film == 'D' else pose_u
    H = F2.Hist(fn, t)
    p = F2.alive(H, t, 1.7, lead=0.0, breath=0.06)
    p['tail_lift'] = min(1.15, H.f('tail_lift', 2.4, 0.3))
    soft = 1 - min(1.0, max(0.0, p['tail_lift']))
    p['tail_sway'] = H.f('tail_sway', 1.6, 0.3) + soft * max(-24.0, min(24.0, 1.5 * H.lag('head_roll', 1.6, 0.3)))
    p['tail_turn'] = 55.0 + soft * max(-24.0, min(24.0, 0.9 * H.lag('head_yaw', 1.6, 0.3)))
    p['tail_nod'] = soft * (max(-22.0, min(22.0, 1.4 * H.lag('head_pitch', 1.8, 0.3))) + 2.5 * math.sin(t * 2.6))
    # (the tail is a springy tuft, not part of his skull: when he tips his head back it stays nearer upright, bending forward
    # over his crown, so that its comma shows from below and it never lies flat behind his head like a cap)
    back = max(0.0, -p['head_pitch'])
    p['tail_nod'] += min(34.0, 1.05 * back)
    # (and where the lens looks up at him from in front, it sweeps over to his side, not straight back away from the lens)
    side = max(min(1.0, back / 18.0), p.pop('_tail_side', 0.0))
    p['tail_turn'] = lerp(p['tail_turn'], TAIL_SIDE, ease(side))
    if film == 'D':
        # (riding down, the air comes up past him: the tail lifts with the cab's speed and flutters)
        v = min(1.0, abs(cab_y(film, t + 0.05) - cab_y(film, t - 0.05)) / 0.1 / 4.5) if t > 0.06 else 0.0
        p['tail_lift'] = min(1.15, p['tail_lift'] + 0.16 * v)
        p['tail_sway'] += v * (3.0 * math.sin(t * 13.0) + 2.0 * math.sin(t * 21.0 + 1.0))
        p['tail_nod'] += v * 2.5 * math.sin(t * 17.0 + 0.5)
    return p


# ---------------------------------------------------------------- the light
def lin(c):
    return vec(*[(v / 255.0) ** 2.2 for v in c])


def murk(y):
    """The gas's colour round a place at height y (as the picture shows it, 0..1)."""
    d = np.clip(-(np.asarray(y, float) - GAS), 0, GAS - GAS_LOW)
    topc = np.array([0.84, 0.76, 0.84]); deep = np.array([0.085, 0.062, 0.115])
    c = deep + (topc - deep) * np.exp(-d / 7.0)[..., None]
    red = np.array([0.50, 0.13, 0.06]) * np.exp(-((GAS - GAS_LOW) - d) / 4.5)[..., None]
    return c + red


SUN_DIR = unit(vec(-0.52, 0.40, 0.76))         # late afternoon, from the south-west: on his face at the gate
LAVA_DIR = unit(vec(0.40, -0.50, 0.77))        # the lava's glow comes up from below, in through the gate


def glare(film, t):
    """Coming up into the sun, the picture is too bright for a moment (eyes used to the dark), and settles."""
    if film == 'U' and t >= mark('U', 'sun', BURST - 0.15):
        v = t - mark('U', 'sun', BURST - 0.15)
        return 1.0 + 0.7 * min(1.0, v / 0.15) * math.exp(-max(0.0, v - 0.15) * 3.5)
    return 1.0


def light(s, film, t, y, fishes):
    """The scene's lights for the cab at height y: the sun over the gas, nothing much in it, the lava's glow under it; the cab's
    lamp; the fishes' lanterns."""
    yc = y + 1.2
    day = 1.0 if yc >= 0 else math.exp(yc / 8.0)
    cav = ease((GAS_LOW + 7.0 - yc) / 9.0)
    s.set_night(cover=0.0, stars=0.0, amb_add=(0.012, 0.011, 0.016))
    mk = murk(min(yc, 0.0)) ** 2.2 * 1.25
    zen = lerp(lin((58, 132, 236)) * 1.5 * day + mk * (1 - day), lin((30, 12, 14)), cav)
    hor = lerp(lin((206, 226, 246)) * 1.2 * day + mk * (1 - day), lin((150, 46, 22)), cav)
    # (the haze along the horizon: warm over the gas in the low sun)
    s.zenith = zen; s.horizon = hor; s.fog_col = lerp(lin((255, 222, 184)) * 1.2 * day + mk * (1 - day), lin((150, 46, 22)), cav)
    s.fog_density = 0.0
    s.sea = 0
    if cav > 0.02:
        s.sun_dir = LAVA_DIR; s.sun_col = vec(2.5, 0.62, 0.2) * cav
    else:
        s.sun_dir = SUN_DIR; s.sun_col = vec(2.75, 2.3, 1.75) * day ** 1.5
    s.exposure = 0.62
    lo = lamp_on(film, t)
    return lo


# ---------------------------------------------------------------- a frame's scene
FACE_UP = float(os.environ.get('LIFTFILM_FACE_UP', '0.05')); FACE_FOV = float(os.environ.get('LIFTFILM_FACE_FOV', '38'))


def frame(film, i, size=(640, 360), ss=1):
    name, k, n = shot_of(film, i)
    t = i / FPS
    u = k / FPS
    L = n / FPS
    s = Scene(size[0], size[1], ss)
    M.materials(s); M2.materials(s); M3.materials(s); M8.materials(s); S8.materials(s)
    s.time = t
    files = S8.build(ASSETS)
    y = cab_y(film, t)
    fishes = fish_state(film, t)
    lo = light(s, film, t, y, fishes)
    S8.place(s, files, top=y > GAS - 14, foot=y < GAS_LOW + 6)
    if y > GAS - 14:
        S8.drum(s, files, y if film == 'D' else y)
    sway = 0.0
    lamp_at = S8.cab(s, files, y, lamp=lo, sway=sway)
    flick = 1.0 + 0.03 * math.sin(t * 31.0) + 0.02 * math.sin(t * 53.0 + 1.0)
    if lo > 0:
        # (a large picture gets the lamp's shadows as soft as its size makes them)
        s.lamp(lamp_at + vec(0, -0.1, 0), vec(3.4, 2.5, 1.45) * 0.9 * flick, radius=0.05, rng=1.25, shadow=2 if size[1] >= 700 else True, clear=0.12)
    lures = []
    for m, ft, fsize, jaw, lure, fname in fishes:
        at = M8.fish(s, m, ft, fsize, look=vec(STAND[0], y + 1.0, STAND[2]), jaw=jaw, name=fname, lure=lure)
        big = fsize > 0.5
        s.lamp(at, vec(0.55, 1.35, 1.1) * (5.0 if big else 0.8), radius=0.3 * fsize + 0.02, rng=(5.0 if big else 0.7), shadow=False, clear=0.4 * fsize + 0.02)
        lures.append((at, 1.0 if big else 0.08))
    # Twinsen
    tp = twinsen_alive(film, t)
    back = tp.pop('_back', 0.0)
    at = STAND + vec(0, 0, -back)
    with s.push(T(at[0], y + 0.004, at[2])):
        out = M8.twinsen(s, tp)
    head = out.get('head', vec(at[0], y + 1.0, at[2]))
    # the cameras
    C = lambda x, yy, z: vec(x, y + yy, z)            # (a place in the cab)
    if film == 'D':
        if name == 'top':
            e = keys(u, [(0.0, vec(8.6, TOP + 2.3, 12.4)), (L, vec(8.2, TOP + 1.3, 12.0))])
            tg = keys(u, [(0.0, vec(0.1, TOP + 2.4, 0.5)), (JOLT_D + 0.3, vec(0.1, TOP + 2.3, 0.5)), (L, vec(0.1, TOP - 0.6, 0.5))])
            s.look(e, tg, 40)
        elif name == 'sink':
            e = C(*keys(u, [(0.0, vec(-0.62, 1.02, 3.75)), (L, vec(-0.5, 1.0, 3.5))]))
            s.look(e, C(0.2, 0.95, 1.3), 42)
        elif name == 'murk':
            # (he stands at the left of the picture, seen from behind his left shoulder; the fish comes in from the right, clear of him)
            ex = keys(u, [(0.0, vec(-0.78, 1.30, 0.08)), (L, vec(-0.70, 1.26, 0.3))])
            pan = keys(u, [(0.0, 0.20), (SEES, 0.16), (2.6, 0.30), (L, 0.36)])
            s.look(C(*ex), C(*(ex + vec(4 * pan, -0.26, 4.0))), 58)
        elif name == 'face':
            # (from below his face, over the gate's rail: when he looks down at the glow he looks toward the lens)
            e = C(*keys(u, [(0.0, vec(0.12, 0.80, 2.75)), (L, vec(0.18, 0.78, 2.62))]))
            # (as he leans to the glow the lens gives a little: his tail stays in the picture)
            s.look(e, vec(head[0] + 0.0, head[1] + keys(u, [(0.85, -0.05), (1.45, FACE_UP)]), head[2]), keys(u, [(0.85, 30.0), (1.45, FACE_FOV)]))
            # the great fish's light, going off to the east and up
            s.lamp(C(2.2 + 9.0 * u, 1.5 + 2.0 * u, 4.6 + 2.0 * u), vec(0.55, 1.35, 1.1) * 2.6 * math.exp(-u * 2.6), radius=0.3, rng=3.5, shadow=2 if size[1] >= 700 else True)
            # (and a little of the lamp's light back off the floor and the gas, from by the lens: his eyes are never two holes)
            s.lamp(e + vec(-0.3, 0.25, 0.1), vec(1.0, 0.8, 0.62) * 0.55, radius=0.2, rng=1.9, shadow=False)
        elif name == 'arrive':
            e = keys(u, [(0.0, vec(8.6, LAND + 0.9, 13.6)), (L, vec(8.2, LAND + 0.75, 13.0))])
            tg = keys(u, [(0.0, vec(0, LAND + 8.5, 0)), (LAND_AT, vec(0, LAND + 2.2, 0)), (L, vec(0, LAND + 2.0, 0))])
            s.look(e, tg, 48)
    else:
        if name == 'leave':
            e = keys(u, [(0.0, vec(-8.4, LAND + 0.8, 13.2)), (L, vec(-8.0, LAND + 1.0, 12.6))])
            tg = keys(u, [(0.0, vec(0, LAND + 1.6, 0)), (0.5, vec(0, LAND + 2.0, 0)), (L, vec(0, LAND + 7.0, 0))])
            s.look(e, tg, 48)
        elif name == 'rise':
            e = C(*keys(u, [(0.0, vec(-0.42, 1.0, 3.55)), (L, vec(-0.3, 0.97, 3.3))]))
            s.look(e, vec(head[0] - 0.1, head[1] - 0.08, head[2]), 36)
            # (the lamp's light back off the floor and the gate, from by the lens: his face is never in the dark while he looks about)
            s.lamp(e + vec(-0.25, 0.2, 0.1), vec(1.0, 0.82, 0.62) * 0.6 * keys(u, [(0.0, 1.0), (0.7, 1.0), (1.1, 0.45), (PALE + 0.7, 0.3)]), radius=0.2, rng=1.9, shadow=False)
        elif name == 'sun':
            e = keys(u, [(0.0, vec(-15.0, 5.5, 21.0)), (L, vec(-14.4, 7.5, 20.2))])
            tg = vec(0, 1.2 + 0.62 * max(0.0, y - 1.0), 0)
            s.look(e, tg, 44)
    if y < GAS_LOW + 6:
        # the hall's lamps on the housing's roof, and the hall's own light up through the hatch
        for hx, hz in ((-5.2, 5.0), (5.2, 5.0), (-5.2, -5.0), (5.2, -5.0)):
            s.lamp(vec(hx, LAND + 0.75, hz), vec(3.2, 2.5, 1.5) * 1.4, radius=0.2, rng=2.6, shadow=False)
        s.lamp(vec(0, LAND - 2.2, 1.0), vec(2.4, 2.6, 2.4) * 2.0, radius=0.6, rng=4.5, shadow=2 if size[1] >= 700 else True)
    cam = os.environ.get('LIFTFILM_CAM')            # (to look at something close up: eye and target in the cab's frame, the angle)
    if cam:
        c = [float(v) for v in cam.split(',')]
        s.look(C(*c[0:3]), C(*c[3:6]), c[6])
    fade = 1.0
    last = total(film) - 1
    if i < 5:
        fade = (i + 1) / 6.0
    if i > last - 8:
        fade = min(fade, max(0.0, (last - i) / 8.0))
    plume = None
    if film == 'U' and name == 'sun' and u > BURST - 0.1:
        plume = (u - BURST, y)
    s.post_info = dict(film=film, name=name, t=t, u=u, y=y, lamp=(lamp_at, lo), lures=lures, fade=fade, plume=plume,
                       burst=(u - BURST) if (film == 'U' and name == 'sun') else None)
    return s


# ---------------------------------------------------------------- over the rendered picture: the gas, the lava, the glows
_TEX = {}


def noise2(n=512, seed=1, beta=2.4):
    """A tile of smooth noise (0..1, its mean a half): random phases under a falling spectrum."""
    key = ('n2', n, seed, beta)
    if key not in _TEX:
        rng = np.random.RandomState(seed)
        fy = np.fft.fftfreq(n)[:, None]; fx = np.fft.rfftfreq(n)[None, :]
        f = np.sqrt(fx * fx + fy * fy); f[0, 0] = 1
        spec = (rng.randn(n, n // 2 + 1) + 1j * rng.randn(n, n // 2 + 1)) / f ** (beta / 2)
        spec[0, 0] = 0
        spec[f < 2.5 / n] = 0
        a = np.fft.irfft2(spec, (n, n))
        a = (a - a.mean()) / a.std()
        _TEX[key] = np.clip(0.5 + a / 5.0, 0, 1).astype(np.float32)
    return _TEX[key]


def noise3(n=48, seed=2, beta=3.0):
    key = ('n3', n, seed, beta)
    if key not in _TEX:
        rng = np.random.RandomState(seed)
        fz = np.fft.fftfreq(n)[:, None, None]; fy = np.fft.fftfreq(n)[None, :, None]; fx = np.fft.rfftfreq(n)[None, None, :]
        f = np.sqrt(fx * fx + fy * fy + fz * fz); f[0, 0, 0] = 1
        spec = (rng.randn(n, n, n // 2 + 1) + 1j * rng.randn(n, n, n // 2 + 1)) / f ** (beta / 2)
        spec[0, 0, 0] = 0
        a = np.fft.irfftn(spec, (n, n, n), axes=(0, 1, 2))
        a = (a - a.mean()) / a.std()
        _TEX[key] = np.clip(0.5 + a / 5.0, 0, 1).astype(np.float32)
    return _TEX[key]


def tex2(tex, u, v):
    n = tex.shape[0]
    x = u * n; y = v * n
    x0 = np.floor(x).astype(np.int64); y0 = np.floor(y).astype(np.int64)
    fx = (x - x0).astype(np.float32); fy = (y - y0).astype(np.float32)
    x0 %= n; y0 %= n; x1 = (x0 + 1) % n; y1 = (y0 + 1) % n
    return (tex[y0, x0] * (1 - fx) + tex[y0, x1] * fx) * (1 - fy) + (tex[y1, x0] * (1 - fx) + tex[y1, x1] * fx) * fy


def tex3(tex, p):
    n = tex.shape[0]
    q = p * n
    i0 = np.floor(q).astype(np.int64); f = (q - i0).astype(np.float32)
    i0 %= n; i1 = (i0 + 1) % n
    x0, y0, z0 = i0[..., 0], i0[..., 1], i0[..., 2]; x1, y1, z1 = i1[..., 0], i1[..., 1], i1[..., 2]
    fx, fy, fz = f[..., 0], f[..., 1], f[..., 2]
    c00 = tex[z0, y0, x0] * (1 - fx) + tex[z0, y0, x1] * fx; c01 = tex[z0, y1, x0] * (1 - fx) + tex[z0, y1, x1] * fx
    c10 = tex[z1, y0, x0] * (1 - fx) + tex[z1, y0, x1] * fx; c11 = tex[z1, y1, x0] * (1 - fx) + tex[z1, y1, x1] * fx
    return (c00 * (1 - fy) + c01 * fy) * (1 - fz) + (c10 * (1 - fy) + c11 * fy) * fz


def rays(s):
    fw = unit(s.target - s.eye); rt = unit(np.cross(fw, s.up)); up = np.cross(rt, fw)
    th = math.tan(math.radians(s.fov) / 2)
    xs = ((np.arange(s.w) + 0.5) / s.w * 2 - 1) * th * s.w / s.h
    ys = (1 - (np.arange(s.h) + 0.5) / s.h * 2) * th
    d = fw[None, None, :] + xs[None, :, None] * rt[None, None, :] + ys[:, None, None] * up[None, None, :]
    return d / np.linalg.norm(d, axis=2, keepdims=True)


def gas_top(x, z, t, dist, fp):
    """The sea of gas from above (the game's: a flat lilac-grey), in billows the low sun lights from the south-west. fp: how much
    of it a pixel covers there (metres): what is finer than that is left out, or far off it is all specks."""
    A = noise2(512, 1, 3.2); B = noise2(512, 5, 2.8)
    da = np.clip(22.0 / fp, 0, 1); db = np.clip(6.0 / fp, 0, 1)
    u = x / 260.0 + t * 0.004; v = z / 260.0 + t * 0.0015
    f = lambda uu, vv: 0.5 + 0.62 * (tex2(A, uu, vv) - 0.5) * da + 0.38 * (tex2(B, uu * 3.7 + 0.3, vv * 3.7) - 0.5) * db
    h = f(u, v)
    e = 0.006
    h2 = f(u + SUN_DIR[0] * e, v + SUN_DIR[2] * e)
    lit = np.clip(0.5 + (h - h2) * 7.0, 0, 1)
    shade = np.array([0.50, 0.44, 0.60]); sun = np.array([1.0, 0.90, 0.84])
    c = shade + (sun - shade) * lit[..., None]
    c = c * (0.80 + 0.36 * h)[..., None]
    far = 1 - np.exp(-dist / 260.0)
    hz = np.array([0.93, 0.80, 0.72])
    return c + (hz - c) * far[..., None]


HAZE_TOP = 4.9                # the thin haze over the billows: how far above the gas's level an eye begins to be in it
BH = 3.4                      # the gas's top: its billows' height over its level


def billows(n=512, seed=4):
    """A tiling field of billows 0..1: smooth noise in octaves, the large ones' ridges turned into round tops with creased
    valleys between (the opening film's cloud sea is made the same way: tools/OpeningFilm/clouds6.py)."""
    key = ('bw', n, seed)
    if key not in _TEX:
        r = np.random.RandomState(seed)
        out = np.zeros((n, n)); amp, tot = 1.0, 0.0
        for o in range(6):
            k = 4 * 2 ** o
            g = r.rand(k, k)
            x = np.arange(n) * k / n
            i0 = np.floor(x).astype(int); f = x - i0; f = f * f * (3 - 2 * f); i1 = (i0 + 1) % k
            a = g[i0][:, i0] * (1 - f)[None, :] + g[i0][:, i1] * f[None, :]
            b = g[i1][:, i0] * (1 - f)[None, :] + g[i1][:, i1] * f[None, :]
            layer = a * (1 - f)[:, None] + b * f[:, None]
            if o < 3:
                layer = 1 - np.abs(layer * 2 - 1) ** 1.6
            out += layer * amp; tot += amp; amp *= 0.5
        out /= tot
        _TEX[key] = ((out - out.min()) / (out.max() - out.min())).astype(np.float32)
    return _TEX[key]


def gas_h(x, z, t, burst=None):
    """The gas's top: its height over GAS at a place, three fields of billows drifting through each other on the wind. burst:
    the seconds since the cab broke through at the tower (before: the gas heaves up over it; after: it is torn open, a ring of
    it thrown outward, the hole closing slowly)."""
    A = billows(512, 4); B = billows(512, 9)
    a = tex2(A, (x + 0.5 * t) / 104.0, (z + 0.12 * t) / 104.0)
    b = tex2(B, (x - 0.25 * t) / 44.0 + 0.3, (z + 0.4 * t) / 44.0)
    c = tex2(B, (x + 0.7 * t) / 14.0 + 0.7, (z - 0.3 * t) / 14.0 + 0.2)
    h = 0.54 * a + 0.29 * b + 0.17 * c
    h = np.clip((h - 0.24) / 0.70, 0, 1)
    h = BH * (0.5 * h + 0.5 * h * h * (3 - 2 * h))
    if burst is not None and burst > -0.6:
        r = np.sqrt(x * x + z * z)
        if burst < 0:
            h = h + 2.6 * ease(1 + burst / 0.6) * np.exp(-(r / 4.2) ** 2)
        else:
            torn = min(1.0, burst / 0.12)
            h = h + 2.6 * (1 - torn) * np.exp(-(r / 4.2) ** 2) + 2.8 * torn * math.exp(-burst * 1.0) * np.exp(-((r - (3.6 + 5.5 * burst)) / 2.4) ** 2) \
                - (BH + 0.8) * torn * math.exp(-burst * 0.55) * np.exp(-(r / 3.4) ** 2)
            h = np.maximum(h, -1.0)
    return h


def _soft3(a):
    """A picture (or one channel) smoothed over each pixel's neighbours, 1-2-1 each way."""
    p = np.pad(a, [(1, 1), (1, 1)] + [(0, 0)] * (a.ndim - 2), mode='edge')
    v = 0.25 * p[:-2] + 0.5 * p[1:-1] + 0.25 * p[2:]
    return 0.25 * v[:, :-2] + 0.5 * v[:, 1:-1] + 0.25 * v[:, 2:]


def cloud_top(o, D, dep, t, burst):
    """The gas's top seen from over it, as a body of cloud: its billows marched a ray at a time, at the picture's own size (only
    the rays that can meet it), its edges smoothed over their neighbours. Returns (colour, how much of each pixel it covers, how
    far off it is)."""
    H, W = dep.shape
    dyf = D[..., 1].astype(np.float64); dysf = np.where(np.abs(dyf) < 1e-5, 1e-5, dyf)
    YT = GAS + BH + 2.8; YB = GAS - 1.3
    ta = (YT - o[1]) / dysf; tb = (YB - o[1]) / dysf
    FAR = 420.0
    t0f = np.maximum(np.minimum(ta, tb), 0.0); t1f = np.minimum(np.maximum(ta, tb), FAR)
    idx = np.nonzero(((t1f > t0f + 1e-4) & (dep > t0f)).ravel())[0]
    col = np.zeros((H * W, 3), np.float32); cov = np.zeros(H * W, np.float32); thf = np.full(H * W, 1e9, np.float32)
    if len(idx):
        dx = D[..., 0].ravel()[idx].astype(np.float64); dy = dyf.ravel()[idx]; dz = D[..., 2].ravel()[idx].astype(np.float64)
        dys = dysf.ravel()[idx]; t0 = t0f.ravel()[idx]; t1 = t1f.ravel()[idx]
        m = len(idx)
        N = 64
        hit = np.zeros(m, bool); th = np.zeros(m); lo = np.zeros(m); hi = np.zeros(m)
        prev_t = t0.copy(); prev_g = np.full(m, 1.0)
        for k in range(0, N + 1):
            tt = t0 + (t1 - t0) * (k / N) ** 1.7
            g = o[1] + dy * tt - GAS - gas_h(o[0] + dx * tt, o[2] + dz * tt, t, burst)
            new = ~hit & (g < 0)
            if new.any():
                wgt = np.clip(prev_g / np.maximum(prev_g - g, 1e-6), 0, 1) if k else 0.0
                th = np.where(new, prev_t + (tt - prev_t) * wgt, th)
                lo = np.where(new, prev_t, lo); hi = np.where(new, tt, hi)
                hit |= new
            prev_t = np.where(hit, prev_t, tt); prev_g = np.where(hit, prev_g, g)
        for _ in range(5):                           # (the place between the two steps, halved down: no terraces)
            md = 0.5 * (lo + hi)
            g = o[1] + dy * md - GAS - gas_h(o[0] + dx * md, o[2] + dz * md, t, burst)
            lo = np.where(g < 0, lo, md); hi = np.where(g < 0, md, hi)
        th = np.where(hit, 0.5 * (lo + hi), th)
        far_hit = ~hit & (dy < 0)                    # (past the march: the gas's level, in the haze)
        th = np.where(far_hit, np.minimum((GAS + 0.5 * BH - o[1]) / dys, 3000.0), th)
        cv = hit | far_hit
        x = o[0] + dx * th; z = o[2] + dz * th
        e = 0.55 + th * 0.011
        h0 = gas_h(x, z, t, burst)
        hx = gas_h(x + e, z, t, burst); hz_ = gas_h(x, z + e, t, burst)
        n = np.stack([-(hx - h0) / e, np.ones_like(h0), -(hz_ - h0) / e], -1)
        n /= np.linalg.norm(n, axis=1, keepdims=True)
        ndl = np.clip(n @ SUN_DIR, -1, 1)
        sh = np.ones_like(h0)
        for d_ in (1.2, 3.0, 6.0, 10.0):             # (is the way to the sun clear of the next billow?)
            sh = np.minimum(sh, np.clip((h0 + SUN_DIR[1] * d_ + 0.45 - gas_h(x + SUN_DIR[0] * d_, z + SUN_DIR[2] * d_, t, burst)) / 2.2, 0, 1))
        occ = 0.3 + 0.7 * np.clip(h0 / BH, 0, 1) ** 0.9                 # the hollows are darker
        # (cloud takes the light in and passes it round: no hard edge to its shade)
        lit = np.clip((ndl - SUN_DIR[1]) * 1.5 + 0.55, 0, 1) * (0.38 + 0.62 * sh)
        shade = np.array([0.46, 0.40, 0.62]); sun = np.array([1.03, 0.95, 0.88])
        c = (shade + (sun - shade) * lit[:, None]) * (0.66 + 0.34 * occ)[:, None]
        # far off the billows run together into the pale haze
        soft = np.clip((th - 120.0) / 260.0, 0, 1)[:, None]
        c = c * (1 - soft) + np.array([0.84, 0.76, 0.80]) * soft
        far = (1 - np.exp(-th / 330.0))[:, None]
        c = c + (np.array([0.95, 0.84, 0.77]) - c) * far
        col[idx] = c * cv[:, None]; cov[idx] = cv; thf[idx] = np.where(cv, th, 1e9)
    col = col.reshape(H, W, 3); cov = cov.reshape(H, W); thf = thf.reshape(H, W)
    # its edges, smoothed (the colour with its cover, so that nothing dark creeps in from where there is no cloud); a pixel beside
    # the cloud takes its nearest neighbour's distance
    covs = _soft3(cov); col = _soft3(col) / np.maximum(covs, 1e-4)[..., None]
    p = np.pad(thf, 1, mode='edge')
    near = thf
    for j in range(3):
        for i in range(3):
            near = np.minimum(near, p[j:j + H, i:i + W])
    thf = np.where(cov > 0, thf, near)
    return col.astype(np.float32), covs.astype(np.float32), thf


def gas_under(x, z, t, dist, fp):
    """The gas from below: a dark ceiling, the bellies of its billows lit red by the lava."""
    A = noise2(512, 1, 3.2); B = noise2(512, 5, 2.8)
    da = np.clip(16.0 / fp, 0, 1); db = np.clip(5.0 / fp, 0, 1)
    u = x / 200.0 + t * 0.003; v = z / 200.0
    h = 0.5 + 0.6 * (tex2(A, u, v) - 0.5) * da + 0.4 * (tex2(B, u * 3.1, v * 3.1 + 0.2) - 0.5) * db
    c = np.array([0.075, 0.045, 0.075]) + np.array([0.62, 0.17, 0.07]) * (np.clip((h - 0.38) * 2.6, 0, 1) ** 1.6)[..., None]
    far = 1 - np.exp(-dist / 150.0)
    hz = np.array([0.30, 0.085, 0.05])
    return c + (hz - c) * far[..., None]


def lava(x, z, t, dist, fp):
    """The lava: a dark crust in plates, bright where it has cracked, slowly working."""
    A = noise2(512, 3, 3.0); B = noise2(512, 7, 2.6)
    a = tex2(A, x / 150.0 + t * 0.002, z / 150.0); b = tex2(B, x / 40.0, z / 40.0 + t * 0.004)
    cr = np.exp(-((a - 0.5) / 0.022) ** 2) + 0.7 * np.exp(-((b - 0.5) / 0.03) ** 2) * np.clip(1.4 - 2 * np.abs(a - 0.5) * 6, 0, 1)
    cr = np.clip(cr, 0, 1.4) * (0.85 + 0.15 * np.sin(t * 2.0 + a * 30))
    keep = np.clip(1.6 / fp, 0, 1)
    cr = cr * keep + 0.2 * (1 - keep)
    crust = np.array([0.13, 0.035, 0.03]) * (0.6 + 0.8 * b)[..., None]
    c = crust + np.array([1.0, 0.52, 0.12]) * cr[..., None] + np.array([0.35, 0.05, 0.0]) * np.clip(cr - 0.6, 0, 1)[..., None]
    far = 1 - np.exp(-dist / 170.0)
    hz = np.array([0.62, 0.17, 0.07])
    return c + (hz - c) * far[..., None]


def project(s, pts):
    return F2.project(s, np.asarray(pts, float).reshape(-1, 3))


def halo(img, s, depth, at, col, radius, strength, core=True):
    """A soft light round a lamp in the gas: at (world), radius (metres) its glow's size."""
    (px, py), z = [v[0] for v in project(s, at)]
    if z <= 0.05:
        return img
    f = s.h / (2 * math.tan(math.radians(s.fov) / 2))
    r = max(1.5, radius * f / z)
    H, W = img.shape[:2]
    x0, x1 = int(max(0, px - 4 * r)), int(min(W, px + 4 * r + 1)); y0, y1 = int(max(0, py - 4 * r)), int(min(H, py + 4 * r + 1))
    if x0 >= x1 or y0 >= y1:
        return img
    yy, xx = np.mgrid[y0:y1, x0:x1]
    d2 = ((xx - px) ** 2 + (yy - py) ** 2) / (r * r)
    g = np.exp(-d2 / 0.5) * 0.55 + np.exp(-d2 / 3.0) * 0.3 + 0.15 / (1 + d2 * 1.5) * np.exp(-d2 / 12)
    # (what stands nearer than the lamp shades its core, not its haze)
    near = depth[y0:y1, x0:x1] < z - 0.3
    g = np.where(near, g * 0.35, g)
    img[y0:y1, x0:x1] += g[..., None] * np.asarray(col)[None, None, :] * strength
    return img


def post(s, rgb, depth, film, name, t, u, y, lamp, lures, fade, plume, burst=None, extra=None):
    """The rendered picture (0..1) and its depth, finished: the lava and the gas's two faces where the picture is empty, the gas
    itself between the eye and what it sees, the lamps' haloes in it, a little bloom."""
    img = rgb.astype(np.float32).copy()
    D = rays(s).astype(np.float32)
    o = s.eye
    dep = depth.astype(np.float32).copy()
    empty = dep > 1e8
    dy = D[..., 1]
    dys = np.where(np.abs(dy) < 1e-5, 1e-5, dy)
    pix = 2 * math.tan(math.radians(s.fov) / 2) / s.h
    foot = lambda dist: np.maximum(dist, 0.1) * pix / np.maximum(np.abs(dy), 0.01)
    # the lava, where an empty ray comes down to it
    if o[1] < GAS_LOW + 30:
        tl = (LAVA - o[1]) / dys
        hit = empty & (dy < 0) & (tl > 0)
        if hit.any():
            px = o[0] + D[..., 0] * tl; pz = o[2] + D[..., 2] * tl
            c = lava(px[hit], pz[hit], t, tl[hit], foot(tl)[hit])
            img[hit] = c
            dep[hit] = tl[hit]
        # the cavern's own haze, on what stands far off in it
        if o[1] < GAS_LOW:
            seg = np.minimum(dep, np.where(dy > 0, (GAS_LOW - o[1]) / dys, 1e9))
            T_ = np.exp(-0.0045 * np.minimum(seg, 2000.0))[..., None]
            img = img * T_ + np.array([0.40, 0.11, 0.055], np.float32) * (1 - T_)
    # the gas: the stretch of each ray between its two faces
    # (the gas thins out upward through a haze over its billows, HAZE_TOP high: an eye going down through it sees the haze close
    # in over several frames -- the billows near it fading into it -- and is in the gas with nothing changing at a stroke)
    # (the ride down's: the ride up was finished before this and stays as it was, its eye never in the haze from above; and deep
    # in the gas the haze over it is nothing to the eye)
    top = GAS + (HAZE_TOP * min(1.0, max(0.0, (o[1] - (GAS - 12.0)) / 3.0)) if film == 'D' else 0.0)
    t_a = (top - o[1]) / dys; t_b = (GAS_LOW - o[1]) / dys
    t_in = np.maximum(np.minimum(t_a, t_b), 0.0); t_out = np.maximum(t_a, t_b)
    inside = GAS_LOW < o[1] < GAS
    seg = np.clip(np.minimum(dep, t_out) - t_in, 0, None)
    seg = np.where(t_out > 0, seg, 0)
    seg = np.minimum(seg, 400.0)
    above = o[1] >= GAS
    if above:
        # from over it the gas is a body of cloud: what stands in it sinks into its billows
        ccol, cov, cth = cloud_top(o, D, dep, t, burst)
        mst = (min(1.0, max(0.0, (top - o[1]) / HAZE_TOP)) ** 2) if top > GAS else 0.0
        ym = o[1] + D[..., 1] * np.minimum(np.minimum(dep, 400.0), 6.0) * 0.8
        hazec = murk(ym).astype(np.float32)
        ccol = ccol * (1 - mst) + hazec * mst
        kk = 0.12 + 0.75 * np.clip((cth - 2.0) / 20.0, 0, 1)
        al = cov * (1 - np.exp(-kk * np.clip(dep - cth, 0, 200.0)))
        img = img * (1 - al[..., None]) + ccol * al[..., None]
        # (and its mist round an eye that is down among the billows, thickening to what the gas is inside)
        if mst > 0:
            zone = np.where(dy > 0, (top - o[1]) / dys, 1e9)
            sg = np.minimum(np.minimum(np.minimum(dep, cth), zone), 400.0)
            Tm = np.exp(-0.085 * mst * sg)[..., None]
            img = img * Tm + hazec * (1 - Tm)
    if seg.max() > 0 and not above:
        N3 = noise3()
        # wisps: the gas's thickness sampled along the ray, in the world (they stream past as the cab moves through them)
        w = np.zeros(dep.shape, np.float32); wsum = 0.0
        for tk, wk in ((0.8, 0.8), (2.2, 1.0), (4.5, 1.0), (8.0, 0.8), (13.0, 0.6)):
            tt = np.minimum(t_in + tk, np.minimum(dep, t_out))
            P = o[None, None, :] + D * tt[..., None]
            q = np.stack([P[..., 0] / 7.0 + t * 0.03, P[..., 1] / 5.5, P[..., 2] / 7.0], -1)
            w += wk * (0.6 * tex3(N3, q) + 0.4 * tex3(N3, q * 2.7 + 0.37)); wsum += wk
        w = np.clip((w / wsum - 0.5) * 3.2 + 0.5, 0.0, 1.4)
        sigma = (0.085 if inside else 0.16) * (0.45 + 1.1 * w)
        Tr = np.exp(-sigma * seg)[..., None]
        if inside:
            # (the gas is lit from where the light is: paler looking up near the top, redder looking down near the bottom)
            ym = o[1] + D[..., 1] * np.minimum(seg, 6.0) * 0.8
            fc = murk(ym) * (0.86 + 0.28 * w)[..., None]
        else:
            px = o[0] + D[..., 0] * t_in; pz = o[2] + D[..., 2] * t_in
            fc = gas_under(px, pz, t, t_in, foot(t_in)) * (0.9 + 0.2 * w)[..., None]
        img = img * Tr + fc.astype(np.float32) * (1 - Tr)
    # the burst: the gas the cab brings up with it streams off its floor and its frame and is left behind in the air, a ragged
    # column sinking back and blowing off east; a crown of it thrown up round the hole
    if plume is not None:
        v, cy = plume
        rng = np.random.RandomState(11)
        f = s.h / (2 * math.tan(math.radians(s.fov) / 2))
        NZ = noise2(512, 21, 2.2)
        puffs = []
        for k in range(420):
            born = rng.uniform(-0.12, 1.7); px_ = rng.uniform(-1.0, 1.0); pz_ = rng.uniform(-1.0, 1.0); hgt = rng.uniform(0.0, 1.0) ** 2
            size = rng.uniform(0.35, 0.8); fall = rng.uniform(0.5, 1.5); ox, oy = rng.uniform(0, 1, 2)
            age = v - born
            if age <= 0:
                continue
            # (more of it at first: the cab comes out with the gas heaped on it; later only what still drains from its floor)
            much = math.exp(-max(born, 0.0) / 0.32)
            yb = cab_y('U', t - age)
            wob = 0.9 * age * math.sin(7.0 * ox + 2.3 * age) + 0.5 * age * age * (oy - 0.3)
            at = vec(px_ * (S8.CAB_X + 0.3) + 1.5 * age + wob, yb - 0.25 + hgt * S8.CAB_H * (0.9 if born < 0.25 else 0.15) - fall * (0.7 * age + 1.1 * age * age),
                     pz_ * (S8.CAB_Z + 0.3) + 0.15 * age)
            low = np.clip((at[1] - GAS + 0.5) / 1.5, 0, 1)
            puffs.append((at, size * (0.7 + 1.9 * age), 1.7 - 0.5 * min(1.0, age), 0.62 * much * math.exp(-age / 0.5) * min(1.0, age / 0.07) * low, ox, oy))
        for k in range(120):                     # the crown
            a_ = rng.uniform(0, 2 * math.pi); r0 = rng.uniform(1.5, 4.2); born = rng.uniform(-0.1, 0.25); up = rng.uniform(4.0, 11.0)
            size = rng.uniform(0.5, 1.0); ox, oy = rng.uniform(0, 1, 2)
            age = v - born
            if age <= 0:
                continue
            yy = up * 0.42 * (1 - math.exp(-age / 0.42)) - 1.6 * age * age + 1.2
            if yy < 0:
                continue
            rr = r0 + 2.2 * age
            puffs.append((vec(rr * math.cos(a_) + 0.5 * age, GAS + yy, rr * math.sin(a_)), size * (0.8 + 1.3 * age), 1.2,
                          0.5 * math.exp(-age / 0.8) * min(1.0, age / 0.08), ox, oy))
        H, W = img.shape[:2]
        for at, rad, tall, al, ox, oy in sorted(puffs, key=lambda p: -np.linalg.norm(p[0] - o)):
            (px, py), z = [q[0] for q in project(s, at)]
            if z <= 0.1 or al <= 0.004:
                continue
            r = rad * f / z
            x0, x1 = int(max(0, px - 2.5 * r)), int(min(W, px + 2.5 * r + 1)); y0, y1 = int(max(0, py - 2.5 * r * tall)), int(min(H, py + 2.5 * r * tall + 1))
            if x0 >= x1 or y0 >= y1:
                continue
            yy, xx = np.mgrid[y0:y1, x0:x1]
            d2 = ((xx - px) ** 2 + ((yy - py) / tall) ** 2) / (r * r)
            rag = np.clip(0.2 + 1.7 * tex2(NZ, (xx - px) / (5.0 * r) + ox, (yy - py) / (7.0 * r * tall) + oy) - 0.35 * d2, 0, 1.2)
            a_ = al * np.exp(-d2 * 1.3) * rag * (dep[y0:y1, x0:x1] > z - rad * 0.5)
            lit = np.clip(0.8 - (yy - py) / (2.5 * r * tall) * 0.45 - (xx - px) / (2.5 * r) * 0.2, 0.45, 1.1)
            col = np.array([1.0, 0.93, 0.9])[None, None, :] * lit[..., None]
            img[y0:y1, x0:x1] = img[y0:y1, x0:x1] * (1 - a_[..., None]) + col * a_[..., None]
    if extra is not None:        # (film8c's: the car's headlamps in the gas)
        img = extra(img, s, dep, D, o, inside)
    # the lamps' haloes in the gas
    gassy = 1.0 if inside else 0.25
    lamp_at, lo = lamp
    if lo > 0 and (inside or GAS_LOW - 3 < y < GAS + 1):
        deepness = min(1.0, max(0.0, (GAS - o[1]) / 6.0)) if inside else 0.3
        img = halo(img, s, dep, lamp_at, (1.0, 0.78, 0.45), 0.2, 0.5 * lo * deepness)
    for at, k in lures:
        dist = float(np.linalg.norm(np.asarray(at) - o))
        img = halo(img, s, dep, at, (0.45, 1.0, 0.85), 0.55 * k + 0.1, 0.9 * (0.35 + 0.65 * math.exp(-dist * 0.03)) * gassy * (0.6 + 0.4 * k))
    g = glare(film, t)
    if g > 1.001:
        img = img * g ** 0.6 + (g - 1) * 0.08
    img = F2.glow(np.clip(img, 0, 4), 0.4)
    # a little darker toward the corners
    H, W = img.shape[:2]
    yy, xx = np.mgrid[0:H, 0:W]
    vg = 1 - 0.16 * (((xx - W / 2) / (W / 2)) ** 2 + ((yy - H / 2) / (H / 2)) ** 2)
    img = img * vg[..., None]
    return np.clip(img * fade, 0, 1)


def render_frame(film, i, out_png, size, ss, work, frame_fn=None, render=None):
    from PIL import Image
    s = (frame_fn or frame)(film, i, size, ss)
    tag = '%s%04d_%d' % (film, i, os.getpid())
    scn = os.path.join(work, tag + '.scn'); ppm = scn[:-4] + '.ppm'; dep = scn[:-4] + '.dep'
    s.write(scn)
    t0 = time.time()
    subprocess.run([render or RENDER, scn, ppm, dep], check=True)
    t1 = time.time()
    rgb = np.asarray(Image.open(ppm).convert('RGB'), np.float32) / 255.0
    dep_a = np.fromfile(dep, np.float32).reshape(size[1], size[0])
    out = post(s, rgb, dep_a, **s.post_info)
    Image.fromarray((out * 255 + 0.5).astype(np.uint8)).save(out_png)
    print('%s frame %d (%s): %.1f s + %.1f s' % (film, i, shot_of(film, i)[0], t1 - t0, time.time() - t1), flush=True)
    for f in (ppm, scn, dep):
        if os.path.exists(f):
            os.remove(f)


def main(argv):
    def opt(name, default):
        return argv[argv.index(name) + 1] if name in argv else default
    if not argv or argv[0] == 'shots':
        for film in 'DU':
            print('LIFT%s: %d frames, %.1f s' % (film, total(film), total(film) / FPS))
            a = 0
            for nm, n in SHOTS[film]:
                print('  %-7s %3d-%3d  %.1f s  %s' % (nm, a, a + n - 1, n / FPS, NOTES[nm])); a += n
        return
    film = argv[1]
    os.makedirs(WORK, exist_ok=True)
    if argv[0] == 'still':
        size = tuple(int(v) for v in opt('--size', '1920x1080').split('x'))
        render_frame(film, int(argv[2]), argv[3], size, int(opt('--ss', '3')), opt('--work', WORK))
    elif argv[0] == 'frames':
        size = tuple(int(v) for v in opt('--size', '640x360').split('x'))
        out = argv[2]
        os.makedirs(out, exist_ok=True)
        a, b = (int(v) for v in opt('--only', '0-%d' % (total(film) - 1)).split('-'))
        todo = [i for i in range(a, b + 1, int(opt('--step', '1'))) if '--redo' in argv or not os.path.exists(os.path.join(out, 'f%04d.png' % i))]
        with ThreadPoolExecutor(int(opt('--jobs', '1'))) as ex:
            list(ex.map(lambda i: render_frame(film, i, os.path.join(out, 'f%04d.png' % i), size, int(opt('--ss', '1')), opt('--work', WORK)), todo))
        print('rendered', len(todo), 'frames to', out)
    elif argv[0] == 'sheet':
        from PIL import Image
        size = tuple(int(v) for v in opt('--size', '480x270').split('x'))
        picks = []
        a = 0
        for nm, n in SHOTS[film]:
            picks += [a + n // 5, a + n // 2, a + (4 * n) // 5]; a += n
        cols = 3
        sheet = Image.new('RGB', (cols * (size[0] + 4) + 4, (len(picks) // cols) * (size[1] + 4) + 4), (24, 24, 24))
        for k, i in enumerate(picks):
            p = os.path.join(WORK, 'sheet_%s_%04d.png' % (film, i))
            render_frame(film, i, p, size, int(opt('--ss', '1')), WORK)
            sheet.paste(Image.open(p), (4 + (k % cols) * (size[0] + 4), 4 + (k // cols) * (size[1] + 4)))
            os.remove(p)
        sheet.save(argv[2])
        print('wrote', argv[2])
    else:
        print(__doc__)


if __name__ == '__main__':
    main(sys.argv[1:])
