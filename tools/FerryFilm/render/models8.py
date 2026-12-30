"""What the lift's films (film8.py) add to the models: Twinsen's head with brows (models3's head, film 2's brows), and the thing
in the gas -- a great fish of the undergas, after the one the game's own film of the ride shows (ASCENSEU: a spiny fish with a
heavy jaw gliding by the cage), here with a lantern on a stalk before it: the first that is seen of it."""
import math
import numpy as np
from scenelib import *
import models as M
import models2 as M2
import models3 as M3


def materials(s):
    m = s.mat
    m('fish', srgb(52, 48, 70), 0.5, 30)
    m('fish_belly', srgb(120, 104, 120), 0.4, 24)
    m('fish_fin', srgb(84, 50, 74), 0.35, 20)
    m('fish_spine', srgb(150, 130, 120), 0.5, 40)
    m('fish_tooth', srgb(214, 206, 180), 0.7, 60)
    m('fish_mouth', srgb(40, 14, 20), 0.1, 8)
    m('fish_eye', (0.5, 0.62, 0.26), 0, 1, flags=GLOW)
    m('fish_eye_rim', srgb(30, 28, 40), 0.3, 20)
    m('fish_pupil', (0.01, 0.01, 0.012), 0, 1, flags=GLOW)
    m('lure', (2.6, 4.2, 3.4), 0, 1, flags=GLOW)
    m('fish_spot', (0.5, 1.15, 1.0), 0, 1, flags=GLOW)
    m('lure_stalk', srgb(96, 84, 110), 0.4, 30)


def brow_dz(rad, thick, gap, up, amp):
    """How far forward a brow goes to lie on the lid's cap and not in it (film2.brow_dz)."""
    ly, lz = rad[1] * 1.08 + thick, rad[2] * 1.08 + thick
    y = rad[1] + gap + up * amp * 0.016 + 0.005
    return max(-0.016, lz * math.sqrt(max(0.0, 1 - (y / ly) ** 2)) + 0.004 - rad[2] * 0.5)


def tw_head(s, p):
    """Twinsen's head: models3's, and brows over its eyes (as film 2 has him: the acting is half in them)."""
    q = dict(p)
    q['mouth_wide'] = q.get('mouth_wide', 1.0) * (1 - 0.5 * min(1.0, q.get('mouth_open', 0.0)))
    M3.twinsen_head(s, q)
    big = q.get('eye_big', 1.0) + 0.24 * q.get('fear', 0.0)
    ec = [vec(-0.07, 0.056, 0.084), vec(0.07, 0.056, 0.084)]
    er = vec(0.053 * (0.94 + 0.06 * big), 0.066 * big, 0.048)
    M2.brows(s, 'tw', ec, er, 'brow', q.get('brow_up', 0.0), q.get('brow_in', 0.0), q.get('brow_asym', 0.0), r=0.0068, gap=-0.004,
             dz=brow_dz(er, 0.0055, -0.004, q.get('brow_up', 0.0), 0.8), amp=0.8)


def twinsen(s, pose):
    """Twinsen standing in his racing overalls (the frame's origin his feet, facing +z), his shoulders rounded into his chest."""
    out = M2.twinsen(s, pose, head=tw_head)
    prims = s.groups.get('tw_arms', [])
    n = len(prims) // 2
    for kind, _mat, op, _, params, m in (prims[0], prims[n]) if n else ():
        if kind != RCONE or op != UNION:
            continue
        r1, r2, h = params[0], params[1], params[2]
        s.groups['tw_body'].append((RCONE, s.groups['tw_body'][0][1], UNION, 0.05 * s.kmul, [r1 - 0.006, lerp(r1, r2, 0.5) - 0.006, h * 0.5, 0, 0, 0, 0, 0], m))
    return out


FISH_LEN = 17.0          # snout to tail tip, at size 1
LURE = (5.6, 2.9, 0.0)   # the lantern's place in the fish's frame, at rest


def fish(s, m, t=0.0, size=1.0, look=None, jaw=0.25, name='fish', lure=1.0, beat=1.0):
    """The great fish: its frame m (it swims toward +x, its snout near x 3.4, its tail's tip near -13.5; y up), drawn `size`
    times as big. t: its own time (the tail's sweep, the fins, the lantern's bob); look: a place in the world its eyes turn to;
    jaw: how far its mouth hangs open (0..1); beat: how hard the tail works. Returns the lantern's place (world)."""
    old_k = s.kmul
    s.kmul = old_k * size
    g = name
    sw = math.sin(t * 1.5 * beat)
    with s.push(m @ Sc(size)):
        inv = np.linalg.inv(s.M)
        # the body: a deep, heavy head and shoulders, tapering back
        s.ellipsoid(g, 'fish', (-1.6, 0.1, 0), (5.2, 2.7, 1.9), k=0.5)
        s.ellipsoid(g, 'fish', (1.3, 0.0, 0), (2.5, 2.35, 1.85), k=0.6)
        s.ellipsoid(g, 'fish_belly', (-0.8, -1.25, 0), (4.4, 1.6, 1.5), k=0.9)
        s.ellipsoid(g, 'fish', (0.6, 1.75, 0), (2.2, 1.0, 1.0), k=0.7)                      # the hump of its brow
        # the tail's stock in four pieces, each swung a little further than the one before; then the fin
        at = vec(-5.2, 0.25, 0.0); ang = 0.0; r = 1.55
        for i in range(4):
            ang += (6 + 5 * i) * math.sin(t * 1.5 * beat - 0.55 * (i + 1)) * beat
            nxt = at + vec(-2.0 * math.cos(math.radians(ang)), 0.08, 2.0 * math.sin(math.radians(ang)))
            s.rcone(g, 'fish', at, nxt, r, r * 0.68, k=0.5)
            at = nxt; r *= 0.68
        fin_dir = vec(-math.cos(math.radians(ang * 1.3)), 0, math.sin(math.radians(ang * 1.3)))
        for sy, ln in ((1, 3.3), (-1, 2.8)):
            tip = at + fin_dir * 1.9 + vec(0, sy * ln, 0)
            mid = at + fin_dir * 1.0 + vec(0, sy * ln * 0.45, 0)
            s.rcone(name + '_tail', 'fish_fin', at, mid, 0.34, 0.5, k=0.3)
            s.rcone(name + '_tail', 'fish_fin', mid, tip, 0.5, 0.1, k=0.3)
        # the spines along its back (longest on the hump), a web of fin low between them
        prev = None
        for i in range(9):
            x = 1.6 - i * 0.95
            base = vec(x, 2.25 + 0.42 * math.sin(max(0.0, (x + 5.5) / 7.5) * math.pi) - 0.02 * i * i, 0.0)
            ln = (1.9 - 0.15 * i) * (0.85 + 0.15 * math.sin(i * 2.4))
            tip = base + vec(-0.75 - 0.05 * i, ln, 0.12 * math.sin(t * 1.1 + i))
            s.rcone(name + '_spines', 'fish_spine', base, tip, 0.13, 0.025)
            if prev is not None:
                s.rcone(name + '_web', 'fish_fin', lerp(prev[0], prev[1], 0.45), lerp(base, tip, 0.45), 0.1, 0.1)
                s.rcone(name + '_web', 'fish_fin', lerp(prev[0], prev[1], 0.15), lerp(base, tip, 0.15), 0.16, 0.16)
            prev = (base, tip)
        # the side fins, paddling
        for side in (-1, 1):
            fl = 22 * math.sin(t * 1.9 + (0 if side > 0 else 0.6))
            root = vec(0.4, -0.95, side * 1.7)
            tip = root + vec(-2.3, -0.9 + 0.02 * fl, side * (1.5 + 0.03 * fl))
            s.rcone(name + '_fins', 'fish_fin', root, lerp(root, tip, 0.55), 0.3, 0.62, k=0.2)
            s.rcone(name + '_fins', 'fish_fin', lerp(root, tip, 0.55), tip, 0.62, 0.12, k=0.2)
        # lights along its flank: a row of small cold lamps from the gills to the tail's root, a few under the belly (as the
        # fishes of the deep have them: they give its size away as it goes by)
        for side in (-1, 1):
            for i in range(13):
                x = 0.2 - i * 0.52
                zz = 1.9 * math.sqrt(max(0.05, 1 - ((x + 1.6) / 5.2) ** 2 - 0.02))
                s.sphere(name + '_spots', 'fish_spot', (x, -0.2 - 0.25 * math.sin(i * 0.5), side * (zz - 0.02)), 0.075 + 0.02 * math.sin(i * 1.7))
            for i in range(6):
                x = 0.6 - i * 0.9
                s.sphere(name + '_spots', 'fish_spot', (x, -1.75 + 0.03 * i * i, side * 1.15 * math.sqrt(max(0.1, 1 - ((x + 0.8) / 4.4) ** 2))), 0.055)
        # the jaw: slung under the head and out past the snout, teeth standing up round it; the mouth's dark between
        drop = 0.25 + 0.9 * jaw
        s.ellipsoid(g, 'fish', (2.0, -1.35 - drop * 0.5, 0), (2.3, 0.75, 1.55), rot=Rz(-8 - 14 * jaw), k=0.35)
        s.ellipsoid(name + '_mouth', 'fish_mouth', (2.5, -0.85 - drop * 0.3, 0), (1.7, 0.3 + 0.35 * jaw, 1.35))
        for i in range(11):
            a = (i - 5) / 5.0
            x = 4.05 - 1.5 * a * a; z = 1.38 * a
            y = -1.05 - drop * 0.75 + 0.18 * a * a
            h = (0.75 if i % 2 == 0 else 0.5) * (1.0 - 0.25 * abs(a))
            s.ccone(name + '_teeth', 'fish_tooth', (x, y, z), (x - 0.1, y + h, z * 0.96), 0.12, 0.012, rnd=0.01)
        for i in range(8):                       # the upper row, shorter, pointing down
            a = (i - 3.5) / 3.5
            x = 3.55 - 1.3 * a * a; z = 1.25 * a
            s.ccone(name + '_teeth', 'fish_tooth', (x, -0.5, z), (x + 0.05, -0.92, z), 0.1, 0.012, rnd=0.01)
        # the eyes: pale lamps as big as Twinsen's head and chest, a dark rim, the pupil turned to what it looks at
        for side in (-1, 1):
            c = vec(2.25, 0.75, side * 1.42)
            s.torus(name + '_eyes', 'fish_eye_rim', c, 0.5, 0.12, rot=Rx(90) @ Rz(-side * 12))
            s.sphere(name + '_eyes', 'fish_eye', c, 0.47)
            d = unit(vec(0.5, -0.1, side))
            if look is not None:
                lp = (inv @ np.append(np.asarray(look, float), 1.0))[:3]
                want = unit(lp - c)
                if want[2] * side > 0.05:        # (only what is on its own side)
                    d = unit(d * 0.35 + want * 0.65)
            s.ellipsoid(name + '_pupil', 'fish_pupil', c + d * 0.37, (0.085, 0.3, 0.16))                 # a slit
            # a heavy brow over it, slanting down to the snout
            s.ellipsoid(g, 'fish', c + vec(0.1, 0.5, -side * 0.12), (0.85, 0.22, 0.5), rot=Rz(-16), k=0.25)
        # the lantern: a stalk from the brow, arching forward, the bulb swinging at its end
        bob = vec(0.25 * math.sin(t * 1.3), 0.2 * math.sin(t * 2.1 + 1), 0.3 * math.sin(t * 0.9 + 2))
        ctl = [vec(2.3, 2.3, 0), vec(2.9, 3.5, 0) + bob * 0.3, vec(4.4, 3.9, 0) + bob * 0.7, vec(*LURE) + bob]
        pts = []
        for i in range(13):
            u = i / 12.0
            a = lerp(lerp(ctl[0], ctl[1], u), lerp(ctl[1], ctl[2], u), u); b = lerp(lerp(ctl[1], ctl[2], u), lerp(ctl[2], ctl[3], u), u)
            pts.append(lerp(a, b, u))
        for i in range(12):
            s.rcone(name + '_stalk', 'lure_stalk', pts[i], pts[i + 1], 0.13 - 0.007 * i, 0.13 - 0.007 * (i + 1), k=0.05)
        bulb = pts[-1] + vec(0.12, -0.3, 0)
        if lure > 0:
            s.sphere(name + '_lure', 'lure', bulb, 0.3)
        else:
            s.sphere(name + '_lure', 'lure_stalk', bulb, 0.3)
        out = s.world(bulb)
    s.kmul = old_k
    return out
