"""Film 3's faces (the Polar dream's two endings): heads made for close-ups, built from rounded solids as the other films' are.

FunFrock unmasked, after the game's own body (entity 217, BODY.HQR 313): a tall pale block of a head, flat on top, a heavy brow
ridge with dark brows slanting down to his nose, small hard eyes (behind the round gold glasses the mod's dream gives him), a
jaw that juts out wider than his skull, a brown tuft tied up on his crown; a grey robe over huge shoulders, a ragged dark
collar, a brown sash. The game's films never show him unmasked, so how the face is drawn follows their Twinsen and their one
human (Baldino's pilot): smooth skin, eyes that stand out of the face, thick lids, lips as a rim of skin round the mouth,
teeth a white row.

Twinsen for close-ups (the films' own, MOON / END / FRAGMENT / BABY): an egg of a head with a strong chin, the eyes wide
apart and standing half out of it, thick lids that do the brows' work, a ball of a nose, lips a rim of skin, the pony tail in
its ring.

THE WAY IN (stable: what is inside these may change, their arguments won't). Call `materials(s)` once for a scene, after
models.materials(s) and models2.materials(s).

  twinsen_head(s, p)      Twinsen's head at the current frame, as models2.twinsen_head (the frame models.twinsen gives a head:
                          `models.twinsen(s, pose, sitting=..., head=models3.twinsen_head)`, or `models3.twinsen(s, pose)` standing).
                          p: models.DEFAULT_POSE's settings -- gaze=(x, y) -1..1, lids (0 open .. 1 shut), lids_low, lid_tilt (+ worried,
                          - cross), pupil, eye_big, mouth_open 0..1, mouth_wide, smile -1..1, tail_lift / tail_sway / tail_nod /
                          tail_turn -- and: cheeks 0..1 (pushed up by a smile), fear 0..1 (eyes wide, pupils small, the corners of the
                          mouth down, over the other settings), cap (True: his pyjamas' night cap in place of the pony tail).
                          Left out, a setting is calm: TW_POSE. The head's turns (head_yaw, head_pitch, head_roll) are models.twinsen's.
  funfrock_head(s, p)     FunFrock's head at the current frame (its middle the origin, facing +z).
  funfrock(s, pose)       FunFrock from the chest up (the origin his chest's middle, facing +z; returns his head's place in the world).
                          pose / p: FF_POSE -- head_yaw, head_pitch, head_roll, gaze, lids, lids_low, lid_tilt, pupil, eye_big,
                          brow_up -1..1, brow_in (-1 his scowl .. +1 alarm), brow_asym, smile -1..1, mouth_open (the gap, 0 .. 0.12),
                          mouth_wide, sneer, jaw 0..1, cheeks 0..1, tuft_sway, tuft_nod, shoulders 0..1, glasses.
  twinsen_bust(s, pose, dress, arms)   Twinsen from the chest up for a close-up (dress: 'jumper' the dream's, 'pyjamas', 'suit').
  FF_EXPR, TW_EXPR        ready faces by name (FunFrock: calm, grin, laugh, uneasy, worried, alarm; Twinsen: calm, asleep_smiling,
                          falling, wonder), to pass as they are or to blend with `blend(a, b, t)`.

Both mouths are one piece of work (`mouth`): a slot cut along a curve (its corners up or down, its middle opened), lips along
its edges, a row of teeth behind each lip, a tongue. Units and frames as models.py: the head's middle at the origin, facing +z."""
import math
import numpy as np
from scenelib import *
import models as M
import models2 as M2


def materials(s):
    m = s.mat
    # FunFrock
    m('ff_skin', srgb(226, 204, 176), 0.25, 30, flags=SKIN)
    m('ff_skin_dark', srgb(176, 150, 128), 0.2, 20, flags=SKIN)
    m('ff_cheek', srgb(222, 150, 128), 0.25, 30, flags=SKIN)
    m('ff_lid', srgb(204, 178, 152), 0.25, 30, flags=SKIN)
    m('ff_lip', srgb(190, 140, 122), 0.3, 30, flags=SKIN)
    m('ff_brow', srgb(52, 30, 18), 0.15, 14)
    m('ff_hair', srgb(110, 62, 30), 0.8, 40)
    m('ff_band', srgb(60, 40, 30), 0.4, 30)
    m('ff_iris', srgb(70, 96, 60), 0.9, 140)
    m('ff_robe', srgb(168, 164, 186), 0.15, 14)
    m('ff_robe_dark', srgb(96, 92, 116), 0.12, 12)
    m('ff_collar', srgb(40, 46, 66), 0.12, 12)
    m('ff_sash', srgb(140, 86, 50), 0.2, 18)
    m('ff_gold', srgb(238, 186, 60), 1.0, 90, refl=0.3)
    # mouths
    m('m_in', srgb(40, 8, 12), 0, 1, flags=GLOW)             # (the mouth's inside: dark whatever the light)
    m('m_tooth', srgb(248, 244, 228), 0.5, 60)
    m('m_tongue', srgb(176, 62, 66), 0, 1, flags=GLOW)       # (and the tongue: deep in its shadow it would go grey)
    # Twinsen, close
    m('tw3_skin', srgb(214, 138, 82), 0.3, 34, flags=SKIN)       # (the films' tan, warmer than models.py's)
    m('tw3_lid', srgb(202, 126, 74), 0.3, 34, flags=SKIN)
    m('tw3_ear', srgb(150, 86, 52), 0.15, 20, flags=SKIN)
    m('tw3_lip', srgb(196, 108, 70), 0.3, 30, flags=SKIN)
    m('tw3_iris', srgb(28, 40, 150), 0.9, 140)
    m('tw3_lidline', srgb(110, 62, 42), 0.1, 10)
    m('jumper', srgb(40, 42, 52), 0.08, 10)
    m('jumper_fleck', srgb(190, 190, 200), 0.08, 10)
    m('pj', srgb(150, 190, 232), 0.1, 12)
    m('pj_stripe', srgb(60, 96, 170), 0.1, 12)
    m('pj_white', srgb(244, 244, 240), 0.15, 14)
    # the bed
    m('pillow', srgb(238, 232, 214), 0.08, 10)
    m('duvet', srgb(30, 120, 124), 0.12, 14)
    m('bedwood', srgb(128, 82, 44), 0.25, 24)
    m('candle', srgb(240, 232, 200), 0.2, 20)
    m('flame', (9.0, 5.5, 1.8), 0, 1, flags=GLOW)


def front_z(ells, x, y):
    """The front (+z) of a face made of ellipsoids [(centre, radii)] at (x, y): where a mouth's parts are put."""
    best = None
    for c, r in ells:
        q = 1 - ((x - c[0]) / r[0]) ** 2 - ((y - c[1]) / r[1]) ** 2
        z = c[2] + r[2] * math.sqrt(max(q, 0.0)) - (0.0 if q > 0 else math.sqrt(-q) * r[2])
        best = z if best is None or z > best else best
    return best


def mouth_curve(my, w, smile, open_, up=0.35, skew=0.0, n=14, flat=0.55):
    """The mouth's edges: [(x, top y, bottom y, how open here 0..1)] from one corner to the other. smile: corners up (+) or down
    (-); open_: the gap at its middle; up: how much of the gap is the upper lip's; skew: one corner higher (a sneer)."""
    out = []
    for i in range(n + 1):
        u = -1 + 2.0 * i / n
        g = max(0.0, 1 - u * u) ** flat
        ymid = my + smile * 0.034 * (u * u - 0.3) * (w / 0.08) + skew * 0.012 * u
        out.append((u * w, ymid + open_ * up * g + 0.0012, ymid - open_ * (1 - up) * g - 0.0012, g))
    return out


def mouth(s, grp, fz, curve_pts, lip_mat, lip_r=0.007, lip_k=0.014, tooth=0.02, teeth=(True, True), tongue=True, depth=0.045,
          lower_lip=1.0, upper_lip=1.0, tooth_w=1.0, inset=0.012):
    """A mouth on the face `grp` (call after the face's skin, before anything that must not be cut): lips along the slot's
    edges, the slot, and behind it, in groups of their own, the teeth and the tongue. fz(x, y): the face's front there."""
    pts = curve_pts
    # the lips: a rim of skin along each edge, thinning to the corners
    for (x0, t0, b0, g0), (x1, t1, b1, g1) in zip(pts, pts[1:]):
        for edge, sgn, amt in ((1, 1, upper_lip), (2, -1, lower_lip)):
            ra, rb = lip_r * amt * (0.45 + 0.55 * g0), lip_r * amt * (0.45 + 0.55 * g1)
            if amt <= 0.01:
                continue
            ya, yb = (t0, t1) if edge == 1 else (b0, b1)
            s.rcone(grp, lip_mat, (x0, ya + sgn * ra * 0.7, fz(x0, ya) - ra * 0.25), (x1, yb + sgn * rb * 0.7, fz(x1, yb) - rb * 0.25), ra, rb, k=lip_k)
    # the slot: a run of flat lens shapes close together along the curve, cut out as one smooth hole
    fine = []
    for (x0, t0, b0, g0), (x1, t1, b1, g1) in zip(pts, pts[1:]):
        for f in (0.0, 1 / 3.0, 2 / 3.0):
            fine.append((lerp(x0, x1, f), lerp(t0, t1, f), lerp(b0, b1, f)))
    fine.append(pts[-1][:3])
    step = abs(pts[1][0] - pts[0][0])
    for x, t, b in fine:
        s.ellipsoid(grp, 'm_in', (x, (t + b) / 2, fz(x, (t + b) / 2)), (step * 0.9, max((t - b) / 2, 0.0012), depth if t - b > 0.004 else 0.012), op=SUB, k=0.003)
    # the teeth: one to a step of the curve, a hair's gap between them, set back behind the lips
    w = abs(pts[-1][0])
    for (x0, t0, b0, g0), (x1, t1, b1, g1) in zip(pts, pts[1:]):
        xm, tm, bm, g = (x0 + x1) / 2, (t0 + t1) / 2, (b0 + b1) / 2, (g0 + g1) / 2
        if abs(xm) > w * 0.9 * tooth_w:
            continue
        gap = tm - bm
        hw = (x1 - x0) / 2 - 0.0007
        th = tooth * (0.7 + 0.3 * g)
        if gap < 0.007:             # (lips together: no teeth to see)
            continue
        if teeth[0]:
            s.box(grp + '_teeth', 'm_tooth', (xm, tm + 0.006 - th / 2, fz(xm, tm) - inset), (hw, th / 2 + 0.003, 0.005), rnd=0.0028)
        tl = min(tooth * 0.6, gap - th + 0.004)
        if teeth[1] and tl > 0.004:
            s.box(grp + '_teeth', 'm_tooth', (xm, bm - 0.007 + tl / 2, fz(xm, bm) - inset - 0.005), (hw, tl / 2 + 0.003, 0.005), rnd=0.0028)
    mid = pts[len(pts) // 2]
    if tongue and mid[1] - mid[2] > 0.055:
        s.ellipsoid(grp + '_tongue', 'm_tongue', (0, mid[2] + 0.006, fz(0, mid[2]) - 0.045), (w * 0.6, 0.016, 0.034))


def eyes3(s, prefix, centres, rad, gaze, lids, lids_low, lid_tilt, iris_mat, lid_mat, iris_r=0.022, pupil=0.5, look_out=0.03,
          thick=0.005, shut_line=None, turn=0.0, glint=True):
    """Eyes that stand out of a face: white balls, the iris and pupil painted where the gaze points, thick lids -- caps of skin
    cut by a slanted plane (lids, lids_low: one number or one for each eye; lid_tilt + worried, - cross); shut (lids >= 0.97)
    the cap is whole, with the lashes' line across it (shut_line: its material). turn: the eyes turned out, degrees."""
    gx, gy = gaze
    two = lambda v: v if isinstance(v, (tuple, list)) else (v, v)
    lids, lids_low, lid_tilt = two(lids), two(lids_low), two(lid_tilt)
    rad = np.asarray(rad, float)
    for k, (side, c) in enumerate(zip((-1, 1), centres)):
        c = np.asarray(c, float)
        e = '%s_eye_%s' % (prefix, 'l' if side < 0 else 'r')
        rot = Ry(side * turn)
        s.ellipsoid(e, 'eye', c, rad, rot=rot)
        gdir = unit(vec(-gx * 0.7 - side * look_out + side * math.sin(math.radians(turn)) * 0.6, gy * 0.55 - 0.03, 1.0))
        ic = c + gdir * rad
        s.sphere(e, iris_mat, ic, iris_r, op=PAINT, k=0.002)
        if pupil > 0:
            s.sphere(e, 'pupil', ic + gdir * 0.003, iris_r * pupil, op=PAINT, k=0.002)
        if glint:
            s.sphere(e, 'glint', ic + vec(0.008, 0.011, 0.004) * (iris_r / 0.021), 0.0052 * (iris_r / 0.021), op=PAINT, k=0.001)
        lr = rad * 1.08 + thick
        lid, low, tilt = lids[k], lids_low[k], lid_tilt[k]
        if lid >= 0.97:
            g = e + '_lid'
            s.ellipsoid(g, lid_mat, c, lr, rot=rot)
            if shut_line:           # the lashes: a line low across the shut lid, curving down at its middle
                R = rad[0] * 1.25
                cc = c + vec(0, R - rad[1] * 0.7, 0)
                s.sphere(g, shut_line, cc, R, op=PAINT, k=0.0012)
                s.sphere(g, lid_mat, cc, R - 0.004, op=PAINT, k=0.0012)
            continue
        if lid > 0.01:
            ly = rad[1] * (1 - 2 * lid)
            g = e + '_lid'
            s.ellipsoid(g, lid_mat, c, lr, rot=rot)
            s.box(g, 'lid_edge', (0, 0, 0), (0.3, 0.3, 0.3), rot=T(*c) @ Rz(-side * tilt) @ T(0, ly - 0.3, 0), rnd=0, op=SUB)
        if low > 0.01:
            ly = -rad[1] * (1 - low)
            g = e + '_lid2'
            s.ellipsoid(g, lid_mat, c, lr * 0.995, rot=rot)
            s.box(g, 'lid_edge', (0, 0, 0), (0.3, 0.3, 0.3), rot=T(*c) @ Rz(side * tilt * 0.4) @ T(0, ly + 0.3, 0), rnd=0, op=SUB)


# ---------------------------------------------------------------- FunFrock
FF_POSE = dict(
    head_yaw=0.0, head_pitch=0.0, head_roll=0.0,     # degrees: + yaw toward +x, + pitch down
    gaze=(0.0, 0.0), lids=0.2, lids_low=0.0, lid_tilt=-14.0, pupil=0.5, eye_big=1.0,
    brow_up=0.0,          # the brows and their ridge: raised (+) or pressed down (-)
    brow_in=-1.0,         # their inner ends: down (-1, the scowl he was born with) .. up (+1, alarm)
    brow_asym=0.0,        # the left one up, the right down
    smile=0.0, mouth_open=0.0, mouth_wide=1.0, sneer=0.0,
    jaw=0.0,              # the jaw's drop (0..1), with the mouth's opening
    cheeks=0.0,           # the cheeks pushed up and out (a grin's)
    tuft_sway=0.0, tuft_nod=0.0,   # the tuft: swung to his side, tipped back (degrees)
    shoulders=0.0,        # the shoulders up (a laugh's heave), 0..1
    glasses=True,
)
FF_HEAD = (0.0, 0.39, 0.05)        # the head's middle over the bust's origin (his chest)
FF_SCALE = 1.35                    # the head's size: bigger on his shoulders than the game's, as the films draw heads


def funfrock_head(s, p=None):
    """FunFrock's head at the current frame (its middle the origin, facing +z, about 0.30 tall with the jaw; funfrock() puts it
    on his shoulders at FF_SCALE). p: any of FF_POSE's settings."""
    q = dict(FF_POSE)
    if p:
        q.update({k: v for k, v in p.items() if k in FF_POSE})
    p = q
    hd = 'ff_head'
    sm, mo, mw, jaw, ch = p['smile'], p['mouth_open'], p['mouth_wide'], p['jaw'], p['cheeks']
    jd = jaw * 0.075                                                  # the chin's drop
    # the skull: a block, tall, flat on top, the temples straight
    s.box(hd, 'ff_skin', (0, 0.07, -0.005), (0.062, 0.085, 0.06), rnd=0.05, k=0.02)
    s.ellipsoid(hd, 'ff_skin', (0, 0.03, 0.0), (0.112, 0.12, 0.112), k=0.04)
    # the face's lower half: the muzzle, and the jaw under it, wider and further out than the skull
    muz = (vec(0, -0.062, 0.05), vec(0.122, 0.07, 0.098))
    jw = (vec(0, -0.112 - jd, 0.052), vec(0.128, 0.062, 0.104))
    s.ellipsoid(hd, 'ff_skin', muz[0], muz[1], k=0.05)
    s.ellipsoid(hd, 'ff_skin', jw[0], jw[1], k=0.03)
    s.ellipsoid(hd, 'ff_skin', (0, -0.16 - jd, 0.085), (0.06, 0.03, 0.05), k=0.04)             # the chin's knob
    for side in (-1, 1):
        s.sphere(hd, 'ff_skin', (side * 0.1, -0.1 - jd * 0.3, 0.01), 0.055, k=0.06)            # the jaw's corners
        # the cheeks: pink, pushed up under the eyes by a grin
        s.sphere(hd, 'ff_cheek', (side * (0.078 + 0.008 * ch), -0.022 + 0.02 * ch, 0.082 + 0.006 * ch), 0.036 + 0.01 * ch, k=0.045)
        s.ellipsoid(hd, 'ff_skin', (side * 0.118, 0.02, -0.01), (0.016, 0.036, 0.026), k=0.008)   # the ears
        s.ellipsoid(hd, 'ff_skin_dark', (side * 0.132, 0.022, -0.004), (0.01, 0.022, 0.015), op=SUB, k=0.008)
    # the brow ridge: a shelf over the eyes, each half slanting with the brow on it
    bu, bi, ba = p['brow_up'], p['brow_in'], p['brow_asym']
    brow = []
    for side in (-1, 1):
        u = bu + (ba if side < 0 else -ba)
        yin = 0.066 + 0.014 * u + 0.016 * bi
        yout = 0.084 + 0.012 * u - 0.012 * bi
        a, b_, c_ = vec(side * 0.012, yin, 0.108), vec(side * 0.058, (yin + yout) / 2 + 0.006, 0.1), vec(side * 0.102, yout - 0.004, 0.066)
        s.rcone(hd, 'ff_skin', a - vec(0, 0.004, 0.012), b_ - vec(0, 0.004, 0.012), 0.024, 0.024, k=0.03)
        s.rcone(hd, 'ff_skin', b_ - vec(0, 0.004, 0.012), c_ - vec(0, 0.004, 0.012), 0.024, 0.02, k=0.03)
        brow.append((a, b_, c_))
    # the nose: broad and flat, a fold each side of it down to the mouth's corners
    s.rcone(hd, 'ff_skin', (0, 0.03, 0.105), (0, -0.012, 0.142), 0.02, 0.026, k=0.02)
    s.ellipsoid(hd, 'ff_skin', (0, -0.016, 0.142), (0.034, 0.022, 0.026), k=0.015)
    for side in (-1, 1):
        s.sphere(hd, 'ff_skin', (side * 0.026, -0.02, 0.136), 0.016, k=0.012)
        s.sphere(hd, 'ff_skin_dark', (side * 0.016, -0.034, 0.146), 0.0075, op=SUB, k=0.006)   # the nostrils
    # the mouth: wide, low on the muzzle
    fz = lambda x, y: front_z((muz, jw), x, y)
    my = -0.092 - jd * 0.35
    w = 0.078 * mw
    pts = mouth_curve(my, w, sm, mo, up=0.22, skew=p['sneer'], n=14, flat=0.5)
    mouth(s, hd, fz, pts, 'ff_lip', lip_r=0.0085, lip_k=0.016, tooth=0.024, lower_lip=1.15, upper_lip=0.8, teeth=(True, jaw < 0.6))
    for side in (-1, 1):            # the creases at its corners, deeper as it grins
        cx, cy = side * (w + 0.006), pts[0][1] + 0.002
        s.sphere(hd, 'ff_skin_dark', (cx, cy, fz(cx, cy) + 0.006), (0.005 + 0.003 * max(sm, 0)) * max(0.0, 1 - jaw * 1.5), op=SUB, k=0.014)
    # the eyes: small for the films, deep under the ridge
    big = p['eye_big']
    ec = [vec(-0.05, 0.04, 0.09), vec(0.05, 0.04, 0.09)]
    er = vec(0.033, 0.034 * big, 0.031)
    eyes3(s, 'ff', ec, er, p['gaze'], p['lids'], p['lids_low'], p['lid_tilt'], 'ff_iris', 'ff_lid', iris_r=0.0155, pupil=p['pupil'],
          look_out=0.02, thick=0.004)
    # the brows: dark, thick, on the ridge
    for side, (a, b_, c_) in zip((-1, 1), brow):
        g = 'ff_brow_%s' % ('l' if side < 0 else 'r')
        f = vec(0, 0.004, 0.0135)
        s.rcone(g, 'ff_brow', a + f, b_ + f + vec(0, 0, 0.002), 0.0105, 0.0115, k=0.004)
        s.rcone(g, 'ff_brow', b_ + f + vec(0, 0, 0.002), c_ + f + vec(side * 0.004, 0, 0.004), 0.0115, 0.006, k=0.004)
    # the glasses: round gold rims, a bridge on the nose, arms back to the ears
    if p['glasses']:
        g = 'ff_glasses'
        for side in (-1, 1):
            c = vec(side * 0.051, 0.034, 0.128)
            s.torus(g, 'ff_gold', c, 0.039, 0.0036, rot=Ry(side * 8) @ Rx(90))
            s.capsule(g, 'ff_gold', c + vec(side * 0.039, 0.004, -0.004), (side * 0.122, 0.03, 0.0), 0.003)
        s.capsule(g, 'ff_gold', (-0.013, 0.04, 0.132), (0.013, 0.04, 0.132), 0.0034)
    # the tuft: tied up on his crown, a fan of stiff hair
    with s.push(T(0, 0.152, -0.02) @ Rz(p['tuft_sway']) @ Rx(-p['tuft_nod'])):
        s.torus('ff_band', 'ff_band', (0, 0.006, 0), 0.02, 0.01)
        for j, (dx, dz, ln, r) in enumerate(((0, 0, 0.12, 0.022), (-0.022, 0.006, 0.1, 0.016), (0.022, -0.004, 0.104, 0.016), (0.008, -0.022, 0.095, 0.015),
                                             (-0.01, 0.02, 0.09, 0.014))):
            tip = vec(dx * 2.6, ln, dz * 2.6 - 0.02)
            s.rcone('ff_hair', 'ff_hair', (dx * 0.3, 0.0, dz * 0.3), tip * 0.55, 0.014, r, k=0.01)
            s.rcone('ff_hair', 'ff_hair', tip * 0.55, tip, r, 0.006, k=0.01)


def funfrock(s, pose=None):
    """FunFrock from the chest up, the current frame's origin his chest's middle, facing +z. Returns the head's place (world)."""
    p = dict(FF_POSE)
    if pose:
        p.update(pose)
    bd = 'ff_body'
    sh = p['shoulders'] * 0.035
    s.ellipsoid(bd, 'ff_robe', (0, -0.1, 0.0), (0.3, 0.3, 0.22), k=0.05)
    for side in (-1, 1):
        s.ellipsoid(bd, 'ff_robe', (side * 0.25, 0.06 + sh, -0.01), (0.17, 0.13, 0.17), k=0.09)
        s.rcone(bd, 'ff_robe', (side * 0.33, 0.02 + sh, 0.0), (side * 0.4, -0.3, 0.03), 0.13, 0.11, k=0.08)
    s.rcone('ff_neck', 'ff_skin', (0, 0.13, 0.0), (0, 0.26, 0.03), 0.11, 0.1)
    # the collar: dark, ragged -- a yoke over his shoulders, its points down his chest and back (painted on the robe)
    s.ellipsoid(bd, 'ff_collar', (0, 0.2 + sh, 0.0), (0.27, 0.2, 0.3), op=PAINT, k=0.004)
    for x, ln, wd in ((-0.2, 0.05, 0.05), (-0.12, 0.1, 0.055), (-0.03, 0.06, 0.05), (0.06, 0.12, 0.06), (0.16, 0.07, 0.05)):
        s.ellipsoid(bd, 'ff_collar', (x, 0.03 + sh - ln / 2, 0.2 - 1.2 * x * x), (wd, 0.04 + ln / 2, 0.05), op=PAINT, k=0.003)
    for sgn in (-1, 1):             # the sash: a shallow V
        s.box(bd, 'ff_sash', (sgn * 0.15, -0.2, 0), (0.16, 0.018, 0.4), rot=Rz(sgn * 14), rnd=0.004, op=PAINT, k=0.003)
    with s.push(T(*FF_HEAD) @ Sc(FF_SCALE) @ T(0, -0.12, 0) @ Ry(p['head_yaw']) @ Rx(p['head_pitch']) @ Rz(p['head_roll']) @ T(0, 0.12, 0)):
        funfrock_head(s, p)
        return s.world((0, 0, 0))


# ---------------------------------------------------------------- Twinsen, close
TW_POSE = dict(M.DEFAULT_POSE)
TW_POSE.update(cheeks=0.0, fear=0.0, lids=0.16, lid_tilt=6.0, cap=False)


def twinsen_head(s, p=None):
    """Twinsen's head (the head's middle at the origin, facing +z; the frame models.twinsen gives a head, so it goes where
    models2.twinsen_head does: `M.twinsen(s, pose, sitting=False, head=M3.twinsen_head)`). p: models.DEFAULT_POSE's settings
    and TW_POSE's own (cheeks, fear, cap); a setting left out has TW_POSE's value."""
    q = dict(TW_POSE)
    if p:
        q.update(p)
    p = q
    fear = p['fear']
    if fear > 0:        # (fear, 0..1, over whatever else is set: the eyes wide and their lids gone, the pupils small, the lids' slant worried)
        p['eye_big'] = p['eye_big'] + 0.24 * fear; p['lids'] = p['lids'] * (1 - fear); p['pupil'] = p['pupil'] * (1 - 0.3 * fear)
        p['lid_tilt'] = lerp(p['lid_tilt'], 14.0, fear); p['smile'] = lerp(p['smile'], -0.5, fear)
    hd = 'tw_head'
    sm, mo, mw, ch = p['smile'], p['mouth_open'], p['mouth_wide'], p.get('cheeks', 0.0)
    jd = mo * 0.03
    s.capsule(hd, 'tw3_skin', (0, -0.235, -0.022), (0, -0.13, -0.012), 0.037, k=0.02)               # the neck
    top = (vec(0, 0.03, 0.0), vec(0.128, 0.13, 0.125))
    low = (vec(0, -0.06 - jd * 0.5, 0.014), vec(0.116, 0.09 + jd * 0.5, 0.113))
    s.ellipsoid(hd, 'tw3_skin', top[0], top[1], k=0.03)                                           # the egg
    s.ellipsoid(hd, 'tw3_skin', low[0], low[1], k=0.06)                                           # the long jaw and chin
    s.sphere(hd, 'tw3_skin', (0, -0.126 - jd, 0.066), 0.034, k=0.05)                              # the chin
    for side in (-1, 1):
        s.sphere(hd, 'tw3_skin', (side * (0.06 + 0.006 * ch), -0.052 + 0.016 * ch, 0.086), 0.03 + 0.009 * ch, k=0.04)   # the cheeks
        s.ellipsoid(hd, 'tw3_skin', (side * 0.129, -0.02, -0.014), (0.02, 0.04, 0.03), k=0.008)                           # the ears
        s.ellipsoid(hd, 'tw3_ear', (side * 0.147, -0.018, -0.008), (0.012, 0.024, 0.017), op=SUB, k=0.008)
    # the nose: a ball on a short bridge
    s.rcone(hd, 'tw3_skin', (0, 0.012, 0.106), (0, -0.024, 0.138), 0.018, 0.026, k=0.02)
    s.sphere(hd, 'tw3_skin', (0, -0.028, 0.146), 0.032, k=0.012)
    # the mouth
    fz = lambda x, y: front_z((top, low), x, y)
    my = -0.097 - jd * 0.3
    w = 0.054 * mw
    pts = mouth_curve(my, w, sm, mo * 0.085, up=0.3, n=12, flat=0.5 if mo > 0.4 else 0.7)
    mouth(s, hd, fz, pts, 'tw3_lip', lip_r=0.0075 + 0.002 * mo, lip_k=0.014, tooth=0.013, teeth=(True, False), lower_lip=1.2, upper_lip=0.75,
          tooth_w=0.85, inset=0.011)
    # the eyes: wide apart, standing half out of the head, turned a little out; thick lids
    big = p['eye_big']
    ec = [vec(-0.07, 0.056, 0.084), vec(0.07, 0.056, 0.084)]
    er = vec(0.053 * (0.94 + 0.06 * big), 0.066 * big, 0.048)
    eyes3(s, 'tw', ec, er, p['gaze'], p['lids'], p['lids_low'], p['lid_tilt'], 'tw3_iris', 'tw3_lid', iris_r=0.021, pupil=0.0 if p['pupil'] <= 0 else 0.42 * p['pupil'],
          look_out=0.04, thick=0.0055, shut_line='tw3_lidline', turn=12.0)
    if p.get('cap'):
        nightcap(s, p)
        return
    # the pony tail (models2.twinsen_head's) in its ring
    lift, sway = p['tail_lift'], p['tail_sway']
    with s.push(T(0, 0.15, -0.026) @ Rz(sway) @ Ry(p['tail_turn'] * (1 - lift)) @ Rx(-16 * (1 - lift) + p['tail_nod'])):
        s.torus('tw_band', 'band', (0, 0.0, 0), 0.05, 0.0175)
        rest = [(-0.03, 0.0, 0.042), (0.05, -0.002, 0.06), (0.118, -0.026, 0.07), (0.172, -0.078, 0.07), (0.196, -0.145, 0.064),
                (0.18, -0.212, 0.054), (0.132, -0.258, 0.04)]
        up = [(-0.03, 0.0, 0.042), (0.045, 0.0, 0.058), (0.105, 0.0, 0.066), (0.165, 0.004, 0.067), (0.22, 0.0, 0.061),
              (0.265, -0.008, 0.05), (0.296, -0.018, 0.036)]
        ctl = [tuple(lerp(np.asarray(q0), np.asarray(q1), lift)) for q0, q1 in zip(rest, up)]
        path = M2.curve(ctl, 3)
        for sx, rr in ((0.0, 1.0), (-1.0, 0.8), (1.0, 0.8)):
            prev = None
            for n, (y, z, r) in enumerate(path):
                o = math.sin(math.pi * n / (len(path) - 1)) ** 0.6
                q = (sx * r * 0.3 * o, y - abs(sx) * 0.006, z + abs(sx) * r * 0.1 * o, r * (rr + (1 - rr) * (1 - o)))
                if prev:
                    s.rcone('tw_hair', 'hair', prev[:3], q[:3], prev[3], q[3], k=0.012)
                prev = q


def nightcap(s, p):
    """His pyjamas' cap (Citadel/CitadelPyjamas.cs): light blue with dark stripes, a white band round his brow, its point
    drooping to one side, a white pompom on its end."""
    g = 'tw_cap'
    s.ellipsoid(g, 'pj', (0, 0.075, -0.012), (0.124, 0.105, 0.128), k=0.02)
    s.box(g, 'pj', (0, -0.22, 0), (0.3, 0.3, 0.3), rot=T(0, 0.0, 0) @ Rx(-12), rnd=0, op=SUB)          # (cut level above his eyes)
    pts = [vec(0, 0.15, -0.02), vec(0.07, 0.2, -0.04), vec(0.16, 0.17, -0.05), vec(0.21, 0.08, -0.04), vec(0.215, -0.01, -0.02)]
    rs = [0.085, 0.06, 0.044, 0.032, 0.024]
    for a, b, ra, rb in zip(pts, pts[1:], rs, rs[1:]):
        s.rcone(g, 'pj', a, b, ra, rb, k=0.03)
    for j in range(7):                                                                                 # the stripes: rings up the cap
        y = 0.105 + j * 0.03
        s.box(g, 'pj_stripe', (0, y, 0), (0.3, 0.0045, 0.3), rot=Rz(-j * 7.0), rnd=0, op=PAINT, k=0.002)
    s.torus('tw_capband', 'pj_white', (0, 0.082, -0.012), 0.119, 0.017, rot=Rx(-12))
    s.sphere('tw_pompom', 'pj_white', pts[-1] + vec(0.004, -0.03, 0.0), 0.034)


def twinsen_bust(s, pose=None, dress='jumper', arms=None):
    """Twinsen from the chest up for a close-up, the origin his chest's middle, facing +z. dress: 'jumper' (his everyday clothes,
    what he wears in the dream: a dark flecked jumper), 'pyjamas' (the striped gown and the cap), 'suit' (the racing overalls).
    arms: None, or {'l': (hand place, fingers' way, palm's way, curl, spread), 'r': ...} in this frame. Returns the head's place."""
    p = dict(TW_POSE)
    if pose:
        p.update(pose)
    cloth = dict(jumper='jumper', pyjamas='pj', suit='suit')[dress]
    bd = 'tw_body'
    sy = 0.0
    s.rcone(bd, cloth, (0, -0.3, 0.0), (0, -0.05, 0.0), 0.132, 0.112, k=0.04)
    s.capsule(bd, cloth, (-0.115, sy, 0), (0.115, sy, 0), 0.066, k=0.06)
    s.torus(bd, cloth if dress != 'suit' else 'suit_dark', (0, sy + 0.052, 0.0), 0.05, 0.016, k=0.012)
    if dress == 'jumper':           # the knit's pale band at its neck
        s.torus(bd, 'jumper_fleck', (0, sy + 0.052, 0.0), 0.05, 0.017, k=0.0, op=PAINT)
    if dress == 'pyjamas':
        p['cap'] = True
        for j in range(-4, 5):
            s.box(bd, 'pj_stripe', (j * 0.038, 0, 0), (0.0045, 0.5, 0.3), rnd=0, op=PAINT, k=0.002)
        for j in range(2):
            s.sphere(bd, 'pj_white', (0, -0.03 - j * 0.07, 0.12 + j * 0.006), 0.012, k=0.002)
    for side, key in ((-1, 'l'), (1, 'r')):
        sh = vec(side * 0.172, sy - 0.005, 0.0)
        if not arms or key not in arms:
            s.rcone('tw_arms', cloth, sh, sh + vec(side * 0.03, -0.2, 0.02), 0.058, 0.05, k=0.035)
            continue
        tgt, fw, pn, curl, spread = arms[key]
        fw = unit(fw)
        elbow, wrist = M.ik(sh, np.asarray(tgt, float) - fw * 0.06, 0.18, 0.18, (side * 0.9, -0.8, -0.35))
        palm = wrist + fw * 0.06
        cuff = wrist - (wrist - elbow) * 0.08
        s.rcone('tw_arms', cloth, sh, elbow, 0.058, 0.047, k=0.035)
        s.rcone('tw_arms', cloth, elbow, cuff, 0.046, 0.038, k=0.03)
        hn = 'tw_hand_' + key
        s.capsule(hn, 'tw3_skin', cuff - unit(wrist - elbow) * 0.02, palm - fw * 0.02, 0.024, k=0.012)
        M.hand(s, hn, side, palm, fw, pn, curl, spread, mat='tw3_skin')
    with s.push(T(0, sy + 0.04, 0.0) @ Ry(p['head_yaw']) @ Rx(p['head_pitch']) @ Rz(p['head_roll']) @ T(0, 0.205, 0.012)):
        twinsen_head(s, p)
        return s.world((0, 0, 0))


def twinsen(s, pose=None):
    """Twinsen standing in his racing overalls (models2.twinsen's body) with this file's head: the current frame's origin his feet."""
    with s.push(T(0, M.HIP_H, 0)):
        return M.twinsen(s, pose, sitting=False, head=twinsen_head)


# ready faces (each a part of a pose: only the face's settings and the head's turns)
FF_EXPR = dict(
    calm=dict(),
    grin=dict(smile=1.0, mouth_open=0.03, cheeks=1.0, lids=0.34, lids_low=0.42, brow_in=-1.0, brow_asym=0.35, sneer=0.25),
    laugh=dict(smile=0.75, mouth_open=0.12, jaw=1.0, cheeks=1.0, lids=0.97, lids_low=0.0, brow_in=-0.2, brow_up=0.7, shoulders=1.0, mouth_wide=0.95),
    uneasy=dict(smile=0.55, mouth_open=0.026, cheeks=0.5, lids=0.12, lids_low=0.15, brow_in=-0.45, brow_up=0.2, lid_tilt=-6),
    worried=dict(smile=0.05, mouth_open=0.022, cheeks=0.1, lids=0.04, brow_in=0.35, brow_up=0.6, eye_big=1.14, pupil=0.4, lid_tilt=4, mouth_wide=0.9),
    alarm=dict(smile=-0.75, mouth_open=0.05, jaw=0.45, cheeks=0.0, lids=0.0, brow_in=1.0, brow_up=1.0, eye_big=1.3, pupil=0.3, lid_tilt=12,
               mouth_wide=0.72, shoulders=0.8),
)
TW_EXPR = dict(
    calm=dict(),
    asleep_smiling=dict(lids=1.0, smile=0.95, cheeks=0.9, mouth_wide=1.1),
    falling=dict(fear=1.0, mouth_open=1.0, mouth_wide=0.82, tail_lift=0.85),
    wonder=dict(lids=0.03, eye_big=1.1, pupil=0.9, mouth_open=0.3, smile=0.7, cheeks=0.5, lid_tilt=8),
)


def blend(a, b, t):
    """A face between two (dicts of settings; one that a dict leaves out is taken from the other)."""
    out = dict(a); out.update(b)
    for k in out:
        if k in a and k in b and not isinstance(a[k], bool):
            out[k] = tuple(lerp(x, y, t) for x, y in zip(a[k], b[k])) if isinstance(a[k], (tuple, list)) else lerp(a[k], b[k], t)
        elif k in b and k not in a and t < 0.5 or k in a and k not in b and t >= 0.5:
            pass
    return out
