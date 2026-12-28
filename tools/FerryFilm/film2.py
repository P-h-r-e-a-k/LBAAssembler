"""Film 2, "The Spell" (SPELL1): the Weather Wizard pours his storm-in-a-pot back into the sky from the top of Citadel's
lighthouse, on the stormy night of chapter 1 -- Raph, Zoe and Twinsen with him. The rain eases, the clouds churn and thin a
little, and for a moment three far-off craft glide over a gap in them: Zoe sees them; by the time Twinsen looks, they're
gone. In the place of the game's own film SORT (the spell: its sunrise, and the Esmers landing in town), which the mod's story
has no room for: after it the Wizard says the storm will clear by morning, Raph goes back to the track, and Zoe asks Twinsen
about the lights.

It is two films of the same frames but for Twinsen's clothes: SPELL1 with him in his racing overalls, SPELL2 (--outfit
everyday) in his jumper and jeans, for the player who climbs the lighthouse before fetching the overalls from the museum (the
story's script plays the one that matches -- RaceTrackStory.Chapters.cs, Lighthouse). The frames he is not in (the bolt's shot,
the sky's two and the last, black: 91 of the 485) are the same pictures in both.

    film2.py frames <out folder> [--only a-b] [--size WxH] [--ss n] [--jobs n] [--work folder] [--outfit suit|everyday]
    film2.py still <frame> <out.png> [--size WxH] [--ss n] [--outfit suit|everyday]

15 frames a second, as the game's own films. The storyboard is SHOTS below; frame(i) builds a frame's scene, post() adds what
is drawn over the rendered picture (the storm's smoke, the craft, the lamps' glow, the rain).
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
import models3 as M3       # noqa: E402
import lighthouse as LH    # noqa: E402

FPS = 15
ASSETS = os.environ.get('SPELLFILM_ASSETS', 'E:/dump/TEMP/lighthousefilm/assets')
RENDER = os.environ.get('SPELLFILM_RENDER', 'E:/dump/TEMP/lighthousefilm/work/render.exe')
WORK = os.environ.get('SPELLFILM_WORK', 'E:/dump/TEMP/lighthousefilm/work')
# (what Twinsen wears: 'suit', his racing overalls -- SPELL1 -- or 'everyday', the game's body 0 -- SPELL2; --outfit sets it)
OUTFIT = os.environ.get('SPELLFILM_OUTFIT', 'suit')
FLOOR = LH.FLOOR
M2.BROW_K = 0.0          # (brows of one smooth piece: at 1920x1080 the joints' beads show)

# the storyboard: (name, frames)
SHOTS = [
    ('storm', 57),      # night, wind and rain: the lighthouse's top from the sea, four figures on its balcony, the town's lights beyond
    ('pot', 74),        # on the balcony: the Wizard holds up his storm-in-a-pot; the others lean in; he heaves at the cork -- pop
    ('close', 36),      # the pot, close: a little thundercloud bubbling and sparking in it; Twinsen and Zoe peering in; his look at us
    ('pour', 60),       # his face: he swings it out at arm's length and tips it over -- and the storm pours up out of it, into the sky
    ('bolt', 26),       # behind him, the sky over the town: it reaches the clouds -- a great crack of lightning
    ('jump', 39),       # the four in its light: they cringe -- the crack -- Raph's ears shoot up, Twinsen's pony tail stands on end
    ('sky', 40),        # the gap in the clouds, close (a long lens): the rain eases; three dark craft glide over it, lights round their rims
    ('zoe', 54),        # Zoe sees them, points, tugs Twinsen's arm; he's watching the Wizard; he turns to look up
    ('gone', 24),       # the gap: closing. No lights
    ('end', 75),        # Twinsen blinks, shrugs; Zoe frowns at the sky; the Wizard dusts off his hands, Raph shakes his ears; out
]
TOTAL = sum(n for _, n in SHOTS)


def shot_of(i):
    for name, n in SHOTS:
        if i < n:
            return name, i, n
        i -= n
    return SHOTS[-1][0], SHOTS[-1][1] - 1, SHOTS[-1][1]


def shot_start(name):
    a = 0
    for nm, n in SHOTS:
        if nm == name:
            return a
        a += n
    raise KeyError(name)


# ---------------------------------------------------------------- the set
# where they stand (film world: see lighthouse.py), the way each faces (degrees: 0 faces +z, south; 180 north)
WIZ_AT, WIZ_YAW = vec(-0.40, FLOOR, -0.26), 182.0
TW_AT, TW_YAW = vec(-0.05, FLOOR, 0.06), 186.0
ZOE_AT, ZOE_YAW = vec(0.23, FLOOR, 0.13), 182.0
RAPH_AT, RAPH_YAW = vec(0.61, FLOOR, 0.17), 212.0
WALL_LAMP = vec(LH.LAMP[0] - 0.13, FLOOR + 1.28, 0.66)      # on the lamp room's wall, south of its door
TOWN_LIGHTS = None
LAMP_CLEAR = 0.062      # a lantern's light is shaded by what stands this far from its flame or further: its cap, fount and wires, not its glass


def place(at, yaw):
    return T(*at) @ Ry(yaw)


def sky_dir(az, el):
    """A direction from its bearing (degrees from north toward east) and its height (degrees)."""
    a, e = math.radians(az), math.radians(el)
    return vec(math.sin(a) * math.cos(e), math.sin(e), -math.cos(a) * math.cos(e))


GAP = sky_dir(-8, 38)          # the gap that opens over the town, north
FLASH = sky_dir(0, 36)


def town_lights(path):
    """Lit windows and street lamps in the town (the island's houses north of the lighthouse): small glowing squares on the
    island's walls, written once as a .tri of their own (drawn by their colour, as they are)."""
    from scenelib import read_tri
    mats, tris = read_tri(os.path.join(ASSETS, 'citadel_film.tri'))
    v = tris['v'][:, :, :3].astype(float) / 1000.0
    v[:, :, 0] -= LH.ORIGIN[0]; v[:, :, 2] -= LH.ORIGIN[2]
    c = v.mean(1)
    n = np.cross(v[:, 1] - v[:, 0], v[:, 2] - v[:, 0]); n /= np.linalg.norm(n, axis=1)[:, None] + 1e-9
    d = np.hypot(c[:, 0], c[:, 2])
    r = np.random.default_rng(1997)
    pick = np.where((np.abs(n[:, 1]) < 0.15) & (d > 12) & (d < 120) & (c[:, 1] > 0.6) & (c[:, 1] < 4.5) & (c[:, 2] < 5))[0]
    r.shuffle(pick)
    out = []
    used = []
    for i in pick:
        p = c[i]
        if any(np.hypot(*(p[[0, 2]] - q[[0, 2]])) < 1.2 for q in used):
            continue
        used.append(p)
        nn = n[i]
        if np.dot(nn, -p) < 0:            # (facing the lighthouse's side)
            nn = -nn
        side = unit(np.cross(nn, (0, 1, 0)))
        q = p + nn * 0.03
        wv, hv = 0.11 + 0.06 * r.random(), 0.16 + 0.06 * r.random()
        corners = [q - side * wv + vec(0, -hv, 0), q + side * wv + vec(0, -hv, 0), q + side * wv + vec(0, hv, 0), q - side * wv + vec(0, hv, 0)]
        m = 0 if r.random() < 0.75 else 1
        out.append((m, [corners[0], corners[1], corners[2]])); out.append((m, [corners[0], corners[2], corners[3]]))
        if len(used) >= 140:
            break
    write_tri(path, [(255, 190, 110), (255, 226, 160)], out)
    return len(used)


def set_dressing(s, t, look, flash=0.0, rain=1.0, gap_open=0.0, churn=0.0, cover=0.86, lights=()):
    """The night, the island, the lighthouse's top and its lamps. flash: lightning's light (0..1+); lights: the strange lights
    (directions) this frame."""
    s.set_night(cover=cover, churn=churn, scale=0.85, speed=0.035,
                cloud_dark=srgb(30, 34, 48), cloud_lit=srgb(78, 86, 108), town_glow=srgb(70, 46, 26),
                flash_dir=tuple(FLASH), flash_col=tuple(vec(0.55, 0.6, 0.75) * flash), flash_spread=0.8,
                gap_dir=tuple(GAP), gap_size=0.22, gap_open=gap_open, stars=0.9 * gap_open,
                amb_add=tuple(vec(0.10, 0.11, 0.14) * flash))
    s.zenith = vec(*srgb(14, 18, 30)); s.horizon = vec(*srgb(40, 46, 62)); s.fog_col = vec(*srgb(40, 46, 60))
    s.fog_density = 0.010 + 0.008 * rain
    # the moon behind the clouds (a cool light from above), and lightning's light from its bolt's side
    s.sun_dir = unit(vec(-0.25, 0.85, -0.45) * (1 - min(1.0, flash)) + FLASH * min(1.0, flash))
    s.sun_col = vec(0.16, 0.18, 0.26) + vec(1.7, 1.85, 2.3) * flash
    s.wave_amp = 2.2; s.wave_scale = 1.6
    s.sea_deep = vec(*srgb(6, 14, 24)); s.sea_scatter = vec(*srgb(12, 30, 40))
    s.sea_drift = (0.4 * t, -0.9 * t)
    s.exposure = 1.0
    s.mesh(os.path.join(ASSETS, 'citadel_film.tri'), T(-LH.ORIGIN[0], 0, -LH.ORIGIN[2]) @ Sc(0.001), flags=PRELIT, gain=1.0)
    global TOWN_LIGHTS
    tl = os.path.join(ASSETS, 'town_lights.tri')
    if not os.path.exists(tl):
        town_lights(tl)
    s.mesh(tl, np.eye(4), flags=GLOW, gain=2.2)
    for name, (path, spec, shin) in LH.build(ASSETS).items():
        s.mesh(path, np.eye(4), smooth_deg=0, spec=spec, shin=shin, flags=GLOW if False else 0)
    # the wall lamp by the door: a lantern on an iron bracket
    with s.push(T(*WALL_LAMP)):
        s.capsule('wall_bracket', 'lantern_iron', (0.13, 0.12, 0), (0.0, 0.12, 0), 0.008)
        s.capsule('wall_bracket', 'lantern_iron', (0.13, -0.05, 0), (0.06, 0.12, 0), 0.006)
        flame = M2.lantern(s, T(0, 0.08, 0), name='wall_lantern')
    flick = 1.0 + 0.06 * math.sin(t * 23.0) + 0.04 * math.sin(t * 37.0 + 1.0)
    s.lamp(flame, vec(4.2, 2.6, 1.2) * flick, radius=0.05, rng=0.9, shadow=2, clear=LAMP_CLEAR)
    # a cool fill from the sky over the sea (the clouds' own light), no shadow
    s.lamp(vec(-6.0, 12.0, -4.0), vec(0.9, 1.0, 1.35) * 0.22, radius=0.5, rng=9.0, shadow=False)
    for d in lights:
        s.sky_light(d, vec(2.2, 2.4, 3.0), size=0.009, halo=4.0)
    # the telescope on the west parapet (CitadelProps.RailScope: a brass glass on a bracket, aimed out to sea)
    with s.push(T(-0.696, LH.PARAPET_TOP, 1.05) @ Ry(250)):
        g = 'scope'
        s.cyl(g, 'iron', (0, 0, 0), (0, 0.16, 0), 0.02, rnd=0.005)
        s.sphere(g, 'brass', (0, 0.17, 0), 0.03)
        with s.push(T(0, 0.19, 0) @ Rx(-80)):
            s.ccone(g, 'brass', (0, -0.18, 0), (0, 0.22, 0), 0.03, 0.042, rnd=0.006)
            s.cyl(g, 'iron', (0, 0.18, 0), (0, 0.235, 0), 0.046, rnd=0.006)


# ---------------------------------------------------------------- the heads: the later films' (models3), with this film's brows
def brow_dz(rad, thick, gap, up, amp):
    """How far forward a brow goes to lie on the lid's cap and not in it (models2.brows' dz): the cap's front at the brow's
    height. Raised over the cap's top, it stands a little before it."""
    ly, lz = rad[1] * 1.08 + thick, rad[2] * 1.08 + thick
    y = rad[1] + gap + up * amp * 0.016 + 0.005
    return max(-0.016, lz * math.sqrt(max(0.0, 1 - (y / ly) ** 2)) + 0.004 - rad[2] * 0.5)


def tw_head(s, p):
    """Twinsen's head: models3's, and brows over its eyes (this film's acting is half in them)."""
    q = dict(p)
    q['mouth_wide'] = q.get('mouth_wide', 1.0) * (1 - 0.5 * min(1.0, q.get('mouth_open', 0.0)))     # (a gasp: an O, not a grin)
    M3.twinsen_head(s, q)
    big = q.get('eye_big', 1.0)
    ec = [vec(-0.07, 0.056, 0.084), vec(0.07, 0.056, 0.084)]
    er = vec(0.053 * (0.94 + 0.06 * big), 0.066 * big, 0.048)
    M2.brows(s, 'tw', ec, er, 'brow', q.get('brow_up', 0.0), q.get('brow_in', 0.0), q.get('brow_asym', 0.0), r=0.0068, gap=-0.004,
             dz=brow_dz(er, 0.0055, -0.004, q.get('brow_up', 0.0), 0.8), amp=0.8)


def zoe_head(s, p):
    """Zoe's head: models3's (the game's own films' Zoe), and thin brows."""
    q = dict(M3.ZOE_POSE); q.update(p)
    M3.zoe_head(s, q)
    big = q['eye_big']
    ec = [vec(-0.041, 0.03, 0.074), vec(0.041, 0.03, 0.074)]
    er = vec(0.04 * (0.94 + 0.06 * big), 0.046 * big, 0.036)
    M2.brows(s, 'zo', ec, er, 'zo_hair_dark', q.get('brow_up', 0.0), q.get('brow_in', 0.0), q.get('brow_asym', 0.0), r=0.004, gap=-0.003,
             dz=brow_dz(er, 0.0036, -0.003, q.get('brow_up', 0.0), 0.6), flick=0.4, amp=0.6)


def raph_head(s, p):
    q = dict(M3.BUN_POSE); q.update(p)
    M3.bunny3_head(s, 'rp', q, **M3.RAPH_FUR)


def wiz_head(s, p):
    q = dict(M3.BUN_POSE); q.update(p)
    M3.bunny3_head(s, 'wz', q, **M3.BUN_FUR)


def round_shoulders(s, body, arms, f=0.5, k=0.05):
    """An arm is a group of solids of its own (or it would grow into the chest wherever it lay against it), and so meets the
    body in a crease. The top of each upper arm (the first solid of each half of `arms`: a round cone from the shoulder) is put
    into the body's group as well, a little thinner, where it blends: the crease is a rounded shoulder."""
    prims = s.groups.get(arms, [])
    n = len(prims) // 2
    for kind, _mat, op, _, params, m in (prims[0], prims[n]) if n else ():
        if kind != RCONE or op != UNION:
            continue
        r1, r2, h = params[0], params[1], params[2]
        # (of the body's own stuff: Zoe's bare arm would smear skin down her dress)
        s.groups[body].append((RCONE, s.groups[body][0][1], UNION, k * s.kmul, [r1 - 0.006, lerp(r1, r2, f) - 0.006, h * f, 0, 0, 0, 0, 0], m))


def mark(name, u=0.0):
    """The film's time (seconds) u into a shot."""
    return shot_start(name) / FPS + u


def hs(pos, fw, palm, curl=0.4, spread=0.3):
    """A hand's state: its palm's place (the hips' frame), the way its fingers point, the way its palm faces, its curl, spread."""
    return np.array(list(pos) + list(unit(fw)) + list(unit(palm)) + [curl, spread], float)


def set_hand(pose, key, st):
    pose[key] = st[0:3]; pose[key + '_fw'] = unit(st[3:6]); pose[key + '_palm'] = unit(st[6:9])
    pose[key + '_curl'] = float(st[9]); pose[key + '_spread'] = float(st[10])


def gust(t, k=0.0):
    """The wind's strength (about 0..1), gusting."""
    return 0.55 + 0.25 * math.sin(t * 1.3 + k) + 0.2 * math.sin(t * 3.1 + 1.7 + k) + 0.08 * math.sin(t * 7.3 + k * 2)


def pulses(t, marks, tau=0.09):
    """Flashes: [(when, how bright)], each dying away."""
    v = 0.0
    for at, peak in marks:
        if t >= at:
            v += peak * math.exp(-(t - at) / tau)
    return v


def blinks(t, *ats):
    return min(1.0, sum(0.9 * M2.blink(t, a) for a in ats))


# the film's marks (seconds)
SHOW = (mark('pot', 0.4), mark('pot', 1.3))      # he holds it up to show them
GRAB = mark('pot', 2.0)                          # his hand to the cork
POP = mark('pot', 44 / FPS)                      # (on a frame: 2.93 s in)
STRAIN = (mark('pot', 2.3), POP)                 # he heaves at it: leaning back, squeezing his eyes, trembling
RAISE = (mark('pour', 0.1), mark('pour', 1.0))
TIP = (mark('pour', 1.0), mark('pour', 1.6))
STREAM = (mark('pour', 1.3), mark('pour', 3.6))
LIFT_OFF = (mark('bolt', 0.0), mark('bolt', 0.6))
BOLT = mark('bolt', 0.6)
CRINGE = mark('jump', 0.0)                       # the cut to them, in the bolt's light: they cringe, waiting for it
JOLT = mark('jump', 0.2)                         # the thunder's crack: they jump
LIGHTS = (mark('sky', 0.45), mark('zoe', 1.2))
FLASHES = [(1.3, 0.22), (1.45, 0.12), (3.4, 0.14), (BOLT - 0.42, 0.12), (BOLT - 0.25, 0.22), (BOLT - 0.12, 0.18), (BOLT, 1.1), (BOLT + 2 / FPS, 1.3), (BOLT + 4 / FPS, 0.5), (BOLT + 7 / FPS, 0.25), (CRINGE, 0.6), (JOLT, 0.55), (JOLT + 2 / FPS, 0.3),
           (mark('sky', 1.6), 0.12), (mark('end', 2.6), 0.1)]


def flash_at(t):
    return pulses(t, FLASHES)


def rain_at(t):
    return keys(t, [(mark('sky', 0.1), 1.0), (mark('sky', 2.4), 0.38), (mark('end', 2.0), 0.3)])


def sky_state(t):
    """The deck: (cover, churn, gap_open)."""
    churn = keys(t, [(BOLT, 0.0), (mark('sky', 2.2), 1.1), (mark('end', 5.0), 1.5)])
    gap = keys(t, [(BOLT + 0.8, 0.0), (mark('sky', 0.5), 0.9), (mark('zoe', 1.8), 0.9), (mark('gone', 1.4), 0.4), (mark('end', 3.0), 0.3)])
    cover = keys(t, [(BOLT, 0.86), (mark('sky', 0.6), 0.8)])
    return cover, churn, gap


def lights_fade(t):
    a, b = LIGHTS
    return min(1.0, max(0.0, (t - a) / 0.35)) * min(1.0, max(0.0, (b - t) / 0.35))


def crafts(t):
    """The three craft over the gap: small and far off, in a loose line, gliding east across it, there and gone. Each: its
    direction now and a moment ago (its heading), its size, how much of it shows."""
    a, b = LIGHTS
    if t < a or t > b:
        return []
    def at(x, j, daz, del_):
        f = (x - a) / (b - a)
        az = -16 + 26 * f + daz + 0.4 * math.sin(x * 1.6 + j)
        el = 38.5 + del_ + 0.6 * math.sin(f * 3.0 + j) - 3 * f
        return sky_dir(az, el)
    out = []
    for j, (daz, del_, size) in enumerate(((0.0, 0.0, 1.0), (-7.5, 2.2, 0.86), (-14.0, -1.2, 0.76))):
        out.append(dict(d=at(t, j, daz, del_), was=at(t - 0.1, j, daz, del_), size=size, fade=lights_fade(t), phase=1.3 * j, t=t))
    return out


CRAFT_R = 0.05       # the nearest one's half-width, radians


def craft_layer(s, img, depth, crafts, flash=0.0):
    """The craft drawn over the sky (only where the picture is sky): each a dark saucer -- a lens with a little dome -- the
    moon's light on its top, a rim of tiny lights chasing round its edge, a soft glow under it and a beacon pulsing beneath."""
    if not crafts:
        return img
    H, W = img.shape[:2]
    fw = unit(s.target - s.eye); rt = unit(np.cross(fw, s.up)); up = np.cross(rt, fw)
    th = math.tan(math.radians(s.fov) / 2)
    foc = (H / 2) / th
    def to_px(d):
        z = float(d @ fw)
        return (float(d @ rt) / z / (th * W / H) + 1) * 0.5 * W, (1 - float(d @ up) / z / th) * 0.5 * H, z
    sky = depth > 1e8
    for c in crafts:
        px, py, z = to_px(c['d'])
        if z < 0.2:
            continue
        qx, qy, _ = to_px(c['was'])
        R = CRAFT_R * c['size'] * foc / z
        hx, hy = px - qx, py - qy
        bank = -math.degrees(math.atan2(-hy, max(1e-3, abs(hx)))) * 0.6 + 5 * math.sin(c['t'] * 1.9 + c['phase'])
        ca, sa = math.cos(math.radians(bank)), math.sin(math.radians(bank))
        box = int(R * 2.2) + 3
        x0, x1 = int(max(0, px - box)), int(min(W, px + box)); y0, y1 = int(max(0, py - box)), int(min(H, py + box))
        if x0 >= x1 or y0 >= y1:
            continue
        S = 3                                          # (3 x 3 samples a pixel)
        yb0, yb1 = max(y0, int(py - R * 1.15 - 2)), min(y1, int(py + R * 1.15 + 3))      # (the rows the craft itself is in)
        if yb0 >= yb1:
            continue
        yy, xx = np.mgrid[yb0:yb1:1.0 / S, x0:x1:1.0 / S].astype(np.float32)
        dx, dy = (xx + 0.5 / S - px) / R, -(yy + 0.5 / S - py) / R
        lx, ly = dx * ca + dy * sa, -dx * sa + dy * ca          # the craft's own: x along it, y up
        def cover(m):
            return m.reshape(yb1 - yb0, S, x1 - x0, S).mean(axis=(1, 3))
        def cover3(m):
            return m.reshape(yb1 - yb0, S, x1 - x0, S, 3).mean(axis=(1, 3))
        lens = np.where(ly >= 0, (lx ** 2 + (ly / 0.27) ** 2) <= 1, (lx ** 2 + (ly / 0.17) ** 2) <= 1)
        dome = ((lx / 0.37) ** 2 + ((ly - 0.16) / 0.3) ** 2 <= 1) & (ly > 0.1)
        solid = lens | dome
        fade = c['fade']
        m = sky[y0:y1, x0:x1] * fade
        fl = min(1.0, flash)
        dark = np.array([0.035, 0.04, 0.055], np.float32)
        moon = (np.array([0.30, 0.34, 0.44]) + np.array([0.5, 0.55, 0.65]) * fl).astype(np.float32)
        top = np.clip(ly / 0.42, 0, 1) * (0.55 + 0.45 * np.clip(-lx, 0, 1))
        col = dark[None, None, :] + moon[None, None, :] * (top * 0.9)[:, :, None]
        if R >= 28:
            # (large enough in the picture to show what it is made of: a hull of plates, a rim, a glass dome on a collar with
            # lit ports, a dish under it -- seen a little from above, as its rim's lights are)
            def hgt(rho):
                return 0.27 * np.sqrt(np.clip(1 - rho * rho, 0, 1))
            def paint(mask, rgb, a=1.0):
                w = (mask * a)[:, :, None]
                col[:] = col * (1 - w) + np.asarray(rgb, float)[None, None, :] * w
            w0 = max(0.006, 0.9 / R)                   # (a seam's half-width: never under a pixel's)
            hull = lens & ~dome & (ly > 0.03)
            # the upper hull's plates: two rings round it and seams down it from the collar to the rim
            seam = np.zeros(lx.shape, bool)
            for rho in (0.6, 0.84):
                yc = hgt(rho) - 0.1 * np.sqrt(np.clip(rho * rho - lx * lx, 0, None))
                seam |= (np.abs(ly - yc) < w0) & (np.abs(lx) < rho)
            for k in range(9):
                sa_ = math.radians(196 + 148 * k / 8.0)
                ax_, ay_ = 0.38 * math.cos(sa_), hgt(0.38) + 0.038 * math.sin(sa_)
                bx_, by_ = 0.985 * math.cos(sa_), hgt(0.985) + 0.0985 * math.sin(sa_)
                ex, ey = bx_ - ax_, by_ - ay_
                tt = np.clip(((lx - ax_) * ex + (ly - ay_) * ey) / (ex * ex + ey * ey), 0, 1)
                seam |= np.hypot(lx - (ax_ + ex * tt), ly - (ay_ + ey * tt)) < w0 * 0.8
            paint(seam & hull, dark * 0.5, 0.75)
            # (each plate a little lighter toward its upper edge: the rings read as steps)
            for rho in (0.6, 0.84):
                yc = hgt(rho) - 0.1 * np.sqrt(np.clip(rho * rho - lx * lx, 0, None))
                lip = np.clip(1 - (yc - ly) / 0.03, 0, 1) * (ly < yc - w0) * (np.abs(lx) < rho) * hull
                col += (moon * 0.10)[None, None, :] * lip[:, :, None]
            # the rim: a band of brighter metal, a thin bright edge along its top
            band = lens & (np.abs(ly) < 0.04)
            paint(band, dark * 1.5 + moon * 0.16 * (0.6 + 0.4 * np.clip(-lx, 0, 1))[:, :, None], 1.0)
            paint(lens & (ly > 0.032) & (ly < 0.032 + 2 * w0), dark + moon * 0.55, 0.8)
            # the underside: darker, the dish's blue light spreading over it from the middle
            under = lens & (ly < -0.04)
            paint(under, dark * 0.7, 1.0)
            spread = np.clip(1 - np.abs(lx) / 0.8, 0, 1) ** 1.5 * np.clip(-ly / 0.17, 0, 1)
            col += np.array([0.10, 0.20, 0.42])[None, None, :] * (spread * under)[:, :, None]
            dish = ((lx / 0.26) ** 2 + ((ly + 0.15) / 0.04) ** 2) <= 1
            paint(dish & lens, np.array([0.45, 0.75, 1.1]), 1.0)
            # the dome: dark glass on a collar, lit from inside, the sky's light in a streak on its shoulder
            paint(dome, np.array([0.03, 0.06, 0.08]) + moon * 0.10, 1.0)
            inner = np.clip(1 - (ly - 0.1) / 0.3, 0, 1) ** 2 * np.clip(1 - (lx / 0.37) ** 2, 0, 1)
            col += np.array([0.16, 0.34, 0.36])[None, None, :] * (inner * dome)[:, :, None]
            q = ((lx + 0.05) / 0.30) ** 2 + ((ly - 0.17) / 0.245) ** 2
            streak = dome & (q > 0.62) & (q < 0.80) & (lx < -0.04) & (ly > 0.2)
            paint(streak, moon * 1.5, 0.7)
            collar = (np.abs(lx) < 0.385) & (ly > 0.085) & (ly < 0.135) & solid
            paint(collar, dark * 1.4 + moon * 0.2, 1.0)
            for k in range(7):                         # its ports: warm, lit
                cxp = -0.30 + 0.10 * k
                paint((np.hypot(lx - cxp, (ly - 0.11) * 1.15) < 0.021) & solid, np.array([1.0, 0.82, 0.45]) * (0.7 + 0.3 * math.sin(c['t'] * 2.3 + k * 1.9 + c['phase'])), 1.0)
            # a mast on the dome
            mast = (np.abs(lx) < w0 * 0.8) & (ly > 0.44) & (ly < 0.60)
            solid = solid | mast
            paint(mast, dark * 1.6 + moon * 0.2, 1.0)
        else:
            rim = (np.abs(ly) < 0.05) & lens
            col += np.array([0.08, 0.09, 0.12])[None, None, :] * rim[:, :, None]
        body = cover(solid.astype(np.float32))
        a = body * m[yb0 - y0:yb1 - y0] * (0.96 if R >= 28 else 0.9)
        reg = img[yb0:yb1, x0:x1]
        colp = cover3(col * solid[:, :, None]) / np.maximum(body, 1e-6)[:, :, None]
        reg[:] = reg * (1 - a[:, :, None]) + colp * a[:, :, None]
        reg = img[y0:y1, x0:x1]
        yy1, xx1 = np.mgrid[y0:y1, x0:x1]
        def gauss(cx, cy, rx, ry):
            gx, gy = cx * ca - cy * sa, cx * sa + cy * ca
            ex, ey = px + gx * R, py - gy * R
            return np.exp(-(((xx1 + 0.5 - ex) / max(0.6, rx * R)) ** 2 + ((yy1 + 0.5 - ey) / max(0.6, ry * R)) ** 2))
        # the glow under it, and a faint haze round it (so it shows against the dark)
        reg += (gauss(0, -0.32, 0.95, 0.42) * 0.22)[:, :, None] * np.array([0.35, 0.55, 0.95]) * m[:, :, None]
        reg += (gauss(0, 0.0, 1.7, 0.9) * 0.07)[:, :, None] * np.array([0.5, 0.6, 0.8]) * m[:, :, None]
        # the rim lights along its front edge, chasing round (large: more of them, each a small lamp in a halo)
        cols = (np.array([1.0, 0.93, 0.75]), np.array([0.55, 0.9, 1.0]), np.array([1.0, 0.72, 0.35]))
        nl = 11 if R >= 28 else 7
        for k in range(nl):
            ang = math.pi + 0.35 + (math.pi - 0.7) * k / (nl - 1.0)
            cx, cy = math.cos(ang) * 0.93, -0.02 + 0.09 * math.sin(ang)
            b = 0.3 + 0.7 * (0.5 + 0.5 * math.cos(2 * math.pi * (c['t'] * 1.7 - k / float(nl)) + c['phase'])) ** 3
            if R >= 28:
                rr = 0.034
                reg += (gauss(cx, cy, rr, rr) ** 2 * 2.2 * b)[:, :, None] * cols[k % 3] * m[:, :, None]
                reg += (gauss(cx, cy, rr * 3.2, rr * 3.2) * 0.45 * b)[:, :, None] * cols[k % 3] * m[:, :, None]
            else:
                rr = max(0.75, 0.075 * R) / R
                reg += (gauss(cx, cy, rr, rr) * 1.6 * b)[:, :, None] * cols[k % 3] * m[:, :, None]
        # the beacon beneath: slow, pale
        bb = 0.4 + 0.6 * max(0.0, math.sin(c['t'] * 3.1 + c['phase'])) ** 4
        rb = max(0.8, 0.09 * R) / R
        reg += (gauss(0, -0.2, rb, rb) * 1.3 * bb)[:, :, None] * np.array([0.8, 0.95, 1.0]) * m[:, :, None]
        if R >= 28:                                    # (and the mast's lamp, red, winking)
            wink = 0.25 + 0.75 * (math.sin(c['t'] * 7.0 + c['phase'] * 2) > 0.2)
            reg += (gauss(0, 0.61, 0.03, 0.03) * 1.6 * wink)[:, :, None] * np.array([1.0, 0.25, 0.2]) * m[:, :, None]
    return img


def bolt_dirs(seed=3):
    """The great bolt: from where the storm went into the clouds, jagged, down over the town to the sea; and two branches."""
    r = np.random.default_rng(seed)
    main = []
    az, el = -6.0, 48.0
    for k in range(16):
        main.append(sky_dir(az, el))
        az += r.normal(1.2, 2.2); el -= 2.9 + r.normal(0, 0.8)
    def branch(at, n, daz, delv):
        out = []
        az, el = math.degrees(math.atan2(main[at][0], -main[at][2])), math.degrees(math.asin(main[at][1]))
        for k in range(n):
            out.append(sky_dir(az, el))
            az += daz + r.normal(0, 1.2); el -= delv + r.normal(0, 0.8)
        return out
    return main, branch(5, 8, -2.6, 2.2), branch(10, 5, 2.4, 1.8)


BOLT_PATHS = bolt_dirs()


# ---------------------------------------------------------------- the storm's smoke: puffs drawn over the picture (see smoke())
# a puff: (centre, radius, alpha, glow (rgb added in its middle: its lightning), seed)
def pot_smoke(t, mouth, up, peek):
    """The little storm heaving out of the pot's mouth: puffs welling up, swelling and thinning, sparks among them."""
    out = []
    for j in range(9):
        ph = (t * 0.8 + j / 9.0) % 1.0
        a = j * 2.4 + t * 0.7
        h = (0.01 + 0.09 * ph) * (0.4 + 0.6 * peek)
        side = unit(np.cross(up, (0.3, 0.1, 1.0)))
        side2 = np.cross(up, side)
        c = mouth + up * h + (side * math.cos(a) + side2 * math.sin(a)) * (0.012 + 0.03 * ph) * peek
        r = (0.016 + 0.03 * ph) * (0.5 + 0.5 * peek)
        alpha = min(1.0, (1 - ph) * 2.2) * min(1.0, ph * 8 + 0.3) * min(1.0, peek * 1.4)
        fl = 1.0 if math.sin(t * 29 + j * 3.1) > 0.75 else 0.0
        out.append((c, r, 0.9 * alpha, vec(0.5, 0.65, 1.1) * fl * alpha, j))
    for j in range(5):                               # sparks
        if math.sin(t * 13 + j * 2.3) > 0.1:
            ph = (t * 1.3 + j / 5.0) % 1.0
            a = j * 1.7 + t * 4
            c = mouth + up * (0.02 + 0.1 * ph * peek) + vec(math.cos(a), 0.3, math.sin(a)) * 0.04 * peek
            out.append((c, 0.004, 0.0, vec(3.0, 3.2, 4.0), 100 + j))
    return out


def pop_smoke(dt, mouth):
    """The puff as the cork pops."""
    out = []
    for k in range(8):
        a = k * 0.785 + 0.3
        c = mouth + vec(math.cos(a) * 0.3 * dt, 0.06 + 0.5 * dt - 0.2 * dt * dt, math.sin(a) * 0.3 * dt)
        out.append((c, 0.025 + 0.07 * dt, 0.9 * max(0.0, 1 - dt / 0.9), vec(0.6, 0.75, 1.2) * max(0.0, 1 - dt / 0.25), 200 + k))
    return out


def stream_smoke(t, a, m, b, amount, start, width=0.045):
    """The storm poured up: two strands of cloud twisting round each other as they rise from the pot's mouth (a), up (through
    m, a curve's control point) into the clouds (b), swelling as they go, lit by their own lightning, sparks round them."""
    def at(f):
        return (1 - f) ** 2 * a + 2 * (1 - f) * f * m + f * f * b
    def tangent(f):
        return unit(2 * (1 - f) * (m - a) + 2 * f * (b - m))
    rng = np.random.default_rng(23)
    n = 70
    jit = rng.normal(0, 1, (3, n, 2)); rad = 0.7 + 0.6 * rng.random((3, n)); fl = rng.random((3, n))
    out = []
    for strand in range(3):            # (two twisting strands, and a ragged core)
        for i in range(n):
            f = (i / (n - 1)) ** 1.5
            if f > amount or f < start:
                continue
            dn = tangent(f)
            side = unit(np.cross(dn, (0, 0, 1))); side2 = np.cross(dn, side)
            R = width * (0.4 + 10.0 * f + 16.0 * f ** 3) * (0.0 if strand == 2 else 1.0)
            ang = f * 30 - t * 5.0 + strand * math.pi
            r = width * (0.8 + 9.0 * f + 24.0 * f ** 3) * rad[strand, i] * (0.7 if strand == 2 else 1.0)
            r *= min(1.0, (amount - f) * 4 + 0.4)
            c = at(f) + (side * math.cos(ang) + side2 * math.sin(ang)) * R + (side * jit[strand, i, 0] + side2 * jit[strand, i, 1]) * r * 0.35
            alpha = 0.92 * min(1.0, (f - start) * 6 + 0.2) if start > 0 else 0.92
            g = vec(0.0, 0.0, 0.0)
            if fl[strand, i] < 0.3 and math.sin(t * 21 + i * 1.7 + strand * 2) > 0.3:
                g = vec(0.55, 0.7, 1.2)
            out.append((c, r, alpha, g, strand * 1000 + i))
    for j in range(30):                # sparks spiralling round it
        f = (((j / 30.0) + t * 0.32) % 1.0) ** 1.4
        if f > amount or f < start or math.sin(t * 17 + j * 2.1) < -0.4:
            continue
        dn = tangent(f)
        side = unit(np.cross(dn, (0, 0, 1))); side2 = np.cross(dn, side)
        ang = f * 22 + j * 2.2 + t * 6
        c = at(f) + (side * math.cos(ang) + side2 * math.sin(ang)) * width * (1.5 + 13 * f)
        out.append((c, 0.004 + 0.02 * f, 0.0, vec(3.0, 3.1, 3.8) if j % 2 else vec(3.6, 2.9, 1.4), 500 + j))
    return out


# ---------------------------------------------------------------- life: what moves of itself (breath, sway, blinks) and what
# follows through (heads settling after a turn, the body turning after the head, ears, hair, pony tail, hat, beard swinging on)
_SPRING = {}


def spring_w(taus, f, zeta):
    """A spring's weights over the past (taus seconds ago): a value seen through it lags, overshoots and settles (f its
    frequency, zeta its damping, under 1 it swings)."""
    key = (len(taus), float(taus[-1]), f, zeta)
    if key not in _SPRING:
        wn = 2 * math.pi * f
        wd = wn * math.sqrt(max(1e-4, 1 - zeta * zeta))
        h = np.exp(-zeta * wn * taus) * np.sin(wd * taus)
        _SPRING[key] = h / h.sum()
    return _SPRING[key]


class Hist:
    """A pose's recent past (its function sampled back over `window` seconds), to filter its values through springs."""
    def __init__(self, fn, t, window=1.6, n=48):
        self.taus = (np.arange(n) + 0.5) * (window / n)
        self.now = fn(t)
        self.ps = [fn(t - x) for x in self.taus]

    def f(self, key, f, zeta):
        return float(np.dot(spring_w(self.taus, f, zeta), [q[key] for q in self.ps]))

    def lag(self, key, f, zeta):
        """How far behind its value now the spring trails (what hangs from it swings the other way)."""
        return self.f(key, f, zeta) - self.now[key]


def auto_blink(t, seed):
    """Blinks every 2.3 to 4.6 seconds, as one does (each character its own seed)."""
    r = np.random.default_rng(seed)
    at = np.cumsum(r.uniform(2.3, 4.6, 16)) - r.uniform(0.5, 2.5)
    return max(M2.blink(t, a, 0.2) for a in at)


def alive(H, t, phase, lead=0.35, breath=0.1):
    """The pose now, alive: the head's turns eased and settling (a hair over, back), the body turning after the head, a breath,
    a little sway, a blink now and then."""
    p = dict(H.now)
    for k, f in (('head_yaw', 2.8), ('head_pitch', 3.2), ('head_roll', 2.8)):
        p[k] = H.f(k, f, 0.55)
    body = lead * H.f('head_yaw', 1.1, 0.8)
    p['twist'] = p.get('twist', 0.0) + body + 1.6 * math.sin(t * 0.61 + phase * 3)
    p['head_yaw'] -= body
    br = math.sin(2 * math.pi * t / 3.4 + phase)
    p['hunch'] = p.get('hunch', 0.0) + breath * br
    p['head_pitch'] += 1.2 * br
    p['lean'] = p.get('lean', 0.0) + 1.0 * math.sin(t * 0.83 + phase * 2)
    p['lids'] = min(1.0, p['lids'] + (1 - p['lids']) * auto_blink(t, int(phase * 100)) * (1 - p.pop('_noblink', 0.0)))
    return p


def wizard_alive(t):
    H = Hist(lambda x: wizard_pose(x)[0], t)
    p = alive(H, t, 0.3)
    p['hat_bend'] = H.f('hat_bend', 1.2, 0.3)
    p['hat_swing'] = -1.3 * H.lag('head_roll', 1.3, 0.25) + 0.9 * H.lag('head_yaw', 1.3, 0.25)
    p['beard_swing'] = 0.05 * H.lag('head_yaw', 1.6, 0.3) - 0.03 * H.lag('head_roll', 1.6, 0.3)
    p['beard_lift'] = H.f('beard_lift', 1.8, 0.35) + 0.02 * H.lag('head_pitch', 1.8, 0.3)
    return p


def twinsen_alive(t):
    H = Hist(lambda x: twinsen_pose(x)[0], t)
    p = alive(H, t, 1.7)
    p['tail_lift'] = min(1.15, H.f('tail_lift', 2.4, 0.3))
    soft = 1 - min(1.0, max(0.0, p['tail_lift']))
    p['tail_sway'] = H.f('tail_sway', 1.6, 0.3) + soft * max(-24.0, min(24.0, 1.5 * H.lag('head_roll', 1.6, 0.3)))
    p['tail_turn'] = -48.0 + soft * max(-24.0, min(24.0, 0.9 * H.lag('head_yaw', 1.6, 0.3)))
    p['tail_nod'] = soft * (max(-22.0, min(22.0, 1.4 * H.lag('head_pitch', 1.8, 0.3))) + 2.5 * math.sin(t * 2.6))
    return p


def zoe_alive(t):
    H = Hist(zoe_pose, t)
    p = alive(H, t, 2.9)
    p['hair_sway'] = H.f('hair_sway', 1.5, 0.3) + max(-20.0, min(20.0, 1.3 * H.lag('head_roll', 1.5, 0.3) - 0.6 * H.lag('head_yaw', 1.5, 0.3)))
    p['hair_nod'] = max(-18.0, min(18.0, 1.2 * H.lag('head_pitch', 1.6, 0.3)))
    p['skirt_sway'] = H.f('skirt_sway', 1.4, 0.4)
    return p


def raph_alive(t):
    H = Hist(lambda x: raph_pose(x)[0], t)
    p = alive(H, t, 4.1, lead=0.25)
    for k in ('l', 'r'):
        sgn = -1 if k == 'l' else 1
        p['ear_droop_' + k] = H.f('ear_droop_' + k, 2.0, 0.22) + 1.6 * H.lag('head_pitch', 2.0, 0.22)
        p['ear_splay_' + k] = H.f('ear_splay_' + k, 2.0, 0.25) + sgn * 1.1 * H.lag('head_roll', 2.0, 0.25)
    p['ear_back'] = H.f('ear_back', 1.8, 0.3)
    return p


def brolly_tilt(t, g, jolt):
    return -(10 + 6 * g) - 22 * jolt * math.sin((t - JOLT) * 14) * (t < JOLT + 0.8) \
        + 6 * keys(t, [(mark('zoe', 1.3), 0.0), (mark('zoe', 1.5), 1.0), (mark('zoe', 2.3), 1.0), (mark('zoe', 2.6), 0.0)]) * math.sin((t - mark('zoe', 1.4)) * 9)


def brolly_motion(t):
    """The umbrella's lean (degrees): into the wind, jerked as he jumps, tugged with his arm -- through a spring (it swings on),
    and rocking in the gusts."""
    taus = (np.arange(40) + 0.5) * 0.04
    vals = []
    for x in taus:
        tt = t - x
        vals.append(brolly_tilt(tt, gust(tt, 1.0), twinsen_pose(tt)[3]))
    w = spring_w(taus, 1.4, 0.3)
    g = gust(t, 1.0)
    return float(np.dot(w, vals)) + (3.0 * math.sin(t * 3.7) + 2.0 * math.sin(t * 6.1 + 1.0)) * g


# ---------------------------------------------------------------- the Wizard (he faces north: his -x is east, where the others are)
def wizard_pose(t):
    g = gust(t)
    p = dict(beard_sway=-0.5 - 0.5 * g, hat_bend=-8 - 14 * g, robe_sway=-0.4 - 0.5 * g, foot_l=(-0.09, 0.0), foot_r=(0.09, 0.02))
    show = keys(t, [(SHOW[0], 0.0), (SHOW[1], 1.0), (mark('pot', 1.9), 1.0), (mark('pot', 2.4), 0.0)])
    look_pot = keys(t, [(mark('pot', 1.6), 0.0), (mark('pot', 2.0), 1.0), (RAISE[0], 1.0), (RAISE[1], 0.0)])
    look_up = keys(t, [(RAISE[0] + 0.3, 0.0), (TIP[1], 1.0), (mark('sky', 1.5), 1.0), (mark('sky', 2.6), 0.3)])
    # the pour: the pot swung out at arm's length to the west and a little before him, tipped over -- and the storm goes up; his
    # head and body turn a little to it, his head only a little back (his eyes do the looking up), so that to us, in front of
    # him at his face's height, his eyes and grin show
    pour = keys(t, [(RAISE[0] + 0.2, 0.0), (RAISE[1], 1.0), (BOLT + 0.1, 1.0), (BOLT + 0.8, 0.0)])
    turn = keys(t, [(mark('end', 0.6), 0.0), (mark('end', 1.4), 1.0)])
    grin = keys(t, [(mark('storm', 0.0), 0.6), (STRAIN[0], 0.5), (POP + 0.25, 1.0), (POP + 1.5, 0.8)])
    shout = keys(t, [(TIP[0], 0.0), (TIP[1], 1.0), (STREAM[1] - 0.6, 1.0), (STREAM[1], 0.0)])
    side = keys(t, [(POP + 1.1, 0.0), (POP + 1.8, 1.0), (mark('close', 0.0), 1.0), (mark('close', 0.4), 0.0)])
    # the cork: he heaves at it (leaning back, his shoulders up, eyes squeezed shut, trembling) -- pop -- it flies; he rocks back
    # with it, eyes wide, then grins
    strain = keys(t, [(STRAIN[0], 0.0), (POP - 0.12, 1.0), (POP, 1.0), (POP + 0.06, 0.0)])
    tremble = strain * math.sin(t * 47.0)
    popped = keys(t, [(POP, 0.0), (POP + 0.08, 1.0), (POP + 0.35, 1.0), (POP + 0.9, 0.0)])
    recoil = keys(t, [(POP, 0.0), (POP + 0.1, 1.0), (POP + 0.3, -0.25), (POP + 0.6, 0.0)])
    # the thunder: he cringes at the flash, jumps at the crack, hugging his pot
    cringe = keys(t, [(CRINGE - 0.01, 0.0), (CRINGE + 0.1, 1.0), (JOLT, 1.0), (JOLT + 0.08, 0.0)])
    jolt = keys(t, [(JOLT, 0.0), (JOLT + 0.1, 1.0), (JOLT + 0.9, 1.0), (JOLT + 1.6, 0.0)])
    smug = max(side, keys(t, [(mark('close', 0.0), 0.0), (mark('close', 0.4), 1.0), (RAISE[0], 1.0), (RAISE[0] + 0.3, 0.0)]),
               keys(t, [(mark('end', 1.2), 0.0), (mark('end', 1.8), 0.8)]))
    # (in the close shot: a sideways look at us over the pot -- his head a little away, his eyes sliding round to us -- one brow
    # up: he knows something we don't)
    glance = keys(t, [(mark('close', 0.8), 0.0), (mark('close', 1.2), 1.0), (RAISE[0] - 0.1, 1.0), (RAISE[0] + 0.3, 0.0)])
    p.update(twist=-14 * show - 10 * turn + 4 * tremble * 0.3 + 4 * pour, lean=-5 * look_up + 4 * look_pot - 6 * strain - 9 * recoil - 4 * cringe + 3 * jolt,
             hunch=0.6 * strain + 0.8 * cringe - 0.3 * jolt,
             head_pitch=9 * look_pot * (1 - 0.6 * glance) - 9 * look_up + 3 * math.sin(t * 0.9) + 4 * show + 6 * side - 6 * strain + 1.5 * tremble - 8 * recoil + 8 * cringe - 6 * jolt,
             head_yaw=-26 * show - 36 * turn + 3 * math.sin(t * 0.7) + 18 * side + 6 * glance + 6 * pour, head_roll=6 * show - 8 * side + 5 * strain - 5 * glance,
             gaze=(0.5 * show + 0.45 * turn - 0.45 * side + 0.3 * glance - 0.35 * pour, -0.5 * look_pot * (1 - side) * (1 - glance) + 0.8 * look_up + 0.05 * glance),
             lid_tilt=5 * look_pot - 6 * smug,
             eye_big=1.0 + 0.12 * look_pot + 0.15 * popped + 0.18 * jolt + 0.08 * shout,
             lids=min(1.0, 0.08 + 0.12 * smug + 0.1 * glance - 0.06 * popped - 0.06 * jolt + 0.55 * strain + 0.6 * cringe
                      + blinks(t, 2.2, mark('pot', 3.9), mark('end', 2.2))),
             lids_low=0.1 + 0.2 * smug + 0.4 * strain + 0.45 * cringe + 0.15 * grin * (1 - popped - jolt),
             brow_up=0.5 * show + 1.0 * popped + 0.9 * shout + 1.0 * jolt - 0.8 * strain - 0.6 * cringe + 0.3 * look_up,
             brow_in=-1.0 * strain - 0.5 * cringe + 0.4 * jolt, brow_asym=0.5 * smug + 0.3 * glance,
             mouth_open=0.85 * shout + 0.15 * math.sin(t * 9) * shout + 0.45 * popped + 0.6 * jolt,
             smile=0.3 + 0.6 * grin + 0.3 * turn + 0.2 * smug - 0.9 * strain - 0.6 * cringe - 0.5 * jolt, smirk=0.35 * smug,
             jaw=0.1 * grin, beard_lift=0.4 * look_up + 0.25 * jolt)
    # the pot (its foot, in his hips' frame): at his chest; held up toward the others; up by his face for the close look; brought
    # to his chest and swung out at arm's length to the west, tipped over outward (its mouth out and down); brought back to his
    # chest once it's gone (and hugged there through the thunder); at his side at the end
    low = vec(0.0, 0.2, 0.27)
    shown = vec(-0.07, 0.3, 0.29)
    looked = vec(0.0, 0.27, 0.28)
    heave = vec(0.0, 0.225, 0.27)
    face = vec(-0.1, 0.17, 0.34)
    mid = vec(0.05, 0.28, 0.3)
    out_ = vec(0.2, 0.5, 0.26)
    chest = vec(0.0, 0.22, 0.29)
    hug = vec(0.0, 0.24, 0.26)
    at_side = vec(-0.2, 0.03, 0.14)
    pos = keys(t, [(SHOW[0], low), (SHOW[1], shown), (mark('pot', 1.9), shown), (mark('pot', 2.3), looked), (STRAIN[0] + 0.1, looked),
                   (POP - 0.05, heave), (POP + 0.12, looked + vec(0, 0.035, 0.01)), (POP + 0.5, looked), (POP + 1.0, looked),
                   (POP + 1.8, face), (RAISE[0], face), (RAISE[0] + 0.35, mid), (RAISE[1], out_), (TIP[1], out_ + vec(0.02, 0.03, 0.0)),
                   (BOLT + 0.15, out_ + vec(0.02, 0.03, 0.0)), (BOLT + 0.95, chest), (CRINGE, chest),
                   (CRINGE + 0.12, hug), (JOLT + 0.1, hug + vec(0, 0.05, 0.0)), (JOLT + 0.8, chest),
                   (mark('sky', 1.2), looked), (mark('end', 0.4), looked), (mark('end', 1.2), at_side)])
    tilt = keys(t, [(TIP[0], 0.0), (TIP[1], 112.0), (BOLT + 0.15, 112.0), (BOLT + 0.9, 0.0)])
    pos = pos + vec(0.003 * tremble, 0.01 * math.sin(t * 2.3) + 0.003 * tremble, 0)
    pm = T(*pos) @ Rz(-tilt) @ Ry(-20 * min(1.0, tilt / 60.0))    # (tipped over outward; its string toward us)
    def on_pot(sgn, y=0.055):
        c = (pm @ np.array([sgn * 0.075, y, 0.0, 1.0]))[:3]
        n_in = (pm @ np.array([-sgn, 0.0, 0.0, 0.0]))[:3]
        fw = (pm @ np.array([0.0, 0.35, 1.0, 0.0]))[:3]
        return hs(c, fw, n_in, 0.55, 0.15)
    left = on_pot(-1)
    right = on_pot(1)
    cork_at = (pm @ np.array([0.0, 0.15, 0.0, 1.0]))[:3]
    pull = hs(cork_at + vec(0.03, 0.01, 0.0), vec(-0.4, 0.2, 1), vec(-1, 0, 0), 0.8, 0.0)
    tug = pull + np.concatenate([vec(0.006, 0.012 + 0.004 * tremble, 0), np.zeros(8)])
    flung = hs(cork_at + vec(0.15, 0.12, 0.03), vec(0.3, 0.9, 0.4), vec(0, 0.2, 1), 0.1, 0.9)
    under = hs((pm @ np.array([0.0, -0.012, 0.0, 1.0]))[:3], vec(0.1, 0.1, 1), vec(0, 1, 0), 0.4, 0.3)
    under_r = hs((pm @ np.array([0.0, -0.012, 0.0, 1.0]))[:3], vec(-0.2, 0.1, 1), vec(0, 1, 0), 0.4, 0.3)
    belly_r = hs(vec(0.07, 0.12, 0.21), vec(-0.8, -0.2, 0.3), vec(0, 0, -1), 0.35, 0.2)
    # (the pour: the west hand under its foot, the fingers round it, as it swings out and tips; the other out to the east side,
    # open -- behold)
    base_r = hs((pm @ np.array([0.0, -0.004, 0.0, 1.0]))[:3], (pm @ np.array([-0.25, 0.35, 1.0, 0.0]))[:3],
                (pm @ np.array([0.0, 1.0, 0.0, 0.0]))[:3], 0.55, 0.25)
    behold = hs(vec(-0.33, 0.26 + 0.01 * math.sin(t * 2.0), 0.2), vec(-0.7, 0.25, 0.6), vec(0.1, 0.75, 0.4), 0.15, 0.85)
    right = keys(t, [(GRAB - 0.2, right), (GRAB + 0.2, pull), (STRAIN[0], pull), (POP - 0.12, tug), (POP, tug),
                     (POP + 0.15, flung), (POP + 0.9, flung), (POP + 1.6, belly_r), (RAISE[0], belly_r), (RAISE[0] + 0.35, base_r),
                     (BOLT + 0.15, base_r), (BOLT + 0.8, right)])
    left = keys(t, [(mark('pot', 1.6), left), (mark('pot', 2.0), under), (RAISE[0] + 0.3, under), (RAISE[1] + 0.15, behold),
                    (BOLT + 0.2, behold), (BOLT + 0.85, left)])
    # the end: the empty pot in his left hand at his side; the right pats it, then waves the matter away
    pat_y = 0.13 + 0.035 * max(0.0, math.sin((t - mark('end', 1.4)) * 11))
    pat = hs((pm @ np.array([0.0, pat_y, 0.02, 1.0]))[:3], vec(-0.7, -0.2, 0.6), vec(0, -1, 0), 0.25, 0.4)
    hang = hs((pm @ np.array([-0.06, 0.06, 0.0, 1.0]))[:3], vec(0.3, -0.2, 1), vec(1, 0, 0), 0.6, 0.15)
    left = keys(t, [(mark('end', 0.4), left), (mark('end', 1.2), hang)])
    right = keys(t, [(mark('end', 0.9), right), (mark('end', 1.4), pat), (mark('end', 2.8), pat),
                     (mark('end', 3.4), hs(vec(0.12, 0.28, 0.27), vec(0.3, 0.6, 1), vec(0.2, 0.2, 1), 0.15, 0.8))])
    set_hand(p, 'hand_l', left); set_hand(p, 'hand_r', right)
    p['_noblink'] = glance
    return p, pm, tilt, cork_at


def wiz_frame():
    return place(WIZ_AT, WIZ_YAW) @ T(0, 0.56, 0)


def draw_wizard(s, t):
    _, pm, tilt, cork_at = wizard_pose(t)
    p = wizard_alive(t)
    W = wiz_frame()
    with s.push(place(WIZ_AT, WIZ_YAW)):
        out = M2.wizard(s, p, head=wiz_head)
    round_shoulders(s, 'wz_body', 'wz_arms')
    peek = keys(t, [(POP - 0.1, 0.0), (POP + 0.15, 1.0), (POP + 1.0, 0.5), (mark('close', 0.4), 0.6), (mark('close', 1.6), 1.1),
                    (TIP[0], 1.0), (STREAM[0] + 0.6, 0.0)])
    with s.push(W):
        M2.pot(s, pm, t=t, cork=1.0 if t < POP else 0.0, storm=0.0, glow=0.0, peek=0.0)
        mouth = s.world((pm @ np.array([0.0, 0.135, 0.0, 1.0]))[:3])
        up = unit((W @ pm @ np.array([0.0, 1.0, 0.0, 0.0]))[:3])
        if POP <= t < POP + 1.2:                     # the cork, flying
            dt = t - POP
            c = cork_at + vec(-0.25 * dt, 2.0 * dt - 3.4 * dt * dt, 0.5 * dt)
            with s.push(T(*c) @ Rx(400 * dt) @ Rz(250 * dt)):
                s.ccone('cork_fly', 'cork', (0, -0.022, 0), (0, 0.028, 0), 0.024, 0.032, rnd=0.004)
    puffs = []
    if t >= POP and peek > 0.01:
        puffs += pot_smoke(t, mouth, up, peek)
    if POP <= t < POP + 0.9:
        puffs += pop_smoke(t - POP, mouth)
    if STREAM[0] <= t < BOLT + 0.1:                  # the storm poured up: out of the pot's mouth, up into the clouds
        reach = keys(t, [(STREAM[0], 0.0), (STREAM[1], 1.0)])
        start = keys(t, [(LIFT_OFF[0] + 0.1, 0.0), (BOLT + 0.05, 1.0)])
        puffs += stream_smoke(t, mouth, mouth + vec(0.05, 3.0, -0.3), mouth + sky_dir(-6, 46) * 10.0, reach, start)
    lit = 0.0 if t < POP else keys(t, [(POP, 1.6), (POP + 0.4, 0.8), (STREAM[1], 0.6), (STREAM[1] + 0.5, 0.0)])
    if lit > 0.01:                                   # its glow: blue-white, flickering, once it's open
        fl = 0.7 + 0.3 * math.sin(t * 31) * math.sin(t * 17 + 1)
        s.lamp(mouth + vec(0, 0.05, 0), vec(1.0, 1.25, 2.0) * lit * fl, radius=0.03, rng=0.35, shadow=False)
    return out, mouth, pm, puffs


# ---------------------------------------------------------------- Twinsen and Zoe under the umbrella (both face north: +x west)
def lean_in(t):
    """The others leaning in to see the pot as he shows it, and wincing as he heaves at the cork (0..1 each)."""
    lean = keys(t, [(SHOW[0] + 0.3, 0.0), (SHOW[1] + 0.3, 1.0), (POP, 1.0), (POP + 0.1, 0.0)])
    wince = keys(t, [(STRAIN[0] + 0.15, 0.0), (POP - 0.1, 1.0), (POP, 1.0), (POP + 0.12, 0.0)])
    return lean, wince


def twinsen_pose(t):
    g = gust(t, 1.0)
    p = dict(smile=0.5, lids=0.06, foot_l=(-0.1, 0.0), foot_r=(0.1, 0.03), tail_sway=8 + 6 * g)
    cringe = keys(t, [(CRINGE - 0.01, 0.0), (CRINGE + 0.1, 1.0), (JOLT, 1.0), (JOLT + 0.08, 0.0)])
    jolt = keys(t, [(JOLT, 0.0), (JOLT + 0.1, 1.0), (JOLT + 1.4, 1.0), (JOLT + 2.0, 0.0)])
    flinch = keys(t, [(POP - 0.05, 0.0), (POP + 0.08, 1.0), (POP + 0.6, 0.0)])
    lean, wince = lean_in(t)
    look_up = keys(t, [(TIP[1], 0.0), (STREAM[1] - 0.5, 1.0), (mark('jump', 1.8), 1.0), (mark('jump', 2.3), 0.4), (mark('sky', 1.2), 0.0)])
    at_wiz = 1.0 - look_up
    to_zoe = keys(t, [(mark('zoe', 1.9), 0.0), (mark('zoe', 2.25), 1.0), (mark('zoe', 2.6), 1.0), (mark('zoe', 2.9), 0.0)])
    up_late = keys(t, [(mark('zoe', 2.6), 0.0), (mark('zoe', 3.1), 1.0), (mark('end', 1.0), 1.0), (mark('end', 1.6), 0.3)])
    at_wiz *= (1 - to_zoe) * (1 - up_late)
    p.update(head_yaw=30 * at_wiz - 42 * to_zoe - 8 * up_late + 4 * math.sin(t * 0.6), head_pitch=5 * at_wiz - 24 * look_up - 32 * up_late + 3 * to_zoe
             + 6 * lean - 6 * wince + 8 * cringe,
             head_roll=-5 * to_zoe + 3 * at_wiz, gaze=(-0.35 * at_wiz + 0.45 * to_zoe, -0.1 + 0.5 * look_up + 0.55 * up_late),
             lean=5 * lean - 3 * wince + 4 * cringe)
    p.update(eye_big=1.0 + 0.22 * jolt + 0.1 * flinch + 0.08 * lean, pupil=1.0 - 0.45 * jolt, lid_tilt=12 * jolt, tail_lift=jolt, mouth_open=0.8 * jolt,
             lids=0.06 * (1 - jolt) + 0.5 * flinch + 0.45 * wince + 0.65 * cringe
             + blinks(t, 3.0, mark('pot', 3.6), mark('end', 0.5), mark('end', 0.75)),
             lids_low=0.35 * wince + 0.5 * cringe, hunch=0.6 * jolt + 0.4 * flinch + 0.5 * wince + 0.8 * cringe,
             brow_up=0.5 * lean + 1.0 * jolt + 0.5 * look_up + 0.6 * to_zoe + 0.7 * up_late - 0.4 * wince - 0.5 * cringe,
             brow_in=0.5 * wince + 0.4 * cringe + 0.3 * to_zoe)
    # the end: he blinks at the empty sky and shrugs, a hand up, palm up: "what lights?"
    shrug = keys(t, [(mark('end', 1.0), 0.0), (mark('end', 1.5), 1.0), (mark('end', 3.0), 1.0), (mark('end', 3.5), 0.0)])
    p.update(hunch=p['hunch'] + 0.8 * shrug, head_roll=p['head_roll'] - 9 * shrug, smile=0.5 - 0.45 * shrug - 0.4 * wince - 0.4 * cringe,
             lid_tilt=p['lid_tilt'] + 8 * shrug, mouth_wide=1.0 - 0.3 * shrug, brow_in=p['brow_in'] + 0.9 * shrug,
             brow_asym=0.35 * shrug, brow_up=p['brow_up'] + 0.3 * shrug, smirk=-0.4 * shrug)
    # his hands: the umbrella in the left (by Zoe), bobbing in the wind; the right at his side, up as the thunder cracks, a shrug
    # at the end
    yank = 0.03 * max(0.0, math.sin((t - mark('zoe', 1.4)) * 9)) * keys(t, [(mark('zoe', 1.3), 0.0), (mark('zoe', 1.5), 1.0), (mark('zoe', 2.3), 1.0), (mark('zoe', 2.6), 0.0)])
    shake = 0.01 * math.sin(t * 6.1) * g + 0.03 * jolt * math.sin(t * 40) * (t < JOLT + 0.8)
    bob = 0.012 * math.sin(t * 2.7 + 0.5) * (0.5 + 0.5 * g) + 0.006 * math.sin(t * 4.9)
    grip = hs(vec(-0.12 + shake, 0.31 + 0.4 * shake + bob - yank - 0.03 * cringe, 0.1), vec(0.15, 0.1, 1), vec(1, 0.05, 0), 0.92, 0.0)
    rest = hs(vec(0.215, 0.0, 0.04), vec(0.15, -1, 0.1), vec(-1, 0, 0.1), 0.35, 0.3)
    fist = hs(vec(0.17, 0.12, 0.12), vec(0.0, 0.3, 1), vec(-1, 0, 0), 0.85, 0.1)
    up = hs(vec(0.3, 0.5, 0.18), vec(0.3, 1, 0.1), vec(0, 0, 1), 0.0, 1.0)
    palm_up = hs(vec(0.25, 0.2, 0.24), vec(0.5, 0.1, 1), vec(0, 1, 0.1), 0.15, 0.7)
    right = keys(t, [(CRINGE, rest), (CRINGE + 0.12, fist), (JOLT, fist), (JOLT + 0.12, up), (JOLT + 1.4, up), (JOLT + 2.0, rest),
                     (mark('end', 1.0), rest), (mark('end', 1.5), palm_up), (mark('end', 3.0), palm_up), (mark('end', 3.6), rest)])
    set_hand(p, 'hand_l', grip); set_hand(p, 'hand_r', right)
    p['_brolly_back'] = 30 * look_up + 18 * up_late
    return p, grip, g, jolt


def zoe_pose(t):
    g = gust(t, 2.0)
    p = dict(smile=0.45, lids=0.06, foot_l=(-0.08, 0.0), foot_r=(0.08, 0.04), hair_sway=6 + 5 * g, skirt_sway=-0.6 - 0.4 * g)
    cringe = keys(t, [(CRINGE - 0.01, 0.0), (CRINGE + 0.1, 1.0), (JOLT, 1.0), (JOLT + 0.08, 0.0)])
    jolt = keys(t, [(JOLT, 0.0), (JOLT + 0.1, 1.0), (JOLT + 1.2, 1.0), (JOLT + 2.2, 0.0)])
    flinch = keys(t, [(POP - 0.05, 0.0), (POP + 0.08, 1.0), (POP + 0.7, 0.0)])
    lean, wince = lean_in(t)
    look_up = keys(t, [(TIP[1], 0.0), (STREAM[1] - 0.3, 1.0), (mark('jump', 2.0), 1.0), (mark('sky', 0.6), 0.5)])
    sees = keys(t, [(LIGHTS[0] + 0.2, 0.0), (LIGHTS[0] + 0.5, 1.0), (mark('zoe', 3.2), 1.0), (mark('zoe', 3.5), 0.6)])
    to_tw = keys(t, [(mark('zoe', 1.0), 0.0), (mark('zoe', 1.3), 1.0), (mark('zoe', 2.0), 1.0), (mark('zoe', 2.3), 0.0),
                     (mark('end', 2.2), 0.0), (mark('end', 2.6), 1.0)])
    puzzled = keys(t, [(mark('end', 0.2), 0.0), (mark('end', 0.8), 1.0)])
    pointing = keys(t, [(mark('zoe', 0.2), 0.0), (mark('zoe', 0.6), 1.0), (mark('zoe', 3.2), 1.0), (mark('zoe', 3.6), 0.0)])
    up = max(look_up, sees) * (1 - to_tw)
    at_wiz = (1 - up) * (1 - to_tw) * (1 - puzzled)
    p.update(head_pitch=3 * at_wiz - 28 * up - 4 * to_tw - 12 * puzzled * (1 - to_tw) + 6 * lean - 5 * wince + 8 * cringe,
             head_yaw=22 * at_wiz + 44 * to_tw + 4 * math.sin(t * 0.8),
             gaze=(-0.3 * at_wiz - 0.5 * to_tw, -0.05 + 0.6 * up + 0.3 * puzzled * (1 - to_tw)),
             eye_big=1.0 + 0.22 * sees * (1 - puzzled) + 0.2 * jolt + 0.1 * flinch + 0.06 * lean, pupil=1.0 - 0.3 * jolt,
             mouth_open=0.55 * sees * (1 - puzzled) * (1 - 0.7 * to_tw) + 0.5 * jolt + 0.35 * to_tw * (1 - puzzled),
             mouth_wide=0.8, smile=0.45 - 0.8 * puzzled + 0.15 * flinch - 0.4 * wince - 0.4 * cringe + 0.2 * sees * (1 - puzzled),
             lid_tilt=10 * puzzled - 6 * sees,
             lids=0.06 * (1 - sees) + 0.5 * flinch + 0.45 * wince + 0.65 * cringe + blinks(t, 2.6, mark('pot', 3.3), mark('end', 1.6)),
             lids_low=0.3 * wince + 0.5 * cringe + 0.15 * puzzled,
             brow_up=1.0 * sees * (1 - puzzled) + 0.9 * jolt + 0.4 * lean + 0.5 * to_tw - 0.4 * wince - 0.5 * cringe,
             brow_in=0.7 * to_tw * (1 - puzzled) + 0.4 * wince + 0.4 * cringe - 0.4 * puzzled, brow_asym=-0.7 * puzzled,
             head_roll=-8 * puzzled + 6 * to_tw, hunch=0.5 * jolt + 0.3 * flinch + 0.4 * wince + 0.8 * cringe - 0.3 * pointing,
             lean=4 * lean - 2 * wince + 4 * cringe - 5 * pointing)
    rest_l = hs(vec(-0.06, 0.07, 0.17), vec(0.6, -0.3, 0.4), vec(0.2, 0, -1), 0.3, 0.3)
    rest_r = hs(vec(0.07, 0.1, 0.16), vec(-0.6, -0.2, 0.4), vec(-0.2, 0, -1), 0.3, 0.3)
    hip_l = hs(vec(-0.17, 0.04, 0.02), vec(0.2, -0.5, 0.6), vec(1, 0, 0), 0.5, 0.2)
    hip_r = hs(vec(0.17, 0.04, 0.02), vec(-0.2, -0.5, 0.6), vec(-1, 0, 0), 0.5, 0.2)
    clasp_l = hs(vec(-0.03, 0.3, 0.2), vec(0.5, 0.8, 0.3), vec(0.3, 0, -1), 0.75, 0.2)
    clasp_r = hs(vec(0.03, 0.3, 0.2), vec(-0.5, 0.8, 0.3), vec(-0.3, 0, -1), 0.75, 0.2)
    # (his arm, the one with the umbrella: in her hips' frame)
    Zm = np.linalg.inv(place(ZOE_AT, ZOE_YAW) @ T(0, M2.ZOE_HIP, 0))
    tw = (Zm @ np.append(TW_AT + (Ry(TW_YAW) @ np.array([-0.2, M.HIP_H + 0.2, 0.06, 0.0]))[:3], 1.0))[:3]
    clutch = hs(tw + vec(-0.02, -0.02, 0.03), vec(0.9, 0.0, 0.3), vec(0.2, 0, -1), 0.85, 0.1)
    yank = 0.03 * max(0.0, math.sin((t - mark('zoe', 1.4)) * 9))
    tugging = hs(tw + vec(-0.02, -0.02 - yank, 0.03), vec(0.9, -0.1, 0.3), vec(0.2, 0, -1), 0.85, 0.1)
    # the point: her arm right up and out toward the lights (north, over the sea), her hand well over her head
    point = hs(vec(-0.13, 0.75, 0.15), vec(-0.05, 0.9, 0.45), vec(0.2, -0.3, 0.9), 0.1, 0.1)
    out_l = hs(vec(-0.32, 0.4, 0.12), vec(-0.5, 0.5, 0.3), vec(0.3, -0.3, 0.9), 0.3, 0.3)     # (on the way down: out to her side)
    left = keys(t, [(CRINGE, rest_l), (CRINGE + 0.12, clasp_l), (JOLT, clasp_l), (JOLT + 0.2, hs(vec(-0.03, 0.33, 0.2), vec(0.3, 1, 0.3), vec(0.3, 0, -1), 0.7, 0.2)),
                    (JOLT + 1.2, hs(vec(-0.03, 0.33, 0.2), vec(0.3, 1, 0.3), vec(0.3, 0, -1), 0.7, 0.2)), (JOLT + 2.0, rest_l),
                    (mark('zoe', 0.2), rest_l), (mark('zoe', 0.6), point), (mark('zoe', 3.2), point), (mark('zoe', 3.45), out_l),
                    (mark('zoe', 3.8), rest_l),
                    (mark('end', 0.3), rest_l), (mark('end', 0.9), hip_l)])
    right = keys(t, [(CRINGE, rest_r), (CRINGE + 0.12, clasp_r), (JOLT, clasp_r), (JOLT + 0.15, clutch), (JOLT + 1.8, clutch), (JOLT + 2.4, rest_r),
                     (mark('zoe', 0.9), rest_r), (mark('zoe', 1.2), tugging), (mark('zoe', 2.4), tugging), (mark('zoe', 2.8), rest_r),
                     (mark('end', 0.3), rest_r), (mark('end', 0.9), hip_r)])
    set_hand(p, 'hand_l', left); set_hand(p, 'hand_r', right)
    p['hand_l_point'] = keys(t, [(mark('zoe', 0.4), 0.0), (mark('zoe', 0.7), 1.0), (mark('zoe', 3.2), 1.0), (mark('zoe', 3.5), 0.0)])
    p['hand_l_shrug'] = 0.035 * pointing
    p['twist'] = 8 * up - 6 * pointing
    return p


# ---------------------------------------------------------------- Raph and his lantern (he faces north-north-west)
ELBOW_OUT = vec(-0.9, -0.8, -0.35)         # Raph's left elbow's way (his body's frame) as models2.raph has it: out, down and back
ELBOW_POT = vec(-1.0, -0.5, 0.5)           # ... through the pot's shot, seen from his left: forward of his side, or the forearm
                                           # on its way to his chest goes through the edge of it
ELBOW_FLAIL = vec(-0.3, -0.8, 0.5)         # ... and as he jumps: down and forward, under the hand
FLAIL = vec(-0.235, 0.47, 0.27)            # his left hand flung up at the thunder: beside his head, in front of that shoulder


def raph_pose(t):
    g = gust(t, 3.0)
    cringe = keys(t, [(CRINGE - 0.01, 0.0), (CRINGE + 0.1, 1.0), (JOLT, 1.0), (JOLT + 0.08, 0.0)])
    jolt = keys(t, [(JOLT, 0.0), (JOLT + 0.1, 1.0), (JOLT + 1.0, 1.0), (mark('sky', 1.0), 0.0)])
    hop = max(0.0, math.sin(min(1.0, max(0.0, (t - JOLT) / 0.45)) * math.pi)) * 0.07
    shake = keys(t, [(mark('end', 1.6), 0.0), (mark('end', 1.9), 1.0), (mark('end', 3.0), 1.0), (mark('end', 3.3), 0.0)])
    sh = math.sin((t - mark('end', 1.6)) * 26) * shake
    back = keys(t, [(POP - 0.1, 0.0), (POP + 0.1, 1.0), (POP + 0.9, 1.0), (POP + 1.5, 0.0)])
    lean, wince = lean_in(t)
    look_up = keys(t, [(TIP[1], 0.0), (STREAM[1], 1.0), (mark('jump', 2.0), 1.0), (mark('sky', 1.0), 0.0)])
    zlook = keys(t, [(mark('zoe', 0.2), 0.0), (mark('zoe', 0.65), 1.0), (mark('zoe', 3.3), 1.0), (mark('zoe', 3.8), 0.0)])
    droop = 55 + 12 * g
    p = dict(ear_droop_l=droop * (1 - jolt) - 15 * jolt + 30 * sh + 15 * cringe, ear_droop_r=(droop + 10) * (1 - jolt) - 12 * jolt - 30 * sh + 15 * cringe,
             ear_splay_l=10 + 25 * abs(sh) + 20 * cringe, ear_splay_r=10 + 25 * abs(sh) + 20 * cringe, ear_back=14 - 10 * jolt + 10 * back + 25 * cringe + 10 * wince,
             smile=0.15 - 0.5 * jolt + 0.4 * shake - 0.3 * back - 0.4 * cringe - 0.3 * wince + 0.2 * lean,
             lids=0.1 * (1 - jolt) + 0.6 * cringe + 0.4 * wince + min(1.0, blinks(t, 1.8, mark('pot', 3.0), mark('zoe', 0.8)) + 0.6 * shake),
             lids_low=0.45 * cringe + 0.3 * wince,
             eye_big=1.0 + 0.25 * jolt + 0.15 * back, pupil=1.0 - 0.4 * jolt, mouth_open=0.7 * jolt, hunch=0.6 - 0.6 * jolt + 0.5 * cringe,
             brow_up=1.0 * jolt + 0.6 * back + 0.4 * lean + 0.3 * look_up + 0.5 * zlook - 0.6 * cringe - 0.4 * wince, brow_in=0.5 * cringe + 0.4 * wince + 0.3 * (1 - jolt),
             head_roll=18 * sh, head_pitch=6 - 10 * jolt - 22 * look_up * (1 - jolt) + 8 * back + 6 * lean + 10 * cringe - 16 * zlook,
             head_yaw=14 + 8 * math.sin(t * 0.5) - 14 * look_up - 22 * zlook,
             gaze=(-0.3 + 0.2 * zlook, -0.1 + 0.3 * jolt + 0.4 * look_up + 0.4 * zlook), foot_l=(-0.08, 0.0), foot_r=(0.08, 0.02), foot_l_lift=hop, foot_r_lift=hop,
             lean=4 - 8 * jolt - 10 * back + 5 * lean + 5 * cringe)
    # the lantern in his right hand, held out toward the others; the left hugging himself against the cold
    # (lifted a little as he looks up where Zoe points)
    lan = hs(vec(0.2 + 0.01 * g + 0.03 * zlook, 0.14 + 0.08 * jolt - 0.03 * cringe + 0.12 * zlook, 0.17 + 0.03 * zlook), vec(0.1, 0.2, 1),
             vec(-0.6, 0.6, 0), 0.92, 0.0)
    hug = hs(vec(0.05, 0.27, 0.14), vec(1, 0.1, 0.1), vec(0, 0, -1), 0.5, 0.2)
    # (flung up in front of his shoulder, the elbow down and forward: out to his side the lamp room's door stands 6 cm from
    # that shoulder, and it swallowed his elbow and upper arm -- the forearm ended in the air)
    flail = hs(vec(FLAIL[0], FLAIL[1], FLAIL[2]), vec(-0.25, 1, 0.1), vec(0, 0, 1), 0.0, 1.0)
    left = keys(t, [(JOLT, hug), (JOLT + 0.12, flail), (JOLT + 0.9, flail), (JOLT + 1.6, hug)])
    rest = ELBOW_POT if mark('pot') <= t < mark('close') else ELBOW_OUT
    p['hand_l_pole'] = keys(t, [(JOLT, rest), (JOLT + 0.12, ELBOW_FLAIL), (JOLT + 0.9, ELBOW_FLAIL), (JOLT + 1.6, rest)])
    set_hand(p, 'hand_l', left); set_hand(p, 'hand_r', lan)
    return p, g


# ---------------------------------------------------------------- a frame
def frame(i, size=(640, 400), ss=3):
    name, k, n = shot_of(i)
    t = i / FPS
    u = k / FPS
    L = n / FPS
    s = Scene(size[0], size[1], ss)
    s.mat('zo_lidpink', srgb(196, 118, 100), 0.03, 8)      # (Zoe's lids, before models3's own, the first set counts: half shut through a whole shot
                                                          # here, their pink is a pair of goggles)
    M.materials(s); M2.materials(s); M3.materials(s)
    s.time = t
    fl = flash_at(t)
    cover, churn, gap = sky_state(t)
    set_dressing(s, t, None, flash=fl, rain=rain_at(t), gap_open=gap, churn=churn, cover=cover, lights=[])
    if BOLT <= t < BOLT + 0.75:
        f = t - BOLT
        on = 1.0 if (f < 0.07 or 0.13 < f < 0.3) else (0.35 if f < 0.13 else max(0.0, 1 - (f - 0.3) / 0.4))
        for path, w in zip(BOLT_PATHS, (0.0032, 0.002, 0.0016)):
            s.bolt_path(path, vec(2.2, 2.4, 3.0) * on, width=w)
    # the four of them
    _, mouth, pm, puffs = draw_wizard(s, t)
    tp = twinsen_alive(t)
    _, grip, g, jolt = twinsen_pose(t)
    if OUTFIT == 'everyday':
        tp['outfit'] = 'everyday'
    with s.push(place(TW_AT, TW_YAW)):
        M2.twinsen(s, tp, head=tw_head)
    if OUTFIT != 'everyday':            # (the everyday body rounds its own shoulders, under the jumper's flecks)
        round_shoulders(s, 'tw_body', 'tw_arms')
    TWm = place(TW_AT, TW_YAW) @ T(0, M.HIP_H, 0)
    grip_w = (TWm @ np.append(grip[0:3] + grip[6:9] * 0.03, 1.0))[:3]
    tilt = brolly_motion(t)
    back = tp.pop('_brolly_back', 0.0)
    side_tip = 0.0
    if name == 'pour':                  # (he tips it aside over Zoe, to see the storm go up: off behind the others, not the Wizard)
        side_tip = 55.0 + 2.0 * math.sin(u * 2.0)
        back += 12.0
    brolly = os.path.join(ASSETS, 'brolly.tri')
    if not os.path.exists(brolly):
        M2.umbrella_mesh(brolly, R=0.52, H=0.26)
    M2.umbrella(s, brolly, T(*grip_w) @ Ry(TW_YAW) @ Rz(tilt + side_tip) @ Rx(-8 - back) @ T(0, -0.07, 0), R=0.52, H=0.26)
    with s.push(place(ZOE_AT, ZOE_YAW)):
        M2.zoe(s, zoe_alive(t), head=zoe_head)
    round_shoulders(s, 'zo_body', 'zo_arms')
    rp = raph_alive(t)
    rg = gust(t, 3.0)
    with s.push(place(RAPH_AT, RAPH_YAW)):
        out = M2.raph(s, rp, head=raph_head)
    swing = 10 * math.sin(t * 2.2) * rg + 6 * math.sin(t * 5.3)
    flame = M2.lantern(s, T(*out['hand_r']) @ Ry(RAPH_YAW) @ Rz(swing) @ T(0, -0.01, 0), name='raph_lantern')
    flick = 1.0 + 0.07 * math.sin(t * 19.0) + 0.05 * math.sin(t * 31.0 + 2.0)
    if name == 'zoe':
        # (their faces close, under the umbrella: the lantern's light warmer-white and reaching further, and a soft cool fill
        # from in front and above -- the light of the gap in the clouds over the sea -- that the umbrella doesn't shade)
        s.lamp(flame, vec(2.7, 2.1, 1.3) * flick, radius=0.04, rng=1.05, shadow=2, clear=LAMP_CLEAR)
        s.lamp(vec(0.16, FLOOR + 1.75, -1.25), vec(0.5, 0.6, 0.9) * 0.95, radius=0.3, rng=1.4, shadow=False)
    else:
        s.lamp(flame, vec(2.6, 1.7, 0.8) * flick, radius=0.04, rng=0.8, shadow=2, clear=LAMP_CLEAR)
    lamps = [(flame, 1.0), (WALL_LAMP, 1.0)]

    # the cameras
    F = FLOOR
    if name == 'storm':
        e = keys(u, [(0.0, vec(-7.6, 6.4, 5.2)), (L, vec(-4.6, 7.8, 3.0))])
        s.look(e, vec(-0.1, 8.3, -0.1) + vec(0, 0.02 * math.sin(t), 0), 34)
    elif name == 'pot':
        e = keys(u, [(0.0, vec(0.1, F + 1.12, -1.64)), (L, vec(0.05, F + 1.1, -1.52))])
        s.look(e, vec(-0.17, F + 0.88, -0.1), 44)
    elif name == 'close':
        Wf = wiz_frame()
        # (a little east of him: Twinsen and Zoe peering in at the pot clear of his head)
        e = (Wf @ np.append(keys(u, [(0.0, vec(-0.1, 0.33, 1.0)), (L, vec(-0.1, 0.33, 0.93))]), 1.0))[:3]
        s.look(e, (Wf @ np.array([-0.05, 0.42, 0.2, 1.0]))[:3], 42)
    elif name == 'pour':
        # (in front of him, at his face's height: his face as he watches it go up, the storm rising from the pot beside him into
        # the sky over the sea; Twinsen's umbrella tipped off over Zoe)
        e = keys(u, [(0.0, POUR_EYE[0]), (1.4, POUR_EYE[1]), (L, POUR_EYE[2])])
        tg = keys(u, [(0.0, POUR_AT[0]), (1.4, POUR_AT[1]), (L, POUR_AT[2])])
        s.look(e, tg, POUR_FOV)
    elif name in ('bolt', 'sky', 'gone'):
        e = vec(-1.15, F + 1.1, 0.55)
        if name == 'bolt':
            s.look(e, e + sky_dir(12, 22) * 3, 58)
        elif name == 'sky':
            # (a long lens on the gap, panning after the craft as they glide over it: they cross the frame, small and dark
            # but big enough to see what they are)
            s.look(e, e + sky_dir(keys(u, [(0.0, -21.0), (L, -14.0)]), keys(u, [(0.0, 36.5), (L, 35.5)])) * 3, SKY_FOV)
        else:
            s.look(e, e + sky_dir(-14.0, 35.5) * 3, SKY_FOV)
    elif name == 'jump':
        e = keys(u, [(0.0, vec(0.1, F + 0.98, -1.55)), (L, vec(0.08, F + 0.97, -1.47))])
        shake = vec(0.012, 0.012, 0) * math.sin(t * 50) * max(0.0, 1 - max(0.0, t - JOLT) / 0.6) * (t >= JOLT)
        s.look(e + shake, vec(0.05, F + 0.76, 0.0), 46)
    elif name == 'zoe':
        e = keys(u, [(0.0, ZOE_EYE[0]), (L, ZOE_EYE[1])])
        s.look(e, ZOE_LOOK, ZOE_FOV)
    elif name == 'end':
        e = keys(u, [(0.0, vec(0.08, F + 1.0, -1.62)), (2.2, vec(0.06, F + 1.05, -1.78)), (L, vec(-0.6, F + 3.4, -8.4))])
        tg = keys(u, [(0.0, vec(0.05, F + 0.76, 0.0)), (2.2, vec(0.05, F + 0.78, 0.0)), (L, vec(0.4, F + 1.1, 0.4))])
        s.look(e, tg, keys(u, [(0.0, 46.0), (L, 38.0)]))
        s.fade = keys(u, [(L - 14 / FPS, 1.0), (L - 1 / FPS, 0.0)])
    if i < 6:
        s.fade = min(s.fade, (i + 1) / 7.0)
    s.post_info = dict(rain=rain_at(t), lamps=lamps, seed=7 + 13 * [nm for nm, _ in SHOTS].index(name), flash=fl, puffs=puffs,
                       crafts=crafts(t))
    return s


POUR_EYE = (vec(-0.52, FLOOR + 1.08, -1.3), vec(-0.53, FLOOR + 1.09, -1.27), vec(-0.54, FLOOR + 1.1, -1.23))
POUR_AT = (vec(-0.58, FLOOR + 1.22, -0.35), vec(-0.58, FLOOR + 1.27, -0.36), vec(-0.58, FLOOR + 1.3, -0.37))
POUR_FOV = 50
ZOE_EYE = (vec(0.21, FLOOR + 0.96, -1.1), vec(0.2, FLOOR + 0.97, -1.02))
ZOE_LOOK = vec(0.12, FLOOR + 1.08, 0.1)
ZOE_FOV = 40
SKY_FOV = 30


# ---------------------------------------------------------------- over the picture: the rain, the glow
def project(s, pts):
    """World points to the picture's pixels (x, y) and their distance along the view; render.c's camera."""
    fw = unit(s.target - s.eye); rt = unit(np.cross(fw, s.up)); up = np.cross(rt, fw)
    th = math.tan(math.radians(s.fov) / 2)
    d = pts - s.eye
    z = d @ fw
    x = (d @ rt) / np.maximum(z, 1e-6) / (th * s.w / s.h)
    y = (d @ up) / np.maximum(z, 1e-6) / th
    return np.stack([(x + 1) * 0.5 * s.w, (1 - y) * 0.5 * s.h], 1), z


RAIN_V = vec(1.6, -7.5, 0.8)     # the rain's fall (units a second): driven by the wind from the west-north-west
RAIN_COUNT = 5200                # drops in the view's volume, in a downpour
RAIN_FAINTEST = 0.30             # (a drop fainter than this, far off, is left out of a small picture: a fleck that costs a block)
RAIN_FINE = 600                  # a picture this high or higher has them all, and its streaks' edges smoothed
RAIN_TRAIL = 0.55                # a streak's length: the drop's fall over this much of a frame


def rain_layer(s, depth, t, amount, seed=7, lamps=()):
    """Rain over the picture: streaks of falling drops in the view's volume, each hidden where something nearer stands in
    front of it (render.c's depth), fainter far off, warmer and brighter near a lamp. Returns (rgb add, alpha) at the
    picture's size (float)."""
    from PIL import Image, ImageDraw
    H, W = depth.shape
    fine = H >= RAIN_FINE
    A = 3 if fine else 1                    # (drawn this many times the size and brought down: smooth edges)
    px = H / 400.0                          # (widths are the first cut's, a 400-line picture's, kept in proportion)
    if amount <= 0.001:
        return np.zeros((H, W, 3)), np.zeros((H, W))
    fw = unit(s.target - s.eye)
    D = 9.0
    centre = s.eye + fw * D * 0.5
    box = vec(D * 1.25, D * 1.4, D * 1.25)
    r = np.random.default_rng(seed)
    n = int(RAIN_COUNT * amount)
    base = r.random((n, 3)) * box
    speed = 0.85 + 0.3 * r.random(n)
    pos = base + np.outer(speed * t, RAIN_V)
    pos = centre - box / 2 + np.mod(pos - (centre - box / 2), box)
    # (none under the gallery's deck, over the walkway by the door)
    gx0, gx1, gz0, gz1, gy0, _ = LH.GALLERY
    keep = ~((pos[:, 0] > gx0 + 0.05) & (pos[:, 0] < gx1) & (pos[:, 2] > gz0) & (pos[:, 2] < gz1) & (pos[:, 1] < gy0) & (pos[:, 1] > FLOOR - 0.2))
    pos = pos[keep]; speed = speed[keep]
    tail = pos - np.outer(speed, RAIN_V) * (RAIN_TRAIL / FPS)
    a2, za = project(s, pos); b2, zb = project(s, tail)
    img = Image.new('F', (W * A, H * A), 0.0)
    warm = Image.new('F', (W * A, H * A), 0.0)
    da, dw = ImageDraw.Draw(img), ImageDraw.Draw(warm)
    for k in range(len(pos)):
        if za[k] < 0.25 or zb[k] < 0.25:
            continue
        x0, y0 = a2[k]; x1, y1 = b2[k]
        if max(x0, x1) < 0 or min(x0, x1) >= W or max(y0, y1) < 0 or min(y0, y1) >= H:
            continue
        mx, my = int(np.clip((x0 + x1) / 2, 0, W - 1)), int(np.clip((y0 + y1) / 2, 0, H - 1))
        if depth[my, mx] < za[k] - 0.05:
            continue
        near = 1.0 / (1 + (za[k] / 3.5) ** 2)
        a = 0.10 + 0.45 * near
        if a < RAIN_FAINTEST and not fine:
            continue
        if fine:
            # (a streak's width in proportion, a little under the first cut's: the far ones hairlines, fainter still)
            wf = px * (0.35 + 1.0 * near)
            if wf < 1.0:
                a *= wf; wf = 1.0
            wid = max(1, int(round(wf * A)))
            x0, y0, x1, y1 = x0 * A, y0 * A, x1 * A, y1 * A
        else:
            wid = max(1, int(round(1.0 + 1.2 * near)))
        da.line([(x0, y0), (x1, y1)], fill=float(a), width=wid)
        lw = 0.0
        for lp, lc in lamps:
            dd = np.linalg.norm(pos[k] - lp)
            lw += lc / (1 + (dd / 0.7) ** 2)
        if lw > 0.02:
            dw.line([(x0, y0), (x1, y1)], fill=float(min(1.5, lw) * a), width=wid)
    al = np.asarray(img, float); wl = np.asarray(warm, float)
    if A > 1:
        al = al.reshape(H, A, W, A).mean(axis=(1, 3)); wl = wl.reshape(H, A, W, A).mean(axis=(1, 3))
    col = al[:, :, None] * np.array([0.55, 0.6, 0.72]) + wl[:, :, None] * np.array([1.0, 0.7, 0.35])
    return col, np.clip(al, 0, 1)


def glow(img, strength=0.55):
    """Light spilling round what is brightest: the lamps, the sparks, lightning (two blurs of what's over the threshold)."""
    from PIL import Image
    bright = np.clip(img - 0.72, 0, None)
    out = np.zeros_like(img)
    px = img.shape[0] / 400.0               # (the blurs' widths are a 400-line picture's)
    H, W = img.shape[:2]
    for rad, w in ((3, 0.6), (12, 0.5), (30, 0.35)):
        sg = rad * px
        n = int(sg / 6)                      # (a wide blur is made of a picture n times smaller, and brought back up)
        while n > 1 and (H % n or W % n):
            n -= 1
        if n > 1:
            small = blur(bright.reshape(H // n, n, W // n, n, 3).mean(axis=(1, 3)), sg / n)
            big = np.stack([np.asarray(Image.fromarray(small[:, :, c].astype(np.float32), 'F').resize((W, H), Image.BICUBIC)) for c in range(3)], 2)
            out += np.clip(big, 0, None) * w
        else:
            out += blur(bright, sg) * w
    return img + out * strength


def blur(img, sigma):
    """A Gaussian blur (through the FFT; the picture padded so nothing wraps round)."""
    H, W = img.shape[:2]
    p = int(sigma * 3)
    a = np.pad(img, ((p, p), (p, p), (0, 0)), mode='edge')
    fy = np.fft.fftfreq(a.shape[0])[:, None]; fx = np.fft.rfftfreq(a.shape[1])[None, :]
    g = np.exp(-2 * (math.pi * sigma) ** 2 * (fx * fx + fy * fy))
    out = np.stack([np.fft.irfft2(np.fft.rfft2(a[:, :, c]) * g, a.shape[:2]) for c in range(a.shape[2])], 2)
    return out[p:p + H, p:p + W]


_NOISE = None


def noise_tex(n=256, seed=5):
    """A tiling soft noise, 0..1 (three octaves of blurred random)."""
    global _NOISE
    if _NOISE is None:
        r = np.random.default_rng(seed)
        out = np.zeros((n, n))
        fy = np.fft.fftfreq(n)[:, None]; fx = np.fft.fftfreq(n)[None, :]
        for sig, w in ((1.5, 0.2), (4.0, 0.35), (10.0, 0.45)):
            g = np.exp(-2 * (math.pi * sig) ** 2 * (fx * fx + fy * fy))
            a = np.real(np.fft.ifft2(np.fft.fft2(r.random((n, n))) * g))
            out += (a - a.mean()) / (a.std() + 1e-9) * w
        _NOISE = np.clip(0.5 + out * 0.22, 0, 1)
    return _NOISE


def smoke(s, img, depth, puffs, flash=0.0):
    """Puffs of cloud drawn over the picture, far ones first: each a soft round blob with a ragged edge (noise), lit from
    above, hidden where something nearer stands (the depth), its lightning glowing in its middle; sparks (alpha 0) added."""
    if not puffs:
        return img
    H, W = img.shape[:2]
    N = noise_tex(); nn = N.shape[0]
    fw = unit(s.target - s.eye); rt = unit(np.cross(fw, s.up)); up = np.cross(rt, fw)
    th = math.tan(math.radians(s.fov) / 2)
    foc = (H / 2) / th
    dark = vec(0.07, 0.08, 0.115) + vec(0.25, 0.27, 0.33) * flash
    light = vec(0.30, 0.33, 0.42) + vec(0.6, 0.64, 0.75) * flash
    items = []
    for c, r, al, g, sd in puffs:
        d = np.asarray(c, float) - s.eye
        z = float(d @ fw)
        if z < 0.05:
            continue
        items.append((float(np.linalg.norm(d)), z, d, r, al, g, sd))
    items.sort(key=lambda q: -q[0])
    for dist, z, d, r, al, g, sd in items:
        px = (float(d @ rt) / z / (th * W / H) + 1) * 0.5 * W
        py = (1 - float(d @ up) / z / th) * 0.5 * H
        R = max(0.8, r * foc / z)
        x0, x1 = int(max(0, px - R - 1)), int(min(W, px + R + 2)); y0, y1 = int(max(0, py - R - 1)), int(min(H, py + R + 2))
        if x0 >= x1 or y0 >= y1:
            continue
        yy, xx = np.mgrid[y0:y1, x0:x1]
        u = (xx + 0.5 - px) / R; v = (yy + 0.5 - py) / R
        m = np.clip(1 - (u * u + v * v), 0, 1)
        occ = np.clip((depth[y0:y1, x0:x1] - (dist - r * 0.5)) / max(r * 0.6, 0.01), 0, 1)
        if al <= 0:                                   # a spark
            img[y0:y1, x0:x1] += g[None, None, :] * (np.exp(-(u * u + v * v) * 3.0) * occ)[:, :, None]
            continue
        sc = 0.35 + 0.15 * (sd % 3)
        # (the noise between its texels: a puff large in the picture has no blocks in its edge)
        fy, fx = (v * sc * nn * 0.5 + sd * 37) % nn, (u * sc * nn * 0.5 + sd * 91) % nn
        iy, ix = fy.astype(int), fx.astype(int)
        ty, tx = fy - iy, fx - ix
        iy1, ix1 = (iy + 1) % nn, (ix + 1) % nn
        nz = (N[iy, ix] * (1 - tx) + N[iy, ix1] * tx) * (1 - ty) + (N[iy1, ix] * (1 - tx) + N[iy1, ix1] * tx) * ty
        a = np.clip((m + (nz - 0.5) * 0.9 - 0.08) * 2.2, 0, 1) * al * occ
        lt = np.clip(0.55 - 0.45 * v + (nz - 0.5) * 0.7, 0, 1)
        col = dark[None, None, :] + (light - dark)[None, None, :] * lt[:, :, None]
        box = img[y0:y1, x0:x1]
        box[:] = box * (1 - a[:, :, None]) + col * a[:, :, None]
        if np.any(g > 0):
            box += g[None, None, :] * (m * m * nz * 1.6 * occ * al)[:, :, None]
    return img


def post(s, rgb, depth, t, rain=1.0, lamps=(), seed=7, flash=0.0, puffs=(), crafts=()):
    """The rendered picture (0..1 floats) and its depth, finished: the storm's smoke, the craft, glow, then rain."""
    img = smoke(s, rgb.copy(), depth, puffs, min(1.0, flash))
    img = craft_layer(s, img, depth, crafts, flash)
    img = glow(img)
    col, al = rain_layer(s, depth, t, rain, seed, lamps)
    lift = (1.0 + 0.8 * min(flash, 1.2)) * s.fade         # (the rain comes and goes with the picture: not over the black)
    img = img * (1 - al[:, :, None] * 0.35) + col * lift
    return np.clip(img, 0, 1)


def render_frame(i, out_png, size, ss, work, depth=False):
    from PIL import Image
    s = frame(i, size, ss)
    scn = os.path.join(work, 'f%04d.scn' % i); ppm = scn[:-4] + '.ppm'; dep = scn[:-4] + '.dep'
    s.write(scn)
    import time
    t0 = time.time()
    subprocess.run([RENDER, scn, ppm, dep], check=True)
    print('frame %d: %.1f s' % (i, time.time() - t0), flush=True)
    im = Image.open(ppm).convert('RGB')
    rgb = np.asarray(im, float) / 255.0
    dep_a = np.fromfile(dep, np.float32).reshape(size[1], size[0])
    info = getattr(s, 'post_info', {})
    out = post(s, rgb, dep_a, i / FPS, **info)
    Image.fromarray((out * 255 + 0.5).astype(np.uint8)).save(out_png)
    for f in (ppm, scn, dep):
        if os.path.exists(f):
            os.remove(f)


def main(argv):
    global OUTFIT

    def opt(name, default):
        return argv[argv.index(name) + 1] if name in argv else default
    OUTFIT = opt('--outfit', OUTFIT)
    if OUTFIT not in ('suit', 'everyday'):
        sys.exit('--outfit: suit or everyday')
    size = tuple(int(v) for v in opt('--size', '640x400').split('x'))
    ss = int(opt('--ss', '3'))
    work = opt('--work', WORK)
    if argv[0] == 'still':
        render_frame(int(argv[1]), argv[2], size, ss, work)
    elif argv[0] == 'frames':
        out = argv[1]
        os.makedirs(out, exist_ok=True)
        a, b = (int(v) for v in opt('--only', '0-%d' % (TOTAL - 1)).split('-'))
        todo = list(range(a, b + 1))
        with ThreadPoolExecutor(int(opt('--jobs', '2'))) as ex:
            list(ex.map(lambda i: render_frame(i, os.path.join(out, 'f%04d.png' % i), size, ss, work), todo))
        print('rendered', len(todo), 'frames to', out)
    else:
        print(__doc__)


if __name__ == '__main__':
    main(sys.argv[1:])
