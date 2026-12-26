"""The models of ferry films 2 and 3 ("The Sandwich", film4.py; "The Car Alarm", film5.py), built from rounded solids
(scenelib) as film 1's are: a herring gull that can stand, sidle, stretch its neck, open its wings and fly, with a beak
that holds things -- one model, every gull of the flock a pose of it; the sandwich, whole and bitten; the lamps of
Twinsen's car for its alarm, and his key fob. Twinsen himself is models.py's, in his green overalls; his head comes
through `head` below.

Units as film 1's: a game unit / 1000 (Twinsen stands about 1.2 tall). A gull's own frame: its feet at the origin, y up,
facing +z; it stands 0.3 high, and is drawn bigger than life (`size`) so that it reads at 320x200."""
import math
import os
import numpy as np
from scenelib import *
import models as M
import models2 as M2
try:
    import models3 as M3       # the close-up heads (the dream films'), when the tree has them
except ImportError:
    M3 = None
HEAD3 = M3 is not None and os.environ.get('FERRYFILM_HEAD', '3') == '3'


def materials(s):
    m = s.mat
    M2.materials(s)
    if M3 is not None:
        M3.materials(s)
    if HEAD3 and 'skin' in s.mat_ids:        # under the sea's sun the close-ups' tan is orange: the head a step toward film 1's skin, his hands the same
        for nm, c in (('tw3_skin', srgb(212, 143, 94)), ('tw3_lid', srgb(200, 131, 85))):
            i = s.mat_ids[nm]
            s.mats[i] = (c[0], c[1], c[2]) + tuple(s.mats[i][3:])
        s.mats[s.mat_ids['skin']] = s.mats[s.mat_ids['tw3_skin']]
    # the gull
    m('gull_white', srgb(244, 243, 236), 0.12, 12, flags=SKIN)
    m('gull_grey', srgb(146, 158, 174), 0.2, 18)
    m('gull_grey2', srgb(160, 171, 186), 0.2, 18)
    m('gull_grey3', srgb(172, 182, 196), 0.2, 18)
    m('gull_ring', srgb(236, 150, 36), 0.4, 30)
    m('gull_black', srgb(24, 24, 30), 0.25, 20)
    m('gull_beak', srgb(244, 190, 40), 0.5, 40)
    m('gull_spot', srgb(214, 36, 28), 0.5, 40)
    m('gull_leg', srgb(236, 150, 132), 0.3, 24, flags=SKIN)
    m('gull_iris', srgb(250, 222, 80), 0.9, 140)
    # the sandwich
    m('bread', srgb(232, 190, 124), 0.08, 10)
    m('crust', srgb(170, 106, 46), 0.1, 12)
    m('crumb', srgb(250, 236, 196), 0.05, 8)
    m('lettuce', srgb(104, 196, 56), 0.35, 30)
    m('tomato', srgb(226, 44, 34), 0.5, 40)
    m('cheese', srgb(252, 204, 44), 0.35, 30)
    m('ham', srgb(240, 140, 150), 0.3, 24)
    # the car's lamps, the key fob
    m('lamp_rim', srgb(150, 150, 146), 0.8, 60, refl=0.2)
    m('amber_off', srgb(150, 84, 16), 0.7, 60)
    m('amber_on', (9.0, 4.2, 0.5), 0, 1, flags=GLOW)
    m('head_off', srgb(196, 198, 186), 0.9, 90, refl=0.2)
    m('head_on', (9.0, 8.2, 5.4), 0, 1, flags=GLOW)
    m('fob', srgb(34, 34, 40), 0.5, 40)
    m('fob_btn', srgb(230, 40, 34), 0.6, 50)


# ---------------------------------------------------------------- Twinsen
def head(s, p):
    """Twinsen's head (models.twinsen's frame for it). The one place to change when the FACES lane's is there."""
    wink = p.get('wink', 0.0) > 0.5      # one eye open, the other shut
    if HEAD3:
        return head3(s, p, wink)
    if wink:
        p = dict(p, lids=min(p['lids'], 0.12), lids_low=0.0)
    M2.twinsen_head(s, p)
    if wink:
        big = p['eye_big']
        s.ellipsoid('tw_wink', 'lid', (0.051, 0.05, 0.09), vec(0.047 * (0.94 + 0.06 * big), 0.062 * big, 0.046) * 1.07 + 0.0035)
        s.box('tw_wink', 'lid_edge', (0.051, 0.044, 0.14), (0.05, 0.003, 0.02), rnd=0.002, op=PAINT, k=0.002)
    puff = p.get('puff', 0.0)        # a mouthful: his cheeks out (-1 the one at his -x, 1 the other, 0 none; `chew` both)
    chew = p.get('chew', 0.0)
    for side in (-1, 1):
        a = chew + max(0.0, side * puff)
        if a > 0.02:
            s.sphere('tw_head', 'skin', (side * 0.07, -0.075, 0.075), 0.03 + 0.022 * a, k=0.03)


def head3(s, p, wink):
    """The same through models3's head (the films' own Twinsen: wide-set eyes, thick lids that do the brows' work): the brows'
    settings go into the lids' slant and the eyes' size, a smile pushes the cheeks up."""
    q = dict(p)
    q['lid_tilt'] = max(-22.0, min(22.0, p['lid_tilt'] + 5.0 * p.get('brow_in', 0.0)))
    q['eye_big'] = p['eye_big'] + 0.05 * max(0.0, p.get('brow_up', 0.0))
    q['cheeks'] = max(0.0, min(1.0, p['smile'])) * (1 - 0.5 * p['mouth_open'])
    q['shut_curve'] = 0.5 if p['smile'] > 0.3 else -0.6
    asym = p.get('brow_asym', 0.0)
    lids = max(0.0, p['lids'])
    q['lids'] = (min(1.0, lids + 0.16 * max(0.0, asym)), max(0.0, lids - 0.1 * max(0.0, asym)))        # one brow up: that eye wider
    if wink:
        q['lids'] = (1.0, 0.12); q['lids_low'] = 0.0
    M3.twinsen_head(s, q)
    puff, chew = p.get('puff', 0.0), p.get('chew', 0.0)
    for side in (-1, 1):
        a = chew + max(0.0, side * puff)
        if a > 0.02:
            s.sphere('tw_head', 'tw3_skin', (side * 0.07, -0.075, 0.075), 0.03 + 0.022 * a, k=0.03)


def twinsen(s, pose, sitting=True, hip=None):
    """Twinsen in the current frame: sitting (his seat at the origin, his legs hanging in front of him: with leg_l and
    leg_r near 90 they lie along the floor), or standing (the origin at his feet; hip how high his hips are: lower than
    models.HIP_H and his knees bend)."""
    if sitting:
        return M.twinsen(s, pose, sitting=True, head=head)
    hip = M.HIP_H if hip is None else hip
    p = dict(pose)
    drop = M.HIP_H - hip
    p['foot_l_lift'] = p.get('foot_l_lift', 0.0) + drop
    p['foot_r_lift'] = p.get('foot_r_lift', 0.0) + drop
    with s.push(T(0, hip, 0)):
        return M.twinsen(s, p, sitting=False, head=head)


# ---------------------------------------------------------------- the gull
GULL = dict(
    pitch=14.0, crouch=0.0,                      # the body: its breast up (degrees), sunk on its legs (0..1)
    neck=0.45, neck_fwd=8.0, neck_side=0.0,      # the neck: how far out (0 tucked .. 1 long), leant forward / to its +x (degrees)
    head_yaw=0.0, head_pitch=0.0, head_roll=0.0,  # the head (degrees: + yaw toward +x, + pitch down)
    beak=0.0,                                    # open, 0..1
    gaze=(0.0, 0.0), lids=0.0, lid_tilt=0.0, pupil=1.0,
    wing_l=0.0, wing_r=0.0,                      # each wing: 0 folded .. 1 spread
    flap_l=0.0, flap_r=0.0,                      # ... raised (+) or lowered (degrees)
    tip_l=0.0, tip_r=0.0,                        # ... its outer half bent further (degrees)
    foot_l=(-0.036, 0.0), foot_r=(0.036, 0.0), lift_l=0.0, lift_r=0.0, legs=1.0,      # the feet (x, z), lifted; legs 0: tucked up, flying
    tail=0.0, tail_fan=0.0,                      # the tail swung aside (degrees), fanned (0..1)
)


def _span(d, c=(0.0, 0.0, 1.0)):
    """A rotation whose x lies along d, whose z is as near c as it can be, its y up."""
    d = unit(d)
    c = np.asarray(c, float) - d * np.dot(c, d)
    c = unit(c)
    n = np.cross(c, d)
    if n[1] < 0:
        n = -n
    m = np.eye(4); m[:3, 0] = d; m[:3, 1] = n; m[:3, 2] = c
    return m, n


def gull(s, name, pose=None):
    """A herring gull in the current frame (its feet at the origin, facing +z): white, a grey back and wings with black
    tips, a yellow beak with the red spot, pink legs, a pale eye. `name` its groups' prefix (one a gull). Returns the
    places (world) of its head and of its beak's grip (a matrix: z out along the beak, y up, no scale)."""
    p = dict(GULL)
    if pose:
        p.update(pose)
    w, g = name + '_body', 'gull_white'
    cy = 0.155 - 0.05 * p['crouch']
    B = T(0, cy, 0) @ Rx(-p['pitch'])
    out = {}
    with s.push(B):
        s.ellipsoid(w, g, (0, 0, 0), (0.076, 0.07, 0.122))
        s.sphere(w, g, (0, -0.004, 0.062), 0.067, k=0.03)                           # the breast
        s.rcone(w, g, (0, 0.004, -0.07), (0, 0.024, -0.2), 0.052, 0.02, k=0.04)      # the rump
        # the neck and head: the neck upright in the gull's own frame whatever the body's pitch
        nb = vec(0, 0.036, 0.082)
        ln = 0.055 + 0.1 * p['neck']
        nd = (Rx(p['pitch']) @ Rz(-p['neck_side']) @ Rx(p['neck_fwd']) @ np.array([0, 1.0, 0, 0]))[:3]
        hc = nb + nd * ln
        thin = 1.0 / math.sqrt(max(1.0, ln / 0.14))       # (stretched, it thins)
        s.rcone(w, g, nb, hc, 0.045 * thin, 0.037 * thin, k=0.035)
        # the grey back, painted over the white
        s.ellipsoid(w, 'gull_grey', (0, 0.062, -0.035), (0.066, 0.05, 0.12), op=PAINT, k=0.012)
        # the tail: a short white fan
        with s.push(T(0, 0.022, -0.19) @ Ry(p['tail'])):
            s.ellipsoid(name + '_tail', g, (0, 0, -0.035), (0.036 + 0.03 * p['tail_fan'], 0.007, 0.055))
        Hm = T(*hc) @ Rx(p['pitch']) @ Ry(p['head_yaw']) @ Rx(p['head_pitch']) @ Rz(p['head_roll'])
        with s.push(Hm):
            h = name + '_head'
            s.ellipsoid(h, g, (0, 0, 0.008), (0.05, 0.047, 0.056))
            out['head'] = s.world((0, 0, 0))
            bk = name + '_beak'
            s.rcone(bk, 'gull_beak', (0, -0.004, 0.05), (0, -0.012, 0.132), 0.017, 0.0075)
            s.sphere(bk, 'gull_beak', (0, -0.0185, 0.134), 0.0078, k=0.006)          # the hook
            with s.push(T(0, -0.012, 0.045) @ Rx(26 * p['beak'])):
                lo = name + '_jaw'
                s.rcone(lo, 'gull_beak', (0, -0.01, 0.008), (0, -0.012, 0.082), 0.011, 0.006)
                s.sphere(lo, 'gull_spot', (0, -0.014, 0.068), 0.009, op=PAINT, k=0.003)
            # the eyes: on the sides of its head and looking out of them, as a bird's do (looking ahead only, an eye seen from
            # the side was a blank white ball), an orange ring of skin round each
            ec = [vec(-0.033, 0.013, 0.034), vec(0.033, 0.013, 0.034)]
            for c in ec:
                s.sphere(h, 'gull_ring', c, 0.0225, op=PAINT, k=0.0015)
            M2.eyes(s, name, ec, vec(0.0165, 0.0195, 0.016), p['gaze'], p['lids'], 0.0, p['lid_tilt'], 1.25 * p['pupil'],
                    'gull_iris', 'gull_white', iris_r=0.0122, look_out=-0.8)
            grip = s.M @ T(0, -0.018 - 0.008 * p['beak'], 0.118)
            for c in range(3):
                grip[:3, c] = unit(grip[:3, c])
            out['beak'] = grip
        # the wings
        for side, key in ((-1, 'l'), (1, 'r')):
            op = p['wing_' + key]
            wg = name + '_wing_' + key
            if op < 0.06:       # folded: along its flank, the black tip out over the tail
                s.ellipsoid(wg, 'gull_grey', (side * 0.066, 0.022, -0.04), (0.03, 0.052, 0.132), rot=Ry(side * -5))
                # its feathers, lying over one another: the coverts' rows, paler toward the shoulder; the long ones' white ends
                s.ellipsoid(wg, 'gull_grey2', (side * 0.071, 0.03, -0.012), (0.029, 0.042, 0.092), rot=Ry(side * -5))
                s.ellipsoid(wg, 'gull_grey3', (side * 0.074, 0.036, 0.012), (0.027, 0.031, 0.056), rot=Ry(side * -5))
                s.ellipsoid(wg, 'gull_white', (side * 0.07, -0.012, -0.12), (0.03, 0.02, 0.05), rot=Rx(-18), op=PAINT, k=0.003)
                s.rcone(wg, 'gull_black', (side * 0.052, 0.022, -0.13), (side * 0.016, 0.034, -0.275), 0.024, 0.008, k=0.01)
                s.rcone(wg, 'gull_black', (side * 0.058, 0.008, -0.12), (side * 0.03, 0.016, -0.235), 0.02, 0.007, k=0.004)
                for j in range(3):
                    s.sphere(wg, 'gull_white', (side * (0.04 - 0.012 * j), 0.047 - 0.003 * j, -0.185 - 0.032 * j), 0.007, op=PAINT, k=0.002)
                continue
            fl, tip = math.radians(p['flap_' + key]), math.radians(p['flap_' + key] + p['tip_' + key])
            sw = math.radians((1 - op) * 62)
            sw2 = sw + math.radians((1 - op) * 30 + 10)
            sh = vec(side * 0.058, 0.036, 0.045)
            d1 = vec(side * math.cos(fl) * math.cos(sw), math.sin(fl), -math.cos(fl) * math.sin(sw))
            d2 = vec(side * math.cos(tip) * math.cos(sw2), math.sin(tip), -math.cos(tip) * math.sin(sw2))
            L1, L2 = 0.17 * (0.55 + 0.45 * op), 0.28 * (0.4 + 0.6 * op)
            el = sh + d1 * L1
            r1, n1 = _span(d1)
            r2, n2 = _span(d2)
            c1, c2 = sh + d1 * L1 * 0.5, el + d2 * L2 * 0.5
            s.ellipsoid(wg, 'gull_grey', c1, (L1 * 0.5 + 0.03, 0.012, 0.074), rot=r1)
            s.ellipsoid(wg, 'gull_grey', c2, (L2 * 0.5 + 0.02, 0.009, 0.058), rot=r2, k=0.02)
            # a wing, not a board: the arm along its leading edge, thick at the shoulder; the flight feathers one by one along
            # its trailing edge -- the inner ones square behind it, the outer ones fanned to the tip -- and the coverts' edge over them
            f1, f2 = r1[:3, 2], r2[:3, 2]                  # (each half's forward)
            s.rcone(wg, 'gull_grey', sh + f1 * 0.03, el + f1 * 0.036, 0.021, 0.015, k=0.03)
            s.rcone(wg, 'gull_grey', el + f2 * 0.036, el + d2 * L2 * 0.8 + f2 * 0.02, 0.015, 0.006, k=0.03)
            for j in range(4):
                q = sh + d1 * L1 * (0.2 + 0.26 * j) - f1 * 0.062
                s.ellipsoid(wg, 'gull_grey', q, (0.026, 0.0055, 0.034), rot=r1, k=0.003)
            for j in range(6):
                w = j / 5.0
                dirn = unit(-f2 * (1 - 0.9 * w) + d2 * (0.15 + 1.1 * w))
                q = el + d2 * L2 * (0.12 + 0.72 * w) - f2 * 0.03 * (1 - w) + dirn * 0.03
                rr, _ = _span(d2 if w > 0.97 else np.cross(n2, dirn) * (1 if np.dot(np.cross(n2, dirn), d2) > 0 else -1), dirn)
                s.ellipsoid(wg, 'gull_grey', q, (0.019 - 0.004 * w, 0.0045, 0.052 + 0.012 * w), rot=rr, k=0.003)
            s.ellipsoid(wg, 'gull_grey2', c1 + n1 * 0.006 + f1 * 0.014, (L1 * 0.5 + 0.022, 0.0085, 0.046), rot=r1, k=0.004)
            s.ellipsoid(wg, 'gull_grey2', c2 + n2 * 0.004 + f2 * 0.012, (L2 * 0.42, 0.0065, 0.034), rot=r2, k=0.004)
            s.ellipsoid(wg, 'gull_white', c1 - n1 * 0.014, (L1 * 0.5 + 0.03, 0.012, 0.074), rot=r1, op=PAINT, k=0.004)      # white under
            s.ellipsoid(wg, 'gull_white', c2 - n2 * 0.011, (L2 * 0.5 + 0.02, 0.009, 0.058), rot=r2, op=PAINT, k=0.004)
            s.sphere(wg, 'gull_black', el + d2 * L2 * 1.02, L2 * 0.34, op=PAINT, k=0.01)                                # the black tip
            s.sphere(wg, 'gull_white', el + d2 * L2 * 1.0 + vec(0, 0, 0.01), L2 * 0.07, op=PAINT, k=0.004)
    # the legs: thin and pink, webbed feet
    if p['legs'] > 0.5:
        lg = name + '_legs'
        for side, key in ((-1, 'l'), (1, 'r')):
            fx, fz = p['foot_' + key]
            hip = vec(side * 0.034, cy - 0.045, -0.012)
            ank = vec(fx, 0.012 + p['lift_' + key], fz)
            knee = (hip + ank) / 2 + vec(0, 0, -0.022)
            s.capsule(lg, 'gull_leg', hip, knee, 0.0085)
            s.capsule(lg, 'gull_leg', knee, ank, 0.0075)
            s.ellipsoid(lg, 'gull_leg', ank + vec(0, -0.005, 0.024), (0.027, 0.0065, 0.038), k=0.004)
    return out


def flying(phase, glide=0.0, amp=1.0):
    """A gull's wings in flight at `phase` (turns of the beat): the wings beat down and up, their outer halves following late;
    glide 1 holds them out, a little raised."""
    a = 2 * math.pi * phase
    fl = lerp(amp * (38 * math.sin(a) + 6), 9.0, glide)
    tip = lerp(amp * (-26 * math.cos(a) - 4), -12.0, glide)
    return dict(wing_l=1.0, wing_r=1.0, flap_l=fl, flap_r=fl, tip_l=tip, tip_r=tip, legs=0.0, pitch=4.0, neck=0.2, neck_fwd=62.0)


# ---------------------------------------------------------------- the sandwich
def sandwich(s, m, bitten=0, name='sandwich'):
    """A doorstep of a sandwich, m its frame (its middle; y up through the slices): two thick slices, lettuce frilling out
    all round, tomato, a square of cheese set cornerwise, ham. bitten: how many bites are out of its +x end."""
    with s.push(m):
        g = name
        s.rbox(g, 'bread', (0, -0.026, 0), (0.074, 0.015, 0.068), R=0.022, rnd=0.008)
        s.box(g, 'crust', (0, -0.047, 0), (0.09, 0.008, 0.09), rnd=0, op=PAINT, k=0.004)
        s.rbox(g, 'ham', (0, -0.008, 0), (0.079, 0.005, 0.073), R=0.03, rnd=0.003)
        s.rbox(g, 'lettuce', (0, 0.0, 0), (0.08, 0.004, 0.074), R=0.03, rnd=0.003)
        for j in range(10):
            a = 2 * math.pi * j / 10
            s.sphere(g, 'lettuce', (0.08 * math.cos(a), 0.001 + 0.003 * math.sin(j * 2.3), 0.074 * math.sin(a)), 0.0125)
        for x in (-0.036, 0.036):
            s.cyl(g, 'tomato', (x, 0.006, 0.012), (x, 0.016, 0.012), 0.046, rnd=0.004)
        s.box(g, 'cheese', (0, 0.019, 0), (0.07, 0.004, 0.07), rot=Ry(45), rnd=0.003)
        s.rbox(g, 'bread', (0, 0.036, 0), (0.074, 0.016, 0.068), R=0.022, rnd=0.009)
        s.ellipsoid(g, 'bread', (0, 0.046, 0), (0.066, 0.017, 0.06), k=0.012)
        s.ellipsoid(g, 'crust', (0, 0.072, 0), (0.09, 0.02, 0.09), op=PAINT, k=0.008)
        if bitten >= 1:
            for z, x in ((-0.03, 0.082), (0.012, 0.09), (0.05, 0.08)):
                s.cyl(g, 'crumb', (x, -0.08, z), (x, 0.09, z), 0.03, rnd=0.002, op=SUB, k=0.003)
        if bitten >= 2:
            for z, x in ((-0.055, 0.05), (-0.02, 0.058)):
                s.cyl(g, 'crumb', (x - 0.02, -0.08, z - 0.03), (x - 0.02, 0.09, z - 0.03), 0.03, rnd=0.002, op=SUB, k=0.003)


# ---------------------------------------------------------------- the car's alarm
# its lamps, in the car's own units (the game's: the nose at +z): two headlamps on the nose, an amber lamp on each wing
HEADLAMPS = [(-205, 372, 560), (205, 372, 560)]
AMBERS = [(-330, 420, -380), (330, 420, -380), (-262, 330, 455), (262, 330, 455)]


def car_lamps(s, car_m, head=0.0, amber_l=0.0, amber_r=0.0, name='car_lamps'):
    """The car's lamps, car_m the car's frame (its mesh's matrix: the game's units). head, amber_l, amber_r: lit (0..1).
    Returns their places (world) and how bright, for the glow drawn over the picture."""
    out = []
    sc = float(np.linalg.norm(car_m[:3, 2])) * 1000.0     # (the mesh's scale: 1 when the car is its own size)
    rot = car_m.copy()
    for c in range(3):
        rot[:3, c] = unit(rot[:3, c])

    def at(q):
        return (car_m @ np.array([q[0], q[1], q[2], 1.0]))[:3]
    for j, q in enumerate(HEADLAMPS):
        c = at(q)
        with s.push(np.linalg.inv(s.M) @ T(*c) @ np.block([[rot[:3, :3], np.zeros((3, 1))], [np.zeros((1, 3)), np.ones((1, 1))]])):
            g = '%s_h%d' % (name, j)
            s.cyl(g, 'lamp_rim', (0, 0, -0.03 * sc), (0, 0, 0.012 * sc), 0.052 * sc, rnd=0.01)
            s.sphere(g, 'head_on' if head > 0.5 else 'head_off', (0, 0, 0.0), 0.047 * sc)
        out.append((c, head, (1.0, 0.93, 0.62)))
    for j, q in enumerate(AMBERS):
        lit = amber_l if q[0] < 0 else amber_r
        c = at(q)
        with s.push(np.linalg.inv(s.M) @ T(*c)):
            g = '%s_a%d' % (name, j)
            s.sphere(g, 'amber_on' if lit > 0.5 else 'amber_off', (0, 0, 0), 0.034 * sc)
        out.append((c, lit, (1.0, 0.5, 0.08)))
    return out


def key_fob(s, m, press=0.0, name='fob'):
    """The car's key fob in a hand, m its frame (z out of the fist, y up): a black lozenge, a red button, the key ring."""
    with s.push(m):
        s.rbox(name, 'fob', (0, 0, 0.02), (0.02, 0.009, 0.034), R=0.012, rnd=0.004)
        s.cyl(name, 'fob_btn', (0, 0.006 - 0.003 * press, 0.03), (0, 0.014 - 0.003 * press, 0.03), 0.009, rnd=0.002)
        s.torus(name + '_ring', 'rail', (0, 0, -0.03), 0.018, 0.0035, rot=Rz(90))
        s.capsule(name + '_ring', 'brass', (0.004, -0.004, -0.045), (0.012, -0.03, -0.075), 0.005)
