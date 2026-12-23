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
  funfrock_body(s, pose, chest)   FunFrock whole (the origin the ground between his feet): the same pose, with lean, twist, tip,
                          belly, skirt, foot_l / foot_r, and the hands (hand_l / hand_r: a place in his chest's frame or None,
                          hand_*_fw, hand_*_palm, hand_*_curls -- one number or four, index first --, hand_*_thumb, hand_*_spread;
                          the bust takes them too), tuft_droop, sweat.
  flick(f, t)             his right hand's flick by one number (0 the index held back by the thumb, 1 flicked): hand settings.
  funfrock_hand(s, f, t)  his hand and sleeve alone, for a close shot of the flick.
  hand3, arm3             a hand whose fingers curl one by one, an arm with a shoulder, an elbow and a cuff (any character).
  FF_EXPR, TW_EXPR        ready faces by name (FunFrock: calm, grin, laugh, uneasy, worried, alarm, and the hands' flick_ready, flick_done, grip; Twinsen: calm, asleep_smiling,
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
    for v, L in FF_LOOKS.items():       # (matt, and no wrapped light: his face's planes must catch the light one by one)
        m('ff%s_skin' % v, srgb(*L['skin']), 0.05, 8)
        m('ff%s_dark' % v, srgb(*L['dark']), 0.03, 6)
        m('ff%s_lid' % v, srgb(*L['lid']), 0.04, 8)
        if L['brow']:
            m('ff%s_brow' % v, srgb(*L['brow']), 0.05, 8)
    L = FF_LOOKS[FF_VARIANT]
    m('ff_skin', srgb(*L['skin']), 0.05, 8)             # (his hands and neck)
    m('ff_skin_dark', srgb(*L['dark']), 0.03, 6)
    m('ff_iris2', srgb(92, 104, 100), 0.6, 80)
    m('ff_white', srgb(190, 186, 176), 0.4, 50)
    m('ff_in', srgb(16, 7, 7), 0, 1, flags=GLOW)
    m('ff_tooth', srgb(196, 186, 160), 0.2, 20)
    m('ff_glare', (0.5, 0.72, 0.8), 0, 1, flags=GLOW)
    m('ff_brow', srgb(52, 30, 18), 0.15, 14)
    m('ff_hair', srgb(110, 62, 30), 0.8, 40)
    m('ff_band', srgb(60, 40, 30), 0.4, 30)
    m('ff_iris', srgb(70, 96, 60), 0.9, 140)
    m('ff_robe', srgb(168, 164, 186), 0.15, 14)
    m('ff_robe_dark', srgb(96, 92, 116), 0.12, 12)
    m('ff_collar', srgb(40, 46, 66), 0.12, 12)
    m('ff_sash', srgb(140, 86, 50), 0.2, 18)
    m('ff_gold', srgb(238, 186, 60), 1.0, 90, refl=0.3)
    m('ff_shoe', srgb(58, 44, 40), 0.3, 30)
    m('sweat', srgb(190, 226, 250), 1.0, 120, refl=0.5)
    m('jumper_rib', srgb(86, 90, 104), 0.08, 10)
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
    m('pj', srgb(88, 150, 214), 0.1, 12)                    # (the game's pyjamas: a clear mid blue, thin darker stripes)
    m('pj_stripe', srgb(40, 86, 164), 0.1, 12)
    m('pj_band', srgb(66, 122, 196), 0.1, 12)
    m('pj_white', srgb(244, 244, 240), 0.15, 14)
    # the bed
    m('pillow', srgb(238, 232, 214), 0.08, 10)
    m('duvet', srgb(30, 120, 124), 0.12, 14)
    m('bedwood', srgb(128, 82, 44), 0.25, 24)
    m('candle', srgb(240, 232, 200), 0.2, 20)
    m('flame', (9.0, 5.5, 1.8), 0, 1, flags=GLOW)
    zoe_materials(s)
    bunny_materials(s)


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
          lower_lip=1.0, upper_lip=1.0, tooth_w=1.0, inset=0.012, tooth_mat='m_tooth', in_mat='m_in'):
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
        s.ellipsoid(grp, in_mat, (x, (t + b) / 2, fz(x, (t + b) / 2)), (step * 0.9, max((t - b) / 2, 0.0012), depth if t - b > 0.004 else 0.012), op=SUB, k=0.003)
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
            s.box(grp + '_teeth', tooth_mat, (xm, tm + 0.006 - th / 2, fz(xm, tm) - inset), (hw, th / 2 + 0.003, 0.005), rnd=0.0028)
        tl = min(tooth * 0.6, gap - th + 0.004)
        if teeth[1] and tl > 0.004:
            s.box(grp + '_teeth', tooth_mat, (xm, bm - 0.007 + tl / 2, fz(xm, bm) - inset - 0.005), (hw, tl / 2 + 0.003, 0.005), rnd=0.0028)
    mid = pts[len(pts) // 2]
    if tongue and mid[1] - mid[2] > 0.055:
        s.ellipsoid(grp + '_tongue', 'm_tongue', (0, mid[2] + 0.006, fz(0, mid[2]) - 0.045), (w * 0.6, 0.016, 0.034))


def eyes3(s, prefix, centres, rad, gaze, lids, lids_low, lid_tilt, iris_mat, lid_mat, iris_r=0.022, pupil=0.5, look_out=0.03,
          thick=0.005, shut_line=None, turn=0.0, glint=True, sink=0.0, shut_curve=-0.6, fold=None, line_w=0.0036):
    """Eyes that stand out of a face: white balls, the iris and pupil painted where the gaze points, thick lids -- caps of skin
    cut by a slanted plane (lids, lids_low: one number or one for each eye; lid_tilt + worried, - cross). Shut (lids >= 0.97)
    the cap is whole, with the lashes' line across it (shut_line: its material; shut_curve: -1 hanging like a sleeper's, +1
    arched like a laugher's), a fold over it (fold: its material), and as the lids come down past 0.8 the eye sinks back into
    the face and the lid flattens over it (sink 0..1), so shut eyes are soft mounds and not balls. turn: the eyes turned out."""
    gx, gy = gaze
    two = lambda v: v if isinstance(v, (tuple, list)) else (v, v)
    lids, lids_low, lid_tilt = two(lids), two(lids_low), two(lid_tilt)
    rad = np.asarray(rad, float)
    for k, (side, c) in enumerate(zip((-1, 1), centres)):
        lid, low, tilt = lids[k], lids_low[k], lid_tilt[k]
        sk = sink * min(1.0, max(0.0, (lid - 0.8) / 0.17))
        c = np.asarray(c, float) - vec(0, 0, sk * rad[2] * 0.6) - vec(side * sk * rad[0] * 0.1, 0, 0)
        e = '%s_eye_%s' % (prefix, 'l' if side < 0 else 'r')
        rot = Ry(side * turn)
        lr = (rad * 1.08 + thick) * vec(1 - 0.08 * sk, 1 - 0.14 * sk, 1 - 0.14 * sk)
        if lid >= 0.97:
            g = e + '_lid'
            s.ellipsoid(g, lid_mat, c, lr, rot=rot)
            if shut_line:
                R = rad[0] * (1.15 + 1.6 * (1 - abs(shut_curve)))
                up = -1.0 if shut_curve >= 0 else 1.0          # (the circle's middle below the line for an arch, above it for a hang)
                cc = c + vec(0, up * (R - rad[1] * (0.42 if up > 0 else -0.05)), 0)
                if fold:
                    s.sphere(g, fold, cc + vec(0, rad[1] * 0.5, 0), R + 0.001, op=PAINT, k=0.004)
                    s.sphere(g, lid_mat, cc + vec(0, rad[1] * 0.5, 0), R - 0.003, op=PAINT, k=0.004)
                    if up < 0:
                        s.sphere(g, lid_mat, cc + vec(0, rad[1] * 0.5, 0), R - 0.003, op=PAINT, k=0.004)
                s.sphere(g, shut_line, cc, R, op=PAINT, k=0.0012)
                s.sphere(g, lid_mat, cc, R - line_w, op=PAINT, k=0.0012)
            continue
        s.ellipsoid(e, 'eye', c, rad, rot=rot)
        gdir = unit(vec(-gx * 0.7 - side * look_out + side * math.sin(math.radians(turn)) * 0.6, gy * 0.55 - 0.03, 1.0))
        ic = c + gdir * rad
        s.sphere(e, iris_mat, ic, iris_r, op=PAINT, k=0.002)
        if pupil > 0:
            s.sphere(e, 'pupil', ic + gdir * 0.003, iris_r * pupil, op=PAINT, k=0.002)
        if glint:
            s.sphere(e, 'glint', ic + vec(0.008, 0.011, 0.004) * (iris_r / 0.021), 0.0052 * (iris_r / 0.021), op=PAINT, k=0.001)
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


# ---------------------------------------------------------------- hands and arms that act
def hand3(s, name, side, palm, fw, pn, curls=0.3, spread=0.3, thumb=0.0, mat='skin', size=1.0):
    """A hand (models.hand's build) whose fingers each curl on their own: curls one number or four (index first, 0 flat .. 1 a
    fist); thumb 0 out to the side .. 1 across the palm, its tip to the index finger's (a flick held back, a grip)."""
    palm = np.asarray(palm, float)
    fw = unit(fw)
    pn = unit(np.asarray(pn, float) - fw * np.dot(pn, fw))
    th = unit(np.cross(fw, pn)) * -side
    rot = np.eye(4); rot[:3, 0] = th; rot[:3, 1] = pn; rot[:3, 2] = fw
    H = M.HAND * size
    if not isinstance(curls, (tuple, list)):
        curls = (curls,) * 4
    s.ellipsoid(name, mat, palm, (0.040 * H, 0.019 * H, 0.044 * H), rot=rot, k=0.01)
    lens = (0.047 * H, 0.055 * H, 0.052 * H, 0.042 * H)
    for i in range(4):
        curl = curls[i]
        off = 1.5 - i
        base = palm + (fw * 0.034 + th * off * 0.0195 - fw * abs(off) * 0.004) * H
        d0 = unit(fw + th * off * 0.16 * spread * (1 - 0.8 * curl))
        d1 = M._rot_toward(d0, pn, 78 * curl)
        d2 = M._rot_toward(d0, pn, 78 * curl + 95 * curl + 6)
        mid = base + d1 * lens[i] * 0.55
        tip = mid + d2 * lens[i] * 0.5
        s.rcone(name, mat, base, mid, 0.0118 * H, 0.0108 * H, k=0.008)
        s.rcone(name, mat, mid, tip, 0.0108 * H, 0.0096 * H, k=0.004)
    tb = palm + (th * 0.03 - fw * 0.012 + pn * 0.004) * H
    td = unit(th * (0.95 - 0.75 * thumb) + fw * (0.55 + 0.2 * thumb) + pn * (0.15 + 1.0 * thumb))
    tm = tb + td * 0.03 * H
    tt = tm + unit(td + fw * 0.3 * (1 - thumb) + pn * 0.5 * thumb - th * 0.7 * thumb) * 0.028 * H
    s.rcone(name, mat, tb, tm, 0.0135 * H, 0.012 * H, k=0.01)
    s.rcone(name, mat, tm, tt, 0.012 * H, 0.0105 * H, k=0.004)


def arm3(s, grp, hname, side, sh, tgt, fw, pn, l1, l2, radii, cloth, skin, curls=0.3, spread=0.3, thumb=0.0, hand_size=1.0,
         cuff='snug', cuff_mat=None, pole=None, flecks=None, seed=0, sleeve=None):
    """An arm with a shape to it: a round shoulder, the upper arm tapering to the elbow, folds of cloth in the elbow's crook
    and a point of it behind, the forearm, a cuff ('snug': a ribbed band at the wrist; 'bell': a robe's wide sleeve, the wrist
    bare inside it; 'none': a bare arm, `cloth` its skin) and the hand (hand3). sleeve: (material, how far down the upper arm
    0..1.4 -- past 1 it is rolled above the elbow's far side): a short or rolled sleeve over a bare arm. Places in the current frame; the hand reaches tgt, its fingers along fw, its palm
    facing pn. flecks: a material for a knit's flecks. Returns the palm's place."""
    sh = np.asarray(sh, float); fw = unit(fw)
    r_sh, r_el, r_wr = radii
    pole = (side * 0.9, -0.8, -0.35) if pole is None else pole
    elbow, wrist = M.ik(sh, np.asarray(tgt, float) - fw * 0.06 * hand_size, l1, l2, pole)
    palm = wrist + fw * 0.06 * hand_size
    ua, fa = unit(elbow - sh), unit(wrist - elbow)
    bend = math.acos(max(-1.0, min(1.0, float(np.dot(ua, fa)))))             # 0 straight
    inner = unit(fa - ua) if bend > 0.05 else unit(np.cross(ua, (0.3, 0.2, 0.9)))
    s.sphere(grp, cloth, sh, r_sh * 1.08, k=0.05)
    s.rcone(grp, cloth, sh, elbow, r_sh, r_el * 1.04, k=0.04)
    s.sphere(grp, cloth, elbow - inner * r_el * 0.35, r_el * 1.02, k=0.02)                                 # the elbow's point
    end = wrist - fa * (0.02 if cuff == 'snug' else 0.0)
    s.rcone(grp, cloth, elbow, end, r_el, r_wr * 1.5 if cuff == 'bell' else r_wr, k=0.03)
    if sleeve:
        sm_, sf = sleeve
        e2 = sh + (elbow - sh) * min(sf, 0.92)
        s.sphere(grp + '_sl', sm_, sh, r_sh * 1.2, k=0.04)
        s.rcone(grp + '_sl', sm_, sh, e2, r_sh * 1.16, lerp(r_sh, r_el, min(sf, 1.0)) * 1.2, k=0.03)
        s.rcone(grp + '_sl', sm_, e2 - ua * 0.022, e2, lerp(r_sh, r_el, min(sf, 1.0)) * 1.3, lerp(r_sh, r_el, min(sf, 1.0)) * 1.3, k=0.006)   # its rolled edge
    for j, f in enumerate((0.16, 0.3) if cuff != 'none' else ()):                                                                    # folds in the crook
        q = elbow + fa * l2 * f * 0.6 + inner * r_el * 0.55
        q2 = elbow - ua * l1 * f * 0.6 + inner * r_el * 0.55
        rr = r_el * (0.5 + 0.25 * min(1.0, bend))
        s.sphere(grp, cloth, q, rr, k=0.015); s.sphere(grp, cloth, q2, rr, k=0.015)
    if cuff == 'none':
        pass
    elif cuff == 'snug':
        s.rcone(grp, cuff_mat or cloth, end - fa * 0.028, end, r_wr * 1.12, r_wr * 1.12, k=0.004)
    else:       # the sleeve's mouth: wide, hollow, the cloth's edge darker inside
        s.rcone(grp, cuff_mat or cloth, end - fa * 0.03, end + fa * 0.012, r_wr * 1.5, r_wr * 1.62, k=0.02)
        s.rcone(grp, cuff_mat or cloth, end - fa * 0.06, end + fa * 0.05, r_wr * 1.12, r_wr * 1.3, op=SUB, k=0.01)
    if flecks:
        rng = np.random.RandomState(40 + seed)
        for a, b, ra, rb in ((sh, elbow, r_sh, r_el), (elbow, end, r_el, r_wr)):
            ax = unit(b - a); u = unit(np.cross(ax, (0.31, 0.2, 0.93))); v = np.cross(ax, u)
            for j in range(26):
                f, an = rng.uniform(0.05, 0.95), rng.uniform(0, 2 * math.pi)
                r = lerp(ra, rb, f) * 1.0
                s.sphere(grp, flecks, a + (b - a) * f + (u * math.cos(an) + v * math.sin(an)) * r, 0.0075, op=PAINT, k=0.002)
    s.capsule(hname, skin, end - fa * 0.02, palm - fw * 0.02 * hand_size, 0.024 * hand_size * (1.15 if cuff == 'bell' else 1.0), k=0.012)
    hand3(s, hname, side, palm, fw, pn, curls, spread, thumb, skin, hand_size)
    return palm


# ---------------------------------------------------------------- FunFrock
# ---------------------------------------------------------------- FunFrock
FF_POSE = dict(
    head_yaw=0.0, head_pitch=0.0, head_roll=0.0,     # degrees: + yaw toward +x, + pitch down
    gaze=(0.0, 0.0), lids=0.4, lids_low=0.34, lid_tilt=-8.0, pupil=0.45, eye_big=1.0,
    brow_up=0.0,          # the brows and their ridge: raised (+) or pressed down (-)
    brow_in=0.0,          # the brow's inner ends: lower (-1, anger) .. lifting (+1, dread); at 0 it already slants down to the nose
    brow_asym=0.0,        # the left one up, the right down
    smile=0.0, mouth_open=0.0, mouth_wide=1.0, sneer=0.0,
    jaw=0.0,              # the jaw's drop (0..1), with the mouth's opening
    cheeks=0.0,           # the cheeks pushed up and out (a grin's)
    tuft_sway=0.0, tuft_nod=0.0,   # the tuft: swung to his side, tipped back (degrees)
    shoulders=0.0,        # the shoulders up (a laugh's heave), 0..1
    glasses=True,
    glare=0,              # the light on one lens of the glasses, hiding that eye: -1 the left, 1 the right, 0 none
    variant=None,         # the head: 'A', 'B' or 'C' (funfrock_head); None: FF_VARIANT
    tuft_droop=0.0,       # the tuft wilting (alarm), 0..1
    sweat=0.0,            # a bead of sweat on his temple: 0 none, 0..1 how far down it has run
    # the body (funfrock_body; the hands for the bust too): leant forward (degrees), turned, tipped to his side; the belly's
    # bounce (0..1); each hand None (hanging in its sleeve) or its place in the chest's frame, with the way its fingers
    # point, the way its palm faces, its fingers' curls (one number or four, index first), its thumb (0 out .. 1 to the index)
    lean=0.0, twist=0.0, tip=0.0, belly=0.0,
    hand_l=None, hand_l_fw=None, hand_l_palm=None, hand_l_curls=0.35, hand_l_thumb=0.0, hand_l_spread=0.3,
    hand_r=None, hand_r_fw=None, hand_r_palm=None, hand_r_curls=0.35, hand_r_thumb=0.0, hand_r_spread=0.3,
    skirt=(0.0, 0.0),     # the robe's hem swung aside (x, z), hanging or striding
    foot_l=(0.0, 0.0, 0.0), foot_r=(0.0, 0.0, 0.0),   # each shoe from its place under the hem: x, z, lifted
)
FF_CHEST = 0.88                    # his chest's middle over the ground, standing (the game's body is 1.52 to the tuft's tip)
FF_HAND = 1.7                      # his hands' size beside Twinsen's
FF_HEAD = (0.0, 0.39, 0.05)        # the head's middle over the bust's origin (his chest)
FF_VARIANT = 'C'                   # which head funfrock_head draws when none is asked for
FF_LOOKS = dict(
    A=dict(skin=(176, 138, 102), dark=(104, 76, 54), lid=(150, 114, 84), angular=0, tuft=False, glasses=False, brow=None, brow_w=1.0),
    B=dict(skin=(206, 198, 182), dark=(116, 108, 102), lid=(170, 160, 146), angular=1, tuft=True, glasses=True, brow=(44, 28, 20), brow_w=0.95),
    C=dict(skin=(194, 172, 146), dark=(108, 90, 76), lid=(162, 140, 118), angular=0, tuft=True, glasses=True, brow=(74, 54, 42), brow_w=0.7),
)
FF_SCALE = 1.35                    # the head's size: bigger on his shoulders than the game's, as the films draw heads


def _ff_tuft(s, p, y=0.152):
    """The tuft tied up on his crown: a small fan of stiff hair."""
    dr = p['tuft_droop']
    with s.push(T(0, y, -0.02) @ Rz(p['tuft_sway'] * 0.5) @ Rx(-p['tuft_nod'] * 0.5) @ Sc(0.8)):
        s.torus('ff_band', 'ff_band', (0, 0.006, 0), 0.02, 0.01)
        for j, (dx, dz, ln, r) in enumerate(((0, 0, 0.12, 0.022), (-0.022, 0.006, 0.1, 0.016), (0.022, -0.004, 0.104, 0.016), (0.008, -0.022, 0.095, 0.015),
                                             (-0.01, 0.02, 0.09, 0.014))):
            tip = vec(dx * 2.6, ln, dz * 2.6 - 0.02)
            tip = lerp(tip, vec(dx * 5.0 + 0.012, ln * 0.3, dz * 4.0 - 0.075), dr)
            s.rcone('ff_hair', 'ff_hair', (dx * 0.3, 0.0, dz * 0.3), tip * 0.55, 0.014, r, k=0.01)
            s.rcone('ff_hair', 'ff_hair', tip * 0.55, tip, r, 0.006, k=0.01)


def funfrock_head(s, p=None, variant=None):
    """FunFrock's head at the current frame (its middle the origin, facing +z, about 0.33 tall; funfrock() puts it on his
    shoulders at FF_SCALE). A heavy, ageing man, after the first game's own film (CAPTURE.FLA): a pear of a head, the small
    cranium widening into jowls that sit on his collar; one hard brow across the face, slanting down to the nose, the small
    pale eyes in its shadow; a big blunt nose hanging low, a fold from it down each side, bags under the eyes, a long thin
    mouth turned down. Nothing in his face moves far: the settings that Twinsen's face takes whole move his by a little.
    variant: 'A' the first game's (bald, tan, no glasses), 'B' the second game's body 313 (pale, angular, the tuft, dark
    brows, small gold glasses), 'C' A's weight with B's pallor, tuft and glasses; None: the pose's `variant`, or FF_VARIANT."""
    q = dict(FF_POSE)
    if p:
        q.update({k: v for k, v in p.items() if k in FF_POSE})
    p = q
    v = variant or p['variant'] or FF_VARIANT
    L = FF_LOOKS[v]
    sk, dk, ld = 'ff%s_skin' % v, 'ff%s_dark' % v, 'ff%s_lid' % v
    hd = 'ff_head'
    ang = L['angular']
    sm = max(-1.0, min(1.0, p['smile']))
    mo = min(p['mouth_open'], 0.12) * 0.42                           # (his mouth opens less than half of what is asked)
    jaw = min(1.0, p['jaw'])
    jd = jaw * 0.014 + mo * 0.35
    ch = p['cheeks']
    # the cranium: small; the face under it wider; the jowls wider still, sagging onto the collar, darker underneath
    if ang:
        s.box(hd, sk, (0, 0.074, -0.012), (0.078, 0.082, 0.086), rnd=0.05, k=0.03)
    else:
        s.ellipsoid(hd, sk, (0, 0.078, -0.012), (0.09, 0.1, 0.098), k=0.03)
    mid = (vec(0, -0.005, 0.02), vec(0.104, 0.085, 0.1))
    low = (vec(0, -0.095 - jd * 0.5, 0.04), vec(0.125, 0.075, 0.1))
    s.ellipsoid(hd, sk, mid[0], mid[1], k=0.04)
    s.ellipsoid(hd, sk, low[0], low[1], k=0.04)
    for side in (-1, 1):
        s.ellipsoid(hd, sk, (side * 0.086, -0.1 - jd * 0.3 + 0.004 * ch, 0.02), (0.07, 0.075, 0.085), k=0.05)            # the jowls
        s.ellipsoid(hd, dk, (side * 0.092, -0.168 - jd * 0.3, 0.0), (0.06, 0.04, 0.075), k=0.07)                          # their sag
        s.sphere(hd, sk, (side * 0.072, -0.028 + 0.004 * ch, 0.075), 0.04, k=0.05)                                         # the cheeks: heavy
        s.ellipsoid(hd, sk, (side * 0.108, 0.0, -0.02), (0.016, 0.04, 0.028), k=0.008)                                     # plain ears
        s.ellipsoid(hd, dk, (side * 0.125, 0.002, -0.012), (0.005, 0.02, 0.012), op=SUB, k=0.008)
        if ang:
            s.box(hd, sk, (side * 0.082, -0.012, 0.062), (0.022, 0.012, 0.04), rot=Ry(side * 30), rnd=0.008, k=0.025)      # cheekbones
    for side in (-1, 1):                                                                                                   # the cheekbones, the temples' hollow
        s.rcone(hd, sk, (side * 0.05, -0.012, 0.098), (side * 0.098, 0.0, 0.05), 0.014, 0.012, k=0.02)
        s.sphere(hd, dk, (side * 0.118, 0.05, 0.04), 0.03, op=SUB, k=0.03)
    s.ellipsoid(hd, dk, (0, -0.178 - jd, 0.03), (0.11, 0.035, 0.09), k=0.06)                                               # the fold under the chin
    s.ellipsoid(hd, sk, (0, -0.142 - jd, 0.104), (0.05, 0.03, 0.035), k=0.03)                                              # the chin: blunt
    if ang:
        s.box(hd, sk, (0, -0.122 - jd, 0.04), (0.12, 0.04, 0.088), rnd=0.028, k=0.03)                                      # the jaw: a block
    # the sockets: deep and dark under the brow
    bu, bi, ba = p['brow_up'], max(-1.0, min(1.0, p['brow_in'])), p['brow_asym']
    for side in (-1, 1):
        s.ellipsoid(hd, dk, (side * 0.045, 0.022, 0.102), (0.034, 0.021, 0.03), op=SUB, k=0.012)
    # the brow: one hard ridge across the face, each half slanting down to the nose (brow_in < 0 lower still, > 0 lifting)
    brow = []
    for side in (-1, 1):
        u = bu + (ba if side < 0 else -ba)
        yin = 0.043 + 0.008 * u + 0.011 * bi
        yout = 0.064 + 0.007 * u - 0.004 * bi
        a, b_, c_ = vec(side * 0.002, yin, 0.117), vec(side * 0.055, (yin + yout) / 2 + 0.002, 0.106), vec(side * 0.092, yout, 0.058)
        s.rcone(hd, sk, a, b_, 0.016, 0.017, k=0.012)
        s.rcone(hd, sk, b_, c_, 0.017, 0.011, k=0.012)
        s.ellipsoid(hd, sk, (side * 0.04, (yin + yout) / 2 + 0.03, 0.074), (0.055, 0.034, 0.04), k=0.035)       # (the forehead runs down into it: only its under edge is hard)
        brow.append((a, b_, c_))
    # the bags under the eyes
    for side in (-1, 1):
        s.rcone(hd, sk, (side * 0.02, -0.002, 0.108), (side * 0.072, 0.004, 0.086), 0.0085, 0.007, k=0.012)
        s.capsule(hd, dk, (side * 0.02, -0.013, 0.113), (side * 0.07, -0.008, 0.093), 0.0032, op=SUB, k=0.006)
    # the nose: big, blunt, hanging low
    s.rcone(hd, sk, (0, 0.03, 0.108), (0, -0.034, 0.15), 0.016, 0.025, k=0.02)
    s.ellipsoid(hd, sk, (0, -0.046, 0.153), (0.03, 0.026, 0.028), k=0.014)
    for side in (-1, 1):
        s.sphere(hd, sk, (side * 0.027, -0.046, 0.132), 0.017, k=0.012)
        s.sphere(hd, dk, (side * 0.014, -0.064, 0.148), 0.007, op=SUB, k=0.005)
    fz = lambda x, y: front_z((mid, low), x, y)
    # the folds from the nose down past the mouth's corners
    for side in (-1, 1):
        pts_ = [(side * 0.04, -0.038), (side * 0.06, -0.064), (side * 0.076, -0.088), (side * 0.084, -0.108)]
        for (x0, y0), (x1, y1) in zip(pts_, pts_[1:]):
            s.capsule(hd, dk, (x0, y0, fz(x0, y0) + 0.004), (x1, y1, fz(x1, y1) + 0.004), 0.006, op=SUB, k=0.012)
    # the mouth: long, thin, straight, turned down; no lips to speak of
    my = -0.1 - jd * 0.4
    w = 0.066 * p['mouth_wide']
    pts = mouth_curve(my, w, -0.34 + 0.42 * sm, max(mo, 0.0035), up=0.3, skew=p['sneer'] * 0.9, n=12, flat=0.5)
    mouth(s, hd, fz, pts, dk, lip_r=0.0038, lip_k=0.01, tooth=0.011, teeth=(True, mo >= 0.012), tongue=False, upper_lip=0.5, lower_lip=1.0,
          tooth_mat='ff_tooth', inset=0.009, in_mat='ff_in')
    s.ellipsoid(hd, sk, (0, my - 0.02, fz(0, my - 0.02) - 0.004), (0.04, 0.01, 0.014), k=0.012)                           # under the lower lip
    for side in (-1, 1):
        cx, cy = side * (w + 0.004), pts[0 if side < 0 else -1][1]
        pass
    # the eyes: small, close under the brow, a pale iris, little white, one small glint
    big = min(p['eye_big'], 1.3)
    ec = [vec(-0.044, 0.021, 0.089), vec(0.044, 0.021, 0.089)]
    er = vec(0.0175, 0.0135 * big, 0.018)
    eyes3(s, 'ff', ec, er, p['gaze'], p['lids'], p['lids_low'], p['lid_tilt'] * 0.4, 'ff_iris2', ld, iris_r=0.0088, pupil=min(p['pupil'], 0.5),
          look_out=0.02, thick=0.003, shut_line=dk, shut_curve=-0.3, sink=0.3)
    if L['brow']:                   # dark brows on the ridge's edge
        for side, (a, b_, c_) in zip((-1, 1), brow):
            g = 'ff_brow_%s' % ('l' if side < 0 else 'r')
            fo = vec(0, -0.003, 0.012)
            s.rcone(g, 'ff%s_brow' % v, a + fo + vec(side * 0.008, 0, 0), b_ + fo, 0.0085 * L['brow_w'], 0.009 * L['brow_w'], k=0.004)
            s.rcone(g, 'ff%s_brow' % v, b_ + fo, c_ + fo + vec(side * -0.006, 0, 0.004), 0.009 * L['brow_w'], 0.005 * L['brow_w'], k=0.004)
    if p['glasses'] and L['glasses']:           # small round glasses, thin gold; glare: the light over one lens (-1 left, 1 right)
        g = 'ff_glasses'
        for side in (-1, 1):
            c = vec(side * 0.045, 0.018, 0.121)
            s.torus(g, 'ff_gold', c, 0.0275, 0.0022, rot=Ry(side * 8) @ Rx(90))
            s.capsule(g, 'ff_gold', c + vec(side * 0.0275, 0.003, -0.003), (side * 0.112, 0.022, -0.005), 0.002)
            if p['glare'] == side:
                with s.push(T(*c) @ Ry(side * 8)):
                    s.cyl('ff_lens', 'ff_glare', (0, 0, -0.0012), (0, 0, 0.0012), 0.0265, rnd=0.001)
        s.capsule(g, 'ff_gold', (-0.0175, 0.022, 0.124), (0.0175, 0.022, 0.124), 0.0022)
    if p['sweat'] > 0:
        sw = min(1.0, p['sweat'])
        qq = vec(0.09 + 0.012 * sw, 0.09 - 0.08 * sw, 0.06 + 0.012 * sw)
        s.sphere('ff_sweat', 'sweat', qq, 0.007)
    if L['tuft']:
        _ff_tuft(s, p, 0.172 if not ang else 0.156)


def funfrock(s, pose=None):
    """FunFrock from the chest up, the current frame's origin his chest's middle, facing +z. Returns the head's place (world).
    With hand_l / hand_r set his arms reach there (the chest's frame); left None they hang in their sleeves."""
    p = dict(FF_POSE)
    if pose:
        p.update(pose)
    bd = 'ff_body'
    sh = p['shoulders'] * 0.06
    by = p['belly'] * 0.02
    s.ellipsoid(bd, 'ff_robe', (0, -0.1 - by, 0.0), (0.3, 0.3, 0.22 + by * 1.2), k=0.05)
    for side in (-1, 1):
        s.ellipsoid(bd, 'ff_robe', (side * 0.25, 0.06 + sh, -0.01), (0.17, 0.13, 0.17), k=0.09)
    s.rcone('ff_neck', 'ff_skin', (0, 0.13, 0.0), (0, 0.26, 0.03), 0.11, 0.1)
    # the collar: dark, ragged -- a yoke over his shoulders, its points down his chest and back (painted on the robe)
    s.ellipsoid(bd, 'ff_collar', (0, 0.2 + sh, 0.0), (0.27, 0.2, 0.3), op=PAINT, k=0.004)
    for x, ln, wd in ((-0.2, 0.05, 0.05), (-0.12, 0.1, 0.055), (-0.03, 0.06, 0.05), (0.06, 0.12, 0.06), (0.16, 0.07, 0.05)):
        s.ellipsoid(bd, 'ff_collar', (x, 0.03 + sh - ln / 2, 0.2 - 1.2 * x * x), (wd, 0.04 + ln / 2, 0.05), op=PAINT, k=0.003)
    for sgn in (-1, 1):             # the sash: a shallow V
        s.box(bd, 'ff_sash', (sgn * 0.15, -0.2, 0), (0.16, 0.018, 0.4), rot=Rz(sgn * 14), rnd=0.004, op=PAINT, k=0.003)
    # the arms: the robe's wide sleeves, his big pale hands out of them
    for side, key in ((-1, 'hand_l'), (1, 'hand_r')):
        shp = vec(side * 0.34, 0.03 + sh, 0.0)
        tgt, fw, pn = p[key], p[key + '_fw'], p[key + '_palm']
        if tgt is None:             # hanging at his side, the fingers just out of the sleeve
            tgt = vec(side * 0.43, -0.42, 0.05); fw = vec(side * 0.12, -1, 0.12) if fw is None else fw; pn = vec(-side, 0, 0.2) if pn is None else pn
        fw = unit(np.asarray(tgt, float) - shp) if fw is None else fw
        pn = vec(0, -1, 0.2) if pn is None else pn
        arm3(s, 'ff_arm_' + key[-1], 'ff_hand_' + key[-1], side, shp, tgt, fw, pn, 0.27, 0.27, (0.125, 0.105, 0.075), 'ff_robe', 'ff_skin',
             curls=p[key + '_curls'], spread=p[key + '_spread'], thumb=p[key + '_thumb'], hand_size=FF_HAND, cuff='bell', cuff_mat='ff_robe_dark',
             pole=(side * 0.9, -0.5, -0.5))
    with s.push(T(*FF_HEAD) @ Sc(FF_SCALE) @ T(0, -0.12, 0) @ Ry(p['head_yaw']) @ Rx(p['head_pitch']) @ Rz(p['head_roll']) @ T(0, 0.12, 0)):
        funfrock_head(s, p)
        return s.world((0, 0, 0))


def flick(f, t=0.0):
    """FunFrock's right hand flicking, by one number: f 0 the index finger held back by the thumb (trembling with the strain: t,
    seconds), 1 flicked -- the finger out straight, the thumb thrown clear, the other fingers flung wide; in between, the snap
    (it wants only a frame or two). Settings for funfrock / funfrock_body / funfrock_hand (hand_r_curls, hand_r_thumb,
    hand_r_spread); the hand's own follow-through (the wrist's kick forward and up) is `kick`, 0..1, for whoever places the hand."""
    f = min(1.0, max(0.0, f))
    held = 1 - f
    shake = 0.035 * held * math.sin(t * 46.0) * (0.6 + 0.4 * math.sin(t * 13.0))
    snap = f * f * (3 - 2 * f)
    return dict(hand_r_curls=(lerp(0.95, -0.12, snap) + shake, lerp(0.2, 0.02, snap), lerp(0.12, -0.02, snap), lerp(0.06, -0.04, snap)),
                hand_r_thumb=lerp(1.0, 0.1, snap) + shake * 0.5, hand_r_spread=lerp(0.6, 1.0, snap), kick=snap)


def funfrock_hand(s, f=0.0, t=0.0, side=1, size=None, sleeve=0.3):
    """FunFrock's hand alone, for a shot of the flick: the palm at the current frame's origin, its fingers along +z, the palm
    facing -y (down), the wrist and the robe's sleeve running back along -z (sleeve: how much of it). f, t: flick()'s; a hand
    of side -1 is its mirror."""
    q = flick(f, t)
    size = FF_HAND if size is None else size
    hn = 'ff_hand_x'
    s.capsule(hn, 'ff_skin', (0, 0.004, -0.07 * size), (0, 0, -0.03 * size), 0.028 * size, k=0.012)
    hand3(s, hn, side, (0, 0, 0), (0, 0, 1), (0, -1, 0), q['hand_r_curls'], q['hand_r_spread'], q['hand_r_thumb'], 'ff_skin', size)
    if sleeve > 0:
        g = 'ff_sleeve_x'
        a, b = vec(0, 0.012, -0.075 * size), vec(0, 0.05, -0.075 * size - sleeve)
        s.rcone(g, 'ff_robe', b, a, 0.12 * size / FF_HAND, 0.115 * size / FF_HAND, k=0.02)
        s.rcone(g, 'ff_robe_dark', b, a + vec(0, 0, 0.03), 0.095 * size / FF_HAND, 0.1 * size / FF_HAND, op=SUB, k=0.01)
    return q


def funfrock_body(s, pose=None, chest=None):
    """FunFrock whole, after the game's body 313: the robe down to the ground, the sash round his middle, his shoes' toes under
    the hem. The current frame's origin the ground between his feet, facing +z (chest: his chest's height if not FF_CHEST --
    crouching, or hanging with the ground far below). He bends at the hips (lean, twist, tip); the skirt hangs from them
    (skirt: its hem swung aside) and the shoes kick (foot_l, foot_r). Returns the head's place (world)."""
    p = dict(FF_POSE)
    if pose:
        p.update(pose)
    cy = FF_CHEST if chest is None else chest
    hip = vec(0, cy - 0.36, 0.0)
    sx, sz = p['skirt']
    hem = vec(sx, cy - FF_CHEST + 0.05, sz)
    g = 'ff_skirt'
    s.rcone(g, 'ff_robe', hip + vec(0, 0.04, 0), lerp(hip, hem, 0.55) + vec(0, 0, 0.01), 0.27, 0.28, k=0.05)
    s.rcone(g, 'ff_robe', lerp(hip, hem, 0.55) + vec(0, 0, 0.01), hem + vec(0, 0.2, 0), 0.28, 0.3, k=0.05)
    s.ellipsoid(g, 'ff_robe', hem + vec(0, 0.13, 0), (0.33, 0.14, 0.3), k=0.08)
    s.box(g, 'ff_robe_dark', hem + vec(0, -0.3, 0), (0.6, 0.3, 0.6), rnd=0, op=SUB)                 # (the hem: cut level)
    for j in range(7):              # the skirt's folds: long ridges down it
        a = (j - 3) * 0.42
        top = hip + vec(math.sin(a) * 0.24, -0.02, math.cos(a) * 0.2); bot = hem + vec(math.sin(a) * 0.3, 0.02, math.cos(a) * 0.27)
        s.rcone(g, 'ff_robe', top, bot, 0.03, 0.05, k=0.03)
    for side, key in ((-1, 'foot_l'), (1, 'foot_r')):
        fx, fz, lift = p[key]
        a = hem + vec(side * 0.13 + fx, 0.03 + lift, 0.12 + fz)
        s.rcone('ff_shoe_' + key[-1], 'ff_shoe', a - vec(0, -0.02 - lift * 0.3, 0.14), a + vec(side * 0.02, 0, 0.14), 0.06, 0.055, k=0.02)
    with s.push(T(*hip) @ Ry(p['twist']) @ Rx(p['lean']) @ Rz(p['tip']) @ T(0, 0.36, 0)):
        return funfrock(s, p)


# ---------------------------------------------------------------- Twinsen, close
TW_POSE = dict(M.DEFAULT_POSE)
TW_POSE.update(cheeks=0.0, fear=0.0, lids=0.16, lid_tilt=6.0, cap=False, shut_curve=-0.6)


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
          look_out=0.04, thick=0.0055, shut_line='tw3_lidline', turn=12.0, sink=1.0, shut_curve=p['shut_curve'], fold='tw3_ear')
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
    """His pyjamas' cap, as the game's body has it (Citadel/CitadelPyjamas.cs; scene 0 after the dream): blue with darker stripes, a
    band round his brow, its point drooping over to one side and down behind his ear, a white pompom on its end; his pony tail
    is tucked inside it (none shows). The head's `cap` setting puts it on in place of the pony tail."""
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
    s.torus('tw_capband', 'pj_band', (0, 0.082, -0.012), 0.119, 0.017, rot=Rx(-12))
    s.sphere('tw_pompom', 'pj_white', pts[-1] + vec(0.004, -0.03, 0.0), 0.034)


def twinsen_bust(s, pose=None, dress='jumper', arms=None):
    """Twinsen from the chest up for a close-up, the origin his chest's middle, facing +z. dress: 'jumper' (his everyday clothes,
    what he wears in the dream: a dark flecked jumper), 'pyjamas' (the blue gown and the cap), 'suit' (the racing overalls).
    arms: None, or {'l': (hand place, fingers' way, palm's way, curls, spread[, thumb]), 'r': ...} in this frame (curls: one
    number or four, index first). Returns the head's place."""
    p = dict(TW_POSE)
    if pose:
        p.update(pose)
    cloth = dict(jumper='jumper', pyjamas='pj', suit='suit')[dress]
    rib = dict(jumper='jumper_rib', pyjamas='pj_band', suit='suit_dark')[dress]
    bd = 'tw_body'
    sy = 0.0
    s.rcone(bd, cloth, (0, -0.3, 0.0), (0, -0.05, 0.0), 0.132, 0.112, k=0.04)
    s.capsule(bd, cloth, (-0.115, sy, 0), (0.115, sy, 0), 0.066, k=0.06)
    s.torus('tw_neckline', rib, (0, sy + 0.05, 0.0), 0.047, 0.019, rot=Rx(8))                      # the neckline: a ribbed band, lower in front
    if dress == 'jumper':           # the knit's flecks
        rng = np.random.RandomState(4)
        for j in range(170):
            a, y = rng.uniform(0, 2 * math.pi), rng.uniform(-0.3, 0.06)
            r = 0.132 - 0.02 * (y + 0.3) / 0.25 if y < -0.05 else 0.115
            wx = 1.0 if y < -0.06 else 1.6
            s.sphere(bd, 'jumper_fleck', (math.sin(a) * r * wx, y, math.cos(a) * r * (1.0 if y < -0.06 else 0.62)), 0.0075, op=PAINT, k=0.002)
    if dress == 'pyjamas':
        p['cap'] = True
        for j in range(-4, 5):
            s.box(bd, 'pj_stripe', (j * 0.038, 0, 0), (0.0035, 0.5, 0.3), rnd=0, op=PAINT, k=0.002)
        for j in range(2):
            s.sphere(bd, 'pj_white', (0, -0.03 - j * 0.07, 0.12 + j * 0.006), 0.012, k=0.002)
    for side, key in ((-1, 'l'), (1, 'r')):
        sh = vec(side * 0.172, sy - 0.005, 0.0)
        if not arms or key not in arms:
            s.rcone('tw_arm_' + key, cloth, sh, sh + vec(side * 0.03, -0.2, 0.02), 0.058, 0.05, k=0.035)
            continue
        a = arms[key]
        arm3(s, 'tw_arm_' + key, 'tw_hand_' + key, side, sh, a[0], a[1], a[2], 0.18, 0.18, (0.06, 0.05, 0.037), cloth, 'tw3_skin', curls=a[3], spread=a[4],
             thumb=a[5] if len(a) > 5 else 0.0, cuff='snug', cuff_mat=rib, flecks='jumper_fleck' if dress == 'jumper' else None, seed=side)
    with s.push(T(0, sy + 0.04, 0.0) @ Ry(p['head_yaw']) @ Rx(p['head_pitch']) @ Rz(p['head_roll']) @ T(0, 0.205, 0.012)):
        twinsen_head(s, p)
        return s.world((0, 0, 0))


def twinsen(s, pose=None):
    """Twinsen standing in his racing overalls (models2.twinsen's body) with this file's head: the current frame's origin his feet."""
    with s.push(T(0, M.HIP_H, 0)):
        return M.twinsen(s, pose, sitting=False, head=twinsen_head)


# ready faces (each a part of a pose: only the face's settings and the head's turns)
FF_EXPR = dict(
    # all small: the stare is the face he has; the others leave it by a little
    stare=dict(),
    satisfied=dict(sneer=0.55, smile=0.2, lids=0.4),                                             # cold satisfaction: one corner of the mouth up
    contempt=dict(head_pitch=-9, gaze=(0.0, -0.75), lids=0.5, lids_low=0.2, smile=-0.25, sneer=-0.3, brow_asym=0.25),   # down his nose at something small
    low_laugh=dict(smile=0.3, sneer=0.35, mouth_open=0.035, jaw=0.5, cheeks=1.0, lids=0.42, shoulders=0.35, head_pitch=-4),
    anger=dict(brow_in=-1.0, brow_up=-0.6, lids=0.3, lids_low=0.45, mouth_open=0.03, mouth_wide=1.06, smile=-0.5, jaw=0.2, head_pitch=5),
    dread=dict(brow_in=1.0, brow_up=1.0, lids=0.05, lids_low=0.05, eye_big=1.3, pupil=0.3, mouth_open=0.06, jaw=0.8, smile=-0.3, mouth_wide=0.9,
               sweat=0.5, tuft_droop=0.5),
    flick_ready=dict(hand_r_curls=(0.9, 0.12, 0.06, 0.02), hand_r_thumb=1.0),      # (the right hand: the index finger held back by the thumb)
    flick_done=dict(hand_r_curls=(0.0, 0.12, 0.06, 0.02), hand_r_thumb=0.25),
    grip=dict(hand_l_curls=0.8, hand_l_thumb=0.7, hand_r_curls=0.8, hand_r_thumb=0.7),
)
FF_EXPR['calm'] = FF_EXPR['stare']
FF_EXPR['grin'] = FF_EXPR['satisfied']          # (the names the first design had, kept for whoever uses them)
FF_EXPR['laugh'] = FF_EXPR['low_laugh']
FF_EXPR['uneasy'] = dict(lids=0.25, brow_in=0.3, brow_up=0.3)
FF_EXPR['worried'] = dict(lids=0.15, brow_in=0.6, brow_up=0.6, mouth_open=0.02, eye_big=1.15)
FF_EXPR['alarm'] = FF_EXPR['dread']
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


# ---------------------------------------------------------------- Zoe, close
ZOE_POSE = dict(M2.ZOE_POSE)
ZOE_POSE.update(dict(
    lids=0.12, smile=0.35, cheeks=0.0, shut_curve=-0.5,
    brow_up=0.0, brow_in=0.0, brow_asym=0.0,
    cross=0.0,                      # her eyes crossed (0..1): both looking at her own nose
    oil=0.0,                        # smears of oil on her cheek, her nose and her brow (0..1: how much)
    drop=0.0, splash=0.0,           # a raindrop sitting on her nose (its size, 0..1) and its splash flying off (0..1: how far out)
    tip=0.0,                        # the body tipped to her side (degrees)
    # the hands, as FunFrock's: a place in her chest's frame (None: hanging), the fingers' way, the palm's way, the curls (one
    # number or four, index first), the thumb, the spread
    hand_l=None, hand_l_fw=None, hand_l_palm=None, hand_l_curls=0.3, hand_l_thumb=0.2, hand_l_spread=0.3,
    hand_r=None, hand_r_fw=None, hand_r_palm=None, hand_r_curls=0.3, hand_r_thumb=0.2, hand_r_spread=0.3))
ZOE_HIP = M2.ZOE_HIP
ZOE_HEAD = (0.0, 0.23, 0.012)       # her head's middle over the bust's origin (her shoulders' line)
ZOE_NOSE = (0.0, -0.04, 0.146)      # the tip of her nose in the head's frame (where a raindrop lands)


def zoe_materials(s):
    m = s.mat
    m('zo_lash', srgb(58, 32, 22), 0.1, 10)
    m('zo_fold', srgb(170, 104, 74), 0.15, 20, flags=SKIN)
    m('oil', srgb(46, 38, 38), 0.5, 40)
    m('oil_thin', srgb(128, 88, 66), 0.3, 30)
    m('zo_shirt', srgb(232, 222, 198), 0.12, 12)
    m('zo_shirt_dark', srgb(180, 168, 142), 0.1, 10)
    m('zo_dung', srgb(66, 98, 148), 0.1, 12)
    m('zo_dung_dark', srgb(40, 62, 104), 0.1, 12)
    m('zo_boot', srgb(104, 66, 40), 0.3, 26)
    m('zo_scarf', srgb(196, 46, 82), 0.2, 20)


def zoe_head(s, p=None):
    """Zoe's head for close-ups (its middle at the origin, facing +z: the frame models2's Zoe gives her head): the egg of
    Twinsen's family, smaller and softer in the chin; big blue eyes with lashes at their outer corners, thin arched brows, a
    little pointed nose, red lips; her blonde hair drawn up from a hairline into the knot on her crown, its tail curling back
    (hair_sway, hair_nod); blue drop earrings. p: ZOE_POSE -- the face's settings as Twinsen's (gaze, lids, lids_low, lid_tilt,
    pupil, eye_big, smile, mouth_open, mouth_wide, cheeks) and brow_up, brow_in, brow_asym, cross, oil, drop, splash."""
    q = dict(ZOE_POSE)
    if p:
        q.update(p)
    p = q
    hd = 'zo_head'
    sm, mo, mw, ch = p['smile'], p['mouth_open'], p['mouth_wide'], p['cheeks']
    jd = mo * 0.022
    s.capsule(hd, 'zoe_skin', (0, -0.225, -0.02), (0, -0.12, -0.01), 0.031, k=0.02)               # the neck
    top = (vec(0, 0.01, 0.0), vec(0.103, 0.148, 0.112))
    low = (vec(0, -0.05 - jd * 0.5, 0.01), vec(0.104, 0.098 + jd * 0.5, 0.108))
    s.ellipsoid(hd, 'zoe_skin', top[0], top[1], k=0.03)                                           # the egg
    s.ellipsoid(hd, 'zoe_skin', low[0], low[1], k=0.05)                                           # cheeks and jaw
    s.sphere(hd, 'zoe_skin', (0, -0.122 - jd, 0.052), 0.027, k=0.045)                             # a small chin
    for side in (-1, 1):
        s.sphere(hd, 'zoe_skin', (side * (0.058 + 0.005 * ch), -0.058 + 0.014 * ch, 0.072), 0.026 + 0.008 * ch, k=0.03)   # the cheeks
        s.ellipsoid(hd, 'zoe_skin', (side * 0.106, -0.02, -0.012), (0.018, 0.036, 0.027), k=0.008)                          # her ears
    s.ellipsoid(hd, 'zoe_skin', (0, -0.03, 0.118), (0.018, 0.02, 0.026), rot=Rx(-25), k=0.012)    # the nose: little and pointed
    s.sphere(hd, 'zoe_skin', (0, -0.04, 0.134), 0.012, k=0.01)
    # her hair on her head: drawn up and back from a hairline to the knot
    s.ellipsoid(hd, 'blonde', (0, 0.082, -0.052), (0.116, 0.105, 0.125), op=PAINT, k=0.004)
    for j in range(-2, 3):
        s.box(hd, 'blonde_dark', (j * 0.026, 0.19, -0.075), (0.0016, 0.1, 0.12), rot=Rz(-j * 7.0), rnd=0, op=PAINT, k=0.0015)
    for side in (-1, 1):
        s.ellipsoid(hd, 'skin_dark', (side * 0.123, -0.018, -0.006), (0.011, 0.021, 0.015), op=SUB, k=0.008)
        er_ = 'zo_earring_' + ('l' if side < 0 else 'r')
        s.capsule(er_, 'silver', (side * 0.112, -0.055, -0.006), (side * 0.113, -0.07, -0.006), 0.003)
        s.ellipsoid(er_, 'earring', (side * 0.114, -0.085, -0.006), (0.009, 0.014, 0.006))
    # oil: smears across her cheek, the side of her nose, her brow
    oil = p['oil']
    if oil > 0:
        for c, r, a, mt in (((0.064, -0.046, 0.086), (0.034, 0.015, 0.03), 22, 'oil_thin'), ((0.068, -0.044, 0.086), (0.022, 0.008, 0.03), 22, 'oil'),
                            ((0.04, -0.066, 0.09), (0.01, 0.006, 0.03), 22, 'oil'),            # a wipe across her cheek
                            ((0.0, -0.008, 0.12), (0.024, 0.0075, 0.03), -14, 'oil'),           # a smear over the bridge of her nose
                            ((-0.036, 0.112, 0.08), (0.03, 0.007, 0.04), -10, 'oil_thin')):     # the back of a hand across her brow
            s.ellipsoid(hd, mt, c, (r[0] * oil, r[1] * oil, r[2]), rot=Rz(a), op=PAINT, k=0.002)
    # the mouth
    fz = lambda x, y: front_z((top, low), x, y)
    my = -0.094 - jd * 0.3
    w = 0.036 * mw
    pts = mouth_curve(my, w, sm, mo * 0.06, up=0.3, n=10, flat=0.5 if mo > 0.4 else 0.7)
    mouth(s, hd, fz, pts, 'zoe_lip', lip_r=0.0082 + 0.001 * mo, lip_k=0.008, tooth=0.011, teeth=(True, False), lower_lip=1.15, upper_lip=0.95,
          tooth_w=0.85, inset=0.011)
    # the eyes: as Twinsen's, a little smaller, blue; lashes at each outer corner; thin arched brows
    big = p['eye_big']
    ec = [vec(-0.047, 0.042, 0.078), vec(0.047, 0.042, 0.078)]
    er = vec(0.042 * (0.94 + 0.06 * big), 0.054 * big, 0.042)
    eyes3(s, 'zo', ec, er, p['gaze'], p['lids'], p['lids_low'], p['lid_tilt'], 'zoe_iris', 'zoe_lid', iris_r=0.021,
          pupil=0.0 if p['pupil'] <= 0 else 0.45 * p['pupil'], look_out=0.03 + 0.62 * p['cross'], thick=0.0045, shut_line='zo_lash', turn=6.0,
          sink=0.7, shut_curve=p['shut_curve'], fold='zo_fold', line_w=0.0058)
    two = lambda v: v if isinstance(v, (tuple, list)) else (v, v)
    for k_, (side, c) in enumerate(zip((-1, 1), ec)):
        l = two(p['lids'])[k_]
        shut = l >= 0.97
        yb = er[1] * (max(-0.3, min(0.8, 1 - 2 * l)) * 0.78 if not shut else (-0.42 if p['shut_curve'] < 0 else 0.1))
        for j in range(3):
            b = c + vec(side * er[0] * (0.72 + 0.1 * j), yb - 0.006 * j, er[2] * (0.62 - 0.14 * j))
            d = unit(vec(side * (0.8 + 0.2 * j), (0.75 - 0.3 * j) * (1 - 1.5 * l if not shut else -0.5), 0.3))
            if j < 2:
                s.rcone('zo_lashes', 'zo_lash', b, b + d * (0.017 - 0.004 * j), 0.0026, 0.001)
    M2.brows(s, 'zo', ec, er, 'blonde_dark', p['brow_up'], p['brow_in'], p['brow_asym'], r=0.0045, gap=0.012, dz=-0.01, flick=0.4)
    # the raindrop on her nose, and its splash
    nose = vec(*ZOE_NOSE)
    if p['drop'] > 0:
        r = 0.0125 * p['drop']
        s.ellipsoid('zo_drop', 'sweat', nose + vec(0, 0.008, -0.002), (r * 1.1, r * 0.8, r * 1.1))
    sp = p['splash']
    if 0 < sp < 1:
        for j in range(7):
            a = j * 0.9 + 0.3
            d = unit(vec(math.cos(a) * 0.9, 0.55 + 0.35 * math.sin(j * 2.1), 0.5 + 0.4 * math.sin(a)))
            s.sphere('zo_drop', 'sweat', nose + d * (0.015 + 0.07 * sp) - vec(0, 0.04 * sp * sp, 0), 0.0048 * (1 - sp) + 0.001)
    # her hair: the knot on her crown in its band, the tail looping up and back and curling under
    with s.push(T(0, 0.135, -0.035) @ Rz(p['hair_sway']) @ Rx(-22 + p['hair_nod'])):
        s.torus('zo_band', 'blonde_dark', (0, 0.0, 0), 0.044, 0.014)
        hr = 'zo_hair'
        s.ellipsoid(hr, 'blonde', (0, 0.035, -0.012), (0.068, 0.047, 0.06), k=0.02)
        ctl = [(0, 0.045, 0.0, 0.046), (0, 0.09, 0.012, 0.05), (0, 0.12, -0.04, 0.05), (0, 0.1, -0.11, 0.046), (0, 0.04, -0.14, 0.04),
               (0, -0.01, -0.11, 0.032), (0, 0.0, -0.065, 0.024)]
        cp = M2.curve(ctl, 3)
        for sx, rr in ((0.0, 1.0), (-1.0, 0.8), (1.0, 0.8)):
            qq = []
            for n, (x, y, z, r) in enumerate(cp):
                o = math.sin(math.pi * n / (len(cp) - 1)) ** 0.6
                qq.append((sx * r * 0.62 * o, y - abs(sx) * 0.01, z, r * (rr + (1 - rr) * (1 - o))))
            M2.tube(s, hr, 'blonde', qq, k=0.012)
        for j in range(5):
            a = j * 0.6 - 1.2
            s.box(hr, 'blonde_dark', (0.014 * a, 0.08, -0.06), (0.0025, 0.2, 0.2), rot=Rz(a * 6), rnd=0, op=PAINT, k=0.002)


def _zoe_torso(s, p, dress, sy):
    """Her body from the shoulders' line (y = sy) down to her hips."""
    bd = 'zo_body'
    b = p['belly']
    cloth = 'dress' if dress == 'red' else 'zo_shirt'
    s.rcone(bd, cloth, (0, sy - 0.34, 0.0), (0, sy - 0.06, 0.0), 0.125, 0.10, k=0.05)
    s.capsule(bd, cloth, (-0.1, sy - 0.01, 0), (0.1, sy - 0.01, 0), 0.055, k=0.06)
    for side in (-1, 1):
        s.sphere(bd, cloth, (side * 0.052, sy - 0.1, 0.062), 0.058, k=0.04)
    s.ellipsoid(bd, cloth, (0, sy - 0.265, 0.05 + 0.015 * b), (0.125, 0.115, 0.085 + 0.03 * b), k=0.07)       # expecting
    if dress == 'red':
        # bare above the dress: her shoulders, her neck, the V of the neckline; the straps; the chain and its pendant
        s.box(bd, 'zoe_skin', (0, sy + 0.08, 0), (0.3, 0.075, 0.3), rnd=0, op=PAINT, k=0.006)
        s.box(bd, 'zoe_skin', (0, sy - 0.01, 0.1), (0.058, 0.058, 0.08), rot=Rz(45), rnd=0, op=PAINT, k=0.003)
        for sgn in (-1, 1):
            s.box(bd, 'dress', (sgn * 0.085, sy + 0.02, 0), (0.022, 0.06, 0.2), rnd=0, op=PAINT, k=0.004)
        s.torus(bd, 'silver', (0, sy + 0.025, 0.004), 0.058, 0.006, rot=Rx(-22), k=0.004)
        s.ellipsoid('zo_pendant', 'silver', (0, sy - 0.05, 0.085), (0.02, 0.022, 0.008), rot=Rx(-20))
        return
    # at work: dungarees over a shirt with its sleeves rolled, the neck open; a spanner in the bib's pocket; oil on both
    s.box(bd, 'zoe_skin', (0, sy + 0.035, 0.1), (0.04, 0.04, 0.08), rot=Rz(45), rnd=0, op=PAINT, k=0.003)     # the open neck
    s.torus('zo_collar', 'zo_shirt', (0, sy + 0.035, -0.006), 0.05, 0.014, rot=Rx(10))
    s.box('zo_collar', 'zo_shirt', (0, sy + 0.03, 0.2), (0.022, 0.1, 0.2), rnd=0, op=SUB)                      # (open in front)
    s.box(bd, 'zo_dung', (0, sy - 0.52, 0), (0.4, 0.3, 0.4), rnd=0, op=PAINT, k=0.004)                         # from the waist down
    s.box(bd, 'zo_dung', (0, sy - 0.15, 0.16), (0.082, 0.085, 0.16), rnd=0, op=PAINT, k=0.004)                 # the bib
    s.box(bd, 'zo_dung_dark', (0, sy - 0.15, 0.16), (0.05, 0.036, 0.16), rnd=0, op=PAINT, k=0.003)             # its pocket: a seam
    s.box(bd, 'zo_dung', (0, sy - 0.15, 0.16), (0.045, 0.031, 0.16), rnd=0, op=PAINT, k=0.003)
    for sgn in (-1, 1):
        s.box(bd, 'zo_dung', (sgn * 0.068, sy + 0.0, 0), (0.017, 0.09, 0.3), rnd=0, op=PAINT, k=0.004)          # the straps
        s.sphere('zo_button', 'ff_gold', (sgn * 0.068, sy - 0.073, 0.116), 0.011)
    s.capsule('zo_spanner', 'silver', (0.022, sy - 0.16, 0.13), (0.03, sy - 0.075, 0.128), 0.006)
    s.torus('zo_spanner', 'silver', (0.032, sy - 0.058, 0.127), 0.012, 0.005, rot=Rx(90))
    s.box('zo_spanner', 'silver', (0.034, sy - 0.04, 0.127), (0.006, 0.012, 0.02), rnd=0, op=SUB)
    o = p['oil']
    if o > 0:
        for c, r, a in (((-0.05, sy - 0.2, 0.14), (0.03, 0.012, 0.1), 20), ((0.07, sy - 0.25, 0.14), (0.02, 0.03, 0.1), -30),
                        ((-0.1, sy - 0.07, 0.1), (0.022, 0.009, 0.1), 40), ((0.02, sy - 0.33, 0.16), (0.04, 0.012, 0.1), 8)):
            s.ellipsoid(bd, 'oil', c, (r[0] * o, r[1] * o, r[2]), rot=Rz(a), op=PAINT, k=0.002)


def zoe_arm(s, side, sh, tgt, fw, pn, curls=0.25, spread=0.35, thumb=0.2, dress='red', name=None, pole=None):
    """One of Zoe's arms by itself, from a shoulder's place to a hand's (the current frame): for her hand coming into a picture
    she is not in -- on Twinsen's shoulder. Bare in the red dress; at work the shirt's sleeve rolled to the elbow, and oil on
    her knuckles' side of the forearm is left to the shot. Returns the palm's place."""
    key = name or ('l' if side < 0 else 'r')
    return arm3(s, 'zo_arm_' + key, 'zo_hand_' + key, side, sh, tgt, fw, pn, 0.195, 0.19, (0.042, 0.034, 0.028), 'zoe_skin', 'zoe_skin',
                curls=curls, spread=spread, thumb=thumb, hand_size=0.88, cuff='none', pole=pole,
                sleeve=('zo_shirt', 0.8) if dress == 'work' else None)


def _zoe_arms(s, p, dress, sy, arms):
    out = {}
    for side, key in ((-1, 'l'), (1, 'r')):
        sh = vec(side * 0.15, sy - 0.005, 0.0)
        if arms is not None:
            if key not in arms:
                s.rcone('zo_arm_' + key, 'zoe_skin', sh, sh + vec(side * 0.03, -0.2, 0.02), 0.042, 0.036, k=0.03)
                if dress == 'work':
                    s.rcone('zo_arm_' + key, 'zo_shirt', sh, sh + vec(side * 0.02, -0.13, 0.013), 0.05, 0.046, k=0.03)
                continue
            a = arms[key]
            tgt, fw, pn, curls, spread = a[:5]; thumb = a[5] if len(a) > 5 else 0.2
        else:
            hk = 'hand_' + key
            tgt, fw, pn = p[hk], p[hk + '_fw'], p[hk + '_palm']
            curls, spread, thumb = p[hk + '_curls'], p[hk + '_spread'], p[hk + '_thumb']
            if tgt is None:
                tgt = vec(side * 0.2, -0.36, 0.04); fw = vec(side * 0.1, -1, 0.1) if fw is None else fw; pn = vec(-side, 0, 0.2) if pn is None else pn
            tgt = np.asarray(tgt, float) + vec(0, sy, 0)
            fw = unit(tgt - sh) if fw is None else fw
            pn = vec(0, -1, 0.2) if pn is None else pn
        out['hand_' + key] = s.world(zoe_arm(s, side, sh, tgt, fw, pn, curls, spread, thumb, dress, pole=(side * 0.45, -0.4, -0.9)))
    return out


def zoe_bust(s, pose=None, dress='red', arms=None):
    """Zoe from the waist up for a close-up, the origin her shoulders' line's middle, facing +z. dress: 'red' (the game's long
    red dress: bare shoulders, the chain and its pendant) or 'work' (not in the game, where she mends cars in the red dress:
    blue dungarees over a cream shirt, its sleeves rolled, a spanner in the bib's pocket; with oil > 0 smears on them and on
    her face). arms: as twinsen_bust's -- {'l': (hand place, fingers' way, palm's way, curls, spread[, thumb]), 'r': ...}; an arm
    left out hangs. Returns the head's place (world)."""
    p = dict(ZOE_POSE)
    if pose:
        p.update(pose)
    _zoe_torso(s, p, dress, 0.0)
    _zoe_arms(s, p, dress, 0.0, arms or {})
    with s.push(T(0, 0.04, 0.0) @ Ry(p['head_yaw']) @ Rx(p['head_pitch']) @ Rz(p['head_roll']) @ T(0, 0.19, 0.012)):
        zoe_head(s, p)
        return s.world((0, 0, 0))


def zoe_body(s, pose=None, dress='red'):
    """Zoe whole, the origin the ground between her feet, facing +z: the red dress long to her ankles over green shoes (the
    game's body, BODY.HQR 175), or the dungarees' legs over brown boots. The pose's lean, twist and tip bend her at the hips;
    the hands as FunFrock's (hand_l / hand_r in her chest's frame, None hanging). Returns {'head', 'hand_l', 'hand_r'} (world)."""
    p = dict(ZOE_POSE)
    if pose:
        p.update(pose)
    q = dict(M.STAND_POSE); q.update({k: v for k, v in p.items() if k in M.STAND_POSE})
    out = {}
    with s.push(T(0, ZOE_HIP, 0)):
        for side, key in ((-1, 'foot_l'), (1, 'foot_r')):
            fx, fz_ = q[key]
            t = math.radians(q[key + '_turn'])
            fwd = vec(math.sin(t), 0, math.cos(t))
            heel = vec(fx, -ZOE_HIP + 0.035 + q[key + '_lift'], fz_ - 0.02)
            if dress == 'red':
                s.rcone('zo_shoe', 'zoe_shoe', heel, heel + fwd * 0.1 + vec(0, -0.004, 0), 0.035, 0.03, k=0.02)
                continue
            hipp = vec(side * 0.07, 0.0, 0.0)
            ank = heel + vec(0, 0.05, 0.01)
            knee = (hipp + ank) / 2 + vec(0, 0, 0.03 + 0.1 * q['knees'])
            lg = 'zo_leg_' + key[-1]
            s.rcone(lg, 'zo_dung', hipp, knee, 0.072, 0.058, k=0.03)
            s.rcone(lg, 'zo_dung', knee, ank, 0.058, 0.052, k=0.03)
            s.rcone(lg, 'zo_dung_dark', ank + vec(0, 0.03, 0), ank, 0.058, 0.058, k=0.004)                    # the turn-up
            s.rcone('zo_boot_' + key[-1], 'zo_boot', heel + vec(0, 0.008, 0), heel + fwd * 0.11 + vec(0, 0.002, 0), 0.043, 0.04, k=0.02)
        if dress == 'red':
            sw = p['skirt_sway']
            hem = vec(0.012 * sw, -ZOE_HIP + 0.075, 0.02 + 0.01 * sw)
            s.ccone('zo_dress', 'dress', hem, vec(0, 0.06, 0.0), 0.21, 0.125, rnd=0.03, k=0.03)
            s.torus('zo_dress', 'dress_dark', hem + vec(0, 0.012, 0), 0.19, 0.016, k=0.01)
        else:
            s.ellipsoid('zo_seat', 'zo_dung', (0, 0.0, 0.0), (0.135, 0.09, 0.115))
        sy = 0.30 + p['hunch'] * 0.025
        with s.push(T(0, 0.02, 0) @ Ry(p['twist']) @ Rx(p['lean']) @ Rz(p['tip'])):
            _zoe_torso(s, p, dress, sy)
            out.update(_zoe_arms(s, p, dress, sy, None))
            with s.push(T(0, sy + 0.04, 0.0) @ Ry(p['head_yaw']) @ Rx(p['head_pitch']) @ Rz(p['head_roll']) @ T(0, 0.19, 0.012)):
                out['head'] = s.world((0, 0, 0))
                zoe_head(s, p)
    return out


ZOE_EXPR = dict(
    calm=dict(),
    smiling=dict(smile=0.95, cheeks=0.8, lids=0.2, lids_low=0.28, mouth_open=0.16, brow_up=0.25, mouth_wide=1.1),
    sky=dict(head_pitch=-24, gaze=(0.0, 0.75), lids=0.03, brow_up=0.7, mouth_open=0.22, smile=0.05, mouth_wide=0.85, eye_big=1.06),
    drop_blink=dict(lids=1.0, shut_curve=-0.2, brow_up=-0.5, brow_in=-0.4, smile=-0.25, mouth_wide=0.8, head_pitch=-8, cheeks=0.5, drop=1.0),
    cross_eyed=dict(cross=1.0, gaze=(0.0, -0.8), lids=0.04, eye_big=1.12, brow_up=0.9, brow_in=0.5, mouth_open=0.3, mouth_wide=0.72, smile=0.0,
                    head_pitch=-6, drop=1.0),
    laugh=dict(lids=1.0, shut_curve=0.8, smile=1.0, mouth_open=0.85, cheeks=1.0, brow_up=0.5, mouth_wide=1.15, head_pitch=-10, head_roll=6),
    fond_tired=dict(lids=0.46, lids_low=0.22, lid_tilt=9, smile=0.6, cheeks=0.45, head_roll=9, head_pitch=6, brow_in=0.35, brow_up=-0.1),
    worried=dict(lid_tilt=12, brow_in=1.0, brow_up=0.5, smile=-0.55, mouth_open=0.12, lids=0.06, eye_big=1.08, mouth_wide=0.85, pupil=0.8),
    on_shoulder=dict(hand_r_curls=(0.2, 0.24, 0.28, 0.32), hand_r_spread=0.4, hand_r_thumb=0.1),      # (her hand resting on a shoulder)
)


# ---------------------------------------------------------------- the rabbibunnies: Raph and Tim
BUN_POSE = dict(M2.BUN_POSE)
BUN_POSE.update(dict(
    lids=0.12, smile=0.3, cheeks=0.0, brow_up=0.0, brow_in=0.0, brow_asym=0.0, shut_curve=-0.5,
    wind=0.0,                       # the ears streaming back in the wind of a drive (0..1); ear_flap: their flutter (degrees)
    ear_flap=0.0, tip=0.0,
    tray=True, tray_tip=0.0,        # Tim's tray on his left hand; tipped (degrees: the glasses slide at about 15)
    hand_l=None, hand_l_fw=None, hand_l_palm=None, hand_l_curls=0.3, hand_l_thumb=0.2, hand_l_spread=0.3,
    hand_r=None, hand_r_fw=None, hand_r_palm=None, hand_r_curls=0.3, hand_r_thumb=0.2, hand_r_spread=0.3))
RAPH_FUR = dict(fur='fur', light='fur_light', dark='fur_dark', iris='bun_iris')
TIM_FUR = dict(fur='tim_fur', light='tim_fur_light', dark='tim_fur_dark', iris='bun_iris')
BUN_HEAD = (0.0, 0.2, 0.02)         # a rabbibunny's head over his bust's origin (the shoulders' line)


def bunny_materials(s):
    m = s.mat
    m('tim_fur', srgb(190, 120, 66), 0.18, 14, flags=SKIN)          # (Tim: a lighter, redder brown than Raph)
    m('tim_fur_light', srgb(228, 176, 124), 0.18, 14, flags=SKIN)
    m('tim_fur_dark', srgb(120, 68, 34), 0.15, 12, flags=SKIN)
    m('tim_vest', srgb(150, 176, 168), 0.15, 14)                    # (the game's waiter: a pale grey-green waistcoat and breeches)
    m('tim_vest_dark', srgb(70, 96, 92), 0.12, 12)
    m('tim_shirt', srgb(236, 232, 214), 0.15, 14)
    m('tim_red', srgb(190, 52, 60), 0.3, 30)
    m('tray', srgb(214, 186, 110), 0.9, 70, refl=0.2)
    m('tim_glass', srgb(52, 168, 128), 0.9, 90, refl=0.15)
    m('whisker', srgb(236, 226, 206), 0.1, 10)


def bunny3_head(s, prefix, p, fur='fur', light='fur_light', dark='fur_dark', iris='bun_iris'):
    """A rabbibunny's head for a medium shot or closer (models2.bunny_head's shape and frame: the skull's middle at the origin,
    facing +z): a round skull, tufts of fur at the cheeks, the long snout with its dark nose, pale pads and whiskers, buck
    teeth, a mouth that opens on a dark inside and a tongue, big eyes with thick furry lids that shut whole, brows, long ears
    (ear_splay_l/r, ear_back, ear_droop_l/r; wind lays them back and streams them, ear_flap flutters them)."""
    hd = prefix + '_head'
    sm, ch = p['smile'], p.get('cheeks', 0.0)
    jaw = p['jaw'] + p['mouth_open'] * 0.8
    s.ellipsoid(hd, fur, (0, 0.02, -0.01), (0.092, 0.098, 0.1), k=0.03)                       # the skull
    s.ellipsoid(hd, fur, (0, 0.05, 0.045), (0.07, 0.05, 0.05), k=0.03)                         # the brow, over the eyes
    s.rcone(hd, fur, (0, -0.012, 0.03), (0, -0.022, 0.185), 0.066, 0.037, k=0.05)             # the snout
    s.ellipsoid(hd, fur, (0, -0.028, 0.208), (0.037, 0.034, 0.032), k=0.02)
    for side in (-1, 1):                                                                        # the cheeks: round, and tufts of fur off them
        s.sphere(hd, fur, (side * 0.07, -0.03 + 0.01 * ch, 0.03), 0.04 + 0.006 * ch, k=0.04)
        for j, (dy, ln) in enumerate(((0.0, 0.05), (-0.022, 0.058), (-0.044, 0.045))):
            a = vec(side * 0.085, -0.025 + dy, 0.0)
            s.rcone(hd, fur, a, a + unit(vec(side * 1.0, -0.35 - 0.25 * j, -0.5)) * ln, 0.02, 0.004, k=0.012)
    with s.push(T(0, -0.05, 0.05) @ Rx(jaw * 16) @ T(0, 0.05, -0.05)):
        s.ellipsoid(hd, light, (0, -0.058, 0.12), (0.042, 0.026, 0.085), k=0.03)              # the lower jaw, paler
        if jaw > 0.12:
            s.ellipsoid(prefix + '_tongue', 'm_tongue', (0, -0.044, 0.135), (0.022, 0.008, 0.045))
    s.ellipsoid(hd, light, (0, -0.052, 0.13), (0.048, 0.026, 0.09), op=PAINT, k=0.02)
    for side in (-1, 1):                                                                        # the pads either side of the nose
        s.sphere(hd, light, (side * 0.021, -0.036 + 0.005 * sm, 0.21 - 0.004 * sm), 0.022 + 0.003 * max(0.0, sm), k=0.012)
        for j in range(3):                                                                      # whiskers
            a = vec(side * 0.034, -0.034 - 0.006 * j, 0.205)
            s.rcone(prefix + '_whisk', 'whisker', a, a + unit(vec(side, 0.22 - 0.22 * j, -0.25)) * 0.085, 0.0022, 0.0008)
    s.ellipsoid(hd, 'bun_nose', (0, -0.006, 0.236), (0.021, 0.014, 0.013), k=0.006)
    s.sphere(hd, 'glint', (0.006, 0.003, 0.247), 0.004, op=PAINT, k=0.001)
    for side in (-1, 1):                                                                        # the mouth's line back along the snout
        sd = sm + side * p.get('smirk', 0.0)
        pts = []
        for i in range(6):
            f = i / 5.0
            pts.append((side * (0.03 + f * 0.024), -0.047 - 0.004 * math.sin(math.pi * f) + sd * 0.02 * f ** 2.2, 0.2 - f * 0.11))
        for a, b in zip(pts, pts[1:]):
            s.capsule(hd, 'mouth', a, b, 0.0032, op=PAINT, k=0.002)
        if sd > 0.15:
            cx, cy, cz = pts[-1]
            s.sphere(hd, fur, (cx * 0.98, cy + 0.004, cz + 0.002), 0.009 + 0.007 * sd, k=0.02)
    if jaw > 0.05:
        s.ellipsoid(hd, 'm_in', (0, -0.052, 0.15), (0.03, 0.006 + jaw * 0.02, 0.058), op=SUB, k=0.004)
    for side in (-1, 1):                                                                        # buck teeth
        s.box(prefix + '_teeth', 'm_tooth', (side * 0.0085, -0.058, 0.213), (0.0078, 0.013, 0.004), rot=Rx(-8), rnd=0.0025)
    big = p['eye_big']
    ec = [vec(-0.044, 0.048, 0.08), vec(0.044, 0.048, 0.08)]
    er = vec(0.041 * (0.94 + 0.06 * big), 0.05 * big, 0.036)
    eyes3(s, prefix, ec, er, p['gaze'], p['lids'], p['lids_low'], p['lid_tilt'], iris, fur, iris_r=0.0225, pupil=0.0 if p['pupil'] <= 0 else 0.5 * p['pupil'],
          look_out=0.07, thick=0.005, shut_line=dark, sink=0.6, shut_curve=p.get('shut_curve', -0.5), line_w=0.005)
    M2.brows(s, prefix, ec, er, dark, p.get('brow_up', 0.0), p.get('brow_in', 0.0), p.get('brow_asym', 0.0), r=0.0068, gap=0.008, dz=-0.004)
    wind, flap = p.get('wind', 0.0), p.get('ear_flap', 0.0)
    for side, key in ((-1, 'l'), (1, 'r')):
        splay, droop = p['ear_splay_' + key] * (1 - 0.5 * wind), p['ear_droop_' + key] + 30 * wind + flap * side
        e = prefix + '_ear_' + key
        with s.push(T(side * 0.045, 0.085, -0.035) @ Rz(-side * splay) @ Rx(-p['ear_back'] - 58 * wind - flap * 0.5)):
            s.ellipsoid(e, fur, (0, 0.085, 0), (0.036, 0.095, 0.014), k=0.012)
            s.ellipsoid(e, 'ear_in', (0, 0.085, 0.009), (0.024, 0.08, 0.008), op=PAINT, k=0.004)
            with s.push(T(0, 0.15, 0) @ Rx(droop * (-1 if wind > 0 else 1)) @ Rz(-side * droop * 0.25)):
                s.ellipsoid(e, fur, (0, 0.06, 0), (0.033, 0.085, 0.012), k=0.02)
                s.ellipsoid(e, 'ear_in', (0, 0.05, 0.008), (0.021, 0.065, 0.007), op=PAINT, k=0.004)


def raph_head(s, p=None):
    """Raph's head (the frame models2.raph gives it). p: BUN_POSE."""
    q = dict(BUN_POSE); q.update(p or {})
    bunny3_head(s, 'rp', q, **RAPH_FUR)


def tim_head(s, p=None):
    """Tim the waiter's head: a rabbibunny of a lighter, redder brown. p: BUN_POSE."""
    q = dict(BUN_POSE); q.update(p or {})
    bunny3_head(s, 'tm', q, **TIM_FUR)


def _bunny_arms(s, prefix, p, sy, arms, furs, sleeve, sh_x=0.155):
    out = {}
    for side, key in ((-1, 'l'), (1, 'r')):
        sh = vec(side * sh_x, sy - 0.01, 0.0)
        hk = 'hand_' + key
        if arms is not None and key in arms:
            a = arms[key]
            tgt, fw, pn, curls, spread = a[:5]; thumb = a[5] if len(a) > 5 else 0.2
        else:
            tgt, fw, pn = p[hk], p[hk + '_fw'], p[hk + '_palm']
            curls, spread, thumb = p[hk + '_curls'], p[hk + '_spread'], p[hk + '_thumb']
            if tgt is None:
                tgt = vec(side * 0.2, -0.37, 0.04); fw = vec(side * 0.1, -1, 0.1) if fw is None else fw; pn = vec(-side, 0, 0.2) if pn is None else pn
            tgt = np.asarray(tgt, float) + vec(0, sy, 0)
            fw = unit(tgt - sh) if fw is None else fw
            pn = vec(0, -1, 0.2) if pn is None else pn
        palm = arm3(s, prefix + '_arm_' + key, prefix + '_hand_' + key, side, sh, tgt, fw, pn, 0.2, 0.2, (0.032, 0.027, 0.023), furs['fur'], furs['dark'],
                    curls=curls, spread=spread, thumb=thumb, hand_size=0.9, cuff='none', sleeve=sleeve, pole=(side * 0.5, -0.5, -0.8))
        out[hk] = s.world(palm)
        out[hk + '_frame'] = s.M @ T(*palm)
    return out


def raph_bust(s, pose=None, arms=None):
    """Raph from the waist up (the origin his shoulders' line's middle, facing +z), as the game's body 32 and models2.raph: a
    cream T-shirt, thin furry arms. arms: as twinsen_bust's ({'l': (hand place, fingers' way, palm's way, curls, spread[,
    thumb]), 'r': ...}), or the pose's hand_l / hand_r; at the wheel, give both. Returns {'head', 'hand_l', 'hand_r'} (world)."""
    p = dict(BUN_POSE)
    p.update(dict(ear_splay_l=10.0, ear_splay_r=10.0, ear_back=14.0))
    if pose:
        p.update(pose)
    bd = 'rp_body'
    s.rcone(bd, 'tshirt', (0, -0.26, 0), (0, -0.02, 0), 0.108, 0.12, k=0.05)
    s.capsule(bd, 'tshirt', (-0.1, -0.01, 0), (0.1, -0.01, 0), 0.058, k=0.06)
    s.torus('rp_neckband', 'tshirt_dark', (0, 0.038, 0.0), 0.046, 0.012, rot=Rx(8))
    s.capsule('rp_neck', 'fur', (0, 0.0, 0.0), (0, 0.12, 0.012), 0.036)
    s.rcone('rp_shorts', 'shorts', (0, -0.34, 0), (0, -0.24, 0), 0.115, 0.112, k=0.03)
    out = _bunny_arms(s, 'rp', p, 0.0, arms, RAPH_FUR, ('tshirt', 0.5))
    with s.push(T(0, 0.04, 0.0) @ Ry(p['head_yaw']) @ Rx(p['head_pitch']) @ Rz(p['head_roll']) @ T(0, 0.16, 0.02)):
        out['head'] = s.world((0, 0, 0))
        bunny3_head(s, 'rp', p, **RAPH_FUR)
    return out


def _tim_top(s, p, sy):
    bd = 'tm_body'
    s.rcone(bd, 'tim_vest', (0, sy - 0.3, 0), (0, sy - 0.02, 0), 0.112, 0.112, k=0.05)
    s.capsule(bd, 'tim_vest', (-0.085, sy - 0.01, 0), (0.085, sy - 0.01, 0), 0.056, k=0.06)
    s.ellipsoid(bd, 'tim_vest', (0, sy - 0.2, 0.03), (0.11, 0.1, 0.1), k=0.06)                               # a little belly under the waistcoat
    s.box(bd, 'tim_vest_dark', (0, sy - 0.2, -0.3), (0.3, 0.3, 0.3), rnd=0, op=PAINT, k=0.004)                # its back: dark
    s.box(bd, 'tim_shirt', (0, sy - 0.1, 0.2), (0.034, 0.13, 0.2), rnd=0, op=PAINT, k=0.003)                  # the shirt's front
    s.box(bd, 'tim_red', (0, sy - 0.25, 0.2), (0.05, 0.02, 0.2), rnd=0, op=PAINT, k=0.003)                    # the red band at his waist
    for j in range(3):                                                                                        # red buttons either side
        for sgn in (-1, 1):
            s.sphere(bd, 'tim_red', (sgn * 0.052, sy - 0.07 - j * 0.05, 0.1), 0.009, op=PAINT, k=0.001)
    s.capsule('tm_neck', 'tim_fur', (0, sy, 0.0), (0, sy + 0.12, 0.012), 0.034)
    s.torus('tm_collar', 'tim_shirt', (0, sy + 0.04, 0.0), 0.04, 0.013, rot=Rx(8))
    for sgn in (-1, 1):                                                                                       # the bow tie
        s.rcone('tm_bow', 'tim_red', (0, sy + 0.035, 0.05), (sgn * 0.045, sy + 0.035, 0.052), 0.008, 0.022)
    s.sphere('tm_bow', 'tim_red', (0, sy + 0.035, 0.053), 0.011)


def _tim_tray(s, p, frame):
    """The tray flat on his left palm, three green glasses on it."""
    slide = max(0.0, abs(p['tray_tip']) - 12) * 0.004 * (-1 if p['tray_tip'] > 0 else 1)
    with s.push(np.linalg.inv(s.M) @ frame @ Rz(p['tray_tip']) @ Rx(p['tray_tip'] * 0.4)):
        s.cyl('tm_tray', 'tray', (0.0, 0.03, 0.02), (0.0, 0.04, 0.02), 0.125, rnd=0.004)
        for j, (x, z) in enumerate(((-0.045, 0.0), (0.04, -0.025), (0.02, 0.06))):
            s.cyl('tm_glass%d' % j, 'tim_glass', (x + slide, 0.042, z + 0.02), (x + slide, 0.105, z + 0.02), 0.021, rnd=0.004)


def tim_bust(s, pose=None, arms=None):
    """Tim from the waist up (the origin his shoulders' line's middle, facing +z): the game's waiter (BODY.HQR 40) -- a pale
    grey-green waistcoat, its back dark, a white shirt front between red buttons, a red bow tie and a red band at the waist,
    bare furry arms, the tray with its green glasses up on his left hand (tray, tray_tip; hand_l moves it). Returns {'head',
    'hand_l', 'hand_r'} (world)."""
    p = dict(BUN_POSE)
    if pose:
        p.update(pose)
    return _tim(s, p, 0.0, arms)


def _tim(s, p, sy, arms):
    _tim_top(s, p, sy)
    if p['tray'] and p['hand_l'] is None and not (arms and 'l' in arms):
        p = dict(p, hand_l=vec(-0.27, -0.1, 0.16), hand_l_fw=vec(-0.2, 0.0, 1.0), hand_l_palm=vec(0, 1, 0), hand_l_curls=0.12, hand_l_spread=0.9,
                 hand_l_thumb=0.0)
    out = _bunny_arms(s, 'tm', p, sy, arms, TIM_FUR, None, sh_x=0.14)
    if p['tray']:
        _tim_tray(s, p, out['hand_l_frame'])
    with s.push(T(0, sy + 0.04, 0.0) @ Ry(p['head_yaw']) @ Rx(p['head_pitch']) @ Rz(p['head_roll']) @ T(0, 0.16, 0.02)):
        out['head'] = s.world((0, 0, 0))
        bunny3_head(s, 'tm', p, **TIM_FUR)
    return out


TIM_HIP = 0.62


def tim_body(s, pose=None):
    """Tim whole, the origin the ground between his feet, facing +z: breeches to the knee, thin furry shins, long bare feet."""
    p = dict(BUN_POSE)
    if pose:
        p.update(pose)
    q = dict(M.STAND_POSE); q.update({k: v for k, v in p.items() if k in M.STAND_POSE})
    with s.push(T(0, TIM_HIP, 0)):
        s.ellipsoid('tm_seat', 'tim_vest', (0, 0.0, 0), (0.115, 0.08, 0.105))
        for side, key in ((-1, 'foot_l'), (1, 'foot_r')):
            fx, fz_ = q[key]
            t = math.radians(q[key + '_turn'] * 2)
            fwd = vec(math.sin(t), 0, math.cos(t))
            ank = vec(fx * 0.8, -TIM_HIP + 0.05 + q[key + '_lift'], fz_ - 0.02)
            hipp = vec(side * 0.06, 0.0, 0.0)
            knee = (hipp + ank) / 2 + vec(0, 0.02, 0.025)
            lg = 'tm_leg_' + key[-1]
            s.rcone(lg, 'tim_vest', hipp, knee, 0.062, 0.05, k=0.03)
            s.rcone(lg, 'tim_fur', knee + vec(0, 0.01, 0), ank, 0.03, 0.022, k=0.01)
            s.rcone(lg, 'tim_fur', ank + vec(0, -0.025, -0.02), ank + fwd * 0.17 + vec(0, -0.035, 0), 0.026, 0.02, k=0.02)   # the long foot
        with s.push(T(0, 0.02, 0) @ Ry(p['twist']) @ Rx(p['lean']) @ Rz(p['tip'])):
            return _tim(s, p, 0.3 + p['hunch'] * 0.025, None)


BUN_EXPR = dict(
    calm=dict(),
    driving=dict(wind=1.0, smile=1.0, cheeks=0.8, mouth_open=0.6, jaw=0.8, lids=0.26, lids_low=0.3, brow_in=-0.25, brow_up=0.3, lean=14),      # Raph flat out: a grin into the wind
    puzzled=dict(head_roll=10, brow_asym=0.8, brow_up=0.4, lids=(0.3, 0.05), smile=-0.3, mouth_open=0.12, ear_droop_l=55, ear_splay_l=30,
                 ear_splay_r=6),
    blink=dict(lids=1.0),
)
