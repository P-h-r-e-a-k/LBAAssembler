"""Ferry film 1, "The Shark": Twinsen fishes off the ferry's stern on the crossing between Citadel Island and the Desert
Island; a shark's fin comes up the wake -- a fin on a wooden post, on wheels (LBA1's "shark").

    film1.py frames <out folder> [--to desert|citadel] [--only a-b] [--size WxH] [--ss n] [--jobs n]
    film1.py still <frame> <out.png> [--to ...] [--size WxH] [--ss n]

15 frames a second, as the game's own films. The storyboard is SHOTS below; frame(i) builds a frame's scene.
The two ways across differ in the islands only: the one left behind in the first shot, the one ahead in the last.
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
import models4 as M4       # noqa: E402

FPS = 15
ASSETS = os.environ.get('FERRYFILM_ASSETS', 'E:/dump/TEMP/ferryfilm/assets')
RENDER = os.environ.get('FERRYFILM_RENDER', 'E:/dump/TEMP/ferryfilm/work/render.exe')

# the storyboard: (name, frames)
SHOTS = [
    ('leaving', 54),      # the ferry at sea, the island it left astern; Twinsen at the stern with his rod
    ('fishing', 60),      # Twinsen fishing: bored, his legs swinging, a yawn
    ('wake', 48),         # over his shoulder: far down the wake a fin slides in and turns to follow
    ('fright', 36),       # his face: eyes wide, the pony tail on end
    ('fin', 72),          # the fin at the water: it rides up -- a wooden post under it; from above, its wheels in the deep
    ('deadpan', 36),      # his face: unimpressed; a look at us
    ('away', 54),         # the ferry sails on for the island ahead; behind it the fin tips over, wheels up
]
TOTAL = sum(n for _, n in SHOTS)
SPEED = 2.4               # the ferry's way through the water, units a second
# The game's islands (Export/): file, middle (x, z) in its own units / 1000, and the side we see it from -- the bearing of
# the camera from its middle, degrees from its +z toward its +x. Citadel from the north: the lighthouse and the dome on
# their rocks, the town's roofs along the harbour. (From the south it is one sheer grey cliff, the town hidden behind its
# lip: the first cut's "flat grey plateau".) The Desert from the south-east: the port, its houses, the dunes. Last, how
# far off its middle is when it is the island ahead in the last shot (the Desert is the wider).
ISLANDS = {
    'citadel': ('citadel.tri', 258.5, 295.0, 348.0, 94.0),
    'desert': ('desert.tri', 294.7, 313.9, 140.0, 112.0),
}


def place_island(s, which, eye, target, off_deg, dist, drift_z=0.0):
    """An island in the background: its middle `dist` from the camera (eye, looking at target), off_deg to the right of the
    way it looks, turned to show its side (ISLANDS); drift_z how far the ferry has carried on since (the ferry stays at the
    world's middle: the sea and the islands go astern past it)."""
    f, mx, mz, face, _ = ISLANDS[which]
    a = math.atan2(target[0] - eye[0], target[2] - eye[2]) + math.radians(off_deg)
    cx, cz = eye[0] + math.sin(a) * dist, eye[2] + math.cos(a) * dist
    turn = math.degrees(a) + 180.0 - face      # the bearing of the camera from the island, less the side to show
    s.mesh(os.path.join(ASSETS, f), T(cx, -0.03, cz - drift_z) @ Ry(turn) @ Sc(0.001) @ T(-mx * 1000, 0, -mz * 1000), flags=PRELIT, gain=1.15)


CAR_AT = (0.24, 0.32)      # the car's middle on the deck (the bay: x within 0.95 of the middle, z -2.37 .. 1.13)

# Twinsen's hands. His rod lies from his lap up and astern; his hands' places are in his seat's frame (he faces +z).
ROD_BUTT = vec(0.09, 0.14, 0.15)
ROD_DIR = unit(vec(-0.12, 0.50, 1.0))


def hand_state(pos, fw, palm, curl, spread):
    return np.array(list(pos) + list(unit(fw)) + list(unit(palm)) + [curl, spread], float)


def grip(side, along, rod_dir=None):
    """A hand round the rod, `along` it from its butt: the palm beside it, the fingers over it."""
    d = ROD_DIR if rod_dir is None else unit(rod_dir)
    pn = unit(vec(-side, 0, 0) - d * np.dot(vec(-side, 0, 0), d))
    fw = np.cross(pn, d)
    if fw[1] < 0:
        fw = -fw
    return hand_state(ROD_BUTT + d * along - pn * 0.03 - fw * 0.014, fw, pn, 0.95, 0.0)


def by_face(pose, state):
    """A hand's state given beside his face (his body's frame) taken to his seat's, where his body leans."""
    m = M.body_matrix(pose)
    out = state.copy()
    out[0:3] = (m @ np.append(state[0:3], 1.0))[:3]
    out[3:6] = (m @ np.append(state[3:6], 0.0))[:3]
    out[6:9] = (m @ np.append(state[6:9], 0.0))[:3]
    return out


def set_hand(pose, key, st):
    pose[key] = st[0:3]; pose[key + '_fw'] = st[3:6]; pose[key + '_palm'] = st[6:9]
    pose[key + '_curl'] = float(st[9]); pose[key + '_spread'] = float(st[10])


# the free hand's gestures (the one at his -x: the other keeps the rod), in his body's frame (its origin at his belt)
H_CHEEK = hand_state((-0.118, 0.475, 0.105), (0.2, 1, 0.05), (1, 0.1, 0), 0.8, 0.0)       # his cheek on his fist
H_STRETCH = hand_state((-0.37, 0.63, -0.03), (-0.35, 1, 0), (0, 0, 1), 0.92, 0.0)        # a fist in the air: a stretch
H_VISOR = hand_state((-0.075, 0.665, 0.15), (1, 0.08, 0.15), (0, -1, 0.1), 0.08, 0.0)     # shading his eyes
H_UP = hand_state((-0.31, 0.60, 0.17), (-0.3, 1, 0.1), (0, 0, 1), 0.0, 1.0)               # thrown up, fingers wide
H_BITE = hand_state((-0.02, 0.44, 0.19), (0.6, 0.75, -0.15), (0.3, 0, -1), 0.72, 0.0)     # his knuckles at his teeth
H_SHRUG = hand_state((-0.31, 0.5, 0.24), (-0.6, 0.25, 1), (0, 1, 0.2), 0.12, 0.7)          # palm up: "really?"
H_WAVE = hand_state((-0.29, 0.62, 0.1), (-0.15, 1, 0), (0, 0, 1), 0.0, 0.8)

# the waves, as render.c's seaH (the float and the fin ride them)
_WDIR = [0.35, -0.55, 1.25, -1.6, 0.9, 2.4, -0.2]
_WLEN = [7.5, 4.6, 2.9, 1.9, 1.25, 0.8, 11.0]
_WAMP = [0.070, 0.050, 0.032, 0.020, 0.013, 0.008, 0.060]


def sea_height(x, z, t, drift, amp=1.0, scale=1.0):
    x += drift[0]; z += drift[1]
    h = 0.0
    for d, L, a in zip(_WDIR, _WLEN, _WAMP):
        L *= scale; k = 2 * math.pi / L; c = math.sqrt(9.81 * 0.35 / k)
        ph = k * (x * math.cos(d) + z * math.sin(d)) - k * c * t + _WDIR.index(d) * 1.7
        w = 0.5 + 0.5 * math.sin(ph)
        h += a * scale * amp * (2 * w * w - 0.5)
    return h


def shot_of(i):
    for name, n in SHOTS:
        if i < n:
            return name, i, n
        i -= n
    return SHOTS[-1][0], SHOTS[-1][1] - 1, SHOTS[-1][1]


def blink(t, at, dur=0.22):
    """The lids' fall for a blink at time `at` (0 open .. 1 shut)."""
    x = (t - at) / dur
    return math.sin(math.pi * x) ** 0.6 if 0 < x < 1 else 0.0


def frame(i, to='desert', size=(640, 400), ss=3, fin_tri=None, car_tri=None, probe=False):
    """A frame's scene (probe: only Twinsen's pose in it)."""
    name, k, n = shot_of(i)
    t = i / FPS               # the film's time
    u = k / FPS               # the shot's time
    s = Scene(size[0], size[1], ss)
    M.materials(s); M4.materials(s)
    s.time = t
    s.sun_dir = unit(vec(-0.42, 0.58, -0.66))
    s.sea_drift = (0.0, SPEED * t)
    s.wave_amp = 1.0
    drift = s.sea_drift

    # the ferry: at the world's middle heading +z, the sea drifting past it; it heaves, pitches and rolls a little
    heave = 0.03 * math.sin(t * 1.3)
    F = T(0, heave, 0) @ Rx(0.8 * math.sin(t * 1.1 + 1.0)) @ Rz(1.3 * math.sin(t * 0.9))
    seat = T(0, M.DECK + 0.005, -M.HL + 0.2) @ Ry(180)

    # Twinsen's part: the hand at his +x keeps the rod, the other holds it too until it has something to say
    pose = dict(smile=0.4, leg_l=14 * math.sin(t * 2.3), leg_r=14 * math.sin(t * 2.3 + 2.4), tail_sway=3 * math.sin(t * 1.9))
    rod_dir = vec(-0.12, 0.50, 1.0)
    rod_bend, rod_shake = 0.02, 0.0
    free = grip(-1, 0.27)      # the free hand's state
    island = None              # (which, the camera's eye and target as the shot opens, degrees off its line, how far, the way made since)
    behind, ahead = ('citadel', 'desert') if to == 'desert' else ('desert', 'citadel')
    # the float, on the water astern (the ferry's frame); the line pays out to it
    fl = vec(-0.35 + 0.12 * math.sin(t * 0.7), 0, -6.6 + 0.25 * math.sin(t * 0.5))
    fl[1] = sea_height(fl[0], fl[2], t, drift) - 0.005
    # the fin: where it is in the ferry's frame (None: not about), how high it rides, its lean
    fin = None
    fin_wheel = -t * 260.0

    if name == 'leaving':
        s.look((-12.5 + 0.9 * u, 1.55 + 0.05 * u, -6.5 + 0.5 * u), (0, 0.95, -0.9), 36)
        island = (behind, (-12.5, 1.55, -6.5), (0, 0.95, -0.9), -15.0, ISLANDS[behind][4] * 1.36, SPEED * u)
        # he settles: a look back at the island, then down at his float
        pose.update(lids=0.15 + 0.85 * blink(u, 1.9), head_yaw=keys(u, [(0.0, 38.0), (1.4, 38.0), (2.2, 0.0)]),
                    head_pitch=keys(u, [(1.4, -4.0), (2.4, 8.0)]))
    elif name == 'fishing':
        s.look((0.95 - 0.10 * u, 1.06, -4.5), (0.08, 1.27, -2.5), 30)      # (from low: his head against the sky, not the car)
        # bored: his cheek on his fist, his lids low, his legs swinging; a great yawn and a stretch; back to his fist with a sigh
        yawn = keys(u, [(1.1, 0.0), (1.7, 1.0), (2.6, 1.0), (3.1, 0.0)])
        sigh = keys(u, [(3.1, 0.0), (3.4, 1.0), (3.9, 0.0)])
        pose.update(lean=keys(u, [(0.0, 13.0), (1.1, 13.0), (1.7, -4.0), (2.6, -4.0), (3.2, 13.0)]) + 2 * sigh, twist=-6,
                    lids=min(1.0, 0.46 + 0.6 * blink(u, 0.6) + 0.6 * blink(u, 3.5) + 0.6 * yawn), lid_tilt=6 - 10 * yawn,
                    mouth_open=0.95 * yawn + 0.18 * sigh, mouth_wide=1.0 - 0.25 * yawn, smile=-0.5 * (1 - yawn),
                    head_pitch=4 - 20 * yawn + 5 * sigh, head_roll=-9 * (1 - yawn) + 2 * math.sin(u * 0.8),
                    head_yaw=-5 + 5 * yawn, gaze=(0.1 * math.sin(u * 0.9), -0.35 + 0.4 * yawn), tail_sway=3 * math.sin(t * 1.9) + 8 * yawn)
        free = keys(u, [(1.0, by_face(pose, H_CHEEK)), (1.6, by_face(pose, H_STRETCH)), (2.6, by_face(pose, H_STRETCH)), (3.2, by_face(pose, H_CHEEK))])
    elif name == 'wake':
        # the fin: in from the port side far astern, turning up the wake after the ferry
        fx = keys(u, [(0.0, 11.0), (1.6, 6.2), (3.2, 3.8)])
        fz = keys(u, [(0.0, -17.0), (1.6, -13.5), (3.2, -8.2)])
        fin = dict(x=fx, z=fz, rise=0.0, yaw=keys(u, [(0.0, -70.0), (1.5, -30.0), (3.2, 0.0)]), wobble=2.0 * math.sin(u * 5))
        # ... and we push in on it as he turns to look
        push = keys(u, [(1.5, 0.0), (3.1, 1.0)])
        s.look((-0.06, 1.62, -1.5 + 0.05 * u), (lerp(1.9, fx * 0.85, push), lerp(0.80, 0.45, push), lerp(-8.5, fz, push)), lerp(46, 35, push))
        # he sees it: a glance, away, and back to it sharply -- his hand up to shade his eyes, his legs still
        still = keys(u, [(1.0, 1.0), (1.4, 0.0)])
        pose.update(head_yaw=keys(u, [(0.0, 0.0), (0.9, 0.0), (1.2, -22.0), (1.5, -2.0), (1.8, -40.0)]), head_pitch=4,
                    lean=keys(u, [(1.5, 0.0), (2.2, 9.0)]), tail_sway=keys(u, [(1.5, 0.0), (1.7, -14.0), (2.1, 6.0), (2.5, 0.0)]),
                    leg_l=14 * math.sin(t * 2.3) * still, leg_r=14 * math.sin(t * 2.3 + 2.4) * still)
        free = keys(u, [(1.7, grip(-1, 0.27)), (2.3, by_face(pose, H_VISOR))])
    elif name == 'fright':
        f = keys(u, [(0.0, 0.0), (0.25, 1.0)])
        shake = math.sin(u * 46) * keys(u, [(0.2, 0.0), (0.5, 1.0), (2.0, 0.6)])
        s.look((0.34, 1.12, -4.02 + 0.10 * f), (0.07, 1.47 + 0.01 * shake, -2.52), 31)
        # a shark! He starts back, his eyes wide, his pony tail on end, a hand thrown up; then his knuckles at his teeth
        gulp = keys(u, [(1.25, 0.0), (1.6, 1.0)])
        pose.update(lids=0.14 * (1 - f), eye_big=1.0 + 0.2 * f, pupil=1.0 - 0.5 * f, lid_tilt=14 * f,
                    mouth_open=0.95 * f - 0.6 * gulp + 0.08 * gulp * math.sin(u * 30), mouth_wide=1.0 - 0.2 * f + 0.3 * gulp, smile=0.4 * (1 - f) - gulp,
                    tail_lift=f, tail_sway=4 * shake, lean=-9 * f + 5 * gulp, head_pitch=-6 * f + 8 * gulp,
                    gaze=(0.0, -0.1 * f), hunch=f, leg_l=-12 * f, leg_r=-16 * f)
        up = hand_state(H_UP[0:3] + vec(0.012 * shake, 0.008 * shake, 0), H_UP[3:6] + vec(0.12 * shake, 0, 0), H_UP[6:9], 0.0, 1.0)
        free = keys(u, [(0.0, by_face(pose, H_VISOR)), (0.22, by_face(pose, up)), (1.25, by_face(pose, up)), (1.6, by_face(pose, H_BITE))])
        rod_shake = 0.035 * shake
    elif name == 'fin':
        # the fin, close: level with the water, it rides up on its post; then from above, its wheels
        rise = keys(u, [(0.0, -0.05), (1.3, -0.05), (1.9, 0.30), (2.2, 0.24), (4.8, 0.26)])
        wob = 7.0 * math.sin(u * 7.5) * keys(u, [(1.3, 0.15), (1.9, 1.0), (3.0, 0.5), (4.8, 0.35)])
        fin = dict(x=6.5, z=-11.0, rise=rise, yaw=0.0, wobble=wob)
        up = keys(u, [(0.0, 0.0), (2.5, 0.0), (3.9, 1.0)])
        eye = vec(fin['x'] - 2.5 + 1.3 * up, 0.42 + 2.2 * up, fin['z'] + 0.9 - 0.5 * up)
        tgt = vec(fin['x'], 0.34 - 0.75 * up, fin['z'] + 0.05)
        s.look(eye, tgt, 30 + 6 * up)
    elif name == 'deadpan':
        s.look((0.36, 1.12, -3.98), (0.1, 1.36, -2.52), 30)
        # he peers at it -- a post? -- and sinks: lids half down, a flat mouth; a look at us, and an open hand: "really?"
        peer = keys(u, [(0.0, 1.0), (0.55, 1.0), (0.9, 0.0)])
        look_us = keys(u, [(1.0, 0.0), (1.3, 1.0)])
        shrug = keys(u, [(1.2, 0.0), (1.55, 1.0)])
        pose.update(lean=11 * peer, head_roll=9 * peer - 4 * shrug, head_pitch=3 + 3 * (1 - peer),
                    lids=min(1.0, lerp(0.5, 0.3, peer) + 0.55 * blink(u, 1.72, 0.3)), lids_low=lerp(0.3, 0.45, peer), lid_tilt=lerp(-3, -10, peer),
                    smile=lerp(-0.35, -0.8, peer), mouth_wide=lerp(0.85, 0.6, peer), mouth_open=0.0,
                    tail_lift=keys(u, [(0.0, 0.55), (0.55, 0.55), (1.0, 0.0)]), tail_sway=keys(u, [(0.9, 0.0), (1.1, 7.0), (1.4, 0.0)]),
                    gaze=(0.6 * look_us, -0.12 * peer), head_yaw=-4 * look_us, hunch=0.5 * shrug, leg_l=0, leg_r=0)
        free = keys(u, [(0.0, by_face(pose, H_BITE)), (0.8, grip(-1, 0.27)), (1.2, grip(-1, 0.27)), (1.6, by_face(pose, H_SHRUG))])
    elif name == 'away':
        # the fin stops following as it goes over: it, and we beside it, fall astern, and the ferry sails away
        back = SPEED * 0.85 * max(0.0, u - 1.1) ** 1.15
        fz = -7.0 - back
        s.look((5.5, 1.0 + 0.14 * u, fz - 2.5), (1.4, 0.78, fz + 4.0), 40)
        island = (ahead, (5.5, 1.0, -9.5), (1.4, 0.78, -3.0), 8.0, ISLANDS[ahead][4], SPEED * u)
        tip = keys(u, [(0.8, 0.0), (1.5, 1.0)])
        tip += 0.045 * math.sin(u * 5) * keys(u, [(1.5, 0.0), (1.7, 1.0), (3.6, 0.4)])
        fin = dict(x=3.7, z=fz, rise=0.26 + 0.03 * tip, yaw=12.0, wobble=5.0 * math.sin(u * 8) * (1 - tip), tip=tip)
        fin_wheel = -t * 260.0 * (1 - 0.7 * tip)
        s.fade = keys(u, [((n - 9) / FPS, 1.0), ((n - 1) / FPS, 0.0)])
        # he waves it goodbye
        wave = hand_state(H_WAVE[0:3], H_WAVE[3:6] + vec(0.45 * math.sin(u * 9), 0, 0), H_WAVE[6:9], 0.0, 0.8)
        free = keys(u, [(1.5, grip(-1, 0.27)), (2.0, by_face(pose, wave)), (2.01, by_face(pose, wave))]) if u < 2.0 else by_face(pose, wave)
        pose.update(leg_l=0, leg_r=0, smile=0.8)
    set_hand(pose, 'hand_l', free)
    rd = unit(rod_dir + vec(rod_shake, rod_shake * 0.5, 0))
    set_hand(pose, 'hand_r', grip(1, 0.11, rd))
    if probe:
        return pose
    # his pony tail follows his head a little late: it swings and tips against the way his head has just moved
    if k >= 2:
        was = frame(i - 2, to, size, ss, probe=True)

        def moved(key):
            return pose.get(key, 0.0) - was.get(key, 0.0)
        soft = 1 - pose.get('tail_lift', 0.0)
        pose['tail_sway'] = pose.get('tail_sway', 0.0) + soft * max(-22.0, min(22.0, -1.6 * moved('head_roll') + 0.5 * moved('head_yaw')))
        pose['tail_nod'] = soft * (max(-22.0, min(22.0, -1.5 * (moved('head_pitch') + moved('lean')))) + 2.5 * math.sin(t * 2.6))
    if i < 5:
        s.fade = min(s.fade, (i + 1) / 6.0)

    with s.push(F):
        M.ferry(s, wood=os.path.dirname(car_tri) if car_tri else None)
        # his car, as he drove it aboard: in its bay, across the deck (RACEMOD.CPP's car_ferry) -- forward in the bay and
        # to starboard of its middle, clear of his head in the shots of his face
        cm = s.M @ T(CAR_AT[0], M.DECK, CAR_AT[1]) @ Ry(90) @ Sc(0.001)
        M.car(s, car_tri, cm)
        with s.push(seat):
            M4.twinsen(s, pose)
            # the float's place seen from his seat
            to_seat = np.linalg.inv(F @ seat)
            fl_seat = (to_seat @ np.array([fl[0], fl[1], fl[2], 1.0]))[:3]
            M.rod(s, ROD_BUTT, rd, bend=rod_bend, float_at=fl_seat, slack=0.25)
    M.fishing_float(s, fl, tilt=8 * math.sin(t * 2.1))
    M4.car_lamps(s, cm)
    M.ferry_foam(s, 0, 0, 0)
    s.foam((fl[0], fl[2]), (fl[0], fl[2] - 0.5), 0.12, 0.2, 0.8, 6.0)

    if fin is not None:
        tipf = fin.get('tip', 0.0)
        h = sea_height(fin['x'], fin['z'], t, drift) * 0.5
        # tipping over: it falls on its side, the base and its wheels swinging up out of the water
        m = T(fin['x'], h + fin['rise'], fin['z']) @ Ry(fin['yaw']) @ T(0, -0.52, 0) @ Rx(-166 * tipf) @ T(0, 0.52, 0) @ Rz(fin['wobble'])
        M.fin_post(s, fin_tri, m, wheel_turn=fin_wheel)
        a = math.radians(fin['yaw'])
        back = (fin['x'] - math.sin(a) * 3.2, fin['z'] - math.cos(a) * 3.2)
        st = 1.0 - 0.5 * tipf
        s.foam((fin['x'], fin['z']), back, 0.16, 0.62, 0.95 * st, 5.0)
        s.foam((fin['x'], fin['z'] + 0.05), (fin['x'], fin['z'] - 0.05), 0.24, 0.24, 1.1, 7.0)
        if tipf > 0.05:      # the splash it makes going over
            sp = math.sin(math.pi * min(1.0, tipf)) + 0.6 * tipf
            s.foam((fin['x'], fin['z'] - 0.2), (fin['x'], fin['z'] - 1.3), 0.5 * sp + 0.1, 0.7 * sp + 0.1, 1.3, 5.0)

    # the island: the one left behind in the first shot, the one ahead in the last
    if island is not None:
        place_island(s, *island)
    return s


def render_frame(i, out_png, to, size, ss, work):
    from PIL import Image
    fin_tri = os.path.join(work, 'fin.tri')
    car_tri = os.path.join(work, 'car2.tri')
    if not os.path.exists(fin_tri):
        M.fin_mesh(fin_tri)
    if not os.path.exists(car_tri):
        M.car_mesh(os.path.join(ASSETS, 'buggy.tri'), car_tri)
    s = frame(i, to, size, ss, fin_tri, car_tri)
    scn = os.path.join(work, 'f%04d_%s.scn' % (i, to)); ppm = scn[:-4] + '.ppm'
    s.write(scn)
    subprocess.run([RENDER, scn, ppm], check=True)
    Image.open(ppm).save(out_png)
    os.remove(ppm); os.remove(scn)


def main(argv):
    def opt(name, default):
        return argv[argv.index(name) + 1] if name in argv else default
    to = opt('--to', 'desert')
    size = tuple(int(v) for v in opt('--size', '640x400').split('x'))
    ss = int(opt('--ss', '3'))
    work = opt('--work', 'E:/dump/TEMP/ferryfilm/work')
    if argv[0] == 'still':
        render_frame(int(argv[1]), argv[2], to, size, ss, work)
    elif argv[0] == 'frames':
        out = argv[1]
        os.makedirs(out, exist_ok=True)
        a, b = (int(v) for v in opt('--only', '0-%d' % (TOTAL - 1)).split('-'))
        if not os.path.exists(os.path.join(work, 'fin.tri')):
            M.fin_mesh(os.path.join(work, 'fin.tri'))
        if not os.path.exists(os.path.join(work, 'car2.tri')):
            M.car_mesh(os.path.join(ASSETS, 'buggy.tri'), os.path.join(work, 'car2.tri'))
        todo = [i for i in range(a, b + 1)]
        with ThreadPoolExecutor(int(opt('--jobs', '2'))) as ex:
            list(ex.map(lambda i: render_frame(i, os.path.join(out, 'f%04d.png' % i), to, size, ss, work), todo))
        print('rendered', len(todo), 'frames to', out)
    else:
        print(__doc__)


if __name__ == '__main__':
    main(sys.argv[1:])
