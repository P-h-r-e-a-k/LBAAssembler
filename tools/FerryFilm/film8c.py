"""The lift's two films once more, for the rides Twinsen takes in his car: LIFTDC, down from the Elevator Platform through the sea
of gas, and LIFTUC, up again. film8.py's films (LIFTD, LIFTU: on foot) stay as they are; these are the same place, gas, fish,
light, story, shots and lengths, and what changes is him and the car.

He drives in at one end of the cab and out at the other, so the cab is a drive-through: a low gate at each end, the car's nose to
the gate he leaves by. He sits at the wheel the whole ride, the engine off, in his green racing overalls, no helmet. Down: he
drums on the wheel and looks about; the light goes; he puts the headlamps on, two soft beams in the murk; the lantern comes
along the beams, then what carries it, and he slides down in his seat until only his eyes and his pony tail show; he peeps over
the windscreen with his fingers on its frame; then sits up again as if nothing had happened. Up: the small fish comes to look into
a headlamp; out of the gas, the sun on the bonnet and on his face (a close view, cut into the last shot).

    film8c.py still D|U <frame> <out.png> [--size 1920x1080] [--ss 3]
    film8c.py frames D|U <folder> [--only a-b] [--step n] [--size 640x360] [--ss 1] [--jobs 1] [--redo]
    film8c.py pose <out.png> front|side|top|back [--sink 0..1] [--size 1920x1080]     him in the car in the cab, to check his seat

LIFTFILM_BUGGY names the game's buggy (BODY.HQR 14 as Export writes it: the ferry films' buggy.tri). The renderer is the
current render.c built as <work>/render2.exe (LIFTFILM_RENDER2), run with FERRYFILM_SMOOTH_SUN=1. The sound is sound8.py's with
`car`; film8dc.py / film8uc.py and sound8dc.py / sound8uc.py are the two for make_film.py.
"""
import math
import os
import sys
from concurrent.futures import ThreadPoolExecutor

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, 'render'))
from scenelib import *     # noqa: E402
import models as M         # noqa: E402
import models2 as M2       # noqa: E402
import models3 as M3       # noqa: E402
import models4 as M4       # noqa: E402
import models8 as M8       # noqa: E402
import sets8 as S8         # noqa: E402
import film2 as F2         # noqa: E402
import film8 as F8         # noqa: E402
from film8 import FPS, SHOTS, total, shot_of, mark, shot_at, cab_y, lamp_on, TOP, GAS, GAS_LOW, LAND, LAVA   # noqa: E402
from film8 import JOLT_D, LAMP_ON, LAND_AT, SEES, RECOIL, GLOW, PALE, BURST, ASSETS, WORK   # noqa: E402

BUGGY = os.environ.get('LIFTFILM_BUGGY', 'E:/dump/TEMP/ferryfilm/assets/buggy.tri')
RENDER2 = os.environ.get('LIFTFILM_RENDER2', os.path.join(WORK, 'render2.exe'))
os.environ.setdefault('FERRYFILM_SMOOTH_SUN', '1')

CAR_Z = 0.12                      # the car's place in the cab: its middle this far toward the gate it leaves by
HEAD_ON = 2.22                    # ('sink': the headlamps' switch)
SUN_CUT = 17                      # ('sun': from this frame of the shot on, close on the bonnet and his face; None: the wide view to the end)
SEAT = vec(*M8.CAR_SEAT)
HUB = vec(*M8.CAR_HUB)
SINK = vec(0.0, -0.15, 0.19)      # sliding down in his seat: where his hips go
SCREEN_TOP = vec(0.0, 0.672, 0.166)

NOTES = {
    'top': 'From outside, south-east of the tower: the car in the cab, his head over the cockpit; the drum turns, the cab drops away.',
    'sink': 'In the cab, three-quarters over the car\'s nose. He drums on the wheel, looks about; the gas comes up behind him and closes over; he looks up; the headlamps: click.',
    'murk': 'From behind, over the tail and his shoulder: a light far down the beams, then the jaw, the eye. He slides down in his seat; his tail stands up.',
    'face': 'Over the nose: his eyes and his fingers over the windscreen. The cold light leaves; the red glow; he sits up as if nothing had happened.',
    'arrive': 'Wide, from the rock: the cab and the car, headlamps on, down the red tower into the housing. The engine starts.',
    'leave': 'Wide, from the rock: the cab and the car rise out of the housing toward the gas.',
    'rise': 'In the cab, three-quarters over the nose. The small one comes over the gate and looks into a headlamp; he leans to see it; the gas pales.',
    'sun': 'From outside, low: the cab bursts out of the gas. Then close: the girders\' shadows run along the bonnet, the sun on his face.',
}


def lamps_on(film, t):
    """The car's headlamps: 0 off .. 1 alight."""
    if film == 'U':
        return 1.0
    v = t - mark('D', 'sink', HEAD_ON)
    return 0.0 if v < 0 else (0.3 if v < 0.07 else 1.0)


def sun_close(film, name, k):
    return film == 'U' and name == 'sun' and SUN_CUT is not None and k >= SUN_CUT


# ---------------------------------------------------------------- the small fish, riding up
LAMP_L = vec(-0.205, 0.372, 0.56)           # the car's left headlamp (models4.HEADLAMPS, metres)


def fry_up(t):
    """The small one in 'rise': over the gate from outside, down to the headlamp at his right hand, where it hangs looking in;
    then a look at him, and off as the gas pales."""
    u = t - mark('U', 'rise')
    lz = CAR_Z + LAMP_L[2]

    def at(uu):
        p = F8.spline(uu, [(-0.3, (2.6, 1.5, 4.6)), (0.25, (1.0, 1.12, 2.5)), (0.6, (0.0, 0.8, 1.55)), (0.9, (-0.2, 0.44, lz + 0.26)), (1.3, (-0.215, 0.41, lz + 0.2)),
                           (1.55, (-0.4, 0.62, lz + 0.42)), (1.85, (-1.0, 1.1, 2.2)), (2.4, (-4.0, -4.0, 5.0))])
        return vec(p[0], cab_y('U', mark('U', 'rise') + min(uu, 2.26)) + p[1] + 0.012 * math.sin(uu * 9), p[2])
    p0, p1 = at(u), at(u + 0.03)
    vel = (p1 - p0) / 0.03
    hd = math.degrees(math.atan2(-vel[2], vel[0]))
    pitch = max(-50.0, min(50.0, math.degrees(math.atan2(vel[1] - (cab_y('U', t + 0.03) - cab_y('U', t)) / 0.03, math.hypot(vel[0], vel[2]) + 1.0))))
    hang = keys(u, [(0.75, 0.0), (0.92, 1.0), (1.3, 1.0), (1.45, 0.0)])
    hd = lerp(hd, 90.0 + 10.0 * math.sin(u * 11.0), hang); pitch = lerp(pitch, -8.0, hang)
    return T(*p0) @ Ry(hd) @ Rz(pitch)


def fish_state(film, t):
    if film == 'D':
        return F8.fish_state(film, t)
    name, k, n = shot_at(film, t)
    if name == 'rise':
        return [(fry_up(t), t * 3.1, F8.FRY, 0.1, 1.0, 'fry')]
    return []


# ---------------------------------------------------------------- Twinsen at the wheel
def hs(pos, fw, palm, curl, spread):
    return F2.hs(vec(*pos), vec(*fw), vec(*palm), curl, spread)


# (his hands' places in the car's frame; frame() takes them to his seat's)
WHEEL_L = hs(HUB + vec(-0.060, 0.047, -0.034), (0.3, 0.25, 1), (0.45, -0.85, 0.25), 0.82, 0.1)
WHEEL_R = hs(HUB + vec(0.060, 0.047, -0.034), (-0.3, 0.25, 1), (-0.45, -0.85, 0.25), 0.82, 0.1)
TOP_L = hs(SCREEN_TOP + vec(-0.125, -0.012, -0.03), (0.04, 1, 0.3), (0, -0.2, 1), 0.66, 0.2)
TOP_R = hs(SCREEN_TOP + vec(0.125, -0.012, -0.03), (-0.04, 1, 0.3), (0, -0.2, 1), 0.66, 0.2)
DRUM_L = hs(SCREEN_TOP + vec(-0.15, 0.014, -0.015), (0.12, 0.05, 1), (0.1, -1, 0.2), 0.38, 0.35)      # his hand lying on the screen's frame, its fingers over it
SWITCH = hs((0.115, 0.455, 0.175), (0.0, -0.1, 1), (0, -1, 0.1), 0.25, 0.1)
BASE = dict(smile=0.3, lids=0.1, tail_sway=4.0, tail_lift=0.0, brow_up=0.0, brow_in=0.0, brow_asym=0.0, fear=0.0, mouth_open=0.0, hunch=0.0, lean=-9.0, eye_big=1.0,
            pupil=1.0, lid_tilt=0.0, lids_low=0.0, twist=0.0, cheeks=0.0, shut_curve=-0.3)


def pose_d(t):
    """Twinsen through the ride down, at the wheel."""
    m = lambda name, u=0.0: mark('D', name, u)
    p = dict(BASE)
    jolt = keys(t, [(m('top', JOLT_D), 0.0), (m('top', JOLT_D + 0.1), 1.0), (m('top', JOLT_D + 0.55), 0.0)])
    down = keys(t, [(m('top', 0.9), 0.0), (m('top', 1.6), 1.0), (m('sink', 0.0), 1.0), (m('sink', 0.3), 0.0)])       # over the side, at the gas
    # drumming on the wheel, looking about: to the lens's side, to the other, up after the light
    tap = keys(t, [(m('sink', 0.0), 1.0), (m('sink', 0.85), 1.0), (m('sink', 1.05), 0.0)])
    about = keys(t, [(m('sink', 0.15), 0.0), (m('sink', 0.4), -1.0), (m('sink', 0.62), -1.0), (m('sink', 0.9), 1.0), (m('sink', 1.05), 1.0), (m('sink', 1.3), 0.0)])
    up = keys(t, [(m('sink', 1.0), 0.0), (m('sink', 1.4), 1.0), (m('sink', 1.85), 1.0), (m('sink', 2.12), 0.0)])
    switch = keys(t, [(m('sink', HEAD_ON - 0.26), 0.0), (m('sink', HEAD_ON - 0.03), 1.0), (m('sink', HEAD_ON + 0.08), 1.0), (m('sink', HEAD_ON + 0.36), 0.0)])
    uneasy = keys(t, [(m('sink', 0.95), 0.0), (m('sink', 1.8), 0.7), (m('murk', 0.0), 0.7), (m('murk', 0.4), 0.5), (m('murk', SEES), 0.6)])
    peer = keys(t, [(m('murk', 0.05), 0.0), (m('murk', 0.45), 1.0), (m('murk', SEES), 1.0), (m('murk', RECOIL - 0.1), 0.3), (m('murk', RECOIL + 0.1), 0.0)])
    sees = keys(t, [(m('murk', SEES), 0.0), (m('murk', SEES + 0.14), 1.0)])
    # down in his seat; up again
    sink = keys(t, [(m('murk', RECOIL - 0.06), 0.0), (m('murk', RECOIL + 0.34), 1.0), (m('face', 0.95), 1.0), (m('face', 1.38), 0.0)])
    peep = keys(t, [(m('murk', 2.5), 0.0), (m('murk', 2.95), 1.0), (m('face', 0.9), 1.0), (m('face', 1.2), 0.0)])               # his fingers on the screen's frame
    fright = keys(t, [(m('murk', SEES), 0.0), (m('murk', SEES + 0.15), 0.55), (m('murk', RECOIL), 0.7), (m('murk', RECOIL + 0.2), 1.0), (m('murk', 2.9), 0.8),
                      (m('face', 0.0), 0.7), (m('face', 0.6), 0.45), (m('face', GLOW + 0.2), 0.25), (m('face', 1.3), 0.0)])
    track = keys(t, [(m('murk', 0.05), 0.0), (m('murk', 0.45), -18.0), (m('murk', SEES), -18.0), (m('murk', 1.7), -8.0), (m('murk', 2.5), 22.0), (m('murk', 3.3), 32.0),
                     (m('face', 0.25), 30.0), (m('face', 0.7), 8.0), (m('face', 1.0), 0.0)])
    glow = keys(t, [(m('face', GLOW), 0.0), (m('face', GLOW + 0.3), 1.0), (m('face', 1.05), 1.0), (m('face', 1.3), 0.0)])
    gulp = keys(t, [(m('face', 0.42), 0.0), (m('face', 0.56), 1.0), (m('face', 0.74), 0.0)])
    # as if nothing had happened: his chin up, his brows up, a look to the side and away
    airs = keys(t, [(m('face', 1.2), 0.0), (m('face', 1.45), 1.0), (m('arrive', 0.6), 1.0), (m('arrive', 1.0), 0.3)])
    calm = 1 - keys(t, [(m('sink', 0.95), 0.0), (m('sink', 1.4), 1.0), (m('face', 1.2), 1.0), (m('face', 1.45), 0.2)])
    p.update(head_yaw=track - 26 * down + 24 * about + 12 * switch - 14 * airs,
             head_pitch=2 + 10 * down - 30 * up + 8 * switch + 7 * peer + 24 * sink * (1 - 0.5 * peep) + 9 * glow * sink + 5 * gulp - 7 * airs,
             head_roll=-5 * peer + 4 * about + 3 * sink - 3 * airs,
             gaze=(-0.35 * about + 0.3 * airs, -0.35 * down + 0.45 * up - 0.3 * switch + 0.3 * sink * (1 - glow) - 0.55 * glow + 0.25 * airs),
             lean=-9 + 3 * down + 15 * peer - 27 * sink + 4 * peep * sink + 3 * switch - 2 * up - 2 * airs, twist=0.3 * track - 10 * down + 6 * about,
             smile=0.3 - 0.3 * up - 0.3 * uneasy - 0.2 * peer - 0.5 * fright + 0.1 * airs, fear=0.85 * fright,
             brow_up=0.3 * down + 0.3 * abs(about) + 0.8 * up + 0.6 * peer * (1 - sees) + 1.0 * fright + 0.7 * airs, brow_in=0.5 * uneasy + 0.5 * fright,
             brow_asym=0.5 * peer * (1 - sees) + 0.3 * airs,
             lids=0.1 + 0.14 * calm + 0.16 * peer * (1 - sees) - 0.06 * up + 0.12 * gulp + 0.22 * airs + F2.blinks(t, m('top', 1.2), m('sink', 2.5), m('face', 1.5)),
             lids_low=0.25 * peer * (1 - sees) + 0.2 * gulp, mouth_open=0.45 * fright * (1 - gulp) * (1 - glow) * (1 - 0.6 * peep) + 0.12 * up,
             hunch=0.5 * jolt + 0.9 * fright + 0.25 * uneasy + 0.5 * sink,
             tail_lift=keys(t, [(m('murk', RECOIL - 0.05), 0.0), (m('murk', RECOIL + 0.12), 1.0), (m('face', 0.9), 0.95), (m('face', 1.3), 0.0)]))
    # his hands: on the wheel, the right one's fingers drumming; the right to the dash for the lamps; clamped as he slides down;
    # then both over the top of the windscreen's frame; back to the wheel
    rest = keys(t, [(m('top', 0.0), 0.0), (m('top', 1.9), 0.0), (m('sink', 0.0), 1.0), (m('sink', 0.9), 1.0), (m('sink', 1.2), 0.0)])     # (one hand lying on the screen's frame)
    beat = max(0.0, math.sin((t - m('sink', 0.0)) * 2 * math.pi * 3.4)) ** 2 * tap
    dl = DRUM_L.copy(); dl[9] = DRUM_L[9] - 0.3 * beat; dl[1] += 0.006 * beat
    wr = WHEEL_R.copy()
    wl = lerp(WHEEL_L.copy(), dl, ease(rest))
    tremble = 0.004 * math.sin(t * 47) * fright
    wl[0] += tremble; wr[0] -= tremble
    right = lerp(wr, SWITCH, ease(switch))
    right = lerp(right, TOP_R, ease(peep)); left = lerp(wl, TOP_L, ease(peep))
    # (on their way up to the frame the hands swing back clear of the wheel and the screen's glass)
    arc = math.sin(math.pi * peep) if 0 < peep < 1 else 0.0
    left = left + np.concatenate([vec(0, 0.03, -0.07) * arc, np.zeros(8)]); right = right + np.concatenate([vec(0, 0.03, -0.07) * arc, np.zeros(8)])
    p['_hl'] = left; p['_hr'] = right
    p['_sink'] = sink
    p['_tail_side'] = keys(t, [(m('murk', 3.4), 0.0), (m('face', 0.0), 1.0), (m('arrive', 0.0), 1.0), (m('arrive', 0.6), 0.0)])
    return p


def pose_u(t):
    """Twinsen through the ride up, at the wheel."""
    m = lambda name, u=0.0: mark('U', name, u)
    p = dict(BASE); p.update(smile=0.2, shut_curve=0.5)
    jolt = keys(t, [(0.0, 0.0), (0.1, 1.0), (0.55, 0.0)])
    up0 = keys(t, [(0.3, 0.0), (0.9, 1.0), (m('rise', 0.0), 1.0), (m('rise', 0.3), 0.0)])
    wary = keys(t, [(m('leave', 0.9), 0.0), (m('rise', 0.0), 0.6), (m('rise', 0.5), 0.6), (m('rise', 0.9), 0.0)])
    # the small one: his eyes go up to it as it comes over the gate, down with it to the lamp; he leans to see over the screen
    sees = keys(t, [(m('rise', 0.15), 0.0), (m('rise', 0.4), 1.0), (m('rise', 1.5), 1.0), (m('rise', 1.85), 0.0)])
    low = keys(t, [(m('rise', 0.35), 0.0), (m('rise', 0.9), 1.0), (m('rise', 1.4), 1.0), (m('rise', 1.6), 0.0)])
    amused = keys(t, [(m('rise', 0.8), 0.0), (m('rise', 1.1), 1.0), (m('rise', 1.6), 0.7), (m('rise', 2.0), 0.5)])
    away = keys(t, [(m('rise', 1.45), 0.0), (m('rise', 1.7), 1.0), (m('rise', 1.95), 0.0)])               # (after it as it goes)
    up = keys(t, [(m('rise', PALE + 0.75), 0.0), (m('rise', PALE + 1.15), 1.0), (m('sun', 3.0), 1.0)])
    bright = keys(t, [(m('rise', PALE + 0.4), 0.0), (m('rise', 2.2), 0.7), (m('sun', BURST), 0.8), (m('sun', BURST + 0.2), 1.0)])
    breath = keys(t, [(m('sun', BURST + 0.25), 0.0), (m('sun', BURST + 0.75), 1.0), (m('sun', 1.6), 1.0), (m('sun', 2.2), 0.3)])
    shut = keys(t, [(m('sun', BURST + 0.1), 0.0), (m('sun', BURST + 0.35), 1.0), (m('sun', 1.75), 1.0), (m('sun', 2.0), 0.0)])
    p.update(head_yaw=-16 * sees * (1 - 0.6 * low) - 22 * away - 10 * up, head_pitch=2 - 20 * up0 - 14 * sees * (1 - low) + 9 * low - 6 * away - 24 * up - 4 * breath,
             head_roll=5 * low - 3 * up,
             gaze=(0.45 * sees + 0.3 * away, 0.35 * up0 + 0.3 * sees * (1 - low) - 0.3 * low + 0.3 * up * (1 - shut)),
             lean=-9 - 2 * up0 + 17 * low - 4 * up - 2 * breath, twist=-8 * low - 5 * away,
             smile=0.2 - 0.25 * wary + 0.3 * amused + 0.5 * bright, brow_up=0.3 * up0 + 0.8 * sees + 0.5 * bright, brow_in=0.5 * wary - 0.2 * bright,
             brow_asym=0.5 * low, lids=0.2 + 0.1 * bright * (1 - shut) + 0.8 * shut + F2.blinks(t, m('leave', 0.7), m('rise', 0.25), m('rise', 1.75)),
             lids_low=0.3 * bright + 0.1 * amused, cheeks=0.8 * bright + 0.1 * amused, mouth_open=0.1 * breath + 0.12 * low * amused,
             hunch=0.5 * jolt + 0.2 * wary + 0.6 * breath - 0.3 * bright, tail_sway=4.0 + 6 * bright)
    p['_hl'] = WHEEL_L.copy(); p['_hr'] = WHEEL_R.copy()
    p['_sink'] = 0.0
    return p


def twinsen_alive(film, t):
    fn = pose_d if film == 'D' else pose_u
    H = F2.Hist(fn, t)
    p = F2.alive(H, t, 1.7, lead=0.0, breath=0.06)
    p['tail_lift'] = min(1.15, H.f('tail_lift', 2.4, 0.3))
    soft = 1 - min(1.0, max(0.0, p['tail_lift']))
    p['tail_sway'] = H.f('tail_sway', 1.6, 0.3) + soft * max(-24.0, min(24.0, 1.5 * H.lag('head_roll', 1.6, 0.3)))
    p['tail_turn'] = 55.0 + soft * max(-24.0, min(24.0, 0.9 * H.lag('head_yaw', 1.6, 0.3)))
    p['tail_nod'] = soft * (max(-22.0, min(22.0, 1.4 * H.lag('head_pitch', 1.8, 0.3))) + 2.5 * math.sin(t * 2.6))
    back = max(0.0, -p['head_pitch'])
    p['tail_nod'] += min(34.0, 1.05 * back)
    side = max(min(1.0, back / 18.0), p.pop('_tail_side', 0.0))
    p['tail_turn'] = lerp(p['tail_turn'], F8.TAIL_SIDE, ease(side))
    if film == 'D':
        v = min(1.0, abs(cab_y(film, t + 0.05) - cab_y(film, t - 0.05)) / 0.1 / 4.5) if t > 0.06 else 0.0
        p['tail_lift'] = min(1.15, p['tail_lift'] + 0.16 * v)
        p['tail_sway'] += v * (3.0 * math.sin(t * 13.0) + 2.0 * math.sin(t * 21.0 + 1.0))
        p['tail_nod'] += v * 2.5 * math.sin(t * 17.0 + 0.5)
        # (standing on end with his fright, it shivers)
        p['tail_sway'] += 5.0 * max(0.0, p['tail_lift'] - 0.5) * math.sin(t * 39.0)
    return p


def seated(s, y, tp):
    """Him in the car (the car's frame at (0, y, CAR_Z)): his pose's hands taken from the car's frame to his seat's. Returns
    models8.twinsen_sit's places."""
    tp = dict(tp)
    sink = tp.pop('_sink', 0.0)
    seat = SEAT + SINK * ease(sink)
    for key, st in (('hand_l', tp.pop('_hl')), ('hand_r', tp.pop('_hr'))):
        st = np.array(st, float); st[0:3] = st[0:3] - seat
        F2.set_hand(tp, key, st)
    for side, key in ((-1, 'ankle_l'), (1, 'ankle_r')):          # (his feet stay on the pedals)
        tp[key] = vec(side * 0.09, 0.23, 0.31) - seat
    tp['knees_out'] = 0.12 + 0.3 * ease(sink)
    with s.push(T(seat[0], y + seat[1], CAR_Z + seat[2])):
        return M8.twinsen_sit(s, tp)


# ---------------------------------------------------------------- a frame's scene
def frame(film, i, size=(640, 360), ss=1, pose=None, cam=None):
    name, k, n = shot_of(film, i)
    t = i / FPS
    u = k / FPS
    L = n / FPS
    s = Scene(size[0], size[1], ss)
    M.materials(s); M2.materials(s); M3.materials(s); M4.materials(s); M8.materials(s); S8.materials(s)
    s.time = t
    files = S8.build(ASSETS)
    car_tri = M8.car_files(ASSETS, BUGGY)
    y = cab_y(film, t)
    fishes = fish_state(film, t)
    lo = F8.light(s, film, t, y, fishes)
    S8.place(s, files, top=y > GAS - 14, foot=y < GAS_LOW + 6)
    if y > GAS - 14:
        S8.drum(s, files, y)
    lamp_at = S8.cab(s, files, y, lamp=lo, drive=True)
    big_pic = size[1] >= 700
    flick = 1.0 + 0.03 * math.sin(t * 31.0) + 0.02 * math.sin(t * 53.0 + 1.0)
    if lo > 0:
        s.lamp(lamp_at + vec(0, -0.1, 0), vec(3.4, 2.5, 1.45) * 0.9 * flick, radius=0.05, rng=1.25, shadow=2 if big_pic else True, clear=0.12)
    # Twinsen and the car
    tp = pose if pose is not None else twinsen_alive(film, t)
    hl = lamps_on(film, t)
    heads, fwd = M8.car(s, car_tri, T(0, y + 0.002, CAR_Z), lamps=hl)
    out = seated(s, y + 0.002, tp)
    head = out.get('head', vec(0, y + 0.9, CAR_Z - 0.16))
    if hl > 0:
        # the headlamps' light on what stands before the nose: the gate, the floor; and far down the beams, on what crosses them
        mid = 0.5 * (heads[0] + heads[1])
        s.lamp(mid + fwd * 1.05 + vec(0, 0.1, 0), vec(3.2, 2.9, 2.0) * 0.3 * hl, radius=0.15, rng=0.9, shadow=False)
        if film == 'D' and name in ('murk', 'face'):
            s.lamp(mid + fwd * 6.0 + vec(0, 0.6, 0), vec(3.2, 2.9, 2.0) * 3.0 * hl, radius=0.5, rng=4.0, shadow=False)
    lures = []
    for m_, ft, fsize, jaw, lure, fname in fishes:
        at = M8.fish(s, m_, ft, fsize, look=head, jaw=jaw, name=fname, lure=lure)
        big = fsize > 0.5
        s.lamp(at, vec(0.55, 1.35, 1.1) * (5.0 if big else 0.8), radius=0.3 * fsize + 0.02, rng=(5.0 if big else 0.7), shadow=False, clear=0.4 * fsize + 0.02)
        lures.append((at, 1.0 if big else 0.08))
    # the cameras
    C = lambda x, yy, z: vec(x, y + yy, z)            # (a place in the cab)
    if film == 'D':
        if name == 'top':
            e = keys(u, [(0.0, vec(6.3, TOP + 2.0, 9.6)), (L, vec(6.0, TOP + 1.2, 9.3))])
            tg = keys(u, [(0.0, vec(0.1, TOP + 1.9, 0.4)), (JOLT_D + 0.3, vec(0.1, TOP + 1.8, 0.4)), (L, vec(0.1, TOP - 0.5, 0.4))])
            s.look(e, tg, 36)
        elif name == 'sink':
            e = C(*keys(u, [(0.0, vec(-1.0, 0.96, 1.62)), (L, vec(-0.88, 0.94, 1.52))]))
            s.look(e, C(0.06, 0.74, 0.06), 46)
            # (a little of the lamp's light back off the floor, from by the lens: his face is never two holes once the day has gone)
            s.lamp(e + vec(-0.2, 0.2, 0.1), vec(1.0, 0.82, 0.62) * 0.45 * keys(u, [(1.1, 0.0), (1.9, 1.0)]), radius=0.2, rng=1.7, shadow=False)
        elif name == 'murk':
            ex = keys(u, [(0.0, vec(-0.50, 1.04, -1.30)), (L, vec(-0.42, 1.0, -1.18))])
            pan = keys(u, [(0.0, 0.13), (SEES, 0.11), (2.6, 0.22), (L, 0.28)])
            s.look(C(*ex), C(*(ex + vec(4 * pan, -0.16, 4.0))), 52)
            # (the lamp's light back off the cab's mesh, from by the lens: his back and his tail are not a black shape)
            s.lamp(C(*ex) + vec(0.5, 0.35, 0.1), vec(1.0, 0.82, 0.62) * 0.5, radius=0.2, rng=1.5, shadow=False)
        elif name == 'face':
            e = C(*keys(u, [(0.0, vec(-0.22, 0.86, 1.56)), (L, vec(-0.16, 0.9, 1.48))]))
            s.look(e, vec(head[0] * 0.6, head[1] - 0.07, head[2]), keys(u, [(0.9, 30.0), (1.45, 36.0)]))
            # the great fish's light, going off to the east and up; and the lamp's light back off the floor
            s.lamp(C(2.2 + 9.0 * u, 1.5 + 2.0 * u, 4.6 + 2.0 * u), vec(0.55, 1.35, 1.1) * 2.6 * math.exp(-u * 2.6), radius=0.3, rng=3.5, shadow=2 if big_pic else True)
            s.lamp(e + vec(-0.3, 0.25, 0.1), vec(1.0, 0.8, 0.62) * 0.55, radius=0.2, rng=1.9, shadow=False)
        elif name == 'arrive':
            e = keys(u, [(0.0, vec(8.6, LAND + 0.9, 13.6)), (L, vec(8.2, LAND + 0.75, 13.0))])
            tg = keys(u, [(0.0, vec(0, LAND + 7.5, 0)), (LAND_AT, vec(0, LAND + 1.7, 0)), (L, vec(0, LAND + 1.6, 0))])
            s.look(e, tg, 34)
    else:
        if name == 'leave':
            e = keys(u, [(0.0, vec(-8.4, LAND + 0.8, 13.2)), (L, vec(-8.0, LAND + 1.0, 12.6))])
            tg = keys(u, [(0.0, vec(0, LAND + 1.5, 0)), (0.5, vec(0, LAND + 1.8, 0)), (L, vec(0, LAND + 6.5, 0))])
            s.look(e, tg, 34)
        elif name == 'rise':
            e = C(*keys(u, [(0.0, vec(-1.02, 0.86, 1.66)), (L, vec(-0.92, 0.84, 1.56))]))
            s.look(e, C(-0.02, 0.63, 0.34), 46)
            s.lamp(e + vec(-0.25, 0.2, 0.1), vec(1.0, 0.82, 0.62) * 0.6 * keys(u, [(0.0, 1.0), (0.7, 1.0), (1.1, 0.6), (PALE + 0.7, 0.4)]), radius=0.2, rng=1.9, shadow=False)
        elif name == 'sun' and sun_close(film, name, k):
            v = u - SUN_CUT / FPS
            e = C(*keys(v, [(0.0, vec(-0.86, 0.66, 1.50)), (1.2, vec(-0.78, 0.70, 1.42))]))
            s.look(e, C(0.02, 0.72, 0.16), 44)
        elif name == 'sun':
            e = keys(u, [(0.0, vec(-15.0, 5.5, 21.0)), (L, vec(-14.4, 7.5, 20.2))])
            tg = vec(0, 1.2 + 0.62 * max(0.0, y - 1.0), 0)
            s.look(e, tg, 44)
    if y < GAS_LOW + 6:
        for hx, hz in ((-5.2, 5.0), (5.2, 5.0), (-5.2, -5.0), (5.2, -5.0)):
            s.lamp(vec(hx, LAND + 0.75, hz), vec(3.2, 2.5, 1.5) * 1.4, radius=0.2, rng=2.6, shadow=False)
        s.lamp(vec(0, LAND - 2.2, 1.0), vec(2.4, 2.6, 2.4) * 2.0, radius=0.6, rng=4.5, shadow=2 if big_pic else True)
    cam = cam or os.environ.get('LIFTFILM_CAM')
    if cam:
        c = [float(v) for v in cam.split(',')] if isinstance(cam, str) else cam
        s.look(C(*c[0:3]), C(*c[3:6]), c[6])
        s.exposure = float(os.environ.get('LIFTFILM_EXPOSURE', s.exposure))
    fade = 1.0
    last = total(film) - 1
    if i < 5:
        fade = (i + 1) / 6.0
    if i > last - 8:
        fade = min(fade, max(0.0, (last - i) / 8.0))
    plume = None
    if film == 'U' and name == 'sun' and u > BURST - 0.1:
        plume = (u - BURST, y)
    beams = [(h, fwd, hl) for h in heads] if hl > 0 else []
    s.post_info = dict(film=film, name=name, t=t, u=u, y=y, lamp=(lamp_at, lo), lures=lures, fade=fade, plume=plume,
                       burst=(u - BURST) if (film == 'U' and name == 'sun') else None,
                       extra=(lambda img, sc, dep, D, o, inside: headlamps(img, sc, dep, D, o, inside, beams, y)) if beams else None)
    return s


# ---------------------------------------------------------------- the headlamps in the gas
BEAM_COL = np.array([1.0, 0.88, 0.58], np.float32)


def headlamps(img, s, dep, D, o, inside, beams, y):
    """Two soft beams in the gas: each lamp's cone of lit gas summed along every ray of the picture (the light that crosses a ray
    where it passes nearest the beam's middle, falling off along the beam and with the gas between it and the eye), and the
    lamp's own halo. In the clear air over the gas there is nothing to show a beam; in the cavern's haze, a little."""
    yc = y + 0.5
    much = 1.0 if inside else (0.0 if yc >= GAS else 0.2)
    much *= min(1.0, max(0.0, (GAS - 0.5 - yc) / 2.5)) if yc > GAS_LOW else 1.0
    if much <= 0.003:
        return img
    Dd64 = D.astype(np.float64)
    for at, d, on in beams:
        w = np.asarray(o, float) - np.asarray(at, float)
        Dd = Dd64 @ d; wd = float(w @ d); wD = Dd64 @ w
        a = np.maximum(1.0 - Dd * Dd, 1e-4)
        b = 2.0 * (wD - wd * Dd)
        c = float(w @ w) - wd * wd
        ts = np.clip(-b / (2.0 * a), 0.0, None)                    # where the ray passes nearest the beam's middle
        z = wd + ts * Dd                                           # how far down the beam that is
        r2 = np.maximum(a * ts * ts + b * ts + c, 0.0)
        rz = 0.055 + 0.105 * np.maximum(z, 0.0)
        path = np.minimum(np.sqrt(np.pi / a) * rz, 3.0)            # the lit stretch of the ray
        g = np.exp(-r2 / (rz * rz)) * path
        g *= np.clip(z / 0.12, 0, 1) * np.exp(-np.maximum(z, 0.0) / 8.0) / (1.0 + np.maximum(z, 0.0) / 3.5)
        g *= np.exp(-(0.07 if inside else 0.012) * ts)             # (the gas between it and the eye)
        g *= np.clip((dep - ts) / np.maximum(rz, 0.05) + 0.5, 0, 1)        # (what stands before it hides it)
        img = img + (g * (1.4 * on * much)).astype(np.float32)[..., None] * BEAM_COL[None, None, :]
        img = F8.halo(img, s, dep, np.asarray(at, float) + d * 0.03, (1.0, 0.9, 0.62), 0.065, 0.4 * on * (0.35 + 0.65 * much))
    return img


def render_frame(film, i, out_png, size, ss, work, pose=None, cam=None):
    F8.render_frame(film, i, out_png, size, ss, work, frame_fn=lambda f, j, sz, s_: frame(f, j, sz, s_, pose=pose, cam=cam), render=RENDER2)


POSE_CAMS = {'front': (-0.9, 1.0, 2.6, 0.0, 0.62, 0.0, 34), 'side': (-1.5, 0.72, 0.1, 0.0, 0.5, 0.1, 52), 'top': (0.0, 2.35, 0.14, 0.0, 0.0, 0.15, 62),
             'back': (0.9, 1.15, -2.3, 0.0, 0.6, 0.2, 34), 'low': (-2.9, 0.12, 1.3, 0.0, 0.25, 0.1, 30)}


def main(argv):
    def opt(name, default):
        return argv[argv.index(name) + 1] if name in argv else default
    if not argv or argv[0] == 'shots':
        for film in 'DU':
            print('LIFT%sC: %d frames, %.1f s' % (film, total(film), total(film) / FPS))
            a = 0
            for nm, n in SHOTS[film]:
                print('  %-7s %3d-%3d  %.1f s  %s' % (nm, a, a + n - 1, n / FPS, NOTES[nm])); a += n
        return
    os.makedirs(WORK, exist_ok=True)
    if argv[0] == 'pose':
        # him in the car in the cab, in the day, the cab standing over the gas: the seat's check
        size = tuple(int(v) for v in opt('--size', '1920x1080').split('x'))
        t = mark('D', 'top', 0.1)
        p = F2.alive(F2.Hist(pose_d, t), t, 1.7, lead=0.0, breath=0.0)
        p['tail_turn'] = 55.0; p['tail_nod'] = 0.0
        sink = float(opt('--sink', '0'))
        if sink > 0:
            q = twinsen_alive('D', mark('D', 'face', 0.3)); q['_sink'] = sink
            p = q
        render_frame('D', 8, argv[1], size, int(opt('--ss', '2')), WORK, pose=p, cam=POSE_CAMS.get(argv[2]) or [float(v) for v in argv[2].split(',')])
        return
    film = argv[1]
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
    else:
        print(__doc__)


if __name__ == '__main__':
    main(sys.argv[1:])
