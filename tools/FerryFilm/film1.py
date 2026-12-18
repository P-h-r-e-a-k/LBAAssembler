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
ISLANDS = {               # the game's islands (Export/): file, middle (x, z) in its own units / 1000
    'citadel': ('citadel.tri', 258.5, 295.0),
    'desert': ('desert.tri', 294.7, 313.9),
}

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


def frame(i, to='desert', size=(640, 400), ss=3, fin_tri=None):
    name, k, n = shot_of(i)
    t = i / FPS               # the film's time
    u = k / FPS               # the shot's time
    s = Scene(size[0], size[1], ss)
    M.materials(s)
    s.time = t
    s.sun_dir = unit(vec(-0.42, 0.58, -0.66))
    s.sea_drift = (0.0, SPEED * t)
    s.wave_amp = 1.0
    drift = s.sea_drift

    # the ferry: at the world's middle heading +z, the sea drifting past it; it heaves, pitches and rolls a little
    heave = 0.03 * math.sin(t * 1.3)
    F = T(0, heave, 0) @ Rx(0.8 * math.sin(t * 1.1 + 1.0)) @ Rz(1.3 * math.sin(t * 0.9))
    seat = T(0, M.DECK + 0.005, -M.HL + 0.2) @ Ry(180)

    # Twinsen's part
    pose = dict(hand_r=(0.07, 0.16, 0.26), hand_l=(-0.03, 0.20, 0.36), smile=0.5, brow_raise=0.3, brow_tilt=0.3,
                leg_l=14 * math.sin(t * 2.3), leg_r=14 * math.sin(t * 2.3 + 2.4), tail_sway=3 * math.sin(t * 1.9))
    rod_dir = vec(-0.12, 0.50, 1.0)
    rod_bend, rod_shake = 0.02, 0.0
    # the float, on the water astern (the ferry's frame); the line pays out to it
    fl = vec(-0.35 + 0.12 * math.sin(t * 0.7), 0, -6.6 + 0.25 * math.sin(t * 0.5))
    fl[1] = sea_height(fl[0], fl[2], t, drift) - 0.005
    # the fin: where it is in the ferry's frame (None: not about), how high it rides, its lean
    fin = None
    fin_wheel = -t * 260.0

    if name == 'leaving':
        s.look((-12.5 + 0.9 * u, 1.55 + 0.05 * u, -6.5 + 0.5 * u), (0, 0.95, -0.9), 36)
        pose.update(lids=0.15 + 0.85 * blink(u, 1.9))
    elif name == 'fishing':
        s.look((1.05 - 0.10 * u, 1.50, -4.95), (0.02, 1.28, -2.5), 31)
        yawn = keys(u, [(1.5, 0.0), (2.1, 1.0), (2.9, 1.0), (3.4, 0.0)])
        pose.update(lids=min(1.0, 0.22 + 0.8 * blink(u, 0.7) + 0.8 * blink(u, 3.6) + 0.7 * yawn),
                    mouth_open=0.9 * yawn, mouth_wide=1.0 - 0.3 * yawn, smile=0.4 * (1 - yawn), brow_raise=0.2 + 0.5 * yawn,
                    head_pitch=6 - 14 * yawn, head_roll=3 * math.sin(u * 0.8), head_yaw=-6 + 4 * math.sin(u * 0.6),
                    gaze=(0.15 * math.sin(u * 0.9), -0.2 + 0.2 * yawn))
    elif name == 'wake':
        # the fin: in from the port side far astern, turning up the wake after the ferry
        fx = keys(u, [(0.0, 11.0), (1.6, 6.2), (3.2, 3.8)])
        fz = keys(u, [(0.0, -17.0), (1.6, -13.5), (3.2, -8.2)])
        fin = dict(x=fx, z=fz, rise=0.0, yaw=keys(u, [(0.0, -70.0), (1.5, -30.0), (3.2, 0.0)]), wobble=2.0 * math.sin(u * 5))
        # ... and we push in on it as he turns to look
        push = keys(u, [(1.5, 0.0), (3.1, 1.0)])
        s.look((0.30, 1.84, -1.40 + 0.05 * u), (lerp(1.9, fx * 0.85, push), lerp(0.80, 0.45, push), lerp(-8.5, fz, push)), lerp(46, 33, push))
        pose.update(head_yaw=keys(u, [(0.0, 0.0), (1.3, 0.0), (1.9, -20.0)]), head_pitch=4,
                    leg_l=14 * math.sin(t * 2.3) * keys(u, [(1.4, 1.0), (1.9, 0.0)]), leg_r=14 * math.sin(t * 2.3 + 2.4) * keys(u, [(1.4, 1.0), (1.9, 0.0)]))
    elif name == 'fright':
        f = keys(u, [(0.0, 0.0), (0.25, 1.0)])
        shake = math.sin(u * 46) * keys(u, [(0.2, 0.0), (0.5, 1.0), (2.0, 0.6)])
        s.look((0.30, 1.46, -3.72 + 0.10 * f), (0.0, 1.45 + 0.01 * shake, -2.52), 31)
        pose.update(lids=0.12 * (1 - f), eye_big=1.0 + 0.22 * f, pupil=1.0 - 0.55 * f, brow_raise=0.3 + 0.25 * f, brow_tilt=0.3 + 0.7 * f,
                    mouth_open=0.95 * f, mouth_wide=1.0 - 0.25 * f, smile=0.5 * (1 - f), tail_lift=f, tail_sway=4 * shake,
                    head_pitch=-5 * f, gaze=(0.0, -0.15 * f), hunch=f, leg_l=0, leg_r=0, hands_fist=1.0)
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
        s.look((0.28, 1.45, -3.74), (0.0, 1.43, -2.52), 30)
        look_us = keys(u, [(1.3, 0.0), (1.7, 1.0)])
        pose.update(lids=min(1.0, 0.48 + 0.6 * blink(u, 1.0, 0.3)), lids_low=0.35, brow_raise=-0.55, brow_tilt=-0.25, smile=0.0, mouth_wide=0.75,
                    tail_lift=keys(u, [(0.0, 0.6), (0.5, 0.0)]), tail_sway=0, gaze=(0.55 * look_us, -0.1 - 0.05 * look_us),
                    head_yaw=-3 * look_us, head_pitch=5, leg_l=0, leg_r=0)
    elif name == 'away':
        # the fin stops following as it goes over: it, and we beside it, fall astern, and the ferry sails away
        back = SPEED * 0.85 * max(0.0, u - 1.1) ** 1.15
        fz = -7.0 - back
        s.look((5.5, 0.80 + 0.12 * u, fz - 2.5), (1.4, 0.72, fz + 4.0), 40)
        tip = keys(u, [(0.8, 0.0), (1.5, 1.0)])
        tip += 0.045 * math.sin(u * 5) * keys(u, [(1.5, 0.0), (1.7, 1.0), (3.6, 0.4)])
        fin = dict(x=3.7, z=fz, rise=0.26 + 0.03 * tip, yaw=12.0, wobble=5.0 * math.sin(u * 8) * (1 - tip), tip=tip)
        fin_wheel = -t * 260.0 * (1 - 0.7 * tip)
        s.fade = keys(u, [((n - 9) / FPS, 1.0), ((n - 1) / FPS, 0.0)])
        pose.update(leg_l=0, leg_r=0)
    if i < 5:
        s.fade = min(s.fade, (i + 1) / 6.0)

    with s.push(F):
        M.ferry(s)
        with s.push(seat):
            M.twinsen(s, pose)
            rd = unit(rod_dir + vec(rod_shake, rod_shake * 0.5, 0))
            # the float's place seen from his seat
            to_seat = np.linalg.inv(F @ seat)
            fl_seat = (to_seat @ np.array([fl[0], fl[1], fl[2], 1.0]))[:3]
            M.rod(s, (0.09, 0.12, 0.14), rd, bend=rod_bend, float_at=fl_seat, slack=0.25)
    M.fishing_float(s, fl, tilt=8 * math.sin(t * 2.1))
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

    # the islands: the one left behind astern off the starboard quarter, the one ahead off the port bow; both drift astern
    behind, ahead = ('citadel', 'desert') if to == 'desert' else ('desert', 'citadel')
    for which, (cx, cz) in ((behind, (95.0, -150.0 - SPEED * t)), (ahead, (-30.0, 300.0 - SPEED * t))):
        if (name == 'leaving' and which == behind) or (name == 'away' and which == ahead):
            if name == 'away':
                cx, cz = -62.0, 118.0 - SPEED * u
            if name == 'leaving':
                cx, cz = 92.0, -38.0 - SPEED * u
            f, mx, mz = ISLANDS[which]
            s.mesh(os.path.join(ASSETS, f), T(cx, -0.03, cz) @ Sc(0.001) @ T(-mx * 1000, 0, -mz * 1000), flags=PRELIT, gain=1.15)
    return s


def render_frame(i, out_png, to, size, ss, work):
    from PIL import Image
    fin_tri = os.path.join(work, 'fin.tri')
    if not os.path.exists(fin_tri):
        M.fin_mesh(fin_tri)
    s = frame(i, to, size, ss, fin_tri)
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
        M.fin_mesh(os.path.join(work, 'fin.tri'))
        todo = [i for i in range(a, b + 1)]
        with ThreadPoolExecutor(int(opt('--jobs', '2'))) as ex:
            list(ex.map(lambda i: render_frame(i, os.path.join(out, 'f%04d.png' % i), to, size, ss, work), todo))
        print('rendered', len(todo), 'frames to', out)
    else:
        print(__doc__)


if __name__ == '__main__':
    main(sys.argv[1:])
