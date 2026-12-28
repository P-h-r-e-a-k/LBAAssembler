"""Film 2's models ("The Spell", film2.py), built from rounded solids (scenelib) as film 1's are: Twinsen standing (models.py's,
in the mod's racing overalls, no medallion), Zoe, the Weather Wizard and Raph the lighthouse keeper (the game's two rabbibunnies:
entity 67, BODY.HQR 111, and entity 19, BODY.HQR 32), an umbrella, the Wizard's storm-in-a-pot, Raph's storm lantern -- and the top of
the mod's Citadel lighthouse (lighthouse.py builds its walls as textured triangles).

Units as film 1's: a game unit / 1000. Every character stands with its feet on the ground at its origin, facing +z."""
import math
import numpy as np
from scenelib import *
import models as M


def materials(s):
    m = s.mat
    # Zoe (her dress the game's red, toward the films' pink; her hair the films' blonde)
    m('zoe_skin', srgb(214, 150, 108), 0.22, 26, flags=SKIN)
    m('zoe_lid', srgb(204, 140, 100), 0.22, 26, flags=SKIN)
    m('dress', srgb(196, 46, 82), 0.3, 30)
    m('dress_dark', srgb(130, 24, 50), 0.2, 20)
    m('blonde', srgb(236, 196, 92), 0.7, 40)
    m('blonde_dark', srgb(180, 128, 52), 0.5, 30)
    m('zoe_lip', srgb(196, 40, 56), 0.5, 50)
    m('zoe_iris', srgb(40, 120, 190), 0.9, 140)
    m('lash', srgb(30, 18, 14), 0.1, 10)
    m('silver', srgb(206, 212, 222), 1.0, 90, refl=0.35)
    m('earring', srgb(70, 150, 220), 0.9, 90)
    m('zoe_shoe', srgb(52, 120, 84), 0.4, 40)
    # the rabbibunnies' fur, eyes, teeth
    m('fur', srgb(122, 72, 40), 0.18, 14, flags=SKIN)
    m('fur_dark', srgb(70, 38, 22), 0.15, 12, flags=SKIN)
    m('fur_light', srgb(196, 146, 100), 0.18, 14, flags=SKIN)
    m('ear_in', srgb(214, 150, 130), 0.15, 12, flags=SKIN)
    m('bun_nose', srgb(36, 20, 16), 0.8, 60)
    m('tooth', srgb(246, 242, 226), 0.6, 60)
    m('bun_iris', srgb(120, 74, 30), 0.9, 140)
    # the Wizard (the films': a sky-blue robe and hat, gold bands, a blond beard)
    m('robe', srgb(96, 164, 214), 0.25, 20)
    m('robe_dark', srgb(48, 96, 150), 0.2, 16)
    m('robe_in', srgb(40, 70, 112), 0.1, 10)
    m('hat', srgb(110, 176, 222), 0.3, 24)
    m('beard', srgb(242, 218, 150), 0.35, 20)
    m('beard_dark', srgb(190, 150, 70), 0.3, 16)
    m('wiz_brow', srgb(172, 166, 150), 0.12, 10)           # (his brows: grey-white, matt, so they don't shine like the beard)
    m('band_gold', srgb(226, 176, 60), 1.0, 90, refl=0.25)
    m('star_gold', srgb(250, 210, 90), 1.0, 90, refl=0.2)
    m('wiz_shoe', srgb(70, 110, 160), 0.3, 30)
    # Raph, as the game draws its body 32: a sailor's T-shirt, white with navy hoops (the body's one texture: rows of the palette's
    # 62 and 197 by turns, some nine and a half of them from hem to collar), long blue-green shorts and shiny shoes of their
    # colour (the palette's ramp at 160); his fur a pinkish tan (the ramp at 16), his ears and hands its dark brown, his eyes
    # the shorts' blue-green
    m('tshirt', srgb(228, 228, 222), 0.12, 12)
    m('tshirt_navy', srgb(27, 75, 103), 0.12, 12)
    m('tshirt_dark', srgb(140, 142, 140), 0.1, 10)
    m('shorts', srgb(54, 140, 150), 0.04, 10)
    m('shorts_dark', srgb(14, 70, 80), 0.05, 10)
    m('raph_shoe', srgb(66, 152, 160), 0.8, 60, refl=0.1)
    m('raph_fur', srgb(158, 112, 86), 0.18, 14, flags=SKIN)
    m('raph_fur_light', srgb(186, 142, 114), 0.18, 14, flags=SKIN)
    m('raph_fur_dark', srgb(92, 62, 36), 0.15, 12, flags=SKIN)
    m('raph_ear_in', srgb(70, 46, 28), 0.12, 10, flags=SKIN)
    m('raph_iris', srgb(36, 150, 158), 0.9, 140)
    # the umbrella
    m('brolly', srgb(40, 48, 74), 0.45, 40)
    m('brolly_trim', srgb(214, 190, 92), 0.5, 40)
    m('brolly_rib', srgb(30, 30, 34), 0.6, 60)
    m('brolly_handle', srgb(120, 60, 30), 0.5, 50)
    # the pot and its storm
    m('pot', srgb(222, 206, 172), 0.6, 60, refl=0.1)
    m('pot_glaze', srgb(44, 84, 156), 0.9, 90, refl=0.25)
    m('pot_dark', srgb(40, 20, 14), 0.1, 10)
    m('cork', srgb(186, 140, 90), 0.1, 10)
    m('string', srgb(210, 190, 150), 0.1, 10)
    m('storm', srgb(74, 80, 104), 0.05, 8)
    m('storm_top', srgb(140, 148, 176), 0.05, 8)
    m('storm_glow', (1.1, 1.35, 2.2), 0, 1, flags=GLOW)
    m('spark', (6.0, 6.2, 7.5), 0, 1, flags=GLOW)
    m('spark_warm', (7.0, 5.6, 2.6), 0, 1, flags=GLOW)
    # the lantern
    m('lantern_iron', srgb(34, 32, 30), 0.6, 50)
    m('lantern_glow', (5.5, 3.6, 1.5), 0, 1, flags=GLOW)
    m('lantern_glass', (2.4, 1.6, 0.75), 0, 1, flags=GLOW)


# ---------------------------------------------------------------- shared
def blink(t, at, dur=0.22):
    """The lids' fall for a blink at time `at` (0 open .. 1 shut)."""
    x = (t - at) / dur
    return math.sin(math.pi * x) ** 0.6 if 0 < x < 1 else 0.0


def _frame(fw, up):
    """A rotation whose z is fw and y as near up as it can be."""
    z = unit(fw); x = unit(np.cross(up, z)); y = np.cross(z, x)
    m = np.eye(4); m[:3, 0] = x; m[:3, 1] = y; m[:3, 2] = z
    return m


BROW_K = 0.004      # how far a brow's pieces blend into each other (more than nothing, and each joint swells into a bead: a large
                    # picture shows them; film 2 sets 0)


def brows(s, prefix, centres, rad, mat, up=0.0, inner=0.0, asym=0.0, r=0.006, gap=0.012, dz=0.0, bushy=0.0, flick=0.0, amp=1.0,
          top=None, amp_down=None):
    """Brows over a pair of eyes (centres, radii rad): arcs of hair just above them, on the face. up: raised (+) or lowered
    (-), about -1..1; inner: their inner ends up (+, worried or surprised) or down (-, cross or determined); asym: the left one
    (-x) up and the right down (a knowing look); bushy: tufts along them (the Wizard's); flick: their outer ends swept up (+)
    or down round the eye (-); amp: how far up they move (amp_down: down; amp if None); top: the highest their middle may go
    (the head's line)."""
    rad = np.asarray(rad, float)
    for side, c in zip((-1, 1), centres):
        c = np.asarray(c, float)
        u = up + (asym if side < 0 else -asym)
        u *= amp if (u > 0 or amp_down is None) else amp_down
        lift = c[1] + rad[1] + gap + u * 0.016
        if top is not None and lift > top:          # (a soft ceiling: raised, they flatten against the head, not over it)
            lift = top + (lift - top) * 0.25
        ctl = [vec(c[0] - side * 0.62 * rad[0], lift - 0.004 + inner * 0.013 + 0.004 * u, c[2] + rad[2] * 0.62 + dz),
               vec(c[0] - side * 0.1 * rad[0], lift + 0.009 + 0.003 * u, c[2] + rad[2] * 0.5 + dz),
               vec(c[0] + side * 0.55 * rad[0], lift + 0.006 - inner * 0.004 + flick * 0.008, c[2] + rad[2] * 0.22 + dz),
               vec(c[0] + side * 0.95 * rad[0], lift - 0.006 - inner * 0.01 + flick * 0.026, c[2] - rad[2] * 0.18 + dz)]
        pts = curve(ctl, 3)
        g = '%s_brow_%s' % (prefix, 'l' if side < 0 else 'r')
        n = len(pts)
        for j, (a, b) in enumerate(zip(pts, pts[1:])):
            f0, f1 = j / (n - 1), (j + 1) / (n - 1)
            w0 = r * (0.75 + 0.5 * math.sin(math.pi * min(1.0, f0 * 1.3)) ** 0.7) * (1 - 0.45 * f0)
            w1 = r * (0.75 + 0.5 * math.sin(math.pi * min(1.0, f1 * 1.3)) ** 0.7) * (1 - 0.45 * f1)
            s.rcone(g, mat, a, b, w0, w1, k=BROW_K)
        for j in range(int(6 * bushy)):             # (soft lumps along it, the outer ones swept up and out)
            f = (j + 0.5) / (6 * bushy)
            a = pts[int(f * (n - 1))]
            tip = a + vec(side * (0.003 + 0.004 * f), 0.0015 * math.sin(j * 2.1) + 0.006 * f * flick - 0.002 * f, 0.003)
            s.capsule(g, mat, a, tip, r * (1.05 - 0.35 * f), k=0.008)


def eyes(s, prefix, centres, rad, gaze, lids, lids_low, lid_tilt, pupil, iris_mat, lid_mat, iris_r=0.021, look_out=0.05,
         lashes=0, glint=True):
    """Big cartoon eyes (models.py's, for any face): white balls, the iris and pupil painted where the gaze points, lids as caps of
    skin cut by a slanted plane; lashes: how many dark strokes on each upper lid."""
    gx, gy = gaze
    for side, c in zip((-1, 1), centres):
        c = np.asarray(c, float)
        e = '%s_eye_%s' % (prefix, 'l' if side < 0 else 'r')
        s.ellipsoid(e, 'eye', c, rad)
        gdir = unit(vec(-gx * 0.7 - side * look_out, gy * 0.55 - 0.05, 1.0))
        ic = c + gdir * np.asarray(rad)
        s.sphere(e, iris_mat, ic, iris_r, op=PAINT, k=0.002)
        s.sphere(e, 'pupil', ic + gdir * 0.003, iris_r * 0.5 * pupil, op=PAINT, k=0.002)
        if glint:
            s.sphere(e, 'glint', ic + vec(0.008, 0.011, 0.004) * (iris_r / 0.021), 0.005 * (iris_r / 0.021), op=PAINT, k=0.001)
        slant = Rz(-side * lid_tilt)
        lr = np.asarray(rad) * 1.07 + 0.0035
        if lids > 0.01:
            ly = rad[1] * (1 - 2 * lids)
            g = e + '_lid'
            s.ellipsoid(g, lid_mat, c, lr)
            s.box(g, 'lid_edge', (0, 0, 0), (0.3, 0.3, 0.3), rot=T(*c) @ slant @ T(0, ly - 0.3, 0), rnd=0, op=SUB)
        if lids_low > 0.01:
            ly = -rad[1] * (1 - lids_low)
            g = e + '_lid2'
            s.ellipsoid(g, lid_mat, c, lr)
            s.box(g, 'lid_edge', (0, 0, 0), (0.3, 0.3, 0.3), rot=T(*c) @ Rz(side * lid_tilt * 0.4) @ T(0, ly + 0.3, 0), rnd=0, op=SUB)
        for j in range(lashes):
            # (at the outer end of the upper lid's edge, swept out and up)
            f = (j + 1) / (lashes + 0.5)
            ly = rad[1] * (1 - 2 * max(lids, 0.1))
            ang = math.asin(max(-0.95, min(0.95, ly / (rad[1] * 1.07))))
            a = side * (0.55 + 0.75 * f)
            base = c + slant[:3, :3] @ vec(math.sin(a) * rad[0] * 1.07 * math.cos(ang), ly, math.cos(a) * rad[2] * 1.07 * math.cos(ang))
            tip = base + unit(vec(side * (0.7 + 0.6 * f), 0.6 - 0.2 * f, 0.2)) * (0.012 + 0.004 * f)
            s.rcone(e + '_lash', 'lash', base, tip, 0.0032, 0.0014)


# ---------------------------------------------------------------- Twinsen, standing
def twinsen(s, pose, head=None):
    """Twinsen standing (models.py's, his legs by IK, his hips models.HIP_H up; his head twinsen_head's, or `head`'s): the
    current frame's origin his feet."""
    with s.push(T(0, M.HIP_H, 0)):
        return M.twinsen(s, pose, sitting=False, head=head or twinsen_head)


def twinsen_head(s, p):
    """Twinsen's head for film 2 (models.twinsen's frame for it): the game's big round head -- rounder than film 1's egg, full
    cheeks that round up as he smiles, the big eyes, brows to talk with, a ball of a nose, a mouth that curls; the pony tail in
    its red ring on his crown."""
    hd = 'tw_head'
    sm, mo, mw = p['smile'], p['mouth_open'], p['mouth_wide']
    s.capsule(hd, 'skin', (0, -0.235, -0.022), (0, -0.13, -0.012), 0.037, k=0.02)           # the neck
    s.ellipsoid(hd, 'skin', (0, 0.014, 0.0), (0.124, 0.15, 0.128), k=0.03)                 # the head: big, round
    s.ellipsoid(hd, 'skin', (0, -0.052, 0.01), (0.126, 0.108, 0.124), k=0.05)             # cheeks and chin
    for side in (-1, 1):                                                                     # the cheeks, rounding up with a smile
        s.sphere(hd, 'skin', (side * 0.064, -0.058 + 0.012 * max(0.0, sm), 0.084), 0.03 + 0.008 * max(0.0, sm), k=0.035)
    s.sphere(hd, 'nose', (0, -0.028, 0.136), 0.027, k=0.012)                                 # the nose: a ball
    for side in (-1, 1):                                                                     # the ears
        s.ellipsoid(hd, 'skin', (side * 0.127, -0.022, -0.012), (0.02, 0.04, 0.03), k=0.008)
        s.ellipsoid(hd, 'skin_dark', (side * 0.145, -0.02, -0.006), (0.012, 0.024, 0.017), op=SUB, k=0.008)
    # the mouth: a curling line, its corners up (or down); open, a hole with his tongue and a hint of teeth
    my = -0.098
    s.ellipsoid(hd, 'skin', (0, my - 0.02 - mo * 0.034, 0.108), (0.032, 0.011, 0.014), k=0.014)   # the lower lip
    if mo > 0.04:
        s.ellipsoid(hd, 'mouth', (0, my - mo * 0.024 + 0.004 * sm, 0.122), (0.036 * mw + 0.008 * mo, 0.004 + mo * 0.042, 0.05),
                    op=SUB, k=0.005)
        s.box(hd, 'tooth', (0, my + 0.004 - mo * 0.004, 0.11), (0.022 * mw, 0.004, 0.05), rnd=0.002, op=PAINT, k=0.002)
        if mo > 0.3:
            s.ellipsoid(hd, 'tongue', (0, my - mo * 0.052, 0.082), (0.024 * mw, 0.012, 0.034))
    w = 0.04 * mw * (1.0 if mo <= 0.04 else max(0.0, 1 - mo * 4))
    if w > 0.004:
        n = 8
        pts = []
        for i in range(n + 1):
            x = -w + 2 * w * i / n
            pts.append((x, my + sm * 0.022 * ((x / w) ** 2 - 0.35) + p.get('smirk', 0.0) * 0.008 * (x / w)))
        for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
            L = math.hypot(x1 - x0, y1 - y0) / 2
            s.box(hd, 'lip', ((x0 + x1) / 2, (y0 + y1) / 2, 0.1), (L + 0.003, 0.0045, 0.05),
                  rot=Rz(math.degrees(math.atan2(y1 - y0, x1 - x0))), rnd=0.004, op=PAINT, k=0.0025)
    # the eyes, and brows over them
    big = p['eye_big']
    ec = [vec(-0.051, 0.05, 0.09), vec(0.051, 0.05, 0.09)]
    er = vec(0.047 * (0.94 + 0.06 * big), 0.062 * big, 0.046)
    eyes(s, 'tw', ec, er, p['gaze'], p['lids'], p['lids_low'], p['lid_tilt'], p['pupil'], 'iris', 'lid', iris_r=0.022, look_out=0.05)
    brows(s, 'tw', ec, er, 'brow', p.get('brow_up', 0.0), p.get('brow_in', 0.0), p.get('brow_asym', 0.0), r=0.0068, gap=0.012, dz=-0.012)
    # the pony tail (models.twinsen's): a thick tuft up through the red ring on his crown, swept back and over like a comma;
    # stiff on end with a fright
    lift, sway = p['tail_lift'], p['tail_sway']
    with s.push(T(0, 0.152, -0.024) @ Rz(sway) @ Ry(p['tail_turn'] * (1 - lift)) @ Rx(-16 * (1 - lift) + p['tail_nod'])):
        s.torus('tw_band', 'band', (0, 0.0, 0), 0.05, 0.0175)
        rest = [(-0.03, 0.0, 0.042), (0.05, -0.002, 0.06), (0.118, -0.026, 0.07), (0.172, -0.078, 0.07), (0.196, -0.145, 0.064),
                (0.18, -0.212, 0.054), (0.132, -0.258, 0.04)]
        up = [(-0.03, 0.0, 0.042), (0.045, 0.0, 0.058), (0.105, 0.0, 0.066), (0.165, 0.004, 0.067), (0.22, 0.0, 0.061),
              (0.265, -0.008, 0.05), (0.296, -0.018, 0.036)]
        ctl = [tuple(lerp(np.asarray(q0), np.asarray(q1), lift)) for q0, q1 in zip(rest, up)]
        path = curve(ctl, 3)
        for sx, rr in ((0.0, 1.0), (-1.0, 0.8), (1.0, 0.8)):
            prev = None
            for n, (y, z, r) in enumerate(path):
                o = math.sin(math.pi * n / (len(path) - 1)) ** 0.6
                q = (sx * r * 0.3 * o, y - abs(sx) * 0.006, z + abs(sx) * r * 0.1 * o, r * (rr + (1 - rr) * (1 - o)))
                if prev:
                    s.rcone('tw_hair', 'hair', prev[:3], q[:3], prev[3], q[3], k=0.012)
                prev = q


def test_twinsen(s):
    twinsen(s, dict(smile=0.5, head_yaw=10, gaze=(0.2, 0.1)))


def test_head(s):
    twinsen(s, dict(smile=0.5, gaze=(0.0, 0.0), lids=0.2))


# ---------------------------------------------------------------- arms (any character)
def arm(s, group, hand_group, side, shoulder, tgt, fw, pn, l1, l2, r_sh, r_el, r_wr, sleeve, hand_mat, curl=0.35, spread=0.3,
        hand_size=1.0, fingers=4, cuff=None, pole=None, bare=None, point=0.0):
    """An arm from the shoulder (the current frame) to the palm at tgt, the elbow by IK; sleeve the cloth's material
    (bare: the material below the sleeve's end, `cuff` the fraction of the forearm it reaches, None all the way). Returns the
    palm's world place, the elbow and wrist (current frame)."""
    sh = np.asarray(shoulder, float); tgt = np.asarray(tgt, float)
    fw = unit(fw)
    elbow, wrist = M.ik(sh, tgt - fw * 0.06 * hand_size, l1, l2, pole if pole is not None else (side * 0.9, -0.8, -0.35))
    palm = wrist + fw * 0.06 * hand_size
    s.rcone(group, sleeve, sh, elbow, r_sh, r_el, k=0.035)
    if bare is None:
        s.rcone(group, sleeve, elbow, wrist - (wrist - elbow) * 0.06, r_el, r_wr, k=0.03)
    else:
        f = 0.0 if cuff is None else cuff
        mid = elbow + (wrist - elbow) * f
        if f > 0:
            s.rcone(group, sleeve, elbow, mid, r_el, lerp(r_el, r_wr, f), k=0.03)
        s.rcone(group, bare, mid, wrist, lerp(r_el, r_wr, f) * 0.8, r_wr * 0.8, k=0.02)
    s.capsule(hand_group, hand_mat, wrist - unit(wrist - elbow) * 0.02, palm - fw * 0.02 * hand_size, 0.022 * hand_size, k=0.012)
    M.hand(s, hand_group, side, palm, fw, pn, curl, spread, mat=hand_mat, size=hand_size, fingers=fingers, point=point)
    return s.world(palm), elbow, wrist


def _hand_args(p, key, side, sitting=False):
    tgt, fw, pn = p.get(key), p.get(key + '_fw'), p.get(key + '_palm')
    if tgt is None:
        tgt = vec(side * 0.2, 0.0, 0.04); fw = vec(side * 0.15, -1, 0.1) if fw is None else fw; pn = vec(-side, 0, 0.1) if pn is None else pn
    if fw is None:
        fw = vec(0, -1, 0.2)
    if pn is None:
        pn = vec(-side, 0, 0)
    return np.asarray(tgt, float), np.asarray(fw, float), np.asarray(pn, float)


def _to_local(s, M_body, v, w=1.0):
    inv = np.linalg.inv(M_body)
    return (inv @ np.array([v[0], v[1], v[2], w]))[:3]


def curve(ctl, per=3):
    """A Catmull-Rom curve through control points (each a tuple of numbers): the points along it."""
    ctl = [np.asarray(c, float) for c in ctl]
    ctl = [ctl[0]] + ctl + [ctl[-1]]
    path = []
    for j in range(len(ctl) - 3):
        for st in range(per):
            w = st / float(per)
            a, b, c, d = ctl[j:j + 4]
            path.append(0.5 * ((2 * b) + (-a + c) * w + (2 * a - 5 * b + 4 * c - d) * w * w + (-a + 3 * b - 3 * c + d) * w ** 3))
    path.append(ctl[-2])
    return path


def tube(s, group, mat, pts, k=0.01):
    """Round cones along points (x, y, z, r)."""
    for a, b in zip(pts, pts[1:]):
        s.rcone(group, mat, a[:3], b[:3], a[3], b[3], k=k)


# ---------------------------------------------------------------- Zoe
ZOE_POSE = dict(M.DEFAULT_POSE)
ZOE_POSE.update(dict(hair_sway=0.0, hair_nod=0.0, belly=1.0, skirt_sway=0.0, lids=0.12, smile=0.35))
ZOE_HIP = 0.50


def zoe(s, pose=None, head=None):
    """Zoe standing: her head the films' -- the egg of Twinsen's family, big eyes with lashes, a pointed little nose, red lips,
    her blonde hair up in a knot on her crown, its tail curled back; blue earrings, a silver pendant -- her dress the game's,
    long, red, its neck in a V, she expecting. head: a function(s, pose) drawing another head in this one's place (models3's).
    Returns her head's and hands' places (world)."""
    p = dict(ZOE_POSE)
    if pose:
        p.update(pose)
    out = {}
    with s.push(T(0, ZOE_HIP, 0)):
        # her shoes under the hem
        q = dict(M.STAND_POSE); q.update({k: v for k, v in p.items() if k in M.STAND_POSE})
        for side, key in ((-1, 'foot_l'), (1, 'foot_r')):
            fx, fz = q[key]
            t = math.radians(q[key + '_turn'])
            fwd = vec(math.sin(t), 0, math.cos(t))
            heel = vec(fx, -ZOE_HIP + 0.035 + q[key + '_lift'], fz - 0.02)
            s.rcone('zo_shoe', 'zoe_shoe', heel, heel + fwd * 0.1 + vec(0, -0.004, 0), 0.035, 0.03, k=0.02)
        sw = p['skirt_sway']
        body_m = Rx(p['lean']) @ Ry(p['twist'])
        # the skirt: from her hips to her ankles, flaring a little, swinging with her
        sk = 'zo_dress'
        hem = vec(0.012 * sw, -ZOE_HIP + 0.075, 0.02 + 0.01 * sw)
        s.ccone(sk, 'dress', hem, vec(0, 0.06, 0.0), 0.21, 0.125, rnd=0.03, k=0.03)
        s.torus(sk, 'dress_dark', hem + vec(0, 0.012, 0), 0.19, 0.016, k=0.01)
        with s.push(T(0, 0.02, 0) @ body_m):
            bd = 'zo_body'
            hu = p['hunch']
            sy = 0.30 + hu * 0.025
            s.rcone(bd, 'dress', (0, -0.04, 0.0), (0, 0.24, 0.0), 0.125, 0.10, k=0.05)
            s.capsule(bd, 'dress', (-0.1, sy - 0.01, 0), (0.1, sy - 0.01, 0), 0.055, k=0.06)
            for side in (-1, 1):                     # her bust
                s.sphere(bd, 'dress', (side * 0.052, 0.2, 0.062), 0.058, k=0.04)
            b = p['belly']
            s.ellipsoid(bd, 'dress', (0, 0.035, 0.05 + 0.015 * b), (0.125, 0.115, 0.085 + 0.03 * b), k=0.07)   # expecting
            # bare above the dress: her shoulders, her neck and the V of her neckline; the dress's straps over her shoulders
            s.box(bd, 'zoe_skin', (0, sy + 0.08, 0), (0.3, 0.075, 0.3), rnd=0, op=PAINT, k=0.006)
            s.box(bd, 'zoe_skin', (0, sy - 0.01, 0.1), (0.058, 0.058, 0.08), rot=Rz(45), rnd=0, op=PAINT, k=0.003)
            for sgn in (-1, 1):
                s.box(bd, 'dress', (sgn * 0.085, sy + 0.02, 0), (0.022, 0.06, 0.2), rnd=0, op=PAINT, k=0.004)
            # her necklace: a silver chain round the neck and a round pendant on her breastbone
            s.torus(bd, 'silver', (0, sy + 0.025, 0.004), 0.058, 0.006, rot=Rx(-22), k=0.004)
            s.ellipsoid('zo_pendant', 'silver', (0, sy - 0.05, 0.085), (0.02, 0.022, 0.008), rot=Rx(-20))
            # her arms: bare
            ar = 'zo_arms'
            for side, key in ((-1, 'hand_l'), (1, 'hand_r')):
                sh = vec(side * 0.15, sy - 0.005 + p.get(key + '_shrug', 0.0), 0.0)
                tgt, fw, pn = _hand_args(p, key, side)
                Mb = T(0, 0.02, 0) @ body_m
                tgt = _to_local(s, Mb, tgt); fw = _to_local(s, Mb, fw, 0.0); pn = _to_local(s, Mb, pn, 0.0)
                palm, el, wr = arm(s, ar, 'zo_hand_l' if side < 0 else 'zo_hand_r', side, sh, tgt, fw, pn, 0.195, 0.19, 0.042, 0.034, 0.028,
                                   'zoe_skin', 'zoe_skin', p[key + '_curl'], p[key + '_spread'], hand_size=0.88, point=p.get(key + '_point', 0.0))
                out[key] = palm
            # her head
            with s.push(T(0, sy + 0.04, 0.0) @ Ry(p['head_yaw']) @ Rx(p['head_pitch']) @ Rz(p['head_roll']) @ T(0, 0.19, 0.012)):
                out['head'] = s.world((0, 0, 0))
                (head or _zoe_head)(s, p)
    return out


def _zoe_head(s, p):
    hd = 'zo_head'
    s.capsule(hd, 'zoe_skin', (0, -0.225, -0.02), (0, -0.12, -0.01), 0.033, k=0.02)        # the neck
    s.ellipsoid(hd, 'zoe_skin', (0, 0.01, 0.0), (0.103, 0.148, 0.112), k=0.03)             # the egg
    s.ellipsoid(hd, 'zoe_skin', (0, -0.05, 0.01), (0.106, 0.098, 0.108), k=0.05)           # cheeks and chin
    s.ellipsoid(hd, 'zoe_skin', (0, -0.03, 0.118), (0.018, 0.02, 0.026), rot=Rx(-25), k=0.012)   # the nose: little and pointed
    s.sphere(hd, 'zoe_skin', (0, -0.04, 0.134), 0.012, k=0.01)
    for side in (-1, 1):                                                                     # her ears, her earrings
        s.ellipsoid(hd, 'zoe_skin', (side * 0.106, -0.02, -0.012), (0.018, 0.036, 0.027), k=0.008)
        s.ellipsoid(hd, 'skin_dark', (side * 0.123, -0.018, -0.006), (0.011, 0.021, 0.015), op=SUB, k=0.008)
        er = 'zo_earring_' + ('l' if side < 0 else 'r')
        s.capsule(er, 'silver', (side * 0.112, -0.055, -0.006), (side * 0.113, -0.07, -0.006), 0.003)
        s.ellipsoid(er, 'earring', (side * 0.114, -0.085, -0.006), (0.009, 0.014, 0.006))
    mo, mw, sm = p['mouth_open'], p['mouth_wide'], p['smile']
    my = -0.093
    # her lips: red, full; the corners up or down; open, a dark hole between them
    lips = 'zo_lips'
    w = 0.03 * mw
    s.ellipsoid(hd, 'zoe_lip', (0, my + 0.006, 0.1), (w, 0.009, 0.016), k=0.006)
    s.ellipsoid(hd, 'zoe_lip', (0, my - 0.009 - mo * 0.03, 0.098), (w * 0.85, 0.011, 0.016), k=0.006)
    for side in (-1, 1):
        s.sphere(hd, 'zoe_lip', (side * w * 0.95, my + sm * 0.012 - mo * 0.01, 0.092), 0.006, k=0.006)
        s.sphere(hd, 'zoe_skin', (side * 0.058, -0.06 + 0.01 * max(0.0, sm), 0.072), 0.026 + 0.006 * max(0.0, sm), k=0.03)   # cheeks
    if mo > 0.04:
        s.ellipsoid(hd, 'mouth', (0, my - 0.002 - mo * 0.015, 0.11), (w * 0.8, 0.003 + mo * 0.026, 0.04), op=SUB, k=0.004)
    else:
        s.box(hd, 'mouth', (0, my - 0.0015, 0.1), (w * 0.9, 0.0015, 0.05), rnd=0.001, op=PAINT, k=0.0015)
    # the eyes: as Twinsen's, a little smaller, blue, two lashes at each outer corner; brows, thin and arched
    big = p['eye_big']
    ec = [vec(-0.047, 0.042, 0.078), vec(0.047, 0.042, 0.078)]
    er = vec(0.042 * (0.94 + 0.06 * big), 0.054 * big, 0.042)
    eyes(s, 'zo', ec, er, p['gaze'], p['lids'], p['lids_low'], p['lid_tilt'], p['pupil'], 'zoe_iris', 'zoe_lid', iris_r=0.021, lashes=2)
    brows(s, 'zo', ec, er, 'blonde_dark', p.get('brow_up', 0.0), p.get('brow_in', 0.0), p.get('brow_asym', 0.0), r=0.0045, gap=0.012,
          dz=-0.01, flick=0.4)
    # her hair: a round knot on her crown in a dark band, its tail looping up and back and curling under -- the films' "Q"
    # (it swings after her head's turns: hair_sway, hair_nod)
    with s.push(T(0, 0.135, -0.035) @ Rz(p['hair_sway']) @ Rx(-22 + p['hair_nod'])):
        s.torus('zo_band', 'blonde_dark', (0, 0.0, 0), 0.044, 0.014)
        hr = 'zo_hair'
        s.ellipsoid(hr, 'blonde', (0, 0.035, -0.012), (0.068, 0.047, 0.06), k=0.02)       # the knot
        ctl = [(0, 0.045, 0.0, 0.046), (0, 0.09, 0.012, 0.05), (0, 0.12, -0.04, 0.05), (0, 0.1, -0.11, 0.046), (0, 0.04, -0.14, 0.04),
               (0, -0.01, -0.11, 0.032), (0, 0.0, -0.065, 0.024)]
        pts = curve(ctl, 3)
        for sx, rr in ((0.0, 1.0), (-1.0, 0.8), (1.0, 0.8)):
            q = []
            for n, (x, y, z, r) in enumerate(pts):
                o = math.sin(math.pi * n / (len(pts) - 1)) ** 0.6
                q.append((sx * r * 0.62 * o, y - abs(sx) * 0.01, z, r * (rr + (1 - rr) * (1 - o))))
            tube(s, hr, 'blonde', q, k=0.012)
        for j in range(5):                                                       # a few strands' grooves
            a = j * 0.6 - 1.2
            s.box(hr, 'blonde_dark', (0.014 * a, 0.08, -0.06), (0.0025, 0.2, 0.2), rot=Rz(a * 6), rnd=0, op=PAINT, k=0.002)


def test_zoe(s):
    zoe(s, dict(smile=0.5, head_yaw=10, gaze=(0.2, 0.1)))


def test_zoehead(s):
    zoe(s, dict(smile=0.5, gaze=(0.0, 0.0)))


# ---------------------------------------------------------------- the rabbibunnies: the Weather Wizard and Raph
BUN_POSE = dict(M.DEFAULT_POSE)
BUN_POSE.update(dict(ear_splay_l=14.0, ear_splay_r=14.0, ear_back=12.0, ear_droop_l=0.0, ear_droop_r=0.0, lids=0.22, smile=0.2,
                     beard_sway=0.0, beard_lift=0.0, hat_bend=0.0, robe_sway=0.0, jaw=0.0))


def bunny_head(s, prefix, p, fur='fur', fur_light='fur_light', hat=False):
    """A rabbibunny's head (the game's: a round skull, a long snout with a dark nose at its tip, buck teeth, big eyes where the
    snout meets the skull, long ears), the current frame's origin its skull's middle, facing +z. The ears: splayed out (degrees
    from upright toward the side), laid back, their tips drooping."""
    hd = prefix + '_head'
    s.ellipsoid(hd, fur, (0, 0.02, -0.01), (0.092, 0.098, 0.1), k=0.03)                       # the skull
    s.ellipsoid(hd, fur, (0, 0.05, 0.045), (0.07, 0.05, 0.05), k=0.03)                         # the brow, over the eyes
    s.rcone(hd, fur, (0, -0.012, 0.03), (0, -0.022, 0.185), 0.066, 0.037, k=0.05)             # the snout: long, tapering
    s.ellipsoid(hd, fur, (0, -0.028, 0.208), (0.037, 0.034, 0.032), k=0.02)                    # its end
    sm = p['smile']
    jaw = p['jaw'] + p['mouth_open'] * 0.8
    with s.push(T(0, -0.05, 0.05) @ Rx(jaw * 14) @ T(0, 0.05, -0.05)):
        s.ellipsoid(hd, fur_light, (0, -0.058, 0.12), (0.042, 0.026, 0.085), k=0.03)          # the lower jaw, paler
        s.box(prefix + '_teeth', 'tooth', (0, -0.05, 0.178), (0.004, 0.006, 0.002), rnd=0.002)
    s.ellipsoid(hd, fur_light, (0, -0.052, 0.13), (0.048, 0.026, 0.09), op=PAINT, k=0.02)     # paler under the snout
    # the muzzle: two round pads either side of the nose, pale, lifting and puffing out with a smile
    for side in (-1, 1):
        s.sphere(hd, fur_light, (side * 0.021, -0.036 + 0.005 * sm, 0.21 - 0.004 * sm), 0.021 + 0.003 * max(0.0, sm), k=0.012)
    s.ellipsoid(hd, 'bun_nose', (0, -0.006, 0.236), (0.019, 0.013, 0.012), k=0.006)            # the nose: small, rounded
    # the mouth: a dark line from under the pads back along the snout's sides, its corners up with a smile (a little curl and a
    # dimple at the corner), down without one; open, a hole
    for side in (-1, 1):
        sd = sm + side * p.get('smirk', 0.0)
        pts = []
        for i in range(6):
            f = i / 5.0
            z = 0.2 - f * 0.11
            y = -0.047 - 0.004 * math.sin(math.pi * f) + sd * 0.018 * f ** 2.2
            x = side * (0.03 + f * 0.024)
            pts.append((x, y, z))
        for a, b in zip(pts, pts[1:]):
            s.capsule(hd, 'mouth', a, b, 0.0028, op=PAINT, k=0.002)
        if sd > 0.15:
            cx, cy, cz = pts[-1]
            s.sphere(hd, fur, (cx * 0.98, cy + 0.004, cz + 0.002), 0.008 + 0.006 * sd, k=0.02)      # the cheek bunching
            s.capsule(hd, 'mouth', (cx, cy, cz), (cx + side * 0.003, cy + 0.007 * sd, cz - 0.007), 0.0026, op=PAINT, k=0.002)
    if jaw > 0.05:
        s.ellipsoid(hd, 'mouth', (0, -0.05, 0.155), (0.026, 0.006 + jaw * 0.018, 0.05), op=SUB, k=0.004)
    # buck teeth, under the pads
    for side in (-1, 1):
        s.box(prefix + '_teeth', 'tooth', (side * 0.0075, -0.056, 0.212), (0.0068, 0.011, 0.004), rot=Rx(-8), rnd=0.002)
    # the eyes: big, set to the front where the snout meets the skull; brows over them
    big = p['eye_big']
    ec = [vec(-0.044, 0.048, 0.08), vec(0.044, 0.048, 0.08)]
    er = vec(0.041 * (0.94 + 0.06 * big), 0.05 * big, 0.036)
    eyes(s, prefix, ec, er, p['gaze'], p['lids'], p['lids_low'], p['lid_tilt'], p['pupil'], 'bun_iris', fur, iris_r=0.0225, look_out=0.07)
    brows(s, prefix, ec, er, p.get('brow_mat', 'fur_dark'), p.get('brow_up', 0.0), p.get('brow_in', 0.0), p.get('brow_asym', 0.0),
          r=p.get('brow_r', 0.0065), gap=p.get('brow_gap', 0.008), dz=-0.004, bushy=p.get('brow_bushy', 0.0), flick=p.get('brow_flick', 0.0),
          amp=p.get('brow_amp', 1.0), top=p.get('brow_top'), amp_down=p.get('brow_amp_down'))
    # the ears
    for side, key in ((-1, 'l'), (1, 'r')):
        splay, droop = p['ear_splay_' + key], p['ear_droop_' + key]
        e = prefix + '_ear_' + key
        with s.push(T(side * 0.045, 0.085, -0.035) @ Rz(-side * splay) @ Rx(-p['ear_back'])):
            s.ellipsoid(e, fur, (0, 0.085, 0), (0.036, 0.095, 0.014), k=0.012)
            s.ellipsoid(e, 'ear_in', (0, 0.085, 0.009), (0.024, 0.08, 0.008), op=PAINT, k=0.004)
            with s.push(T(0, 0.15, 0) @ Rx(droop) @ Rz(-side * droop * 0.25)):
                s.ellipsoid(e, fur, (0, 0.06, 0), (0.033, 0.085, 0.012), k=0.02)
                s.ellipsoid(e, 'ear_in', (0, 0.05, 0.008), (0.021, 0.065, 0.007), op=PAINT, k=0.004)


def wizard(s, pose=None, pot=None, head=None):
    """The Weather Wizard (entity 67): a rabbibunny in a long sky-blue robe with bell sleeves and gold bands at the cuffs and
    waist, a tall pointed hat with a gold star (his ears out sideways under it), a long blond beard -- as the game's films have
    him. pot: a function(s) drawing what he holds, called in his right hand's frame. Returns his head's and hands' places."""
    p = dict(BUN_POSE)
    p.update(dict(ear_splay_l=72.0, ear_splay_r=72.0, ear_back=8.0, lids=0.06, smile=0.5, brow_mat='wiz_brow', brow_bushy=0.0,
                  brow_flick=-0.7, brow_r=0.0072, brow_gap=-0.002, brow_amp=0.6, brow_top=0.104,
                  brow_amp_down=0.2))
    if pose:
        p.update(pose)
    out = {}
    hip = 0.56
    with s.push(T(0, hip, 0)):
        q = dict(M.STAND_POSE); q.update({k: v for k, v in p.items() if k in M.STAND_POSE})
        for side, key in ((-1, 'foot_l'), (1, 'foot_r')):        # pointed shoes under the hem
            fx, fz = q[key]
            t = math.radians(q[key + '_turn'])
            fwd = vec(math.sin(t), 0, math.cos(t))
            heel = vec(fx, -hip + 0.032 + q[key + '_lift'], fz - 0.03)
            g = 'wz_shoe'
            s.rcone(g, 'wiz_shoe', heel, heel + fwd * 0.12 + vec(0, 0.0, 0), 0.034, 0.016, k=0.02)
            s.rcone(g, 'wiz_shoe', heel + fwd * 0.12, heel + fwd * 0.15 + vec(0, 0.03, 0), 0.016, 0.008, k=0.01)
        rs = p['robe_sway']
        body_m = Rx(p['lean']) @ Ry(p['twist'])
        rb = 'wz_robe'
        hem = vec(0.03 * rs, -hip + 0.06, 0.015 * rs)
        s.ccone(rb, 'robe', hem, vec(0, 0.1, 0), 0.25, 0.15, rnd=0.03, k=0.03)
        s.torus(rb, 'robe_dark', hem + vec(0, 0.02, 0), 0.235, 0.02, k=0.01)
        with s.push(T(0, 0.02, 0) @ body_m):
            bd = 'wz_body'
            sy = 0.33 + p['hunch'] * 0.03
            s.rcone(bd, 'robe', (0, -0.04, 0), (0, sy - 0.02, 0), 0.155, 0.11, k=0.05)
            s.capsule(bd, 'robe', (-0.1, sy - 0.01, 0), (0.1, sy - 0.01, 0), 0.06, k=0.06)
            for i, y in enumerate((-0.01, 0.025, 0.06)):                 # the gold bands at his waist
                s.torus(bd, 'band_gold', (0, y, 0.0), 0.152 - 0.004 * i, 0.011, k=0.004)
            s.capsule(bd, 'fur', (0, sy + 0.0, 0.0), (0, sy + 0.12, 0.01), 0.04, k=0.02)   # his neck
            ar = 'wz_arms'
            Mb = T(0, 0.02, 0) @ body_m
            for side, key in ((-1, 'hand_l'), (1, 'hand_r')):
                sh = vec(side * 0.16, sy - 0.01, 0.0)
                tgt, fw, pn = _hand_args(p, key, side)
                tgt = _to_local(s, Mb, tgt); fw = _to_local(s, Mb, fw, 0.0); pn = _to_local(s, Mb, pn, 0.0)
                palm, el, wr = arm(s, ar, 'wz_hand_l' if side < 0 else 'wz_hand_r', side, sh, tgt, fw, pn, 0.18, 0.18, 0.05, 0.058, 0.07,
                                   'robe', 'fur_dark', p[key + '_curl'], p[key + '_spread'], hand_size=0.95)
                # the bell of the sleeve, open at the wrist, and its gold bands
                d = unit(wr - el)
                s.rcone(ar, 'robe', wr - d * 0.07, wr + d * 0.005, 0.066, 0.078, k=0.02)
                s.ccone(ar, 'robe_in', wr - d * 0.02, wr + d * 0.03, 0.05, 0.06, op=SUB, k=0.01)
                for j in range(2):
                    c = wr - d * (0.05 + 0.025 * j)
                    s._prim(TORUS, ar, s.mat_ids['band_gold'], [0.068, 0.009], align_y(c, c + d) @ np.eye(4), 0.004)
                out[key] = palm
                if side > 0 and pot is not None:
                    with s.push(T(*palm) @ np.eye(4)):
                        pass
            with s.push(T(0, sy + 0.04, 0.0) @ Ry(p['head_yaw']) @ Rx(p['head_pitch']) @ Rz(p['head_roll']) @ T(0, 0.16, 0.02)):
                out['head'] = s.world((0, 0, 0))
                if head:
                    head(s, p)
                else:
                    bunny_head(s, 'wz', p, fur='fur', fur_light='fur_light')
                # his hat: tall, pointed, sitting on his crown above his brows, its tip bent (and swinging) in the wind; a gold star
                ht = 'wz_hat'
                hb = p['hat_bend']
                hs_ = p.get('hat_swing', 0.0)
                base = vec(0, 0.112, -0.022)
                mid = vec(0.01 * hs_, 0.28, -0.05)
                tip = mid + vec(math.sin(math.radians(hb + hs_)) * 0.17, math.cos(math.radians(hb + hs_)) * 0.17, -0.03)
                with s.push(T(*base) @ Rx(-15) @ T(*(-base))):           # (pushed back off his brow)
                    s.ccone(ht, 'hat', base, mid, 0.096, 0.043, rnd=0.008, k=0.01)
                    s.rcone(ht, 'hat', mid, tip, 0.044, 0.006, k=0.02)
                    s.torus(ht, 'band_gold', base + vec(0, 0.012, 0), 0.092, 0.011, k=0.004)
                    with s.push(T(0, 0.19, 0.05) @ Rx(-10)):
                        for k5 in range(5):
                            a = math.radians(90 + 72 * k5)
                            s.rcone('wz_star', 'star_gold', (0, 0, 0), (math.cos(a) * 0.03, math.sin(a) * 0.03, 0), 0.011, 0.003, k=0.004)
                # his beard: full and blond, from cheek to cheek under his snout, down to a point on his chest, in locks, blown by
                # the wind (its point swinging after his head's turns)
                bs, bl = p['beard_sway'], p['beard_lift']
                bw = p.get('beard_swing', 0.0)
                bd_ = 'wz_beard'
                def lock(x0, z0, r0, length, curl, k_=0.014):
                    ctl = []
                    for j in range(6):
                        f = j / 5.0
                        x = x0 * (1 - 0.8 * f) + (0.02 * bs + 0.05 * bw) * f ** 1.5 + curl * 0.012 * math.sin(f * 5)
                        y = -0.06 - length * f
                        z = z0 + (0.02 + 0.14 * bl) * f ** 1.3 - 0.02 * f
                        r = r0 * (1 - 0.82 * f ** 1.4)
                        ctl.append((x, y, z, r))
                    tube(s, bd_, 'beard', [tuple(q) for q in curve(ctl, 3)], k=k_)
                lock(0.0, 0.12, 0.043, 0.38, 0.0)
                for side in (-1, 1):
                    lock(side * 0.042, 0.09, 0.032, 0.27, side * 0.6)
                    lock(side * 0.064, 0.05, 0.024, 0.16, side * 0.8)
                s.ellipsoid(bd_, 'beard', (0, -0.06, 0.1), (0.066, 0.028, 0.068), k=0.025)        # under the jaw, cheek to cheek
                for j in range(7):                                                                  # the locks' partings
                    s.box(bd_, 'beard_dark', (0.016 * (j - 3), -0.24, 0.1), (0.0022, 0.2, 0.2), rot=Rz((j - 3) * 5), rnd=0, op=PAINT, k=0.002)
    return out


# Raph's shirt's navy hoops: from, to up his body from his hips (the game's texture rows over body 32's shirt, hem to collar:
# navy at the hem, white at the collar, a hoop some 37 high), and along a sleeve back from its cuff (navy at the cuff)
RAPH_HOOPS = [(-0.03, 0.012), (0.049, 0.086), (0.123, 0.16), (0.197, 0.234), (0.271, 0.308)]
RAPH_SLEEVE_HOOPS = [(-0.01, 0.03), (0.067, 0.104)]
RAPH_HOOP_K = 0.0012


def raph(s, pose=None, head=None):
    """Raph the lighthouse keeper (entity 19, the game's body 32, and dressed as it is): a rabbibunny in a sailor's T-shirt, white
    with navy hoops, its sleeves to the elbows, that hangs over long blue-green shorts to below his knees; long shiny shoes of
    the shorts' colour; no hat, no belt; his ears up (or drooping, wet), dark as his hands. Returns his head's and hands' places.
    His shoulders are rounded here (film2.round_shoulders' way), before the hoops are painted: not to be done again."""
    p = dict(BUN_POSE)
    p.update(dict(ear_splay_l=10.0, ear_splay_r=10.0, ear_back=14.0, lids=0.1))
    if pose:
        p.update(pose)
    out = {}
    hip = 0.6
    with s.push(T(0, hip, 0)):
        # thin furry legs out of the shorts, long shoes
        joints = []
        legs = M.standing_legs(s, p, 'rp_legs', 'rp_shoe_l', 'rp_shoe_r', 'raph_fur', 'raph_shoe', 'raph_shoe', thigh=0.03, shin=0.026,
                               hip_w=0.07, l1=0.28, l2=0.275, foot_len=0.16, joints=joints)
        body_m = Rx(p['lean']) @ Ry(p['twist'])
        with s.push(T(0, 0.0, 0) @ body_m):
            sh_ = 'rp_shorts'
            s.rcone(sh_, 'shorts', (0, -0.06, 0), (0, 0.02, 0), 0.1, 0.098, k=0.03)
            inv = np.linalg.inv(body_m)
            hems = []
            for side, (_, knee, ankle) in zip((-1, 1), joints):                 # each leg of them down the thigh, over the knee and a little on
                hipp = vec(side * 0.057, -0.04, 0.0)
                kn = (inv @ np.append(knee, 1.0))[:3]
                an = (inv @ np.append(ankle, 1.0))[:3]
                hem = kn + (an - kn) * 0.22
                s.rcone(sh_, 'shorts', hipp, kn, 0.059, 0.056, k=0.03)
                s.rcone(sh_, 'shorts', kn, hem + unit(an - kn) * 0.03, 0.056, 0.054, k=0.03)
                hems.append((hem, unit(an - kn)))
            for hem, d in hems:                                                  # (each leg's end cut off flat: a hem, the shorts dark inside it)
                s.cyl(sh_, 'shorts_dark', hem, hem + d * 0.12, 0.075, rnd=0.002, op=SUB)
            bd = 'rp_body'
            sy = 0.3 + p['hunch'] * 0.03
            s.rcone(bd, 'tshirt', (0, -0.005, 0), (0, sy - 0.02, 0), 0.109, 0.12, k=0.05)       # (down over the shorts' top to his hips; no wider there, or an arm at his side sinks into it)
            s.torus(bd, 'tshirt', (0, 0.0, 0), 0.105, 0.012, k=0.02)         # its hem, over the shorts (a clean edge where the two meet)
            s.capsule(bd, 'tshirt', (-0.1, sy - 0.01, 0), (0.1, sy - 0.01, 0), 0.058, k=0.06)
            ar, bare = 'rp_arms', 'rp_bare'       # (the sleeves, and the arms that come out of them: a group each, so the cuff is an edge)
            for side, key in ((-1, 'hand_l'), (1, 'hand_r')):
                shp = vec(side * 0.155, sy - 0.01, 0.0)
                tgt, fw, pn = _hand_args(p, key, side)
                tgt = _to_local(s, body_m, tgt); fw = _to_local(s, body_m, fw, 0.0); pn = _to_local(s, body_m, pn, 0.0)
                # (the elbow's way: out, down and back, or the pose's hand_l_pole / hand_r_pole, in his body's frame)
                elbow, wrist = M.ik(shp, tgt - unit(fw) * 0.055, 0.19, 0.19, p.get(key + '_pole', (side * 0.9, -0.8, -0.35)))
                ua = unit(elbow - shp)
                cuff_ = shp + (elbow - shp) * 0.8
                s.rcone(ar, 'tshirt', shp, cuff_ + ua * 0.03, 0.055, 0.045, k=0.03)                 # the sleeve: wide, nearly to the elbow,
                for d0, d1 in RAPH_SLEEVE_HOOPS:                                                     # its hoops, round the arm,
                    s.cyl(ar, 'tshirt_navy', cuff_ - ua * d1, cuff_ - ua * d0, 0.09, rnd=0, op=PAINT, k=RAPH_HOOP_K)
                s.cyl(ar, 'tshirt_dark', cuff_, cuff_ + ua * 0.12, 0.07, rnd=0.002, op=SUB)          # its end cut off flat
                # (the shoulder: the sleeve's top in the body's group too, a little thinner, where it blends into the chest)
                s.rcone(bd, 'tshirt', shp, shp + ua * 0.076, 0.049, 0.045, k=0.05)
                s.rcone(bare, 'raph_fur', shp + (elbow - shp) * 0.3, elbow, 0.028, 0.025, k=0.02)
                s.rcone(bare, 'raph_fur', elbow, wrist, 0.025, 0.022, k=0.02)
                palm = wrist + unit(fw) * 0.055
                hg = 'rp_hand_l' if side < 0 else 'rp_hand_r'
                s.capsule(hg, 'raph_fur_dark', wrist, palm - unit(fw) * 0.02, 0.02, k=0.012)
                M.hand(s, hg, side, palm, fw, pn, p[key + '_curl'], p[key + '_spread'], mat='raph_fur_dark', size=0.9)
                out[key] = s.world(palm)
                out[key + '_frame'] = s.M @ T(*palm)
            for y0, y1 in RAPH_HOOPS:                    # the shirt's hoops: level slabs of navy painted on its skin, the hem's first
                s.box(bd, 'tshirt_navy', (0, (y0 + y1) / 2, 0), (0.5, (y1 - y0) / 2, 0.5), rnd=0, op=PAINT, k=RAPH_HOOP_K)
            s.torus(bd, 'tshirt_dark', (0, sy + 0.035, 0.0), 0.045, 0.01, k=0.01)                  # the neck's band
            s.capsule(bd, 'raph_fur', (0, sy + 0.0, 0.0), (0, sy + 0.12, 0.012), 0.036, k=0.02)
            with s.push(T(0, sy + 0.04, 0.0) @ Ry(p['head_yaw']) @ Rx(p['head_pitch']) @ Rz(p['head_roll']) @ T(0, 0.16, 0.02)):
                out['head'] = s.world((0, 0, 0))
                if head:
                    head(s, p)
                else:
                    bunny_head(s, 'rp', p, fur='raph_fur', fur_light='raph_fur_light')
    return out


def test_wizard(s):
    wizard(s, dict(smile=0.4, gaze=(0.1, 0.1)))


def test_wizhead(s):
    wizard(s, dict(smile=0.4))


def test_raph(s):
    raph(s, dict(smile=0.4))


def test_raphhead(s):
    raph(s, dict(smile=0.4))


# ---------------------------------------------------------------- the umbrella
def umbrella_mesh(path, R=0.5, H=0.2, panels=8):
    """The umbrella's canopy as triangles: `panels` panels between ribs, each sagging a little between them, its edge scalloped;
    its own frame: the shaft up y, the crown at (0, H, 0), the rim at y 0. Two-sided (the renderer shades either face)."""
    tris = []
    rings, seg = 10, 8
    def P(a, t):
        # a: the angle round, t: 0 at the crown .. 1 at the rim; between ribs the cloth sags in, the edge lifts
        k = (a / (2 * math.pi / panels)) % 1.0
        sag = math.sin(math.pi * k)
        r = R * t * (1 - 0.05 * sag * t)
        y = H * (1 - t ** 1.6) - 0.018 * sag * t + 0.03 * sag * t ** 6
        return (r * math.cos(a), y, r * math.sin(a))
    for j in range(rings):
        t0, t1 = j / rings, (j + 1) / rings
        for i in range(panels * seg):
            a0, a1 = 2 * math.pi * i / (panels * seg), 2 * math.pi * (i + 1) / (panels * seg)
            m = 1 if j == rings - 1 else 0
            tris.append((m, (P(a0, t0), P(a1, t0), P(a1, t1))))
            tris.append((m, (P(a0, t0), P(a1, t1), P(a0, t1))))
    write_tri(path, [(40, 48, 74), (214, 190, 92)], tris)
    return [P(2 * math.pi * i / panels, 1.0) for i in range(panels)]


def umbrella(s, tri, m, R=0.5, H=0.2, panels=8, open_=1.0):
    """The umbrella at matrix m (its frame: the shaft up y from the handle's hook at the origin, the canopy's rim at 0.95 up)."""
    with s.push(m):
        s.mesh(tri, s.M @ T(0, 0.95, 0), smooth_deg=50, spec=0.5, shin=40)
        g = 'brolly'
        s.capsule(g, 'brolly_rib', (0, 0.0, 0), (0, 0.95 + H + 0.05, 0), 0.009)
        s.sphere(g, 'brolly_trim', (0, 0.95 + H + 0.055, 0), 0.016)
        for i in range(panels):            # the ribs under the cloth, and the stretchers
            a = 2 * math.pi * i / panels
            rim = vec(R * 0.98 * math.cos(a), 0.95 - 0.004, R * 0.98 * math.sin(a))
            mid = vec(R * 0.5 * math.cos(a), 0.95 + H * (1 - 0.5 ** 1.6) - 0.012, R * 0.5 * math.sin(a))
            s.capsule(g, 'brolly_rib', vec(0, 0.95 + H - 0.01, 0), mid, 0.004)
            s.capsule(g, 'brolly_rib', mid, rim, 0.004)
            s.capsule(g, 'brolly_rib', vec(0, 0.72, 0), mid, 0.003)
            s.sphere(g, 'brolly_trim', rim + vec(0, -0.004, 0), 0.008)
        # the handle: a hook of turned wood
        h = 'brolly_handle'
        pts = [(0, 0.12, 0, 0.016), (0, 0.0, 0, 0.017), (0, -0.04, 0.02, 0.017), (0, -0.045, 0.06, 0.016), (0, -0.015, 0.085, 0.015), (0, 0.02, 0.08, 0.014)]
        tube(s, h, 'brolly_handle', [tuple(q) for q in curve(pts, 3)], k=0.006)


# ---------------------------------------------------------------- the storm-in-a-pot
def pot(s, m, t=0.0, cork=1.0, storm=1.0, glow=0.0, peek=0.0, tilt_storm=0.0):
    """The Wizard's storm-in-a-pot at matrix m (its frame: its foot at the origin, its mouth up y): a round clay pot, a blue glaze
    band, string round its neck; corked (cork 1) or the cork drawn (0: gone); inside, a little thundercloud that bubbles and
    sparks (storm: how much of it there is; peek: how far it heaves up out of the mouth; glow: its lightning's flicker)."""
    with s.push(m):
        g = 'pot'
        s.ellipsoid(g, 'pot', (0, 0.055, 0), (0.062, 0.056, 0.062), k=0.01)
        s.cyl(g, 'pot', (0, 0.085, 0), (0, 0.13, 0), 0.034, rnd=0.006, k=0.015)
        s.torus(g, 'pot', (0, 0.128, 0), 0.034, 0.008, k=0.006)
        s.cyl(g, 'pot_dark', (0, 0.07, 0), (0, 0.2, 0), 0.026, rnd=0.004, op=SUB, k=0.004)
        s.ellipsoid(g, 'pot_dark', (0, 0.055, 0), (0.052, 0.046, 0.052), op=SUB, k=0.004)
        s.box(g, 'pot_glaze', (0, 0.06, 0), (0.2, 0.012, 0.2), rnd=0, op=PAINT, k=0.003)
        s.box(g, 'pot_glaze', (0, 0.032, 0), (0.2, 0.005, 0.2), rnd=0, op=PAINT, k=0.002)
        s.cyl(g, 'pot', (0, 0.0, 0), (0, 0.012, 0), 0.04, rnd=0.004, k=0.01)
        s.torus('pot_string', 'string', (0, 0.106, 0), 0.036, 0.0035)
        s.capsule('pot_string', 'string', (0.034, 0.104, 0.008), (0.05, 0.07, 0.02), 0.003)
        s.capsule('pot_string', 'string', (0.034, 0.104, -0.006), (0.046, 0.075, -0.024), 0.003)
        if cork > 0.01:
            cy = 0.125 + (1 - cork) * 0.05
            s.ccone('cork', 'cork', (0, cy - 0.02, 0), (0, cy + 0.03, 0), 0.024, 0.032, rnd=0.004)
        if storm > 0.01:
            # the little cloud: puffs bubbling in the pot's mouth (and heaving out of it as it is uncorked)
            st = 'pot_storm'
            base = 0.11 + peek * 0.05
            for i in range(7):
                a = i * 2.39996 + t * 1.7
                r = 0.012 + 0.008 * ((i * 37) % 5) / 4.0
                c = vec(math.cos(a) * 0.016 * (1 + peek), base + 0.012 * math.sin(t * 5 + i) + (i % 3) * 0.008 * (1 + peek),
                        math.sin(a) * 0.016 * (1 + peek))
                c[0] += tilt_storm * (c[1] - 0.1) * 0.5
                s.sphere(st, 'storm' if i % 3 else 'storm_top', c, (r + 0.004 * peek) * storm, k=0.012)
            # sparks: tiny, flickering
            for i in range(5):
                ph = t * 9 + i * 1.3
                if math.sin(ph * 1.7) > 0.2 or glow > 0.5:
                    a = i * 1.9 + t * 3
                    c = vec(math.cos(a) * 0.028 * (1 + peek), base + 0.01 + 0.02 * math.sin(ph) * (1 + peek), math.sin(a) * 0.028 * (1 + peek))
                    s.sphere('pot_spark', 'spark', c, 0.0035 * storm)


def storm_stream(s, a, b, t, amount=1.0, start=0.0, width=0.06, sparks=24, seed=0, mid=None):
    """The storm poured upward: a ribbon of little cloud puffs from a (the pot's mouth) to b (into the sky; through mid, a
    curve's control point, if given), drifting and swelling as it rises, lit from inside, with sparks spiralling round it.
    amount: how far up it has reached (0..1); start: how much of its tail has gone up into the clouds."""
    a = np.asarray(a, float); b = np.asarray(b, float)
    m = (a + b) / 2 if mid is None else np.asarray(mid, float)
    def at(f):
        return (1 - f) ** 2 * a + 2 * (1 - f) * f * m + f * f * b
    def tangent(f):
        return unit(2 * (1 - f) * (m - a) + 2 * f * (b - m))
    rng = np.random.default_rng(seed + 11)
    n = 64
    jit = rng.normal(0, 1, (2, n, 3)); rad = 0.6 + 0.7 * rng.random((2, n)); fl = rng.random((2, n))
    for strand in range(2):                  # two strands, twisting round each other as they rise
        for i in range(n):
            f = (i / (n - 1)) ** 1.5
            if f > amount:
                break
            if f < start:
                continue
            dn = tangent(f)
            side = unit(np.cross(dn, (0, 0, 1))); side2 = np.cross(dn, side)
            R = width * (0.5 + 9.0 * f)
            ang = f * 34 - t * 5.0 + strand * math.pi + seed
            r = width * (0.7 + 7.0 * f) * rad[strand, i] * (0.85 + 0.15 * math.sin(i * 2.1 + t * 4))
            r *= min(1.0, (amount - f) * 5 + 0.35)          # (thinning out at its head)
            c = at(f) + (side * math.cos(ang) + side2 * math.sin(ang)) * R + (side * jit[strand, i, 0] + side2 * jit[strand, i, 1]) * r * 0.3
            g = 'stream%d_%d' % (strand, i // 12)
            s.sphere(g, 'storm' if (i % 3 == 1) else 'storm_top', c, r, k=r * 0.35)
            if fl[strand, i] < 0.45 and math.sin(t * 23 + i * 1.7 + strand) > -0.2:    # its lightning, flickering in it
                u = unit(side * jit[strand, (i + 1) % n, 0] + side2 * jit[strand, (i + 2) % n, 1] + vec(0, 0.3, 0))
                s.sphere('stream_glow', 'storm_glow', c + u * r * 0.7, r * 0.34)
    for i in range(sparks):
        f = (((i / sparks) + t * 0.3) % 1.0) ** 1.5
        if f > amount or f < start:
            continue
        dn = tangent(f)
        side = unit(np.cross(dn, (0, 0, 1))); side2 = np.cross(dn, side)
        ang = f * 18 + i * 2.2 + t * 5
        rr = width * (1.2 + 7.5 * f)
        c = at(f) + (side * math.cos(ang) + side2 * math.sin(ang)) * rr
        s.sphere('stream_spark', 'spark' if i % 2 else 'spark_warm', c, 0.006 + 0.03 * f)


# ---------------------------------------------------------------- Raph's storm lantern, the wall lamp
def lantern(s, m, lit=1.0, name='lantern'):
    """A storm lantern at matrix m (its frame: the ring it hangs by at the origin, the lantern below it). Returns the flame's
    place (world)."""
    with s.push(m):
        g = name
        s.torus(g, 'lantern_iron', (0, 0.0, 0), 0.03, 0.004, rot=Rx(90))
        s.capsule(g, 'lantern_iron', (0, -0.03, 0), (0, -0.05, 0), 0.006)
        s.ccone(g, 'lantern_iron', (0, -0.085, 0), (0, -0.05, 0), 0.05, 0.022, rnd=0.004)       # the cap
        s.cyl(g, 'lantern_iron', (0, -0.235, 0), (0, -0.205, 0), 0.052, rnd=0.006)               # the fount
        for i in range(4):                                                                        # the guard wires
            a = math.radians(45 + 90 * i)
            s.capsule(g, 'lantern_iron', (math.cos(a) * 0.044, -0.085, math.sin(a) * 0.044), (math.cos(a) * 0.05, -0.205, math.sin(a) * 0.05), 0.0035)
        s.torus(g, 'lantern_iron', (0, -0.145, 0), 0.049, 0.003)
        s.ellipsoid(g + '_glass', 'lantern_glass' if lit > 0.5 else 'glass', (0, -0.145, 0), (0.036, 0.058, 0.036))
        s.sphere(g + '_glass', 'lantern_glow', (0, -0.15, 0), 0.012 * lit + 0.001)
        return s.world((0, -0.15, 0))


def test_pot(s):
    pot(s, T(0, 0, 0), t=1.0, cork=0.0, peek=0.6, glow=1.0)


def test_umbrella(s):
    umbrella_mesh('E:/dump/TEMP/lighthousefilm/work/brolly.tri')
    umbrella(s, 'E:/dump/TEMP/lighthousefilm/work/brolly.tri', T(0, 0.3, 0) @ Rz(10))


def test_lantern(s):
    lantern(s, T(0, 0.3, 0))
