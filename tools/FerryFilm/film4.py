"""Ferry film 2, "The Sandwich" (FERRY2D, toward the Desert Island): Twinsen sits at the ferry's stern with his lunch; a
herring gull lands on the rail beside him and steals it out of his hands as he bites. He grabs at it, sidles after it along
the edge, and wins it back with the oldest trick there is; a proud bite -- and the whole flock lands.

    film4.py frames <out folder> [--only a-b] [--step n] [--size WxH] [--ss n] [--jobs n] [--work folder]
    film4.py still <frame> <out.png> [--size WxH] [--ss n]

15 frames a second, as the game's own films. The storyboard is SHOTS below; the acting is one performance in the film's own
time (the marks below), seen by a camera a shot. The same file holds what film 5 ("The Car Alarm", film5.py) shares: the
stage (film 1's ferry, sea, light and car), the springs that keep a pose alive, the frames' rendering.
"""
import math
import os
import subprocess
import sys
from concurrent.futures import ThreadPoolExecutor

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, 'render'))
from scenelib import *     # noqa: E402
import models as M         # noqa: E402
import models2 as M2       # noqa: E402
import models4 as M4       # noqa: E402

FPS = 15
ASSETS = os.environ.get('FERRYFILM_ASSETS', 'E:/dump/TEMP/ferryfilm/assets')
WORK = os.environ.get('FERRYFILM_WORK', 'E:/dump/TEMP/films/ferry23/work')
RENDER = os.environ.get('FERRYFILM_RENDER', os.path.join(WORK, 'render.exe'))
SPEED = 2.4               # the ferry's way through the water, units a second (film 1's)
CAR_AT = (0.24, 0.32)      # the car's middle on the deck (film 1's)
# the islands, as film 1 has them: file, middle, the side they are known by, how far off when ahead
ISLANDS = {
    'citadel': ('citadel.tri', 258.5, 295.0, 348.0, 94.0),
    'desert': ('desert.tri', 294.7, 313.9, 140.0, 112.0),
}
D = M.DECK

# ================================================================= shared with film 5: stage, springs, rendering


def place_island(s, which, eye, target, off_deg, dist, drift_z=0.0):
    """An island in the background (film 1's place_island): its middle `dist` from the camera, off_deg to the right of the
    way it looks, turned to show the side it is known by; drift_z how far the ferry has carried on since."""
    f, mx, mz, face, _ = ISLANDS[which]
    a = math.atan2(target[0] - eye[0], target[2] - eye[2]) + math.radians(off_deg)
    cx, cz = eye[0] + math.sin(a) * dist, eye[2] + math.cos(a) * dist
    turn = math.degrees(a) + 180.0 - face
    s.mesh(os.path.join(ASSETS, f), T(cx, -0.03, cz - drift_z) @ Ry(turn) @ Sc(0.001) @ T(-mx * 1000, 0, -mz * 1000), flags=PRELIT, gain=1.15)


def stage(i, size, ss):
    """A frame's scene with film 1's sea, sky and light, and the ferry's frame in it (it heaves, pitches and rolls a little)."""
    t = i / FPS
    s = Scene(size[0], size[1], ss)
    M.materials(s); M4.materials(s)
    s.time = t
    s.sun_dir = unit(vec(-0.42, 0.58, -0.66))
    s.sea_drift = (0.0, SPEED * t)
    s.wave_amp = 1.0
    heave = 0.03 * math.sin(t * 1.3)
    F = T(0, heave, 0) @ Rx(0.8 * math.sin(t * 1.1 + 1.0)) @ Rz(1.3 * math.sin(t * 0.9))
    return s, t, F


def car_tri():
    p = os.path.join(WORK, 'car2.tri')
    if not os.path.exists(p):
        M.car_mesh(os.path.join(ASSETS, 'buggy.tri'), p)
    return p


def car_matrix(shake=None):
    """The car's frame on the deck (the ferry's frame): in its bay, across the deck, as film 1 has it; shake a matrix in its
    own frame (units of the deck) for the alarm's jolts."""
    m = T(CAR_AT[0], D, CAR_AT[1]) @ Ry(90)
    if shake is not None:
        m = m @ shake
    return m @ Sc(0.001)


def draw_ferry(s, F, shake=None, lamps=True):
    """The ferry and the car on it (lamps: its lamps too, unlit -- film 5 draws them itself, as its alarm has them); returns
    the car's frame (world)."""
    with s.push(F):
        M.ferry(s, wood=WORK)
        cm = s.M @ car_matrix(shake)
        M.car(s, car_tri(), cm)
    if lamps:
        M4.car_lamps(s, cm)
    M.ferry_foam(s, 0, 0, 0)
    return cm


_SPRING = {}


def spring_w(taus, f, zeta, delay=0.0):
    """A spring's weights over the past (taus seconds ago): a value seen through it lags, overshoots and settles (f its
    frequency, zeta its damping; delay: it starts that much late)."""
    key = (len(taus), float(taus[-1]), f, zeta, delay)
    if key not in _SPRING:
        wn = 2 * math.pi * f
        wd = wn * math.sqrt(max(1e-4, 1 - zeta * zeta))
        x = np.maximum(taus - delay, 0.0)
        h = np.exp(-zeta * wn * x) * np.sin(wd * x)
        _SPRING[key] = h / h.sum()
    return _SPRING[key]


class Hist:
    """A pose's recent past (its function sampled back over `window` seconds), to see its values through springs."""
    def __init__(self, fn, t, window=1.4, n=42, since=None):
        self.taus = (np.arange(n) + 0.5) * (window / n)
        self.now = fn(t)
        # (since: the pose has no past before then -- he was put somewhere else at a cut -- so it stands as it was at `since`)
        self.ps = [fn(t - x if since is None else max(t - x, min(t, since))) for x in self.taus]

    def f(self, key, f, zeta, delay=0.0):
        v = np.array([np.asarray(q[key], float) for q in self.ps])
        r = np.tensordot(spring_w(self.taus, f, zeta, delay), v, 1)
        return float(r) if r.ndim == 0 else r

    def lag(self, key, f, zeta):
        return self.f(key, f, zeta) - np.asarray(self.now[key], float)

    def ago(self, key, tau):
        return self.ps[min(len(self.ps) - 1, int(tau / (self.taus[1] - self.taus[0])))][key]


def env(t, a, b, rise=0.15, fall=0.2):
    """0, up to 1 from a over `rise`, down again from b over `fall`."""
    if t <= a or t >= b + fall:
        return 0.0
    return min(ease((t - a) / rise), 1.0 - ease((t - b) / fall))


def pulse(t, at, dur):
    """One bump: 0 at `at`, 1 half-way, 0 after dur."""
    x = (t - at) / dur
    return math.sin(math.pi * x) if 0 < x < 1 else 0.0


def blink(t, at, dur=0.2):
    return M2.blink(t, at, dur)


def auto_blink(t, seed, lo=2.2, hi=4.4):
    r = np.random.default_rng(seed)
    at = np.cumsum(r.uniform(lo, hi, 20)) - r.uniform(0.5, 2.0)
    return max(M2.blink(t, a, 0.2) for a in at)


def hs(pos, fw, palm, curl=0.4, spread=0.3):
    """A hand's state: its palm's place (his body's frame: the origin at his belt, x to his right... his +x, y up, z the way he
    faces), the way its fingers point, the way its palm faces, its curl (0 flat .. 1 a fist), spread."""
    return np.array(list(pos) + list(unit(fw)) + list(unit(palm)) + [curl, spread], float)


def sit_rest(side):
    return hs((side * 0.1, 0.03, 0.25), (0, -0.15, 1), (0, -1, 0), 0.35, 0.3)


def stand_rest(side):
    return hs((side * 0.215, -0.06, 0.03), (side * 0.15, -1, 0.1), (-side, 0, 0.1), 0.35, 0.3)


TW = dict(x=0.0, y=0.0, z=0.0, yaw=0.0, tilt=0.0, sit=True, hip=M.HIP_H,     # where he is (the ferry's frame), how he sits or stands
          look=(0.0, 0.0), head_share=0.7, body_share=0.15, pitch_share=0.7,                   # where he looks (degrees: to his +x, up), who turns for it
          head_yaw=0.0, head_pitch=0.0, head_roll=0.0, gaze=(0.0, 0.0), lean=0.0, twist=0.0, hunch=0.0,
          lids=0.1, lids_low=0.0, lid_tilt=0.0, pupil=1.0, eye_big=1.0, mouth_open=0.0, mouth_wide=1.0, smile=0.3, smirk=0.0,
          brow_up=0.0, brow_in=0.0, brow_asym=0.0, puff=0.0, chew=0.0, tail_lift=0.0, tail_sway=0.0, tail_nod=0.0,
          leg_l=0.0, leg_r=0.0, hl=None, hr=None, turnblink=1.0, noblink=0.0,
          sw=(0.0, 0.2, 0.3, 0.0, 0.0, 0.0), hold_l=0.0, hold_r=0.0,          # what he holds in both hands (his body's frame: place, turns)
          foot_l=(-0.1, 0.0), foot_r=(0.1, 0.0), foot_l_lift=0.0, foot_r_lift=0.0, foot_l_turn=-8.0, foot_r_turn=8.0, knees=0.0)


def tw_fin(p):
    """A raw pose made whole: the defaults, the hands at rest, the look's shares."""
    q = dict(TW); q.update(p)
    for side, k in ((-1, 'hl'), (1, 'hr')):
        if q[k] is None:
            q[k] = sit_rest(side) if q['sit'] else stand_rest(side)
    q['sw'] = np.asarray(q['sw'], float)
    ly, lp = q['look']
    q['ly'], q['lp'] = ly, lp
    q['hy'], q['by'], q['hp'] = ly * q['head_share'], ly * q['body_share'], lp * q['pitch_share']
    q['gx'], q['gy'] = q['gaze']
    return q


def tw_root(p):
    return T(p['x'], p['y'], p['z']) @ Ry(p['yaw']) @ Rz(p['tilt'])


def tw_body(p):
    """His body's frame (the ferry's): where the hands' and the sandwich's places are given."""
    return tw_root(p) @ T(0, 0.0 if p['sit'] else p['hip'], 0) @ M.body_matrix(p)


def to_body(p, world):
    return (np.linalg.inv(tw_body(p)) @ np.array([world[0], world[1], world[2], 1.0]))[:3]


def look_to(p, world, eye_h=None):
    """The look (degrees to his +x, up) that has him looking at a place (the ferry's frame)."""
    h = eye_h if eye_h is not None else (0.6 if p.get('sit', True) else p.get('hip', M.HIP_H) + 0.6)
    v = (np.linalg.inv(T(p['x'], p['y'] + h, p['z']) @ Ry(p['yaw'])) @ np.array([world[0], world[1], world[2], 1.0]))[:3]
    return math.degrees(math.atan2(v[0], v[2])), math.degrees(math.atan2(v[1], math.hypot(v[0], v[2])))


def look_track(t, looks):
    """Where he looks at t from [(when, (degrees to his +x, up))]: at each `when` the look jumps there (in a tenth of a
    second: the eyes dart; the springs bring the head after them)."""
    v = looks[0][1]
    for (_, v0), (a, v1) in zip(looks, looks[1:]):
        if t >= a:
            w = ease(min(1.0, (t - a) / 0.1))
            v = (lerp(v0[0], v1[0], w), lerp(v0[1], v1[1], w))
    return v


def hold_state(sw, side):
    """A hand's state holding the sandwich at `sw` (place and turns, his body's frame) by its side."""
    R = Ry(sw[4]) @ Rx(sw[3]) @ Rz(sw[5])
    c = np.asarray(sw[0:3], float)
    pos = c + (R @ np.array([side * 0.092, -0.006, -0.012, 0.0]))[:3]
    fw = (R @ np.array([-side * 0.3, 0.3, 1.0, 0.0]))[:3]
    pn = (R @ np.array([-side, 0.0, 0.12, 0.0]))[:3]
    return hs(pos, fw, pn, 0.5, 0.15)


def sw_matrix(sw):
    """The sandwich's frame in his body's: its bitten end toward his mouth."""
    return T(sw[0], sw[1], sw[2]) @ Ry(sw[4]) @ Rx(sw[3]) @ Rz(sw[5]) @ Ry(90)


def tw_alive(raw, t, phase=1.7, breath=0.1, since=None):
    """The pose now, alive. The look leads with the eyes: the head follows through a spring and settles a hair over, the body
    after it, and the eyes take up what is left; a blink on a big turn and now and then; a breath, a little sway; the
    hands, the lean and the shoulders through springs (they arrive, overshoot, settle); the pony tail swinging on after
    every move of the head and the seat."""
    H = Hist(raw, t, since=since)
    p = dict(H.now)
    hy = H.f('hy', 2.3, 0.55, 0.06)
    by = H.f('by', 1.2, 0.75, 0.12)
    hp = H.f('hp', 2.6, 0.6, 0.06)
    extra_y = H.f('head_yaw', 2.8, 0.55)
    p['head_yaw'] = hy + extra_y
    p['twist'] = H.f('twist', 2.0, 0.65) + by + 1.2 * math.sin(t * 0.61 + phase * 3)
    p['head_pitch'] = -hp + H.f('head_pitch', 3.0, 0.55)
    p['head_roll'] = H.f('head_roll', 2.6, 0.5)
    gx = -(p['ly'] - hy - by) / 34.0 + p['gx']
    gy = (p['lp'] - hp) / 30.0 + p['gy']
    p['gaze'] = (max(-1.15, min(1.15, gx)), max(-1.0, min(1.0, gy)))
    p['lean'] = H.f('lean', 2.2, 0.55) + 0.8 * math.sin(t * 0.83 + phase * 2)
    p['tilt'] = H.f('tilt', 2.0, 0.5)
    p['hip'] = H.f('hip', 3.0, 0.5)
    br = math.sin(2 * math.pi * t / 3.4 + phase)
    p['hunch'] = H.f('hunch', 3.0, 0.5) + breath * br
    p['head_pitch'] += 1.0 * br
    # a blink as the head starts after the eyes on a big turn
    jump = abs(H.ago('ly', 0.06) - H.ago('ly', 0.24)) + abs(H.ago('lp', 0.06) - H.ago('lp', 0.24))
    tb = max(0.0, min(1.0, (jump - 16.0) / 20.0)) * p['turnblink']
    tb *= 1.0 - max(0.0, min(1.0, (p['eye_big'] - 1.02) / 0.1))        # (not when his eyes are wide with a fright: they stay open)
    ab = auto_blink(t, int(phase * 100)) * (1 - p['noblink'])
    p['lids'] = min(1.0, p['lids'] + (1 - p['lids']) * max(0.92 * tb, ab))
    # the hands and what they hold
    sw = H.f('sw', 3.4, 0.6)
    wl, wr = H.f('hold_l', 6.0, 0.9), H.f('hold_r', 6.0, 0.9)
    hl = lerp(H.f('hl', 3.2, 0.55), hold_state(sw, -1), max(0.0, min(1.0, wl)))
    hr = lerp(H.f('hr', 3.2, 0.55), hold_state(sw, 1), max(0.0, min(1.0, wr)))
    p['sw_now'] = sw
    for key, st in (('hand_l', hl), ('hand_r', hr)):
        # (given in his body's frame; models.twinsen wants them in his seat's)
        bm = M.body_matrix(p)
        p[key] = (bm @ np.append(st[0:3], 1.0))[:3]
        p[key + '_fw'] = (bm @ np.append(unit(st[3:6]), 0.0))[:3]
        p[key + '_palm'] = (bm @ np.append(unit(st[6:9]), 0.0))[:3]
        p[key + '_curl'] = float(max(0.0, min(1.0, st[9]))); p[key + '_spread'] = float(max(0.0, min(1.0, st[10])))
    # the pony tail
    p['tail_lift'] = min(1.15, max(0.0, H.f('tail_lift', 2.4, 0.3)))
    soft = 1 - min(1.0, p['tail_lift'])
    p['tail_sway'] = H.f('tail_sway', 1.6, 0.3) + soft * max(-26.0, min(26.0, 1.5 * H.lag('head_roll', 1.6, 0.3) + 1.2 * H.lag('tilt', 1.5, 0.3)
                                                               + 160.0 * H.lag('x', 1.7, 0.3) * math.cos(math.radians(p['yaw']))))
    p['tail_turn'] = -48.0 + soft * max(-26.0, min(26.0, 0.9 * (hy - H.f('hy', 1.6, 0.3)) + 0.9 * (extra_y - H.f('head_yaw', 1.6, 0.3))))
    p['tail_nod'] = H.f('tail_nod', 2.0, 0.4) + soft * (max(-24.0, min(24.0, 1.4 * (H.f('head_pitch', 1.8, 0.3) - H.f('hp', 1.8, 0.3) - p['head_pitch'] + 1.0 * br)
                                                                      + 1.2 * H.lag('lean', 1.8, 0.3) - 260.0 * H.lag('y', 1.8, 0.3))) + 2.5 * math.sin(t * 2.6))
    return p


def draw_twinsen(s, p):
    """Twinsen from an alive pose (in the ferry's frame). Returns his body's frame and models.twinsen's places (world)."""
    with s.push(tw_root(p)):
        out = M4.twinsen(s, p, sitting=p['sit'], hip=p['hip'])
        out['body'] = s.M @ T(0, 0.0 if p['sit'] else p['hip'], 0) @ M.body_matrix(p)
    return out


def project(s, pts):
    """World places to the picture's pixels: (x, y, depth along the view)."""
    f = unit(s.target - s.eye); r = unit(np.cross(f, s.up)); u = np.cross(r, f)
    th = math.tan(math.radians(s.fov) / 2)
    out = []
    for q in pts:
        v = np.asarray(q, float) - s.eye
        z = float(np.dot(v, f))
        if z < 1e-3:
            out.append((0.0, 0.0, -1.0)); continue
        x = float(np.dot(v, r)) / (z * th * s.w / s.h); y = float(np.dot(v, u)) / (z * th)
        out.append(((0.5 + 0.5 * x) * s.w, (0.5 - 0.5 * y) * s.h, z))
    return out


def render_scene(s, out_png, work, tag, post=None):
    from PIL import Image
    scn = os.path.join(work, '%s.scn' % tag); ppm = scn[:-4] + '.ppm'; dep = scn[:-4] + '.dep'
    s.write(scn)
    subprocess.run([RENDER, scn, ppm] + ([dep] if post else []), check=True)
    im = Image.open(ppm).convert('RGB')
    if post:
        rgb = np.asarray(im, float) / 255.0
        depth = np.fromfile(dep, np.float32).reshape(s.h, s.w)
        im = Image.fromarray((np.clip(post(s, rgb, depth), 0, 1) * 255 + 0.5).astype(np.uint8))
    im.save(out_png)
    for f in (ppm, scn, dep):
        if os.path.exists(f):
            os.remove(f)


def run(argv, frame, total, doc, post=None, tag='f4'):
    def opt(name, default):
        return argv[argv.index(name) + 1] if name in argv else default
    size = tuple(int(v) for v in opt('--size', '640x400').split('x'))
    ss = int(opt('--ss', '3'))
    work = opt('--work', WORK)
    car_tri()
    if argv and argv[0] == 'still':
        i = int(argv[1])
        render_scene(frame(i, size, ss), argv[2], work, '%s_s%04d_%d' % (tag, i, os.getpid()), post)
    elif argv and argv[0] == 'frames':
        out = argv[1]
        os.makedirs(out, exist_ok=True)
        a, b = (int(v) for v in opt('--only', '0-%d' % (total - 1)).split('-'))
        step = int(opt('--step', '1'))
        todo = [i for i in range(a, b + 1, step) if not ('--new' in argv and os.path.exists(os.path.join(out, 'f%04d.png' % i)))]

        def one(i):
            render_scene(frame(i, size, ss), os.path.join(out, 'f%04d.png' % i), work, '%s_%04d_%d' % (tag, i, os.getpid()), post)
        with ThreadPoolExecutor(int(opt('--jobs', '1'))) as ex:
            list(ex.map(one, todo))
        print('rendered', len(todo), 'frames to', out)
    else:
        print(doc)


# ================================================================= the gulls' acting (film 5 has one or two as well)
def gull_look(p, target, share=1.0):
    """Turn a gull's head (pose p, with its pos, yaw, size) to a place (the ferry's frame)."""
    v = (np.linalg.inv(T(*(np.asarray(p['pos'], float) + vec(0, 0.3 * p.get('size', 1.0), 0))) @ Ry(p['yaw']))
         @ np.array([target[0], target[1], target[2], 1.0]))[:3]
    p['head_yaw'] = max(-150.0, min(150.0, math.degrees(math.atan2(v[0], v[2])))) * share
    p['head_pitch'] = -math.degrees(math.atan2(v[1], math.hypot(v[0], v[2]))) * share
    return p


def gull_reach(p, grip, aim):
    """The neck and head that put a gull's beak (its grip) at a place, the beak pointing along `aim` (the ferry's frame)."""
    q = dict(M4.GULL); q.update(p)
    size = q.get('size', 1.0)
    inv = np.linalg.inv(T(*q['pos']) @ Ry(q['yaw']) @ Sc(size))
    g = (inv @ np.array([grip[0], grip[1], grip[2], 1.0]))[:3]
    d = unit((inv @ np.array([aim[0], aim[1], aim[2], 0.0]))[:3])
    cy = 0.155 - 0.05 * q['crouch']
    nb = vec(0, cy, 0) + (Rx(-q['pitch']) @ np.array([0, 0.036, 0.082, 0.0]))[:3]
    hyaw = math.atan2(d[0], d[2]); hpitch = -math.asin(max(-1.0, min(1.0, d[1])))
    R = Ry(math.degrees(hyaw)) @ Rx(math.degrees(hpitch))
    hc = g - (R @ np.array([0, -0.018, 0.118, 0.0]))[:3]
    n = hc - nb
    ln = float(np.linalg.norm(n)); nd = n / max(ln, 1e-6)
    out = dict(neck=max(0.0, min(2.2, (ln - 0.055) / 0.1)), neck_fwd=math.degrees(math.asin(max(-1.0, min(1.0, nd[2])))),
               neck_side=math.degrees(math.atan2(nd[0], nd[1])), head_yaw=math.degrees(hyaw), head_pitch=math.degrees(hpitch))
    return out


def mix(p, q, w, keys_=None):
    """Pose p with q's numbers blended in by w."""
    for k in (keys_ or q):
        if k in q:
            a = p.get(k, M4.GULL.get(k, 0.0))
            p[k] = lerp(np.asarray(a, float), np.asarray(q[k], float), w) if not np.isscalar(a) else lerp(a, q[k], w)
    return p


def tick(t, seed, every=0.9, amp=1.0):
    """A bird's head: small sudden turns, held between (yaw, roll, degrees)."""
    r = np.random.default_rng(seed)
    at = np.cumsum(r.uniform(every * 0.6, every * 1.5, 60)) - r.uniform(0, every)
    j = int(np.searchsorted(at, t))
    yaw = r.uniform(-9, 9, 62) * amp; roll = r.uniform(-7, 7, 62) * amp
    if j == 0:
        return yaw[0], roll[0]
    w = ease((t - at[j - 1]) / 0.08)
    return lerp(yaw[j - 1], yaw[j], w), lerp(roll[j - 1], roll[j], w)


def gull_arrive(t, land, perch, yaw, start, seed=0, size=1.15, beat=3.6):
    """A gull flying in to land on `perch` at time `land` from `start` (places in the ferry's frame), then standing: its
    pose, or None before it is in sight (1.5 s before). The last quarter second it brakes: breast up, wings wide and
    beating, feet out; it lands sunk on its legs, bobs up, shuffles its wings shut."""
    u = t - land
    if u < -1.5:
        return None
    perch = np.asarray(perch, float); start = np.asarray(start, float)
    p = dict(size=size, yaw=yaw, seed=seed)
    if u < 0:
        a = (u + 1.5) / 1.5
        b = a * a * (3 - 2 * a) * 0.35 + a * 0.65                  # (it slows as it comes)
        over = perch + vec(0, 0.5, 0) + (start - perch) * 0.12
        pos = (1 - b) ** 2 * start + 2 * b * (1 - b) * over + b * b * perch
        brake = ease((u + 0.3) / 0.3)
        p.update(M4.flying((t * beat + seed * 0.37) % 1.0, glide=0.0, amp=1.0 + 0.5 * brake))
        p.update(pos=pos, pitch=lerp(4.0, 48.0, brake), neck=lerp(0.2, 0.6, brake), neck_fwd=lerp(62.0, 10.0, brake), tail_fan=brake,
                 legs=1.0 if u > -0.4 else 0.0, lift_l=0.02, lift_r=0.02, foot_l=(-0.04, 0.05 * brake), foot_r=(0.04, 0.05 * brake))
        d = perch - start
        p['yaw'] = lerp(math.degrees(math.atan2(d[0], d[2])), yaw, ease((u + 0.5) / 0.5)) if abs(math.degrees(math.atan2(d[0], d[2])) - yaw) < 180 else yaw
        return p
    sink = math.exp(-u * 9) * math.cos(u * 16)
    fold = ease(u / 0.32)
    fl = 30 * (1 - fold) + 14 * math.sin(u * 30) * (1 - fold)
    p.update(pos=perch, crouch=0.75 * sink, pitch=14 + 16 * sink, wing_l=1 - fold, wing_r=1 - fold, flap_l=fl, flap_r=fl,
             tip_l=-20 * (1 - fold), tip_r=-20 * (1 - fold), tail_fan=1 - fold, tail=10 * math.sin(u * 20) * math.exp(-u * 4),
             neck=0.5 - 0.25 * sink)
    return p


def draw_gull(s, name, p, lod=False):
    """A gull from its pose (pos, yaw, size and models4.GULL's keys)."""
    with s.push(T(*p['pos']) @ Ry(p['yaw']) @ Rz(p.get('bank', 0.0)) @ Sc(p.get('size', 1.15))):
        return M4.gull(s, name, p)


# ================================================================= film 4: the storyboard and its marks
SHOTS = [
    ('leaving', 36),     # the ferry at sea, Citadel astern; Twinsen at the stern with his lunch; a gull glides in
    ('lunch', 54),       # he lifts his sandwich, admires it, opens wide -- the gull lands on the rail beside him; looks are exchanged
    ('snatch', 45),      # close: he shuts his eyes for the bite -- the gull's neck comes out -- snap. He bites air, chews it, looks
    ('grab', 36),        # he winds up and grabs with both arms: the gull hops along the rail; he nearly goes over the edge
    ('sidle', 42),       # he shuffles after it on his seat, looking at the sky; it sidles off, looking at the sea; the rail ends
    ('trick', 57),       # he thinks -- gasps and points at the sky: the gull cranes to see, and he plucks the sandwich from its beak
    ('bite', 33),        # the proud bite, his eyes shut, chewing; behind him gulls land, one after another
    ('flock', 45),       # the whole stern, white with gulls, all looking at him: they lean in as one
    ('away', 33),        # the ferry sails on for the Desert Island under a cloud of gulls
]
TOTAL = sum(n for _, n in SHOTS)


def shot_of(i, shots=None):
    shots = shots or SHOTS
    for name, n in shots:
        if i < n:
            return name, i, n
        i -= n
    return shots[-1][0], shots[-1][1] - 1, shots[-1][1]


def mark(name, u=0.0, shots=None):
    """The film's time (seconds) u into a shot."""
    a = 0
    for nm, n in (shots or SHOTS):
        if nm == name:
            return a / FPS + u
        a += n
    raise KeyError(name)


def fr(n):
    return n / FPS


SEAT_Y, SEAT_Z = D + 0.005, -M.HL + 0.2
X0 = -0.05                       # where he sits (the ferry's x) to begin with
RAIL_Y, RAIL_Z = D + 0.537, -(M.HL - 0.10)
GYAW = 158.0                     # the gull on the rail: facing astern, a little toward him
G_SIZE = 1.15

LIFT = (2.2, 3.0)                # he lifts the sandwich to look at it
ANT = (3.2, 3.75)                # ... and opens wide
LAND = fr(59)                    # the gull lands on the rail
EYE = LAND + 0.2                 # his eyes go to it
GLOOK = 4.8                      # the gull's head: to the sandwich
GUARD = 5.0                      # he takes it out of its sight
GAWAY = 5.3                      # the gull looks at the sky
GSTEP = (5.5, 5.9)               # ... and sidles a step nearer
HMPH = mark('snatch', 0.0)
ANT2 = (HMPH + 0.5, HMPH + 1.3)  # he shuts his eyes and opens wide again
SNAP = fr(110)                   # the gull has it
CLACK = fr(112)                  # his teeth meet
EYES = SNAP + 0.75               # he opens his eyes
LOOKG = EYES + 0.45              # ... and finds the gull
WIND = (mark('grab', 0.0), mark('grab', 0.5))
LUNGE = fr(143)
CLAP = fr(145)
RECOVER = (LUNGE + 0.9, LUNGE + 1.4)
INNOCENT = mark('sidle', 0.0)
SCOOT = (INNOCENT + 0.45, INNOCENT + 1.45, INNOCENT + 1.68)       # his three shuffles
GSID = (INNOCENT + 0.9, INNOCENT + 1.75)                           # the gull's two answers
BONK = SCOOT[2] + 0.42
THINK = (mark('trick', 0.0), mark('trick', 0.7))
IDEA = THINK[1]
SLY = IDEA + 0.3
GASP = mark('trick', 1.3)
GLOOKS = GASP + 0.4
CRANE = GLOOKS + 0.2
SIDE_EYE = CRANE + 0.25
PLUCK = fr(249)
SMUG = PLUCK + 0.3
GBACK = PLUCK + 0.5
GBEAK = GBACK + 0.2
TROPHY = (mark('bite', 0.0), mark('bite', 0.45))
BITE = fr(281)
ONE_EYE = mark('bite', 1.9)
FROZEN = mark('flock', 0.0)
GULP = mark('flock', 1.0)
LEAN_IN = mark('flock', 1.35)
HUG = mark('flock', 1.7)
NOSE = mark('flock', 2.1)
END = TOTAL / FPS

G_X = (-0.72, -0.62, -1.0, -1.11, -1.2)      # the gull's places along the rail: landing, a step nearer, after its hop, its sidles
P_SKY = vec(2.6, 3.4, -6.0)                   # where he points
G_AIM = unit(vec(0.9, 0.3, -0.33))            # the way the gull cranes to see it (a cheat: more along the rail, toward him)
PLUCK_PT = vec(-0.84, D + 0.83, -2.80)        # where the sandwich hangs as the gull cranes to see: at his shoulder


def seat_x(t):
    return X0 + keys(t, [(SCOOT[0], 0.0), (SCOOT[0] + 0.25, -0.15), (SCOOT[1], -0.15), (SCOOT[1] + 0.2, -0.28), (SCOOT[2], -0.28),
                         (SCOOT[2] + 0.2, -0.40)])


def gull_x(t):
    return keys(t, [(GSTEP[0], G_X[0]), (GSTEP[1], G_X[1]), (SNAP + 0.5, G_X[1]), (SNAP + 0.9, G_X[0]),
                    (LUNGE - 0.02, G_X[0]), (LUNGE + 0.42, G_X[2]), (GSID[0], G_X[2]), (GSID[0] + 0.36, G_X[3]),
                    (GSID[1], G_X[3]), (GSID[1] + 0.36, G_X[4])])


def gull_head_at(t):
    return vec(gull_x(t), RAIL_Y + 0.33, RAIL_Z - 0.04)


# ---------------------------------------------------------------- Twinsen's part
SW_LAP = (0.0, 0.14, 0.26, -20.0, 0.0, 0.0)
SW_SHOW = (0.0, 0.30, 0.36, -58.0, 0.0, 0.0)
SW_MOUTH = (0.0, 0.385, 0.285, -30.0, 0.0, 0.0)
SW_GUARD = (-0.2, 0.25, 0.16, -20.0, 40.0, 0.0)
SW_MOUTH2 = (0.13, 0.385, 0.3, -30.0, -24.0, 0.0)
SW_CHEST = (0.0, 0.2, 0.2, -30.0, 0.0, 0.0)
SW_TROPHY = (0.2, 0.52, 0.2, -50.0, -30.0, 0.0)
SW_BITE = (0.1, 0.395, 0.25, -22.0, -38.0, 0.0)
SW_HUG = (-0.05, 0.2, 0.13, -70.0, 20.0, 0.0)


def tw_raw(t):
    p = dict(x=seat_x(t), y=SEAT_Y, z=SEAT_Z, yaw=180.0, sit=True, smile=0.4)
    for sc in SCOOT:
        p['y'] += 0.085 * pulse(t, sc, 0.22)
    gh = gull_head_at(t)
    to_gull = look_to(p, gh)
    swing = keys(t, [(ANT[0], 1.0), (LAND + 0.1, 0.0), (HMPH, 0.0), (HMPH + 0.4, 0.5), (ANT2[1], 0.3), (SNAP, 0.0), (BITE + 0.3, 0.0), (BITE + 0.8, 1.0),
                     (ONE_EYE, 1.0), (ONE_EYE + 0.2, 0.0)])
    p['leg_l'] = 14 * math.sin(t * 2.3) * swing
    p['leg_r'] = 14 * math.sin(t * 2.3 + 2.4) * swing

    # ---- attitudes: how much of each he is (0..1)
    admire = env(t, LIFT[0] + 0.2, ANT[0], 0.3, 0.2)
    wide1 = env(t, ANT[0], GUARD - 0.1, ANT[1] - ANT[0], 0.12)             # mouth wide for the bite (he stays so, frozen)
    shut1 = env(t, ANT[0] + 0.15, EYE - 0.02, 0.3, 0.07)                  # his eyes shut for it
    side = env(t, EYE, GUARD, 0.07, 0.1)                                  # his eyes on the gull, his head still
    guard = env(t, GUARD, HMPH, 0.2, 0.3)
    hmph = env(t, HMPH, ANT2[0] + 0.1, 0.25, 0.25)
    wide2 = env(t, ANT2[0] + 0.2, CLACK - 0.07, 0.6, 0.06)
    shut2 = env(t, ANT2[0], EYES, 0.3, 0.1)
    munch = env(t, CLACK, EYES - 0.1, 0.05, 0.1)
    puzzled = env(t, EYES, LOOKG, 0.1, 0.1)
    shock = env(t, LOOKG + 0.1, WIND[0], 0.1, 0.2)
    wind = env(t, WIND[0], LUNGE, 0.3, 0.05)
    lunge = env(t, LUNGE, LUNGE + 0.25, 0.07, 0.2)
    wobble = env(t, CLAP, RECOVER[0], 0.1, 0.4)
    glare = env(t, RECOVER[0] + 0.2, INNOCENT, 0.2, 0.3)
    innocent = env(t, INNOCENT + 0.1, BONK, 0.3, 0.08)
    bonk = env(t, BONK, BONK + 0.35, 0.05, 0.3)
    stuck = env(t, BONK + 0.2, THINK[0] + 0.1, 0.2, 0.2)
    think = env(t, THINK[0] + 0.1, IDEA, 0.25, 0.08)
    idea = env(t, IDEA, SLY, 0.08, 0.15)
    sly = env(t, SLY, GASP, 0.15, 0.1)
    gasp = env(t, GASP, PLUCK - 0.05, 0.1, 0.15)
    point = env(t, GASP + 0.05, PLUCK + 0.15, 0.13, 0.3)
    sideeye2 = env(t, SIDE_EYE, PLUCK + 0.1, 0.08, 0.1)
    reach = env(t, SIDE_EYE + 0.15, PLUCK, 0.2, 0.02)
    smug = env(t, SMUG, TROPHY[0] + 0.1, 0.25, 0.2)
    trophy = env(t, TROPHY[0], BITE - 0.2, 0.35, 0.15)
    bite_open = env(t, BITE - 0.35, BITE - 0.05, 0.2, 0.06)
    chomp = pulse(t, BITE - 0.08, 0.3)
    chew = env(t, BITE + 0.05, GULP, 0.1, 0.1)
    bliss = env(t, TROPHY[0] + 0.2, ONE_EYE, 0.25, 0.08)
    one_eye = env(t, ONE_EYE, FROZEN + 0.1, 0.1, 0.1)
    frozen = env(t, FROZEN, 99.0, 0.1, 0.2)
    gulp = pulse(t, GULP, 0.4)
    hug = env(t, HUG, 99.0, 0.25, 0.2)
    nose = env(t, NOSE + 0.1, 99.0, 0.2, 0.2)

    # ---- where he looks: (degrees to his +x, up), and how much of it his head does
    at_sw = (0.0, -24.0)
    looks = [(0.0, at_sw), (LIFT[0], at_sw), (LIFT[1], (0.0, -6.0)), (EYE, (0.0, -6.0)), (EYE + 0.07, to_gull),
             (HMPH, to_gull), (HMPH + 0.2, (-12.0, 8.0)), (ANT2[0], (-10.0, 6.0)), (ANT2[0] + 0.3, (0.0, -4.0)), (EYES, (0.0, -4.0)),
             (EYES + 0.08, (0.0, -34.0)), (LOOKG, (0.0, -34.0)), (LOOKG + 0.07, to_gull), (INNOCENT + 0.15, to_gull),
             (INNOCENT + 0.3, (-38.0, 26.0)), (GSID[0] + 0.2, (-38.0, 26.0)), (GSID[0] + 0.3, (20.0, 2.0)), (SCOOT[1] - 0.2, (20.0, 2.0)),
             (SCOOT[1] - 0.1, (-34.0, 30.0)), (BONK, (-30.0, 28.0)), (BONK + 0.07, (62.0, -30.0)), (BONK + 0.45, to_gull),
             (THINK[0] + 0.15, to_gull), (THINK[0] + 0.3, (-22.0, 30.0)), (IDEA - 0.05, (-26.0, 30.0)), (IDEA, (0.0, 4.0)),
             (SLY, (0.0, 4.0)), (SLY + 0.07, to_gull), (GASP - 0.05, to_gull), (GASP, (-64.0, 40.0)), (SIDE_EYE, (-64.0, 40.0)),
             (SIDE_EYE + 0.07, (38.0, 18.0)), (PLUCK + 0.1, (38.0, 18.0)), (PLUCK + 0.3, (4.0, 0.0)), (SMUG + 0.5, (4.0, 0.0)),
             (SMUG + 0.6, to_gull), (TROPHY[0], to_gull), (TROPHY[0] + 0.1, (0.0, 16.0)), (ONE_EYE, (0.0, 6.0)),
             (ONE_EYE + 0.07, (30.0, 10.0)), (FROZEN + 0.25, (30.0, 10.0)), (FROZEN + 0.32, (-48.0, 12.0)), (FROZEN + 0.75, (-48.0, 12.0)),
             (FROZEN + 0.82, (44.0, 30.0)), (LEAN_IN, (44.0, 30.0)), (LEAN_IN + 0.3, (-20.0, 20.0)), (HUG, (-20.0, 20.0)), (HUG + 0.3, (30.0, 24.0)),
             (NOSE, (30.0, 24.0)), (NOSE + 0.1, to_gull)]
    # (the look jumps: the eyes dart, the springs bring the head after them)
    ly, lp = look_track(t, looks)
    p['look'] = (ly, lp)
    at_gull = 1.0 if abs(ly - to_gull[0]) < 1.0 else 0.0
    p['head_share'] = 0.7 - 0.25 * at_gull - 0.6 * side * (1 - 0.4 * at_gull) - 0.3 * sly - 0.55 * sideeye2 - 0.5 * frozen * (1 - nose) - 0.3 * one_eye + 0.1 * gasp
    p['body_share'] = 0.15 * (1 - side) * (1 - frozen) * (1 - 0.5 * at_gull)
    p['head_share'] = max(0.08, p['head_share'])
    p['pitch_share'] = 0.7 - 0.35 * at_gull

    # ---- the face
    p['smile'] = (0.4 + 0.5 * admire - 0.7 * side - 0.9 * guard - 0.5 * hmph + 0.4 * shut2 - 0.9 * puzzled - 0.9 * shock - 1.0 * wind - 0.9 * lunge
                  - 0.7 * wobble - 1.1 * glare - 0.3 * innocent - 0.9 * bonk - 1.0 * stuck - 0.5 * think + 0.5 * idea + 0.5 * sly - 0.4 * gasp
                  + 0.6 * smug + 0.5 * trophy + 0.5 * bliss - 0.9 * frozen)
    p['smile'] = max(-1.0, min(1.0, p['smile']))
    p['smirk'] = 0.5 * think + 0.6 * sly + 0.5 * smug - 0.3 * hmph
    p['mouth_open'] = max(0.0, min(1.0, 0.95 * wide1 + 0.95 * wide2 + 0.3 * munch * max(0.0, math.sin((t - CLACK) * 22)) + 0.55 * shock * env(t, LOOKG + 0.15, LOOKG + 0.5, 0.1, 0.2)
                                   + 0.25 * lunge + 0.35 * wobble + 0.75 * gasp + 0.95 * bite_open + 0.12 * innocent
                                   + 0.3 * frozen * env(t, FROZEN, GULP - 0.1, 0.05, 0.1) + 0.2 * nose))
    p['mouth_wide'] = 1.0 - 0.15 * wide1 - 0.15 * wide2 - 0.35 * gasp - 0.45 * innocent + 0.25 * glare + 0.2 * smug - 0.2 * frozen
    p['lids'] = max(0.0, min(1.0, 0.1 - 0.08 * admire + shut1 + shut2 - 0.1 * side + 0.25 * guard + 0.3 * hmph - 0.1 * shock + 0.2 * glare
                             + 0.32 * innocent + 0.3 * stuck + 0.38 * sly - 0.1 * gasp + 0.42 * smug + bliss * 0.95 - 0.1 * frozen
                             + 0.9 * pulse(t, CLAP - 0.03, 0.2) + 0.9 * pulse(t, BONK, 0.25) + 0.8 * gulp))
    p['lids_low'] = 0.3 * glare + 0.3 * guard + 0.35 * sly + 0.3 * smug + 0.45 * bliss + 0.3 * stuck
    p['lid_tilt'] = (-10 * guard - 6 * hmph - 12 * wind - 14 * glare - 8 * stuck + 12 * shock + 10 * wobble + 6 * puzzled - 6 * sly - 5 * smug
                     + 12 * frozen + 6 * gasp + 4 * bliss)
    p['eye_big'] = 1.0 + 0.12 * admire + 0.14 * side + 0.2 * shock + 0.12 * lunge + 0.2 * wobble + 0.2 * idea + 0.22 * gasp + 0.2 * frozen + 0.08 * puzzled
    p['pupil'] = 1.0 - 0.3 * side - 0.4 * shock - 0.3 * wobble - 0.45 * frozen + 0.15 * admire
    p['brow_up'] = (0.8 * admire + 0.5 * shut1 + 0.5 * side - 0.7 * guard + 0.4 * hmph + 0.5 * shut2 + 0.3 * puzzled + 1.0 * shock - 0.8 * wind - 0.4 * lunge
                    + 0.9 * wobble - 0.9 * glare + 0.7 * innocent - 0.5 * stuck + 0.2 * think + 1.0 * idea + 1.0 * gasp + 0.4 * smug + 0.7 * trophy
                    + 0.5 * bliss + 0.9 * frozen + 0.6 * one_eye)
    p['brow_in'] = (-0.8 * guard - 0.9 * wind - 1.0 * glare - 0.8 * stuck + 0.8 * shock + 0.6 * wobble + 0.5 * puzzled - 0.5 * sly + 0.9 * frozen
                    + 0.4 * gasp - 0.6 * lunge + 0.5 * bonk)
    p['brow_asym'] = 0.5 * side + 0.6 * think + 0.5 * sly + 0.45 * smug + 0.5 * one_eye - 0.4 * puzzled
    p['chew'] = 0.0
    p['puff'] = chew * (0.9 * math.sin((t - BITE) * 2 * math.pi * 2.2)) * (1 - 0.7 * frozen) + 0.7 * frozen * env(t, FROZEN, GULP, 0.05, 0.1)
    if one_eye > 0 or frozen > 0:
        p['noblink'] = 1.0
    p['tail_lift'] = 0.9 * env(t, LOOKG + 0.12, LOOKG + 0.6, 0.06, 0.3) + 0.8 * env(t, CLAP, CLAP + 0.5, 0.06, 0.3) + 1.0 * env(t, IDEA, IDEA + 0.3, 0.06, 0.25) \
        + 0.9 * frozen * env(t, FROZEN + 0.05, 99, 0.1, 0.1)

    # ---- the body
    p['lean'] = (4 + 6 * admire + 10 * wide1 * (1 - side) + 4 * side - 6 * guard - 8 * hmph + 12 * wide2 + 14 * pulse(t, CLACK - 0.1, 0.35) - 6 * shock
                 - 10 * wind + 12 * lunge + 2 * wobble + 4 * glare + 10 * pulse(t, SCOOT[0] + 0.1, 0.3) + 8 * pulse(t, SCOOT[1] + 0.1, 0.4)
                 + 8 * think - 6 * idea - 12 * gasp * (1 - reach) + 14 * reach - 9 * trophy + 16 * chomp - 4 * bliss - 8 * frozen - 5 * hug)
    p['twist'] = -22 * guard - 26 * wind + 30 * lunge + 14 * wobble * math.sin((t - CLAP) * 9) - 14 * point + 16 * reach - 12 * hug
    p['tilt'] = (16 * wind - 26 * lunge - 15 * wobble * (0.5 + 0.5 * math.cos((t - CLAP) * 8.5)) - 7 * pulse(t, SCOOT[0], 0.3) - 7 * pulse(t, SCOOT[1], 0.25)
                 - 8 * pulse(t, SCOOT[2], 0.25) + 9 * bonk * math.cos((t - BONK) * 14) + 7 * point * (1 - reach) - 24 * reach + 6 * nose)
    p['hunch'] = (0.3 * side + 0.7 * guard + 0.2 * wide2 + 0.8 * shock + 0.6 * wind + 0.5 * wobble + 0.6 * stuck + 0.9 * idea + 0.5 * gasp
                  + 0.3 * smug + 0.9 * frozen + 0.5 * hug + 0.5 * innocent)
    p['head_roll'] = (8 * admire * math.sin((t - LIFT[0]) * 3.0) - 8 * hmph + 6 * shut2 + 9 * puzzled - 12 * think + 8 * sly + 7 * smug
                      - 6 * trophy + 5 * bliss * math.sin((t - BITE) * 4.4) - 10 * innocent * math.sin((t - INNOCENT) * 2.2))
    p['head_pitch'] = (-5 * admire + 9 * wide1 - 12 * hmph + 6 * wide2 + 16 * pulse(t, CLACK - 0.08, 0.3) - 9 * trophy + 20 * chomp
                       + 4 * chew * abs(math.sin((t - BITE) * 2 * math.pi * 2.2)) - 4 * smug + 10 * gulp)
    p['head_yaw'] = -6 * smug + 30 * bonk * 0
    if wobble > 0:
        k = (t - CLAP)
        p['leg_l'] = 46 * wobble * math.sin(k * 12); p['leg_r'] = -46 * wobble * math.sin(k * 12 + 0.8)
    if lunge > 0:
        p['leg_l'] += -20 * lunge; p['leg_r'] += -26 * lunge
    p['leg_l'] += 24 * pulse(t, SCOOT[0], 0.25) + 24 * pulse(t, SCOOT[1], 0.2) + 24 * pulse(t, SCOOT[2], 0.2) - 16 * frozen
    p['leg_r'] += 30 * pulse(t, SCOOT[0] + 0.04, 0.25) + 30 * pulse(t, SCOOT[1] + 0.04, 0.2) + 30 * pulse(t, SCOOT[2] + 0.04, 0.2) - 12 * frozen

    # ---- the sandwich in his hands, and his hands without it
    p['sw'] = keys(t, [(LIFT[0], SW_LAP), (LIFT[1], SW_SHOW), (ANT[0], SW_SHOW), (ANT[1], SW_MOUTH), (GUARD, SW_MOUTH), (GUARD + 0.25, SW_GUARD),
                       (HMPH + 0.1, SW_GUARD), (ANT2[0], SW_SHOW), (ANT2[0] + 0.2, SW_SHOW), (ANT2[1] - 0.05, SW_MOUTH2), (SNAP + 0.3, SW_MOUTH2),
                       (PLUCK, tuple(to_body(tw_fin(dict(p, lean=p['lean'], twist=p['twist'])), PLUCK_PT)) + (-10.0, -50.0, 0.0)),
                       (PLUCK + 0.3, SW_CHEST), (TROPHY[0], SW_CHEST), (TROPHY[1], SW_TROPHY), (BITE - 0.3, SW_TROPHY), (BITE - 0.03, SW_BITE),
                       (BITE + 0.08, SW_BITE), (BITE + 0.3, SW_CHEST), (HUG, SW_CHEST), (HUG + 0.25, SW_HUG)])
    has = 1.0 if (t < SNAP or t >= PLUCK) else 0.0
    p['hold_r'] = has
    p['hold_l'] = has * (1.0 if t < SNAP else env(t, PLUCK + 0.22, TROPHY[1] + 0.1, 0.1, 0.12) + env(t, FROZEN + 0.3, 99, 0.2, 0.1))
    # his hands empty: still holding what is gone; then fists, a grab, the windmill, his knees, his chin, the point
    was_l, was_r = hold_state(SW_MOUTH2, -1), hold_state(SW_MOUTH2, 1)
    lap_l = hs((-0.12, 0.09, 0.2), (0.3, 0.2, 1), (0.2, 1, 0), 0.25, 0.6)
    lap_r = hs((0.12, 0.09, 0.2), (-0.3, 0.2, 1), (-0.2, 1, 0), 0.25, 0.6)
    back_l = hs((-0.34, 0.3, -0.02), (-0.6, 0.5, 0.4), (0.3, 0, 1), 0.15, 0.8)
    back_r = hs((-0.1, 0.34, 0.24), (-0.5, 0.4, 0.7), (-0.3, 0, 1), 0.15, 0.8)
    g0 = vec(G_X[0], RAIL_Y + 0.16, RAIL_Z)
    q = tw_fin(dict(p))
    gb = to_body(q, g0)
    grab_l = hs(gb + vec(-0.05, 0.0, 0.03), (1, 0.15, 0), (0.2, 0, -1), 0.55, 0.4)
    grab_r = hs(gb + vec(0.02, 0.0, -0.04), (1, 0.15, 0.2), (-0.2, 0, 1), 0.55, 0.4)
    k = (t - CLAP) * 13
    mill_l = hs((-0.2 - 0.05 * math.sin(k), 0.36 + 0.2 * math.sin(k), 0.1 + 0.2 * math.cos(k)), (-0.3, math.sin(k), math.cos(k)), (0, 0, 1), 0.05, 1.0)
    mill_r = hs((0.24 + 0.05 * math.sin(k + 2.6), 0.36 + 0.2 * math.sin(k + 2.6), 0.1 + 0.2 * math.cos(k + 2.6)), (0.3, math.sin(k + 2.6), math.cos(k + 2.6)), (0, 0, 1), 0.05, 1.0)
    fist_l = hs((-0.16, 0.06, 0.2), (0.2, 0.1, 1), (0, -1, 0), 0.95, 0.0)
    fist_r = hs((0.16, 0.06, 0.2), (-0.2, 0.1, 1), (0, -1, 0), 0.95, 0.0)
    knee_l, knee_r = sit_rest(-1), sit_rest(1)
    edge_l = hs((-0.19, -0.04, 0.05), (-0.3, -0.1, 1), (0, -1, 0), 0.5, 0.3)        # on the deck's edge beside him, for a shuffle
    edge_r = hs((0.19, -0.04, 0.05), (0.3, -0.1, 1), (0, -1, 0), 0.5, 0.3)
    chin_l = hs((-0.045, 0.39, 0.15), (0.35, 1, -0.1), (0.5, 0, -1), 0.8, 0.0)
    up_l = hs((-0.24, 0.5, 0.12), (0.0, 1, 0.1), (0.2, 0, 1), 0.85, 0.0)           # a finger up (a fist: he has no pointing finger)
    sky = unit(to_body(q, P_SKY) - vec(-0.17, 0.3, 0.0))
    tremble = 0.012 * math.sin(t * 40) * gasp
    point_l = hs(vec(-0.17, 0.3, 0.0) + sky * 0.42 + vec(0, tremble, 0), sky, np.cross(sky, (0, 0, 1)), 0.05, 0.2)
    sneak_r = hs((0.2, 0.3, 0.22), (0.4, 0.6, 0.6), (-0.6, 0, 1), 0.3, 0.6)
    pump_l = hs((-0.27, 0.3 + 0.03 * math.sin(t * 9), 0.12), (0.0, 1, 0.2), (1, 0, 0), 0.95, 0.0)        # a fist of triumph
    shrug_l = hs((-0.2, 0.2, 0.26), (-0.4, 0.3, 1), (0.1, 1, 0.1), 0.15, 0.7)
    shrug_r = hs((0.2, 0.2, 0.26), (0.4, 0.3, 1), (-0.1, 1, 0.1), 0.15, 0.7)
    p['hl'] = keys(t, [(SNAP, was_l), (EYES + 0.1, was_l), (EYES + 0.3, shrug_l), (LOOKG + 0.3, shrug_l), (WIND[0], fist_l), (WIND[1], back_l),
                       (LUNGE, back_l), (CLAP, grab_l), (CLAP + 0.12, grab_l), (CLAP + 0.25, mill_l), (RECOVER[0], mill_l), (RECOVER[1], fist_l),
                       (INNOCENT, fist_l), (INNOCENT + 0.3, edge_l), (BONK + 0.3, edge_l), (THINK[0] + 0.1, knee_l), (THINK[0] + 0.4, chin_l),
                       (IDEA - 0.05, chin_l), (IDEA + 0.1, up_l), (SLY, up_l), (SLY + 0.25, knee_l), (GASP, knee_l), (GASP + 0.15, point_l),
                       (PLUCK + 0.12, point_l), (PLUCK + 0.4, hold_state(SW_CHEST, -1)), (TROPHY[1], hold_state(SW_CHEST, -1)),
                       (TROPHY[1] + 0.3, pump_l), (ONE_EYE, pump_l), (FROZEN + 0.4, hold_state(SW_CHEST, -1))])
    wig = 0.25 * math.sin((t - EYES) * 26) * puzzled
    p['hr'] = keys(t, [(SNAP, was_r), (EYES + 0.1, was_r), (EYES + 0.3, shrug_r), (LOOKG + 0.3, shrug_r), (WIND[0], fist_r), (WIND[1], back_r),
                       (LUNGE, back_r), (CLAP, grab_r), (CLAP + 0.12, grab_r), (CLAP + 0.25, mill_r), (RECOVER[0], mill_r), (RECOVER[1], fist_r),
                       (INNOCENT, fist_r), (INNOCENT + 0.3, edge_r), (BONK + 0.3, edge_r), (THINK[0] + 0.1, knee_r), (SIDE_EYE + 0.1, knee_r),
                       (PLUCK - 0.2, sneak_r), (PLUCK, hold_state(p['sw'], 1))])
    p['hl'][9] += wig; p['hr'][9] -= wig
    return tw_fin(p)


def tw_now(t):
    return tw_alive(tw_raw, t)


# ---------------------------------------------------------------- the gull's part
def gull1(t):
    """The gull that takes the sandwich: its pose at t (None before it is in sight)."""
    if t < LAND:
        start = vec(-7.5, 3.6, -9.5)
        p = gull_arrive(t + 1.5 * 0, LAND, (G_X[0], RAIL_Y, RAIL_Z), GYAW, start, seed=1, size=G_SIZE)
        if p is None:      # (far off in the first shot: gliding in)
            a = t / max(1e-6, LAND - 1.5)
            far = vec(-13.0, 4.6, -15.0)
            pos = lerp(far, start, a)
            p = dict(size=G_SIZE, pos=pos, yaw=math.degrees(math.atan2(start[0] - far[0], start[2] - far[2])))
            p.update(M4.flying((t * 2.2) % 1.0, glide=0.75))
        return p
    p = gull_arrive(t, LAND, (G_X[0], RAIL_Y, RAIL_Z), GYAW, vec(-7.5, 3.6, -9.5), seed=1, size=G_SIZE)
    x = gull_x(t)
    p['pos'] = vec(x, RAIL_Y, RAIL_Z)
    # its feet: a step for every 0.06 it moves along the rail; a hop over his grab
    ph = (x / 0.06) % 1.0
    moving = abs(gull_x(t + 0.03) - gull_x(t - 0.03)) > 0.002
    if moving:
        p['lift_l'] = 0.018 * max(0.0, math.sin(2 * math.pi * ph)); p['lift_r'] = 0.018 * max(0.0, -math.sin(2 * math.pi * ph))
        p['crouch'] = p.get('crouch', 0.0) + 0.12 * abs(math.sin(2 * math.pi * ph))
        p['tail'] = 8 * math.sin(2 * math.pi * ph)
    hop = pulse(t, LUNGE - 0.03, 0.46)
    if hop > 0:
        p['pos'] = p['pos'] + vec(0, 0.26 * hop, 0)
        op = env(t, LUNGE - 0.03, LUNGE + 0.36, 0.06, 0.15)
        fl = 40 * math.sin((t - LUNGE) * 2 * math.pi * 5.0)
        p.update(wing_l=op, wing_r=op, flap_l=fl, flap_r=fl, tip_l=-20, tip_r=-20, lift_l=0.03 * hop, lift_r=0.03 * hop, tail_fan=op)
    sink = math.exp(-max(0.0, t - (LUNGE + 0.43)) * 9) * math.cos((t - LUNGE - 0.43) * 16) if t > LUNGE + 0.43 else 0.0
    p['crouch'] = p.get('crouch', 0.0) + 0.6 * sink
    # where its head is turned: sudden, then still. Each: (when, yaw, pitch, roll, neck, gaze x) -- yaw + toward him
    him = 62.0
    marks = [(LAND + 0.25, 0, 0, 0, 0.5, 0.0), (GLOOK, him, 18, 14, 0.7, 0.3), (GAWAY, -64, -22, 0, 0.55, 0.0), (HMPH + 0.6, him, 14, 10, 0.6, 0.3),
             (SNAP + 0.3, -8, -8, 0, 0.75, 0.0), (LOOKG + 0.25, -8, -8, 0, 0.75, 0.9), (LOOKG + 0.6, -30, -14, 0, 0.7, 0.0),
             (LUNGE + 0.6, 70, 6, -12, 0.8, 0.4), (RECOVER[1], 0, -6, 0, 0.6, 0.0), (INNOCENT + 0.5, 0, -6, 0, 0.6, 0.9),
             (GSID[0] - 0.1, -70, -16, 0, 0.6, 0.0), (GSID[0] + 0.5, 0, -4, 0, 0.55, 0.8), (GSID[1] - 0.08, -75, -20, 0, 0.6, 0.0),
             (BONK - 0.2, -50, 44, 0, 0.8, 0.0), (BONK + 0.1, 74, 4, 12, 0.85, 0.3), (IDEA + 0.1, 74, 4, -14, 0.85, 0.3),
             (GBACK, 0, 0, 0, 0.6, 0.0), (GBEAK, 0, 40, 0, 0.35, 0.0), (GBEAK + 0.45, 78, 8, 0, 1.0, 0.3),
             (ONE_EYE - 0.3, 20, -30, 0, 0.9, 0.0), (FROZEN, 74, 10, 10, 0.9, 0.3), (LEAN_IN + 0.25, 74, 14, -16, 1.0, 0.3)]
    cur = (0, 0, 0, 0.5, 0.0)
    for j, mk in enumerate(marks):
        if t >= mk[0]:
            w = ease((t - mk[0]) / 0.09)
            prev = marks[j - 1][1:] if j else cur
            cur = tuple(lerp(a, b, w) for a, b in zip(prev, mk[1:]))
    ty, tr = tick(t, 5, 1.1, 0.5)
    p.update(head_yaw=cur[0] + ty, head_pitch=cur[1], head_roll=cur[2] + tr, neck=cur[3] + p.get('neck', 0.5) - 0.5, gaze=(-cur[4], 0.0))
    # the snatch: the neck comes out, slowly, then all at once
    spt = snatch_pt()
    w = keys(t, [(SNAP - 0.5, 0.0), (SNAP - 0.12, 0.3), (SNAP - 0.07, 0.25), (SNAP, 1.0), (SNAP + 0.05, 1.0), (SNAP + 0.22, 0.0)])
    if w > 0:
        aim = unit(spt - (p['pos'] + vec(0, 0.3, 0)))
        mix(p, gull_reach(p, spt - aim * 0.02, aim), w)
        p['crouch'] = p.get('crouch', 0.0) + 0.5 * w
        p['pitch'] = p.get('pitch', 14.0) - 10 * w
    p['beak'] = keys(t, [(SNAP - 0.14, 0.0), (SNAP - 0.04, 1.0), (SNAP, 0.25), (PLUCK, 0.25), (PLUCK + 0.05, 0.6), (GBACK, 0.6), (GBEAK + 0.1, 0.0)]) \
        + 0.8 * pulse(t, GBEAK + 0.14, 0.12) + 0.8 * pulse(t, GBEAK + 0.3, 0.12) + 0.5 * pulse(t, RECOVER[1] + 0.1, 0.12) + 0.5 * pulse(t, RECOVER[1] + 0.26, 0.12)
    p['head_pitch'] -= 22 * pulse(t, RECOVER[1] + 0.08, 0.16) + 22 * pulse(t, RECOVER[1] + 0.24, 0.16)
    # the trick: its head snaps round to where he points; then it cranes to see, the sandwich hanging at his shoulder
    w = keys(t, [(GLOOKS, 0.0), (GLOOKS + 0.09, 0.35), (CRANE, 0.35), (CRANE + 0.3, 1.0), (GBACK - 0.02, 1.0), (GBACK + 0.1, 0.0)])
    if w > 0:
        aim = G_AIM
        grip = PLUCK_PT - (sandwich_in_beak(aim) @ np.array([0, 0, 0, 1.0]))[:3]
        r = gull_reach(p, grip, aim)
        mix(p, dict(head_yaw=r['head_yaw'], head_pitch=r['head_pitch'], head_roll=0.0), min(1.0, w / 0.35))
        mix(p, dict(neck=r['neck'], neck_fwd=r['neck_fwd'], neck_side=r['neck_side']), max(0.0, (w - 0.35) / 0.65))
        p['pitch'] = p.get('pitch', 14.0) - 6 * w
    p['pupil'] = 1.0 - 0.45 * env(t, GBEAK, GBEAK + 0.5, 0.05, 0.1)
    p['lid_tilt'] = -16 * env(t, GBEAK + 0.45, ONE_EYE, 0.08, 0.3)
    p['lids'] = 0.3 * env(t, SNAP + 0.3, LOOKG + 0.6, 0.1, 0.1) + 0.3 * env(t, GBEAK + 0.45, ONE_EYE, 0.08, 0.3) + 0.9 * blink(t, GBACK - 0.1, 0.14) \
        + 0.9 * auto_blink(t, 77, 1.6, 3.2) * 0.0
    # the end: it leans down into his face
    w = env(t, NOSE, 99, 0.25, 0.1)
    if w > 0:
        tp = tw_raw(t)
        nose_pt = (tw_body(tp) @ np.array([0.03, 0.56, 0.26, 1.0]))[:3]
        aim = unit(nose_pt - (p['pos'] + vec(0, 0.3, 0)))
        mix(p, gull_reach(p, nose_pt - aim * 0.02, aim), w)
        p['crouch'] = p.get('crouch', 0.0) + 0.4 * w
    w = env(t, LEAN_IN, NOSE, 0.2, 0.1)
    p['neck'] += 0.4 * w; p['neck_fwd'] = p.get('neck_fwd', 8.0) + 16 * w
    p['hold'] = SNAP <= t < PLUCK
    return p


def sandwich_in_beak(aim=None):
    """The sandwich's frame in a beak's grip (held by an edge, hanging a little)."""
    return T(0, -0.004, 0.064) @ Rx(-8)


_SNATCH = []


def snatch_pt():
    """Where he holds the sandwich as the gull takes it (the ferry's frame)."""
    if not _SNATCH:
        q = tw_raw(SNAP)
        _SNATCH.append((tw_body(q) @ sw_matrix(q['sw']) @ np.array([0, 0, 0.0, 1.0]))[:3])
    return _SNATCH[0]


def sandwich_world(t, tp, tw_out, g1_out):
    """Where the sandwich is (its frame, the ferry's) and how bitten."""
    bitten = 1 if t >= BITE else 0
    hands = tw_out['body'] @ sw_matrix(tp['sw_now'])
    if g1_out is None:
        return hands, bitten
    beak = g1_out['beak'] @ sandwich_in_beak()
    if t < SNAP:
        return hands, bitten
    if t < PLUCK:
        w = ease((t - SNAP) / 0.1)
    else:
        w = 1.0 - ease((t - PLUCK) / 0.14)
    if w >= 1.0:
        return beak, bitten
    if w <= 0.0:
        return hands, bitten
    m = hands if w < 0.5 else beak
    m = m.copy()
    m[:3, 3] = lerp(hands[:3, 3], beak[:3, 3], w)
    return m, bitten


# ---------------------------------------------------------------- the flock
def _perches():
    r = np.random.default_rng(23)
    out = []

    def add(pos, land, yaw=None, lod=True):
        out.append(dict(pos=vec(*pos), land=land, yaw=yaw, lod=lod, seed=len(out) + 3, far=land < FROZEN - 0.4))
    b = BITE
    # behind him as he chews: the car, the wheelhouse's roof, the ramps
    add((0.47, D + 0.665, 0.32), b + 0.35)
    add((0.86, D + 0.37, 0.3), b + 0.75)
    add((-0.06, D + 0.42, -0.24), b + 1.0)
    for j, x in enumerate((-0.9, -0.45, 0.0, 0.5, 0.95)):
        add((x, 1.745, 1.37), b + 0.55 + 0.17 * ((j * 3) % 5))
    add((0.0, 1.66 + 0.72, 1.42 + 0.72), b + 1.3)
    for j, z in enumerate((-2.0, -1.45, -0.9, -0.3)):
        add((-1.49, D + 0.76, z), b + 0.9 + 0.13 * j)
        add((1.49, D + 0.76, z + 0.2), b + 0.8 + 0.16 * j)
    add((1.14, D + 0.44, 1.25), b + 1.2)
    add((-1.13, D + 0.47, 1.22), b + 1.1)
    # round him: the rails, the deck, the bollard, the kerb
    for j, x in enumerate((-1.04, -0.84)):
        add((x, RAIL_Y, RAIL_Z), FROZEN - 0.25 + 0.2 * j, lod=False)
    for j, x in enumerate((0.68, 0.85, 1.02, 1.2)):
        add((x, RAIL_Y, RAIL_Z), FROZEN - 0.3 + 0.22 * j, lod=False)
    add((0.55, D + 0.165, -2.36), FROZEN + 0.1, lod=False)
    add((0.2, D, -2.42), FROZEN + 0.3, lod=False)
    add((0.08, D, -2.02), FROZEN - 0.1)
    add((-0.2, D, -1.7), FROZEN + 0.5)
    add((0.55, D, -1.75), FROZEN + 0.75)
    add((-0.75, D, -2.05), FROZEN + 0.2)
    add((-1.34, RAIL_Y, -2.45), FROZEN + 0.6)
    add((1.34, RAIL_Y, -2.45), FROZEN + 0.4)
    add((0.9, D + 0.075, -2.64), FROZEN + 0.95, lod=False)
    for q in out:
        a = r.uniform(0, 2 * math.pi)
        q['start'] = q['pos'] + vec(3.5 * math.cos(a), 3.0 + r.uniform(0, 1.5), 4.0 + 3.0 * abs(math.sin(a)))
        q['size'] = G_SIZE * r.uniform(0.9, 1.08)
    return out


PERCHES = _perches()


def flock_gull(j, t):
    """The j-th gull of the flock at t (None: not come yet): it lands, and looks at him; as one they lean in."""
    q = PERCHES[j]
    tp_x = seat_x(t)
    him = vec(tp_x, SEAT_Y + 0.6, SEAT_Z)
    d = him - q['pos']
    yaw = math.degrees(math.atan2(d[0], d[2])) + ((q['seed'] * 37) % 50 - 25)
    p = gull_arrive(t, q['land'], q['pos'], yaw, q['start'], seed=q['seed'], size=q['size'])
    if p is None:
        return None
    if t >= q['land'] + 0.3:
        ty, tr = tick(t, q['seed'], 1.3, 0.6)
        gull_look(p, him)
        w = ease((t - q['land'] - 0.3) / 0.1)
        lean = env(t, LEAN_IN + 0.02 * (q['seed'] % 4), 99, 0.22, 0.1)
        p.update(head_yaw=p['head_yaw'] * w + ty * (1 - lean), head_pitch=p['head_pitch'] * w, head_roll=tr * (1 - lean) + 16 * lean,
                 neck=0.55 + 0.1 * math.sin(q['seed']) + 0.55 * lean, neck_fwd=8 + 22 * lean, crouch=p.get('crouch', 0.0) + 0.25 * lean,
                 lids=0.9 * auto_blink(t, q['seed'] + 40, 1.5, 3.5))
    return p


def sky_gull(j, t):
    """The j-th gull wheeling over the ferry in the last shot."""
    r = np.random.default_rng(100 + j)
    rad, h, w, ph = r.uniform(1.6, 4.6), r.uniform(2.2, 4.4), r.uniform(0.7, 1.2) * (1 if j % 2 else -1), r.uniform(0, 6.28)
    a = ph + w * t
    pos = vec(rad * math.cos(a), h + 0.3 * math.sin(a * 1.7 + j), -0.5 + rad * 0.8 * math.sin(a))
    yaw = math.degrees(math.atan2(-math.sin(a) * w, 0.8 * math.cos(a) * w))
    p = dict(pos=pos, yaw=yaw, size=G_SIZE, bank=-18.0 * (1 if w > 0 else -1))
    p.update(M4.flying((t * r.uniform(2.6, 3.4) + ph) % 1.0, glide=0.5 + 0.5 * math.sin(t * 0.9 + j)))
    return p


# ---------------------------------------------------------------- a frame
def frame(i, size=(640, 400), ss=3):
    name, k, n = shot_of(i)
    s, t, F = stage(i, size, ss)
    u = k / FPS
    L = n / FPS
    draw_ferry(s, F)
    with s.push(F):
        tp = tw_now(t)
        tw_out = draw_twinsen(s, tp)
        g1 = gull1(t)
        g1_out = draw_gull(s, 'g1', g1) if g1 is not None else None
        m, bitten = sandwich_world(t, tp, {'body': np.linalg.inv(F) @ tw_out['body']}, None if g1_out is None else {'beak': np.linalg.inv(F) @ g1_out['beak']})
        M4.sandwich(s, m, bitten)
        if t > BITE - 1.3:
            for j in range(len(PERCHES)):
                fp = flock_gull(j, t)
                if fp is not None and (PERCHES[j]['far'] or t >= FROZEN):      # (the near ones: not across his face as he chews)
                    draw_gull(s, 'f%d' % j, fp)
        if name == 'away':
            for j in range(9):
                draw_gull(s, 'k%d' % j, sky_gull(j, t))

    behind, ahead = 'citadel', 'desert'
    if name == 'leaving':
        e0, tg = vec(-8.6, 1.75, -6.9), vec(-0.25, 1.12, -1.9)
        s.look(e0 + vec(1.5, -0.12, 0.9) * (u / L), tg, 30)
        place_island(s, behind, e0, tg, -15.0, ISLANDS[behind][4] * 1.36, SPEED * u)
    elif name == 'lunch':
        s.look(vec(-1.0, 0.98, -4.9 + 0.15 * u / L), (-0.42, 1.36, -2.55), 23)
    elif name == 'snatch':
        s.look(vec(-0.95, 0.98, -4.5 + 0.1 * u / L), (-0.42, 1.42, -2.55), 25)
    elif name == 'grab':
        s.look(vec(-1.5, 1.0, -5.2), (-0.62, 1.42, -2.55), 28)
    elif name == 'sidle':
        s.look(vec(-0.9, 0.98, -5.2), (-0.78, 1.42, -2.55), 27)
    elif name == 'trick':
        s.look(vec(0.35, 0.98, -4.95 + 0.15 * u / L), (-0.86, 1.47, -2.55), 26)
    elif name == 'bite':
        s.look(vec(0.75, 1.02, -4.55), (-0.38, 1.36, -2.5), 22)
    elif name == 'flock':
        e = keys(u, [(0.0, vec(-0.5, 1.75, -5.0)), (L, vec(-0.5, 1.85, -5.3))])
        s.look(e, (-0.2, 1.3, -2.0), 33)
    elif name == 'away':
        back = SPEED * 0.8 * max(0.0, u) ** 1.1
        e0, t0 = vec(4.6, 1.3, -8.2), vec(0.6, 1.2, -1.0)
        s.look(e0 + vec(0, 0.1 * u, -back), t0 + vec(0, 0, -back * 0.25), 38)
        place_island(s, ahead, e0, t0, 6.0, ISLANDS[ahead][4], SPEED * u)
    if i < 5:
        s.fade = min(s.fade, (i + 1) / 6.0)
    return s


if __name__ == '__main__':
    run(sys.argv[1:], frame, TOTAL, __doc__, tag='f4')
