"""The intro film's own changes to the figures (the shared models stay as the other films have them).

zoe_torso: Zoe's body with a waist, a chest and hips of its own, and on them the round belly of a woman expecting
           (SLIM = True: without it, as she was a year ago and more -- the pictures on the wall).
zoe_body, zoe_sitting: models3.zoe_body and film6.zoe_sitting with the thighs, the seat and the body one smooth surface
           (the shared ones keep them in groups of their own, which shows as a crease round the hips like a pair of briefs).
install(): every Zoe drawn after it in this process -- zoe_bust, zoe_body -- gets them.
"""
import math
import models as M
import models3 as M3
from scenelib import *

SLIM = False


def zoe_torso(s, p, dress, sy):
    """Her body from the shoulders' line (y = sy) down to her hips, in the red one-piece suit: hips, a waist, the chest; slim
    shoulders, the V at the neck, the green necklace; her belly round and forward of the waist (not with SLIM). With oil, a
    soft smudge on it."""
    bd = 'zo_body'
    cloth = 'zo_suit'
    s.rcone(bd, cloth, (0, sy - 0.345, 0.0), (0, sy - 0.215, 0.004), 0.104, 0.07, k=0.05)                  # the hips up to the waist
    s.rcone(bd, cloth, (0, sy - 0.215, 0.004), (0, sy - 0.075, 0.0), 0.07, 0.088, k=0.05)                  # the waist up to the chest
    s.capsule(bd, cloth, (-0.085, sy - 0.012, 0), (0.085, sy - 0.012, 0), 0.05, k=0.06)                     # slim shoulders
    for side in (-1, 1):
        s.sphere(bd, cloth, (side * 0.048, sy - 0.1, 0.058), 0.054, k=0.04)
    oil_z = 0.075
    if not SLIM:
        s.ellipsoid(bd, cloth, BELLY[0] + vec(0, sy, 0), BELLY[1], k=0.045)                                 # expecting
        oil_z = 0.14
    if p['oil'] > 0:
        s.sphere(bd, 'zo_suit_dark', (-0.05, sy - 0.2, oil_z), 0.028 * p['oil'], k=0.03)
    s.box(bd, 'zoe_skin', (0, sy + 0.035, 0.1), (0.05, 0.05, 0.09), rot=Rz(45), rnd=0, op=PAINT, k=0.003)   # the V of the neck
    s.torus('zo_necklace', 'zo_green', (0, sy + 0.022, 0.006), 0.05, 0.0065, rot=Rx(-24))
    s.ellipsoid('zo_necklace', 'zo_green', (0, sy - 0.03, 0.072), (0.013, 0.015, 0.007), rot=Rx(-20))


BELLY = (vec(0, -0.255, 0.075), (0.1, 0.105, 0.115))          # the belly's middle below the shoulders' line, and its half sizes


def zoe_body(s, pose=None, dress='red'):
    """models3.zoe_body (Zoe whole, the origin the ground between her feet, facing +z), the suit one surface from the knees
    to the shoulders. Returns {'head', 'hand_l', 'hand_r'} (world)."""
    p = dict(M3.ZOE_POSE)
    if pose:
        p.update(pose)
    q = dict(M.STAND_POSE); q.update({k: v for k, v in p.items() if k in M.STAND_POSE})
    out = {}
    bd = 'zo_body'
    with s.push(T(0, M3.ZOE_HIP, 0)):
        for side, key in ((-1, 'foot_l'), (1, 'foot_r')):
            fx, fz_ = q[key]
            t = math.radians(q[key + '_turn'])
            fwd = vec(math.sin(t), 0, math.cos(t))
            heel = vec(fx, -M3.ZOE_HIP + 0.035 + q[key + '_lift'], fz_ - 0.02)
            hipp = vec(side * 0.07, 0.0, 0.0)
            ank = heel + vec(0, 0.05, 0.01)
            knee = (hipp + ank) / 2 + vec(0, 0, 0.03 + 0.1 * q['knees'])
            s.rcone(bd, 'zo_suit', hipp, knee, 0.07, 0.054, k=0.02)
            s.rcone(bd, 'zo_suit', knee, ank, 0.054, 0.044, k=0.02)
            s.rcone('zo_boot_' + key[-1], 'zo_boot', heel + vec(0, 0.008, 0), heel + fwd * 0.11 + vec(0, 0.002, 0), 0.043, 0.04, k=0.02)
        s.ellipsoid(bd, 'zo_suit', (0, 0.0, 0.0), (0.13, 0.09, 0.112), k=0.05)
        sy = 0.30 + p['hunch'] * 0.025
        with s.push(T(0, 0.02, 0) @ Ry(p['twist']) @ Rx(p['lean']) @ Rz(p['tip'])):
            M3._zoe_torso(s, p, dress, sy)
            out.update(M3._zoe_arms(s, p, dress, sy, None))
            with s.push(T(0, sy + 0.04, 0.0) @ Ry(p['head_yaw']) @ Rx(p['head_pitch']) @ Rz(p['head_roll']) @ T(0, 0.19, 0.012)):
                out['head'] = s.world((0, 0, 0))
                M3.zoe_head(s, p)
    return out


def zoe_sitting(s, pose=None, arms=None, swing=(0.0, 0.0)):
    """film6.zoe_sitting (Zoe on a wall's edge: the origin her seat's place on its top, facing +z, her legs over the edge,
    swing each shin's in degrees; arms: zoe_bust's, one left out rests its hand on the wall beside her), her lap, seat and body
    one surface. Returns her head's, her nose's tip's and her hands' places (world)."""
    p = dict(M3.ZOE_POSE)
    if pose:
        p.update(pose)
    bd = 'zo_body'
    for side, key, sw in ((-1, 'l', swing[0]), (1, 'r', swing[1])):
        hipp = vec(side * 0.07, 0.075, 0.0); knee = vec(side * 0.085, 0.06, 0.3)
        a = math.radians(sw)
        ank = knee + vec(0, -0.34 * math.cos(a), 0.34 * math.sin(a) + 0.01)
        s.rcone(bd, 'zo_suit', hipp, knee, 0.07, 0.056, k=0.02)
        s.rcone(bd, 'zo_suit', knee, ank, 0.056, 0.044, k=0.02)
        s.rcone('zo_boot_' + key, 'zo_boot', ank + vec(0, -0.03, -0.01), ank + vec(0, -0.045, 0.1), 0.043, 0.04, k=0.02)
    s.ellipsoid(bd, 'zo_suit', (0, 0.085, -0.01), (0.13, 0.09, 0.112), k=0.05)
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


def install():
    """From here on this process draws Zoe with zoe_torso and zoe_body."""
    M3._zoe_torso = zoe_torso
    M3.zoe_body = zoe_body
