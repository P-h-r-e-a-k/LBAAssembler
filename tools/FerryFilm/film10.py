"""The lift's third film: LIFTS, "super up". In the hall at the lift's foot Twinsen finds a secret button; the ride it gives him
goes up the shaft as ever, past the Elevator Platform without stopping, off the top of its rails and on up -- through a calm
floor of cloud, out into the sky over it; the cab hangs there a moment, he with it, floats down like a feather and sets down on
the cloud; its door opens, and he tries the cloud with one foot before he trusts it. The game's cloud follows (scene 406): the
film ends on what it shows, the lift's top on the cloud at the foot of the path of gold. Who sits at the path's head is the
game's surprise: the film shows the gates and a far light, no more.

The cab that goes into the cloud is the lift films' teal cage; the one that comes out is the game's cloud lift, gilded, a dome
on it (render/sets10.py): the same cab, the same size, the cloud streaming off it as it comes out.

    film10.py still <frame> <out.png> [--size 1920x1080] [--ss 3]
    film10.py frames <folder> [--only a-b | a,b,c] [--step n] [--size 640x360] [--ss 1] [--jobs 1] [--redo]
    film10.py sheet <out.png> [--size 480x270]             three rough stills a shot
    film10.py shots                                        the storyboard's table
    film10.py check                                        his feet and hands, every frame: how far a planted foot moves, a leg
                                                           or an arm falls short, a joint jumps

LIFTFILM_ASSETS / LIFTFILM_RENDER / LIFTFILM_WORK name the folders. The sound is sound10.py's.
"""
import math
import os
import subprocess
import sys
import time
from concurrent.futures import ThreadPoolExecutor

os.environ.setdefault('LIFTFILM_ASSETS', 'E:/dump/TEMP/films/superup/assets')
os.environ.setdefault('LIFTFILM_RENDER', 'E:/dump/TEMP/films/superup/work/render.exe')
os.environ.setdefault('LIFTFILM_WORK', 'E:/dump/TEMP/films/superup/work')
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, 'render'))
import film8 as F8          # noqa: E402   (the lift films: their platform, gas, light, Twinsen's grips)
from scenelib import *      # noqa: E402
import models as M          # noqa: E402
import models2 as M2        # noqa: E402
import models3 as M3        # noqa: E402
import models8 as M8        # noqa: E402
import models10 as M10      # noqa: E402
import sets8 as S8          # noqa: E402
import sets10 as S10        # noqa: E402
import film2 as F2          # noqa: E402

FPS = 15
ASSETS, RENDER, WORK = F8.ASSETS, F8.RENDER, F8.WORK
TOP = S8.TOP
CAB_X, CAB_Z, CAB_H, GATE_H = S8.CAB_X, S8.CAB_Z, S8.CAB_H, S8.GATE_H

# ---------------------------------------------------------------- the storyboard
SHOTS = [('past', 30),      # riding with him up the shaft in the sun: he gets ready to step out; the platform goes by; he looks after it
         ('off', 24),       # wide, the head frame: the cab comes up out of the deck, through the frame -- the drum goes with it -- and on up
         ('burst', 56),     # from above: a calm floor of cloud, the path of gold on it; it heaves, the cab bursts through, gilded, and climbs, slowing
         ('hang', 51),      # close: the top of its leap. His feet leave the floor; he hangs on to the rail, lets one hand go; comes down again
         ('float', 66),     # wide: the cab floats down like a feather, swinging, and sets down on the cloud, which gives and heaps up round it
         ('step', 78),      # the bell; the gate swings open; he looks out, tries the cloud with one foot, twice, and steps onto it
         ('way', 31)]       # from behind him, as the game will show it: the lift's top on the cloud, the path of gold, the gates, the light
NOTES = {
    'past': 'The camera rides outside the gate, close. The motor strains. He straightens, one hand off the rail to open the gate; the deck flashes by; a double take, and his head goes after it.',
    'off': 'Wide and low from the platform\'s side, as LIFTU ends. The cab shoots up out of the shaft and through the head frame; the drum and its axle are knocked off and tumble; the camera whips up after the cab.',
    'burst': 'High over the cloud, looking down the path toward the gates. Calm; the cloud swells beside the path\'s foot and tears open; the cab comes out white with cloud that streams off it, gold under it; the crown falls back. The camera tilts up after it as it slows.',
    'hang': 'From outside the gate, a little below his face. He is lifted off the floor, legs trailing, his tail on end; a look at the gold bars; one hand lets go. The cab begins to sink: his feet come down, his knees take it.',
    'float': 'From the cloud, south-east of where it will land. The cab comes down in long swings, tilting into each, slower and smaller; he rides the swing at the rail. It lands; the cloud gives, springs, and is squeezed out in a ring round its foot.',
    'step': 'Low, from the cloud before the door. Ding. The leaves swing out. He leans out, looks left, right, down; a foot out, a pat -- it gives, springs back -- a harder one; then his weight onto it, the other foot after, a small bounce. He looks up the path.',
    'way': 'The game\'s own view: from the south, above. He stands by the open door at the paving\'s edge; the gates; a golden light at the path\'s head. Fade.',
}
TOTAL = sum(n for _, n in SHOTS)

DECK = 1.3         # ('past': the platform's deck goes by his eyes)
HIT = 0.40         # ('off': the cab's roof meets the drum)
TB = 1.1           # ('burst': the cab breaks the cloud)
TD = 3.4           # ('float': it sets down)
DING = 0.25        # ('step': the bell)
LAND_H = 2.55      # ('hang': his feet meet the floor again)
WALK1 = 1.0        # ('way': his first step's foot comes down)
F_REST = 0.03      # the cab at rest on the cloud: its floor this far over the cloud's top (its plinth in the cloud)


def total():
    return TOTAL


def shot_of(i):
    for name, n in SHOTS:
        if i < n:
            return name, i, n
        i -= n
    return SHOTS[-1][0], SHOTS[-1][1] - 1, SHOTS[-1][1]


def mark(name, u=0.0):
    a = 0
    for nm, n in SHOTS:
        if nm == name:
            return a / FPS + u
        a += n
    raise KeyError(name)


def shot_at(t):
    return shot_of(max(0, min(TOTAL - 1, int(math.floor(t * FPS + 1e-6)))))


def sm(x):
    x = np.clip(x, 0.0, 1.0)
    return x * x * (3 - 2 * x)


# ---------------------------------------------------------------- the cab
def sway(u):
    """'float': how far the cab is swung out along its swing's line (metres), coming to rest as it sets down."""
    w = TD - u
    amp = 1.95 * min(1.0, max(0.0, w / 2.7)) ** 1.3
    return amp * math.sin(2 * math.pi * (u + 0.35) / 2.15)


def rest(sec):
    """How the cab sits after it has set down (`sec` seconds ago): a dip into the cloud and back, dying away."""
    return -0.17 * math.exp(-sec * 2.6) * math.sin(2 * math.pi * 1.0 * sec) if sec > 0 else 0.0


def burst_y(v):
    """'burst': the cab's floor's height, v seconds after it breaks the cloud: fast out, slowing like a thing with no weight."""
    return -3.2 + 12.4 * (1 - math.exp(-max(0.0, v) / 0.9))


def cab(t):
    """The cab now: where it is (the platform's world or the cloud's), its frame, its floor's height, whether it is the gilded
    one, how far its gate stands open, whether it is in the picture at all."""
    name, k, n = shot_at(t)
    u = t - mark(name)
    c = dict(world='cloud', gold=True, gate=0.0, show=True, name=name, u=u)
    if name == 'past':
        y = 22.3 + 5.2 * u + 0.5 * u * u
        strain = 0.25 + 0.75 * sm(u / 1.6)
        jx = 0.006 * strain * (math.sin(t * 61) + 0.6 * math.sin(t * 97 + 1))
        jy = 0.005 * strain * (math.sin(t * 73 + 2) + 0.5 * math.sin(t * 113))
        c.update(world='plat', gold=False, y=y, m=T(jx, y + jy, 0) @ Rz(0.25 * strain * math.sin(t * 43)))
    elif name == 'off':
        y = 24.0 + 19.0 * u + 7.0 * u * u
        jolt = 1.2 * math.exp(-max(0.0, u - HIT) * 9) * math.sin((u - HIT) * 40) if u > HIT else 0.0
        c.update(world='plat', gold=False, y=y, m=T(0, y, 0) @ Rz(jolt) @ Rx(0.6 * jolt))
    elif name == 'burst':
        v = u - TB
        y = burst_y(v)
        c.update(y=y, show=v > -0.05, m=T(0, y, 0) @ Rz(2.6 * math.exp(-max(0.0, v) * 0.5) * math.sin(v * 5.2)) @ Ry(4.0 * sm(v / 3.0)))
    elif name == 'hang':
        y = burst_y(dict(SHOTS)['burst'] / FPS - TB) + 0.45 * (1 - math.exp(-u / 0.45)) - 0.42 * max(0.0, u - 1.45) ** 2
        c.update(y=y, m=T(0, y, 0) @ Ry(4.0 + 2.0 * math.sin(u * 0.7)) @ Rz(1.6 * math.sin(u * 1.3 + 0.5)) @ Rx(1.0 * math.sin(u * 1.05)))
    elif name == 'float':
        w = TD - u
        if w > 0:
            d = sway(u)
            y = F_REST + 1.05 * w + 0.95 * (w - 0.5 * (1 - math.exp(-w / 0.5))) + 0.3 * (d / 1.95) ** 2 * 1.5
            line = unit(vec(1.0, 0, -0.22))
            c.update(y=y, m=T(d * line[0], y, d * line[2]) @ Rz(6.6 * d) @ Rx(-1.4 * d))
        else:
            y = F_REST + rest(-w)
            c.update(y=y, m=T(0, y, 0) @ Rz(0.8 * math.exp(w * 3) * math.sin(-w * 9)))
    elif name == 'step':
        gate = keys(u, [(DING + 0.2, 0.0), (DING + 0.72, 112.0), (DING + 0.92, 99.0), (DING + 1.1, 104.0), (DING + 1.25, 103.0)])
        c.update(y=F_REST, m=T(0, F_REST, 0), gate=gate)
    else:
        c.update(y=F_REST, m=T(0, F_REST, 0), gate=103.0)
    return c


def drum(u):
    """'off': the winding drum and its axle (one frame for both): on their bearings, then knocked off by the cab's roof, riding
    it a moment, rolling off its back and tumbling."""
    if u < HIT:
        y = cab(mark('off', u))['y']
        return T(0, S8.SHEAVE_Y, S8.DRUM_Z) @ Rx(math.degrees((y - TOP) / S8.DRUM_R))
    v = u - HIT
    z = S8.DRUM_Z - 7.0 * v
    roof = cab(mark('off', u))['y'] + CAB_H + 0.95
    ball = S8.SHEAVE_Y + 27.5 * v - 4.9 * v * v
    y = max(ball, roof) if z > -2.5 else ball
    spin0 = math.degrees((cab(mark('off', HIT))['y'] - TOP) / S8.DRUM_R)
    return T(1.3 * v, y, z) @ Ry(70 * v) @ Rz(260 * v) @ Rx(spin0 - 900 * v)


# ---------------------------------------------------------------- Twinsen
hs = F2.hs
GRIP_L = hs(vec(0.21, GATE_H + 0.035, CAB_Z - 0.005), vec(0.12, -0.15, 1), vec(0, -1, 0.1), 0.72, 0.1)       # his hands on the gate's rail (the cab's frame)
GRIP_R = hs(vec(0.53, GATE_H + 0.035, CAB_Z - 0.005), vec(-0.12, -0.15, 1), vec(0, -1, 0.1), 0.72, 0.1)
READY_R = hs(vec(0.47, GATE_H + 0.16, CAB_Z - 0.16), vec(-0.5, -0.1, 1), vec(-0.3, -1, 0.2), 0.35, 0.3)     # ('past': off the rail, toward the gate's latch)
LOOSE_L = hs(vec(-0.02, 1.2, 1.7), vec(-0.25, 1, 0.2), vec(0.2, 0.1, 1), 0.12, 0.85)                       # ('hang': let go, floating by his head)
SIDE_L, SIDE_R = F8.SIDE_L, F8.SIDE_R                                                                       # (his own frame: hanging at his sides)
CHEST_L = hs(vec(-0.12, 0.2, 0.17), vec(0.35, 0.8, 0.4), vec(0.2, 0.0, 1), 0.3, 0.6)                        # (his own frame: up before his chest)
CHEST_R = hs(vec(0.14, 0.22, 0.17), vec(-0.35, 0.8, 0.4), vec(-0.2, 0.0, 1), 0.3, 0.6)
BAL_L = hs(vec(-0.37, 0.2, 0.02), vec(-1, 0.05, 0.15), vec(0, -1, 0), 0.15, 0.8)                            # (his own frame: out for balance)
BAL_R = hs(vec(0.38, 0.13, -0.06), vec(1, -0.05, -0.1), vec(0, -1, 0), 0.15, 0.8)
STAND_A = vec(0.36, 0.0, 1.58)       # where he stands riding up (the lift films' place)
STAND_B = vec(0.36, 0.0, 1.70)       # ... and on the cloud's side of the film: nearer the gate
SHOULDERS = vec(0, M10.HIP_H + 0.06 + 0.3, 0)
RAIL_MID = vec(0.37, GATE_H + 0.035, CAB_Z - 0.005)
# 'step': where his feet go (the cab's frame; its floor is y 0, the cloud's top -F_REST)
ON_CLOUD = -F_REST - 0.035          # a sole's height when he stands on the cloud: a little sunk in it
FEET = dict(l0=vec(0.265, 0.0, 1.70), r0=vec(0.465, 0.0, 1.72), r_hover=vec(0.47, 0.03, 2.13), r_down=vec(0.47, ON_CLOUD, 2.13),
            l1=vec(0.25, ON_CLOUD, 2.17))
REACH_AT, PAT1, PAT2, SHIFT, SWING, SETTLE = 1.85, 2.4, 2.86, 3.2, 3.42, 3.9      # ('step': the foot goes out; two pats; his weight onto it; the other foot; standing)


def local_hand(rt, st):
    """A hand given in the cab's frame as film2.hs's numbers in his own (the hips')."""
    inv = np.linalg.inv(rt)
    return np.concatenate([M10.into(rt, st[0:3]) - vec(0, M10.HIP_H, 0), inv[:3, :3] @ st[3:6], inv[:3, :3] @ st[6:9], st[9:11]])


def float_root(th):
    """His frame when he floats tipped forward th degrees, hanging on to the rail: his shoulders stay where his arms can hold."""
    R = Rx(th)[:3, :3]
    S = RAIL_MID + vec(0, 0.2 + 0.0012 * th, -0.27)
    return S - R @ SHOULDERS


def pat(u):
    """'step': how far his foot is pressed into the cloud (0 hovering .. 1 down), the two pats and his weight coming onto it."""
    return keys(u, [(PAT1, 0.0), (PAT1 + 0.13, 0.8), (PAT1 + 0.2, 0.8), (PAT1 + 0.36, 0.05), (PAT2, 0.05), (PAT2 + 0.12, 1.0), (PAT2 + 0.26, 1.0),
                    (PAT2 + 0.34, 0.75), (SHIFT, 0.8), (SHIFT + 0.3, 1.25), (SHIFT + 0.52, 0.9), (SETTLE + 0.2, 1.0)])


def tw(t):
    """Twinsen at a time: his pose, his frame in the cab's (`_root`), his feet and hands put where they are."""
    name, k, n = shot_at(t)
    u = t - mark(name)
    p = dict(smile=0.3, lids=0.12, tail_sway=4.0, tail_lift=0.0, brow_up=0.0, brow_in=0.0, brow_asym=0.0, fear=0.0, mouth_open=0.0, hunch=0.0, lean=3.0,
             knees=0.0, eye_big=1.0, pupil=1.0, lid_tilt=0.0, lids_low=0.0, twist=0.0, head_yaw=0.0, head_pitch=4.0, head_roll=0.0, gaze=(0.0, 0.0),
             cheeks=0.0, shut_curve=0.3, _noblink=1.0, _tail_side=0.0, _float=0.0)
    sole_l, sole_r = vec(0.265, 0, STAND_A[2]), vec(0.465, 0, STAND_A[2] + 0.02)
    turn_l, turn_r, pitch_l, pitch_r = -8.0, 8.0, 0.0, 0.0
    pos = STAND_A.copy(); yaw = 0.0; pitch = 0.0; roll = 0.0
    hl, hr = ('cab', GRIP_L), ('cab', GRIP_R)
    own_feet = None
    if name == 'past':
        ready = keys(u, [(0.3, 0.0), (0.75, 1.0), (DECK + 0.1, 1.0), (DECK + 0.3, 0.0)])
        upto = keys(u, [(0.45, 0.0), (0.8, 1.0), (DECK - 0.12, 1.0), (DECK + 0.04, 0.0)])        # (watching the deck come down to him)
        seen = keys(u, [(DECK - 0.02, 0.0), (DECK + 0.12, 1.0)])
        after = keys(u, [(DECK + 0.03, 0.0), (DECK + 0.22, 1.0), (DECK + 0.5, 0.9)])
        strain = sm(u / 1.5)
        p.update(lean=3 - 3.5 * ready + 5 * after, head_pitch=4 - 16 * upto + 32 * after, head_yaw=-40 * after, head_roll=-8 * after,
                 gaze=(0.35 * after, 0.4 * upto - 0.5 * after), smile=0.3 + 0.3 * ready * (1 - seen) - 0.55 * seen,
                 brow_up=0.35 * ready + 0.9 * seen, brow_asym=0.3 * seen, eye_big=1 + 0.18 * seen, lids=0.12 - 0.08 * seen + F2.blinks(t, mark('past', 0.34)),
                 mouth_open=0.45 * seen, hunch=0.15 * strain - 0.25 * ready + 0.55 * seen, twist=-16 * after, tail_sway=4 + 3 * math.sin(t * 9) * strain)
        hr = ('cab', lerp(GRIP_R, READY_R, ease(ready)))
        pos = STAND_A + vec(0, -0.012 * strain - 0.03 * seen, 0)
    elif name == 'off':
        hit = math.exp(-max(0.0, u - HIT) * 5) if u > HIT else 0.0
        p.update(lean=10 + 6 * hit, head_pitch=24 - 8 * hit, head_yaw=-25, smile=-0.3, brow_up=0.7, brow_in=0.5, lids=0.5 * hit, mouth_open=0.3, hunch=0.8, fear=0.4,
                 tail_lift=0.3)
        pos = STAND_A + vec(0, -0.07 - 0.04 * hit, 0)
    elif name in ('burst', 'hang'):
        if name == 'burst':
            v = u - TB
            fl = 0.45 * sm((v - 0.9) / 1.7)
            th = 58.0 * sm(fl)
            press = math.exp(-max(0.0, v) * 1.6)
            look = sm((v - 1.4) / 1.2)
            p.update(lean=9 * press + 3, head_pitch=18 * press - 6 * look, smile=-0.2 * press + 0.2 * look, brow_up=0.6 + 0.3 * look, brow_in=0.4 * press, lids=0.45 * press + 0.08,
                     mouth_open=0.2 + 0.2 * look, hunch=0.8 * press, tail_lift=0.2 + 0.5 * look, eye_big=1 + 0.15 * look)
            pos = STAND_A + vec(0, -0.08 * press, 0)
            dip = 0.0; grip_l = 1.0
        else:
            # weight comes back slowly: he swings down from the rail over a second and more, his knees take it, he settles
            fall = min(1.0, max(0.0, (u - 1.4) / 1.3))
            fl = keys(u, [(0.0, 0.45), (1.0, 1.0)]) if u < 1.4 else 1.0 - fall
            th = 58.0 * sm(fl) if u < 1.4 else 58.0 * (1 - float(sm(fall)))
            land = u - LAND_H
            dip = (0.105 * math.exp(-land * 3.6) * math.sin(min(math.pi, land * 6.2)) + 0.03 * math.exp(-land * 2.2) * (1 - math.exp(-land * 7))
                   - 0.012 * math.exp(-land * 3.0) * math.sin(land * 8.5) * float(sm(land / 0.5))) if land > 0 else 0.0
            grip_l = 1 - keys(u, [(0.75, 0.0), (1.0, 1.0), (1.6, 1.0), (1.95, 0.0)])
            wonder = keys(u, [(0.0, 0.3), (0.5, 1.0), (1.7, 1.0), (2.5, 0.3), (3.0, 0.6), (3.4, 0.7)])
            bars = keys(u, [(0.85, 0.0), (1.1, 1.0), (1.5, 1.0), (1.75, 0.0)])            # (a look at the gold under his loose hand)
            down = keys(u, [(1.8, 0.0), (2.15, 1.0), (2.75, 1.0), (3.1, 0.15)])             # (at his feet, coming down)
            over = keys(u, [(2.85, 0.0), (3.25, 1.0)])                                      # (and out over the rail: how far down the cloud is)
            p.update(head_pitch=-30 * fl + 26 * down * (1 - 0.5 * fl) + 6 * bars + 12 * over, head_yaw=-24 * fl - 22 * bars - 26 * over,
                     head_roll=-6 * bars - 4 * math.sin(u * 1.7) * fl - 5 * over,
                     gaze=(0.45 * bars + 0.2 * fl + 0.3 * over, 0.25 * bars - 0.5 * down - 0.4 * over), smile=0.15 + 0.6 * wonder * (1 - 0.6 * bars), cheeks=0.5 * wonder, brow_up=0.9 * wonder,
                     brow_asym=0.7 * bars, eye_big=1 + 0.16 * wonder, mouth_open=0.38 * wonder * (1 - 0.5 * down) + 0.1, lids=0.06 + F2.blinks(t, mark('hang', 1.62), mark('hang', 2.9)),
                     tail_lift=0.25 + 0.75 * sm(fl * 1.3) - 0.1 * (1 - sm(fl)), hunch=-0.3 * fl + 0.9 * dip / 0.105, lean=3 + 7 * dip / 0.105 + 4 * over,
                     twist=-8 * over, tail_sway=4 + 10 * math.sin(u * 2.1) * fl)
            pos = STAND_B + vec(0, -dip, 0)
        fr = float_root(th) + vec(0.02 * math.sin(t * 1.3), 0.025 * math.sin(t * 1.9 + 1), 0) * fl
        k_ = 1 - (1 - min(1.0, fl / 0.85)) ** 1.25
        pos = lerp(pos, fr, k_)
        pitch = th
        p['_float'] = fl
        # his legs trail: knees a little bent, the feet drifting, toes down
        a_l = vec(-0.105 - 0.03 * fl, 0.1 + 0.16 * fl + 0.03 * math.sin(t * 2.3), -0.06 * fl + 0.05 * math.sin(t * 1.7 + 1) * fl)
        a_r = vec(0.105 + 0.04 * fl, 0.1 + 0.24 * fl + 0.03 * math.sin(t * 2.0 + 2), 0.08 * fl + 0.05 * math.sin(t * 1.5) * fl)
        own_feet = (a_l, a_r, 34 * sm(fl * 1.5), 42 * sm(fl * 1.5), k_)
        sole_l, sole_r = vec(0.265, 0, STAND_B[2]), vec(0.465, 0, STAND_B[2] + 0.02)
        if name == 'burst':
            sole_l, sole_r = vec(0.265, 0, STAND_A[2]), vec(0.465, 0, STAND_A[2] + 0.02)
        elif grip_l < 1:
            hl = ('cab', lerp(LOOSE_L + np.concatenate([vec(0.03 * math.sin(t * 2.2), 0.03 * math.sin(t * 1.6), 0), np.zeros(8)]), GRIP_L, ease(grip_l)))
    elif name == 'float':
        w = TD - u
        d = sway(u) if w > 0 else 0.0
        sec = -w
        dip = max(0.0, -rest(sec - 0.05)) * 0.5 + (0.06 * math.exp(-sec * 4.5) * math.sin(min(math.pi, sec * 8.0)) if sec > 0 else 0.0)
        near = sm((1.0 - w) / 0.8) if w > 0 else 1.0
        relief = sm((sec - 0.45) / 0.4)
        roll = -3.0 * d
        p.update(head_pitch=20 - 6 * near - 8 * relief, head_roll=-2.5 * d, lean=7 - 3 * relief + 30 * dip, twist=-3 * d, smile=0.1 + 0.3 * relief, brow_up=0.5 + 0.3 * near - 0.4 * relief,
                 brow_in=0.3 * near * (1 - relief), mouth_open=0.12 + 0.15 * near * (1 - relief), hunch=0.3 + 6 * dip - 0.3 * relief, gaze=(0.0, -0.35 + 0.3 * relief),
                 tail_lift=0.18 * (1 - near), tail_sway=4 - 5 * d, lids=0.1 + F2.blinks(t, mark('float', 1.3), mark('float', TD + 0.55)))
        pos = STAND_B + vec(0, -dip, 0)
        sole_l, sole_r = FEET['l0'], FEET['r0']
    elif name in ('step', 'way'):
        sole_l, sole_r = FEET['l0'].copy(), FEET['r0'].copy()
        uw = u
        if name == 'way':
            u = 99.0
        bell = keys(u, [(DING, 0.0), (DING + 0.16, 1.0), (DING + 0.6, 1.0), (DING + 0.95, 0.0)])                   # (a look up at it)
        gatew = keys(u, [(DING + 0.5, 0.0), (DING + 0.8, 1.0), (1.15, 1.0), (1.4, 0.0)])                         # (and at the leaves swinging)
        out = keys(u, [(1.0, 0.0), (1.35, 1.0), (REACH_AT, 1.0), (REACH_AT + 0.3, 0.6), (SHIFT, 0.6), (SHIFT + 0.4, 0.0)])     # (leaning out)
        lr = keys(u, [(1.0, 0.0), (1.24, -1.0), (1.32, -1.0), (1.82, 1.0), (1.9, 1.0), (2.2, 0.0)])            # (left, right)
        down = keys(u, [(1.98, 0.0), (2.3, 1.0), (SHIFT + 0.2, 1.0), (SETTLE + 0.25, 0.75), (SETTLE + 0.55, 0.0)])   # (at the cloud, at his foot)
        reach = keys(u, [(REACH_AT, 0.0), (REACH_AT + 0.42, 1.0)])
        shift = keys(u, [(SHIFT, 0.0), (SHIFT + 0.36, 1.0)])
        swing = keys(u, [(SWING, 0.0), (SWING + 0.4, 1.0)])
        pt = pat(u)
        stood = keys(u, [(SETTLE, 0.0), (SETTLE + 0.4, 1.0)])
        glad = keys(u, [(SETTLE + 0.15, 0.0), (SETTLE + 0.6, 1.0)])
        north = keys(u, [(SETTLE + 0.45, 0.0), (SETTLE + 0.95, 1.0)])                                           # (up the path: to his right)
        wary = keys(u, [(1.8, 0.0), (2.15, 1.0), (SHIFT + 0.3, 1.0), (SETTLE + 0.2, 0.0)])
        # his right foot: lifted out over the sill, hovering, patting, down for good
        lift_r = math.sin(math.pi * reach) * 0.075 if 0 < reach < 1 else 0.0
        sole_r = lerp(FEET['r0'], FEET['r_hover'], ease(reach)) + vec(0, lift_r, 0)
        sole_r = sole_r + (FEET['r_down'] - FEET['r_hover']) * min(pt, 1.0) + vec(0, -0.035 * max(0.0, pt - 1.0) / 0.25, 0)
        pitch_r = 24 * math.sin(math.pi * min(1.0, reach * 1.0)) * (1 - reach) + 18 * reach * (1 - min(1.0, pt)) * (1 - shift)
        # his left: after his weight is on the right, up over the sill and down beside it
        lift_l = math.sin(math.pi * swing) * 0.085 if 0 < swing < 1 else 0.0
        sole_l = lerp(FEET['l0'], FEET['l1'], ease(swing)) + vec(0, lift_l, 0)
        pitch_l = 16 * math.sin(math.pi * swing) if 0 < swing < 1 else 0.0
        land_l = u - (SWING + 0.4)
        give = (0.05 * math.exp(-land_l * 5.0) * math.sin(min(math.pi, land_l * 8.5)) if land_l > 0 else 0.0)     # (the cloud gives under both feet, and springs)
        bounce = 0.03 * math.sin(math.pi * keys(u, [(SETTLE + 0.25, 0.0), (SETTLE + 0.55, 1.0)])) ** 2
        if land_l > 0:
            sole_l = sole_l + vec(0, -0.6 * give, 0); sole_r = sole_r + vec(0, -0.6 * give, 0)
        # his hips: over his left foot and low while he reaches and pats; then across onto the right, and up
        z = lerp(lerp(STAND_B[2], 1.87, ease(reach)), 1.985, ease(shift)) + 0.165 * ease(swing)
        x = lerp(0.36, 0.385, ease(shift)) - 0.02 * ease(swing)
        low = 0.085 * ease(reach) + 0.035 * min(pt, 1.0)
        up_ = keys(u, [(SWING + 0.12, 0.0), (SWING + 0.5, 1.0)])               # (he straightens as the second foot comes down)
        y = lerp(-low, ON_CLOUD, up_) - give - bounce
        pos = vec(x, y, z)
        p.update(head_pitch=4 - 24 * bell * (1 - gatew) + 8 * out + 15 * down - 8 * north, head_yaw=-36 * lr * out * (1 - down) + 46 * north - 14 * gatew * (1 - out),
                 head_roll=-5 * lr * out + 5 * down * (1 - shift), gaze=(0.45 * lr * (1 - down) - 0.4 * north + 0.3 * gatew, 0.4 * bell * (1 - gatew) - 0.75 * down + 0.1 * north),
                 lean=3 + 13 * out + 7 * reach * (1 - shift) + 60 * give - 2 * north, twist=-12 * lr * out * (1 - down) + 18 * north,
                 smile=0.2 + 0.15 * bell - 0.3 * wary + 0.7 * glad, cheeks=0.6 * glad, brow_up=0.7 * bell + 0.5 * out * (1 - wary) + 0.85 * wary * (1 - 0.5 * shift) * (1 - glad) + 0.5 * glad,
                 brow_in=0.7 * wary * (1 - glad), brow_asym=0.0, lid_tilt=-3 * wary * (1 - glad), mouth_open=0.12 * bell + 0.14 * wary + 0.1 * glad,
                 hunch=0.4 * bell * (1 - gatew) + 0.3 * wary + 1.0 * give / 0.05 * 0.6 - 0.2 * glad, eye_big=1 + 0.1 * bell + 0.08 * wary,
                 lids=0.035 + F2.blinks(t, mark('step', 0.92), mark('step', SETTLE + 0.3)), lids_low=0.2 * glad,
                 tail_sway=4 + 12 * lr * out)
        # his hands: off the rail at the bell, up before his chest; out for balance while he tries the cloud; down at his sides
        rt0 = M10.root(pos)
        off = keys(u, [(DING + 0.02, 0.0), (DING + 0.24, 1.0)])
        bal = keys(u, [(REACH_AT - 0.1, 0.0), (REACH_AT + 0.35, 1.0), (SWING + 0.3, 1.0), (SETTLE + 0.45, 0.0)])
        dn = keys(u, [(1.0, 0.0), (1.4, 0.55), (REACH_AT, 0.55), (SETTLE + 0.2, 0.55), (SETTLE + 0.7, 1.0)])
        wob = 0.03 * math.sin(t * 9.0) * bal * (1 - shift) + 0.04 * math.sin(math.pi * shift) * bal
        def free(grip, chest, balance, side_, sgn):
            a = lerp(local_hand(rt0, grip), chest, ease(off))
            a = lerp(a, side_, ease(dn))
            b = balance + np.concatenate([vec(0, sgn * wob + 0.05 * min(pt, 1.0) * (1 - shift), 0), np.zeros(8)])
            return lerp(a, b, ease(bal))
        hl = ('own', free(GRIP_L, CHEST_L, BAL_L, SIDE_L, 1)); hr = ('own', free(GRIP_R, CHEST_R, BAL_R, SIDE_R, -1))
        if name == 'way':
            # (turned up the path, as the game stands him: a cut and the camera's half turn between)
            # He lifts his head to the light, puts his weight on his left foot and sets off for the paving: one step down, the next begun.
            yaw = 40.0
            R0 = M10.root(vec(0, 0, 0), yaw)[:3, :3]
            f, sd = R0[:, 2], R0[:, 0]                       # (ahead of him; to his right)
            base = vec(0.40, ON_CLOUD, 2.20)
            l_a = base - 0.1 * sd - 0.02 * f; r_a = base + 0.1 * sd
            STEP = 0.25
            sh = keys(uw, [(0.1, 0.0), (0.55, 1.0)])
            s1 = keys(uw, [(0.55, 0.0), (WALK1, 1.0)])
            s2 = keys(uw, [(1.32, 0.0), (1.8, 1.0)])
            peel = keys(uw, [(WALK1, 0.0), (1.32, 1.0)])
            sole_r = r_a + f * STEP * ease(s1) + vec(0, 0.06 * math.sin(math.pi * s1), 0)
            sole_l = l_a + f * 2 * STEP * ease(s2) + vec(0, 0.06 * math.sin(math.pi * s2), 0)
            pitch_r = 16 * math.sin(math.pi * min(1.0, s1 * 1.7)) - 9 * math.sin(math.pi * max(0.0, (s1 - 0.6) / 0.4))
            pitch_l = 20 * peel * (1 - s2) + 14 * math.sin(math.pi * s2) - 9 * math.sin(math.pi * max(0.0, (s2 - 0.6) / 0.4))
            xw = max(0.0, uw - 0.55)
            d = 0.42 * xw * xw / (xw + 0.35)
            side = -0.05 * sh * (1 - float(sm((uw - 0.85) / 0.5))) + 0.045 * float(sm((uw - 0.9) / 0.45)) * (1 - float(sm((uw - 1.5) / 0.5)))
            give_w = 0.01 * math.exp(-max(0.0, uw - WALK1) * 5) * math.sin(min(math.pi, max(0.0, uw - WALK1) * 9))
            pos = base + f * d + sd * side + vec(0, -0.04 * float(sm((uw - 0.3) / 0.5)) - give_w, 0)
            if uw > WALK1:
                sole_r = sole_r + vec(0, -0.4 * give_w, 0)
            turn_l, turn_r = -8.0, 8.0
            up_ = float(sm((uw - 0.05) / 0.55))
            p.update(head_yaw=20.0 + 12 * up_, twist=6.0 - 5 * ease(s1) + 8 * ease(s2), head_pitch=-5.0 - 11 * up_, lean=3 + 5 * float(sm((uw - 0.45) / 0.5)),
                     brow_up=0.5 + 0.3 * up_, smile=0.9, lids=0.06, mouth_open=0.1 + 0.12 * up_)
            arm = 0.07 * (ease(s1) - 1.7 * ease(s2))
            hl = ('own', SIDE_L + np.concatenate([vec(0, 0, arm), np.zeros(8)])); hr = ('own', SIDE_R + np.concatenate([vec(0, 0, -arm), np.zeros(8)]))
    rt = M10.root(pos, yaw, pitch, roll)
    p['_root'] = rt
    if own_feet is not None:
        a_l, a_r, pl_, pr_, k_ = own_feet
        q = {}
        M10.set_foot(q, 'l', rt, sole_l, turn_l, 0.0); M10.set_foot(q, 'r', rt, sole_r, turn_r, 0.0)
        M10.set_foot_own(p, 'l', lerp(q['ank_l'], a_l, k_), pl_ * k_, turn_l)
        M10.set_foot_own(p, 'r', lerp(q['ank_r'], a_r, k_), pr_ * k_, turn_r)
    else:
        M10.set_foot(p, 'l', rt, sole_l, turn_l, pitch_l); M10.set_foot(p, 'r', rt, sole_r, turn_r, pitch_r)
    for key, (kind, st) in (('hand_l', hl), ('hand_r', hr)):
        if kind == 'cab':
            M10.set_hand(p, key, rt, st)
        else:
            F2.set_hand(p, key, st)
    p['_soles'] = (sole_l, sole_r)
    return p


TAIL_KEYS = ('head_yaw', 'head_pitch', 'head_roll', 'tail_lift', 'tail_sway')


def twinsen_alive(t):
    """His pose with what moves of itself: the head's turns eased and settling, a breath, his pony tail following through."""
    H = F2.Hist(tw, t)
    now = H.now
    p = dict(now)
    for k_, f in (('head_yaw', 2.8), ('head_pitch', 3.2), ('head_roll', 2.8)):
        p[k_] = H.f(k_, f, 0.55)
    br = math.sin(2 * math.pi * t / 3.4 + 1.7)
    p['hunch'] = p['hunch'] + 0.06 * br
    p['head_pitch'] += 1.0 * br
    p['tail_lift'] = min(1.15, H.f('tail_lift', 2.4, 0.3))
    soft = 1 - min(1.0, max(0.0, p['tail_lift']))
    p['tail_sway'] = H.f('tail_sway', 1.6, 0.3) + soft * max(-24.0, min(24.0, 1.5 * H.lag('head_roll', 1.6, 0.3)))
    p['tail_turn'] = 55.0 + soft * max(-24.0, min(24.0, 0.9 * H.lag('head_yaw', 1.6, 0.3)))
    p['tail_nod'] = soft * (max(-22.0, min(22.0, 1.4 * H.lag('head_pitch', 1.8, 0.3))) + 2.5 * math.sin(t * 2.6))
    back = max(0.0, -p['head_pitch'])
    p['tail_nod'] += min(34.0, 1.05 * back) * soft
    side = max(min(1.0, back / 18.0), p.pop('_tail_side', 0.0))
    p['tail_turn'] = lerp(p['tail_turn'], F8.TAIL_SIDE, ease(side))
    p.pop('_noblink', None)
    return p


# ---------------------------------------------------------------- the light
SUN_DIR = F8.SUN_DIR
lin = F8.lin
SKY_ZEN, SKY_HOR = (92, 158, 236), (214, 226, 240)       # the cloud's sky: the game's clear blue, paler and a little warm along the horizon
CLOUD_SUN = np.array([1.05, 1.0, 0.9])                   # the cloud in the low sun, in its own shade (the game's blue-lilac), far off
CLOUD_SHADE = np.array([0.56, 0.62, 0.90])
CLOUD_FAR = np.array([0.90, 0.90, 0.93])
HAZE = np.array([0.99, 0.91, 0.78])                        # the evening's gold along the horizon
SKY_TOP, SKY_LOW = np.array([0.34, 0.60, 0.93]), np.array([0.74, 0.85, 0.95])


def light_cloud(s):
    s.set_night(cover=0.0, stars=0.0, amb_add=(0.075, 0.085, 0.12))       # (the cloud's own light back up at what stands on it)
    s.zenith = lin(SKY_ZEN) * 1.45; s.horizon = lin(SKY_HOR) * 1.25; s.fog_col = lin((255, 232, 200)) * 1.2
    s.fog_density = 0.0
    s.sea = 0
    s.sun_dir = SUN_DIR; s.sun_col = vec(2.75, 2.3, 1.75)
    s.exposure = 0.62


# ---------------------------------------------------------------- a frame's scene
def frame(i, size=(640, 360), ss=1):
    name, k, n = shot_of(i)
    t = i / FPS
    u = k / FPS
    L = n / FPS
    s = Scene(size[0], size[1], ss)
    M.materials(s); M2.materials(s); M3.materials(s); M8.materials(s); S10.materials(s)
    s.time = t
    files = S10.build(ASSETS)
    c = cab(t)
    y = c['y']; cm = c['m']
    plat = c['world'] == 'plat'
    if plat:
        F8.light(s, 'U', 0.0, y, [])
        s.mesh(files['tower'], np.eye(4), smooth_deg=50, spec=0.25, shin=30)
        s.mesh(files['head2'], np.eye(4), smooth_deg=50, spec=0.2, shin=24)
        dm = drum(u) if name == 'off' else T(0, S8.SHEAVE_Y, S8.DRUM_Z) @ Rx(math.degrees((y - TOP) / S8.DRUM_R))
        if name == 'off' or y < 32.4:          # ('past' runs on a moment past where the roof meets the drum: the blow is the next shot's)
            s.mesh(files['drum'], dm, smooth_deg=50, spec=0.4, shin=40)
            s.mesh(files['axle'], dm, smooth_deg=50, spec=0.4, shin=40)
        S10.teal_cab(s, files, cm)
        if not (name == 'off' and u >= HIT):
            for sx in (-0.3, 0.3):
                a = (cm @ np.array([sx, CAB_H, 0, 1.0]))[:3]
                if a[1] < S8.SHEAVE_Y - 0.1:
                    s.capsule('cables', 'cable', a, (sx, S8.SHEAVE_Y, 0.0), 0.022)
        else:
            # (the cables, parted: two ends whipping from the roof)
            v = u - HIT
            for sx in (-0.3, 0.3):
                a = (cm @ np.array([sx, CAB_H, 0, 1.0]))[:3]
                prev = a
                for j in range(1, 6):
                    q = a + vec(sx * 0.6 * j * 0.3 + 0.25 * math.sin(v * 31 + j * 1.3 + sx * 5), -0.5 * j * (0.4 + 0.6 * min(1.0, v * 4)), -0.2 * j + 0.25 * math.sin(v * 23 + j))
                    s.capsule('cables', 'cable', prev, q, 0.022)
                    prev = q
    else:
        light_cloud(s)
        S10.cloud_top_set(s, files)
        if c['show']:
            S10.gold_cab(s, files, cm, c['gate'])
    # Twinsen
    tp = twinsen_alive(t)
    rt = tp.pop('_root'); soles = tp.pop('_soles'); fl = tp.pop('_float')
    head = (cm @ rt @ np.array([0, 1.05, 0, 1.0]))[:3]
    if c['show']:
        with s.push(cm @ rt):
            out = M10.twinsen(s, tp)
        head = out.get('head', head)
    C = lambda x, yy, z: (cm @ np.array([x, yy, z, 1.0]))[:3]                 # (a place in the cab)
    Cy = lambda x, yy, z: vec(x, y + yy, z)                                   # (a place level with the cab, not swinging with it)
    fx = dict(burst=None, land=None, ring=0.0, nest=0.0, dents=[], shadows=[])
    if name == 'past':
        e = Cy(*keys(u, [(0.0, vec(-0.5, 1.0, 3.65)), (L, vec(-0.36, 0.98, 3.4))]))
        s.look(e, vec(head[0] - 0.12, head[1] - 0.07, head[2]), 37)
    elif name == 'off':
        e = keys(u, [(0.0, vec(-13.5, TOP + 1.4, 18.5)), (L, vec(-13.2, TOP + 1.7, 18.2))])
        shake = 0.22 * math.exp(-max(0.0, u - HIT) * 7) * math.sin((u - HIT) * 55) if u > HIT else 0.0
        tg = keys(u, [(0.0, vec(0, TOP + 3.6, 0)), (HIT + 0.05, vec(0, TOP + 5.2, 0)), (HIT + 0.55, vec(0, TOP + 12.5, 0)), (L, vec(0, TOP + 22.0, 0))])
        s.look(e, tg + vec(0, shake, 0), 46)
    elif name == 'burst':
        v = u - TB
        e = keys(u, [(0.0, vec(-12.6, 6.6, 11.6)), (L, vec(-12.0, 6.2, 11.0))])
        tg = keys(u, [(0.0, vec(2.6, 0.6, 2.2)), (TB + 0.15, vec(2.0, 1.0, 1.8)), (TB + 1.3, vec(1.0, 5.6, 1.0)), (L, vec(0.4, 7.3, 0.6))])
        s.look(e, tg, 48)
        fx['burst'] = v
        if c['show']:
            fx['shadows'].append((vec(0, y + 1.3, 0), 2.6, 0.5))
    elif name == 'hang':
        e = Cy(*keys(u, [(0.0, vec(-2.3, 0.95, 3.5)), (L, vec(-2.05, 1.0, 3.4))]))
        tgt = keys(u, [(0.0, vec(0.32, 1.02, 1.5)), (0.7, vec(0.3, 1.1, 1.4)), (1.6, vec(0.3, 1.1, 1.4)), (2.6, vec(0.34, 0.8, 1.6)), (L, vec(0.34, 0.84, 1.6))])
        s.look(e, Cy(*tgt), keys(u, [(0.0, 44.0), (L, 42.0)]))
        s.lamp(e + vec(-0.3, 0.3, 0.2), vec(1.0, 0.92, 0.8) * 0.5, radius=0.25, rng=2.6, shadow=False)
        fx['shadows'].append((vec(0, y + 1.3, 0), 2.6, 0.3))
    elif name == 'float':
        e = keys(u, [(0.0, vec(-7.6, 1.5, 9.4)), (L, vec(-7.2, 1.35, 9.0))])
        tg = keys(u, [(0.0, vec(0.3, 4.3, 0.6)), (TD - 0.4, vec(0.3, 1.5, 0.8)), (L, vec(0.3, 1.35, 0.9))])
        s.look(e, tg, 44)
        sec = u - TD
        fx['land'] = sec; fx['ring'] = float(sm(sec / 0.9)) if sec > 0 else 0.0
        fx['cab'] = (cm[:3, 3].copy(), y)
        fx['shadows'].append((cm[:3, 3] + vec(0, 1.3, 0), 2.6, 0.55 * float(sm(1 - (y - 0.03) / 7.0)) + 0.1))
    elif name == 'step':
        e = keys(u, [(0.0, vec(-2.5, 1.05, 4.35)), (REACH_AT, vec(-2.45, 1.0, 4.2)), (L, vec(-2.3, 0.98, 4.1))])
        tg = keys(u, [(0.0, vec(0.3, 0.8, 1.9)), (REACH_AT, vec(0.34, 0.62, 1.95)), (SHIFT, vec(0.36, 0.55, 2.02)), (L, vec(0.38, 0.62, 2.08))])
        s.look(e, tg, keys(u, [(0.0, 40.0), (REACH_AT + 0.3, 36.0), (L, 36.0)]))
        s.lamp(e + vec(0.2, 0.5, 0.3), vec(1.0, 0.94, 0.84) * 0.42, radius=0.3, rng=3.2, shadow=False)
    elif name == 'way':
        e = keys(u, [(0.0, vec(-8.4, 4.9, 3.3)), (L, vec(-8.9, 5.2, 3.3))])
        s.look(e, vec(4.2, 0.9, 3.5), 40)
    if name in ('step', 'way'):
        fx['ring'] = 1.0
        fx['shadows'].append((vec(0, 1.3, 0), 2.6, 0.62))
        fx['shadows'].append((head - vec(0, 0.45, 0), 0.34, 0.5))
        # the dents his feet make: where a sole is at the cloud's top or under it
        for sole in soles:
            w = (cm @ np.array([sole[0], sole[1], sole[2], 1.0]))[:3]
            if w[2] > CAB_Z + 0.14 and w[1] < 0.03:
                fx['dents'].append((w[0], w[2] + 0.05, max(0.0, 0.012 - w[1]) + 0.004, 0.2))
    cam = os.environ.get('LIFTFILM_CAM')            # (to look at something close up: eye and target in the cab's frame, the angle)
    if cam:
        v_ = [float(q) for q in cam.split(',')]
        s.look(C(*v_[0:3]), C(*v_[3:6]), v_[6])
    fade = 1.0
    if i < 5:
        fade = (i + 1) / 6.0
    if i > TOTAL - 1 - 8:
        fade = min(fade, max(0.0, (TOTAL - 1 - i) / 8.0))
    s.post_info = dict(name=name, t=t, u=u, y=y, fade=fade, plat=plat, fx=fx, cab=cm, show=c['show'])
    return s


# ---------------------------------------------------------------- the cloud (drawn over the rendered picture, as the lift films' gas is)
SEA = -8.6                    # the sea of cloud tops round the cloud's foot
RES = 0.035                   # the cloud's top is worked out on a grid this fine (metres), once, and looked up from it
BOX = (-22.0, 33.0, -19.0, 28.0)      # ... over this much of the world (x0, x1, z0, z1): the cloud and its sides down into the sea
SEA_TILE, SEA_N = 112.0, 1024         # the sea of cloud tops: one tile of it, this many metres across
_CLOUD = {}
_CLOUD_LOCK = __import__('threading').Lock()
CLOUD_VERSION = 8            # (bump when _island changes: its grid is kept in the work folder)


def _island():
    """The cloud's top as it lies when nothing touches it, on the grid: its height, the height the light is worked out from (the
    game paints its flat top as if it billowed more), how deep in a crease each place is (0 .. 1 on a top), and what the film's
    changes to it need (the small billows, how far out past the rim a place is). The head of a cumulus tower: an oval top where
    he walks, all but flat (it billows a hand's breadth, flatter along the paving and round the lift), round shoulders falling
    away to the sea of cloud tops."""
    if 'done' in _CLOUD:
        return _CLOUD
    with _CLOUD_LOCK:                 # (frames are drawn several at a time: one of them makes it)
        return _island_make()


def _island_make():
    if 'done' in _CLOUD:
        return _CLOUD
    keep = os.path.join(WORK, 'cloud10_v%d.npz' % CLOUD_VERSION)
    if os.path.exists(keep):
        try:
            with np.load(keep) as d:
                got = {k: d[k] for k in d.files}
            _CLOUD.update(got); _CLOUD['done'] = True
            return _CLOUD
        except Exception:
            pass
    A = F8.billows(512, 4); B = F8.billows(512, 9)
    tex2 = F8.tex2
    xs = np.arange(BOX[0], BOX[1], RES, dtype=np.float32); zs = np.arange(BOX[2], BOX[3], RES, dtype=np.float32)
    x, z = np.meshgrid(xs, zs, indexing='ij')
    dx = (x - S10.MID[0]) / S10.RAD[0]; dz = (z - S10.MID[1]) / S10.RAD[1]
    ang = np.arctan2(dz, dx)
    wob = 1 + 0.045 * np.sin(3 * ang + 0.7) + 0.035 * np.sin(5 * ang + 2.1) + 0.02 * np.sin(8 * ang + 0.3)
    r = np.sqrt(dx * dx + dz * dz) / wob
    out = (r - 1) * 10.5
    # (the billows' fields are made on a square lattice, and it shows as rows of them: each is looked up turned its own way, at
    # places pushed about by a slow noise)
    # (pushed smoothly, by slow waves: a noise's own fine grain would roughen them)
    # (... and gently: where the push changes as fast as the place itself, the billows are drawn out into combs)
    wx = x + 0.6 * np.sin(z * 0.37 + 1.0) + 0.38 * np.sin(x * 0.21 + z * 0.53 + 2.0) + 0.11 * np.sin(z * 1.3 + x * 0.6)
    wz = z + 0.6 * np.sin(x * 0.41 + 0.5) + 0.38 * np.sin(x * 0.57 - z * 0.19 + 4.0) + 0.11 * np.sin(x * 1.1 - z * 0.7 + 1.0)

    def turned(deg):
        c_, s_ = math.cos(math.radians(deg)), math.sin(math.radians(deg))
        return wx * c_ + wz * s_, wz * c_ - wx * s_
    ax_, az_ = turned(23.0); bx_, bz_ = turned(52.0); cx_, cz_ = turned(74.0)
    b1 = tex2(A, ax_ / 9.0, az_ / 9.0 + 0.13)
    b2 = tex2(B, bx_ / 3.1 + 0.3, bz_ / 3.1)
    b3 = tex2(B, cx_ / 1.15 + 0.7, cz_ / 1.15 + 0.2)
    del wx, wz, ax_, az_, bx_, bz_, cx_, cz_
    az = np.abs(z - S10.PATH_Z)
    along = sm((x - (S10.PATH_X0 - 0.9)) / 0.9) * sm((S10.PATH_X1 + 3.2 - x) / 1.2)
    onpath = 1 - (1 - sm((az - (S10.PATH_HALF + 0.15)) / 1.3)) * along
    rc = np.sqrt(x * x + z * z)
    loose = np.minimum(onpath, sm((rc - 2.7) / 1.6))
    inner = sm(-out / 1.6)
    top = (0.22 * (b1 - 0.42) + 0.08 * (b2 - 0.5)) * loose * inner
    lap = 0.085 * b3 * np.exp(-((az - (S10.PATH_HALF + 0.12)) / 0.2) ** 2) * along                    # the cloud lapping over the paving's edges
    rim = 0.2 * sm((b2 - 0.3) / 0.5) * np.exp(-((r - 0.9) / 0.13) ** 2)                             # loose puffs along the rim
    shoulder = np.where(out < 3.2, 0.10 * out * out, 0.10 * 3.2 ** 2 + (out - 3.2) * 1.25)
    side = -shoulder + (2.0 * (b1 - 0.2) + 1.0 * b2) * sm((out - 0.5) / 6.5)       # (the billows grow down the shoulder: none makes a shelf at the top's edge)
    side = np.where(side > 0, 0.3 * np.tanh(side / 0.3), side)          # (none stands over the top: the rim is a low round lip)
    isl = np.where(out <= 0, top + lap, side) + rim
    pt = (0.8 * (b1 - 0.45) + 0.45 * (b2 - 0.5) + 0.1 * (b3 - 0.5)) * (0.3 + 0.7 * loose) * inner
    crease = np.where(out <= 0, np.clip(0.55 + 1.9 * (0.55 * (b2 - 0.5) + 0.45 * (b1 - 0.45)), 0, 1), np.clip(0.35 + 0.9 * b2 + 0.4 * (b1 - 0.4), 0, 1))
    _CLOUD.update(isl=isl.astype(np.float32), pt=pt.astype(np.float32), crease=crease.astype(np.float32), b3=b3.astype(np.float32), rc=rc.astype(np.float32),
                  x=xs, z=zs)
    # the sea: three fields of billows, one tile
    n = SEA_N
    u = (np.arange(n, dtype=np.float32) + 0.5) / n * SEA_TILE
    sx, sz = np.meshgrid(u, u, indexing='ij')
    # (turned and pushed about as the cloud's own are, in whole numbers of the tile so that it still repeats)
    T = SEA_TILE
    k_ = 2 * math.pi / T
    qx = sx + 1.6 * np.sin(3 * k_ * sz + 1.0) + 0.9 * np.sin(k_ * (2 * sx + 5 * sz) + 2.0) + 0.4 * np.sin(k_ * (4 * sx + 8 * sz))
    qz = sz + 1.6 * np.sin(3 * k_ * sx + 0.5) + 0.9 * np.sin(k_ * (5 * sx - 2 * sz) + 4.0) + 0.4 * np.sin(k_ * (8 * sx - 4 * sz) + 1.0)
    hs_ = np.clip((0.54 * tex2(A, (qx + qz) / T, (qz - qx) / T) + 0.29 * tex2(B, (2 * qx + qz) / T + 0.3, (2 * qz - qx) / T)
                   + 0.17 * tex2(B, (5 * qx + 6 * qz) / T + 0.7, (5 * qz - 6 * qx) / T + 0.2) - 0.24) / 0.70, 0, 1)
    _CLOUD['sea'] = (SEA + 3.3 * (0.5 * hs_ + 0.5 * hs_ * hs_ * (3 - 2 * hs_))).astype(np.float32)
    _CLOUD['sea_c'] = (hs_ ** 0.9).astype(np.float32)
    # (the sea under the cloud's own grid, so that one look there gives the higher of the two)
    fu = (x * (n / SEA_TILE)) % n; fv = (z * (n / SEA_TILE)) % n
    _CLOUD['seag'] = _wrap(_CLOUD['sea'], fu, fv); seac = _wrap(_CLOUD['sea_c'], fu, fv)
    top_ = _CLOUD['isl'] >= _CLOUD['seag']
    _CLOUD['h0'] = np.maximum(_CLOUD['isl'], _CLOUD['seag']); _CLOUD['p0'] = np.where(top_, _CLOUD['isl'] + _CLOUD['pt'], _CLOUD['seag'])
    _CLOUD['c0'] = np.where(top_, _CLOUD['crease'], seac).astype(np.float32)
    tmp = keep[:-4] + '.%d.npz' % os.getpid()
    np.savez(tmp, **_CLOUD)
    os.replace(tmp, keep)
    _CLOUD['done'] = True
    return _CLOUD


def _wrap(tile, fu, fv):
    """A tile's value between its points (fu, fv: places in its steps, anywhere: it repeats)."""
    n = tile.shape[0]
    i0 = np.floor(fu).astype(np.int32); j0 = np.floor(fv).astype(np.int32)
    a = (fu - i0).astype(np.float32); b = (fv - j0).astype(np.float32)
    i0 %= n; j0 %= n; i1 = (i0 + 1) % n; j1 = (j0 + 1) % n
    return (tile[i0, j0] * (1 - a) + tile[i1, j0] * a) * (1 - b) + (tile[i0, j1] * (1 - a) + tile[i1, j1] * a) * b


def cloud_now(fx):
    """The cloud's top this frame, on the grid (the sea's where that is higher): what the cab does to it (the burst, the landing,
    the ring squeezed out round its foot) and his feet's dents. Returns (height, the height the light is worked out from, how
    deep in a crease)."""
    if '_grid' in fx:
        return fx['_grid']
    G = _island()
    if not (fx.get('ring', 0.0) > 0 or fx.get('burst') is not None or fx.get('land') is not None or fx.get('dents')):
        fx['_grid'] = (G['h0'], G['p0'], G['c0'])
        return fx['_grid']
    isl = G['isl']
    # (all of it happens within a few metres of the cab: that much of the grid)
    i0, i1 = np.searchsorted(G['x'], (-9.0, 9.0)); j0, j1 = np.searchsorted(G['z'], (-9.0, 9.0))
    isl = isl.copy()
    w = isl[i0:i1, j0:j1]
    x = G['x'][i0:i1, None]; z = G['z'][None, j0:j1]
    rc = G['rc'][i0:i1, j0:j1]; b3 = G['b3'][i0:i1, j0:j1]
    edge = sm((8.6 - rc) / 1.5)                    # (nothing at this piece's edge)
    add = np.zeros_like(w)
    if fx.get('ring', 0.0) > 0:
        ox_ = np.abs(x) - (CAB_X + 0.1); oz_ = np.abs(z) - (CAB_Z + 0.1)
        dbox = np.sqrt(np.clip(ox_, 0, None) ** 2 + np.clip(oz_, 0, None) ** 2) + np.minimum(np.maximum(ox_, oz_), 0)      # (how far outside the cab's plinth)
        door = sm((z - 1.55) / 0.5) * sm((1.5 - np.abs(x)) / 0.35)
        add += fx['ring'] * ((0.13 + 0.15 * b3) * np.exp(-((dbox - 0.42) / 0.4) ** 2) * (1 - door) - 0.3 * sm(-dbox / 0.15 + 0.4))        # (a low round roll: a narrow one stands up in points)
    v = fx.get('burst')
    if v is not None and v > -0.75:
        if v < 0:
            sw = float(sm(1 + v / 0.75))
            add += 1.7 * sw * sw * np.exp(-(rc / 2.5) ** 2) * (1 + 0.05 * math.sin(v * 46))
        else:
            torn = min(1.0, v / 0.1)
            ang = np.arctan2(z, x)
            lobes = 1 + 0.38 * np.sin(3 * ang + 1.0) + 0.27 * np.sin(5 * ang + 2.6) + 0.18 * np.sin(8 * ang + 0.4)
            rim_r = 2.5 + 1.5 * (1 - math.exp(-v / 0.6))
            clear = 1 - sm((x - (S10.PATH_X0 - 0.9)) / 0.6) * (1 - sm((np.abs(z - S10.PATH_Z) - (S10.PATH_HALF + 0.15)) / 0.8))      # (not under the paving)
            shut = float(sm((v - 0.7) / 1.4))
            add += 1.7 * (1 - torn) * np.exp(-(rc / 2.5) ** 2) \
                + 1.45 * torn * math.exp(-v * 1.15) * np.exp(-((rc - rim_r * (0.9 + 0.1 * lobes)) / (1.25 + 0.3 * v)) ** 2) * (0.85 + 0.2 * b3) * (0.6 + 0.4 * lobes) \
                - 4.2 * torn * (1 - shut) * np.exp(-(rc / 2.1) ** 2) * clear \
                + 0.32 * float(sm((v - 1.5) / 0.9)) * np.exp(-(rc / 2.5) ** 2) * (0.7 + 0.5 * b3)
    sec = fx.get('land')
    if sec is not None:
        if sec <= 0:
            # (the hollow the burst left, all but closed; the cab's cushion of air pressing it as it nears)
            cx, cy = fx['cab']
            near = float(sm(1 - (cy - F_REST) / 1.6))
            add += -0.22 * np.exp(-(rc / 2.4) ** 2) - 0.2 * near * np.exp(-(((x - cx[0]) ** 2 + (z - cx[2]) ** 2) / 2.3 ** 2))
        else:
            add += -(0.22 * math.exp(-sec * 2.2) - 1.6 * rest(sec)) * np.exp(-(rc / 2.5) ** 2) \
                + 0.3 * math.exp(-sec * 1.5) * np.exp(-((rc - (2.6 + 2.4 * (1 - math.exp(-sec / 0.7)))) / 0.6) ** 2)
    for (px, pz, dep_, rad) in fx.get('dents', ()):
        dd = ((x - px) ** 2 + ((z - pz) / 1.25) ** 2) / (rad * rad)
        add += -dep_ * np.exp(-dd) + 0.3 * dep_ * np.exp(-((np.sqrt(dd) - 1.5) / 0.5) ** 2)
    w += (add * edge).astype(np.float32)
    h = G['h0'].copy(); hp = G['p0'].copy()
    sg = G['seag'][i0:i1, j0:j1]
    h[i0:i1, j0:j1] = np.maximum(w, sg); hp[i0:i1, j0:j1] = np.where(w >= sg, w + G['pt'][i0:i1, j0:j1], sg)
    fx['_grid'] = (h, hp, G['c0'])
    return fx['_grid']


def _look(grid, fi, fj):
    """A grid's value between its points (fi, fj: places in grid steps, inside it)."""
    i0 = np.floor(fi).astype(np.int32); j0 = np.floor(fj).astype(np.int32)
    a = (fi - i0).astype(np.float32); b = (fj - j0).astype(np.float32)
    g00 = grid[i0, j0]; g10 = grid[i0 + 1, j0]; g01 = grid[i0, j0 + 1]; g11 = grid[i0 + 1, j0 + 1]
    return (g00 * (1 - a) + g10 * a) * (1 - b) + (g01 * (1 - a) + g11 * a) * b


def cloud_h(x, z, t, fx, paint=False):
    """The cloud's top at places x, z (arrays): the cloud's own where it stands over the sea of cloud tops round it, else the
    sea's. paint: also the height the light is worked out from and how deep in a crease each place is."""
    G = _island()
    gh, gp, gc = cloud_now(fx)
    x = np.asarray(x, np.float32); z = np.asarray(z, np.float32)
    fi = (x - BOX[0]) * (1 / RES); fj = (z - BOX[2]) * (1 / RES)
    ins = (fi >= 0) & (fi < gh.shape[0] - 1.001) & (fj >= 0) & (fj < gh.shape[1] - 1.001)
    out_ = ~ins
    h = np.empty(x.shape, np.float32)
    k = SEA_N / SEA_TILE
    if out_.any():
        fu = x[out_] * k; fv = z[out_] * k
        h[out_] = _wrap(G['sea'], fu, fv)
    if not paint:
        if ins.any():
            h[ins] = _look(gh, fi[ins], fj[ins])
        return h
    hp = h.copy(); crease = np.empty(x.shape, np.float32)
    if out_.any():
        crease[out_] = _wrap(G['sea_c'], fu, fv)
    if ins.any():
        a, b = fi[ins], fj[ins]
        h[ins] = _look(gh, a, b); hp[ins] = _look(gp, a, b); crease[ins] = _look(gc, a, b)
    return h, hp, crease


def cloud_layer(o, D, dep, t, fx, yt=1.0):
    """The cloud as a body: its top marched a ray at a time at the picture's own size -- finely through the height its own top
    lies in, then on down to the sea -- the place between two steps halved down; a ray that only passes close over a billow
    takes a little of it (no hard edge against the sky). Returns (colour, how much of each pixel it covers, how far off it is)."""
    H, W = dep.shape
    dyf = D[..., 1].astype(np.float64); dysf = np.where(np.abs(dyf) < 1e-5, 1e-5, dyf)
    YT = yt; YM = -0.7; YB = SEA - 0.6
    ta = (YT - o[1]) / dysf; tb = (YB - o[1]) / dysf
    FAR = 520.0
    t0f = np.maximum(np.minimum(ta, tb), 0.0); t1f = np.minimum(np.maximum(ta, tb), FAR)
    idx = np.nonzero(((t1f > t0f + 1e-4) & (dep > t0f)).ravel())[0]
    col = np.zeros((H * W, 3), np.float32); cov = np.zeros(H * W, np.float32); thf = np.full(H * W, 1e9, np.float32)
    if len(idx):
        f32 = np.float32
        dx = D[..., 0].ravel()[idx].astype(f32); dy = dyf.ravel()[idx].astype(f32); dz = D[..., 2].ravel()[idx].astype(f32)
        dys = dysf.ravel()[idx].astype(f32); t0 = t0f.ravel()[idx].astype(f32); t1 = t1f.ravel()[idx].astype(f32)
        o = np.asarray(o, f32)
        tm = np.clip((YM - o[1]) / dys, t0, t1)
        tm = np.where(dy < 0, tm, t1) if o[1] > YM else np.where(dy > 0, np.minimum(tm, t1), t0)
        m = len(idx)
        hit = np.zeros(m, bool); lo = np.zeros(m, f32); hi = np.zeros(m, f32)
        prev_t = t0.copy()
        gmin = np.full(m, 1e9, f32); tmin = t0.copy()
        N1, N2 = 52, 34
        fr = [(0, (k / N1) ** 1.5) for k in range(N1 + 1)] + [(1, (k / N2) ** 1.7) for k in range(1, N2 + 1)]
        act = np.arange(m)                      # (the rays still looking for the cloud: one that has met it is done)
        for seg, f_ in fr:
            tt = (t0[act] + (tm[act] - t0[act]) * f32(f_)) if seg == 0 else (tm[act] + (t1[act] - tm[act]) * f32(f_))
            g = o[1] + dy[act] * tt - cloud_h(o[0] + dx[act] * tt, o[2] + dz[act] * tt, t, fx)
            new = g < 0
            rel = g / (f32(0.02) + f32(0.006) * tt)
            upd = ~new & (rel < gmin[act])
            ua = act[upd]; gmin[ua] = rel[upd]; tmin[ua] = tt[upd]
            if new.any():
                na = act[new]
                lo[na] = prev_t[na]; hi[na] = tt[new]; hit[na] = True
                prev_t[act[~new]] = tt[~new]
                act = act[~new]
                if not len(act):
                    break
            else:
                prev_t[act] = tt
        th = hi.copy()
        hh = np.nonzero(hit)[0]
        lo_ = lo[hh]; hi_ = hi[hh]
        for _ in range(7):
            md = f32(0.5) * (lo_ + hi_)
            g = o[1] + dy[hh] * md - cloud_h(o[0] + dx[hh] * md, o[2] + dz[hh] * md, t, fx)
            lo_ = np.where(g < 0, lo_, md); hi_ = np.where(g < 0, md, hi_)
        th[hh] = f32(0.5) * (lo_ + hi_)
        far_hit = ~hit & (dy < 0) & (t1 >= FAR - 1.0)
        th = np.where(far_hit, np.minimum((SEA + 1.6 - o[1]) / dys, 4000.0), th)
        soft = ~hit & ~far_hit & (gmin < 1.0)
        th = np.where(soft, tmin, th)
        cv = np.where(hit | far_hit, 1.0, np.where(soft, (1 - np.clip(gmin, 0, 1)) ** 2, 0.0))
        keep = cv > 0
        idx = idx[keep]; th = th[keep]; cv = cv[keep]; dx = dx[keep]; dy = dy[keep]; dz = dz[keep]
        x = o[0] + dx * th; z = o[2] + dz * th
        e = 0.07 + th * 0.008
        h0, p0, crease = cloud_h(x, z, t, fx, True)
        _, px_, _ = cloud_h(x + e, z, t, fx, True); _, pz_, _ = cloud_h(x, z + e, t, fx, True)
        n = np.stack([-(px_ - p0) / e, np.ones_like(h0), -(pz_ - p0) / e], -1)
        n /= np.linalg.norm(n, axis=1, keepdims=True)
        ndl = np.clip(n @ SUN_DIR, -1, 1)
        sh = np.ones_like(h0)
        for d_ in (0.6, 1.5, 3.5, 7.0, 12.0):        # (is the way to the sun clear of the next billow?)
            sh = np.minimum(sh, np.clip((h0 + SUN_DIR[1] * d_ + 0.3 - cloud_h(x + SUN_DIR[0] * d_, z + SUN_DIR[2] * d_, t, fx)) / 1.6, 0, 1))
        # what stands on the cloud shades it: soft round shadows (the cab's, his)
        for (c0, rad, strength) in fx.get('shadows', ()):
            P = np.stack([x, h0, z], -1).astype(np.float64) - c0[None, :]
            along = np.clip(P @ -SUN_DIR, 0, None)
            dist = np.linalg.norm(P + along[:, None] * SUN_DIR[None, :], axis=1)
            sh = sh * (1 - strength * sm(1.15 - dist / rad) * np.exp(-along / 30.0))
        lit = np.clip((ndl - SUN_DIR[1]) * 1.7 + 0.6, 0, 1) * (0.3 + 0.7 * sh)
        c = (CLOUD_SHADE + (CLOUD_SUN - CLOUD_SHADE) * lit[:, None]) * (0.74 + 0.26 * crease)[:, None]
        soft_far = np.clip((th - 140.0) / 300.0, 0, 1)[:, None]
        c = c * (1 - soft_far) + CLOUD_FAR * soft_far
        far = (1 - np.exp(-th / 420.0))[:, None]
        c = c + (HAZE - c) * far
        col[idx] = c * cv[:, None]; cov[idx] = cv; thf[idx] = th
    col = col.reshape(H, W, 3); cov = cov.reshape(H, W); thf = thf.reshape(H, W)
    covs = F8._soft3(cov); col = F8._soft3(col) / np.maximum(covs, 1e-4)[..., None]
    p = np.pad(thf, 1, mode='edge')
    near = thf
    for j in range(3):
        for i in range(3):
            near = np.minimum(near, p[j:j + H, i:i + W])
    thf = np.where(cov > 0, thf, near)
    return col.astype(np.float32), covs.astype(np.float32), thf


def sky(D):
    """The cloud's sky where the picture is empty: the game's clear blue overhead, paler down the sky, a band of evening gold along
    the horizon, warmer toward the sun."""
    y = np.clip(D[..., 1], 0, 1)
    c = SKY_LOW[None, None, :] + (SKY_TOP - SKY_LOW)[None, None, :] * (y ** 0.55)[..., None]
    c = c + (HAZE - SKY_LOW)[None, None, :] * np.exp(-y / 0.075)[..., None]
    sd = np.clip(D @ SUN_DIR.astype(np.float32), 0, 1)
    return c + np.array([0.32, 0.2, 0.06])[None, None, :] * (sd ** 6)[..., None]


PUFF_WHITE = np.array([0.985, 0.985, 0.975])            # loose cloud in the sun: white, and the cloud floor's own blue in its shade
PUFF_SHADE = np.array([0.60, 0.67, 0.93])


def draw_puffs(img, s, dep, puffs, D, soft=False):
    """Loose cloud: billows [(place, radius, tallness, how solid, two offsets into its shape's noise, tint)], the far ones first,
    each hidden where something nearer stands. Each is a round body with a ragged outline, lit as a ball is: white toward the
    sun, the cloud's blue away from it. Soft things: a large picture's are drawn at half its size and laid over it."""
    H, W = img.shape[:2]
    q_ = 2 if H >= 700 and H % 2 == 0 and W % 2 == 0 else 1
    h, w = H // q_, W // q_
    f = h / (2 * math.tan(math.radians(s.fov) / 2))
    NZ = F8.noise2(512, 21, 2.2)
    o = s.eye
    fwd = D[H // 2, W // 2].astype(float); fwd /= np.linalg.norm(fwd)
    rgt = (D[H // 2, W // 2 + 8] - D[H // 2, W // 2 - 8]).astype(float); rgt /= np.linalg.norm(rgt)
    upv = (D[H // 2 - 8, W // 2] - D[H // 2 + 8, W // 2]).astype(float); upv /= np.linalg.norm(upv)
    sx_, sy_, sz_ = float(SUN_DIR @ rgt), float(SUN_DIR @ upv), float(-(SUN_DIR @ fwd))        # (the sun, as the camera sees it)
    depq = dep.reshape(h, q_, w, q_).min(axis=(1, 3)) if q_ > 1 else dep
    acc = np.zeros((h, w, 3), np.float32); keep = np.ones((h, w), np.float32)        # (the puffs' own light, and how much of the picture shows through)
    for at, rad, tall, al, ox, oy, tint in sorted(puffs, key=lambda q: -np.linalg.norm(q[0] - o)):
        (px, py), z = [q[0] for q in F8.project(s, at)]
        if z <= 0.1 or al <= 0.006:
            continue
        px /= q_; py /= q_
        r = rad * f / z
        x0, x1 = int(max(0, px - 1.9 * r)), int(min(w, px + 1.9 * r + 1)); y0, y1 = int(max(0, py - 1.9 * r * tall)), int(min(h, py + 1.9 * r * tall + 1))
        if x0 >= x1 or y0 >= y1:
            continue
        yy, xx = np.mgrid[y0:y1, x0:x1].astype(np.float32)
        ex = (xx - px) / r; ey = -(yy - py) / (r * tall)
        d2 = ex * ex + ey * ey
        n1 = F8.tex2(NZ, ex / 13.0 + ox, ey / 13.0 + oy); n2 = F8.tex2(NZ, ex / 13.0 + oy + 0.37, ey / 13.0 + ox + 0.61)
        body = (1.0 - 0.8 * d2 + 0.9 * (n1 - 0.5)) if soft else (1.0 - 0.62 * d2 + 1.5 * (n1 - 0.5))
        a_ = al * sm(body / (1.5 if soft else 1.05)) * np.clip((depq[y0:y1, x0:x1] - (z - rad * 0.5)) / (0.4 * rad + 0.02), 0, 1)
        nx = ex / 1.25 + 2.2 * (n2 - 0.5); ny = ey / 1.25 + 2.2 * (n1 - 0.5)
        nz = np.sqrt(np.clip(1 - nx * nx - ny * ny, 0.05, 1))
        lit = np.clip(0.5 + 0.62 * (nx * sx_ + ny * sy_ + nz * sz_) + 0.12 * ey, 0.0, 1.0)
        lit = lit * lit * (3 - 2 * lit)
        colr = (PUFF_SHADE[None, None, :] + (PUFF_WHITE - PUFF_SHADE)[None, None, :] * lit[..., None]) * np.asarray(tint)[None, None, :]
        acc[y0:y1, x0:x1] = acc[y0:y1, x0:x1] * (1 - a_[..., None]) + colr * a_[..., None]
        keep[y0:y1, x0:x1] *= (1 - a_)
    if q_ > 1:
        from PIL import Image
        up = lambda a: np.asarray(Image.fromarray(a, 'F').resize((W, H), Image.BILINEAR))
        acc = np.stack([up(np.ascontiguousarray(acc[:, :, c])) for c in range(3)], 2); keep = up(keep)
    return img * keep[..., None] + acc


BILLOW_WHITE = np.array([0.95, 0.925, 0.885])           # the floor's own tones: its warm grey-white in the sun, its blue in the shade
BILLOW_SHADE = np.array([0.52, 0.58, 0.87])


def draw_billows(img, s, dep, puffs, D):
    """Loose cloud of the floor's own make: each a heap of round lumps, a large one with smaller ones on it, smooth-edged,
    lit as the floor is -- white toward the sun, the floor's blue on the far side and underneath. [(place, radius, -, how
    solid, two numbers its lumps are laid out from, tint)], the far ones first, hidden where something nearer stands."""
    H, W = img.shape[:2]
    q_ = 2 if H >= 700 and H % 2 == 0 and W % 2 == 0 else 1
    h, w = H // q_, W // q_
    f = h / (2 * math.tan(math.radians(s.fov) / 2))
    o = s.eye
    fwd = D[H // 2, W // 2].astype(float); fwd /= np.linalg.norm(fwd)
    rgt = (D[H // 2, W // 2 + 8] - D[H // 2, W // 2 - 8]).astype(float); rgt /= np.linalg.norm(rgt)
    upv = (D[H // 2 - 8, W // 2] - D[H // 2 + 8, W // 2]).astype(float); upv /= np.linalg.norm(upv)
    sx_, sy_, sz_ = float(SUN_DIR @ rgt), float(SUN_DIR @ upv), float(-(SUN_DIR @ fwd))
    depq = dep.reshape(h, q_, w, q_).min(axis=(1, 3)) if q_ > 1 else dep
    acc = np.zeros((h, w, 3), np.float32); keep = np.ones((h, w), np.float32)
    for at, rad, tall, al, ox, oy, tint in sorted(puffs, key=lambda q: -np.linalg.norm(q[0] - o)):
        (px, py), z = [q[0] for q in F8.project(s, at)]
        if z <= 0.1 or al <= 0.006:
            continue
        px /= q_; py /= q_
        r = rad * f / z
        x0, x1 = int(max(0, px - 1.5 * r)), int(min(w, px + 1.5 * r + 1)); y0, y1 = int(max(0, py - 1.5 * r)), int(min(h, py + 1.5 * r + 1))
        if x0 >= x1 or y0 >= y1:
            continue
        yy, xx = np.mgrid[y0:y1, x0:x1].astype(np.float32)
        ex = (xx - px) / r; ey = -(yy - py) / r
        rs = np.random.RandomState((int(ox * 99991) * 131 + int(oy * 99991)) % (2 ** 31))
        lumps = [(0.0, 0.0, 0.8, 0.0)] + [(rs.uniform(-0.6, 0.6), rs.uniform(-0.42, 0.6), rs.uniform(0.34, 0.6), rs.uniform(-0.15, 0.3)) for _ in range(6)]
        cov = np.zeros_like(ex); wsum = np.full_like(ex, 1e-6); nx = np.zeros_like(ex); ny = np.zeros_like(ex); nz = np.zeros_like(ex)
        for cx, cy, rj, zj in lumps:
            dx = (ex - cx) / rj; dy = (ey - cy) / rj
            q = 1 - dx * dx - dy * dy
            hz_ = np.sqrt(np.clip(q, 0, 1))
            c_ = sm(q / 0.5)
            cov = np.maximum(cov, c_)
            w_ = np.exp(9.0 * (zj + rj * hz_)) * c_              # (the lump that stands nearest has the say, the next shades into it)
            wsum += w_; nx += w_ * dx; ny += w_ * dy; nz += w_ * hz_
        nx /= wsum; ny /= wsum; nz /= wsum
        lit = np.clip(0.44 + 0.72 * (nx * sx_ + ny * sy_ + nz * sz_) + 0.24 * ny, 0.0, 1.0)
        lit = lit * lit * (3 - 2 * lit)
        a_ = al * cov * np.clip((depq[y0:y1, x0:x1] - (z - rad * 0.6)) / (0.5 * rad + 0.02), 0, 1)
        colr = (BILLOW_SHADE[None, None, :] + (BILLOW_WHITE - BILLOW_SHADE)[None, None, :] * lit[..., None]) * np.asarray(tint)[None, None, :]
        acc[y0:y1, x0:x1] = acc[y0:y1, x0:x1] * (1 - a_[..., None]) + colr * a_[..., None]
        keep[y0:y1, x0:x1] *= (1 - a_)
    if q_ > 1:
        from PIL import Image
        up = lambda a: np.asarray(Image.fromarray(a, 'F').resize((W, H), Image.BILINEAR))
        acc = np.stack([up(np.ascontiguousarray(acc[:, :, c])) for c in range(3)], 2); keep = up(keep)
    return img * keep[..., None] + acc


def loose_cloud(name, u, t, cm, y):
    """The puffs a frame has: the burst's crown thrown up and falling back, what clings to the cab and streams off it, what it
    leaves behind it; the landing's roll outward; the puffs his foot pats up."""
    puffs = []
    W = (1.0, 1.0, 1.0)
    if name == 'burst':
        v = u - TB
        rng = np.random.RandomState(31)
        sunh = vec(SUN_DIR[0], 0.0, SUN_DIR[2]); sunh = sunh / np.linalg.norm(sunh)

        def W_(at, mid, k):
            # (a billow on the sun's side of the heap is in its light, one behind it in the heap's shade)
            d = np.asarray(at, float) - mid; d = d / max(1e-6, np.linalg.norm(d))
            l = min(1.0, max(0.0, 0.66 + 0.42 * float(d @ sunh) + 0.22 * d[1] + 0.08 * math.sin(k * 2.4)))
            return tuple(l + (1 - l) * c_ for c_ in (0.68, 0.74, 0.98))

        def sink(yy):
            return float(sm((yy + 1.0) / 1.1))            # (gone as it sinks back into the cloud)
        for k in range(46):                      # the lobes thrown outward, each on its own arc: up, over, and back into the cloud
            a_ = rng.uniform(0, 2 * math.pi) + 0.35 * math.sin(k * 1.7); r0 = rng.uniform(0.9, 2.3); born = rng.uniform(0.0, 0.16); vy = rng.uniform(3.2, 8.6)
            outv = rng.uniform(0.8, 5.6) ** 1.0; size = rng.uniform(0.6, 1.15); ox, oy = rng.uniform(0, 1, 2); g_ = rng.uniform(10.0, 12.5)
            age = v - born
            if age <= 0:
                continue
            yy = 0.2 + vy * age - 0.5 * g_ * age * age
            if yy < -1.0:
                continue
            rr = r0 + outv * age
            at = vec(rr * math.cos(a_), yy, rr * math.sin(a_))
            puffs.append((at, size * (0.75 + 0.5 * min(age, 1.0)), 1.0, 0.96 * min(1.0, age / 0.08) * sink(yy), ox, oy, W_(at, vec(0, 1.2, 0), k)))
        for k in range(18):                      # the ragged column drawn up behind the cab, tearing, and falling back down the hole
            px_ = rng.uniform(-1, 1) * CAB_X * 0.8; pz_ = rng.uniform(-1, 1) * CAB_Z * 0.8; born = rng.uniform(0.05, 0.3); vy = rng.uniform(8.5, 13.5)
            size = rng.uniform(0.7, 1.2); ox, oy = rng.uniform(0, 1, 2); g_ = rng.uniform(15.0, 18.0); dr = rng.uniform(0.2, 0.9)
            age = v - born
            if age <= 0:
                continue
            yy = -0.5 + vy * age - 0.5 * g_ * age * age
            if yy < -1.0:
                continue
            at = vec(px_ * (1 + dr * age), yy, pz_ * (1 + dr * age))
            if at[1] + size > burst_y(v) - 0.2:           # (it stays under the cab's floor)
                at[1] = burst_y(v) - 0.2 - size
            puffs.append((at, size * (0.8 + 0.3 * min(age, 1.0)), 1.0, 0.96 * min(1.0, age / 0.08) * sink(yy), ox, oy, W_(at, vec(0, 1.2, 0), k + 3)))
        for k in range(22):                      # what the cab carries up on its roof: sliding off its edges
            q = vec(rng.uniform(-1, 1) * CAB_X * 0.9, CAB_H + rng.uniform(0.1, S10.DOME_H * 0.6), rng.uniform(-1, 1) * CAB_Z * 0.9)
            size = rng.uniform(0.5, 0.85); ox, oy = rng.uniform(0, 1, 2); hold = rng.uniform(0.05, 0.55)
            if v <= -0.04:
                continue
            slip = max(0.0, v - hold)
            at = (cm @ np.array([q[0] * (1 + 0.6 * slip), q[1], q[2] * (1 + 0.6 * slip), 1.0]))[:3] - vec(0, 3.2 * slip * slip + 0.8 * slip, 0)
            puffs.append((at, size * (1.0 - 0.25 * min(1.0, slip)), 1.0, 0.92 * math.exp(-slip / 0.45), ox, oy, W_(at, (cm @ np.array([0, CAB_H * 0.5, 0, 1.0]))[:3], k)))
        for k in range(64):                      # wisps torn off its edges and left behind it in the air, sinking: thick at first, some to the end
            u1 = rng.uniform(0.0, 1.0); late = rng.uniform(0.8, 2.5)
            born = -0.45 * math.log(1 - 0.97 * u1) if k % 4 else late
            side = rng.randint(4); s_ = rng.uniform(-1, 1); hk = rng.uniform(0, 1); hh = rng.uniform(0.0, CAB_H)
            size = rng.uniform(0.32, 0.6); ox, oy = rng.uniform(0, 1, 2); fall = rng.uniform(0.5, 1.4); dr = rng.uniform(0.1, 0.5)
            hgt = CAB_H if hk < 0.45 else (0.0 if hk < 0.8 else hh)
            q = (vec(s_ * CAB_X, hgt, CAB_Z), vec(s_ * CAB_X, hgt, -CAB_Z), vec(CAB_X, hgt, s_ * CAB_Z), vec(-CAB_X, hgt, s_ * CAB_Z))[side]
            age = v - born
            if age <= 0:
                continue
            cb = cab(mark('burst', TB + born))['m']
            at = (cb @ np.array([q[0], q[1], q[2], 1.0]))[:3]
            outw = vec(q[0], 0, q[2]); outw = outw / max(1e-6, np.linalg.norm(outw))
            at = at + outw * (0.15 + dr * age) - vec(0, fall * (0.5 * age + 1.4 * age * age), 0)
            if at[1] < -1.0:
                continue
            much = (0.45 + 0.55 * math.exp(-born / 0.8)) if k % 4 else 0.7
            puffs.append((at, size * (0.9 + 1.1 * min(age, 1.2)), 1.7, 0.6 * much * min(1.0, age / 0.06) * math.exp(-age / 0.95) * sink(at[1]), ox, oy,
                          W_(at, vec(0, at[1] - 0.5, 0), k)))
    elif name == 'hang':
        rng = np.random.RandomState(33)
        for k in range(26):                      # the last wisps of it, drifting up past the cab as it stops, and hanging there with it
            q = vec(rng.uniform(-1, 1) * (CAB_X + 0.6), rng.uniform(-0.6, CAB_H), rng.uniform(-1, 1) * (CAB_Z + 0.5) + 0.9)
            size = rng.uniform(0.25, 0.6); ox, oy = rng.uniform(0, 1, 2); sp = rng.uniform(0.5, 1.4)
            at = vec(q[0] + 0.3 * math.sin(u * 0.8 + k), y + q[1] + sp * (1 - math.exp(-u / 0.8)) * 0.5, q[2])
            puffs.append((at, size * (1 + 0.3 * u), 1.2, 0.16 * math.exp(-u / 1.6), ox, oy, W))
    elif name == 'float':
        sec = u - TD
        if sec > 0:
            rng = np.random.RandomState(35)
            sunh = vec(SUN_DIR[0], 0.0, SUN_DIR[2]); sunh = sunh / np.linalg.norm(sunh)
            for k in range(64):                  # squeezed out from under it: billows rolling outward along the top, sinking back into it
                a_ = 2 * math.pi * ((k * 0.381966) % 1.0 + rng.uniform(0, 1) / 64.0); born = rng.uniform(0.0, 0.25); sp = rng.uniform(0.9, 3.0); size = rng.uniform(0.42, 0.8); ox, oy = rng.uniform(0, 1, 2)       # (evenly all the way round)
                up = rng.uniform(0.15, 0.75)
                age = sec - born
                if age <= 0:
                    continue
                rr = sp * (1 - math.exp(-age / 0.6))
                k_ = 1.0 / max(abs(math.cos(a_)) / (CAB_X + 0.3), abs(math.sin(a_)) / (CAB_Z + 0.3))       # (from the plinth's own edge, its corners too: one ring)
                ex, ez = k_ * math.cos(a_), k_ * math.sin(a_)
                yy = up * (1 - math.exp(-age / 0.25)) - 0.45 * age * age
                at = vec(ex + rr * math.cos(a_), yy, ez + rr * math.sin(a_))
                l = min(1.0, max(0.0, 0.7 + 0.38 * (math.cos(a_) * sunh[0] + math.sin(a_) * sunh[2])))
                puffs.append((at, size * (0.8 + 0.4 * min(age, 1.0)), 1.0, 0.95 * min(1.0, age / 0.07) * float(sm((yy + 0.9) / 0.9)) * math.exp(-max(0.0, age - 0.5) / 1.2), ox, oy,
                              tuple(l + (1 - l) * c_ for c_ in (0.68, 0.74, 0.98))))
    elif name == 'step':
        rng = np.random.RandomState(37)
        for at0, n_, strength in ((PAT1 + 0.1, 7, 0.32), (PAT2 + 0.09, 10, 0.42), (SHIFT + 0.24, 9, 0.36), (SWING + 0.36, 9, 0.36)):
            for k in range(n_):
                a_ = rng.uniform(0, 2 * math.pi); sp = rng.uniform(0.15, 0.5); size = rng.uniform(0.07, 0.13); ox, oy = rng.uniform(0, 1, 2); up = rng.uniform(0.05, 0.22)
                age = u - at0 - rng.uniform(0, 0.05)
                if age <= 0:
                    continue
                c0 = (FEET['r_down'] if at0 < SWING else FEET['l1']) + vec(0, F_REST, 0.05)
                rr = 0.1 + sp * (1 - math.exp(-age / 0.3))
                puffs.append((c0 + vec(rr * math.cos(a_), 0.04 + up * (1 - math.exp(-age / 0.2)), rr * math.sin(a_) * 0.8), size * (1 + 2.2 * age), 0.9,
                              strength * math.exp(-age / 0.45) * min(1.0, age / 0.05), ox, oy, W))
    return puffs


def plat_extra(u):
    """'off': at the blow, sparks and a burst of dust and rust from the drum's bearings."""
    def fn(img, s, dep, D, o, inside):
        v = u - HIT
        if v <= 0:
            return img
        rng = np.random.RandomState(41)
        f = s.h / (2 * math.tan(math.radians(s.fov) / 2))
        H, W = img.shape[:2]
        for k in range(46):                       # dust
            a_ = rng.uniform(0, 2 * math.pi); sp = rng.uniform(1.0, 5.0); up = rng.uniform(-1.0, 6.0); size = rng.uniform(0.3, 0.7)
            side = -1 if k % 2 else 1
            at = vec(side * S8.COL_X * rng.uniform(0.2, 1.0) + sp * math.cos(a_) * (1 - math.exp(-v / 0.4)), S8.SHEAVE_Y + up * (1 - math.exp(-v / 0.5)) - 1.5 * v * v,
                     S8.DRUM_Z + sp * math.sin(a_) * (1 - math.exp(-v / 0.4)))
            (px, py), z = [q[0] for q in F8.project(s, at)]
            if z <= 0.1:
                continue
            r = size * (0.6 + 2.0 * v) * f / z
            x0, x1 = int(max(0, px - 2.5 * r)), int(min(W, px + 2.5 * r + 1)); y0, y1 = int(max(0, py - 2.5 * r)), int(min(H, py + 2.5 * r + 1))
            if x0 >= x1 or y0 >= y1:
                continue
            yy, xx = np.mgrid[y0:y1, x0:x1]
            d2 = ((xx - px) ** 2 + (yy - py) ** 2) / (r * r)
            a2 = 0.5 * math.exp(-v / 0.45) * min(1.0, v / 0.05) * np.exp(-d2 * 1.4) * (dep[y0:y1, x0:x1] > z - 0.5)
            img[y0:y1, x0:x1] = img[y0:y1, x0:x1] * (1 - a2[..., None]) + np.array([0.62, 0.5, 0.42])[None, None, :] * a2[..., None]
        from PIL import Image, ImageDraw
        layer = Image.new('L', (W, H), 0)
        dr = ImageDraw.Draw(layer)
        for k in range(70):                       # sparks: short bright streaks, falling
            a_ = rng.uniform(0, 2 * math.pi); sp = rng.uniform(3.0, 11.0); up = rng.uniform(2.0, 12.0); life = rng.uniform(0.25, 0.7)
            side = -1 if k % 2 else 1
            if v > life:
                continue
            def at_(vv):
                return vec(side * S8.COL_X * 0.9 + sp * math.cos(a_) * vv, S8.SHEAVE_Y + up * vv - 4.9 * vv * vv, S8.DRUM_Z + sp * math.sin(a_) * vv)
            (p0, p1), zz = F8.project(s, np.array([at_(v), at_(max(0.0, v - 0.035))]))
            if zz.min() <= 0.1:
                continue
            dr.line([tuple(p0), tuple(p1)], fill=int(255 * (1 - v / life)), width=max(1, int(round(H / 400))))
        sp_ = np.asarray(layer, np.float32) / 255.0
        img += sp_[..., None] * np.array([1.6, 1.15, 0.5])[None, None, :]
        return img
    return fn


def post(s, rgb, depth, name, t, u, y, fade, plat, fx, cab, show):
    """The rendered picture (0..1) and its depth, finished: on the platform, the lift films' own finish (the gas under it);
    over the cloud, the cloud itself, what stands in it sunk into it, the loose cloud in the air, the far light, a little bloom."""
    if plat:
        return F8.post(s, rgb, depth, film='U', name='sun', t=t, u=u, y=y, lamp=(vec(0, y, 0), 0.0), lures=[], fade=fade, plume=None, burst=None,
                       extra=plat_extra(u) if name == 'off' else None)
    img = rgb.astype(np.float32).copy()
    D = F8.rays(s).astype(np.float32)
    o = s.eye
    dep = depth.astype(np.float32).copy()
    yt = 0.8
    if fx.get('burst') is not None and -0.8 < fx['burst'] < 2.5:
        yt = 3.2
    empty = dep > 1e8
    img[empty] = sky(D)[empty]
    ccol, cov, cth = cloud_layer(o, D, dep, t, fx, yt)
    # (what stands in the cloud sinks into it: thick, a hand's breadth hides a shoe)
    al = cov * (1 - np.exp(-np.where(cth < 30, 14.0, 1.0) * np.clip(dep - cth, 0, 200.0)))
    img = img * (1 - al[..., None]) + ccol * al[..., None]
    dep2 = np.minimum(dep, np.where(cov > 0.5, cth, 1e9))
    # the far light at the path's head: a glow the gates stand against, rays in the air over it
    (lx, ly), lz = [q[0] for q in F8.project(s, np.array(S10.LIGHT))]
    if lz > 0.5:
        f = s.h / (2 * math.tan(math.radians(s.fov) / 2))
        r = 1.0 * f / lz
        H, W = img.shape[:2]
        yy, xx = np.mgrid[0:H, 0:W]
        d2 = ((xx - lx) ** 2 + ((yy - ly) / 1.15) ** 2) / (r * r)
        g = 0.9 * np.exp(-d2 / 0.35) + 0.42 * np.exp(-d2 / 2.2) + 0.2 / (1 + d2 * 0.6) * np.exp(-d2 / 40)
        angs = np.arctan2(yy - ly, xx - lx)
        g = g * (1 + 0.22 * np.sin(angs * 9 + 0.6 * math.sin(t * 0.7)) * np.exp(-d2 / 30) * np.clip(d2 / 2.0, 0, 1))
        hide = np.where(dep < lz - 1.0, 0.25, 1.0) * (0.9 + 0.1 * math.sin(t * 2.3))
        img += (g * hide)[..., None] * np.array([1.0, 0.8, 0.42])[None, None, :] * 0.6
    img = F2.glow(np.clip(img, 0, 4), 0.16)
    puffs = loose_cloud(name, u, t, cab, y)
    if puffs:
        if name in ('burst', 'float'):
            wisps = [q for q in puffs if q[2] != 1.0]          # (the long thin ones: soft smoke, not lumps)
            if wisps:
                img = draw_puffs(img, s, dep, wisps, D, soft=True)
            img = draw_billows(img, s, dep, [q for q in puffs if q[2] == 1.0], D)
        else:
            img = draw_puffs(img, s, dep, puffs, D)
    H, W = img.shape[:2]
    yy, xx = np.mgrid[0:H, 0:W]
    vg = 1 - 0.16 * (((xx - W / 2) / (W / 2)) ** 2 + ((yy - H / 2) / (H / 2)) ** 2)
    img = img * vg[..., None]
    return np.clip(img * fade, 0, 1)


def render_frame(i, out_png, size, ss, work):
    from PIL import Image
    s = frame(i, size, ss)
    tag = 'S%04d_%d_%d' % (i, os.getpid(), size[1])
    scn = os.path.join(work, tag + '.scn'); ppm = scn[:-4] + '.ppm'; dep = scn[:-4] + '.dep'
    s.write(scn)
    t0 = time.time()
    subprocess.run([RENDER, scn, ppm, dep], check=True)
    t1 = time.time()
    rgb = np.asarray(Image.open(ppm).convert('RGB'), np.float32) / 255.0
    dep_a = np.fromfile(dep, np.float32).reshape(size[1], size[0])
    out = post(s, rgb, dep_a, **s.post_info)
    Image.fromarray((out * 255 + 0.5).astype(np.uint8)).save(out_png)
    print('frame %d (%s): %.1f s + %.1f s' % (i, shot_of(i)[0], t1 - t0, time.time() - t1), flush=True)
    for f in (ppm, scn, dep):
        if os.path.exists(f):
            os.remove(f)


# ---------------------------------------------------------------- checks
def check():
    """Every frame: each planted foot's move from the frame before (the cab's frame; a foot is planted when its sole is on the
    floor or in the cloud and it has not been lifted), how far each leg and each arm is from reaching where the pose puts it,
    and the largest change of a joint's angle between two frames of a shot."""
    prev = None
    worst = dict(drift=(0, 0), leg=(0, 0), arm=(0, 0))
    jumps = []
    for i in range(TOTAL):
        t = i / FPS
        name, k, n = shot_of(i)
        p = twinsen_alive(t)
        rt = p['_root']
        row = dict(i=i, name=name)
        ank = []
        for side, key in ((-1, 'l'), (1, 'r')):
            hip, knee, ankle, short = M10.leg_solve(side, p['ank_' + key])
            ank.append((rt @ np.append(ankle, 1.0))[:3])
            if short > worst['leg'][0]:
                worst['leg'] = (short, i)
            # (the knee's angle)
            a = unit(hip - knee); b = unit(ankle - knee)
            row['knee_' + key] = math.degrees(math.acos(max(-1, min(1, float(a @ b)))))
        for key in ('hand_l', 'hand_r'):
            sh_ = M10.arm_short(p, key)
            if sh_ > worst['arm'][0]:
                worst['arm'] = (sh_, i)
        row['ank'] = ank
        row['soles'] = p['_soles']
        for kk in ('head_yaw', 'head_pitch', 'head_roll', 'lean', 'twist'):
            row[kk] = p[kk]
        row['root'] = rt[:3, 3].copy(); row['fl'] = p['_float']
        if prev is not None and prev['name'] == name:
            for j, key in enumerate('lr'):
                planted = row['fl'] < 0.02 and abs(row['soles'][j][1] - prev['soles'][j][1]) < 1e-4 and np.linalg.norm(row['soles'][j] - prev['soles'][j]) < 1e-4
                if planted:
                    d = float(np.linalg.norm(row['ank'][j] - prev['ank'][j]))
                    if d > worst['drift'][0]:
                        worst['drift'] = (d, i)
            for kk in ('head_yaw', 'head_pitch', 'head_roll', 'lean', 'twist', 'knee_l', 'knee_r'):
                jumps.append((abs(row[kk] - prev[kk]), kk, i))
            jumps.append((float(np.linalg.norm(row['root'] - prev['root'])) * 1000, 'hips (mm)', i))
        prev = row
    print('a planted foot moves at most %.2f mm between two frames (frame %d)' % (worst['drift'][0] * 1000, worst['drift'][1]))
    print('a leg is at most %.1f mm short of its foot (frame %d); an arm %.1f mm short of its hand (frame %d)' % (worst['leg'][0] * 1000, worst['leg'][1], worst['arm'][0] * 1000, worst['arm'][1]))
    jumps.sort(reverse=True)
    seen = {}
    for d, kk, i in jumps:
        if kk not in seen:
            seen[kk] = (d, i)
    for kk, (d, i) in seen.items():
        print('  %-11s changes at most %6.1f in one frame (frame %d, %s)' % (kk, d, i, shot_of(i)[0]))


def main(argv):
    def opt(name, default):
        return argv[argv.index(name) + 1] if name in argv else default
    if not argv or argv[0] == 'shots':
        print('LIFTS: %d frames, %.1f s' % (TOTAL, TOTAL / FPS))
        a = 0
        for nm, n in SHOTS:
            print('  %-6s %3d-%3d  %.1f s  %s' % (nm, a, a + n - 1, n / FPS, NOTES[nm])); a += n
        return
    os.makedirs(WORK, exist_ok=True)
    if argv[0] == 'check':
        check()
    elif argv[0] == 'still':
        size = tuple(int(v) for v in opt('--size', '1920x1080').split('x'))
        render_frame(int(argv[1]), argv[2], size, int(opt('--ss', '3')), opt('--work', WORK))
    elif argv[0] == 'frames':
        size = tuple(int(v) for v in opt('--size', '640x360').split('x'))
        out = argv[1]
        os.makedirs(out, exist_ok=True)
        only = opt('--only', '0-%d' % (TOTAL - 1))
        if ',' in only:
            which = [int(v) for v in only.split(',')]
        else:
            a, b = (int(v) for v in only.split('-'))
            which = range(a, b + 1, int(opt('--step', '1')))
        todo = [i for i in which if '--redo' in argv or not os.path.exists(os.path.join(out, 'f%04d.png' % i))]
        with ThreadPoolExecutor(int(opt('--jobs', '1'))) as ex:
            list(ex.map(lambda i: render_frame(i, os.path.join(out, 'f%04d.png' % i), size, int(opt('--ss', '1')), opt('--work', WORK)), todo))
        print('rendered', len(todo), 'frames to', out)
    elif argv[0] == 'sheet':
        from PIL import Image
        size = tuple(int(v) for v in opt('--size', '480x270').split('x'))
        picks = []
        a = 0
        for nm, n in SHOTS:
            picks += [a + n // 6, a + n // 2, a + (5 * n) // 6]; a += n
        cols = 3
        sheet = Image.new('RGB', (cols * (size[0] + 4) + 4, (len(picks) // cols) * (size[1] + 4) + 4), (24, 24, 24))
        for k, i in enumerate(picks):
            p = os.path.join(WORK, 'sheet_%04d_%d.png' % (i, os.getpid()))
            render_frame(i, p, size, int(opt('--ss', '1')), WORK)
            sheet.paste(Image.open(p), (4 + (k % cols) * (size[0] + 4), 4 + (k // cols) * (size[1] + 4)))
            os.remove(p)
        sheet.save(argv[1])
        print('wrote', argv[1])
    else:
        print(__doc__)


if __name__ == '__main__':
    main(sys.argv[1:])
