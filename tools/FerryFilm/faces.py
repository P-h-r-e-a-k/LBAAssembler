"""Face tests for film 3 (the Polar dream's two endings): close-up stills of FunFrock and Twinsen, each lit as its shot will
be, and a short clip of FunFrock acting (a grin, a laugh, the grin fading), to judge whether the films can hold close-ups.

    python faces.py still <name> <out.png> [--size 640x400] [--ss 2]     one still (names: `python faces.py list`)
    python faces.py stills <out folder>                                  all of them, and each as the game will show it
                                                                          (<name>_game.png: 320x200, 256 colours, twice the size)
    python faces.py clip <frames folder> [--only a-b]                    the clip's frames (CLIP_FRAMES of them, 15 a second)
    python faces.py mp4 <frames folder> <out.mp4> [--game]               the clip as a video (--game: as the game shows it)

DREAMFILM_RENDER / DREAMFILM_WORK name the renderer and a folder for its scene files; DREAMFILM_THREADS how many threads a
render may use (OMP_NUM_THREADS, or 3)."""
import math
import os
import subprocess
import sys
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, 'render'))
sys.path.insert(0, HERE)
from scenelib import *      # noqa: E402
import models as M          # noqa: E402
import models2 as M2        # noqa: E402
import models3 as M3        # noqa: E402

FPS = 15
RENDER = os.environ.get('DREAMFILM_RENDER', 'E:/dump/TEMP/dreamfilm/work/render.exe')
WORK = os.environ.get('DREAMFILM_WORK', 'E:/dump/TEMP/dreamfilm/work/tmp')
THREADS = os.environ.get('DREAMFILM_THREADS', os.environ.get('OMP_NUM_THREADS', '3'))


def base(size, ss):
    s = Scene(size[0], size[1], ss)
    M.materials(s); M2.materials(s); M3.materials(s)
    s.sea = 0; s.fog_density = 0.0
    return s


# ---------------------------------------------------------------- FunFrock: a giant over the island, seen from below, by day
FF = dict(
    grin=dict(smile=1.0, mouth_open=0.03, cheeks=1.0, lids=0.34, lids_low=0.42, brow_in=-1.0, brow_asym=0.35, head_pitch=10, head_yaw=-8,
              head_roll=5, gaze=(0.15, -0.5), sneer=0.25),
    laugh=dict(smile=0.75, mouth_open=0.12, jaw=1.0, cheeks=1.0, lids=0.97, lids_low=0.0, brow_in=-0.2, brow_up=0.7, head_pitch=-20,
               head_yaw=6, head_roll=-4, shoulders=1.0, tuft_nod=14, mouth_wide=0.95),
    fade1=dict(smile=0.55, mouth_open=0.026, cheeks=0.5, lids=0.12, lids_low=0.15, brow_in=-0.45, brow_up=0.2, head_pitch=4, head_yaw=-4,
               gaze=(-0.55, -0.35), lid_tilt=-6),
    fade2=dict(smile=0.05, mouth_open=0.022, cheeks=0.1, lids=0.04, brow_in=0.35, brow_up=0.6, head_pitch=0, head_yaw=-10, head_roll=-3,
               gaze=(-0.75, -0.5), eye_big=1.14, pupil=0.4, lid_tilt=4, mouth_wide=0.9),
    fade3=dict(smile=-0.75, mouth_open=0.05, jaw=0.45, cheeks=0.0, lids=0.0, brow_in=1.0, brow_up=1.0, head_pitch=-5, head_yaw=-14,
               head_roll=-6, gaze=(-0.8, -0.65), eye_big=1.3, pupil=0.3, lid_tilt=12, mouth_wide=0.72, shoulders=0.8),
)


def ff_scene(pose, size, ss, t=0.0):
    s = base(size, ss)
    s.time = t
    s.zenith = vec(*srgb(58, 110, 206)); s.horizon = vec(*srgb(176, 206, 236))
    s.cloud_cover = 0.5
    s.sun_dir = unit(vec(-0.55, 0.5, 0.62)); s.sun_col = vec(2.7, 2.45, 2.05)
    s.exposure = 0.42
    M3.funfrock(s, pose)
    hy = M3.FF_HEAD[1]
    s.look(vec(0.2, hy - 0.3, 1.15), vec(0.0, hy - 0.03, 0.04), 31)
    return s


# ---------------------------------------------------------------- Twinsen
def tw_asleep(size, ss, t=0.0):
    """Asleep on his pillow, smiling: the bedside candle's light on one side, the night's blue on the other."""
    s = base(size, ss)
    s.set_night(cover=1.0, cloud_dark=(0.012, 0.016, 0.03), cloud_lit=(0.012, 0.016, 0.03), town_glow=(0, 0, 0), amb_add=(0.035, 0.05, 0.09))
    s.sun_dir = unit(vec(0.3, 0.8, 0.5)); s.sun_col = vec(0.1, 0.13, 0.22)
    s.zenith = vec(0.02, 0.03, 0.06); s.horizon = vec(0.02, 0.03, 0.06)
    s.exposure = 0.95
    # the bed: he lies on his back along +z (his head toward -z), the pillow under his head, the duvet to his chest
    s.rbox('pillow', 'pillow', (0, -0.035, -0.34), (0.36, 0.07, 0.22), R=0.12, rnd=0.06)
    s.ellipsoid('pillow', 'pillow', (0, 0.0, -0.36), (0.3, 0.07, 0.17), k=0.08)
    s.sphere('pillow', 'pillow', (0, 0.36, -0.3), 0.36, op=SUB, k=0.1)                    # (the dent his head makes)
    s.box('bed', 'duvet', (0, -0.12, 0.6), (0.6, 0.1, 0.9), rnd=0.05)
    s.ellipsoid('duvet', 'duvet', (0, 0.045, 0.42), (0.36, 0.1, 0.4), k=0.05)
    s.ellipsoid('duvet', 'duvet', (-0.2, 0.05, 0.3), (0.2, 0.07, 0.2), k=0.12)
    s.box('headboard', 'bedwood', (0, 0.1, -0.66), (0.62, 0.34, 0.04), rnd=0.02)
    s.box('bed2', 'pillow', (0, -0.14, -0.2), (0.6, 0.06, 0.5), rnd=0.03)
    # the candle on the bedside table, at his left
    cz = vec(0.5, 0.36, -0.42)
    s.cyl('candle', 'candle', cz - vec(0, 0.2, 0), cz - vec(0, 0.04, 0), 0.022)
    s.ellipsoid('flame', 'flame', cz, (0.011, 0.028, 0.011))
    s.lamp(cz + vec(-0.03, 0.03, 0.02), (4.2, 2.5, 1.05), radius=0.03, rng=0.42)
    pose = dict(lids=1.0, smile=0.95, cheeks=0.9, head_yaw=14, head_roll=-5, head_pitch=4, mouth_wide=1.1)
    with s.push(T(0, 0.085, 0.02) @ Rx(-90) @ Rx(12)):
        head = M3.twinsen_bust(s, pose, dress='pyjamas')
    # from over his chest, a little to the candle's side, his head upright in the picture and leant over on the pillow
    s.look(head + vec(0.28, 0.56, 0.3), head + vec(0.05, 0.0, 0.0), 35)
    s.up = unit(vec(0.32, 0.2, -1))
    return s


def tw_falling(size, ss, t=0.0):
    """Falling into white, frightened: seen from above, his hands thrown up toward us, his pony tail streaming up."""
    s = base(size, ss)
    s.zenith = vec(3.2, 3.2, 3.2); s.horizon = vec(2.6, 2.75, 3.0); s.cloud_cover = 0.0
    s.sun_dir = unit(vec(-0.5, 0.75, 0.42)); s.sun_col = vec(2.0, 1.9, 1.75)
    s.exposure = 0.4
    pose = dict(lids=0.0, eye_big=1.22, pupil=0.75, mouth_open=1.0, mouth_wide=0.82, smile=-0.5, lid_tilt=14, gaze=(0.0, 0.25),
                head_pitch=-34, head_roll=7, head_yaw=-5, tail_lift=0.85, tail_sway=-10, tail_nod=-30)
    arms = dict(l=(vec(-0.26, 0.3, 0.3), vec(-0.3, 0.8, 0.6), vec(0.1, -0.3, 1), 0.1, 1.0),
                r=(vec(0.22, 0.2, 0.36), vec(0.3, 0.7, 0.7), vec(-0.1, -0.4, 1), 0.25, 1.0))
    with s.push(Rz(-12) @ Rx(24)):
        M3.twinsen_bust(s, pose, dress='jumper', arms=arms)
    s.look(vec(0.05, 0.62, 0.68), vec(-0.04, 0.25, 0.1), 38)
    return s


def tw_reach(size, ss, t=0.0):
    """Reaching out to the crystal as it opens: its green-white light on his face from in front and below, dusk behind him."""
    s = base(size, ss)
    s.set_night(cover=1.0, cloud_dark=(0.02, 0.03, 0.06), cloud_lit=(0.03, 0.05, 0.08), town_glow=(0.0, 0.03, 0.02), amb_add=(0.03, 0.045, 0.06))
    s.sun_dir = unit(vec(-0.5, 0.6, -0.5)); s.sun_col = vec(0.35, 0.4, 0.6)
    s.zenith = vec(0.04, 0.07, 0.12); s.horizon = vec(0.05, 0.1, 0.12)
    s.exposure = 0.8
    light = vec(-0.42, 0.24, 0.6)
    s.lamp(light, (3.4, 6.2, 4.3), radius=0.06, rng=0.45)
    s.lamp(vec(0.5, 0.5, -0.3), (0.6, 0.36, 0.66), radius=0.1, rng=0.6, shadow=False)          # (a rim from behind: the dusk)
    pose = dict(lids=0.03, eye_big=1.1, pupil=0.9, mouth_open=0.3, smile=0.7, cheeks=0.5, lid_tilt=8, gaze=(0.35, -0.3),
                head_yaw=-12, head_pitch=4, head_roll=5, tail_sway=-6, tail_turn=-40)
    arms = dict(l=(vec(-0.25, 0.07, 0.4), vec(-0.4, -0.05, 1.0), vec(0.0, -1, 0.5), 0.08, 0.9))
    with s.push(Ry(6) @ Rx(-6)):
        M3.twinsen_bust(s, pose, dress='jumper', arms=arms)
    s.look(vec(0.1, 0.2, 0.8), vec(-0.07, 0.2, 0.05), 36)
    return s


STILLS = dict(
    ff_grin=lambda size, ss: ff_scene(FF['grin'], size, ss),
    ff_laugh=lambda size, ss: ff_scene(FF['laugh'], size, ss),
    ff_fade1=lambda size, ss: ff_scene(FF['fade1'], size, ss),
    ff_fade2=lambda size, ss: ff_scene(FF['fade2'], size, ss),
    ff_fade3=lambda size, ss: ff_scene(FF['fade3'], size, ss),
    tw_asleep=tw_asleep, tw_falling=tw_falling, tw_reach=tw_reach,
)


# ---------------------------------------------------------------- the clip: FunFrock's grin -> laugh -> the grin fading
CLIP_SECONDS = 3.8
CLIP_FRAMES = int(round(CLIP_SECONDS * FPS))
# the marks its acting hangs on (seconds)
BREATH = 0.62       # he draws breath for it: the head dips, the shoulders rise
LAUGH = 0.92        # the head goes back, the mouth opens
LAUGH_END = 2.25    # the last "ha"
SEES = 2.42         # his eyes open on something behind us and to his right: they go first
HAS = (0.98, 1.24, 1.5, 1.77, 2.03)      # each "ha": the jaw's bounce, the shoulders' heave


def _k(t, pts):
    return float(keys(t, pts))


def ha(t):
    """The laugh's beat at t (0..1): up fast at each "ha", down slower, weaker toward the end."""
    v = 0.0
    for j, a in enumerate(HAS):
        x = t - a
        if 0 <= x < 0.26:
            v = max(v, (1 - 0.1 * j) * math.sin(math.pi * min(1.0, x / 0.09) / 2) * (1 - max(0.0, x - 0.09) / 0.17))
    return v


def ff_target(t):
    """What each part of his face is asked for at t: every part on its own clock, none starting with another."""
    h = ha(t)
    lg = _k(t, [(LAUGH - 0.05, 0.0), (LAUGH + 0.2, 1.0), (LAUGH_END, 1.0), (LAUGH_END + 0.3, 0.0)])          # how much he is laughing
    fade = _k(t, [(SEES + 0.22, 0.0), (SEES + 0.7, 0.55), (SEES + 1.15, 1.0)])                            # the mouth's fall, last of all
    p = dict(M3.FF_POSE)
    # the head: looking down at the little car, a dip for breath, thrown back, down again, then drawn back and turned away
    p['head_pitch'] = _k(t, [(0.0, 10), (BREATH - 0.12, 11), (BREATH + 0.18, 16), (LAUGH + 0.26, -18), (LAUGH_END - 0.1, -15),
                             (LAUGH_END + 0.36, 5), (SEES + 0.5, 3), (SEES + 1.0, -5)]) - 3.0 * h
    p['head_yaw'] = _k(t, [(0.0, -8), (BREATH, -6), (LAUGH + 0.4, 6), (LAUGH_END, 3), (SEES + 0.3, -3), (SEES + 0.95, -14)])
    p['head_roll'] = _k(t, [(0.0, 5), (LAUGH + 0.1, 3), (LAUGH + 0.5, -4), (LAUGH_END + 0.2, -1), (SEES + 0.8, -6)]) + 2.0 * math.sin(t * 9.0) * lg
    p['shoulders'] = _k(t, [(BREATH - 0.05, 0.0), (BREATH + 0.22, 0.7), (LAUGH + 0.15, 0.35), (LAUGH_END, 0.3), (LAUGH_END + 0.4, 0.0),
                            (SEES + 0.6, 0.0), (SEES + 1.05, 0.8)]) + 0.65 * h * lg
    # the eyes: on the car; shut by the laugh (a beat after the mouth); open, then at once away to what he sees
    p['gaze'] = (_k(t, [(0.0, 0.15), (0.28, 0.15), (0.38, -0.1), (LAUGH_END + 0.1, 0.0), (SEES, 0.0), (SEES + 0.09, -0.6), (SEES + 0.9, -0.8)]),
                 _k(t, [(0.0, -0.5), (LAUGH_END + 0.1, -0.3), (SEES, -0.25), (SEES + 0.09, -0.4), (SEES + 0.9, -0.65)]))
    shut = _k(t, [(LAUGH + 0.1, 0.0), (LAUGH + 0.28, 1.0), (LAUGH_END + 0.05, 1.0), (LAUGH_END + 0.22, 0.0)])
    wide = _k(t, [(SEES + 0.05, 0.0), (SEES + 0.32, 0.45), (SEES + 0.75, 0.6), (SEES + 1.1, 1.0)])
    lids = lerp(0.34, 0.0, wide)
    lids = lerp(lids, 0.97, shut)
    for at in (0.3, SEES + 0.52):                      # a blink as his eyes move; another as it sinks in
        lids = max(lids, min(1.0, M2.blink(t, at, 0.2) * 1.05))
    p['lids'] = lids
    p['lids_low'] = lerp(0.42, 0.0, max(shut, min(1.0, wide * 2)))
    p['eye_big'] = 1.0 + 0.3 * wide
    p['pupil'] = lerp(0.5, 0.3, wide)
    p['lid_tilt'] = lerp(-14, 12, _k(t, [(SEES + 0.2, 0.0), (SEES + 0.95, 1.0)]))
    # the brows: the scowl; up with the laugh (after the head has started back); then the inner ends climb, one before the other
    p['brow_up'] = _k(t, [(LAUGH + 0.12, 0.0), (LAUGH + 0.4, 0.7), (LAUGH_END + 0.05, 0.6), (LAUGH_END + 0.3, 0.05), (SEES + 0.16, 0.1),
                          (SEES + 0.5, 0.6), (SEES + 1.1, 1.0)]) + 0.12 * h
    p['brow_in'] = _k(t, [(0.0, -1.0), (LAUGH + 0.15, -1.0), (LAUGH + 0.45, -0.2), (LAUGH_END + 0.1, -0.3), (LAUGH_END + 0.3, -0.8),
                          (SEES + 0.14, -0.7), (SEES + 0.62, 0.3), (SEES + 1.15, 1.0)])
    p['brow_asym'] = _k(t, [(0.0, 0.35), (LAUGH, 0.3), (LAUGH + 0.3, 0.0), (SEES + 0.1, 0.0), (SEES + 0.4, 0.4), (SEES + 1.0, 0.1)])
    # the mouth: the grin; wide open and bouncing; shut to the grin again -- which goes last, corners first
    grin_open = 0.03
    p['mouth_open'] = lerp(lerp(grin_open, 0.088 + 0.04 * h, lg), 0.05, fade) if fade < 0.999 else 0.05
    p['mouth_open'] = lerp(p['mouth_open'], 0.022, math.sin(math.pi * min(1.0, fade * 1.6)) * 0.6 if fade < 0.625 else 0.0)
    p['jaw'] = lerp(lg * (0.72 + 0.28 * h), 0.45, fade)
    p['smile'] = lerp(lerp(1.0, 0.75, lg), -0.75, fade)
    p['mouth_wide'] = lerp(lerp(1.0, 0.95, lg), 0.72, fade)
    p['sneer'] = lerp(0.25, 0.0, max(lg, fade))
    p['cheeks'] = lerp(1.0, 0.0, _k(t, [(SEES + 0.3, 0.0), (SEES + 1.0, 1.0)]))
    return p


SPRUNG = (('head_pitch', 2.6, 0.5), ('head_yaw', 2.2, 0.6), ('head_roll', 2.4, 0.55), ('shoulders', 3.0, 0.6))


def ff_act(t):
    """His pose at t: the head and shoulders follow what is asked through springs (they ease in, go a hair past and settle), the
    tuft on his crown swings behind the head's own moves."""
    p = ff_target(t)
    dt = 1.0 / 240
    n = int(round((t + 1.0) / dt))
    st = {k: [ff_target(-1.0)[k], 0.0] for k, _, _ in SPRUNG}
    tuft = [0.0, 0.0, 0.0, 0.0]         # nod, its speed; sway, its speed
    last = {k: st[k][0] for k in st}
    for i in range(n):
        q = ff_target(-1.0 + (i + 1) * dt)
        for k, f, z in SPRUNG:
            w = 2 * math.pi * f
            x, v = st[k]
            v += (-w * w * (x - q[k]) - 2 * z * w * v) * dt
            st[k] = [x + v * dt, v]
        # the tuft: driven by how fast the head pitches and rolls
        w = 2 * math.pi * 3.4
        ap = (st['head_pitch'][0] - last['head_pitch']) / dt; ar = (st['head_roll'][0] - last['head_roll']) / dt
        for j, drive in ((0, -ap * 0.08), (2, ar * 0.08)):
            x, v = tuft[j], tuft[j + 1]
            v += (-w * w * (x - drive) - 2 * 0.22 * w * v) * dt
            tuft[j], tuft[j + 1] = x + v * dt, v
        last = {k: st[k][0] for k in st}
    for k, _, _ in SPRUNG:
        p[k] = st[k][0]
    p['tuft_nod'] = max(-30.0, min(30.0, tuft[0]))
    p['tuft_sway'] = max(-30.0, min(30.0, tuft[2]))
    p['head_pitch'] += 0.8 * math.sin(2 * math.pi * t / 3.1)       # (never quite still)
    return p


def clip_scene(i, size, ss):
    t = i / FPS
    s = ff_scene(ff_act(t), size, ss, t)
    # the camera: a slow push in, a little up with the laugh
    hy = M3.FF_HEAD[1]
    u = ease(t / CLIP_SECONDS)
    s.look(vec(0.16 - 0.03 * u, hy - 0.42 + 0.02 * u, 1.24 - 0.1 * u), vec(0.0, hy - 0.035 + 0.02 * _k(t, [(LAUGH, 0.0), (LAUGH + 0.4, 1.0), (LAUGH_END + 0.3, 0.2)]), 0.03), 31)
    return s


# ---------------------------------------------------------------- rendering
def render(s, out_png, tag='f'):
    from PIL import Image
    os.makedirs(WORK, exist_ok=True)
    scn = os.path.join(WORK, '%s_%d.scn' % (tag, os.getpid())); ppm = scn[:-4] + '.ppm'
    s.write(scn)
    env = dict(os.environ, OMP_NUM_THREADS=THREADS)
    flags = 0x00004000 if os.name == 'nt' else 0      # (below normal priority: the PC is in use)
    subprocess.run([RENDER, scn, ppm], check=True, env=env, creationflags=flags)
    Image.open(ppm).convert('RGB').save(out_png)
    os.remove(scn); os.remove(ppm)


def game_look(pngs, outs):
    """Pictures as the game shows a film: 320x200, one palette of 256 colours for them all, shown at twice the size, unsmoothed."""
    from PIL import Image
    import make_film as MF
    small = [MF.small(Image.open(p)) for p in pngs]
    lut = MF.lut_for(MF.shot_palette(small))
    pal = MF.shot_palette(small)
    for a, o in zip(small, outs):
        Image.fromarray(pal[MF.fit(a, lut)]).resize((640, 400), Image.NEAREST).save(o)


def main(argv):
    import time

    def opt(name, default):
        return argv[argv.index(name) + 1] if name in argv else default
    size = tuple(int(v) for v in opt('--size', '640x400').split('x'))
    ss = int(opt('--ss', '2'))
    if not argv or argv[0] == 'list':
        print(' '.join(STILLS)); return
    if argv[0] == 'still':
        t0 = time.time()
        render(STILLS[argv[1]](size, ss), argv[2], argv[1])
        print('%s: %.1f s' % (argv[1], time.time() - t0))
    elif argv[0] == 'stills':
        os.makedirs(argv[1], exist_ok=True)
        for name in (opt('--only', ','.join(STILLS))).split(','):
            t0 = time.time()
            out = os.path.join(argv[1], name + '.png')
            render(STILLS[name](size, ss), out, name)
            game_look([out], [out[:-4] + '_game.png'])
            print('%s: %.1f s' % (name, time.time() - t0), flush=True)
    elif argv[0] == 'clip':
        os.makedirs(argv[1], exist_ok=True)
        a, b = (int(v) for v in opt('--only', '0-%d' % (CLIP_FRAMES - 1)).split('-'))
        for i in range(a, b + 1):
            t0 = time.time()
            render(clip_scene(i, size, ss), os.path.join(argv[1], 'f%04d.png' % i), 'c%d' % i)
            print('frame %d: %.1f s' % (i, time.time() - t0), flush=True)
    elif argv[0] == 'mp4':
        from PIL import Image
        src, out = argv[1], argv[2]
        names = sorted(f for f in os.listdir(src) if f.startswith('f') and f.endswith('.png'))
        tmp = src
        if '--game' in argv:
            tmp = os.path.join(src, 'game'); os.makedirs(tmp, exist_ok=True)
            game_look([os.path.join(src, n) for n in names], [os.path.join(tmp, n) for n in names])
        ff = os.environ.get('FFMPEG')
        if not ff:
            import imageio_ffmpeg
            ff = imageio_ffmpeg.get_ffmpeg_exe()
        subprocess.run([ff, '-y', '-loglevel', 'error', '-framerate', str(FPS), '-i', os.path.join(tmp, 'f%04d.png'), '-c:v', 'libx264', '-pix_fmt', 'yuv420p',
                        '-crf', '14', '-vf', 'scale=1280:800:flags=neighbor', out], check=True)
        print('wrote', out)
    else:
        print(__doc__)


if __name__ == '__main__':
    main(sys.argv[1:])
