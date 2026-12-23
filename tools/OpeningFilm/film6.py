"""The opening film's pictures (INTROLB): the storyboard, every frame's scene, the animatic.

    film6.py still <frame> <out.png> [--size WxH] [--ss n]
    film6.py frames <out folder> [--only a-b] [--step n] [--size WxH] [--ss n] [--jobs n]
    film6.py table                      the shot table (frames, seconds, what is heard)

15 frames a second; the times are the music's (theme.py) and the talk's (lines.py), which are done: a shot starts on the frame
its bar does. SHOTS is the storyboard. The renderer and the models are the ferry films' (tools/FerryFilm/render), with this
film's own in models6.py and sets6.py; the sky over the storm is drawn here (clouds6.py).
"""
import math
import os
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '..', 'FerryFilm', 'render'))
sys.path.insert(0, HERE)
from scenelib import *     # noqa: E402
import models as M         # noqa: E402
import models2 as M2       # noqa: E402
import models6 as M6       # noqa: E402
import sets6 as S6         # noqa: E402
import post6 as P6         # noqa: E402
import lines as LINES      # noqa: E402

FPS = 15
ASSETS = os.environ.get('OPENINGFILM_ASSETS', 'E:/dump/TEMP/films/openingfilm/assets')
RENDER = os.environ.get('OPENINGFILM_RENDER', 'E:/dump/TEMP/films/openingfilm/work/render.exe')
WORK = os.environ.get('OPENINGFILM_WORK', 'E:/dump/TEMP/films/openingfilm/work')

# the storyboard: (name, its first frame, what is seen). The music's turns (theme.py) are where the cuts are.
SHOTS = [
    ('title', 0, 'Dark. A wall of planks, a car\'s back. Its headlamps warm, snap on (3.95 s) and light the name: Little Big Racing Adventure'),
    ('glide', 135, 'One glide along the house wall under the carport at dusk: the lit window, the medallion on its peg, Zoe\'s spanners, a cup, her board under the car, the driving gloves on its seat'),
    ('tavern', 326, 'The town at dusk: the Tavern rolls away on a cart, the start line\'s gantry going up where it stood'),
    ('tim', 410, 'Tim on the Tavern\'s doorstep, his tray in his hand, the doorway gone from behind him'),
    ('raph', 495, 'The start line: Raph roars past, and round again'),
    ('wall', 580, 'The harbour wall at sunset, from behind: Twinsen and Zoe sitting, their legs over the edge'),
    ('zoe', 720, 'Nearer: Zoe, oil on her cheek and her arms, a spanner beside her; the sky darkening'),
    ('drop', 820, 'The first raindrop lands on her nose'),
    ('above', 861, 'Above the clouds, by moonlight: a ship\'s lights come down toward the storm'),
    ('try', 891, 'They push into the cloud tops; lightning under them; they stop'),
    ('back', 951, 'The lights turn and climb away'),
    ('shop', 984, 'Far away: a dark workshop, one lamp, a long black car under a dust sheet'),
    ('hand', 1038, 'A gloved hand comes to rest on its wing'),
    ('glasses', 1065, 'From behind his shoulder: round glasses catch the lamp (71.7 s). No face'),
    ('rain', 1110, 'Days of rain: the harbour wall, empty, grey'),
    ('buckets', 1163, 'The carport: buckets under the roof\'s leaks, each drip on a harp note'),
    ('home', 1228, 'The house at night in the rain; its window\'s light goes out (84.0 s)'),
    ('bed', 1275, 'The bed by moonlight, a blue nightcap: his sleeping hands start to steer; an engine growls'),
]
TOTAL = 1364          # 90.92 s: the mix's length
SCENE_OF = dict(title='1 title', glide='2 carport', tavern='3 town', tim='3 town', raph='3 town', wall='4 harbour', zoe='4 harbour', drop='4 harbour',
                above='5 clouds', back='5 clouds', shop='6 workshop', hand='6 workshop', glasses='6 workshop',
                rain='7 rain', buckets='7 rain', home='7 rain', bed='7 bed')
SCENE_OF['try'] = '5 clouds'


def shot_of(i):
    """A frame's shot: its name, the frame within it, its length."""
    for k, (name, a, _) in enumerate(SHOTS):
        b = SHOTS[k + 1][1] if k + 1 < len(SHOTS) else TOTAL
        if a <= i < b:
            return name, i - a, b - a
    return SHOTS[-1][0], TOTAL - 1 - SHOTS[-1][1], TOTAL - SHOTS[-1][1]


def shot_start(name):
    return next(a for n, a, _ in SHOTS if n == name)


def spline(u, pts):
    """A smooth path through [(time, value)], with no stop at the keys between its ends (Catmull-Rom over the keys' times)."""
    if u <= pts[0][0]:
        return np.asarray(pts[0][1], float)
    if u >= pts[-1][0]:
        return np.asarray(pts[-1][1], float)
    k = max(j for j in range(len(pts) - 1) if pts[j][0] <= u)
    t0, t1 = pts[k][0], pts[k + 1][0]
    p1, p2 = np.asarray(pts[k][1], float), np.asarray(pts[k + 1][1], float)
    if k > 0:
        m1 = (p2 - np.asarray(pts[k - 1][1], float)) / (t1 - pts[k - 1][0])
    else:
        m1 = np.zeros_like(p1)                       # (starting from rest)
    if k + 2 < len(pts):
        m2 = (np.asarray(pts[k + 2][1], float) - p1) / (pts[k + 2][0] - t0)
    else:
        m2 = np.zeros_like(p1)                       # (coming to rest)
    x = (u - t0) / (t1 - t0); d = t1 - t0
    return (2 * x ** 3 - 3 * x ** 2 + 1) * p1 + (x ** 3 - 2 * x ** 2 + x) * d * m1 + (-2 * x ** 3 + 3 * x ** 2) * p2 + (x ** 3 - x ** 2) * d * m2


def dark_scene(size, ss):
    s = Scene(size[0], size[1], ss)
    M.materials(s); M2.materials(s); M6.materials(s); S6.set_materials(s)
    s.sea = 0
    s.set_night(cover=0.0)
    s.zenith = vec(0.0015, 0.002, 0.004); s.horizon = vec(0.003, 0.004, 0.006); s.fog_col = vec(0, 0, 0); s.fog_density = 0.0
    s.sun_dir = unit(vec(0.3, 0.8, 0.5)); s.sun_col = vec(0.02, 0.025, 0.04)
    s.exposure = 1.0
    s.post = dict()
    return s


# ---------------------------------------------------------------- 1. the title
SNAP = 59 / FPS            # the headlamps come on: the glockenspiel's note (3.95 s)
WARM = 3.0                 # the harp's run up to it: the filaments redden
TITLE_CAR = T(0.45, 0, 4.0) @ Ry(180 - 5)


def title_frame(s, u, L):
    t = u
    S6.title_set(s, ASSETS, t)
    # the night before the lamps: a little cold light from over the wall, coming up out of black
    night = keys(u, [(0.3, 0.0), (2.6, 1.0)])
    s.sun_dir = unit(vec(-0.5, 0.75, 0.45)); s.sun_col = vec(0.045, 0.06, 0.10) * night
    s.night['amb_add'] = tuple(vec(0.0025, 0.003, 0.005) * night)
    on = 0.0
    if u >= SNAP:
        f = int(round((u - SNAP) * FPS))
        on = {0: 1.5, 1: 0.55, 2: 1.2}.get(f, 1.0)           # (it catches, dips, and holds)
    warm = keys(u, [(WARM, 0.0), (SNAP - 0.07, 1.0)]) if u < SNAP else 0.0
    with s.push(TITLE_CAR):
        lamps = M6.buggy(s, lamps=on if on > 0 else (0.1 if warm > 0.03 else 0.0))
    beams = []
    for k, (p, d) in enumerate(lamps):
        if on > 0:
            col = vec(125, 108, 72) * on
            s.lamp(p, col, radius=0.012, rng=1.25)
            beams.append((p, d, 0.76, vec(1.0, 0.86, 0.6) * on))
        elif warm > 0:
            s.lamp(p, vec(5.0, 1.8, 0.4) * warm * warm, radius=0.012, rng=1.25)
            beams.append((p, d, 0.80, vec(0.5, 0.2, 0.05) * warm * warm * 0.06))
    e = spline(u, [(0.0, vec(-0.3, 1.42, 8.3)), (SNAP, vec(-0.2, 1.45, 7.9)), (L, vec(0.1, 1.5, 7.0))])
    tg = spline(u, [(0.0, vec(0.0, 1.5, 0.0)), (L, vec(0.05, 1.42, 0.0))])
    s.look(e, tg, 46)
    if on > 0:           # the wall's light back on the car and the ground
        s.lamp(vec(0.3, 1.6, 1.2), vec(2.2, 1.7, 1.0) * on, radius=0.5, rng=2.4, shadow=False)
    s.post = dict(beams=beams, glow=0.5 if on > 0 else 0.4, motes=on > 0, t=t)


# ---------------------------------------------------------------- the frames
def frame(i, size=(640, 400), ss=2):
    name, k, n = shot_of(i)
    u, L = k / FPS, n / FPS
    s = dark_scene(size, ss)
    s.time = i / FPS
    s.shot = name
    BUILD[name](s, u, L)
    return s


BUILD = dict(title=title_frame)


def render_frame(i, out_png, size=(640, 400), ss=2, work=WORK, threads=None):
    from PIL import Image
    import time
    name, k, n = shot_of(i)
    t0 = time.time()
    if name in DRAWN:
        out = DRAWN[name](k / FPS, n / FPS, size, ss)
    else:
        s = frame(i, size, ss)
        scn = os.path.join(work, 'f%04d_%d.scn' % (i, os.getpid())); ppm = scn[:-4] + '.ppm'; dep = scn[:-4] + '.dep'
        s.write(scn)
        env = dict(os.environ)
        if threads:
            env['OMP_NUM_THREADS'] = str(threads)
        subprocess.run([RENDER, scn, ppm, dep], check=True, env=env)
        rgb = np.asarray(Image.open(ppm).convert('RGB'), float) / 255.0
        dep_a = np.fromfile(dep, np.float32).reshape(size[1], size[0])
        out = P6.post(s, rgb, dep_a, **s.post)
        for f in [ppm, scn, dep] + getattr(s, 'tmp_files', []):
            if os.path.exists(f):
                os.remove(f)
    Image.fromarray((np.clip(out, 0, 1) * 255 + 0.5).astype(np.uint8)).save(out_png)
    print('frame %d (%s): %.1f s' % (i, name, time.time() - t0), flush=True)


DRAWN = {}


def table():
    rows = []
    for k, (name, a, what) in enumerate(SHOTS):
        b = SHOTS[k + 1][1] if k + 1 < len(SHOTS) else TOTAL
        heard = ['%s: "%s"' % (who, w) for who, t, w in LINES.lines('English') if a <= round(t * FPS) < b]
        rows.append((name, a, b - 1, a / FPS, (b - a) / FPS, what, heard))
    return rows


def main(argv):
    def opt(name, default):
        return argv[argv.index(name) + 1] if name in argv else default
    size = tuple(int(v) for v in opt('--size', '640x400').split('x'))
    ss = int(opt('--ss', '2'))
    threads = opt('--threads', os.environ.get('OMP_NUM_THREADS', '3'))
    if argv[0] == 'still':
        render_frame(int(argv[1]), argv[2], size, ss, threads=threads)
    elif argv[0] == 'frames':
        from concurrent.futures import ThreadPoolExecutor
        out = argv[1]; os.makedirs(out, exist_ok=True)
        a, b = (int(v) for v in opt('--only', '0-%d' % (TOTAL - 1)).split('-'))
        todo = [i for i in range(a, b + 1, int(opt('--step', '1'))) if '--redo' in argv or not os.path.exists(os.path.join(out, 'f%04d.png' % i))]
        with ThreadPoolExecutor(int(opt('--jobs', '1'))) as ex:
            list(ex.map(lambda i: render_frame(i, os.path.join(out, 'f%04d.png' % i), size, ss, threads=threads), todo))
        print('rendered', len(todo), 'frames to', out)
    elif argv[0] == 'table':
        for name, a, b, t, d, what, heard in table():
            print('%-8s %4d-%4d  %5.2f s  %4.1f s  %s%s' % (name, a, b, t, d, what, ''.join('\n' + ' ' * 36 + h for h in heard)))
    else:
        print(__doc__)


if __name__ == '__main__':
    main(sys.argv[1:])
