"""The opening film, second version (INTROLB): a day on Citadel Island a year after the adventure, the storm that comes over
it, and the night the dream begins. The storyboard, every frame's scene, the animatic.

    film7.py still <frame> <out.png> [--size WxH] [--ss n]
    film7.py frames <out folder> [--only a-b] [--step n] [--size WxH] [--ss n] [--jobs n] [--redo]
    film7.py table                      the shot table (frames, seconds, what is heard)
    film7.py sheet <frames folder> <out.png>            a still of each shot, its time under it
    film7.py mp4 <frames folder> <sound.wav> <out.mp4> [--only a-b] [--scale n] [--step n]

15 frames a second, on the clock of the music (theme.py) and the talk (lines.py), which are as they were: 1364 frames.
The cloud and workshop shots are the first version's (film6.py), on the same frames; the rest is new. The renderer and the
people are the ferry films' (tools/FerryFilm/render); this film's own rooms and things are in sets7.py.
"""
import math
import os
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '..', 'FerryFilm', 'render'))
sys.path.insert(0, os.path.join(HERE, '..', 'FerryFilm'))
sys.path.insert(0, HERE)
os.environ.setdefault('OPENINGFILM_ASSETS', 'E:/dump/TEMP/films/intro2/assets')
os.environ.setdefault('OPENINGFILM_RENDER', 'E:/dump/TEMP/films/intro2/work/render.exe')
os.environ.setdefault('OPENINGFILM_WORK', 'E:/dump/TEMP/films/intro2/work')
from scenelib import *     # noqa: E402
import models as M         # noqa: E402
import models2 as M2       # noqa: E402
import models3 as M3       # noqa: E402
import models4 as M4       # noqa: E402
import models6 as M6       # noqa: E402
import sets6 as S6         # noqa: E402
import sets7 as S7         # noqa: E402
import models7 as M7       # noqa: E402
M7.install()               # Zoe with a waist, in every shot
import post6 as P6         # noqa: E402
import lines as LINES      # noqa: E402
import film6 as F6         # noqa: E402
from film6 import spline, recolour, mix, zoe_face   # noqa: E402

FPS = 15
ASSETS, RENDER, WORK = F6.ASSETS, F6.RENDER, F6.WORK
TOTAL = 1364

# the storyboard: (name, its first frame, what is seen)
SHOTS = [
    ('title', 0, 'Before dawn: the sea, Citadel Island far off, its lighthouse turning. The first sun (3.95 s) lights the name, standing over the water'),
    ('wall', 135, 'Inside the house, along the wall: the hero\'s picture, the medallion on its peg under a year\'s cobweb, the window'),
    ('polish', 204, 'Outside: Twinsen buffs his car\'s nose, pats it; its headlamp drops off'),
    ('creeper', 244, 'Zoe rolls out from under the car on her board, spanner in her hand, oil on her cheek; holds her hand out for the lamp'),
    ('tavern', 326, 'The town: the Tavern, whole, hauled off on a cart from behind the new start line'),
    ('tim', 410, 'Tim, the waiter, serves at a table where the Tavern stood: no walls, a car\'s wind takes the froth off the glass'),
    ('raph', 495, 'Twinsen and Zoe at the kerb: their heads go left and right after Raph\'s car, faster; his hands begin to steer'),
    ('quay', 580, 'Sunset on the harbour wall, the two of them from the front, the car behind them: she asks'),
    ('steer', 675, 'He answers, steering a wheel that isn\'t there, eyes shut, leaning into the bend, over the edge'),
    ('catch', 753, 'She hooks him back by his jumper without looking; then looks; he opens one eye'),
    ('drop', 820, 'A drop on his nose; he squints at it; another; he looks up'),
    ('above', 861, 'Above the clouds, by moonlight: a ship\'s lights come down toward the storm'),
    ('try', 891, 'They push into the cloud tops; lightning under them; they stop'),
    ('back', 951, 'The lights turn and climb away'),
    ('shop', 984, 'Far away: a dark workshop, one lamp, a long black car under a dust sheet'),
    ('hand', 1038, 'A gloved hand comes to rest on its wing'),
    ('glasses', 1065, 'Somebody tall, black against the barred window: his round glasses catch the lamp (71.7 s). No face'),
    ('rainhouse', 1110, 'Days of rain: the house, the car under its roof, two faces at the lit window'),
    ('window', 1163, 'At the window: he watches two drops race down the pane; she looks at him sideways'),
    ('lightout', 1228, 'The house at night in the rain; its window goes dark (84.0 s)'),
    ('bed', 1275, 'The bed by moonlight, a blue nightcap: his sleeping hands start to steer; an engine growls'),
]
SCENE_OF = dict(title='1 title', wall='2 home', polish='2 home', creeper='2 home', tavern='3 town', tim='3 town', raph='3 town',
                quay='4 harbour', steer='4 harbour', catch='4 harbour', drop='4 harbour', above='5 clouds', back='5 clouds',
                shop='6 workshop', hand='6 workshop', glasses='6 workshop', rainhouse='7 rain', window='7 rain', lightout='7 rain', bed='8 bed')
SCENE_OF['try'] = '5 clouds'
OLD = ('above', 'try', 'back', 'shop', 'hand', 'glasses')        # film6's, as they were
for _n in OLD:
    assert F6.shot_start(_n) == next(a for n, a, _ in SHOTS if n == _n), _n


def shot_of(i):
    for k, (name, a, _) in enumerate(SHOTS):
        b = SHOTS[k + 1][1] if k + 1 < len(SHOTS) else TOTAL
        if a <= i < b:
            return name, i - a, b - a
    return SHOTS[-1][0], TOTAL - 1 - SHOTS[-1][1], TOTAL - SHOTS[-1][1]


def shot_start(name):
    return next(a for n, a, _ in SHOTS if n == name)


def T0(name):
    """A shot's first second on the film's clock."""
    return shot_start(name) / FPS


def base_scene(size, ss):
    s = F6.dark_scene(size, ss)
    s.mat('r_glassdrop', (0.9, 1.0, 1.15), 0, 1, flags=GLOW)
    M4.materials(s); M3.zoe_materials(s); M3.bunny_materials(s); M.car_materials(s); S7.materials(s)
    # his jumper's marl: the game's flecks, nearer to one another here (at this size the full contrast reads as noise)
    for name, rgb in (('jumper_dark', (84, 76, 92)), ('jumper_light', (132, 122, 134)), ('jumper_pale', (154, 146, 150))):
        i = s.mat_ids.get(name)
        if i is not None:
            s.mats[i] = tuple(srgb(*rgb)) + tuple(s.mats[i][3:])
    return s


# ---------------------------------------------------------------- 1. the title
SNAP = 59 / FPS            # the first sun: the glockenspiel's note (3.95 s)
TITLE_K = 5.0              # the letters' size: the first word 5 m tall
TITLE_Y = 5.2


def island_matrix(cx, cz, turn):
    """Citadel Island (the game's own, in metres), its middle at (cx, cz), turned."""
    return T(cx, -0.03, cz) @ Ry(turn) @ Sc(0.001) @ T(-258.5 * 1000, 0, -295.0 * 1000)


LANTERN = vec(244.78, 10.6, 338.72)          # the lighthouse's lamp on the island (metres: lighthouse.py)
TITLE_ISLE = (-66.0, -150.0, 150.0)


def star_field(s, img, depth, amount, seed=11, n=900):
    """Stars on the sky only (the renderer's own also glitter in the sea, as noise): small, a few bright, twinkling."""
    if amount <= 0:
        return img
    rng = np.random.RandomState(seed)
    H, W = img.shape[:2]
    out = img.copy()
    sky = depth > 1e4
    k = W / 1920.0
    for j in range(n):
        az, el = rng.uniform(-1.2, 1.2), rng.uniform(0.01, 0.9)
        b = rng.uniform(0, 1) ** 4
        tw = 0.75 + 0.25 * math.sin(s.time * (3 + 5 * rng.uniform()) + j)
        d = vec(math.sin(az) * math.cos(el), math.sin(el), -math.cos(az) * math.cos(el))
        p = P6.project(s, s.eye + d * 1000.0)
        if p is None or not (2 <= p[0] < W - 3 and 2 <= p[1] < H - 3):
            continue
        x, y = int(p[0]), int(p[1])
        if not sky[y, x]:
            continue
        r = max(1, int(round((1.0 + 1.6 * b) * k)))
        yy, xx = np.mgrid[-r:r + 1, -r:r + 1]
        g = np.exp(-(xx ** 2 + yy ** 2) / (0.35 * r * r + 0.3)) * (0.25 + 0.9 * b) * tw * amount
        out[y - r:y + r + 1, x - r:x + r + 1] += g[..., None] * np.array([0.85, 0.9, 1.0])
    return out


def title_frame(s, u, L):
    """West over the sea before dawn, Citadel Island ahead and its lighthouse turning; the sun comes up behind us and its
    first light takes the letters standing over the water (the glockenspiel), then the island and the sea."""
    day = keys(u, [(SNAP - 0.9, 0.0), (SNAP, 0.5), (SNAP + 2.0, 1.0)])
    pre = keys(u, [(0.2, 0.0), (2.4, 1.0)])
    f = int(round((u - SNAP) * FPS))
    hit = 0.0 if u < SNAP else {0: 1.7, 1: 0.8, 2: 1.25}.get(f, 1.0)
    s.sea = 1
    s.set_night(cover=0.34, scale=0.8, speed=0.012, cloud_dark=tuple(mix(vec(*srgb(10, 14, 30)), vec(*srgb(96, 70, 110)), day) * pre),
                cloud_lit=tuple(mix(vec(*srgb(24, 30, 54)), vec(*srgb(255, 176, 120)), day) * pre), town_glow=(0, 0, 0), stars=0.0,
                amb_add=tuple(vec(0.004, 0.006, 0.012) * pre))
    s.zenith = mix(vec(*srgb(6, 10, 30)), vec(*srgb(40, 70, 140)), day) * pre
    s.horizon = mix(vec(*srgb(26, 36, 72)), vec(*srgb(240, 156, 120)), day) * pre
    s.fog_col = s.horizon; s.fog_density = 0.0012
    s.sun_dir = unit(vec(0.42, 0.10, 1.0)); s.sun_col = vec(3.4, 2.1, 1.0) * hit * keys(u, [(SNAP, 0.9), (SNAP + 1.5, 0.7)])
    s.sea_deep = mix(vec(*srgb(3, 8, 24)), vec(*srgb(14, 40, 90)), day) * max(pre, 0.05)
    s.sea_scatter = mix(vec(*srgb(8, 16, 40)), vec(*srgb(60, 90, 120)), day) * max(pre, 0.05)
    s.wave_amp = 0.6; s.exposure = 0.9
    a, w1, b, w2 = S6.title_meshes(ASSETS)
    k = TITLE_K
    flipz = np.diag([1.0, 1.0, -1.0, 1.0])
    s.mesh(a, T(-w1 * k / 2, TITLE_Y, 0.17 * k) @ Sc(k) @ flipz, smooth_deg=50, spec=0.9, shin=50)
    s.mesh(b, T(-w2 * k / 2 + 0.14 * k, TITLE_Y - 0.72 * k, 0.11 * k) @ Sc(k) @ flipz, smooth_deg=50, spec=0.7, shin=50)
    im = island_matrix(*TITLE_ISLE)
    s.mesh(os.path.join(ASSETS, 'citadel.tri'), im, flags=PRELIT, gain=0.04 * pre + 1.1 * day * (hit if hit else 0.0) ** 0.5)
    e = spline(u, [(0.0, vec(-7.0, 1.0, 66.0)), (SNAP, vec(-4.0, 1.4, 58.0)), (L, vec(1.0, 2.2, 42.0))])
    tg = spline(u, [(0.0, vec(-2.0, 5.6, 0.0)), (L, vec(1.0, 5.4, 0.0))])
    s.look(e, tg, 40)
    sp = []
    lamp = (im @ np.append(LANTERN * 1000.0, 1.0))[:3]
    turn = (u * 0.42) % 1.0                                    # the lighthouse's lamp comes round every 2.4 s
    flash = max(0.0, math.cos((turn - 0.5) * 2 * math.pi)) ** 14
    p = P6.project(s, lamp)
    lh = None if p is None else (p[0], p[1], (5.0 + 22.0 * flash) * s.w / 640, (0.25 + 0.75 * flash) * pre * (1 - 0.8 * day))
    if u >= SNAP:              # glints run along the letters with the light
        for j in range(5):
            ph = ((u - SNAP) * 0.45 + j * 0.21) % 1.0
            g = max(0.0, math.sin(ph * math.pi)) * keys(u, [(SNAP, 1.0), (SNAP + 2.5, 0.35)])
            p = P6.project(s, vec(-w1 * k / 2 + ph * w1 * k, TITLE_Y + k * (0.55 + 0.3 * math.sin(j * 2.1)), 0.2 * k))
            if p is not None:
                sp.append((p[0], p[1], 9.0 * s.w / 640, 0.8 * g))
    stars = pre * (1 - day) ** 2
    s.post = dict(glow=0.45 if hit else 0.3, t=u, sparkles=sp, over=lambda s_, img, dep: lamp_over(star_field(s_, img, dep, stars), lh))
    s.fade = keys(u, [(0.0, 0.0), (0.8, 1.0)])


def lamp_over(img, lh):
    return img if lh is None else P6.sparkle(img, lh[0], lh[1], lh[2], lh[3], col=(1.0, 0.9, 0.62))


# ---------------------------------------------------------------- the people
import film2 as F2         # noqa: E402  (the heads with their brows, the springs)

ZOE_LYING = np.array([[-1.0, 0, 0, 0], [0, 0, 1.0, 0], [0, 1.0, 0, 0], [0, 0, 0, 1.0]])     # her head toward +z, her face up


def blinks(t, seed, every=(2.4, 4.4)):
    r = np.random.RandomState(seed)
    at = np.cumsum(r.uniform(every[0], every[1], 60)) - r.uniform(0.5, 2.0)
    return max(M2.blink(t, a, 0.2) for a in at)


def live(p, t, seed, breath=0.1, sway=1.0, noblink=False):
    """A pose with what moves of itself: a breath, a little sway, a blink now and then."""
    p = dict(p)
    br = math.sin(2 * math.pi * t / 3.4 + seed)
    p['hunch'] = p.get('hunch', 0.0) + breath * br
    p['head_pitch'] = p.get('head_pitch', 0.0) + 1.0 * br + 0.6 * math.sin(t * 1.7 + seed * 2)
    p['head_yaw'] = p.get('head_yaw', 0.0) + 0.8 * sway * math.sin(t * 0.9 + seed)
    p['head_roll'] = p.get('head_roll', 0.0) + 0.7 * sway * math.sin(t * 0.7 + seed * 3)
    p['lean'] = p.get('lean', 0.0) + 0.8 * sway * math.sin(t * 0.83 + seed * 2)
    p['twist'] = p.get('twist', 0.0) + 1.2 * sway * math.sin(t * 0.61 + seed * 3)
    if not noblink:
        base = p.get('lids', 0.14)
        p['lids'] = min(1.0, base + (1 - base) * blinks(t, seed * 7 + 3))
    return p


def local(m, q, w=1.0):
    """A world point (w 1) or direction (w 0) in a frame."""
    return (np.linalg.inv(m) @ np.array([q[0], q[1], q[2], w]))[:3]


def hand_to(pose, key, m, at, fw, palm, curl=0.3, spread=0.3):
    """One of Twinsen's hands (key 'hand_l' / 'hand_r') to a world place, his hips' frame m."""
    pose[key] = local(m, at); pose[key + '_fw'] = unit(local(m, fw, 0.0)); pose[key + '_palm'] = unit(local(m, palm, 0.0))
    pose[key + '_curl'] = curl; pose[key + '_spread'] = spread


def twinsen(s, at, yaw, pose, sitting=False, outfit='everyday', hands=None):
    """Twinsen in his everyday clothes at a place (his feet, or his seat), turned yaw. hands: {'hand_l': (world place, fingers'
    way, palm's way, curl, spread)}."""
    p = dict(outfit=outfit); p.update(pose)
    m = T(*at) @ Ry(yaw) @ (np.eye(4) if sitting else T(0, M.HIP_H, 0))
    mb = m @ T(0, 0.06, 0) @ Rx(p.get('lean', 0.0)) @ Ry(p.get('twist', 0.0))
    for key, h in (hands or {}).items():
        hand_to(p, key, m, *h)
    with s.push(m):
        out = M.twinsen(s, p, sitting=sitting, head=F2.tw_head)
    return out


def talk(t, n, who=None):
    """How far a mouth is open at film time t for line n (1..14) -- the six languages' recordings' loudness, averaged, so that
    the one picture serves them all (talk7.py writes work/mouth.npy; without it, a plain flap over the English line's time)."""
    global _MOUTH
    if _MOUTH is None:
        p = os.path.join(WORK, 'mouth.npy')
        _MOUTH = np.load(p) if os.path.exists(p) else False
    if _MOUTH is not False:
        f = t * FPS
        i = int(f); x = f - i
        row = _MOUTH[n - 1]
        return float(row[min(i, len(row) - 1)] * (1 - x) + row[min(i + 1, len(row) - 1)] * x) if 0 <= i < len(row) else 0.0
    a, b = SPANS[n - 1]
    if not a <= t <= b:
        return 0.0
    return keys(t, [(a, 0.0), (a + 0.12, 1.0), (b - 0.15, 1.0), (b, 0.0)]) * (0.45 + 0.4 * math.sin(t * 19.0) * math.sin(t * 7.3 + n))


_MOUTH = None
SPANS = [(10.6, 14.4), (15.9, 19.2), (22.6, 25.9), (27.6, 28.9), (30.0, 31.4), (33.4, 37.3), (40.6, 43.3), (45.4, 47.6), (50.2, 52.6), (55.6, 58.4),
         (75.6, 77.3), (78.6, 79.8), (84.4, 85.5), (87.0, 88.1)]          # the English lines (talkmix's report)


def speaking(p, t, n, amount=1.0):
    """A face saying line n."""
    m = talk(t, n) * amount
    p['mouth_open'] = max(p.get('mouth_open', 0.0), 0.75 * m)
    p['mouth_wide'] = p.get('mouth_wide', 1.0) * (1 - 0.18 * m)
    return m


# ---------------------------------------------------------------- 2. home, the morning
def morning(s, inside=False):
    """A fine morning: the sun low and warm in the south-east (toward +z and +x of the house's wall), a blue sky."""
    s.night = None
    s.sea = 0
    s.zenith = vec(*srgb(70, 124, 210)); s.horizon = vec(*srgb(206, 216, 232)); s.fog_col = vec(*srgb(206, 216, 232)); s.fog_density = 0.002
    s.cloud_cover = 0.42; s.cloud_speed = 0.006
    s.sun_dir = unit(vec(0.55, 0.30, 1.0)); s.sun_col = vec(3.0, 2.55, 1.95)
    s.exposure = 0.56


CAR = vec(6.75, 0.2, 1.55)          # the car under the lean-to, its nose toward +x, up on four blocks
CAR_M = T(*CAR) @ Ry(90) @ Sc(0.001)
LAMP_NEAR = (CAR_M @ np.array([-205.0, 372.0, 560.0, 1.0]))[:3]


def car_tri():
    p = os.path.join(WORK, 'car2.tri')
    if not os.path.exists(p):
        M.car_mesh(os.path.join(ASSETS, 'buggy.tri'), p)
    return p


def head_lamp(s, m, name, lit=0.0):
    """One of the car's headlamps, m its frame (metres, its glass toward +z)."""
    with s.push(m):
        s.cyl(name, 'lamp_rim', (0, 0, -0.03), (0, 0, 0.012), 0.052, rnd=0.01)
        s.sphere(name, 'head_on' if lit > 0.5 else 'head_off', (0, 0, 0.0), 0.047)
        s.capsule(name + '_stalk', 'chrome', (0, 0, -0.03), (0, -0.02, -0.075), 0.012)


def the_car(s, cm=None, near_lamp=None, blocks=True):
    """Twinsen's car (the ferry films'), cm its frame; near_lamp: where its near headlamp is (a matrix in metres; None: in its place)."""
    cm = CAR_M if cm is None else cm
    M.car(s, car_tri(), cm)
    rot = cm @ Sc(1000.0)
    for j, q in enumerate(M4.HEADLAMPS):
        m = rot @ T(q[0] / 1000.0, q[1] / 1000.0, q[2] / 1000.0)
        if j == 0 and near_lamp is not None:
            m = near_lamp
            with s.push(rot):          # the socket it left: a dark hole, two wires
                s.cyl('lamp_socket', 'car_black', (q[0] / 1000.0, q[1] / 1000.0, q[2] / 1000.0 - 0.05), (q[0] / 1000.0, q[1] / 1000.0, q[2] / 1000.0 - 0.02), 0.03, rnd=0.004)
        head_lamp(s, m, 'car_lamp%d' % j)
    with s.push(rot):
        for q in M4.AMBERS:
            s.sphere('car_ambers', 'amber_off', (q[0] / 1000.0, q[1] / 1000.0, q[2] / 1000.0), 0.034)
        if blocks:
            for x, y, z, r, hw in M.CAR_WHEELS:
                for sx in (-1, 1):
                    s.box('car_blocks', 's7_wood', (sx * x, -r * 0 - 0.1, z), (0.11, 0.1, 0.13), rnd=0.012)
                    s.box('car_blocks', 's7_wood_dark', (sx * x, -0.1, z), (0.112, 0.004, 0.132), rnd=0.002)


def home(s, t, near_lamp=None, lit_window=0.0, buckets=None):
    """The house's wall and the lean-to beside it (sets6.carport, without its buggy), and the car on its blocks."""
    S6.carport(s, ASSETS, lit_window=lit_window, car=False, gloves=False, t=t, buckets=buckets)
    for k in [k for k in s.groups if k.startswith('creeper')]:          # (her board is where she is)
        del s.groups[k]
    the_car(s, near_lamp=near_lamp)


# the pictures on the house's wall: little scenes of their own, drawn once by the renderer and hung as sheets
def _render_scene(s, png):
    from PIL import Image
    scn = os.path.join(WORK, 'pic_%d.scn' % os.getpid())
    s.write(scn)
    subprocess.run([RENDER, scn, scn[:-4] + '.ppm', scn[:-4] + '.dep'], check=True)
    rgb = np.asarray(Image.open(scn[:-4] + '.ppm').convert('RGB'), float) / 255.0
    dep = np.fromfile(scn[:-4] + '.dep', np.float32).reshape(s.h, s.w)
    out = P6.post(s, rgb, dep, **s.post)
    Image.fromarray((np.clip(out, 0, 1) * 255 + 0.5).astype(np.uint8)).save(png)
    for f in (scn, scn[:-4] + '.ppm', scn[:-4] + '.dep'):
        os.remove(f)


def picture(name, size=(560, 700)):
    """A picture for the wall (made once, WORK/pic7_<name>.png): 'hero' -- the night he saved the world: Twinsen in the old
    blue tunic, the medallion held high and shining, hands and hats up all round him, fireworks; 'two' -- he and Zoe, cheek
    to cheek, the sea behind. Returns the png's path."""
    png = os.path.join(WORK, 'pic7_%s.png' % name)
    if os.path.exists(png):
        return png
    M7.SLIM = True              # (a year ago and more: she not yet expecting)
    s = base_scene(size, 2)
    if name == 'hero':
        s.set_night(cover=0.0, stars=1.0)
        s.zenith = vec(*srgb(10, 14, 50)); s.horizon = vec(*srgb(60, 40, 90)); s.fog_density = 0.0
        s.sun_dir = unit(vec(-0.4, 0.5, 0.8)); s.sun_col = vec(1.5, 1.3, 1.1)
        s.night['amb_add'] = (0.05, 0.05, 0.09)
        recolour(s, 'suit', srgb(60, 96, 196)); recolour(s, 'suit_white', srgb(226, 196, 90)); recolour(s, 'suit_dark', srgb(40, 60, 130))
        s.box('plinth', 's7_stone', (0, 0.25, 0), (0.4, 0.25, 0.4), rnd=0.03)
        med = vec(0.3, 1.86, 0.1)
        twinsen(s, (0, 0.5, 0), 8, dict(smile=0.9, mouth_open=0.5, brow_up=0.6, head_pitch=-10, lids=0.05, cheeks=0.7, foot_l=(-0.13, 0.0), foot_r=(0.13, 0.02)),
                outfit='suit', hands=dict(hand_r=(med + vec(0, -0.06, 0), vec(0, 1, 0), vec(0, 0, 1), 0.7, 0.2),
                                          hand_l=(vec(-0.3, 1.02, 0.1), vec(-0.5, -0.6, 0.3), vec(0, 0, 1), 0.9, 0.1)))
        s.mat('pic_gold', (2.6, 1.9, 0.5), 0, 1, flags=GLOW)
        s.cyl('pic_med', 'pic_gold', med + vec(0, 0.03, -0.01), med + vec(0, 0.03, 0.01), 0.06, rnd=0.004)
        s.lamp(med + vec(0, 0.05, 0.25), vec(2, 1.6, 0.7), radius=0.05, rng=0.7, shadow=False)
        # beside him, cheering: Zoe, her arms up; Tim, his tray forgotten in the air; lanterns on a line behind
        with s.push(T(-0.78, 0.0, 0.35) @ Ry(28)):
            M3.zoe_body(s, dict(zoe_face(('laugh', 0.8)), head_pitch=-22, head_yaw=10, lids=0.25, shut_curve=-0.5,
                                hand_l=vec(-0.24, 0.3, 0.12), hand_l_fw=vec(-0.2, 1, 0.1), hand_l_palm=vec(0.3, 0, 1), hand_l_spread=0.7, hand_l_curls=0.1,
                                hand_r=vec(0.22, 0.34, 0.14), hand_r_fw=vec(0.2, 1, 0.1), hand_r_palm=vec(-0.3, 0, 1), hand_r_spread=0.7, hand_r_curls=0.1))
        with s.push(T(0.86, 0.0, 0.3) @ Ry(-30)):
            M3.tim_body(s, dict(smile=0.9, mouth_open=0.5, lids=0.05, brow_up=0.7, head_pitch=-20, head_yaw=-8, tray_tip=6,
                                hand_r=vec(0.24, 0.3, 0.12), hand_r_fw=vec(0.2, 1, 0.1), hand_r_palm=vec(-0.3, 0, 1), hand_r_spread=0.7, hand_r_curls=0.1))
        s.box('pic_ground', 's7_stone_dark', (0, -0.05, 0), (6, 0.05, 6), rnd=0)
        for j in range(9):
            x = -2.4 + j * 0.6
            y = 2.55 + 0.12 * (x * 0.5) ** 2
            s.mat('pic_lan%d' % (j % 3), ((1.6, 0.6, 0.2), (1.5, 1.1, 0.25), (0.3, 0.9, 1.4))[j % 3], 0, 1, flags=GLOW)
            s.ellipsoid('lan%d' % j, 'pic_lan%d' % (j % 3), (x, y - 0.1, -1.2), (0.07, 0.09, 0.07))
            if j:
                s.capsule('lan_line', 's7_black', (x - 0.6, 2.55 + 0.12 * ((x - 0.6) * 0.5) ** 2, -1.2), (x, y, -1.2), 0.006)
        s.lamp(vec(-0.6, 1.9, 1.8), vec(1.5, 1.1, 0.7), radius=0.3, rng=3.5, shadow=False)
        s.lamp(vec(1.2, 1.5, 1.6), vec(0.5, 0.6, 1.0), radius=0.3, rng=3.0, shadow=False)
        for j, (fx, fy, col) in enumerate(((-1.5, 3.4, (1.7, 0.4, 0.3)), (1.7, 3.0, (0.4, 1.4, 0.6)), (0.9, 3.9, (1.5, 1.2, 0.3)), (-0.6, 4.2, (0.5, 0.8, 1.8)))):
            s.mat('pic_fw%d' % j, col, 0, 1, flags=GLOW)
            for k in range(22):
                a = k * 2 * math.pi / 22
                r = 0.5 + 0.12 * (k % 3)
                s.capsule('fw%d' % j, 'pic_fw%d' % j, (fx + 0.3 * r * math.cos(a), fy + 0.3 * r * math.sin(a), -5.0), (fx + r * math.cos(a), fy + r * math.sin(a) - 0.1 * r, -5.0), 0.016)
        s.look(vec(0.1, 1.2, 4.5), vec(0.03, 1.28, 0), 36)
        s.post = dict(glow=0.5, t=0.0, sparkles=[])
        s.exposure = 0.8
    else:
        morning(s); s.sea = 1
        s.sun_dir = unit(vec(0.3, 0.45, 1.0))
        s.box('g', 's7_stone', (0, 0.5, 0), (3, 0.5, 0.5))
        twinsen(s, (-0.17, 1.0, 0), 10, dict(smile=0.9, cheeks=0.8, head_roll=-9, lids=0.3, mouth_open=0.25, brow_up=0.3))
        with s.push(T(0.17, 1.0, 0) @ Ry(-10)):
            M3.zoe_body(s, dict(zoe_face(('smiling', 1.0)), head_roll=10, lids=0.4))
        s.look(vec(0.0, 2.05, 2.3), vec(0.0, 2.02, 0), 30)
        s.post = dict(glow=0.3, t=0.0)
    _render_scene(s, png)
    M7.SLIM = False
    return png


def picture_sheet(name, w, h):
    from PIL import Image
    tri = os.path.join(WORK, 'pic7_%s.tri' % name)
    if not os.path.exists(tri):
        im = np.asarray(Image.open(picture(name)).convert('RGB'), float) / 255.0
        S7.sheet_tri(tri, im, w, h)
    return tri


WALL_PEG = vec(2.28, 1.72, 0.0)


def wall_frame(s, u, L):
    """Along the wall of the house, in the morning sun through the windows behind us: the picture of the night he saved the
    world; he and Zoe; the medallion on its peg under a year's cobwebs, a spider letting itself down; the window."""
    t = s.time
    s.night = None; s.sea = 0
    s.zenith = vec(*srgb(150, 150, 165)); s.horizon = vec(*srgb(205, 185, 160)); s.fog_density = 0.0; s.cloud_cover = 0.0
    s.sun_dir = unit(vec(-0.42, 0.36, 1.0)); s.sun_col = vec(2.1, 1.75, 1.3)
    s.exposure = 0.62
    paper = S7.wallpaper(os.path.join(WORK, 'paper7.tri'))
    s.mesh(paper, T(2.0, 2.05, 0.0), spec=0.02, shin=6)
    # the wood below the paper: panels, a rail
    s.box('wains', 's7_wood', (2.0, 0.47, -0.02), (3.2, 0.48, 0.04), rnd=0.004)
    s.box('wains', 's7_wood_dark', (2.0, 0.96, 0.02), (3.2, 0.035, 0.035), rnd=0.012)
    for i in range(-2, 12):
        s.box('wains_p', 's7_wood_dark', (i * 0.55, 0.5, 0.022), (0.2, 0.3, 0.006), rnd=0.004)
    s.box('floor', 's7_tile', (2, -0.05, 2), (5, 0.05, 3))
    # (the sun comes in level and even: window bars' shadows on the paper drew with a rippled edge, so there are none)
    # the hero's picture, and the two of them
    s.mesh(picture_sheet('hero', 0.62, 0.775), T(0.1, 1.66, 0.03), flags=PRELIT, gain=1.0)
    S7.frame_rect(s, 'frame_a', (0.1, 1.66, 0.03), 0.62, 0.775)
    s.mesh(picture_sheet('two', 0.36, 0.45), T(1.22, 1.52, 0.03), flags=PRELIT, gain=1.0)
    S7.frame_rect(s, 'frame_b', (1.22, 1.52, 0.03), 0.36, 0.45, t=0.035, mat='s7_wood_red')
    # the medallion on its peg: cobwebs from the peg to the wall and the cord, the spider on her thread, dust
    px, py = WALL_PEG[0], WALL_PEG[1]
    M6.medallion(s, (px, py, 0.07), swing=1.5 * math.sin(t * 1.1))
    M6.cobweb(s, (px, py + 0.012, 0.13), (px - 0.24, py + 0.10, 0.012), (px - 0.07, py - 0.36, 0.03), name='web_a', strands=7)
    M6.cobweb(s, (px + 0.02, py - 0.01, 0.12), (px + 0.26, py + 0.07, 0.012), (px + 0.12, py - 0.26, 0.03), name='web_b', strands=6)
    drop = keys(u, [(1.2, 0.0), (3.6, 1.0)])
    S7.spider(s, (px + 0.17, py - 0.1 - 0.2 * drop, 0.11), legs=t * 6.0)
    # the window at the wall's end: the morning outside
    wx = 3.55
    s.box('win_glass', 's7_skyglow', (wx, 1.62, 0.0), (0.42, 0.5, 0.01), rnd=0)
    S7.frame_rect(s, 'win_frame', (wx, 1.62, 0.02), 0.84, 1.0, mat='s7_wood_dark', t=0.07, d=0.05)
    s.box('win_bar', 's7_wood_dark', (wx, 1.62, 0.02), (0.02, 0.5, 0.03), rnd=0.004)
    s.box('win_bar', 's7_wood_dark', (wx, 1.72, 0.02), (0.42, 0.02, 0.03), rnd=0.004)
    for sx in (-1, 1):                    # its curtains, tied back
        cx = wx + sx * 0.52
        s.rcone('curtain', 's7_cream', (cx, 2.2, 0.08), (cx + sx * 0.05, 1.55, 0.08), 0.12, 0.05, k=0.03)
        s.rcone('curtain', 's7_cream', (cx + sx * 0.05, 1.55, 0.08), (cx + sx * 0.02, 1.0, 0.08), 0.05, 0.11, k=0.03)
        s.torus('curtain_tie', 's7_red', (cx + sx * 0.05, 1.55, 0.08), 0.055, 0.014)
    s.capsule('curtain_rod', 's7_brass', (wx - 0.75, 2.24, 0.09), (wx + 0.75, 2.24, 0.09), 0.016)
    cam = [(0.0, vec(-0.55, 1.62, 1.75)), (1.6, vec(0.55, 1.6, 1.45)), (3.0, vec(1.75, 1.58, 0.92)), (L, vec(2.5, 1.58, 0.86))]
    tgt = [(0.0, vec(0.05, 1.64, 0.0)), (1.6, vec(0.75, 1.6, 0.0)), (3.0, vec(2.12, 1.56, 0.0)), (L, vec(2.42, 1.5, 0.0))]
    s.look(spline(u, cam), spline(u, tgt), 40)
    s.post = dict(glow=0.4, t=t)


PAT = 14.55               # (film time) his pat on the lamp
LAMP_GOES = 14.75         # it lets go
LAMP_LANDS = 15.15        # ... and lands
VOICE_BELOW = 15.9        # "Nothing to fix?" from under the car
LAMP_REST = vec(7.62, 0.052, 2.42)
ZOE_X = 6.80              # where she rolls out, between the wheels
TW_HOME = vec(7.28, 0.0, 2.62)
TW_POLISH = vec(7.22, 0.0, 2.2)
TW_CAUGHT = vec(7.08, 0.0, 3.02)


def lamp_matrix(t):
    """The near headlamp: in its place, wobbling after the pat, dropping, bouncing, rolling to rest on its rim."""
    if t < PAT:
        return None
    home_m = T(*LAMP_NEAR) @ Ry(90)
    if t < LAMP_GOES:
        w = (t - PAT) / (LAMP_GOES - PAT)
        return home_m @ Rx(16 * w * math.sin(w * 14.0) + 20 * w * w)
    u = t - LAMP_GOES
    fall = LAMP_LANDS - LAMP_GOES
    a = min(1.0, u / fall)
    pos = LAMP_NEAR + (LAMP_REST - LAMP_NEAR) * vec(a, 0, a) + vec(0, (LAMP_REST[1] - LAMP_NEAR[1]) * a * a, 0)
    spin = 250 * min(u, fall + 0.5)
    if u > fall:
        v = u - fall
        hop = 0.10 * abs(math.sin(v * 9.0)) * math.exp(-v * 4.0)
        roll = (1 - math.exp(-v * 3.0)) * 0.22
        pos = LAMP_REST + vec(roll * 0.6, hop, roll)
    return T(*pos) @ Ry(90 + 0.3 * spin) @ Rx(20 + spin * (1 if u < fall else math.exp(-(u - fall) * 3.0)) * 0.4 + 70 * min(1.0, max(0.0, u - fall) * 2))


def zoe_on_creeper(s, out, pose, arms=None):
    """Zoe on her back on her board, rolled out from under the car's near side by `out` metres (0: her head just under its
    flank), her head toward +z. Returns her head's and hands' places."""
    z0 = 0.9 + 0.68 * out
    with s.push(T(ZOE_X, 0, z0 + 0.66)):
        M6.creeper(s, name='zboard')
    p = dict(M3.ZOE_POSE); p.update(pose)
    with s.push(T(ZOE_X, 0.21, z0) @ ZOE_LYING):
        return M3.zoe_body(s, p)


def polish_frame(s, u, L):
    """He buffs the bonnet with a cloth, steps back to admire it, pats the lamp: it drops off. He looks at it; at the voice
    from under the car, down."""
    t = s.time
    morning(s)
    home(s, t, near_lamp=lamp_matrix(t))
    rub = keys(t, [(T0('polish'), 1.0), (14.0, 1.0), (14.3, 0.0)])
    pat = keys(t, [(14.25, 0.0), (PAT, 1.0), (PAT + 0.12, 0.6), (PAT + 0.3, 0.0)])
    shock = keys(t, [(LAMP_GOES, 0.0), (LAMP_GOES + 0.15, 1.0)])
    down = keys(t, [(VOICE_BELOW, 0.0), (VOICE_BELOW + 0.3, 1.0)])
    proud = keys(t, [(13.9, 0.0), (14.3, 1.0), (LAMP_GOES, 1.0), (LAMP_GOES + 0.1, 0.0)])
    lamp_now = lamp_matrix(t)
    lp = LAMP_NEAR if lamp_now is None else lamp_now[:3, 3]
    at = TW_POLISH; yaw = 180 - 30
    m = T(*at) @ Ry(yaw) @ T(0, M.HIP_H, 0)
    look = local(m, lp)            # the lamp, as he sees it
    gy = math.degrees(math.atan2(look[0], look[2])); gp = -math.degrees(math.atan2(look[1] - 0.6, math.hypot(look[0], look[2])))
    pose = dict(lean=16 * rub + 3 * math.sin(t * 9.0) * rub - 4 * proud + 5 * shock + 14 * pat, twist=-10 * rub + 14 * pat,
                head_yaw=keys(t, [(13.6, 12.0), (14.0, 8.0), (14.3, -22.0), (PAT, 10.0)]) * (1 - shock) + shock * gy * 0.8 * (1 - down) + down * 30,
                head_pitch=22 * rub + 2 * proud + shock * (gp * 0.7) * (1 - down) + 34 * down,
                smile=0.5 + 0.4 * proud - 1.1 * shock, mouth_open=0.3 * shock * (1 - down), brow_up=0.4 * proud + 0.9 * shock, lids=0.2 - 0.2 * shock,
                eye_big=1.0 + 0.12 * shock, hunch=1.5 * shock, tail_lift=0.5 * shock * (1 - down))
    cloth = vec(7.02, 0.71, 1.84) + vec(0.09 * math.sin(t * 9.0), 0.0, 0.05 * math.cos(t * 9.0))
    hip_r = at + vec(-0.16, 0.56, -0.06)
    rh = mix(hip_r, cloth, rub)
    hands = dict(hand_r=(rh, vec(-0.2, -0.3, -1) if rub > 0.5 else vec(0.3, -1, -0.2), vec(0, -1, 0) if rub > 0.5 else vec(-1, 0, 0.2), 0.25 + 0.4 * (1 - rub), 0.3))
    lh_rest = at + vec(0.22, 0.56, -0.02)
    lh = mix(lh_rest, LAMP_NEAR + vec(0.0, 0.075, 0.03), pat) + vec(0, 0.12 * shock, 0.1 * shock)
    hands['hand_l'] = (lh, vec(0.4, -0.5, -1), vec(0, -1, 0.1), 0.2, 0.4)
    twinsen(s, at, yaw, live(pose, t, 1, noblink=shock > 0.1), hands=hands)
    if rub > 0.02:
        s.ellipsoid('cloth', 'rag', rh + vec(0, -0.03, 0), (0.09, 0.02, 0.07), k=0.02)
    e = spline(u, [(0.0, vec(9.9, 1.05, 3.2)), (L, vec(9.7, 1.0, 3.1))])
    s.look(e, spline(u, [(0.0, vec(7.2, 1.0, 1.95)), (1.2, vec(7.2, 0.98, 1.98)), (L, vec(7.25, 0.9, 2.05))]), 30)
    s.post = dict(glow=0.25, t=t)


CREEPER_CUT = 19.3         # (film time) from her face to the two of them


ARM_OUT = float(os.environ.get('AOUT', 0.22))


def creeper_frame(s, u, L):
    """She rolls out at his feet, looks up at him, the spanner in her hand ("Nothing to fix? Who do you think has been under
    your car all year?"); he grins, caught; she picks the lamp up, gives him a look, rolls back under."""
    t = s.time
    morning(s)
    lm = lamp_matrix(t)
    out = keys(t, [(T0('creeper'), 0.05), (T0('creeper') + 0.75, 1.0), (20.55, 1.0), (21.6, 0.1)])
    take = keys(t, [(19.4, 0.0), (19.9, 1.0)])               # her hand goes to the lamp
    has = t >= 19.9
    z_head = 0.9 + 0.68 * out + 1.0
    say = talk(t, 2)
    point = keys(t, [(16.9, 0.0), (17.3, 1.0), (19.0, 1.0), (19.4, 0.0)])
    zo = zoe_face(('smiling', 0.4))
    zo.update(oil=1.0, lean=keys(t, [(16.3, 0.0), (17.1, 27.0), (19.4, 29.0), (20.4, 22.0), (21.0, 2.0)]),          # (up on her elbow)
              head_pitch=keys(t, [(16.3, 0.0), (17.0, 6.0), (20.0, 6.0), (20.5, 20.0), (21.1, 0.0)]),
              head_yaw=keys(t, [(16.3, 0.0), (17.0, -30.0), (19.4, -30.0), (19.8, -44.0), (20.25, -44.0), (20.6, -28.0), (21.1, 0.0)]),
              brow_up=0.6, brow_asym=0.6, lids=0.2, smile=0.25 + 0.3 * keys(t, [(20.3, 0.0), (20.7, 1.0)]),
              gaze=(0.0, 0.2))
    speaking(zo, t, 2)
    # her right hand: the spanner, wagged at him; her left: on her middle, then out for the lamp
    sp_at = vec(0.20, 0.36 - 0.1 * (1 - point), 0.36 + 0.06 * math.sin(t * 8.0) * point)
    zo.update(hand_r=mix(vec(0.19, 0.12, 0.12), sp_at, point), hand_r_fw=vec(-0.1, 0.35, 1.0), hand_r_palm=vec(-1, 0, 0.1), hand_r_curls=0.85, hand_r_thumb=0.7)
    lamp_l = local(T(ZOE_X, 0.21, z_head - 1.0) @ ZOE_LYING @ T(0, M3.ZOE_HIP + 0.02, 0) @ Rx(zo['lean']), (lm[:3, 3] if lm is not None else LAMP_REST) + vec(0, 0.05, 0))
    hold = vec(-0.1, 0.22, 0.34)
    prop_l = local(T(ZOE_X, 0.21, z_head - 1.0) @ ZOE_LYING @ T(0, M3.ZOE_HIP + 0.02, 0) @ Rx(zo['lean']), vec(ZOE_X + 0.2, 0.27, z_head - 0.62))     # her left hand flat on the board
    zo.update(hand_l=mix(prop_l, lamp_l, take) if not has else mix(lamp_l, hold, keys(t, [(19.9, 0.0), (20.3, 1.0)])),
              hand_l_fw=vec(-0.6, 0.2, 0.6), hand_l_palm=vec(0.2, -0.3, 1.0) if has else vec(0, -0.5, 1), hand_l_curls=0.5 if has else 0.2, hand_l_thumb=0.5)
    b = zoe_on_creeper(s, out, live(zo, t, 2, sway=0.3, noblink=t < CREEPER_CUT))
    if has:
        lm = T(*(b['hand_l'] + vec(0.0, 0.05, 0.0))) @ Ry(40) @ Rx(-60)
    home(s, t, near_lamp=lm)
    with s.push(T(*b['hand_r']) @ ZOE_LYING @ Rx(-70) @ T(0, 0.16, 0.02)):
        M6.spanner(s, 'spanner_hand', 0.26)
    # Twinsen: looking down at her, caught; a sheepish grin, his hand to the back of his head
    sheep = keys(t, [(17.0, 0.0), (17.8, 1.0)])
    at = TW_CAUGHT; yaw = 180 - 34
    pose = dict(head_pitch=(14 - 4 * sheep) if t < CREEPER_CUT else (34 - 8 * sheep), head_yaw=4 + 8 * sheep, lean=keys(t, [(16.3, 14.0), (17.0, 34.0), (17.7, 34.0), (18.1, 24.0), (19.3, 27.0), (19.6, 12.0)]), head_roll=7 * sheep, smile=-0.3 + 1.1 * sheep, mouth_open=0.12 * sheep, cheeks=0.6 * sheep,
                brow_up=0.7, brow_in=0.5 * sheep, lids=0.1, hunch=1.2 * sheep, gaze=(0.0, -0.8 if t < CREEPER_CUT else -0.3), mouth_wide=1.0 + 0.2 * sheep, lid_tilt=6 + 8 * sheep)
    m = T(*at) @ Ry(yaw) @ T(0, M.HIP_H, 0)
    head_back = (m @ np.array([0.1, 0.72, -0.13, 1.0]))[:3]
    rest = (m @ np.array([0.2, 0.02, 0.0, 1.0]))[:3]
    scr = keys(t, [(17.6, 0.0), (18.3, 1.0), (20.6, 1.0), (21.2, 0.3)])
    side_out = (m @ np.array([1.0, 0.0, 0.0, 0.0]))[:3] * ARM_OUT * math.sin(math.pi * scr)         # (the hand goes up round his side, not as a fist across his chest)
    hands = dict(hand_r=(mix(rest, head_back, scr) + side_out + vec(0, 0.012 * math.sin(t * 11.0) * scr, 0), mix(vec(0, -1, 0), vec(-0.3, 0.4, -0.6), scr), mix(vec(-1, 0, 0), vec(0.2, -0.3, 1.0), scr), 0.35, 0.3))
    twinsen(s, at, yaw, live(pose, t, 1), hands=hands)
    if t < CREEPER_CUT:        # near her, a little above: she rolls out into the picture, his legs beside her
        v = t - T0('creeper')
        s.look(spline(v, [(0.0, vec(8.5, 1.4, 1.35)), (CREEPER_CUT - T0('creeper'), vec(8.35, 1.32, 1.45))]), b['head'] * vec(0, 0, 1) * 0.5 + vec(7.02, 0.9, 1.3), 39)
    else:                      # wider: the two of them, the lamp taken, she rolls back under
        e = spline(u, [(0.0, vec(9.9, 0.55, 2.95)), (L, vec(9.6, 0.55, 2.9))])
        s.look(e, vec(7.0, 0.64, 2.55), 30)
    s.post = dict(glow=0.25, t=t)


# ---------------------------------------------------------------- 3. the town, the afternoon
SITE = F6.TAVERN_SITE          # the Tavern's doorstep, all that is left of it


def afternoon(s):
    s.night = None
    s.sea = 1
    s.zenith = vec(*srgb(64, 120, 214)); s.horizon = vec(*srgb(200, 216, 236)); s.fog_col = vec(*srgb(204, 216, 232)); s.fog_density = 0.003
    s.cloud_cover = 0.5; s.cloud_speed = 0.006
    s.sun_dir = unit(vec(-0.35, 0.62, 0.7)); s.sun_col = vec(2.9, 2.6, 2.2)
    s.exposure = 0.56
    s.wave_amp = 0.8


def town(s):
    afternoon(s)
    s.mesh(os.path.join(ASSETS, 'citadel.tri'), Sc(0.001), flags=PRELIT, gain=1.12)
    F6.rough_materials(s)
    s.mat('r_lampglass', (1.5, 1.0, 0.45), 0, 1, flags=GLOW)
    s.mat('r_bare', srgb(196, 150, 110), 0.0, 4)
    s.mat('r_dust', srgb(214, 176, 140), 0.0, 4)
    F6.doorstep(s)


def bare_ground(s, east):
    """Where the Tavern stood: paler earth, the cart's ruts through it."""
    H = F6.TAVERN_HOME
    for z in (-2.96, 2.96):
        s.box('ruts', 'r_stone_dark', ((east + H[0] + 3.6) / 2, H[1] + 0.012, H[2] + z), ((H[0] + 3.6 - east) / 2, 0.012, 0.07), rnd=0.01)
    s.box('bare', 'r_bare', ((east + H[0] + 3.6) / 2, H[1] + 0.006, H[2]), ((H[0] + 3.6 - east) / 2, 0.008, 2.75), rnd=0.005)


def tavern_frame(s, u, L):
    """Near and low: the Tavern on its cart, hauled off to the west; the bare ground it leaves, and its door, still standing in
    its frame on the doorstep."""
    town(s)
    dx = -5.2 - 6.2 * (u / L) ** 1.3
    F6.tavern_rolling(s, dx, roll=(dx + 7.6) / -0.3, bob=0.025 * abs(math.sin(u * 5.3)), speed=0.6, clock=u)
    bare_ground(s, F6.TAVERN_HOME[0] + dx + 3.75)
    with s.push(T(*SITE) @ T(0, 0.12, -0.05)):
        S7.door_frame(s)
    e = spline(u, [(0.0, vec(278.6, 1.0, 306.6)), (L, vec(278.0, 1.05, 306.2))])
    s.look(e, spline(u, [(0.0, vec(275.6, 1.75, 301.5)), (L, vec(274.4, 1.7, 301.5))]), 40)
    s.post = dict(glow=0.25, t=s.time)


TIM_WHOOSH = 4.25          # (seconds into his shot) a car goes by behind the door


def raph_car(s, x, z, u, heading=90.0, look=0.0):
    """Raph in his car (the game's body 1131 with models3's Raph in the driver's place), its nose toward `heading`."""
    m = T(x, 0.27, z) @ Ry(heading - 90.0)
    s.mesh(os.path.join(ASSETS, 'body1131.tri'), m @ Sc(0.001), smooth_deg=30, spec=0.3, shin=30)
    with s.push(m @ T(0.0, 0.72, 0.06) @ Ry(90) @ Sc(0.72)):
        M3.raph_bust(s, dict(wind=1.0, ear_flap=14 * math.sin(u * 37.0), smile=0.8, mouth_open=0.3, lids=0.3, head_pitch=4, head_yaw=look))


def tim_frame(s, u, L):
    """The door opens; Tim comes out through it with his tray and shuts it behind him, as he always has: nothing behind it
    but bare earth and the race track. A car goes by, and the door falls over."""
    t = s.time
    town(s)
    bare_ground(s, F6.TAVERN_HOME[0] - 14.0)
    opened = keys(u, [(0.0, 0.0), (0.2, 0.0), (0.85, 1.0), (1.9, 1.0), (2.55, 0.0)])
    fall = keys(u, [(TIM_WHOOSH + 0.15, 0.0), (TIM_WHOOSH + 0.4, 0.06), (TIM_WHOOSH + 0.95, 1.0)]) ** 2
    thud = TIM_WHOOSH + 0.95
    with s.push(T(*SITE) @ T(0, 0.12, -0.05)):
        S7.door_frame(s, open_deg=-104 * opened, fall=88 * fall)
    if u > thud:               # dust where it came down
        a = u - thud
        for j in range(7):
            r = 0.1 + 0.5 * a
            s.sphere('fall_dust%d' % j, 'r_dust', SITE + vec(-0.6 + 0.2 * j, 0.14 + 0.25 * a, -1.5 + 0.1 * math.sin(j * 2.0)), r * (0.6 + 0.07 * j) * max(0.0, 1 - a * 0.7), k=0.1)
    gust = keys(u, [(TIM_WHOOSH - 0.1, 0.0), (TIM_WHOOSH + 0.1, 1.0), (TIM_WHOOSH + 1.2, 0.0)])
    z = SITE[2] - 3.4
    x = SITE[0] + (u - TIM_WHOOSH) * 22.0
    if abs(x - SITE[0]) < 14:
        raph_car(s, x, z, u)
    step = keys(u, [(0.9, 0.0), (1.8, 1.0)])
    back = keys(u, [(1.75, 0.0), (2.1, 1.0), (2.5, 1.0), (2.85, 0.0)])              # his hand back to the knob
    dead = keys(u, [(2.8, 0.0), (3.3, 1.0)])
    wince = keys(u, [(thud - 0.05, 0.0), (thud + 0.08, 1.0), (thud + 0.7, 0.3)])
    pos = SITE + vec(0.0, 0.12 - 0.12 * step, -0.28 + 0.74 * step)
    lift = lambda a, b: 0.09 * math.sin(math.pi * min(1.0, max(0.0, (u - a) / (b - a)))) if a < u < b else 0.0
    pose = dict(head_yaw=-40 * back * (1 - dead), twist=-34 * back, head_pitch=4 * dead + 8 * wince, hunch=-1.0 * dead + 2.0 * wince,
                lids=0.16 + 0.3 * dead + 0.6 * wince, smile=0.3 - 0.8 * dead, lid_tilt=10 * dead, brow_in=0.5 * dead, brow_up=0.5 * wince,
                ear_droop_l=0.15 + 0.75 * keys(u, [(3.2, 0.0), (3.9, 1.0)]), ear_droop_r=0.15 + 0.55 * keys(u, [(3.4, 0.0), (4.1, 1.0)]),
                wind=gust, ear_flap=22 * gust * math.sin(u * 41.0), tray_tip=3 * math.sin(u * 2.0) + 11 * gust * math.sin(u * 33.0) + 4 * wince,
                foot_l=(-0.1, 0.12 * math.sin(math.pi * step)), foot_r=(0.1, -0.12 * math.sin(math.pi * step)),
                foot_l_lift=lift(0.9, 1.35), foot_r_lift=lift(1.3, 1.8), lean=3 * math.sin(math.pi * step))
    knob = SITE + vec(0.4, 0.12 + 0.68, 0.0)
    if back > 0:
        m = T(*pos) @ T(0, M3.TIM_HIP + 0.02, 0) @ Ry(pose['twist']) @ T(0, 0.3, 0)
        pose.update(hand_r=mix(vec(0.2, -0.37, 0.04), local(m, knob) + vec(0, 0, 0), back) - vec(0, 0.3, 0) * 0 , hand_r_fw=vec(0.3, -0.2, -1), hand_r_palm=vec(0, -0.3, -1), hand_r_curls=0.6)
        pose['hand_r'] = pose['hand_r'] - vec(0, 0.3, 0)
    with s.push(T(*pos)):
        F6.tim(s, live(pose, t, 5, sway=0.4, noblink=wince > 0.2))
    c = SITE + vec(0, 0.95, 0)
    e = spline(u, [(0.0, c + vec(0.5, 0.05, 4.1)), (2.8, c + vec(0.3, 0.05, 3.5)), (L, c + vec(0.25, 0.05, 3.3))])
    s.look(e, c + vec(0.0, -0.02, 0), 36)
    s.post = dict(glow=0.25, t=t)


RAPH_PASSES = (34.3, 35.7, 36.9, 37.95)        # (film time) his car abreast of them
KERB = SITE + vec(-1.5, 0.0, 1.2)              # where the two of them stand, behind a row of tyres


def follow(t, passes, lead=0.0, amp=62.0):
    """A head's turn after the cars going by, left to right: a quick sweep with each, a slower way back."""
    y = -amp * 0.55
    for k, tp in enumerate(passes):
        nxt = passes[k + 1] if k + 1 < len(passes) else tp + 9
        if t >= tp - 0.42 + lead:
            y = keys(t, [(tp - 0.42 + lead, -amp), (tp + 0.2 + lead, amp), (tp + 0.45 + lead, amp * 0.9), (min(nxt - 0.5, tp + 1.15) + lead, -amp)])
        elif k == 0:
            y = keys(t, [(T0('raph'), -amp * 0.4), (tp - 0.45 + lead, -amp)])
    return y


def raph_frame(s, u, L):
    """The two of them at the kerb, behind a row of tyres. Raph goes by, and round again, and again: their heads go after him
    like a tennis crowd's. By the third his hands are on a wheel that isn't there; she watches him, not the car."""
    t = s.time
    town(s)
    bare_ground(s, F6.TAVERN_HOME[0] - 14.0)
    for j in range(7):                               # the tyres along the kerb
        for k in range(2 if j % 2 else 1):
            s.torus('kerb_tyres%d' % j, 'tyre', KERB + vec(-1.7 + j * 0.56, 0.12 + 0.08 + k * 0.16, 0.42), 0.17, 0.08)
    for tp in RAPH_PASSES + (32.6,):
        x = KERB[0] + (t - tp) * 12.0             # (at 21 m a second he was in the picture for one frame)
        if abs(x - KERB[0]) < 16:
            raph_car(s, x, KERB[2] + 1.75 + 0.1 * math.sin(tp), t, look=-40)
    itch = keys(t, [(35.9, 0.0), (36.7, 1.0)])                   # his hands come up to the wheel
    zo_watch = keys(t, [(36.95, 0.0), (37.5, 1.0)])              # she looks at him
    ty = follow(t, RAPH_PASSES)
    zy = follow(t, RAPH_PASSES, lead=0.05) * (1 - zo_watch) + zo_watch * -58
    since = min([abs(t - tp) for tp in RAPH_PASSES])
    gust = keys(since, [(0.0, 1.0), (0.5, 0.0)])
    steer_a = math.radians(30 * math.sin(t * 5.0) + 0.5 * ty * itch)
    lean = 10 * math.sin(math.radians(ty)) * itch
    at = KERB + vec(-0.27, 0.12, 0); yaw = 4.0
    m = T(*at) @ Ry(yaw) @ T(0, M.HIP_H, 0)
    wc = (m @ np.array([0.0, 0.24, 0.33, 1.0]))[:3]
    hands = {}
    for side, key in ((-1, 'hand_l'), (1, 'hand_r')):
        rest = (m @ np.array([side * 0.22, 0.02, 0.02, 1.0]))[:3]
        grip = wc + vec(side * 0.14 * math.cos(steer_a), side * 0.14 * math.sin(steer_a), 0.0)
        hands[key] = (mix(rest, grip, itch), mix(vec(0, -1, 0.1), vec(-side * 0.5, 0.6, 0.6), itch), mix(vec(-side, 0, 0), vec(-side * 0.8, -0.2, -0.6), itch), 0.35 + 0.5 * itch, 0.3)
    tw = dict(head_yaw=ty * 0.8, twist=ty * 0.25 , gaze=(-0.4 * math.sin(math.radians(ty)), 0.0), lean=2 + 6 * itch, head_roll=lean,
              smile=0.5 + 0.4 * itch, mouth_open=0.25 * itch * (0.6 + 0.4 * math.sin(t * 14.0)), mouth_wide=1.0 - 0.3 * itch, brow_up=0.5,
              lids=0.08, tail_sway=-0.35 * ty * gust, eye_big=1.06, knees=0.3 * itch, cheeks=0.4)
    twinsen(s, at, yaw, live(tw, t, 1, sway=0.3), hands=hands)
    say = speaking({}, t, 6)
    zo = zoe_face(('smiling', 0.5 + 0.5 * zo_watch))
    zo.update(head_yaw=zy * 0.8, twist=zy * 0.2 * (1 - zo_watch), lids=0.3 + 0.15 * zo_watch, hair_sway=-0.2 * zy * gust, gaze=(0.3 * zo_watch, 0.0),
              head_roll=6 * zo_watch, brow_up=0.4 * (1 - zo_watch))
    speaking(zo, t, 6)
    with s.push(T(*(KERB + vec(0.27, 0.12, 0.02))) @ Ry(-4)):
        M3.zoe_body(s, live(zo, t, 2, sway=0.3))
    c = KERB + vec(0.0, 1.02, 0)
    shake = 0.012 * gust * math.sin(t * 60.0)
    s.look(c + vec(0.15 + shake, -0.02, 3.0), c + vec(0.0, -0.02, 0), 30)
    s.post = dict(glow=0.25, t=t)


# ---------------------------------------------------------------- 4. the harbour wall, sunset
WALL_TOP = F6.WALL_TOP
TW_SEAT, ZO_SEAT = -0.27, 0.27               # (seen from the sea: he on the right, she on the left)
SEAT_Z = -0.17             # their seats' place on the coping: far enough out that a hanging shin clears the wall's face (at -0.08 it sank into it)
QUAY_CAR = T(1.9, WALL_TOP - 0.5, 3.4) @ Ry(200) @ Sc(0.001)


QUAY_TURN = float(os.environ.get('QUAY_TURN', '65'))


def quay_island():
    """Citadel Island behind the harbour wall, turned about its lighthouse so that the tower shows them a whole side: seen as
    it stood before, the terrace under the lantern (the game's own shape) read as a piece missing."""
    m = island_matrix(8.0, 70.0, 200.0) @ T(0, -900.0, 0)
    c = (m @ np.append(LANTERN * 1000.0, 1.0))[:3]
    return T(c[0], 0, c[2]) @ Ry(QUAY_TURN) @ T(-c[0], 0, -c[2]) @ m


def quay(s, late=0.0, wet=0.0, lamps=0.0):
    """The quay over the sea at sunset (the sun going down ahead of them, -z): the wall they sit on, the car parked behind
    them, two lamp posts, the town and the hill far behind."""
    F6.sunset(s, late)
    F6.harbour_wall(s, wet)
    the_car(s, QUAY_CAR, blocks=False)
    for x in (-3.3, 3.9):
        S7.quay_lamp(s, (x, WALL_TOP - 0.5, 1.3), lit=lamps)
    s.mesh(os.path.join(ASSETS, 'citadel.tri'), quay_island(), flags=PRELIT, gain=0.9 - 0.4 * late)


def sit_tw(s, pose, roll=0.0, hands=None):
    """Twinsen sitting on the coping, his legs over the sea; roll: tipped to his outer side (degrees). hands: in his seat's frame."""
    p = dict(outfit='everyday'); p.update(pose)
    for key, h in (hands or {}).items():
        p[key] = h[0]; p[key + '_fw'] = unit(h[1]); p[key + '_palm'] = unit(h[2]); p[key + '_curl'] = h[3]; p[key + '_spread'] = h[4] if len(h) > 4 else 0.3
    m = T(TW_SEAT, WALL_TOP, SEAT_Z) @ Ry(180) @ Rz(-roll) @ Rx(-0.25 * roll)
    with s.push(m):
        out = M.twinsen(s, p, sitting=True, head=F2.tw_head)
    out['m'] = m
    return out


def sit_zo(s, pose, arms=None, swing=(0.0, 0.0)):
    with s.push(T(ZO_SEAT, WALL_TOP + 0.005, SEAT_Z) @ Ry(180)):
        return M7.zoe_sitting(s, pose, arms, swing)


def zo_local(q):
    """A world point in Zoe's bust's frame, she sitting upright on the wall."""
    return vec(-(q[0] - ZO_SEAT), q[1] - (WALL_TOP + 0.005 + 0.40), -(q[2] - SEAT_Z))


def swing(t, k=0.0):
    return 4 + 10 * math.sin(t * 1.9 + k)       # (more forward than back: a shin swung back goes into the wall)


def wheel_hands(turn, on, t, low=0.0):
    """His hands on a wheel that isn't there, in his seat's frame (on: 0 on his knees .. 1 steering)."""
    wc = vec(0, 0.27 - low, 0.36 + 0.3 * low)              # (low: from the sea's side a higher wheel puts his fists across his chin)
    a = math.radians(turn)
    out = {}
    for side, key in ((-1, 'hand_l'), (1, 'hand_r')):
        rest = vec(side * 0.1, 0.16, 0.2)
        grip = wc + vec(side * 0.13 * math.cos(a), side * 0.13 * math.sin(a), 0.0)
        out[key] = (mix(rest, grip, on), mix(vec(0, -0.2, 1), vec(-side * 0.5, 0.7, 0.5), on), mix(vec(0, -1, 0), vec(-side * 0.8, -0.2, -0.5), on), 0.3 + 0.5 * on, 0.3)
    return out


def quay_frame(s, u, L):
    """From the sea: the two of them on the wall in the last sun, their legs over the edge, the car behind them. She asks."""
    t = s.time
    quay(s, keys(t, [(38.67, 0.0), (50.0, 0.1), (54.7, 0.7)]))
    turn = keys(t, [(42.6, 0.0), (43.5, 1.0)])               # he turns to her at "the adventures?"
    zo = zoe_face(('smiling', 0.6))
    zo.update(head_yaw=keys(t, [(38.67, 0.0), (40.2, 4.0), (40.9, 46.0), (44.2, 46.0)]), lids=0.3, lean=-2.0, brow_up=0.3, gaze=(-0.2, 0.0),
              head_roll=keys(t, [(41.9, 0.0), (42.5, -8.0)]), hair_sway=2.5 * math.sin(t * 1.1))
    speaking(zo, t, 7)
    tw = dict(head_yaw=-6 - 40 * turn, head_pitch=-3 + 3 * turn, smile=0.45, lids=0.3 - 0.15 * turn, gaze=(0.0, 0.1), lean=-4.0, brow_up=0.5 * turn,
              leg_l=swing(t), leg_r=swing(t, 2.2), tail_sway=3 * math.sin(t * 1.3))
    sit_tw(s, live(tw, t, 1, sway=0.4))
    sit_zo(s, live(zo, t, 2, sway=0.4), swing=(swing(t, 1.0) * 0.8, swing(t, 3.4) * 0.8))
    e = spline(u, [(0.0, vec(-0.8, WALL_TOP - 0.2, -4.3)), (L, vec(-0.35, WALL_TOP + 0.08, -2.9))])
    s.look(e, spline(u, [(0.0, vec(0.1, WALL_TOP + 0.5, 0.0)), (L, vec(0.0, WALL_TOP + 0.42, 0.0))]), 34)
    s.post = dict(glow=0.45, t=t)


LEAN_FROM, LEAN_TO, CAUGHT = 47.9, 50.35, 50.6


WHEEL_LOW = float(os.environ.get('WLOW', 0.19))


def tip_at(t):
    """How far he has tipped to his side (degrees): into the bend, further, over; hauled back."""
    return keys(t, [(47.0, 0.0), (LEAN_FROM, 6.0), (49.3, 26.0), (LEAN_TO, 47.0), (CAUGHT, 44.0), (51.25, -4.0), (51.7, 0.0)])


def couple_acting(s, t):
    """The harbour wall from 45 s to the first drop: the two poses."""
    on = keys(t, [(46.25, 0.0), (46.9, 1.0), (LEAN_TO, 1.0), (CAUGHT + 0.2, 0.0)])
    bliss = keys(t, [(47.0, 0.0), (47.6, 1.0), (CAUGHT + 0.1, 1.0), (CAUGHT + 0.3, 0.0)])
    tip = tip_at(t)
    peek = keys(t, [(52.7, 0.0), (53.1, 1.0)])                  # one eye open, the grin
    caught = keys(t, [(CAUGHT, 0.0), (CAUGHT + 0.15, 1.0), (52.6, 1.0), (53.2, 0.0)])
    turn_w = 34 * math.sin((t - 46.9) * 2.4) * on + 1.2 * tip * on
    tw = dict(head_yaw=keys(t, [(45.0, -46.0), (46.3, -44.0), (46.9, 0.0), (51.3, 0.0), (52.0, -16.0), (53.0, -30.0)]),
              head_roll=-0.3 * tip * 0 + 6 * math.sin((t - 46.9) * 2.4) * on, head_pitch=-4 * bliss + 6 * caught,
              lids=max(0.2 + 0.8 * bliss, caught * (1 - 0.0)) * (1 - 0.0) if t < 52.7 else 1.0 - 0.0, smile=0.4 + 0.5 * bliss - 0.2 * caught + 0.5 * peek,
              cheeks=0.6 * bliss + 0.6 * peek, brow_up=0.5 * bliss + 0.9 * caught * (1 - peek), lean=-4 - 5 * on + 6 * caught, hunch=1.6 * caught,
              leg_l=swing(t) * (1 - on) + 20 * on, leg_r=swing(t, 2.2) * (1 - on) + 26 * on, tail_sway=-0.5 * tip, lid_tilt=6 * peek, mouth_wide=1.0 + 0.15 * peek)
    if t >= 52.7:              # his eyes open, on her, sheepish
        tw['lids'] = 1.0 - 0.72 * peek
        tw['gaze'] = (-0.55 * peek, 0.05)
    speaking(tw, t, 8)
    hands = wheel_hands(turn_w, on, t, WHEEL_LOW if s.shot == 'catch' else 0.0)       # (square on and from below, the catch's camera has his near fist under his chin)
    # Zoe: calm, looking out to sea; her arm goes out and takes his jumper; then she turns to him
    grab = keys(t, [(LEAN_TO - 0.2, 0.0), (LEAN_TO + 0.05, 1.0), (51.6, 1.0), (52.2, 0.0)])
    zturn = keys(t, [(45.0, 46.0), (48.4, 44.0), (49.2, 4.0), (51.3, 2.0), (51.9, 40.0), (54.7, 42.0)])
    zo = zoe_face(('smiling', keys(t, [(45.0, 0.6), (49.0, 0.3), (51.9, 0.3), (53.2, 0.9)])))
    zo.update(head_yaw=zturn, lids=0.34, lean=-2.0 - 4 * grab, gaze=(keys(t, [(48.4, -0.2), (49.2, 0.0), (49.9, -0.7), (50.3, 0.0), (51.9, -0.2)]), 0.0),
              brow_up=0.5 * keys(t, [(49.7, 0.0), (50.0, 1.0), (51.5, 1.0), (52.0, 0.3)]), tip=-5 * grab, hair_sway=2.5 * math.sin(t * 1.1) + 6 * grab)
    speaking(zo, t, 9)
    return tw, tip, hands, zo, grab


def draw_couple(s, t, tw, tip, hands, zo, grab, tw_extra=None):
    a = sit_tw(s, live(tw, t, 1, sway=0.3 if tip < 3 else 0.0, noblink=True), roll=tip, hands=hands)
    arms = None
    if grab > 0:           # her near hand: a fistful of his jumper at the shoulder
        sh = (a['m'] @ np.array([-0.15, 0.36, -0.03, 1.0]))[:3]
        rest = vec(0.21, -0.37, 0.05)
        arms = dict(r=(mix(rest, zo_local(sh), grab), vec(1.0, 0.1, 0.1), vec(0, 0, -1), 0.85, 0.1, 0.8))
    b = sit_zo(s, live(zo, t, 2, sway=0.3), arms=arms, swing=(swing(t, 1.0) * 0.8, swing(t, 3.4) * 0.8))
    return a, b


def steer_frame(s, u, L):
    """Nearer. "Sometimes. But I would rather drive there": his hands come up to a wheel that isn't there, his eyes shut, he
    takes the bend, leans into it, further, over the edge."""
    t = s.time
    quay(s, keys(t, [(38.67, 0.0), (50.0, 0.1), (54.7, 0.7)]))
    a, b = draw_couple(s, t, *couple_acting(s, t))
    e = spline(u, [(0.0, vec(-0.75, WALL_TOP + 0.5, -2.5)), (L, vec(-1.0, WALL_TOP + 0.46, -2.35))])
    s.look(e, spline(u, [(0.0, vec(-0.12, WALL_TOP + 0.5, 0.0)), (L, vec(-0.3, WALL_TOP + 0.46, 0.0))]), 32)
    s.post = dict(glow=0.45, t=t)


def catch_frame(s, u, L):
    """Wider, square on: he is going over; her hand has him by the jumper and hauls him back up, she still looking out to
    sea. "Then promise me you will look where you are going." He opens one eye."""
    t = s.time
    quay(s, keys(t, [(38.67, 0.0), (50.0, 0.1), (54.7, 0.7)]))
    a, b = draw_couple(s, t, *couple_acting(s, t))
    e = spline(u, [(0.0, vec(-0.5, WALL_TOP + 0.35, -3.4)), (1.5, vec(-0.2, WALL_TOP + 0.45, -2.7)), (L, vec(-0.1, WALL_TOP + 0.5, -2.45))])
    s.look(e, spline(u, [(0.0, vec(-0.2, WALL_TOP + 0.42, 0.0)), (L, vec(-0.02, WALL_TOP + 0.5, 0.0))]), 32)
    s.post = dict(glow=0.45, t=t)


DROP1 = 55.05              # the first drop, on his nose
DROP2 = 56.25


def drop_frame(s, u, L):
    """A drop lands on his nose. He squints at it ("It's only a shower, Zoe"); another, on his brow; he looks up; so does she."""
    t = s.time
    quay(s, keys(t, [(54.67, 0.7), (57.4, 1.0)]))
    hit = keys(t, [(DROP1, 0.0), (DROP1 + 0.07, 1.0), (DROP1 + 0.45, 0.0)])
    squint = keys(t, [(DROP1 + 0.2, 0.0), (DROP1 + 0.5, 1.0), (56.3, 1.0), (56.7, 0.0)])
    up = keys(t, [(DROP2 + 0.1, 0.0), (DROP2 + 0.7, 1.0)])
    tw = dict(head_yaw=keys(t, [(54.67, -30.0), (DROP1 + 0.3, -8.0), (55.6, -30.0), (56.3, -26.0), (56.9, -6.0)]), head_pitch=6 * hit + 4 * squint - 24 * up,
              lids=0.15 + 0.85 * hit + 0.25 * squint - 0.1 * up, gaze=(0.0, -0.75 * squint + 0.5 * up), smile=0.5 - 0.3 * hit, brow_up=0.6 * squint + 0.4 * up,
              lean=-4.0, leg_l=swing(t), leg_r=swing(t, 2.2), eye_big=1.0 + 0.08 * squint, hunch=1.5 * hit)
    speaking(tw, t, 10)
    zo = zoe_face(('smiling', 0.8 - 0.6 * up))
    zo.update(head_yaw=keys(t, [(54.67, 42.0), (56.2, 40.0), (56.9, 8.0)]), head_pitch=-20 * up, lids=0.34 - 0.1 * up, lean=-2.0, gaze=(0.0, 0.4 * up), brow_up=0.4 * up)
    a = sit_tw(s, live(tw, t, 1, sway=0.3, noblink=True))
    b = sit_zo(s, live(zo, t, 2, sway=0.3), swing=(swing(t, 1.0) * 0.8, swing(t, 3.4) * 0.8))
    # the drops: long as a film's rain, each to its mark
    F6.rough_materials(s)
    nose = a['head'] + (a['m'] @ np.array([0, 0, 1, 0]))[:3] * 0.0
    hm = a['m'] @ T(0, 0.06, 0) @ Rx(tw['lean'])
    for td, off in ((DROP1, vec(0.0, 0.0, 0.0)), (DROP2, vec(0.05, 0.1, 0.0)), (DROP2 + 0.35, vec(-0.2, -0.3, 0.1)), (DROP2 + 0.6, vec(0.25, -0.1, -0.1))):
        if td - 0.4 < t < td:
            mark = a['head'] + vec(0, 0.0, -0.17) + off
            s.ellipsoid('drop', 'r_drop', mark + vec(0, (td - t) * 4.5 + 0.02, 0), (0.005, 0.02, 0.005))
    e = spline(u, [(0.0, a['head'] + vec(0.35, -0.02, -1.45)), (1.6, a['head'] + vec(0.3, 0.0, -1.3)), (L, a['head'] + vec(0.28, -0.1, -1.3))])
    s.look(e, spline(u, [(0.0, a['head'] + vec(0.2, -0.02, 0)), (1.7, a['head'] + vec(0.2, -0.02, 0)), (L, a['head'] + vec(0.2, 0.5, 0))]), 34)
    s.post = dict(glow=0.4, t=t, rain=keys(t, [(DROP2, 0.0), (57.4, 0.5)]))


# ---------------------------------------------------------------- 7. days of rain
def silhouettes(s, x, y):
    """The two of them at the lit window, seen from outside: dark shapes against its light."""
    s.mat('void', (0.004, 0.004, 0.006), 0, 1)
    z = 0.06
    s.ellipsoid('sil_tw', 'void', (x - 0.17, y - 0.08, z), (0.1, 0.13, 0.02))
    s.capsule('sil_tw', 'void', (x - 0.17, y + 0.04, z), (x - 0.15, y + 0.17, z), 0.035)
    s.capsule('sil_tw', 'void', (x - 0.15, y + 0.17, z), (x - 0.07, y + 0.19, z), 0.03)
    s.capsule('sil_tw', 'void', (x - 0.17, y - 0.2, z), (x - 0.17, y - 0.4, z), 0.12)
    s.ellipsoid('sil_zo', 'void', (x + 0.16, y - 0.13, z), (0.08, 0.105, 0.02))
    s.sphere('sil_zo', 'void', (x + 0.17, y + 0.0, z - 0.03), 0.05)
    s.capsule('sil_zo', 'void', (x + 0.16, y - 0.24, z), (x + 0.16, y - 0.4, z), 0.09)


def rainhouse_frame(s, u, L):
    """Days of it. The house in grey rain, the car under its roof, buckets under the leaks; the two of them at the window."""
    t = s.time
    F6.grey_day(s, 0.25)
    bk = [(4.1, 1.5, 0.55, 0.0), (5.15, 2.6, 0.7, 0.0), (8.3, 1.2, 0.5, 0.0)]
    home(s, t, lit_window=1.0, buckets=bk)
    silhouettes(s, -0.8, 1.38)
    e = spline(u, [(0.0, vec(-0.2, 1.5, 9.5)), (L, vec(-0.5, 1.45, 6.6))])
    s.look(e, spline(u, [(0.0, vec(2.3, 1.2, 0.0)), (L, vec(0.6, 1.3, 0.0))]), 40)
    s.post = dict(glow=0.5, t=t, rain=1.0)


RACE_START, RACE_END = 77.9, 80.9


def race_drops(t):
    """Two drops down the pane between them: A leads, sticks; B comes past it at the end. (how far down, 0..1)"""
    a = keys(t, [(RACE_START, 0.0), (78.7, 0.34), (79.3, 0.40), (79.9, 0.66), (80.5, 0.74), (RACE_END + 0.3, 1.0)])
    b = keys(t, [(RACE_START + 0.2, 0.0), (79.0, 0.2), (79.7, 0.42), (80.3, 0.7), (RACE_END - 0.1, 1.0)])
    return a, b


def window_frame(s, u, L):
    """From outside, through the wet pane: the two of them at the window in the lamp's light. Two drops race down the glass;
    his eyes go down with them ("I didn't say which morning"); his wins; she looks at him sideways."""
    t = s.time
    F6.grey_day(s, 0.45)
    F6.rough_materials(s)
    # the wall round the window (its opening 1.0 wide, 0.84 high, the sill at 1.0), the room behind
    for x0, x1, y0, y1 in ((-3, -0.5, 0, 3), (0.5, 3, 0, 3), (-0.5, 0.5, 0, 0.74), (-0.5, 0.5, 1.58, 3)):
        s.box('w_wall', 's7_stone_dark', ((x0 + x1) / 2, (y0 + y1) / 2, 0.0), ((x1 - x0) / 2, (y1 - y0) / 2, 0.12), rnd=0.01)
    S7.frame_rect(s, 'w_frame', (0, 1.16, 0.1), 1.0, 0.84, mat='frame_gold', t=0.06, d=0.04)
    s.box('w_bars', 'frame_gold', (0.0, 0.9, 0.1), (0.5, 0.016, 0.02), rnd=0.004)             # (one bar, low: across their chests, never a face)
    s.box('w_sill', 'timber', (0, 0.71, 0.14), (0.62, 0.035, 0.1), rnd=0.012)
    paper = S7.wallpaper(os.path.join(WORK, 'paper7.tri'))
    s.mesh(paper, T(0.0, 1.6, -2.4), spec=0.02, shin=6)
    S7.calendar(s, (0.02, 1.32, -2.38), crossed=9)
    # a rainy day: the grey of outside on their faces through the pane, the room's lamp warm behind them
    s.lamp(vec(0.05, 1.35, 0.3), vec(1.5, 1.75, 2.1), radius=0.12, rng=1.1, shadow=False)
    s.lamp(vec(-0.75, 1.45, -1.3), vec(3.0, 2.1, 1.1), radius=0.2, rng=1.6, shadow=False)
    da, db = race_drops(t)
    win = keys(t, [(RACE_END - 0.1, 0.0), (RACE_END + 0.2, 1.0)])
    side = keys(t, [(80.0, 0.0), (80.5, 1.0)])
    eyeroll = keys(t, [(81.1, 0.0), (81.5, 1.0)])
    gy = -0.1 - 0.75 * max(da, db)
    tw = dict(head_pitch=6 + 10 * max(da, db) - 8 * win, gaze=(0.25, gy * (1 - win)), lids=0.22 + 0.2 * max(da, db) - 0.2 * win, smile=0.1 + 0.8 * win, cheeks=0.7 * win,
              brow_up=0.3 + 0.5 * win, lean=8, head_roll=-4, mouth_open=0.3 * win)
    speaking(tw, t, 12, 0.7)
    at = vec(-0.2, 0.0, -0.42)
    m = T(*at) @ T(0, M.HIP_H, 0)
    fist = keys(t, [(RACE_END, 0.0), (RACE_END + 0.25, 1.0), (RACE_END + 0.6, 0.6)])
    hands = dict(hand_l=(vec(-0.36, 0.78, -0.05), vec(0.3, 0, 1), vec(0, -1, 0), 0.5, 0.2),
                 hand_r=(mix(vec(-0.05, 0.78, -0.03), vec(-0.0, 0.95, -0.1), fist), vec(-0.3, 0.2, 1) if fist < 0.3 else vec(0, 1, 0.2), vec(0, -1, 0) if fist < 0.3 else vec(-1, 0, 0), 0.5 + 0.45 * fist, 0.2))
    twinsen(s, at, 0, live(tw, t, 1, sway=0.2), hands=hands)
    zo = zoe_face(('smiling', 0.2 + 0.6 * eyeroll))
    zo.update(head_yaw=-30 * side, gaze=(-0.5 * side * (1 - eyeroll), 0.75 * eyeroll - 0.2 * (1 - side)), lids=0.4 - 0.1 * eyeroll, head_roll=5 * side, lean=6, brow_up=0.6 * side)
    with s.push(T(0.24, 0.02, -0.4)):
        M3.zoe_body(s, live(zo, t, 2, sway=0.2))
    # the two drops on the pane, and others standing on it
    y0, y1 = 1.55, 0.8
    for j, (d, x) in enumerate(((da, 0.075), (db, -0.03))):
        y = y0 + (y1 - y0) * d
        s.ellipsoid('race%d' % j, 'r_drop', (x + 0.006 * math.sin(d * 30 + j), y, 0.1), (0.011, 0.02, 0.006))
        s.capsule('race%d' % j, 'r_glassdrop', (x, y + 0.02, 0.1), (x, min(y0, y + 0.2), 0.1), 0.003)
    rng = np.random.RandomState(3)
    for j in range(26):
        x, y = rng.uniform(-0.47, 0.47), rng.uniform(0.78, 1.55)
        if abs(x + 0.2) < 0.15 and y > 0.9 or abs(x - 0.24) < 0.13 and y > 0.85:
            continue                                   # (none over a face)
        s.ellipsoid('pane_drops', 'r_glassdrop', (x, y, 0.1), (0.006, 0.009, 0.004))
    e = spline(u, [(0.0, vec(0.12, 1.2, 1.75)), (L, vec(0.08, 1.2, 1.5))])
    s.look(e, vec(0.02, 1.17, 0.0), 36)
    s.post = dict(glow=0.35, t=t, rain=0.7)


LIGHT_OUT = 84.02


def lightout_frame(s, u, L):
    """Night, rain. The window's light goes out."""
    t = s.time
    F6.grey_day(s, 1.0)
    lit = 1.0 if t < LIGHT_OUT else 0.0
    home(s, t, lit_window=lit, buckets=[(4.1, 1.5, 0.8, 0.0), (5.15, 2.6, 0.9, 0.0)])
    e = spline(u, [(0.0, vec(-3.4, 1.7, 6.2)), (L, vec(-3.0, 1.6, 5.6))])
    s.look(e, vec(-0.4, 1.35, 0.0), 40)
    s.post = dict(glow=0.6 if lit else 0.3, t=t, rain=1.0)


import polar as P          # noqa: E402  (the dream films' bedroom: the same bed he wakes in)

STEER = 88.3              # (film time) his hands start to steer
GROWL = 90.42             # the engine


def bed_frame(s, u, L):
    """The bedroom of the dream films, the candle out, the night's blue through the window (its bars across the duvet). Zoe's
    hand draws the cover up and pats it; he mumbles his goodnight, smiling, asleep; his hands come up off the duvet and steer."""
    # (her hand is not drawn)
    t = s.time
    P.materials(s)
    s.sea = 0
    s.set_night(cover=1.0, cloud_dark=(0.004, 0.006, 0.01), cloud_lit=(0.004, 0.006, 0.01), town_glow=(0, 0, 0), amb_add=(0.02, 0.03, 0.052))
    s.sun_dir = unit(vec(-0.62, 0.62, 0.5)); s.sun_col = vec(0.88, 0.9, 1.02)
    s.fog_density = 0.0; s.exposure = 0.95
    S7.bed2(s)
    P.candle(s, t, lit=0.0)
    # the window the night comes in by, out of the picture: its bars' shadow
    c = vec(0.0, 0.0, 0.5) + s.sun_dir * 3.0
    wm = np.eye(4); wm[:3, 2] = s.sun_dir; wm[:3, 0] = unit(np.cross(vec(0, 1, 0), s.sun_dir)); wm[:3, 1] = np.cross(wm[:3, 2], wm[:3, 0]); wm[:3, 3] = c
    with s.push(wm):
        for x0, x1, y0, y1 in ((-4, -0.75, -4, 4), (0.75, 4, -4, 4), (-0.75, 0.75, 0.62, 4), (-0.75, 0.75, -4, -0.62)):
            s.box('night_win', 's7_black', ((x0 + x1) / 2, (y0 + y1) / 2, 0), ((x1 - x0) / 2, (y1 - y0) / 2, 0.02), rnd=0)
        s.box('night_win', 's7_black', (0, 0, 0), (0.03, 0.62, 0.02), rnd=0)
        s.box('night_win', 's7_black', (0, 0.12, 0), (0.75, 0.03, 0.02), rnd=0)
    steer = keys(t, [(STEER - 0.5, 0.0), (STEER + 0.5, 1.0)])
    hard = keys(t, [(GROWL - 0.15, 0.0), (GROWL + 0.15, 1.0)])
    turn = math.radians(steer * (24 * math.sin((t - STEER) * 2.9) + 16 * hard * math.sin((t - STEER) * 9.0)))
    breath = math.sin(t * 1.6)
    pat = keys(t, [(85.1, 0.0), (85.6, 1.0), (86.3, 1.0), (86.9, 0.0)])
    say = talk(t, 14) * 0.5
    face = dict(M3.TW_EXPR['asleep_smiling'])
    face.update(smile=0.55 + 0.4 * steer, cheeks=0.5 + 0.4 * steer, head_yaw=-10 + 6 * steer * math.sin((t - STEER) * 2.9), head_roll=4 * steer * math.sin((t - STEER) * 2.9 + 0.4),
                head_pitch=2 - 3 * pat * math.sin((t - 85.6) * 9.0) * 0.3, mouth_open=0.3 * say, mouth_wide=1.1 - 0.15 * say, brow_up=0.3 * steer)
    arms = {}
    for side, key in ((-1, 'l'), (1, 'r')):
        rest = vec(side * 0.13, -0.3, 0.2 + 0.004 * breath)
        grip = vec(side * 0.15 * math.cos(turn), -0.3 + side * 0.15 * math.sin(turn), 0.25)
        arms[key] = (mix(rest, grip, steer), mix(vec(-side * 0.6, -0.7, 0.2), vec(-side * 0.25 * math.cos(turn) - 0.3 * math.sin(turn) * side, 1.0, 0.25), steer),
                     mix(vec(0, -0.2, -1), vec(-side, 0, 0.3), steer), 0.35 + 0.55 * steer, 0.25 * (1 - steer))
    with s.push(T(0, -0.035 + 0.003 * breath, 0.26) @ Rx(-80)):
        head = M3.twinsen_bust(s, face, 'pyjamas', None)
        # his arms: the upper arms lie along his sides (the bust's own), each forearm from the elbow there to the hand
        # (a whole arm bent to a hand this near makes a ball of the upper arm)
        for side, key in ((-1, 'l'), (1, 'r')):
            palm, fw, pn, curl, spread = arms[key]
            el = vec(side * 0.202, -0.205, 0.02)
            wr = palm - unit(fw) * 0.035
            g = 'tw_arm_' + key
            s.sphere(g, 'pj', el, 0.05, k=0.035)
            s.rcone(g, 'pj', el, wr, 0.05, 0.038, k=0.035)
            s.torus('tw_cuff_' + key, 'pj_band', (0, 0, 0), 0.034, 0.011, rot=align_y(wr, wr + wr - el))
            M3.hand3(s, 'tw_hand_' + key, side, palm, fw, pn, curl, spread, 0.0, 'tw3_skin')
    # Zoe beside him, in her nightdress, asleep with a smile; his steering wakes one eye: she looks, shuts it again, fondly
    recolour(s, 'zo_suit', srgb(226, 214, 236))
    recolour(s, 'tw3_skin', srgb(226, 158, 112)); recolour(s, 'tw3_lid', srgb(214, 146, 102))        # (the films' tan goes to mud in the night's blue)
    s.box('wall_side', 'wallpaper', (2.3, 0.6, 1.0), (0.05, 1.6, 2.0))
    s.box('wall_side', 'wall_wood', (2.26, -0.42, 1.0), (0.03, 0.06, 2.0), rnd=0.01)
    peek = keys(t, [(STEER + 0.5, 0.0), (STEER + 0.9, 1.0), (GROWL - 0.35, 1.0), (GROWL - 0.05, 0.0)])
    zo = zoe_face(('smiling', 0.5 + 0.4 * keys(t, [(GROWL - 0.3, 0.0), (GROWL, 1.0)])))
    zo.update(lids=1.0 - 0.66 * peek, shut_curve=-0.5, head_yaw=-18 - ZO_PEEK_YAW * peek, head_roll=-4, head_pitch=4 + ZO_PEEK_PITCH * peek, gaze=(ZO_PEEK_GAZE[0] * peek, ZO_PEEK_GAZE[1] * peek), brow_up=0.5 * peek, brow_asym=0.5 * peek,
              mouth_open=0.0)
    with s.push(T(S7.BED2_ZOE_X, -0.05 + 0.003 * math.sin(t * 1.4 + 1.0), 0.27) @ Rx(-82)):
        M3.zoe_bust(s, zo)
    if False:                   # (Zoe's hand: left out, an arm from nowhere): the cover's edge drawn up, a pat on his chest
        tap = 0.02 * abs(math.sin((t - 85.6) * 9.0)) * (1 if 85.6 < t < 86.3 else 0)
        palm = vec(0.1, 0.13 + tap, 0.36) + vec(0.75, 0.4, 0.3) * (1 - pat)
        P.zoe_arm(s, palm, (-1, -0.25, -0.15), (0.1, -1, 0.1), from_=palm + vec(0.5, 0.16, 0.14), curl=0.3, spread=0.3)
    s.lamp(vec(-0.5, 0.7, 0.9), vec(0.55, 0.4, 0.26), radius=0.3, rng=1.2, shadow=False)          # (a little warmth from the door ajar, on his face)
    e = spline(u, [(0.0, vec(-0.75, 1.0, 1.2)), (2.6, vec(-0.62, 0.92, 1.05)), (L, vec(-0.52, 0.82, 0.92))])
    s.look(e, spline(u, [(0.0, vec(0.3, 0.03, 0.18)), (L, vec(0.27, 0.05, 0.14))]), 50)
    s.post = dict(glow=0.3, t=t)
    s.fade = keys(u, [(0.0, 0.0), (0.5, 1.0)])


ZO_PEEK_YAW = float(os.environ.get('ZPY', 28)); ZO_PEEK_PITCH = float(os.environ.get('ZPP', 0)); ZO_PEEK_GAZE = (float(os.environ.get('ZGX', 0.8)), float(os.environ.get('ZGY', 0)))


BUILD = dict(title=title_frame, quay=quay_frame, steer=steer_frame, catch=catch_frame, drop=drop_frame, rainhouse=rainhouse_frame, window=window_frame, lightout=lightout_frame, bed=bed_frame, tavern=tavern_frame, tim=tim_frame, raph=raph_frame, wall=wall_frame, polish=polish_frame, creeper=creeper_frame)
for _n in ('shop', 'hand', 'glasses'):
    BUILD[_n] = F6.BUILD[_n]


# ---------------------------------------------------------------- the frames
def frame(i, size=(640, 360), ss=1):
    name, k, n = shot_of(i)
    s = base_scene(size, ss)
    s.time = i / FPS
    s.shot = name
    BUILD[name](s, k / FPS, n / FPS)
    return s


def render_frame(i, out_png, size=(640, 360), ss=1, work=WORK, threads=None):
    from PIL import Image
    import time
    name, k, n = shot_of(i)
    t0 = time.time()
    if name in F6.DRAWN:
        out = F6.DRAWN[name](k / FPS, n / FPS, size, ss)
    else:
        s = frame(i, size, ss)
        scn = os.path.join(work, 'g%04d_%d.scn' % (i, os.getpid())); ppm = scn[:-4] + '.ppm'; dep = scn[:-4] + '.dep'
        s.write(scn)
        env = dict(os.environ)
        if name in F6.SMOOTH_SHADOW or name in SMOOTH_SHADOW:
            env['FERRYFILM_SMOOTH_SHADOW'] = '1'
        if threads:
            env['OMP_NUM_THREADS'] = str(threads)
        exe = RENDER
        if name in SMOOTH_SUN:              # (render.c: the sun's shadow without teeth along its edge; the renderer built with it)
            env['FERRYFILM_SMOOTH_SUN'] = '1'
            exe = RENDER_SUN
        subprocess.run([exe, scn, ppm, dep], check=True, env=env)
        rgb = np.asarray(Image.open(ppm).convert('RGB'), float) / 255.0
        dep_a = np.fromfile(dep, np.float32).reshape(size[1], size[0])
        post = dict(s.post)
        over = post.pop('over', None)
        out = P6.post(s, rgb, dep_a, **post)
        if over is not None:
            out = over(s, out, dep_a)
        for f in [ppm, scn, dep] + getattr(s, 'tmp_files', []):
            if os.path.exists(f):
                os.remove(f)
    tmp = out_png + '.tmp.png'
    Image.fromarray((np.clip(out, 0, 1) * 255 + 0.5).astype(np.uint8)).save(tmp)
    os.replace(tmp, out_png)
    print('frame %d (%s): %.1f s' % (i, name, time.time() - t0), flush=True)


SMOOTH_SHADOW = ()
# The shots drawn with the sun's smooth shadow: those of which no finished frame existed when the renderer got it (the title
# and the wall were drawn or under way; a shot is never half one and half the other). The clouds and the workshop are film6's own.
SMOOTH_SUN = tuple(x for x in os.environ.get('SUN_SHOTS', 'polish,creeper,tavern,tim,raph,quay,steer,catch,drop').split(',') if x)
RENDER_SUN = os.environ.get('OPENINGFILM_RENDER_SUN', os.path.join(os.path.dirname(RENDER), 'render_sun.exe'))


def table():
    rows = []
    for k, (name, a, what) in enumerate(SHOTS):
        b = SHOTS[k + 1][1] if k + 1 < len(SHOTS) else TOTAL
        heard = ['%s: "%s"' % (who, w) for who, t, w in LINES.lines('English') if a <= round(t * FPS) < b]
        rows.append((name, a, b - 1, a / FPS, (b - a) / FPS, what, heard))
    return rows


# the frame that stands for each shot on the contact sheet
KEY = dict(title=100, wall=170, polish=232, creeper=285, tavern=370, tim=455, raph=540, quay=640, steer=730, catch=790, drop=845, above=880, back=965,
           shop=1020, hand=1058, glasses=1077, rainhouse=1140, window=1200, lightout=1250, bed=1345)
KEY['try'] = 925
FINISHED = ()


def sheet(folder, out, cols=4, cell=640):
    from PIL import Image, ImageDraw
    rows = table()
    ims = []
    for r in rows:
        p = os.path.join(folder, 'f%04d.png' % KEY[r[0]])
        ims.append(Image.open(p).convert('RGB') if os.path.exists(p) else Image.new('RGB', (640, 360), (40, 0, 0)))
    w = cell; h = cell * 9 // 16
    band = 30
    S = Image.new('RGB', (cols * w, ((len(ims) + cols - 1) // cols) * (h + band)), (16, 16, 20))
    d = ImageDraw.Draw(S)
    for k, (im, r) in enumerate(zip(ims, rows)):
        x, y = (k % cols) * w, (k // cols) * (h + band)
        S.paste(im.resize((w, h), Image.LANCZOS), (x, y))
        name, a, b, t0, dur = r[:5]
        d.text((x + 6, y + h + 3), '%d  %s   %.2f s - %.2f s   frames %d-%d   (still: frame %d)' % (k + 1, name, t0, t0 + dur, a, b, KEY[name]), fill=(235, 235, 215))
        d.text((x + 6, y + h + 15), SCENE_OF[name] + ('   FINISHED' if name in FINISHED else '   rough') + ('   ' + r[6][0][:70] if r[6] else ''), fill=(200, 170, 120))
    S.save(out)


def mp4(folder, wav, out, a=0, b=TOTAL - 1, scale=1, step=1, crf=18):
    """Frames a .. b of a folder (every step-th, each held step frames) with their part of the sound, as an mp4 to look at."""
    cmd = [F6.FFMPEG, '-v', 'error', '-y', '-framerate', '%g' % (FPS / step), '-start_number', str(a), '-i', os.path.join(folder, 'f%04d.png'),
           '-ss', '%.4f' % (a / FPS), '-t', '%.4f' % ((b - a + 1) / FPS), '-i', wav, '-frames:v', str(b - a + 1), '-r', str(FPS)]
    if step != 1:
        raise SystemExit('step: render every frame, or use frames --hold')
    if scale != 1:
        cmd += ['-vf', 'scale=iw*%d:ih*%d:flags=lanczos' % (scale, scale)]
    cmd += ['-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-crf', str(crf), '-c:a', 'aac', '-b:a', '192k', out]
    subprocess.run(cmd, check=True)
    print('wrote', out)


def main(argv):
    def opt(name, default):
        return argv[argv.index(name) + 1] if name in argv else default
    size = tuple(int(v) for v in opt('--size', '640x360').split('x'))
    ss = int(opt('--ss', '1'))
    threads = opt('--threads', os.environ.get('OMP_NUM_THREADS', '3'))
    if argv[0] == 'still':
        render_frame(int(argv[1]), argv[2], size, ss, threads=threads)
    elif argv[0] == 'frames':
        from concurrent.futures import ThreadPoolExecutor
        out = argv[1]; os.makedirs(out, exist_ok=True)
        todo = []
        for part in opt('--only', '0-%d' % (TOTAL - 1)).split(','):
            a, b = (int(v) for v in part.split('-'))
            todo += [i for i in range(a, b + 1, int(opt('--step', '1'))) if '--redo' in argv or not os.path.exists(os.path.join(out, 'f%04d.png' % i))]
        with ThreadPoolExecutor(int(opt('--jobs', '1'))) as ex:
            list(ex.map(lambda i: render_frame(i, os.path.join(out, 'f%04d.png' % i), size, ss, threads=threads), todo))
        print('rendered', len(todo), 'frames to', out)
    elif argv[0] == 'keys':             # one still a shot, for the contact sheet
        out = argv[1]; os.makedirs(out, exist_ok=True)
        for n in (opt('--shots', '').split(',') if '--shots' in argv else [r[0] for r in SHOTS]):
            render_frame(KEY[n], os.path.join(out, 'f%04d.png' % KEY[n]), size, ss, threads=threads)
    elif argv[0] == 'sheet':
        sheet(argv[1], argv[2], int(opt('--cols', '4')))
    elif argv[0] == 'mp4':
        a, b = (int(v) for v in opt('--only', '0-%d' % (TOTAL - 1)).split('-'))
        mp4(argv[1], argv[2], argv[3], a, b, int(opt('--scale', '1')), crf=int(opt('--crf', '18')))
    elif argv[0] == 'table':
        for name, a, b, t, d, what, heard in table():
            print('%-9s %4d-%4d  %5.2f s  %4.1f s  %s%s' % (name, a, b, t, d, what, ''.join('\n' + ' ' * 36 + h for h in heard)))
    else:
        print(__doc__)


if __name__ == '__main__':
    main(sys.argv[1:])
