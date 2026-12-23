"""The opening film's pictures (INTROLB): the storyboard, every frame's scene, the animatic.

    film6.py still <frame> <out.png> [--size WxH] [--ss n]
    film6.py frames <out folder> [--only a-b] [--step n] [--size WxH] [--ss n] [--jobs n]
    film6.py table                      the shot table (frames, seconds, what is heard)
    film6.py sheet <frames folder> <out.png>            the contact sheet: a still of each shot, its time under it
    film6.py mp4 <frames folder> <sound.wav> <out.mp4> [--only a-b] [--scale n]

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
import models3 as M3       # noqa: E402  (the new heads: the faces lane, dream-films-1)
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
    ('tavern', 326, 'The town at dusk: the Tavern, whole, rolls away on a cart behind the start line\'s new gantry; Tim left on its doorstep'),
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
    ('glasses', 1065, 'Somebody tall, black against the barred window: his round glasses catch the lamp (71.7 s). No face'),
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
    M.materials(s); M2.materials(s); M3.materials(s); M6.materials(s); S6.set_materials(s)
    recolour(s, 'skin', srgb(214, 138, 82))      # (his hands the colour of his new head: models3's tw3_skin)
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


# ---------------------------------------------------------------- 2. the glide
GLOVE_GLINT = 20.13 - 9.0            # the glockenspiel over the gloves


def dusk(s, sun=1.0, warm=1.0):
    """A fine evening: the sun low over the sea, the sky gold below and blue above, a few lit clouds."""
    s.sea = 1
    s.set_night(cover=0.42, scale=0.7, speed=0.01, cloud_dark=srgb(120, 80, 110), cloud_lit=srgb(255, 170, 110), town_glow=srgb(255, 130, 60), stars=0.0)
    s.zenith = vec(*srgb(52, 84, 150)); s.horizon = vec(*srgb(250, 168, 104)); s.fog_col = vec(*srgb(236, 160, 110)); s.fog_density = 0.004
    s.sun_dir = unit(vec(0.62, 0.085, 0.78)); s.sun_col = vec(3.1, 1.75, 0.8) * sun
    s.sea_deep = vec(*srgb(20, 40, 80)); s.sea_scatter = vec(*srgb(90, 80, 90)); s.wave_amp = 0.8
    s.exposure = 0.8


def glide_frame(s, u, L):
    dusk(s)
    s.sea = 0
    S6.carport(s, ASSETS, t=u)
    cam = [(0.0, vec(-3.0, 1.55, 5.4)), (2.3, vec(0.75, 1.36, 1.9)), (3.7, vec(2.18, 1.22, 1.02)), (5.3, vec(3.6, 1.3, 1.2)), (6.9, vec(4.7, 1.22, 1.25)),
           (8.3, vec(5.5, 1.1, 1.9)), (9.7, vec(6.25, 1.12, 2.45)), (11.0, vec(6.93, 1.14, 2.02)), (L, vec(6.97, 1.06, 1.93))]
    tgt = [(0.0, vec(-0.9, 1.3, 0.0)), (2.3, vec(1.35, 1.2, 0.0)), (3.7, vec(2.3, 1.14, 0.0)), (5.3, vec(3.95, 1.2, 0.0)), (6.9, vec(4.85, 0.98, 0.1)),
           (8.3, vec(5.95, 0.45, 0.9)), (9.7, vec(6.6, 0.28, 1.45)), (11.0, vec(6.71, 0.37, 1.26)), (L, vec(6.72, 0.37, 1.25))]
    s.look(spline(u, cam), spline(u, tgt), 40)
    g = keys(u, [(GLOVE_GLINT - 0.14, 0.0), (GLOVE_GLINT, 1.0), (GLOVE_GLINT + 0.5, 0.0)])
    s.post = dict(glow=0.35, t=u, glint_at=getattr(s, 'glove_at', None), glint=g)


# ---------------------------------------------------------------- 6. the workshop
GLASSES_GLINT = 71.7 - shot_start('glasses') / FPS       # the glockenspiel: his glasses catch the lamp


SHOP_FLOOR = float(os.environ.get('OPENINGFILM_SHOP_FLOOR', '5.0'))


def shop_dark(s):
    """The workshop's dark is a plain dark blue a step above black, everywhere no lamp reaches: the wall's glow falls off into
    it and has no edge when the film's 64 levels a channel take it; black is left for the man."""
    k = SHOP_FLOOR
    s.zenith = vec(0.0006, 0.0012, 0.004) * k; s.horizon = vec(0.0006, 0.0012, 0.004) * k
    s.sun_dir = unit(vec(0.2, 1.0, 0.3)); s.sun_col = vec(0.004, 0.006, 0.010)
    s.night['amb_add'] = tuple(vec(0.006, 0.011, 0.03) * k)
    s.exposure = 1.0


def shop_frame(s, u, L):
    t = s.time
    shop_dark(s)
    # his shadow comes over the floor and the car's flank before he does: a tall shape between the lamp and the car... he
    # stands off to the right, out of the picture; what crosses the lamp's light is his arm
    S6.workshop(s, t)
    e = spline(u, [(0.0, vec(4.7, 0.75, 1.5)), (L, vec(4.2, 0.85, 1.0))])
    s.look(e, spline(u, [(0.0, vec(0.0, 0.8, 0.0)), (L, vec(0.0, 0.72, 0.0))]), 40)
    bulb, _ = S6.shop_lamp_at(t)
    s.post = dict(glow=0.6, t=t, beams=[(bulb, vec(0, -1, 0), 0.55, vec(1.0, 0.85, 0.55) * 1.3)], beam_density=0.05)
    s.fade = keys(u, [(0.0, 0.0), (0.5, 1.0)])


def hand_frame(s, u, L):
    t = s.time
    shop_dark(s)
    S6.workshop(s, t)
    car = S6.SHOP_CAR
    wing = (car @ np.array([0.56, 0.515, 0.80, 1.0]))[:3]              # the top of the near front wing
    fwd = unit((car @ np.array([0.25, 0.0, 1.0, 0.0]))[:3]); side = unit((car @ np.array([1.0, 0.0, 0.0, 0.0]))[:3])
    # anticipation: it hangs over the wing; action: it comes down; reaction: the fingers settle, one taps
    down = keys(u, [(0.0, 0.0), (0.25, 0.08), (0.75, 1.0)])
    settle = keys(u, [(0.7, 0.0), (1.0, 1.0)])
    tap = max(0.0, math.sin((u - 1.25) / 0.28 * math.pi)) if 1.25 < u < 1.53 else 0.0
    palm = wing + vec(0, 0.045 + 0.26 * (1 - down), 0) + side * 0.10 * (1 - down) - fwd * 0.06 * (1 - down)
    pn = unit(vec(0, -1, 0) + side * 0.25 * (1 - down))
    M6.gloved_hand(s, palm, unit(fwd - side * 0.35 + vec(0, -0.12 - 0.1 * settle + 0.3 * (1 - down), 0)), pn, curl=0.5 - 0.3 * settle + 0.22 * tap, spread=0.25 + 0.3 * settle,
                   sleeve_from=palm + side * 0.62 - fwd * 0.38 + vec(0, 0.52, 0), point=0.0, tap=tap)
    e = spline(u, [(0.0, wing + vec(-0.25, 0.42, 1.0)), (L, wing + vec(-0.2, 0.36, 0.88))])
    s.look(e, wing + vec(0.02, 0.06, 0.0), 40)
    s.post = dict(glow=0.6, t=t)


def glasses_frame(s, u, L):
    """He lifts his head from the car to the lamp: a streak of it comes into the top of each dark lens, floods them on the
    glockenspiel's note, and is a streak again, fading. The only light on him: a heavy bald shape, nothing of a face."""
    t = s.time
    shop_dark(s)
    G = GLASSES_GLINT
    g = keys(u, [(G - 0.07, 0.0), (G, 1.0), (G + 0.13, 0.75), (G + 0.4, 0.0)])
    rise = keys(u, [(0.0, -0.03), (G, 0.0)])
    # he stands nearly in profile over the car (the brow's edge and the jutting jaw in his outline) and turns slowly to us
    full = keys(u, [(0.0, -74.0), (0.15, -74.0), (G, -34.0), (G + 1.0, -16.0), (L, -9.0)])
    twist, turn = full * 0.4, full * 0.6
    nod = keys(u, [(0.0, 10.0), (G - 0.15, 3.0), (G + 0.4, 0.0), (L, -1.5)])
    S6.workshop(s, t, figure=dict(glint=g, rise=rise, turn=turn, nod=nod, twist=twist, refl=(-0.12, 0.5),
                                  refl_gain=keys(u, [(G - 0.5, 0.0), (G - 0.1, 0.7), (G, 1.0), (G + 0.5, 0.45), (L, 0.2)])))
    head = s.watcher_head
    e = spline(u, [(0.0, head + vec(-0.62, -0.5, 1.9)), (L, head + vec(-0.5, -0.42, 1.5))])
    s.look(e, head + vec(-0.04, -0.04, 0.0), 34)
    a = math.radians(full)
    k = S6.WATCHER_SIZE * M3.FF_SCALE
    pr = [P6.project(s, head + vec(0, 0.016 * k, 0) + vec(math.sin(a), 0, math.cos(a)) * 0.13 * k + vec(math.cos(a), 0, -math.sin(a)) * sx * 0.037 * k) for sx in (-1, 1)]
    s.post = dict(glow=0.7, t=t, sparkles=[(p[0], p[1], 15.0 * s.w / 640, 0.75 * max(0.0, g - 0.55) / 0.45) for p in pr if p is not None])


# ---------------------------------------------------------------- the people (stand-ins until the new heads are in)
def tw_head(s, p):
    """Twinsen's head. The new one (FACES: models3.py) goes in here, by this one line."""
    return M3.twinsen_head(s, p)


def recolour(s, name, rgb, spec=None):
    """Give a material that the shared models made another colour, in this scene only."""
    k = s.mat_ids[name]; m = list(s.mats[k]); m[0:3] = rgb
    if spec is not None:
        m[3] = spec
    s.mats[k] = tuple(m)


def everyday(s):
    """What Twinsen wears before he has his racing overalls (the story fetches them in chapter 1): as in the game's own
    opening film, a cream jersey (over blue trousers: the wall hides them). A stand-in: the overalls' shape in that colour."""
    recolour(s, 'suit', srgb(226, 214, 178)); recolour(s, 'suit_white', srgb(226, 214, 178)); recolour(s, 'suit_dark', srgb(170, 158, 128))


def pyjamas(s):
    recolour(s, 'suit', srgb(120, 170, 225)); recolour(s, 'suit_white', srgb(170, 205, 240)); recolour(s, 'suit_dark', srgb(80, 120, 180))


def twinsen_sitting(s, pose=None):
    return M.twinsen(s, pose, sitting=True, head=tw_head)


def rough_materials(s):
    for name, rgb, spec in (('r_cream', srgb(226, 210, 172), 0.05), ('r_roof', srgb(170, 70, 48), 0.05), ('r_wood', srgb(120, 78, 44), 0.08),
                            ('r_wood_dark', srgb(70, 44, 26), 0.08), ('r_stone', srgb(150, 146, 136), 0.05), ('r_stone_dark', srgb(104, 100, 96), 0.05),
                            ('r_white', srgb(238, 236, 228), 0.1), ('r_black', srgb(26, 26, 30), 0.2), ('r_steel', srgb(170, 176, 186), 0.6),
                            ('r_glass', srgb(190, 215, 225), 0.8), ('r_oil', srgb(22, 18, 16), 0.5), ('r_teal', srgb(40, 150, 150), 0.05),
                            ('r_pillow', srgb(238, 228, 200), 0.03), ('r_paper', srgb(96, 138, 190), 0.02), ('r_tile', srgb(176, 96, 62), 0.1),
                            ('r_cap', srgb(70, 120, 215), 0.04), ('r_wax', srgb(236, 226, 196), 0.2), ('r_brass', srgb(200, 160, 60), 0.6),
                            ('r_rope', srgb(190, 160, 110), 0.02), ('r_sign', srgb(60, 110, 70), 0.1)):
        s.mat(name, rgb, spec, 20)
    s.mat('r_drop', (1.6, 1.9, 2.3), 0, 1, flags=GLOW)
    s.mat('r_pane', (2.2, 1.5, 0.6), 0, 1, flags=GLOW)


# ---------------------------------------------------------------- 3. the town at dusk
TAVERN_SITE = vec(277.0, 0.25, 302.7)        # Tim's doorstep, before where its door was: all that is left of it (the gantry's post behind him)


def town(s, warm=1.0):
    dusk(s)
    s.sun_dir = unit(vec(-0.75, 0.16, 0.45))
    s.mesh(os.path.join(ASSETS, 'citadel.tri'), Sc(0.001), flags=PRELIT)
    rough_materials(s)
    s.grade = lambda img: np.clip(img * np.array([1.0, 0.9, 0.8]) * 0.95 + np.array([0.03, 0.01, 0.0]), 0, 1)


def tavern_on_cart(s, at, turn=0.0, roll=0.0, bob=0.0):
    """The Tavern, whole, on a flat cart: cream walls in dark timber, a red roof, its door and its sign; the doorstep stays."""
    W, D, H = 3.6, 3.0, 2.3
    with s.push(T(at[0], at[1], at[2]) @ Ry(turn)):
        for sx in (-1, 1):
            for sz in (-1, 1):
                with s.push(T(sx * (W * 0.5 - 0.4), 0.42, sz * (D * 0.5 + 0.14)) @ Rz(-math.degrees(roll))):
                    s.cyl('cart_wheels', 'r_wood_dark', (0, 0, -0.08), (0, 0, 0.08), 0.42, rnd=0.02)
                    s.cyl('cart_wheels', 'r_steel', (0, 0, -0.1), (0, 0, 0.1), 0.09, rnd=0.01)
                    for a in (0, 60, 120):
                        s.box('cart_spokes', 'r_wood', (0, 0, 0.09), (0.36, 0.03, 0.012), rot=Rz(a))
        s.box('cart', 'r_wood', (0, 0.72, 0), (W / 2 + 0.25, 0.09, D / 2 + 0.1), rnd=0.02)
        s.capsule('cart', 'r_wood', (-W / 2 - 0.25, 0.7, 0), (-W / 2 - 1.9, 0.55, 0), 0.05)
        with s.push(T(0, 0.81 + bob, 0) @ Rz(1.2 * math.sin(roll * 0.6))):
            s.box('tav', 'r_cream', (0, H / 2, 0), (W / 2, H / 2, D / 2), rnd=0.02)
            for x in (-W / 2, -W / 6, W / 6, W / 2):
                s.box('tav_t', 'r_wood_dark', (x, H / 2, D / 2), (0.07, H / 2, 0.04), rnd=0.01)
                s.box('tav_t', 'r_wood_dark', (x, H / 2, -D / 2), (0.07, H / 2, 0.04), rnd=0.01)
            for y in (0.04, H * 0.55, H):
                s.box('tav_t', 'r_wood_dark', (0, y, D / 2), (W / 2, 0.06, 0.04), rnd=0.01)
            for sz in (-1, 1):
                s.box('tav_roof', 'r_roof', (0, H + 0.62, sz * D * 0.27), (W / 2 + 0.25, 0.07, D * 0.36), rot=Rx(sz * 38), rnd=0.03)
            s.box('tav_gable', 'r_cream', (0, H + 0.4, 0), (W / 2 - 0.02, 0.42, D * 0.25), rnd=0.02)
            s.box('tav_chim', 'r_stone', (W * 0.28, H + 1.25, -0.2), (0.2, 0.45, 0.2), rnd=0.02)
            s.box('tav_door', 'r_wood', (-0.2, 0.62, D / 2 + 0.02), (0.38, 0.62, 0.04), rnd=0.03)       # (a hole where it was: dark)
            s.box('tav_door', 'r_black', (-0.2, 0.6, D / 2 + 0.03), (0.3, 0.56, 0.035), rnd=0.02)
            for x in (-1.25, 0.95):
                s.box('tav_win', 'r_pane', (x, 1.3, D / 2 + 0.02), (0.3, 0.32, 0.03), rnd=0.01)
                s.box('tav_winf', 'r_wood_dark', (x, 1.3, D / 2 + 0.03), (0.02, 0.32, 0.035))
            s.capsule('tav_sign', 'r_steel', (W / 2, 1.9, D / 2 - 0.2), (W / 2 + 0.7, 1.9, D / 2 - 0.2), 0.025)
            sw = 14 * math.sin(roll * 1.7)
            with s.push(T(W / 2 + 0.42, 1.88, D / 2 - 0.2) @ Rx(sw)):
                s.box('tav_sign', 'r_sign', (0, -0.3, 0), (0.26, 0.2, 0.025), rnd=0.02)
                s.ellipsoid('tav_sign', 'r_brass', (0, -0.3, 0.02), (0.1, 0.12, 0.02))


def doorstep(s):
    x, y, z = TAVERN_SITE
    s.box('doorstep', 'r_stone', (x, y + 0.06, z), (0.55, 0.06, 0.3), rnd=0.02)
    s.box('doorstep', 'r_stone_dark', (x, y + 0.02, z + 0.3), (0.65, 0.03, 0.22), rnd=0.02)
    # where the walls stood: a paler rectangle of earth, a few stones of the footing
    for i, (dx, dz) in enumerate(((-1.6, -0.35), (1.7, -0.4), (-1.75, -2.6), (1.8, -2.9), (0.9, -0.3), (-0.9, -0.33))):
        s.box('footing', 'r_stone_dark', (x + dx, y + 0.03, z + dz), (0.22, 0.05, 0.14), rot=Ry(i * 31), rnd=0.03)


def tim(s, pose=None):
    """Tim the waiter on his doorstep, his tray up on his left hand (models3.tim_body: the game's waiter)."""
    return M3.tim_body(s, pose)


TAVERN_HOME = vec(278.7, 0.25, 300.25)         # the middle of its footprint on the 1997 island


TAVERN_LAMP = (2.25, 2.0)          # the lamp over its door: along the front, up it (the building's own frame)


def tavern_rolling(s, dx, roll=0.0, bob=0.0, speed=0.0, clock=0.0):
    """The Tavern itself (the game's own building, out of the 1997 island: sets6.tavern_mesh), jacked up on a flat cart with
    big wheels and hauled away on ropes, dx from where it stood. speed > 0: dust behind the wheels; the lamp over its door
    swings with the cart's jolts."""
    tri = os.path.join(ASSETS, 'tavern.tri')
    S6.tavern_mesh(os.path.join(ASSETS, 'citadel_retail.tri'), tri)
    W, D, R = 7.3, 5.6, 0.44
    s.mat('r_dust', srgb(214, 176, 140), 0.0, 4)
    with s.push(T(TAVERN_HOME[0] + dx, TAVERN_HOME[1], TAVERN_HOME[2])):
        for i in range(4):
            x = -W / 2 + 0.8 + i * (W - 1.6) / 3
            for sz in (-1, 1):
                with s.push(T(x, R, sz * (D / 2 + 0.16)) @ Rz(-math.degrees(roll * 0.3 / R))):
                    s.torus('cart_tyres', 'r_steel', (0, 0, 0), R - 0.03, 0.035, rot=Rx(90))
                    s.cyl('cart_wheels', 'r_wood_dark', (0, 0, -0.05), (0, 0, 0.05), R - 0.04, rnd=0.02)
                    s.cyl('cart_hubs', 'r_steel', (0, 0, -0.12), (0, 0, 0.12), 0.09, rnd=0.01)
                    for a in (0, 45, 90, 135):
                        s.box('cart_spokes', 'r_wood', (0, 0, 0.06 * sz), (R - 0.06, 0.03, 0.014), rot=Rz(a))
                if speed > 0:                               # dust: puffs left behind each wheel, growing, rising, thinning
                    for j in range(5):
                        age = ((clock * 1.3 + j / 5.0 + i * 0.37 + sz * 0.11) % 1.0)
                        r = (0.07 + 0.26 * age) * min(1.0, speed * 2.5)
                        if age < 0.9:
                            s.sphere('dust_%d_%d' % (i, sz), 'r_dust', (x + R * 0.7 + 1.5 * age, 0.06 + 0.3 * age * age + 0.5 * r, sz * (D / 2 + 0.16) + 0.14 * math.sin(j * 2.4 + i)),
                                     r * (1.0 - age * 0.55), k=0.1)
            s.capsule('cart_axles', 'r_steel', (x, R, -D / 2 - 0.2), (x, R, D / 2 + 0.2), 0.045)
        deck = R + 0.16
        s.box('cart', 'r_wood', (0, deck, 0), (W / 2 + 0.05, 0.08, D / 2 + 0.02), rnd=0.02)
        for z in (-D / 2 + 0.3, 0.0, D / 2 - 0.3):
            s.box('cart', 'r_wood_dark', (0, deck - 0.1, z), (W / 2 + 0.15, 0.07, 0.1), rnd=0.02)
        for sz in (-1, 1):                                        # the ropes it is hauled by, off to the west, taut
            s.capsule('cart_rope', 'r_rope', (-W / 2, deck, sz * 1.6), (-W / 2 - 9.0, 1.15 + 0.04 * math.sin(roll * 3 + sz), sz * 0.7), 0.045)
            s.torus('cart_ring', 'r_steel', (-W / 2 - 0.03, deck, sz * 1.6), 0.09, 0.022, rot=Rz(90))
        for sx in (-1, 1):                                        # and the ropes that hold it down, over the eaves
            s.capsule('cart_lash', 'r_rope', (sx * (W / 2 - 0.5), deck, D / 2 + 0.03), (sx * (W / 2 - 0.9), deck + 1.9, D / 2 - 0.35), 0.028)
        with s.push(T(0, deck + 0.08 + bob, 0) @ Rz(0.6 * math.sin(roll * 0.8))):
            s.mesh(tri, s.M @ Sc(0.001), flags=PRELIT)
            # the lamp over its door: on a bracket, swinging
            lx, ly = TAVERN_LAMP
            s.capsule('tav_bracket', 'r_black', (lx, ly, 1.45), (lx, ly, 2.02), 0.022)
            with s.push(T(lx, ly, 2.0) @ Rz(24 * math.sin(roll * 2.3) * min(1.0, speed * 3 + 0.2)) @ Rx(8 * math.sin(roll * 1.7 + 1.0))):
                s.capsule('tav_lamp', 'r_black', (0, 0, 0), (0, -0.18, 0), 0.008)
                s.box('tav_lamp', 'r_black', (0, -0.2, 0), (0.1, 0.02, 0.1), rnd=0.01)
                s.box('tav_lamp_glass', 'r_lampglass', (0, -0.34, 0), (0.08, 0.13, 0.08), rnd=0.02)
                s.box('tav_lamp', 'r_black', (0, -0.48, 0), (0.095, 0.016, 0.095), rnd=0.01)


def tavern_frame(s, u, L):
    """Near and low: the Tavern on its cart, hauled off to the west; the bare ground it leaves, and its doorstep with Tim on it."""
    town(s)
    doorstep(s)
    s.mat('r_lampglass', (1.5, 1.0, 0.45), 0, 1, flags=GLOW)
    s.mat('r_bare', srgb(196, 150, 110), 0.0, 4)
    dx = -7.6 - 3.2 * (u / L)
    tavern_rolling(s, dx, roll=(dx + 7.6) / -0.3, bob=0.025 * abs(math.sin(u * 5.3)), speed=0.6, clock=u)
    # where it stood: paler earth, the cart's ruts through it
    east = TAVERN_HOME[0] + dx + 3.75
    for z in (-2.96, 2.96):
        s.box('ruts', 'r_stone_dark', ((east + TAVERN_HOME[0] + 3.6) / 2, TAVERN_HOME[1] + 0.012, TAVERN_HOME[2] + z), ((TAVERN_HOME[0] + 3.6 - east) / 2, 0.012, 0.07), rnd=0.01)
    s.box('bare', 'r_bare', ((east + TAVERN_HOME[0] + 3.6) / 2, TAVERN_HOME[1] + 0.006, TAVERN_HOME[2]), ((TAVERN_HOME[0] + 3.6 - east) / 2, 0.008, 2.75), rnd=0.005)
    with s.push(T(*TAVERN_SITE) @ T(0, 0.12, 0)):
        tim(s, dict(head_yaw=-55 + 4 * math.sin(u * 1.1), head_pitch=-3, ear_droop_l=0.3, ear_droop_r=0.3, smile=-0.4, twist=-30, brow_in=0.4, lid_tilt=8))
    e = spline(u, [(0.0, vec(277.9, 0.7, 306.2)), (L, vec(277.5, 0.8, 305.9))])
    s.look(e, spline(u, [(0.0, vec(275.3, 1.55, 301.5)), (L, vec(273.9, 1.55, 301.5))]), 46)
    s.post = dict(glow=0.3, t=s.time, grade=s.grade)


def tim_frame(s, u, L):
    town(s)
    doorstep(s)
    sigh = keys(u, [(2.6, 0.0), (3.3, 1.0), (4.4, 0.0)])
    turn = keys(u, [(0.0, -78.0), (1.4, -78.0), (2.2, 0.0), (L, 4.0)])
    tavern_rolling(s, -11.5 - 0.6 * u, roll=u * 2.0)
    with s.push(T(*TAVERN_SITE) @ T(0, 0.12, 0)):
        tim(s, dict(head_yaw=turn, head_pitch=6 * sigh + 2, hunch=-sigh * 1.2, lids=0.2 + 0.5 * sigh, smile=-0.5, lid_tilt=10, brow_in=0.5,
                    ear_droop_l=0.3 + 0.5 * sigh, ear_droop_r=0.3 + 0.5 * sigh, lean=3 * sigh, tray_tip=3 * math.sin(u * 2.0), twist=-12 * (1 - keys(u, [(1.4, 0.0), (2.2, 1.0)]))))
    c = TAVERN_SITE + vec(0, 0.95, 0)
    e = spline(u, [(0.0, c + vec(0.25, 0.15, 3.4)), (L, c + vec(0.05, 0.1, 2.8))])
    s.look(e, c + vec(-0.45, 0.0, 0), 38)
    s.post = dict(glow=0.3, t=s.time, grade=s.grade)


RAPH_PASSES = (1.25, 4.15)        # when his car is abreast of the doorstep
RAPH_TURN = -90.0                 # the body's nose is along its own x: turned to drive toward +z
RAPH_LANE = 279.0                 # he cuts the kerb by the doorstep (x)


def raph_car(s, x, z, u):
    """Raph in his car (the game's, BODY.HQR 1131: the car without its driver), his new head and his ears in the wind of it
    (models3.raph_bust in the game's driver's place), heading +z."""
    m = T(x, 0.27, z) @ Ry(RAPH_TURN)
    s.mesh(os.path.join(ASSETS, 'body1131.tri'), m @ Sc(0.001), smooth_deg=30, spec=0.3, shin=30)
    with s.push(m @ T(0.0, 0.72, 0.06) @ Ry(90) @ Sc(0.72)):
        M3.raph_bust(s, dict(wind=1.0, ear_flap=14 * math.sin(u * 37.0), smile=0.8, mouth_open=0.3, lids=0.3, head_pitch=4))


def raph_frame(s, u, L):
    """Raph by, close: the wind of it lays Tim's ears over and rattles the glasses on his tray; and round again."""
    town(s)
    doorstep(s)
    gust = max([keys(u - tp, [(-0.12, 0.0), (0.1, 1.0), (1.3, 0.0)]) for tp in RAPH_PASSES])
    since = min([u - tp for tp in RAPH_PASSES if u >= tp - 0.12] or [9.0])
    for tp in RAPH_PASSES:
        z = TAVERN_SITE[2] + (u - tp) * 19.0
        if -24 < z - TAVERN_SITE[2] < 14:
            raph_car(s, RAPH_LANE + 0.2 * math.sin(z * 0.3), z, u)
    flinch = keys(since, [(-0.1, 0.0), (0.15, 1.0), (0.9, 0.3), (1.5, 0.0)]) if since < 2 else 0.0
    with s.push(T(*TAVERN_SITE) @ T(0, 0.12, 0)):
        tim(s, dict(head_yaw=keys(u, [(0.0, 55.0), (RAPH_PASSES[0] - 0.35, 50.0), (RAPH_PASSES[0] + 0.3, -55.0), (RAPH_PASSES[1] - 0.6, 55.0), (RAPH_PASSES[1] + 0.3, -55.0)]),
                    ear_droop_l=0.2, ear_droop_r=0.2, wind=gust, ear_flap=22 * gust * math.sin(u * 41.0), lean=-8 * flinch, tip=-5 * flinch, twist=-10 * flinch,
                    lids=0.1 + 0.8 * keys(since, [(0.0, 0.0), (0.1, 1.0), (0.45, 0.0)]), eye_big=1.0 + 0.15 * flinch, smile=-0.5, brow_up=0.6 * flinch,
                    tray_tip=13 * gust * math.sin(u * 33.0)))
    c = TAVERN_SITE + vec(0, 0.85, 0)
    s.look(c + vec(-1.15, -0.15, 1.45) + vec(0.02, 0.012, 0) * gust * math.sin(u * 60.0), c + vec(1.4, 0.05, -0.7), 38)
    s.post = dict(glow=0.3, t=s.time, grade=s.grade)


# ---------------------------------------------------------------- 4. the harbour wall
WALL_TOP = 1.75
TW_SEAT, ZO_SEAT = -0.27, 0.27


def sunset(s, late=0.0, rain=0.0):
    """The sun going down over the sea ahead (-z); late: the storm's cloud coming over (0 .. 1); rain: the grey days."""
    s.sea = 1
    cover = 0.35 + 0.55 * late
    s.set_night(cover=cover, scale=0.7, speed=0.02, cloud_dark=tuple(mix(vec(*srgb(120, 80, 110)), vec(*srgb(40, 44, 58)), late)),
                cloud_lit=tuple(mix(vec(*srgb(255, 170, 110)), vec(*srgb(110, 100, 110)), late)), town_glow=srgb(255, 130, 60), stars=0.0)
    s.zenith = mix(vec(*srgb(52, 84, 150)), vec(*srgb(30, 36, 52)), late); s.horizon = mix(vec(*srgb(252, 160, 92)), vec(*srgb(120, 96, 96)), late)
    s.fog_col = mix(vec(*srgb(236, 160, 110)), vec(*srgb(90, 90, 100)), late); s.fog_density = 0.004 + 0.01 * late
    s.sun_dir = unit(vec(-0.22, 0.10 - 0.05 * late, -1.0)); s.sun_col = vec(3.1, 1.75, 0.8) * (1 - 0.8 * late)
    s.sea_deep = vec(*srgb(20, 40, 80)); s.sea_scatter = vec(*srgb(90, 80, 90)); s.wave_amp = 0.8 + 0.6 * late
    s.exposure = 0.8
    if rain > 0:
        s.set_night(cover=1.0, scale=0.8, speed=0.03, cloud_dark=srgb(60, 66, 76), cloud_lit=srgb(130, 136, 146), town_glow=srgb(120, 126, 136), stars=0.0)
        s.zenith = vec(*srgb(86, 94, 106)); s.horizon = vec(*srgb(128, 134, 142)); s.fog_col = vec(*srgb(120, 126, 134)); s.fog_density = 0.03
        s.sun_dir = unit(vec(-0.2, 0.9, -0.3)); s.sun_col = vec(0.75, 0.8, 0.9)
        s.sea_deep = vec(*srgb(40, 52, 62)); s.sea_scatter = vec(*srgb(70, 82, 90)); s.wave_amp = 1.5
    rough_materials(s)


def mix(a, b, f):
    return np.asarray(a, float) * (1 - f) + np.asarray(b, float) * f


def harbour_wall(s, wet=0.0):
    """The quay's wall over the sea: its coping to sit on, cobbles behind, a mooring ring, a bollard, a lamp post."""
    wall = os.path.join(ASSETS, 'quay_wall.tri')
    if not os.path.exists(wall):
        S6.stone_wall(wall, -9.0, 9.0, 0.5, step=0.02)
    s.mesh(wall, T(0, WALL_TOP - 0.5, 0.3), smooth_deg=60, spec=0.06 + 0.3 * wet, shin=12)
    s.box('quay', 'r_stone_dark', (0, WALL_TOP - 3.0, -0.02), (9.0, 2.75, 0.3), rnd=0.02)             # the wall down to the water
    for i in range(12):
        s.box('coping', 'r_stone', (-8.25 + i * 1.5, WALL_TOP - 0.05, 0.0), (0.735, 0.06, 0.37), rnd=0.035)
    s.box('quay_floor', 'r_stone_dark', (0, WALL_TOP - 0.55, 5.3), (9.0, 0.05, 5.0), rnd=0.01)
    for i in range(-3, 4):
        for j in range(4):
            s.box('quay_flags', 'r_stone', (i * 1.21 + 0.6 * (j % 2), WALL_TOP - 0.5, 0.9 + j * 0.62), (0.57, 0.012, 0.28), rnd=0.02)
    with s.push(T(2.6, WALL_TOP - 0.5, 1.0)):
        s.rcone('bollard', 'r_black', (0, 0, 0), (0, 0.42, 0), 0.13, 0.1, k=0.02)
        s.ellipsoid('bollard', 'r_black', (0, 0.46, 0), (0.17, 0.07, 0.17), k=0.02)
    s.torus('ring', 'r_steel', (-2.2, WALL_TOP - 0.3, 0.33), 0.09, 0.014, rot=Rx(90))


def zoe_face(*parts):
    """Zoe's face between her expressions (models3.ZOE_EXPR): (name or dict, weight) pairs, each setting taken from her
    resting face by that weight, so that a blink goes into crossed eyes into a laugh without a jump."""
    out = dict(M3.ZOE_POSE)
    for e, w in parts:
        e = M3.ZOE_EXPR[e] if isinstance(e, str) else e
        for k, v in e.items():
            base = M3.ZOE_POSE.get(k, 0.0)
            if isinstance(v, (tuple, list)):
                out[k] = tuple(o + (x - b0) * w for o, x, b0 in zip(out.get(k, base), v, base))
            else:
                out[k] = out.get(k, base) + (v - base) * w
    return out


def zoe_sitting(s, pose=None, arms=None, swing=(0.0, 0.0)):
    """Zoe (FACES: models3's head and bust, the red one-piece suit of the game's opening film) sitting on a wall's edge: the
    origin her seat's place on its top, facing +z, her legs over the edge (swing: each shin's, degrees). arms: zoe_bust's;
    one left out rests its hand on the wall beside her. Returns her head's, her nose's tip's and her hands' places (world)."""
    p = dict(M3.ZOE_POSE)
    if pose:
        p.update(pose)
    for side, key, sw in ((-1, 'l', swing[0]), (1, 'r', swing[1])):
        hipp = vec(side * 0.07, 0.075, 0.0); knee = vec(side * 0.085, 0.06, 0.3)
        a = math.radians(sw)
        ank = knee + vec(0, -0.34 * math.cos(a), 0.34 * math.sin(a) + 0.01)
        lg = 'zo_leg_' + key
        s.rcone(lg, 'zo_suit', hipp, knee, 0.07, 0.056, k=0.03)
        s.rcone(lg, 'zo_suit', knee, ank, 0.056, 0.044, k=0.03)
        s.rcone('zo_boot_' + key, 'zo_boot', ank + vec(0, -0.03, -0.01), ank + vec(0, -0.045, 0.1), 0.043, 0.04, k=0.02)
    s.ellipsoid('zo_seat', 'zo_suit', (0, 0.085, -0.01), (0.13, 0.09, 0.112))
    sy = 0.40
    rest = {}
    for side, key in ((-1, 'l'), (1, 'r')):
        rest[key] = (vec(side * 0.21, -sy + 0.03, 0.05), vec(side * 0.25, -0.1, 1.0), vec(0, -1, 0), 0.25, 0.4, 0.3)
    rest.update(arms or {})
    out = {}
    with s.push(T(0, sy, 0) @ T(0, -0.3, 0) @ Rx(p['lean']) @ Rz(p['tip']) @ T(0, 0.3, 0)):
        out['head'] = M3.zoe_bust(s, p, arms=rest)
        with s.push(T(0, 0.04, 0.0) @ Ry(p['head_yaw']) @ Rx(p['head_pitch']) @ Rz(p['head_roll']) @ T(0, 0.19, 0.012)):
            out['nose'] = s.world(M3.ZOE_NOSE)
            out['up'] = s.world((0, 1, 0)) - s.world((0, 0, 0))
    return out


def couple(s, tw=None, zo=None, oil=1.0, zo_arms=None, zo_swing=(0.0, 0.0)):
    """The two of them sitting on the coping, their legs over the sea (toward -z). Returns their heads' and hands' places."""
    everyday(s)
    with s.push(T(TW_SEAT, WALL_TOP, -0.08) @ Ry(180)):
        a = twinsen_sitting(s, tw)
    with s.push(T(ZO_SEAT, WALL_TOP + 0.005, -0.1) @ Ry(180)):
        b = zoe_sitting(s, zo, zo_arms, zo_swing)
    if oil > 0:           # (nobody has oil as a black spot: her spanner lies on the coping by her)
        with s.push(T(ZO_SEAT + 0.42, WALL_TOP + 0.012, 0.05) @ Ry(25) @ Rx(90)):
            M6.spanner(s, 'spanner_wall', 0.26)
    return a, b


def talk_nod(u, a, b):
    """A head's small movement while its owner speaks (a .. b seconds): seen from behind, it is all that shows."""
    if a - 0.1 < u < b + 0.2:
        w = keys(u, [(a - 0.1, 0.0), (a + 0.25, 1.0), (b - 0.1, 1.0), (b + 0.2, 0.0)])
        return w * (2.6 * math.sin((u - a) * 7.3) + 1.6 * math.sin((u - a) * 11.9 + 1.0))
    return 0.0


def wall_frame(s, u, L):
    t = s.time
    late = keys(t, [(38.64, 0.0), (48.0, 0.12), (54.7, 0.8)])
    sunset(s, late)
    harbour_wall(s)
    zt, tt = (40.6 - 38.64, 43.3 - 38.64), (45.4 - 38.64, 47.6 - 38.64)
    zy = keys(u, [(0.0, 0.0), (zt[0] - 0.5, 0.0), (zt[0] + 0.2, -42.0), (zt[1], -38.0), (zt[1] + 1.0, -6.0), (tt[0] + 0.5, -30.0), (L, -34.0)])
    ty = keys(u, [(0.0, 0.0), (zt[0], 4.0), (zt[0] + 0.8, 34.0), (zt[1] + 0.6, 30.0), (zt[1] + 1.5, 4.0), (tt[0] - 0.3, 6.0), (tt[0] + 0.3, 40.0), (L, 36.0)])
    point = keys(u, [(zt[0] + 0.6, 0.0), (zt[0] + 1.1, 1.0), (zt[1] - 0.4, 1.0), (zt[1] + 0.3, 0.0)])
    zo = dict(head_yaw=-zy, head_pitch=talk_nod(u, *zt), lean=-2.0, hair_sway=2.5 * math.sin(u * 1.1))
    arms = None
    if point > 0:         # (her outer hand: out to sea)
        arms = dict(l=(lerp(vec(-0.21, -0.37, 0.05), vec(-0.27, -0.02, 0.36), point), vec(-0.2, 0.25, 1), vec(0, -1, 0), (0.0, 0.85, 0.9, 0.9), 0.1, 0.8))
    tw = dict(head_yaw=-ty, head_pitch=talk_nod(u, *tt) + 2, leg_l=14 * math.sin(u * 1.9), leg_r=14 * math.sin(u * 1.9 + 2.2), lean=-3.0,
              tail_sway=3 * math.sin(u * 1.3))
    couple(s, tw, zo, zo_arms=arms, zo_swing=(10 * math.sin(u * 1.5 + 1.0), 10 * math.sin(u * 1.5 + 3.4)))
    e = spline(u, [(0.0, vec(0.5, WALL_TOP + 1.15, 4.6)), (L, vec(0.25, WALL_TOP + 0.85, 3.1))])
    s.look(e, vec(0.0, WALL_TOP + 0.42, 0.0), 36)
    s.post = dict(glow=0.45, t=t)


def zoe_frame(s, u, L):
    t = s.time
    late = keys(t, [(38.64, 0.0), (48.0, 0.12), (54.7, 0.8)])
    sunset(s, late)
    harbour_wall(s)
    zt = (50.2 - 48.0, 52.6 - 48.0)
    look_up = keys(u, [(5.2, 0.0), (6.2, 1.0)])
    zo = dict(head_yaw=keys(u, [(0.0, 62.0), (zt[1] + 0.4, 64.0), (zt[1] + 1.4, 8.0)]), head_pitch=talk_nod(u, *zt) - 10 * look_up, lean=-2.0)
    tw = dict(head_yaw=keys(u, [(0.0, -62.0), (zt[1] + 0.6, -62.0), (zt[1] + 1.6, -6.0)]), head_pitch=2 - 9 * look_up, smile=keys(u, [(0.0, 0.5), (zt[1], 0.6), (zt[1] + 1.2, 0.1)]),
              lids=0.12 + 0.88 * M2.blink(u, 1.6) + 0.88 * M2.blink(u, 4.3), leg_l=12 * math.sin(u * 1.9), leg_r=12 * math.sin(u * 1.9 + 2.2), lean=-3.0)
    couple(s, tw, zo)
    # over her shoulder onto him: she talks, he listens; her mouth is never seen
    e = spline(u, [(0.0, vec(ZO_SEAT + 0.86, WALL_TOP + 0.66, -1.0)), (L, vec(ZO_SEAT + 0.8, WALL_TOP + 0.64, -0.9))])
    s.look(e, vec(-0.36, WALL_TOP + 0.52, -0.1), 36)
    s.post = dict(glow=0.45, t=t)


DROP_LANDS = 55.18 - shot_start('drop') / FPS


def drop_frame(s, u, L):
    """She looks up; the first drop lands on her nose; a slow blink; she looks at it, cross-eyed; a small laugh. He turns to
    her and grins. Anticipation (the look up), the action (the drop), the reaction held longest."""
    t = s.time
    sunset(s, 0.85)
    harbour_wall(s)
    D = DROP_LANDS
    sky = keys(u, [(0.0, 0.75), (0.3, 1.0), (D + 0.05, 1.0), (D + 0.2, 0.0)])
    blink = keys(u, [(D, 0.0), (D + 0.07, 1.0), (D + 0.42, 1.0), (D + 0.68, 0.0)])            # shut at once, open slowly
    cross = keys(u, [(D + 0.48, 0.0), (D + 0.75, 1.0), (D + 1.2, 1.0), (D + 1.5, 0.0)])
    laugh = keys(u, [(D + 1.2, 0.0), (D + 1.55, 1.0), (L, 0.9)])
    zo = zoe_face(('sky', sky), ('drop_blink', blink), ('cross_eyed', cross), ('laugh', laugh))
    zo['drop'] = keys(u, [(D, 0.0), (D + 0.05, 1.0), (D + 1.3, 1.0), (D + 1.9, 0.75)])
    zo['splash'] = keys(u, [(D, 0.0), (D + 0.3, 1.0)]) if D <= u < D + 0.3 else 0.0
    flinch = keys(u, [(D, 0.0), (D + 0.07, 1.0), (D + 0.4, 0.0)])
    shake = laugh * 2.5 * math.sin((u - D - 1.3) * 21.0)                                        # the laugh in her shoulders
    zo.update(head_yaw=-16.0 + 5 * laugh, head_pitch=zo['head_pitch'] + 6 * flinch + shake, lean=-2.0 + 0.4 * shake,
              hair_sway=3 * laugh * math.sin(u * 9.0), hair_nod=4 * flinch)
    turn = keys(u, [(D + 0.3, 0.0), (D + 1.0, 1.0)])
    tw = dict(head_yaw=6.0 - 44 * turn, head_pitch=-12.0 + 12 * turn, lean=-3.0, gaze=(0.0, 0.4 * (1 - turn)), smile=0.15 + 0.75 * keys(u, [(D + 0.9, 0.0), (D + 1.5, 1.0)]),
              lids=0.12 + 0.88 * M2.blink(u, D + 0.75))
    a, b = couple(s, tw, zo)
    if u < D:             # the drop coming down: long, as a film's rain
        y = (D - u) * 4.2
        s.ellipsoid('drop', 'r_drop', b['nose'] + vec(0, y + 0.012, 0), (0.005, 0.016, 0.005))
    e = spline(u, [(0.0, b['head'] + vec(0.40, -0.03, -1.0)), (L, b['head'] + vec(0.34, -0.01, -0.9))])
    s.look(e, b['head'] + vec(-0.2, -0.02, 0), 38)
    s.post = dict(glow=0.4, t=t, rain=keys(u, [(D + 0.9, 0.0), (L, 0.35)]))


# ---------------------------------------------------------------- 7. days of rain
def rain_frame(s, u, L):
    sunset(s, 1.0, rain=1.0)
    harbour_wall(s, wet=1.0)
    with s.push(T(ZO_SEAT + 0.42, WALL_TOP + 0.012, 0.05) @ Ry(25) @ Rx(90)):       # her spanner, left behind
        M6.spanner(s, 'spanner_wall', 0.26)
    e = spline(u, [(0.0, vec(0.25, WALL_TOP + 0.85, 3.1)), (L, vec(0.35, WALL_TOP + 0.95, 3.5))])
    s.look(e, vec(0.0, WALL_TOP + 0.42, 0.0), 36)
    s.post = dict(glow=0.2, t=s.time, rain=1.0)


def grey_day(s, night=0.0):
    s.sea = 0
    s.set_night(cover=1.0, scale=0.8, speed=0.03, cloud_dark=tuple(vec(*srgb(60, 66, 76)) * (1 - 0.9 * night)), cloud_lit=tuple(vec(*srgb(130, 136, 146)) * (1 - 0.9 * night)),
                town_glow=srgb(20, 22, 26), stars=0.0)
    k = 1 - 0.93 * night
    s.zenith = vec(*srgb(86, 94, 106)) * k; s.horizon = vec(*srgb(128, 134, 142)) * k; s.fog_col = vec(*srgb(120, 126, 134)) * k; s.fog_density = 0.03
    s.sun_dir = unit(vec(0.2, 0.9, 0.5)); s.sun_col = vec(0.75, 0.8, 0.9) * k
    s.exposure = 0.9
    rough_materials(s)


DRIP_EVERY = 0.41          # the harp's notes
BUCKETS = ((4.1, 1.5), (4.75, 2.25), (5.15, 1.2))


def buckets_frame(s, u, L):
    t = s.time
    grey_day(s, 0.35)
    bk = []
    drops = []
    for k, (x, z) in enumerate(BUCKETS):
        ph = ((t - 73.98) / DRIP_EVERY - k / 3.0) / 1.0          # each bucket takes every third note
        f = (ph / 3.0) % 1.0 * 3.0 * DRIP_EVERY                    # seconds since its last note
        fill = 0.45 + 0.12 * k + 0.02 * u
        bk.append((x, z, fill, min(1.0, f / 0.5) if f < 0.5 else 0.0))
        fall = 3.0 * DRIP_EVERY - f                                 # seconds until the next lands
        if fall < 0.5:
            drops.append((x, 0.03 + 0.21 * fill + 0.5 * 9.0 * fall * fall * 0.35 + fall * 1.2, z))
    S6.carport(s, ASSETS, lit_window=0.0, gloves=False, buckets=bk, t=t)
    for d in drops:
        s.ellipsoid('drips', 'r_drop', d, (0.008, 0.022, 0.008))
    e = spline(u, [(0.0, vec(3.6, 0.5, 3.3)), (L, vec(3.9, 0.55, 3.0))])
    s.look(e, vec(4.75, 0.32, 1.55), 42)
    s.post = dict(glow=0.3, t=t, rain=0.9)


LIGHT_OUT = 84.02 - shot_start('home') / FPS


def home_frame(s, u, L):
    t = s.time
    grey_day(s, 1.0)
    lit = 1.0 if u < LIGHT_OUT else 0.0
    S6.carport(s, ASSETS, lit_window=lit, gloves=False, t=t)
    e = spline(u, [(0.0, vec(-3.4, 1.7, 6.2)), (L, vec(-3.0, 1.6, 5.6))])
    s.look(e, vec(-0.4, 1.35, 0.0), 40)
    s.post = dict(glow=0.6 if lit else 0.3, t=t, rain=1.0)


# ---------------------------------------------------------------- 7. the bed
STEER = 88.3 - shot_start('bed') / FPS            # his hands start to steer
GROWL = 90.42 - shot_start('bed') / FPS           # the engine


def bedroom(s):
    """His bedroom as the game has it (scene 0 after the dream): blue leaf wallpaper over wood, terracotta tiles, the bed with
    its teal duvet and two cream pillows, a candle on the bedside table. By night: the moon through the window."""
    rough_materials(s)
    s.box('room_floor', 'r_tile', (0, -0.05, 1.5), (4, 0.05, 3))
    s.box('room_wall', 'r_paper', (0, 1.5, -0.75), (4, 1.5, 0.05))
    s.box('room_wall', 'r_paper', (-2.1, 1.5, 1.5), (0.05, 1.5, 3))
    s.box('room_trim', 'r_wood', (0, 0.12, -0.69), (4, 0.12, 0.02), rnd=0.01)
    s.box('room_trim', 'r_wood', (0, 0.95, -0.69), (4, 0.04, 0.02), rnd=0.01)
    for i in range(14):                                           # the paper's leaves
        for j in range(4):
            s.ellipsoid('room_leaves', 'r_cap', (-2.0 + i * 0.3 + 0.15 * (j % 2), 1.15 + j * 0.3, -0.7), (0.05, 0.085, 0.01), rot=Rz(25 if (i + j) % 2 else -25))
    # the bed: along x, its head at -x
    s.box('bed', 'r_wood_dark', (0, 0.2, 0), (1.12, 0.2, 0.52), rnd=0.03)
    s.box('bed', 'r_wood', (-1.14, 0.42, 0), (0.05, 0.42, 0.56), rnd=0.03)
    s.box('bed', 'r_wood', (1.14, 0.3, 0), (0.05, 0.3, 0.56), rnd=0.03)
    s.box('mattress', 'r_white', (0, 0.44, 0), (1.07, 0.07, 0.48), rnd=0.05)
    s.ellipsoid('pillow', 'r_pillow', (-0.76, 0.56, 0.0), (0.27, 0.08, 0.4), k=0.03)
    # the bedside table, the candle (out), the wall's window light on the floor comes from the moon
    s.box('table', 'r_wood', (-1.62, 0.3, 0.1), (0.25, 0.3, 0.25), rnd=0.02)
    s.cyl('candle', 'r_brass', (-1.62, 0.6, 0.1), (-1.62, 0.615, 0.1), 0.07, rnd=0.004)
    s.cyl('candle', 'r_wax', (-1.62, 0.61, 0.1), (-1.62, 0.74, 0.1), 0.022, rnd=0.004)
    s.capsule('candle', 'r_black', (-1.62, 0.74, 0.1), (-1.62, 0.76, 0.1), 0.003)


LYING = np.array([[0.0, -1.0, 0.0, 0.0], [0.0, 0.0, 1.0, 0.0], [-1.0, 0.0, 0.0, 0.0], [0.0, 0.0, 0.0, 1.0]])     # his head toward -x, his face up


BED_SUN = unit(vec(0.3, 0.34, 0.9))          # the moon, through the window onto his pillow


def bed_frame(s, u, L):
    """The house's light is out: the moon through the window, on his face and the pillow, its panes' shape over the bed. He
    sleeps in his blue striped pyjamas and the nightcap (FACES: twinsen_bust), smiling a little; his hands come up off the
    duvet and steer. The film's last picture."""
    t = s.time
    s.sea = 0
    s.set_night(cover=0.0)
    s.zenith = vec(0.002, 0.003, 0.006); s.horizon = vec(0.002, 0.003, 0.006); s.fog_density = 0.0
    s.sun_dir = BED_SUN; s.sun_col = vec(0.86, 0.94, 1.15)
    s.night['amb_add'] = (0.006, 0.007, 0.011)
    s.exposure = 1.0
    bedroom(s)
    # the window wall, behind the camera: the moon comes in by its opening only
    wx, wy, wz, ww, wh = 0.72, 2.12, 3.3, 0.72, 0.7
    s.box('win_wall', 'r_paper', (wx - ww - 3.0, 2.0, wz), (3.0, 3.0, 0.08), rnd=0.0)
    s.box('win_wall', 'r_paper', (wx + ww + 3.0, 2.0, wz), (3.0, 3.0, 0.08), rnd=0.0)
    s.box('win_wall', 'r_paper', (wx, wy + wh + 2.0, wz), (ww, 2.0, 0.08), rnd=0.0)
    s.box('win_wall', 'r_paper', (wx, wy - wh - 2.0, wz), (ww, 2.0, 0.08), rnd=0.0)
    s.box('win_bars', 'r_wood_dark', (wx + 0.2, wy, wz), (0.03, wh, 0.03), rnd=0.0)
    s.box('win_bars', 'r_wood_dark', (wx, wy + 0.38, wz), (ww, 0.03, 0.03), rnd=0.0)
    s.box('room_roof', 'r_paper', (0, 3.05, 1.5), (4, 0.05, 3), rnd=0.0)
    steer = keys(u, [(STEER - 0.5, 0.0), (STEER + 0.4, 1.0)])
    hard = keys(u, [(GROWL - 0.15, 0.0), (GROWL + 0.1, 1.0)])
    turn = math.radians(steer * (26 * math.sin((u - STEER) * 3.1) + 18 * hard * math.sin((u - STEER) * 9.0)))
    twitch = keys(u, [(1.6, 0.0), (1.8, 1.0), (2.2, 0.0)])                 # (a finger, before)
    breath = math.sin(u * 1.6)
    pose = dict(lids=1.0, smile=0.35 + 0.4 * steer, cheeks=0.3 + 0.4 * steer, head_yaw=-24 + 5 * steer * math.sin((u - STEER) * 3.1), head_pitch=4.0, head_roll=-4.0,
                brow_up=0.15 * steer, mouth_open=0.0)
    wc = vec(0, -0.31, 0.37)                                               # the wheel he dreams, over his chest
    arms = {}
    for side, key in ((-1, 'l'), (1, 'r')):
        rest = vec(side * 0.1, -0.27, 0.185 + 0.006 * breath)
        grip = wc + vec(side * 0.15 * math.cos(turn), side * 0.15 * math.sin(turn) * 0.9, 0.0)
        hand = rest + (grip - rest) * steer
        fw = unit(vec(-side * 0.5, 0.75 - 0.5 * steer, 0.25 + 0.75 * steer))
        pn = unit(vec(-side * 0.6 * steer, -0.3 * steer, -1 + 0.5 * steer))
        arms[key] = (hand, fw, pn, 0.3 + 0.55 * steer + (0.3 * twitch if side > 0 else 0), 0.25, 0.3 + 0.5 * steer)
    with s.push(T(-0.40, 0.655 + 0.004 * breath, 0.0) @ LYING @ Rx(-7)):
        head = M3.twinsen_bust(s, pose, dress='pyjamas', arms=arms)
    # the duvet: over him to his chest, rising and falling; his arms on it
    s.box('duvet', 'r_teal', (0.44, 0.585 + 0.004 * breath, 0.0), (0.68, 0.085, 0.5), rnd=0.07)
    s.ellipsoid('duvet', 'r_teal', (0.46, 0.66 + 0.006 * breath, 0.0), (0.6, 0.15, 0.27), k=0.08)
    s.ellipsoid('duvet', 'r_teal', (0.95, 0.7, 0.0), (0.13, 0.17, 0.2), k=0.08)                         # his feet
    s.capsule('duvet', 'r_white', (-0.215, 0.70, -0.42), (-0.215, 0.695, 0.42), 0.024, k=0.03)            # the sheet turned back over it
    e = spline(u, [(0.0, head + vec(1.25, 0.95, 1.5)), (STEER - 0.3, head + vec(0.95, 0.62, 1.05)), (L, head + vec(0.9, 0.58, 1.0))])
    s.look(e, spline(u, [(0.0, head + vec(0.12, 0.02, 0.0)), (L, head + vec(0.2, 0.08, 0.0))]), 36)
    s.post = dict(glow=0.3, t=t)


def _twinsen_standing(s, pose):
    with s.push(T(0, M.HIP_H, 0)):
        return M.twinsen(s, pose, sitting=False, head=tw_head)



# ---------------------------------------------------------------- the frames
def frame(i, size=(640, 400), ss=2):
    name, k, n = shot_of(i)
    u, L = k / FPS, n / FPS
    s = dark_scene(size, ss)
    s.time = i / FPS
    s.shot = name
    BUILD[name](s, u, L)
    return s


BUILD = dict(title=title_frame, glide=glide_frame, tavern=tavern_frame, tim=tim_frame, raph=raph_frame, wall=wall_frame, zoe=zoe_frame, drop=drop_frame,
             shop=shop_frame, hand=hand_frame, glasses=glasses_frame, rain=rain_frame, buckets=buckets_frame, home=home_frame, bed=bed_frame)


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
        if name in SMOOTH_SHADOW:
            env['FERRYFILM_SMOOTH_SHADOW'] = '1'    # (render.c: a lamp's shadows by its own size; no rings round a lamp in its shade)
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


def _clouds(name):
    def draw(u, L, size, ss):
        import clouds6
        return clouds6.shot(name, u, size)
    return draw


DRAWN = {n: _clouds(n) for n in ('above', 'try', 'back')}
SMOOTH_SHADOW = ('shop', 'hand', 'glasses')         # (the title and the glide are as they were made)


def table():
    rows = []
    for k, (name, a, what) in enumerate(SHOTS):
        b = SHOTS[k + 1][1] if k + 1 < len(SHOTS) else TOTAL
        heard = ['%s: "%s"' % (who, w) for who, t, w in LINES.lines('English') if a <= round(t * FPS) < b]
        rows.append((name, a, b - 1, a / FPS, (b - a) / FPS, what, heard))
    return rows


# the frame that stands for each shot on the contact sheet
KEY = dict(title=100, glide=215, tavern=370, tim=455, raph=513, wall=650, zoe=765, drop=832, above=880, try_=925, back=965, shop=1020, hand=1058, glasses=1077,
           rain=1135, buckets=1195, home=1250, bed=1345)


def sheet(folder, out, cols=3):
    """The contact sheet: a still of every shot from a folder of frames, its name, its frames and its time under it."""
    from PIL import Image, ImageDraw
    rows = table()
    ims = [Image.open(os.path.join(folder, 'f%04d.png' % KEY[r[0] if r[0] != 'try' else 'try_'])).convert('RGB') for r in rows]
    w, h = ims[0].size
    if w < 480:
        w, h = w * 2, h * 2
    band = 30
    S = Image.new('RGB', (cols * w, ((len(ims) + cols - 1) // cols) * (h + band)), (16, 16, 20))
    d = ImageDraw.Draw(S)
    for k, (im, r) in enumerate(zip(ims, rows)):
        x, y = (k % cols) * w, (k // cols) * (h + band)
        S.paste(im.resize((w, h), Image.LANCZOS), (x, y))
        name, a, b, t0, dur = r[:5]
        d.text((x + 6, y + h + 3), '%d  %s   %.2f s - %.2f s   frames %d-%d   (still: frame %d)' % (k + 1, name, t0, t0 + dur, a, b, KEY[name if name != 'try' else 'try_']), fill=(235, 235, 215))
        d.text((x + 6, y + h + 15), SCENE_OF[name] + ('   FINISHED' if name in FINISHED else '   rough'), fill=(150, 200, 150) if name in FINISHED else (200, 170, 120))
    S.save(out)


FINISHED = ('title', 'glide', 'above', 'try', 'back', 'shop', 'hand', 'glasses')
FFMPEG = os.environ.get('OPENINGFILM_FFMPEG', 'E:/dump/TEMP/ferryfilm/venv/Lib/site-packages/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v9.0.2.exe')


def mp4(folder, wav, out, a=0, b=TOTAL - 1, scale=1):
    """Frames a .. b of a folder with their part of the sound, as an mp4 to look at (scale: the picture enlarged, pixels kept)."""
    cmd = [FFMPEG, '-v', 'error', '-y', '-framerate', str(FPS), '-start_number', str(a), '-i', os.path.join(folder, 'f%04d.png'),
           '-ss', '%.4f' % (a / FPS), '-t', '%.4f' % ((b - a + 1) / FPS), '-i', wav, '-frames:v', str(b - a + 1)]
    if scale != 1:
        cmd += ['-vf', 'scale=iw*%d:ih*%d:flags=neighbor' % (scale, scale)]
    cmd += ['-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-crf', '15', '-c:a', 'aac', '-b:a', '192k', out]
    subprocess.run(cmd, check=True)
    print('wrote', out)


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
    elif argv[0] == 'sheet':
        sheet(argv[1], argv[2], int(opt('--cols', '3')))
    elif argv[0] == 'mp4':
        a, b = (int(v) for v in opt('--only', '0-%d' % (TOTAL - 1)).split('-'))
        mp4(argv[1], argv[2], argv[3], a, b, int(opt('--scale', '1')))
    elif argv[0] == 'table':
        for name, a, b, t, d, what, heard in table():
            print('%-8s %4d-%4d  %5.2f s  %4.1f s  %s%s' % (name, a, b, t, d, what, ''.join('\n' + ' ' * 36 + h for h in heard)))
    else:
        print(__doc__)


if __name__ == '__main__':
    main(sys.argv[1:])
