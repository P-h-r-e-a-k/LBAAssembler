"""Face tests for film 3 (the Polar dream's two endings): close-up stills of FunFrock and Twinsen, each lit as its shot will
be, and a short clip of FunFrock acting (a grin, a laugh, the grin fading), to judge whether the films can hold close-ups.

    python faces.py still <name> <out.png> [--size 640x400] [--ss 2]     one still (names: `python faces.py list`)
    python faces.py stills <out folder>                                  all of them, and each as the game will show it
                                                                          (<name>_game.png: 320x200, 256 colours, twice the size)
    python faces.py clip <funfrock|fall|steer> <frames folder> [--only a-b]   a clip's frames (15 a second): FunFrock's grin, laugh
                                                                          and the grin fading; Twinsen falling into white and
                                                                          asleep on his pillow; his sleeping hands steering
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
    laugh=dict(smile=0.75, mouth_open=0.12, jaw=1.0, cheeks=1.0, lids=0.97, lids_low=0.0, brow_in=-0.2, brow_up=0.7, head_pitch=-12,
               head_yaw=6, head_roll=-4, shoulders=1.0, tuft_nod=14, mouth_wide=0.95),
    fade1=dict(smile=0.55, mouth_open=0.026, cheeks=0.5, lids=0.12, lids_low=0.15, brow_in=-0.45, brow_up=0.2, head_pitch=4, head_yaw=-4,
               gaze=(-0.55, -0.35), lid_tilt=-6),
    fade2=dict(smile=0.05, mouth_open=0.022, cheeks=0.1, lids=0.04, brow_in=0.35, brow_up=0.6, head_pitch=0, head_yaw=-10, head_roll=-3,
               gaze=(-0.75, -0.5), eye_big=1.14, pupil=0.4, lid_tilt=4, mouth_wide=0.9),
    fade3=dict(smile=-0.75, mouth_open=0.05, jaw=0.45, cheeks=0.0, lids=0.0, brow_in=1.0, brow_up=1.0, head_pitch=-5, head_yaw=-14,
               head_roll=-6, gaze=(-0.8, -0.65), eye_big=1.3, pupil=0.3, lid_tilt=12, mouth_wide=0.72, shoulders=0.8, sweat=0.6, tuft_droop=0.8),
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


def ff_whole(pose, size, ss, eye, at, fov=34, chest=None, bar=None):
    s = base(size, ss)
    s.zenith = vec(*srgb(58, 110, 206)); s.horizon = vec(*srgb(176, 206, 236))
    s.cloud_cover = 0.5
    s.sun_dir = unit(vec(-0.55, 0.5, 0.62)); s.sun_col = vec(2.7, 2.45, 2.05)
    s.exposure = 0.42
    M3.funfrock_body(s, pose, chest)
    if bar is not None:             # (his car's bumper, to hang from)
        s.capsule('bumper', 'rail', bar + vec(-0.7, 0, 0), bar + vec(0.7, 0, 0), 0.035)
    s.look(eye, at, fov)
    return s


def ff_stand(size, ss):
    p = dict(FF['grin'], head_pitch=4, head_yaw=-12, hand_r=vec(0.3, -0.22, 0.32), hand_r_fw=vec(-0.5, 0.2, 0.8), hand_r_palm=vec(-0.3, 0.9, 0.2),
             hand_r_curls=0.25, hand_r_spread=0.8, twist=-12)
    return ff_whole(p, size, ss, vec(0.9, 0.55, 2.9), vec(0, 0.8, 0), 34)


def ff_flick(size, ss):
    """Leaning down over the little car, the finger held back by the thumb."""
    p = dict(FF['grin'], lean=34, twist=-6, head_pitch=-14, head_yaw=-4, gaze=(0.25, -0.8), shoulders=0.5,
             hand_r=vec(0.22, -0.2, 0.5), hand_r_fw=vec(-0.1, 0.25, 0.95), hand_r_palm=vec(-1, -0.35, 0.0), hand_r_spread=1.0, **M3.FF_EXPR['flick_ready'])
    return ff_whole(p, size, ss, vec(-0.75, 0.2, 1.45), vec(0.08, 0.74, 0.46), 46)


def ff_hang(size, ss):
    """Hanging from his bumper by both hands, his legs kicking, the grin gone."""
    p = dict(FF['fade3'], head_pitch=14, head_yaw=10, head_roll=5, gaze=(0.2, -0.9), shoulders=1.0, tip=5, lean=-4,
             hand_l=vec(-0.24, 0.72, 0.16), hand_l_fw=vec(0.05, 1, 0.1), hand_l_palm=vec(0, -0.2, 1),
             hand_r=vec(0.24, 0.72, 0.16), hand_r_fw=vec(-0.05, 1, 0.1), hand_r_palm=vec(0, -0.2, 1),
             skirt=(0.1, -0.12), foot_l=(0.0, 0.12, 0.14), foot_r=(0.04, -0.1, 0.02), **M3.FF_EXPR['grip'])
    return ff_whole(p, size, ss, vec(0.75, 1.5, 2.7), vec(0, 0.95, 0.05), 36, bar=vec(0, M3.FF_CHEST + 0.84, 0.24))


# ---------------------------------------------------------------- Twinsen
BED = T(0, 0.085, 0.02) @ Rx(-90) @ Rx(12)        # him on his back, his head on the pillow


def tw_bed(size, ss, pose, arms=None, cam='face', t=0.0, push=0.0):
    """His bed by the candle's light, the night's blue on the other side (scene 0: teal duvet, cream pillows, the candle on the
    bedside table); he in his blue pyjamas and night cap. cam: 'face' (close on his face) or 'steer' (his hands too)."""
    s = base(size, ss)
    s.time = t
    s.set_night(cover=1.0, cloud_dark=(0.012, 0.016, 0.03), cloud_lit=(0.012, 0.016, 0.03), town_glow=(0, 0, 0), amb_add=(0.035, 0.05, 0.09))
    s.sun_dir = unit(vec(0.3, 0.8, 0.5)); s.sun_col = vec(0.1, 0.13, 0.22)
    s.zenith = vec(0.02, 0.03, 0.06); s.horizon = vec(0.02, 0.03, 0.06)
    s.exposure = 0.95
    s.rbox('pillow', 'pillow', (0, -0.035, -0.34), (0.36, 0.07, 0.22), R=0.12, rnd=0.06)
    s.ellipsoid('pillow', 'pillow', (0, 0.0, -0.36), (0.3, 0.07, 0.17), k=0.08)
    s.sphere('pillow', 'pillow', (0, 0.36, -0.3), 0.36, op=SUB, k=0.1)                    # (the dent his head makes)
    s.box('bed', 'duvet', (0, -0.12, 0.6), (0.6, 0.1, 0.9), rnd=0.05)
    dz = 0.16 if arms else 0.0                                                             # (his arms out over it)
    s.ellipsoid('duvet', 'duvet', (0, 0.045, 0.42 + dz), (0.36, 0.1, 0.4), k=0.05)
    s.ellipsoid('duvet', 'duvet', (-0.2, 0.05, 0.3 + dz), (0.2, 0.07, 0.2), k=0.12)
    s.box('headboard', 'bedwood', (0, 0.1, -0.66), (0.62, 0.34, 0.04), rnd=0.02)
    s.box('bed2', 'pillow', (0, -0.14, -0.2), (0.6, 0.06, 0.5), rnd=0.03)
    cz = vec(0.5, 0.36, -0.42)
    s.cyl('candle', 'candle', cz - vec(0, 0.2, 0), cz - vec(0, 0.04, 0), 0.022)
    fl = 1 + 0.06 * math.sin(t * 13.0) + 0.04 * math.sin(t * 7.3 + 1)                    # the flame's flicker
    s.ellipsoid('flame', 'flame', cz, (0.011, 0.028 * fl, 0.011))
    s.lamp(cz + vec(-0.03, 0.03, 0.02), (4.2 * fl, 2.5 * fl, 1.05 * fl), radius=0.03, rng=0.42)
    with s.push(BED):
        head = M3.twinsen_bust(s, pose, dress='pyjamas', arms=arms)
    if cam == 'face':     # from over his chest, a little to the candle's side, his head upright in the picture, leant over on the pillow
        s.look(head + vec(0.28, 0.56, 0.3) * (1 - 0.12 * push), head + vec(0.05, 0.0, 0.0), 35)
        s.up = unit(vec(0.32, 0.2, -1))
    elif cam == 'front':  # tw_steer's angle, closer: both eyes, the whole smile
        s.look(head + vec(0.2, 0.74, 0.36) * (1 - 0.1 * push), head + vec(0.03, 0.02, 0.02), 34)
        s.up = unit(vec(0.2, 0.6, -1))
    else:                 # from over his knees: his face and his hands on the wheel that isn't there
        s.look(head + vec(0.42, 0.78, 0.86) * (1 - 0.08 * push), head + vec(0.02, 0.06, 0.22), 36)
        s.up = unit(vec(0.2, 0.6, -1))
    return s


ASLEEP = dict(lids=1.0, smile=0.95, cheeks=0.9, head_yaw=14, head_roll=-5, head_pitch=4, mouth_wide=1.1)


def tw_asleep(size, ss, t=0.0):
    """Asleep on his pillow, smiling."""
    return tw_bed(size, ss, dict(ASLEEP, head_yaw=10), cam='front')


def wheel_hands(angle, gear=0.0, grip=0.75):
    """His hands on the wheel he dreams of (the bust's frame, lying or not): turned by angle (degrees); gear 0..1: the right hand
    off it and down to the gear stick."""
    C = vec(0, -0.17, 0.3); R = 0.125
    a = math.radians(angle)
    d = vec(math.cos(a), math.sin(a), 0)
    right = lerp(C + d * R, vec(0.25, -0.3, 0.2), gear)
    return dict(l=(C - d * R, vec(0.45, 0.35, 0.8), vec(1, 0, -0.25), grip, 0.2, 0.6),
                r=(right, lerp(vec(-0.45, 0.35, 0.8), vec(0, 0.3, 0.9), gear), vec(-1, 0, -0.25), grip + 0.1 * gear, 0.2, 0.6))


def tw_steer(size, ss, t=0.0):
    """Steering in his sleep."""
    return tw_bed(size, ss, dict(ASLEEP, head_roll=-9), arms=wheel_hands(16), cam='steer')


FALL = dict(lids=0.0, eye_big=1.22, pupil=0.75, mouth_open=1.0, mouth_wide=0.82, smile=-0.5, lid_tilt=14, gaze=(0.0, 0.25),
            head_pitch=-34, head_roll=7, head_yaw=-5, tail_lift=0.85, tail_sway=-10, tail_nod=-30)
FALL_ARMS = dict(l=(vec(-0.26, 0.3, 0.3), vec(-0.3, 0.8, 0.6), vec(0.1, -0.3, 1), 0.1, 1.0),
                 r=(vec(0.22, 0.2, 0.36), vec(0.3, 0.7, 0.7), vec(-0.1, -0.4, 1), 0.25, 1.0))


def tw_fall(size, ss, pose, arms, away=0.0, spin=0.0):
    """Falling into white, frightened: seen from above, his hands thrown up toward us, his pony tail streaming up. away: how far
    he has fallen from us (0 close .. 1); spin: his body's turn as he falls (degrees)."""
    s = base(size, ss)
    s.zenith = vec(3.2, 3.2, 3.2); s.horizon = vec(2.6, 2.75, 3.0); s.cloud_cover = 0.0
    s.sun_dir = unit(vec(-0.5, 0.75, 0.42)); s.sun_col = vec(2.0, 1.9, 1.75)
    s.exposure = 0.4
    with s.push(Rz(-12 + spin) @ Rx(24)):
        M3.twinsen_bust(s, pose, dress='jumper', arms=arms)
    eye = vec(0.05, 0.62, 0.68); at = vec(-0.04, 0.25, 0.1)
    s.look(at + (eye - at) * (1 + 1.3 * away), at, 38)
    return s


def tw_falling(size, ss, t=0.0):
    return tw_fall(size, ss, FALL, FALL_ARMS)


def tw_reach(size, ss, t=0.0):
    """Reaching out to the crystal as it opens: its green-white light on his face from in front, the dusk's rim behind him."""
    s = base(size, ss)
    s.set_night(cover=1.0, cloud_dark=(0.02, 0.03, 0.06), cloud_lit=(0.03, 0.05, 0.08), town_glow=(0.0, 0.03, 0.02), amb_add=(0.03, 0.045, 0.06))
    s.sun_dir = unit(vec(-0.5, 0.6, -0.5)); s.sun_col = vec(0.35, 0.4, 0.6)
    s.zenith = vec(0.04, 0.07, 0.12); s.horizon = vec(0.05, 0.1, 0.12)
    s.exposure = 0.8
    light = vec(-0.42, 0.24, 0.6)
    s.lamp(light, (2.5, 4.3, 3.2), radius=0.06, rng=0.45)                                       # (green-white on his tan: little red in it)
    s.lamp(vec(0.5, 0.5, -0.3), (0.6, 0.36, 0.66), radius=0.1, rng=0.6, shadow=False)          # (a rim from behind: the dusk)
    s.lamp(vec(0.7, 0.35, 0.7), (1.5, 0.95, 0.6), radius=0.1, rng=0.6, shadow=False)           # (the day's last warmth on his other cheek: skin stays skin)
    pose = dict(lids=0.03, eye_big=1.1, pupil=0.9, mouth_open=0.3, smile=0.7, cheeks=0.5, lid_tilt=8, gaze=(0.35, -0.3),
                head_yaw=-12, head_pitch=4, head_roll=5, tail_sway=-6, tail_turn=-40)
    arms = dict(l=(vec(-0.25, 0.07, 0.4), vec(-0.4, -0.05, 1.0), vec(0.0, -1, 0.5), 0.08, 0.9))
    with s.push(Ry(6) @ Rx(-6)):
        M3.twinsen_bust(s, pose, dress='jumper', arms=arms)
    s.look(vec(0.1, 0.2, 0.8), vec(-0.07, 0.2, 0.05), 36)
    return s


def ff_flickshot(f, t=0.0):
    """The flick as a shot of its own: his hand over the peak's edge, the tiny car in front of the finger (a stand-in: the car is
    the DREAM SET lane's)."""
    def make(size, ss):
        s = base(size, ss)
        s.zenith = vec(*srgb(58, 110, 206)); s.horizon = vec(*srgb(176, 206, 236)); s.cloud_cover = 0.45
        s.sun_dir = unit(vec(-0.5, 0.6, 0.55)); s.sun_col = vec(2.7, 2.45, 2.05); s.exposure = 0.42
        s.mat('rock', srgb(120, 84, 56), 0.08, 10); s.mat('toycar', srgb(200, 36, 30), 0.6, 60); s.mat('toywheel', srgb(30, 30, 32), 0.2, 20)
        s.rbox('rock', 'rock', (0.1, -0.27, 0.3), (0.9, 0.2, 0.42), R=0.2, rnd=0.05)
        q = M3.flick(f, t)
        k = q['kick']
        cx = 0.31 + 0.3 * k         # the car: flicked away along the edge, off the ground
        with s.push(T(cx, -0.03 + 0.17 * k, 0.32 + 0.04 * k) @ Rz(-150 * k) @ Ry(90)):
            s.rbox('toycar', 'toycar', (0, 0.0, 0), (0.035, 0.016, 0.065), R=0.02, rnd=0.012)
            s.ellipsoid('toycar', 'toycar', (0, 0.022, -0.008), (0.026, 0.02, 0.03), k=0.01)
            for wx in (-1, 1):
                for wz in (-1, 1):
                    s.sphere('toywheel', 'toywheel', (wx * 0.036, -0.018, wz * 0.04), 0.017)
        # the hand: its fingers toward the car (+x), the palm down, the wrist kicking forward and up with the flick
        with s.push(T(0.1 + 0.06 * k, 0.1 + 0.05 * k, 0.33) @ Ry(90) @ Rx(-12 - 16 * k)):
            M3.funfrock_hand(s, f, t)
        s.look(vec(0.5, 0.1, 0.95), vec(0.36, 0.08, 0.3), 34)
        return s
    return make



# ---------------------------------------------------------------- Zoe
ZO = M3.ZOE_EXPR


def zoe_scene(pose, dress, size, ss, arms=None, light='harbour', cam=None, t=0.0, extra=None):
    """Zoe from the waist up. light: 'harbour' (the opening film's harbour wall: a heavy sky, the last low sun warm from her
    side) or 'bedside' (the candle's, the night's blue behind her: the dream's last shot)."""
    s = base(size, ss)
    s.time = t
    if light == 'harbour':
        s.zenith = vec(*srgb(70, 92, 140)); s.horizon = vec(*srgb(196, 190, 190)); s.cloud_cover = 0.85
        s.sun_dir = unit(vec(-0.6, 0.38, 0.6)); s.sun_col = vec(2.9, 2.3, 1.7); s.exposure = 0.46
    else:
        s.set_night(cover=1.0, cloud_dark=(0.012, 0.016, 0.03), cloud_lit=(0.012, 0.016, 0.03), town_glow=(0, 0, 0), amb_add=(0.035, 0.05, 0.09))
        s.sun_dir = unit(vec(0.3, 0.8, 0.5)); s.sun_col = vec(0.1, 0.13, 0.22)
        s.zenith = vec(0.02, 0.03, 0.06); s.horizon = vec(0.02, 0.03, 0.06); s.exposure = 0.95
        s.lamp(vec(-0.45, 0.2, 0.5), (4.2, 2.5, 1.05), radius=0.03, rng=0.5)
        s.lamp(vec(0.6, 0.4, 0.5), (0.3, 0.4, 0.7), radius=0.1, rng=0.6, shadow=False)
        s.box('wall', 'bedwood', (0, 0.2, -0.9), (3, 3, 0.05), rnd=0)
    head = M3.zoe_bust(s, pose, dress, arms)
    if extra:
        extra(s, head)
    eye, at, fov = cam or (vec(0.16, 0.06, 0.98), vec(0.0, 0.035, 0.05), 30)
    s.look(head + eye, head + at, fov)
    return s


def zoe_whole(pose, dress, size, ss):
    s = base(size, ss)
    s.zenith = vec(*srgb(70, 92, 140)); s.horizon = vec(*srgb(196, 190, 190)); s.cloud_cover = 0.85
    s.sun_dir = unit(vec(-0.6, 0.38, 0.6)); s.sun_col = vec(2.9, 2.3, 1.7); s.exposure = 0.46
    s.mat('quay', srgb(150, 140, 128), 0.08, 10)
    s.box('quay', 'quay', (0, -0.1, 0), (3, 0.1, 3), rnd=0)
    M3.zoe_body(s, pose, dress)
    s.look(vec(0.55, 0.75, 2.35), vec(0, 0.6, 0), 33)
    return s


def zoe_shoulder(size, ss, t=0.0):
    """The dream's last shot: her hand on his shoulder, he waking."""
    s = tw_bed(size, ss, dict(lids=0.62, lids_low=0.15, smile=0.35, cheeks=0.2, head_yaw=-16, head_roll=4, gaze=(0.6, 0.2), lid_tilt=5), cam='front')
    top = (BED @ np.array([-0.172, 0.0, 0.0, 1.0]))[:3] + vec(-0.01, 0.07, 0.0)
    M3.zoe_arm(s, 1, top + vec(-0.25, 0.25, 0.14), top, vec(0.8, -0.45, -0.25), vec(0.25, -1, 0.05), **{k[7:]: v for k, v in ZO['on_shoulder'].items()},
               pole=(-0.3, 0.9, 0.5))
    head = (BED @ np.array([0, 0.245, 0.012, 1.0]))[:3]
    s.look(head + vec(0.0, 0.94, 0.5), head + vec(-0.07, 0.0, 0.09), 40)
    return s


ZOE_OIL = dict(oil=1.0)
ZOE_STILLS = dict(
    zoe_shoulder=zoe_shoulder,
    zoe_smile=lambda size, ss: zoe_scene(dict(ZO['smiling'], head_yaw=-16, head_roll=4, gaze=(0.45, 0.1), **ZOE_OIL), 'work', size, ss),
    zoe_sky=lambda size, ss: zoe_scene(dict(ZO['sky'], head_yaw=8, **ZOE_OIL), 'work', size, ss),
    zoe_drop1=lambda size, ss: zoe_scene(dict(ZO['drop_blink'], splash=0.35, **ZOE_OIL), 'work', size, ss),
    zoe_drop2=lambda size, ss: zoe_scene(dict(ZO['cross_eyed'], **ZOE_OIL), 'work', size, ss),
    zoe_laugh=lambda size, ss: zoe_scene(dict(ZO['laugh'], **ZOE_OIL), 'work', size, ss),
    zoe_fond=lambda size, ss: zoe_scene(dict(ZO['fond_tired'], head_yaw=-14, gaze=(0.35, -0.3)), 'red', size, ss, light='bedside'),
    zoe_worried=lambda size, ss: zoe_scene(dict(ZO['worried'], head_yaw=-12, head_pitch=8, gaze=(0.3, -0.4)), 'red', size, ss, light='bedside'),
    zoe_red=lambda size, ss: zoe_whole(dict(ZO['smiling'], head_yaw=14, gaze=(-0.3, 0.0), hand_r=vec(0.1, -0.27, 0.16), hand_r_fw=vec(-0.8, -0.2, 0.3),
                                            hand_r_palm=vec(0, 0, -1), hand_r_curls=0.2), 'red', size, ss),
    zoe_work=lambda size, ss: zoe_whole(dict(ZO['smiling'], head_yaw=14, gaze=(-0.3, 0.0), oil=1.0, hand_l=vec(-0.19, -0.26, 0.06), hand_l_fw=vec(0.5, -0.6, 0.3),
                                             hand_l_palm=vec(0.8, 0, -0.5), hand_l_curls=0.75, hand_l_thumb=0.6), 'work', size, ss),
)


# ---------------------------------------------------------------- Raph and Tim, for the opening film's town
BN = M3.BUN_EXPR


def town_light(s):
    s.zenith = vec(*srgb(64, 92, 150)); s.horizon = vec(*srgb(214, 190, 170)); s.cloud_cover = 0.6
    s.sun_dir = unit(vec(-0.55, 0.36, 0.6)); s.sun_col = vec(3.0, 2.3, 1.6); s.exposure = 0.46


def raph_drive(size, ss, t=0.0, steer=10.0):
    """Raph at the wheel, driving past: a medium shot from ahead and to the side. The car is a stand-in (the OPENING lane's)."""
    s = base(size, ss)
    town_light(s)
    s.mat('road', srgb(120, 112, 104), 0.08, 10); s.mat('standin', srgb(206, 172, 60), 0.5, 50); s.mat('seat', srgb(96, 52, 40), 0.2, 20); s.mat('tyre', srgb(30, 30, 32), 0.2, 20)
    s.box('road', 'road', (0, -0.72, 0), (6, 0.1, 6), rnd=0)
    s.rbox('car', 'standin', (0, -0.36, 0.25), (0.3, 0.2, 0.75), R=0.16, rnd=0.06)
    s.box('car', 'seat', (0, -0.08, 0.0), (0.2, 0.3, 0.42), rnd=0.05, op=SUB)                 # (the cockpit)
    s.rbox('carseat', 'seat', (0, -0.1, -0.2), (0.17, 0.22, 0.05), R=0.08, rnd=0.03)
    for sx in (-1, 1):
        for z in (-0.3, 0.75):
            s.cyl('tyre', 'tyre', (sx * 0.3, -0.45, z), (sx * 0.42, -0.45, z), 0.17, rnd=0.04)
    flap = 16 * math.sin(t * 31.0)
    pose = dict(BN['driving'], ear_flap=flap, head_yaw=-8 + steer * 0.4, head_roll=-steer * 0.3, head_pitch=-10, gaze=(0.2, 0.0))
    arms = wheel_hands(steer)
    C = vec(0, -0.17, 0.3)
    with s.push(Rx(pose.get('lean', 0) * 0.5)):
        with s.push(T(*C) @ Rx(-62) @ Rz(steer)):
            s.torus('wheel', 'tyre', (0, 0, 0), 0.125, 0.014, rot=Rx(90))
            for a in (0, 120, 240):
                s.capsule('wheel', 'rail', (0, 0, 0), (0.12 * math.cos(math.radians(a)), 0.12 * math.sin(math.radians(a)), 0), 0.008)
        M3.raph_bust(s, pose, arms)
    s.look(vec(0.72, 0.06, 1.5), vec(0.0, 0.1, 0.1), 30)
    return s


def tim_doorstep(pose, size, ss, close=False):
    """Tim on the Tavern's doorstep with his tray (the wall and the door are stand-ins)."""
    s = base(size, ss)
    town_light(s)
    s.mat('wall', srgb(178, 166, 150), 0.08, 10); s.mat('tavdoor', srgb(96, 60, 36), 0.2, 20); s.mat('step', srgb(140, 132, 124), 0.08, 10)
    s.box('wall', 'wall', (0, 1.0, -0.6), (3, 2, 0.2), rnd=0)
    s.rbox('tavdoor', 'tavdoor', (0.1, 0.8, -0.42), (0.42, 0.8, 0.04), R=0.3, rnd=0.02)
    s.box('step', 'step', (0.1, -0.06, -0.1), (0.5, 0.06, 0.35), rnd=0.02)
    s.box('ground', 'step', (0, -0.2, 0), (4, 0.1, 4), rnd=0)
    out = M3.tim_body(s, pose)
    if close:
        s.look(out['head'] + vec(0.3, 0.02, 1.0), out['head'] + vec(-0.08, -0.08, 0), 32)
    else:
        s.look(vec(0.8, 0.8, 3.3), vec(-0.05, 0.84, 0), 34)
    return s


TIM_PUZZLED = dict(BN['puzzled'], head_yaw=24, gaze=(-0.5, 0.1), twist=10, tray_tip=-7,
                   hand_r=vec(0.12, 0.34, 0.1), hand_r_fw=vec(-0.4, 1, 0), hand_r_palm=vec(-0.8, 0, -0.5), hand_r_curls=(0.2, 0.7, 0.8, 0.8))
BUN_STILLS = dict(
    raph_drive=raph_drive,
    tim_doorstep=lambda size, ss: tim_doorstep(TIM_PUZZLED, size, ss),
    tim_puzzled=lambda size, ss: tim_doorstep(TIM_PUZZLED, size, ss, close=True),
    tim_blink=lambda size, ss: tim_doorstep(dict(TIM_PUZZLED, lids=1.0), size, ss, close=True),
)


# ---------------------------------------------------------------- FunFrock, the second design: a serious man in low light
def ff_dark(pose, size, ss, variant=None, light='soft', cam=None, t=0.0, body=False):
    """His head and shoulders in the dark, as the first game's film lights him: one large soft lamp from above, in front and to
    one side, black all round, the form in gradients; the far side dark, both eyes to be read."""
    s = base(size, ss)
    s.time = t
    s.set_night(cover=1.0, cloud_dark=(0.004, 0.005, 0.008), cloud_lit=(0.004, 0.005, 0.008), town_glow=(0, 0, 0), amb_add=(0.03, 0.03, 0.036))
    s.sun_dir = unit(vec(0.3, 0.8, 0.5)); s.sun_col = vec(0.02, 0.025, 0.04)
    s.zenith = vec(0.004, 0.005, 0.008); s.horizon = vec(0.004, 0.005, 0.008); s.exposure = 0.9
    hy = M3.FF_HEAD[1]
    s.lamp(vec(-1.5, hy + 1.1, 0.45), (4.6, 4.4, 4.2), radius=0.3, rng=1.9)
    s.lamp(vec(0.9, hy + 0.1, 0.9), (0.22, 0.25, 0.32), radius=0.3, rng=1.2, shadow=False)
    s.mat('void', (0.002, 0.002, 0.003), 0, 1)
    s.box('void', 'void', (0, 0, -1.6), (6, 6, 0.1), rnd=0); s.box('void', 'void', (0, -1.2, 0), (6, 0.1, 6), rnd=0)
    M3.funfrock(s, dict(pose))
    eye, at, fov = cam or (vec(0.1, hy - 0.06, 1.42), vec(0.0, hy + 0.012, 0.05), 30)
    s.look(eye, at, fov)
    return s


FF2 = M3.FF_EXPR
FF_VIEW = dict(head_yaw=-30, head_pitch=3, gaze=(-0.45, 0.0))
FF2_STILLS = dict(
    ff_34=lambda size, ss: ff_dark(dict(FF_VIEW), size, ss),
    ff_side=lambda size, ss: ff_dark(dict(head_yaw=-88, gaze=(0.0, 0.0)), size, ss),
    ff_front=lambda size, ss: ff_dark(dict(head_yaw=-4, gaze=(0.0, 0.0)), size, ss),
)
for _n in ('stare', 'satisfied', 'contempt', 'low_laugh', 'anger', 'dread'):
    FF2_STILLS['ff2_' + _n] = (lambda n: lambda size, ss: ff_dark(dict(FF_VIEW, **FF2[n]), size, ss))(_n)


def ff2_giant(size, ss, t=0.0):
    """The giant over the island, from a low camera, in his robe: a dark sky behind him, his face the lightest thing."""
    s = base(size, ss)
    s.set_night(cover=0.9, cloud_dark=(0.02, 0.022, 0.04), cloud_lit=(0.1, 0.07, 0.09), town_glow=(0, 0, 0), amb_add=(0.02, 0.025, 0.04))
    s.sun_dir = unit(vec(0.4, 0.25, -0.8)); s.sun_col = vec(0.5, 0.35, 0.4)
    s.zenith = vec(0.012, 0.016, 0.04); s.horizon = vec(0.07, 0.04, 0.05); s.exposure = 0.8
    s.lamp(vec(-0.9, 1.9, 1.1), (9.5, 9.0, 8.5), radius=0.2, rng=0.75)
    s.lamp(vec(1.4, 2.4, -1.4), (1.0, 0.7, 0.7), radius=0.06, rng=2.0)
    p = dict(FF2['contempt'], head_yaw=-14, head_pitch=16, gaze=(-0.1, -0.9), glare=0, lean=8, lids=0.6, lids_low=0.3,
             hand_r=vec(0.3, -0.25, 0.3), hand_r_fw=vec(-0.4, -0.3, 0.8), hand_r_palm=vec(-0.2, -0.9, 0.2), hand_r_curls=0.4)
    M3.funfrock_body(s, p)
    s.look(vec(-0.3, 0.2, 1.7), vec(0.0, 1.12, 0.0), 46)
    return s


FF2_STILLS['ff2_giant'] = ff2_giant


STILLS = dict(
    ff_flick0=ff_flickshot(0.0), ff_flick1=ff_flickshot(0.55), ff_flick2=ff_flickshot(1.0),
    ff_grin=lambda size, ss: ff_scene(FF['grin'], size, ss),
    ff_laugh=lambda size, ss: ff_scene(FF['laugh'], size, ss),
    ff_fade1=lambda size, ss: ff_scene(FF['fade1'], size, ss),
    ff_fade2=lambda size, ss: ff_scene(FF['fade2'], size, ss),
    ff_fade3=lambda size, ss: ff_scene(FF['fade3'], size, ss),
    ff_stand=ff_stand, ff_flick=ff_flick, ff_hang=ff_hang,
    tw_asleep=tw_asleep, tw_falling=tw_falling, tw_reach=tw_reach, tw_steer=tw_steer,
)
STILLS.update(ZOE_STILLS)
STILLS.update(BUN_STILLS)
STILLS.update(FF2_STILLS)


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
    p['head_pitch'] = _k(t, [(0.0, 10), (BREATH - 0.12, 11), (BREATH + 0.18, 16), (LAUGH + 0.26, -13), (LAUGH_END - 0.1, -10),
                             (LAUGH_END + 0.36, 5), (SEES + 0.5, 3), (SEES + 1.0, -5)]) - 3.0 * h
    p['head_yaw'] = _k(t, [(0.0, -8), (BREATH, -6), (LAUGH + 0.4, 6), (LAUGH_END, 3), (SEES + 0.3, -3), (SEES + 0.95, -14)])
    p['head_roll'] = _k(t, [(0.0, 5), (LAUGH + 0.1, 3), (LAUGH + 0.5, -4), (LAUGH_END + 0.2, -1), (SEES + 0.8, -6)]) + 2.0 * math.sin(t * 9.0) * lg
    p['shoulders'] = _k(t, [(BREATH - 0.05, 0.0), (BREATH + 0.22, 0.7), (LAUGH + 0.15, 0.35), (LAUGH_END, 0.3), (LAUGH_END + 0.4, 0.0),
                            (SEES + 0.6, 0.0), (SEES + 1.05, 0.8)]) + 1.0 * h * lg
    p['belly'] = h * lg
    p['sweat'] = _k(t, [(SEES + 0.45, 0.0), (SEES + 0.5, 0.15), (CLIP_SECONDS, 0.75)])
    p['tuft_droop'] = _k(t, [(SEES + 0.35, 0.0), (SEES + 1.0, 0.85)])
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
    p['mouth_open'] = lerp(lerp(grin_open, 0.075 + 0.06 * h, lg), 0.05, fade) if fade < 0.999 else 0.05
    p['mouth_open'] = lerp(p['mouth_open'], 0.022, math.sin(math.pi * min(1.0, fade * 1.6)) * 0.6 if fade < 0.625 else 0.0)
    p['jaw'] = lerp(lg * (0.62 + 0.38 * h), 0.45, fade)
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
    s.look(vec(0.2 - 0.03 * u, hy - 0.28 + 0.02 * u, 1.24 - 0.1 * u), vec(0.0, hy - 0.03 + 0.02 * _k(t, [(LAUGH, 0.0), (LAUGH + 0.4, 1.0), (LAUGH_END + 0.3, 0.2)]), 0.04), 31)
    return s


# ---------------------------------------------------------------- clip 2: falling into white -> a blink -> asleep on his pillow
FALL_SECONDS = 3.8
SHUT = 1.62         # his eyes squeeze shut on the fall
WHITE = (1.7, 2.05) # the picture goes to white ...
BEDCUT = 2.05       # ... and comes back on his pillow, his eyes still shut
CALM = 2.5          # the fright goes out of his face: the brow first, the mouth after


def fall_scene(i, size, ss):
    t = i / FPS
    if t < BEDCUT:
        f = 2.3                      # his arms' flail, beats a second: each arm on its own, never together
        la = vec(0.06 * math.sin(2 * math.pi * f * t), 0.09 * math.sin(2 * math.pi * f * t + 1.1), 0.07 * math.cos(2 * math.pi * f * t))
        ra = vec(0.07 * math.sin(2 * math.pi * f * 0.87 * t + 2.3), 0.1 * math.sin(2 * math.pi * f * 0.87 * t + 0.4), 0.06 * math.cos(2 * math.pi * f * 0.87 * t + 2.0))
        arms = dict(l=(FALL_ARMS['l'][0] + la, FALL_ARMS['l'][1] + la * 3, FALL_ARMS['l'][2], 0.1 + 0.15 * math.sin(7 * t) ** 2, 1.0),
                    r=(FALL_ARMS['r'][0] + ra, FALL_ARMS['r'][1] + ra * 3, FALL_ARMS['r'][2], 0.2 + 0.15 * math.cos(6 * t) ** 2, 1.0))
        shut = _k(t, [(SHUT - 0.12, 0.0), (SHUT + 0.1, 1.0)])
        p = dict(FALL)
        # the pony tail whips in the wind of the fall (faster than the arms, and not in step with them)
        p['tail_sway'] = -10 + 24 * math.sin(2 * math.pi * 3.7 * t) + 8 * math.sin(2 * math.pi * 6.1 * t + 1)
        p['tail_nod'] = -30 + 14 * math.sin(2 * math.pi * 3.1 * t + 0.7)
        p['head_roll'] = 7 + 5 * math.sin(2 * math.pi * 1.3 * t)
        p['head_yaw'] = -5 + 6 * math.sin(2 * math.pi * 0.9 * t + 1)
        p['head_pitch'] = _k(t, [(0.0, -34), (SHUT - 0.1, -30), (SHUT + 0.25, -14)])           # his head ducks as the eyes shut
        p['gaze'] = (0.2 * math.sin(5 * t), 0.25)
        p['lids'] = max(shut, min(1.0, M2.blink(t, 0.55, 0.16) * 1.05))
        p['eye_big'] = lerp(1.22, 1.0, shut)
        p['mouth_open'] = lerp(1.0, 0.25, _k(t, [(SHUT + 0.05, 0.0), (SHUT + 0.3, 1.0)]))    # (the mouth after the eyes)
        p['smile'] = lerp(-0.5, -0.9, shut)
        s = tw_fall(size, ss, p, arms, away=ease(t / BEDCUT) * 0.4, spin=14 * math.sin(2 * math.pi * 0.45 * t))
        s.white = _k(t, [(WHITE[0], 0.0), (WHITE[1], 1.0)])
        return s
    u = t - BEDCUT
    calm_b = _k(t, [(CALM - 0.25, 0.0), (CALM + 0.35, 1.0)])                                   # the lids' slant, the head
    calm_m = _k(t, [(CALM + 0.1, 0.0), (CALM + 0.85, 1.0)])                                    # the mouth
    calm_c = _k(t, [(CALM + 0.35, 0.0), (CALM + 1.1, 1.0)])                                    # the cheeks, last
    p = dict(ASLEEP)
    p['smile'] = lerp(-0.55, 0.95, calm_m)
    p['mouth_open'] = lerp(0.12, 0.0, _k(t, [(BEDCUT + 0.1, 0.0), (CALM + 0.2, 1.0)]))
    p['cheeks'] = 0.9 * calm_c
    p['shut_curve'] = lerp(-0.25, -0.6, calm_b)
    # he comes down on the pillow: the head bounces once and rolls over to the candle's side, then a long breath out
    p['head_pitch'] = 4 + 9 * math.exp(-u * 4.5) * math.cos(u * 11) + 1.2 * math.sin(2 * math.pi * (t - CALM) / 3.2) * calm_b
    p['head_yaw'] = lerp(2, 14, _k(t, [(BEDCUT + 0.15, 0.0), (CALM + 0.6, 1.0)]))
    p['head_roll'] = lerp(4, -5, _k(t, [(BEDCUT + 0.3, 0.0), (CALM + 0.9, 1.0)]))
    s = tw_bed(size, ss, p, t=t, push=ease(u / (FALL_SECONDS - BEDCUT)))
    s.white = _k(t, [(BEDCUT, 1.0), (BEDCUT + 0.5, 0.0)])
    return s


# ---------------------------------------------------------------- clip 3: steering in his sleep
STEER_SECONDS = 2.8
GEAR = (1.2, 1.45, 1.75, 2.0)     # the right hand leaves the wheel, is on the stick, pulls it, is back


def steer_scene(i, size, ss):
    t = i / FPS
    ang = _k(t, [(0.0, 4), (0.45, 24), (1.0, -18), (1.5, -12), (2.1, 10), (2.8, 5)])
    gear = _k(t, [(GEAR[0], 0.0), (GEAR[1], 1.0), (GEAR[2], 1.0), (GEAR[3], 0.0)])
    arms = wheel_hands(ang, gear)
    pull = _k(t, [(GEAR[1], 0.0), (GEAR[1] + 0.12, 1.0), (GEAR[2], 1.0)]) * gear                # the stick pulled back toward him
    r = arms['r']
    arms['r'] = (r[0] + vec(0, 0.07 * pull, 0), r[1], r[2], r[3], r[4], r[5])
    p = dict(ASLEEP)
    # his head leans into each bend a little after the wheel; the smile widens once the gear is in
    lagged = _k(t - 0.18, [(0.0, 4), (0.45, 24), (1.0, -18), (1.5, -12), (2.1, 10), (2.8, 5)])
    p['head_roll'] = -5 - 0.3 * lagged
    p['head_yaw'] = 12 + 0.12 * lagged
    grow = _k(t, [(GEAR[2] + 0.05, 0.0), (GEAR[3] + 0.35, 1.0)])
    p['smile'] = lerp(0.6, 1.0, grow); p['cheeks'] = lerp(0.5, 1.0, _k(t, [(GEAR[2] + 0.2, 0.0), (GEAR[3] + 0.5, 1.0)]))
    p['mouth_open'] = 0.1 * math.sin(math.pi * min(1.0, max(0.0, (t - 0.3) / 0.5)))              # (a mumble at the first bend)
    return tw_bed(size, ss, p, arms=arms, cam='steer', t=t, push=ease(t / STEER_SECONDS))


STARE_SECONDS = 5.0


def stare_scene(i, size, ss):
    """He stares; his eyes go down to something small, the head follows slowly; one corner of his mouth lifts; a hold."""
    t = i / FPS
    gx = _k(t, [(1.3, -0.45), (1.6, -0.12)]); gy = _k(t, [(1.3, 0.0), (1.62, -0.85)])          # the eyes first
    hd = ease(min(1.0, max(0.0, (t - 1.65) / 1.5)))                                               # the head after them, with weight
    gy = gy + 0.35 * hd                                                                           # (the eyes ease back as the head arrives)
    blink = _k(t, [(0.5, 0.0), (0.68, 1.0), (0.8, 1.0), (1.02, 0.0)])                            # one slow blink in the stare
    sat = ease(min(1.0, max(0.0, (t - 3.35) / 0.7)))
    p = dict(head_yaw=lerp(-30, -15, hd), head_pitch=lerp(3, 15, hd), head_roll=lerp(0, -3, hd), gaze=(gx, gy),
             lids=lerp(lerp(0.3, 0.44, hd), 1.0, blink), sneer=sat, smile=0.15 * sat, shoulders=0.03 * math.sin(t * 1.9))
    return ff_dark(p, size, ss, t=t)


CLIPS = dict(stare=(int(round(STARE_SECONDS * FPS)), stare_scene), funfrock=(CLIP_FRAMES, clip_scene), fall=(int(round(FALL_SECONDS * FPS)), fall_scene), steer=(int(round(STEER_SECONDS * FPS)), steer_scene))


# ---------------------------------------------------------------- rendering
def render(s, out_png, tag='f'):
    from PIL import Image
    os.makedirs(WORK, exist_ok=True)
    scn = os.path.join(WORK, '%s_%d.scn' % (tag, os.getpid())); ppm = scn[:-4] + '.ppm'
    s.write(scn)
    env = dict(os.environ, OMP_NUM_THREADS=THREADS)
    flags = 0x00004000 if os.name == 'nt' else 0      # (below normal priority: the PC is in use)
    subprocess.run([RENDER, scn, ppm], check=True, env=env, creationflags=flags)
    im = Image.open(ppm).convert('RGB')
    w = getattr(s, 'white', 0.0)
    if w > 0:                # (a scene dissolving to or from white)
        im = Image.blend(im, Image.new('RGB', im.size, (255, 255, 255)), min(1.0, w))
    im.save(out_png)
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
        n, fn = CLIPS[argv[1]]
        os.makedirs(argv[2], exist_ok=True)
        a, b = (int(v) for v in opt('--only', '0-%d' % (n - 1)).split('-'))
        for i in range(a, min(b, n - 1) + 1):
            t0 = time.time()
            render(fn(i, size, ss), os.path.join(argv[2], 'f%04d.png' % i), '%s%d' % (argv[1], i))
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
