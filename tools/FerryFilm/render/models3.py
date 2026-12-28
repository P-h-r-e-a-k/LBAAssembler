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
    m('ff_skin', srgb(150, 112, 80), 0.05, 8)           # (tan-brown, matt, no wrapped light: the first game's film)
    m('ff_skin_dark', srgb(92, 62, 40), 0.03, 6)        # (the socket under the brow's edge, the shade under the jowls)
    m('ff_lid', srgb(150, 108, 74), 0.04, 8)
    m('ff_iris2', srgb(104, 62, 28), 0.6, 80)           # (brown)
    m('ff_white', srgb(176, 168, 152), 0.3, 40)         # (the eye's white: greyish)
    m('ff_line', srgb(58, 36, 24), 0, 1)                # (the mouth's line)
    m('ff_rim', srgb(196, 220, 232), 0.9, 90, refl=0.2) # (his glasses' rims: thin, pale, silvery-blue)
    m('ff_belt', srgb(30, 22, 14), 0.1, 10)
    m('ff_in', srgb(16, 7, 7), 0, 1, flags=GLOW)
    m('ff_tooth', srgb(150, 142, 120), 0.1, 12)
    m('ff_glare', (0.5, 0.72, 0.8), 0, 1, flags=GLOW)
    m('ff_glare_mid', (0.66, 0.86, 0.92), 0, 1, flags=GLOW)
    m('ff_glare_hot', (1.25, 1.3, 1.3), 0, 1, flags=GLOW)
    m('ff_brow', srgb(52, 30, 18), 0.15, 14)
    m('ff_hair', srgb(24, 15, 9), 0.03, 6)
    m('ff_hair_dark', srgb(8, 5, 3), 0.02, 6)
    m('ff_tongue', srgb(56, 24, 22), 0, 1, flags=GLOW)
    m('ff_shade', srgb(112, 78, 52), 0.03, 6)          # (the skin's darker tone in the sockets)
    m('ff_band', srgb(70, 50, 38), 0.3, 30)
    m('ff_iris', srgb(70, 96, 60), 0.9, 140)
    m('ff_robe', srgb(142, 132, 158), 0.1, 10)          # (the second game's robe: grey-mauve)
    m('ff_robe_dark', srgb(72, 62, 82), 0.1, 10)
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
          thick=0.005, shut_line=None, turn=0.0, glint=True, sink=0.0, shut_curve=-0.6, fold=None, line_w=0.0036, eye_mat='eye'):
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
        s.ellipsoid(e, eye_mat, c, rad, rot=rot)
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
    0..1.4 -- past 1 it is rolled above the elbow's far side[, a material and the hoops of it painted round the sleeve: (from, to)
    back from its end]): a short or rolled sleeve over a bare arm. Places in the current frame; the hand reaches tgt, its fingers along fw, its palm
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
        sm_, sf = sleeve[:2]
        e2 = sh + (elbow - sh) * min(sf, 0.92)
        s.sphere(grp + '_sl', sm_, sh, r_sh * 1.2, k=0.04)
        s.rcone(grp + '_sl', sm_, sh, e2, r_sh * 1.16, lerp(r_sh, r_el, min(sf, 1.0)) * 1.2, k=0.03)
        s.rcone(grp + '_sl', sm_, e2 - ua * 0.022, e2, lerp(r_sh, r_el, min(sf, 1.0)) * 1.3, lerp(r_sh, r_el, min(sf, 1.0)) * 1.3, k=0.006)   # its rolled edge
        if len(sleeve) > 2:
            for d0, d1 in sleeve[3]:
                s.cyl(grp + '_sl', sleeve[2], e2 - ua * d1, e2 - ua * d0, r_sh * 3, rnd=0, op=PAINT, k=M2.RAPH_HOOP_K)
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
    gaze=(0.0, 0.0), lids=0.3, lids_low=0.3, lid_tilt=-8.0, pupil=0.45, eye_big=1.0,
    brow_up=0.0,          # the brows and their ridge: raised (+) or pressed down (-)
    brow_in=0.0,          # the brow's inner ends: lower (-1, anger) .. lifting (+1, dread); at 0 it already slants down to the nose
    brow_asym=0.0,        # the left one up, the right down
    smile=0.0, mouth_open=0.0, mouth_wide=1.0, sneer=0.0,
    jaw=0.0,              # the jaw's drop (0..1), with the mouth's opening
    cheeks=0.0,           # the cheeks pushed up and out (a grin's)
    tuft_sway=0.0, tuft_nod=0.0,   # the tuft: swung to his side, tipped back (degrees)
    shoulders=0.0,        # the shoulders up (a laugh's heave), 0..1
    glasses=True,
    glare=0,              # the light on one lens of the glasses (-1 the left, 1 the right, 0 none): for special moments
    variant=None,         # (not used any more: there is one head)
    teeth=0.0,            # his teeth shown as a dull line in the open mouth (anger), 0..1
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
FF_SCALE = 1.35                    # the head's size: bigger on his shoulders than the game's, as the films draw heads


def _ff_tuft(s, p):
    """The topknot, as both games' bodies have it: one cone of hair, narrow at its tie, widening upward, cut off at a slant,
    leaning back; nearly black-brown; a few grooves, one loose strand."""
    dr = p['tuft_droop']
    with s.push(T(0, 0.17, -0.042) @ Rz(p['tuft_sway'] * 0.5) @ Rx(-26 - p['tuft_nod'] * 0.5 - 30 * dr)):
        s.cyl('ff_band', 'ff_band', (0, -0.006, 0), (0, 0.014, 0), 0.016, rnd=0.004)
        g = 'ff_hair'
        s.rcone(g, 'ff_hair', (0, 0.01, 0), (0, 0.1, 0), 0.011, 0.046, k=0.004)
        s.box(g, 'ff_hair', (0, 0.13, 0), (0.08, 0.034, 0.08), rot=Rx(-34), rnd=0, op=SUB)             # (the slanting cut)
        for a in (-0.5, 0.15, 0.7):
            s.box(g, 'ff_hair_dark', (0, 0.06, 0.03), (0.0016, 0.08, 0.03), rot=Ry(a * 60) @ Rz(a * 10), rnd=0, op=PAINT, k=0.001)
        s.capsule('ff_strand', 'ff_hair', (0.012, 0.02, 0.008), (0.05, 0.062, 0.02), 0.0016)


BROW_IN, BROW_OUT, BROW_TURN, BROW_RAKE = 0.027, 0.045, 12, 28     # the brow's edge: over the nose, at the temple, how the socket follows the head's turn


def funfrock_head(s, p=None, variant=None):
    """FunFrock's head at the current frame (its middle the origin, facing +z, about 0.33 tall; funfrock() puts it on his
    shoulders at FF_SCALE), as the two games have him (the first game's film CAPTURE.FLA and its body 116, the second game's
    body 313): tan-brown, matt; a smooth egg of a skull, small on top, running without a step into jowls that are the widest
    part; the forehead coming down in one dome and ending in an edge that overhangs the eyes, one line right across the face,
    a shallow V over the nose, the socket under it dark; small brown eyes close to the nose, their upper half behind that
    edge; a big blunt nose hanging low; a broad lower jaw that juts forward, the mouth one thin, very wide line above it; a
    shallow fold from the nose down each side; small round ears at the eyes' height; the topknot; the first game's glasses,
    two small lenses in thin pale rims on his nose. Nothing in his face moves far. (variant: not used any more.)"""
    q = dict(FF_POSE)
    if p:
        q.update({k: v for k, v in p.items() if k in FF_POSE})
    p = q
    sk, dk, ld = 'ff_skin', 'ff_skin_dark', 'ff_lid'
    hd = 'ff_head'
    sm = max(-1.0, min(1.0, p['smile']))
    mo = min(p['mouth_open'], 0.12) * 0.3                            # (his mouth opens a third of what is asked)
    jaw = min(1.0, p['jaw'])
    jd = jaw * 0.012 + mo * 0.4
    ch = p['cheeks']
    # the skull: an egg, small on top; the face under it wider; the jowls wider still and sagging onto the collar
    s.ellipsoid(hd, sk, (0, 0.074, -0.012), (0.089, 0.104, 0.098), k=0.05)
    s.ellipsoid(hd, sk, (0, 0.105, 0.02), (0.083, 0.072, 0.088), k=0.06)                                                   # (one convex curve from the crown to the brow)
    s.ellipsoid(hd, sk, (0, 0.062, 0.054), (0.088, 0.052, 0.072), k=0.05)                                                     # the forehead, forward over the eyes
    mid = (vec(0, -0.005, 0.02), vec(0.104, 0.085, 0.1))
    low = (vec(0, -0.092, 0.036), vec(0.125, 0.075, 0.1))
    jb = (vec(0, -0.137 - jd, 0.086), vec(0.106, 0.052, 0.098))                                                           # the lower jaw: a broad block, forward
    s.ellipsoid(hd, sk, mid[0], mid[1], k=0.05)
    s.ellipsoid(hd, sk, low[0], low[1], k=0.05)
    for side in (-1, 1):
        s.ellipsoid(hd, sk, (side * 0.086, -0.1 - jd * 0.3 + 0.004 * ch, 0.02), (0.07, 0.075, 0.085), k=0.06)            # the jowls
        s.ellipsoid(hd, dk, (side * 0.092, -0.17 - jd * 0.3, 0.0), (0.06, 0.04, 0.075), k=0.07)                           # their sag, in shade
        s.sphere(hd, sk, (side * 0.07, -0.03 + 0.004 * ch, 0.074), 0.04, k=0.06)                                           # the cheeks: heavy
        with s.push(T(side * 0.11, 0.022, -0.012) @ Ry(side * 42)):                                                        # the ears: round, standing out, at the eyes' height
            s.ellipsoid(hd, sk, (0, 0, 0), (0.017, 0.036, 0.032), k=0.006)
            s.ellipsoid(hd, dk, (side * 0.014, 0.0, 0.005), (0.006, 0.02, 0.016), op=SUB, k=0.008)
    s.ellipsoid(hd, dk, (0, -0.18 - jd, 0.03), (0.11, 0.035, 0.09), k=0.06)                                                # the fold under the chin
    s.ellipsoid(hd, sk, jb[0], jb[1], k=0.022)
    s.box(hd, sk, (0, -0.142 - jd, 0.108), (0.066, 0.04, 0.062), rnd=0.03, k=0.03)                                         # (its front face: deep and flat)
    s.ellipsoid(hd, sk, (0, -0.168 - jd, 0.055), (0.112, 0.045, 0.108), k=0.05)                                               # (the block runs back into the jowls: no notch under it)
    # the sockets: one dark band under the forehead's edge
    bu, bi, ba = p['brow_up'], max(-1.0, min(1.0, p['brow_in'])), p['brow_asym']
    # the edge the forehead ends in: straight, overhanging, a shallow V over the nose (brow_in: -1 lower, +1 lifted off the eyes)
    for side in (-1, 1):
        u = bu + (ba if side < 0 else -ba)
        # the forehead itself ends in this line: the socket is cut out of the head under it, hard along its top (the
        # brow's edge) and running out at the temple, where the head turns away behind the cut; the cheek then rolls up
        # into it, so that its lower side has no edge. (brow_in > 0, dread: the line lifts off the eyes, its inner end most)
        lift = 0.006 * u + (0.012 * bi if bi > 0 else 0.005 * bi)
        yin, yout = BROW_IN + lift + 0.003 * min(bi, 0.0) + 0.008 * max(bi, 0.0), BROW_OUT + lift
        wide = max(0.0, bi)                                          # (dread: the socket opens downward too, so that the whole eye is seen)
        with s.push(T(side * 0.002, yin, 0.0) @ Rz(side * math.degrees(math.atan2(yout - yin, 0.085)))):
            s.box(hd, 'ff_shade', (side * 0.052, -0.022 - 0.012 * wide, 0.147), (0.06, 0.022 + 0.012 * wide, 0.05), rot=Ry(side * BROW_TURN) @ Rx(BROW_RAKE * (1 - 0.7 * wide)), rnd=0.004, op=SUB, k=0.0035)
        s.sphere(hd, sk, (side * 0.062, -0.024 - 0.008 * wide, 0.068), 0.038, k=0.035)
    s.ellipsoid(hd, sk, (0, 0.016, 0.092), (0.013, 0.03, 0.02), k=0.02)                       # (the root of the nose between them)
    # the nose: big, blunt, hanging low
    s.rcone(hd, sk, (0, 0.026, 0.11), (0, -0.032, 0.15), 0.015, 0.024, k=0.02)
    s.ellipsoid(hd, sk, (0, -0.044, 0.154), (0.029, 0.025, 0.027), k=0.014)
    for side in (-1, 1):
        s.sphere(hd, sk, (side * 0.026, -0.044, 0.134), 0.016, k=0.012)
        s.sphere(hd, dk, (side * 0.013, -0.062, 0.15), 0.0065, op=SUB, k=0.005)
    fz = lambda x, y: front_z((mid, low, jb, (vec(0, -0.058, 0.094), vec(0.05, 0.036, 0.05))), x, y)
    # the fold from the nose down each side: shallow, stopping short of the mouth
    s.ellipsoid(hd, sk, (0, -0.058, 0.094), (0.05, 0.036, 0.05), k=0.012)                                                  # (the muzzle between the cheeks: the fold is where they meet)
    # the mouth: one thin, very wide, almost straight line above the jaw's block, its corners a little down (sneer: one up)
    my = -0.087 - jd * 0.3
    w = 0.086 * p['mouth_wide']
    n = 44
    gap = mo
    line_y = lambda u: my + (-0.006 + 0.008 * sm) * u * u + abs(p['sneer']) * 0.026 * max(0.0, u if p['sneer'] > 0 else -u) ** 1.5
    for i in range(n + 1):
        u = -1 + 2.0 * i / n
        x = u * w
        cu = u * u
        y = line_y(u)
        g = max(0.0, 1 - cu) ** 0.6
        hh = 0.0025 + gap * 0.5 * g
        # (each lens long, lying along the line, but not past the corner: short ones left a row of notches along the lips at 1920x1080)
        long_ = w / n * 2.2 + min(w / n * 4.4, w - abs(x))
        cy = lambda v: line_y(v) - gap * 0.3 * max(0.0, 1 - v * v) ** 0.6
        u0, u1 = max(-1.0, u - 1.0 / n), min(1.0, u + 1.0 / n)
        tilt = math.degrees(math.atan2(cy(u1) - cy(u0), (u1 - u0) * w))
        s.ellipsoid(hd, 'ff_line' if hh < 0.004 else 'ff_in', (x, y - gap * 0.3 * g, fz(x, y)), (long_, hh, 0.02 + 0.012 * min(1.0, gap * 40)), rot=Rz(tilt), op=SUB, k=0.002)
        if p['teeth'] > 0 and gap * g > 0.004 and abs(u) < 0.8 and i % 3 == 0:
            s.box('ff_teeth', 'ff_tooth', (x, y - gap * 0.1 * g - 0.001, fz(x, y) - 0.008), (w / n * 3.4, 0.0032 * p['teeth'], 0.003), rnd=0.0006)
    if gap > 0.006:                 # open: the lower lip's edge, and the tongue far back, so that it isn't a flat black slot
        s.ellipsoid(hd, sk, (0, my - gap * 0.8 - 0.006, fz(0, my - gap) - 0.002), (w * 0.62, 0.0055, 0.008), k=0.006)
        s.ellipsoid('ff_tongue', 'ff_tongue', (0, my - gap * 0.62, fz(0, my) - 0.022), (w * 0.4, gap * 0.22, 0.012))
    if abs(p['sneer']) > 0.05:      # the cheek over the lifted corner pushes up
        sd = 1 if p['sneer'] > 0 else -1
        s.sphere(hd, sk, (sd * 0.074, -0.05 + 0.01 * abs(p['sneer']), 0.078), 0.026 + 0.008 * abs(p['sneer']), k=0.035)
    # the eyes: small, close to the nose, brown, the white greyish, one small glint; their upper half behind the edge
    big = min(p['eye_big'], 1.35)
    wide = max(0.0, bi)
    ec = [vec(-0.037, 0.021, 0.094), vec(0.037, 0.021, 0.094)]
    er = vec(0.0165, lerp(0.0135 * big, 0.0175, wide), 0.016)               # (in dread: round, the white all round a small iris)
    eyes3(s, 'ff', ec, er, p['gaze'], p['lids'], p['lids_low'], p['lid_tilt'] * 0.4, 'ff_iris2', ld, iris_r=0.0085 - 0.0025 * wide, pupil=min(p['pupil'], 0.5),
          look_out=0.015, thick=0.0028, shut_line=dk, shut_curve=-0.3, sink=0.3, eye_mat='ff_white')
    # the glasses: the first game's -- two small round lenses in thin pale rims on his nose, no arms
    if p['glasses']:
        g = 'ff_glasses'
        for side in (-1, 1):
            c = vec(side * 0.037, 0.016, 0.123)
            s.torus(g, 'ff_rim', c, 0.0215, 0.0009, rot=Ry(side * 6) @ Rx(90))
            if p['glare'] == side:
                with s.push(T(*c) @ Ry(side * 6)):
                    s.cyl('ff_lens', 'ff_glare', (0, 0, -0.001), (0, 0, 0.001), 0.0205, rnd=0.0008)
                    # (seen large a lens of one flat colour is a paper disc: the light lies across it, brightest in a
                    # band off its middle, falling away to the glass's own pale blue at the rim)
                    s.ellipsoid('ff_lens', 'ff_glare_mid', (-0.002, 0.003, 0.0), (0.03, 0.0125, 0.03), rot=Rz(-32), op=PAINT, k=0.006)
                    s.ellipsoid('ff_lens', 'ff_glare_hot', (-0.004, 0.006, 0.0), (0.03, 0.0048, 0.03), rot=Rz(-32), op=PAINT, k=0.004)
        s.capsule(g, 'ff_rim', (-0.0155, 0.018, 0.1255), (0.0155, 0.018, 0.1255), 0.0009)
    if p['sweat'] > 0:
        sw = min(1.0, p['sweat'])
        s.sphere('ff_sweat', 'sweat', vec(0.088 + 0.008 * sw, 0.09 - 0.07 * sw, 0.055 + 0.012 * sw), 0.006)
    _ff_tuft(s, p)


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
    s.box(bd, 'ff_belt', (0, -0.2, 0), (0.6, 0.012, 0.5), rot=Rz(7), rnd=0.003, op=PAINT, k=0.003)      # one thin dark belt, aslant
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
    satisfied=dict(sneer=1.0, smile=0.15, lids=0.42, cheeks=0.5),                                            # cold satisfaction: one corner of the mouth up
    contempt=dict(head_pitch=-9, gaze=(0.0, -0.75), lids=0.5, lids_low=0.2, smile=-0.4, sneer=-0.4, brow_asym=0.3),    # down his nose at something small
    low_laugh=dict(smile=0.3, sneer=0.5, mouth_open=0.03, jaw=0.5, cheeks=1.0, lids=0.44, shoulders=0.35, head_pitch=-4),
    anger=dict(brow_in=-1.0, brow_up=-0.8, lids=0.3, lids_low=0.5, mouth_open=0.03, teeth=1.0, mouth_wide=1.04, smile=-0.6, jaw=0.3, head_pitch=5),
    dread=dict(brow_in=1.0, brow_up=1.0, lids=0.0, lids_low=0.0, eye_big=1.35, pupil=0.3, mouth_open=0.06, jaw=0.8, smile=-0.3, mouth_wide=0.9,
               tuft_droop=0.4),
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
    lids=0.5, smile=0.35, cheeks=0.0, shut_curve=-0.5,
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
ZOE_NOSE = (0.0, -0.031, 0.135)      # the tip of her nose in the head's frame (where a raindrop lands)


def zoe_materials(s):
    m = s.mat
    m('zo_hair', srgb(232, 164, 36), 0.25, 24)          # (the retail intro's: golden, darker in the shade)
    m('zo_hair_dark', srgb(160, 98, 20), 0.15, 20)
    m('zo_green', srgb(60, 130, 84), 0.5, 50)           # (the band round her hair's ball, her necklace)
    m('zo_lidpink', srgb(212, 96, 132), 0.02, 6)         # (her painted lids)
    m('zo_lash', srgb(58, 20, 30), 0.02, 6)
    m('zo_tooth', srgb(236, 232, 222), 0.2, 20)
    m('zo_lip', srgb(150, 28, 44), 0.4, 40)
    m('zo_suit', srgb(226, 30, 34), 0.03, 6)            # (the red one-piece suit)
    m('zo_suit_dark', srgb(150, 16, 24), 0.03, 6)
    m('oil', srgb(46, 38, 38), 0.5, 40)
    m('oil_soft', srgb(128, 104, 88), 0.1, 12, flags=SKIN)   # (a smudge: grey-brown, blending into her skin)
    m('zo_boot', srgb(150, 92, 48), 0.4, 36)            # (her brown shoes)


def zoe_head(s, p=None):
    """Zoe's head for close-ups (its middle at the origin, facing +z: the frame models2's Zoe gives her head), after the
    game's own intro film: a slim egg with a soft chin; eyes of a normal size, close together, half shut under painted pink
    lids that cover the whole eye flatly when it shuts; blue irises; no brows to speak of; a small pointed nose; a small
    dark-red mouth with thin lips; bright yellow hair smooth over her skull from a clean hairline, a ball of it on her crown
    in a green band, a short pony tail falling from the ball down behind to her neck (hair_sway, hair_nod); blue drop
    earrings. p: ZOE_POSE -- the face's settings as Twinsen's (gaze, lids, lids_low, lid_tilt, pupil, eye_big, smile,
    mouth_open, mouth_wide, cheeks) and cross, oil (one soft smudge on her cheek), drop, splash."""
    q = dict(ZOE_POSE)
    if p:
        q.update(p)
    p = q
    hd = 'zo_head'
    sm, mo, mw, ch = p['smile'], p['mouth_open'], p['mouth_wide'], p['cheeks']
    jd = mo * 0.02
    s.capsule(hd, 'zoe_skin', (0, -0.225, -0.02), (0, -0.12, -0.01), 0.028, k=0.02)               # the neck: slim
    top = (vec(0, 0.022, 0.0), vec(0.1, 0.122, 0.108))
    low = (vec(0, -0.036 - jd * 0.5, 0.012), vec(0.095, 0.074 + jd * 0.5, 0.1))            # (a SHORT face, as the intro's)
    s.ellipsoid(hd, 'zoe_skin', top[0], top[1], k=0.03)                                           # the egg
    s.ellipsoid(hd, 'zoe_skin', low[0], low[1], k=0.05)                                           # cheeks and jaw
    s.sphere(hd, 'zoe_skin', (0, -0.094 - jd, 0.05), 0.027, k=0.05)                              # a soft chin
    for side in (-1, 1):
        s.sphere(hd, 'zoe_skin', (side * (0.052 + 0.005 * ch), -0.05 + 0.012 * ch, 0.068), 0.024 + 0.007 * ch, k=0.035)   # the cheeks
        s.ellipsoid(hd, 'zoe_skin', (side * 0.094, -0.015, -0.012), (0.015, 0.032, 0.024), k=0.008)                         # her ears
    if p['oil'] > 0:                                                                              # a smudge on her cheek: soft-edged
        s.sphere(hd, 'oil_soft', (-0.062, -0.046, 0.066), 0.017 * p['oil'], k=0.035)              # (one, on the cheek the light is on)
    s.ellipsoid(hd, 'zoe_skin', (0, -0.024, 0.108), (0.013, 0.015, 0.024), rot=Rx(-25), k=0.012)  # the nose: small and pointed
    s.sphere(hd, 'zoe_skin', (0, -0.031, 0.127), 0.0085, k=0.01)
    # her hair on her head: smooth, a clean hairline
    s.ellipsoid(hd, 'zo_hair', (0, 0.125, -0.02), (0.118, 0.07, 0.14), op=PAINT, k=0.004)       # (down to just over her eyes)
    s.ellipsoid(hd, 'zo_hair', (0, 0.03, -0.09), (0.115, 0.125, 0.08), op=PAINT, k=0.004)       # (and down the back of her head)
    for side in (-1, 1):
        s.ellipsoid(hd, 'skin_dark', (side * 0.108, -0.013, -0.006), (0.008, 0.018, 0.012), op=SUB, k=0.008)
        er_ = 'zo_earring_' + ('l' if side < 0 else 'r')
        s.capsule(er_, 'silver', (side * 0.098, -0.047, -0.006), (side * 0.099, -0.06, -0.006), 0.0028)
        s.ellipsoid(er_, 'earring', (side * 0.1, -0.073, -0.006), (0.008, 0.012, 0.0055))
    # the mouth: small, dark red, thin lips
    fz = lambda x, y: front_z((top, low), x, y)
    my = -0.064 - jd * 0.3
    w = 0.027 * mw
    pts = mouth_curve(my, w, sm, mo * 0.05, up=0.3, n=8, flat=0.5 if mo > 0.4 else 0.7)
    mouth(s, hd, fz, pts, 'zo_lip', lip_r=0.0056 + 0.001 * mo, lip_k=0.006, tooth=0.009, teeth=(False, False), lower_lip=1.1, upper_lip=0.9,
          tooth_w=0.8, inset=0.01)
    mid = pts[len(pts) // 2]
    if mid[1] - mid[2] > 0.007:          # her teeth: one plain white band under the upper lip
        s.ellipsoid('zo_teeth', 'zo_tooth', (0, mid[1] - 0.002, fz(0, mid[1]) - 0.012), (w * 0.72, 0.0055, 0.006))
    # the eyes: a normal size, close together, blue, under painted pink lids
    big = p['eye_big']
    ec = [vec(-0.041, 0.03, 0.074), vec(0.041, 0.03, 0.074)]                  # (big for her face, all but touching)
    er = vec(0.04 * (0.94 + 0.06 * big), 0.046 * big, 0.036)
    eyes3(s, 'zo', ec, er, p['gaze'], p['lids'], p['lids_low'], p['lid_tilt'], 'zoe_iris', 'zo_lidpink', iris_r=0.02,
          pupil=0.0 if p['pupil'] <= 0 else 0.45 * p['pupil'], look_out=0.02 + 0.5 * p['cross'], thick=0.0036, shut_line='zo_lash', turn=4.0,
          sink=0.25, shut_curve=p['shut_curve'], line_w=0.0065)
    # the raindrop on her nose, and its splash
    nose = vec(*ZOE_NOSE)
    if p['drop'] > 0:
        r = 0.0105 * p['drop']
        s.ellipsoid('zo_drop', 'sweat', nose + vec(0, 0.007, -0.002), (r * 1.1, r * 0.8, r * 1.1))
    sp = p['splash']
    if 0 < sp < 1:
        for j in range(7):
            a = j * 0.9 + 0.3
            d = unit(vec(math.cos(a) * 0.5 + 0.9, 0.6 + 0.3 * math.sin(j * 2.1), 1.1 + 0.4 * math.sin(a)))      # (up, forward and to one side: their shadows miss her cheek)
            s.sphere('zo_drop', 'sweat', nose + d * (0.03 + 0.06 * sp) - vec(0, 0.04 * sp * sp, 0), 0.002 * (1 - sp) + 0.0006)       # (small: they cast no shadow to speak of on her cheek)
    # her hair: a ball on her crown in a green band, a short pony tail falling from it down behind to her neck
    with s.push(T(0, 0.118, -0.062) @ Rz(p['hair_sway'] * 0.4) @ Rx(-34)):
        s.torus('zo_band', 'zo_green', (0, 0.004, 0), 0.04, 0.013)
        hr = 'zo_hair'
        s.sphere(hr, 'zo_hair', (0, 0.05, -0.004), 0.058, k=0.01)
        with s.push(T(0, 0.05, -0.04) @ Rz(p['hair_sway']) @ Rx(-p['hair_nod'])):
            ctl = [(0, 0.0, 0.0, 0.016), (-0.04, 0.026, -0.008, 0.021), (-0.09, 0.016, 0.0, 0.029), (-0.122, -0.026, 0.014, 0.029),   # (out to one side and down, seen
                   (-0.132, -0.075, 0.026, 0.02), (-0.128, -0.118, 0.034, 0.005)]                                                      #  from the front; narrow, full, a point)
            M2.tube(s, hr, 'zo_hair', M2.curve(ctl, 3), k=0.012)
            for dy, dz in ((0.0, 0.92), (0.55, 0.6), (-0.55, 0.6)):                 # its grooves
                M2.tube(s, 'zo_tail_grooves', 'zo_hair_dark', M2.curve([(x, y + dy * r, z + dz * r, 0.0035) for x, y, z, r in ctl[1:5]], 3), k=0.002)
        for j in range(5):
            a = j * 0.6 - 1.2
            s.box(hr, 'zo_hair_dark', (0.016 * a, 0.0, -0.07), (0.002, 0.3, 0.12), rot=Rz(a * 5), rnd=0, op=PAINT, k=0.002)


def _zoe_torso(s, p, dress, sy):
    """Her body from the shoulders' line (y = sy) down to her hips: the red one-piece suit, short sleeves, a V at the neck,
    a green necklace; she expecting. With oil, a soft smudge on it."""
    bd = 'zo_body'
    b = p['belly']
    cloth = 'zo_suit'
    s.rcone(bd, cloth, (0, sy - 0.34, 0.0), (0, sy - 0.06, 0.0), 0.118, 0.09, k=0.05)
    s.capsule(bd, cloth, (-0.085, sy - 0.012, 0), (0.085, sy - 0.012, 0), 0.05, k=0.06)                      # slim shoulders
    for side in (-1, 1):
        s.sphere(bd, cloth, (side * 0.048, sy - 0.1, 0.058), 0.054, k=0.04)
    s.ellipsoid(bd, cloth, (0, sy - 0.265, 0.05 + 0.015 * b), (0.12, 0.115, 0.085 + 0.03 * b), k=0.07)       # expecting
    if p['oil'] > 0:
        s.sphere(bd, 'zo_suit_dark', (-0.05, sy - 0.2, 0.12), 0.028 * p['oil'], k=0.03)
    s.box(bd, 'zoe_skin', (0, sy + 0.035, 0.1), (0.05, 0.05, 0.09), rot=Rz(45), rnd=0, op=PAINT, k=0.003)    # the V of the neck
    s.torus('zo_necklace', 'zo_green', (0, sy + 0.022, 0.006), 0.05, 0.0065, rot=Rx(-24))
    s.ellipsoid('zo_necklace', 'zo_green', (0, sy - 0.03, 0.072), (0.013, 0.015, 0.007), rot=Rx(-20))


def zoe_arm(s, side, sh, tgt, fw, pn, curls=0.25, spread=0.35, thumb=0.2, dress='red', name=None, pole=None):
    """One of Zoe's arms by itself, from a shoulder's place to a hand's (the current frame): for her hand coming into a picture
    she is not in -- on Twinsen's shoulder: bare below the suit's short sleeve. Returns the palm's place."""
    key = name or ('l' if side < 0 else 'r')
    return arm3(s, 'zo_arm_' + key, 'zo_hand_' + key, side, sh, tgt, fw, pn, 0.195, 0.19, (0.036, 0.03, 0.025), 'zoe_skin', 'zoe_skin',
                curls=curls, spread=spread, thumb=thumb, hand_size=0.88, cuff='none', pole=pole,
                sleeve=('zo_suit', 0.42))


def _zoe_arms(s, p, dress, sy, arms):
    out = {}
    for side, key in ((-1, 'l'), (1, 'r')):
        sh = vec(side * 0.13, sy - 0.01, 0.0)
        if arms is not None:
            if key not in arms:
                s.rcone('zo_arm_' + key, 'zoe_skin', sh, sh + vec(side * 0.03, -0.2, 0.02), 0.036, 0.03, k=0.03)
                s.ellipsoid('zo_arm_' + key + '_sl', 'zo_suit', sh, (0.045, 0.04, 0.045), k=0.03)                   # (the sleeve: a group of its own, or it blends to orange)
                s.rcone('zo_arm_' + key + '_sl', 'zo_suit', sh, sh + vec(side * 0.015, -0.09, 0.008), 0.045, 0.041, k=0.03)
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
    """Zoe from the waist up for a close-up, the origin her shoulders' line's middle, facing +z, in the red one-piece suit the
    game's intro film gives her (dress: 'red'; 'work' is the same suit -- she mends cars in it -- and is kept for whoever asks
    for it; oil > 0 puts the smudges on). arms: as twinsen_bust's -- {'l': (hand place, fingers' way, palm's way, curls,
    spread[, thumb]), 'r': ...}; an arm left out hangs. Returns the head's place (world)."""
    p = dict(ZOE_POSE)
    if pose:
        p.update(pose)
    _zoe_torso(s, p, dress, 0.0)
    _zoe_arms(s, p, dress, 0.0, arms or {})
    with s.push(T(0, 0.04, 0.0) @ Ry(p['head_yaw']) @ Rx(p['head_pitch']) @ Rz(p['head_roll']) @ T(0, 0.19, 0.012)):
        zoe_head(s, p)
        return s.world((0, 0, 0))


def zoe_body(s, pose=None, dress='red'):
    """Zoe whole, the origin the ground between her feet, facing +z: the red suit's trousers down to brown shoes. The pose's
    lean, twist and tip bend her at the hips; the hands as FunFrock's (hand_l / hand_r in her chest's frame, None hanging).
    Returns {'head', 'hand_l', 'hand_r'} (world)."""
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
            hipp = vec(side * 0.07, 0.0, 0.0)
            ank = heel + vec(0, 0.05, 0.01)
            knee = (hipp + ank) / 2 + vec(0, 0, 0.03 + 0.1 * q['knees'])
            lg = 'zo_leg_' + key[-1]
            s.rcone(lg, 'zo_suit', hipp, knee, 0.07, 0.054, k=0.03)
            s.rcone(lg, 'zo_suit', knee, ank, 0.054, 0.044, k=0.03)
            s.rcone('zo_boot_' + key[-1], 'zo_boot', heel + vec(0, 0.008, 0), heel + fwd * 0.11 + vec(0, 0.002, 0), 0.043, 0.04, k=0.02)
        s.ellipsoid('zo_seat', 'zo_suit', (0, 0.0, 0.0), (0.13, 0.09, 0.112))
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
    smiling=dict(smile=0.7, cheeks=0.6, lids=0.5, lids_low=0.2, mouth_open=0.0, mouth_wide=1.1),                 # the fond half-smile
    sky=dict(head_pitch=-24, gaze=(0.0, 0.7), lids=0.2, mouth_open=0.25, smile=0.0, mouth_wide=0.85),
    drop_blink=dict(lids=1.0, smile=-0.1, mouth_wide=0.85, head_pitch=-6, drop=1.0),
    cross_eyed=dict(cross=0.6, gaze=(0.0, -0.6), lids=0.12, eye_big=1.08, mouth_open=0.3, mouth_wide=0.75, smile=0.0, head_pitch=-4, drop=1.0),
    laugh=dict(lids=1.0, shut_curve=0.6, smile=0.9, mouth_open=0.55, cheeks=1.0, mouth_wide=1.2, head_pitch=-8, head_roll=5),
    fond_tired=dict(lids=0.64, lids_low=0.2, lid_tilt=6, smile=0.55, cheeks=0.4, head_roll=8, head_pitch=5),
    worried=dict(lid_tilt=14, smile=-0.6, mouth_open=0.15, lids=0.3, eye_big=1.06, mouth_wide=0.85, pupil=0.8),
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
# (Raph's as the game's body 32 has them: a pinkish tan, his ears and hands a darker brown, no pink inside the ears, blue-green eyes)
RAPH_FUR = dict(fur='raph_fur', light='raph_fur_light', dark='raph_fur_dark', iris='raph_iris', ear='raph_fur_dark', ear_in='raph_ear_in')
BUN_FUR = dict(fur='fur', light='fur_light', dark='fur_dark', iris='bun_iris')            # (the films' first rabbibunny brown: the Weather Wizard's)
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
    m('whisker', srgb(236, 226, 206), 0.1, 10, flags=BARE)


def bunny3_head(s, prefix, p, fur='fur', light='fur_light', dark='fur_dark', iris='bun_iris', ear=None, ear_in='ear_in'):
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
    # (brows of another make, as models2.bunny_head takes them: the Weather Wizard's)
    M2.brows(s, prefix, ec, er, p.get('brow_mat', dark), p.get('brow_up', 0.0), p.get('brow_in', 0.0), p.get('brow_asym', 0.0),
             r=p.get('brow_r', 0.0068), gap=p.get('brow_gap', 0.008), dz=-0.004, bushy=p.get('brow_bushy', 0.0), flick=p.get('brow_flick', 0.0),
             amp=p.get('brow_amp', 1.0), top=p.get('brow_top'), amp_down=p.get('brow_amp_down'))
    wind, flap = p.get('wind', 0.0), p.get('ear_flap', 0.0)
    ear = ear or fur                                                                            # (the ears' outside: the head's fur, or a colour of their own)
    for side, key in ((-1, 'l'), (1, 'r')):
        splay, droop = p['ear_splay_' + key] * (1 - 0.5 * wind), p['ear_droop_' + key] + 30 * wind + flap * side
        e = prefix + '_ear_' + key
        with s.push(T(side * 0.045, 0.085, -0.035) @ Rz(-side * splay) @ Rx(-p['ear_back'] - 58 * wind - flap * 0.5)):
            s.ellipsoid(e, ear, (0, 0.085, 0), (0.036, 0.095, 0.014), k=0.012)
            s.ellipsoid(e, ear_in, (0, 0.085, 0.009), (0.024, 0.08, 0.008), op=PAINT, k=0.004)
            with s.push(T(0, 0.15, 0) @ Rx(droop * (-1 if wind > 0 else 1)) @ Rz(-side * droop * 0.25)):
                s.ellipsoid(e, ear, (0, 0.06, 0), (0.033, 0.085, 0.012), k=0.02)
                s.ellipsoid(e, ear_in, (0, 0.05, 0.008), (0.021, 0.065, 0.007), op=PAINT, k=0.004)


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
    sailor's T-shirt, white with navy hoops, over blue-green shorts, its sleeves to the elbows, thin furry arms. arms: as twinsen_bust's ({'l': (hand place, fingers' way, palm's way, curls, spread[,
    thumb]), 'r': ...}), or the pose's hand_l / hand_r; at the wheel, give both. Returns {'head', 'hand_l', 'hand_r'} (world)."""
    p = dict(BUN_POSE)
    p.update(dict(ear_splay_l=10.0, ear_splay_r=10.0, ear_back=14.0))
    if pose:
        p.update(pose)
    bd = 'rp_body'
    s.rcone(bd, 'tshirt', (0, -0.305, 0), (0, -0.02, 0), 0.109, 0.12, k=0.05)
    s.capsule(bd, 'tshirt', (-0.1, -0.01, 0), (0.1, -0.01, 0), 0.058, k=0.06)
    s.torus('rp_neckband', 'tshirt_dark', (0, 0.038, 0.0), 0.046, 0.012, rot=Rx(8))
    s.capsule('rp_neck', 'raph_fur', (0, 0.0, 0.0), (0, 0.12, 0.012), 0.036)
    s.rcone('rp_shorts', 'shorts', (0, -0.36, 0), (0, -0.28, 0), 0.1, 0.098, k=0.03)
    for y0, y1 in M2.RAPH_HOOPS:                 # (the shirt's hoops, where models2.raph has them: its hips are 0.3 under this origin)
        s.box(bd, 'tshirt_navy', (0, (y0 + y1) / 2 - 0.3, 0), (0.5, (y1 - y0) / 2, 0.5), rnd=0, op=PAINT, k=M2.RAPH_HOOP_K)
    out = _bunny_arms(s, 'rp', p, 0.0, arms, RAPH_FUR, ('tshirt', 0.8, 'tshirt_navy', M2.RAPH_SLEEVE_HOOPS))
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
