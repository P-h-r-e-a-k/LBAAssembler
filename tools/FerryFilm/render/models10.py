"""What the lift's third film (film10.py: LIFTS) adds to the models: a Twinsen whose feet and hands are put where the film says
they are -- in the cab's own frame, so a planted foot or a hand on the rail cannot slide while his hips and shoulders move --
with legs that can do more than stand (a foot pointed down to try the cloud, legs trailing when he floats).

He is models8's Twinsen (the lift films' head, brows and overalls); only his legs are drawn here, after models.standing_legs,
their ankles and feet given outright."""
import math
import numpy as np
from scenelib import *
import models as M
import models8 as M8

HIP_H = M.HIP_H
HIP_W, L1, L2 = 0.078, 0.25, 0.245
ANKLE_H = 0.083                    # the ankle's height over the underside of the sole of a foot standing flat
REACH = (L1 + L2) * 0.985          # as far as a leg goes (standing_legs' own limit)
ARM = 0.36 * 0.999                 # shoulder to wrist, at most (models.twinsen's arm)
SHOULDER_Y = 0.305                 # (over the body's frame; + 0.03 * hunch)


def root(pos, yaw=0.0, pitch=0.0, roll=0.0):
    """His frame: its origin under his hips at his soles' level when he stands, turned (yaw: toward +x), tipped forward (pitch), to his side."""
    return T(*pos) @ Ry(yaw) @ Rx(pitch) @ Rz(roll)


def into(rt, p, w=1.0):
    return (np.linalg.inv(rt) @ np.array([p[0], p[1], p[2], w]))[:3]


def set_foot(pose, key, rt, sole, turn=0.0, pitch=0.0):
    """A foot by where its sole is (the place under its ankle, in the frame rt is given in): turn, degrees out from straight
    ahead; pitch, its toe down."""
    a = np.radians(turn); b = np.radians(pitch)
    fwd_w = rt[:3, :3] @ vec(math.sin(a), 0, math.cos(a))            # (ahead is his own ahead)
    fwd_w = unit(fwd_w * math.cos(b) + vec(0, -1, 0) * math.sin(b))
    up_w = unit(np.cross(np.cross(fwd_w, (0, 1, 0)), fwd_w))
    ankle_w = np.asarray(sole, float) + up_w * ANKLE_H
    pose['ank_' + key] = into(rt, ankle_w)
    pose['fwd_' + key] = np.linalg.inv(rt)[:3, :3] @ fwd_w


def set_foot_own(pose, key, ankle, pitch=0.0, turn=0.0):
    """A foot by its ankle in his own frame (when he floats)."""
    a = np.radians(turn); b = np.radians(pitch)
    pose['ank_' + key] = np.asarray(ankle, float)
    pose['fwd_' + key] = unit(vec(math.sin(a) * math.cos(b), -math.sin(b), math.cos(a) * math.cos(b)))


def set_hand(pose, key, rt, st):
    """A hand (film2.hs's eleven numbers) given in the frame rt is given in, put into his own."""
    inv = np.linalg.inv(rt)
    pose[key] = into(rt, st[0:3]) - vec(0, HIP_H, 0)
    pose[key + '_fw'] = unit(inv[:3, :3] @ st[3:6]); pose[key + '_palm'] = unit(inv[:3, :3] @ st[6:9])
    pose[key + '_curl'] = float(st[9]); pose[key + '_spread'] = float(st[10])


def leg_solve(side, ankle):
    """A leg's (hip, knee, ankle) in his frame for an ankle wanted at `ankle`, and how far short of it the leg is (0: it reaches)."""
    hip = vec(side * HIP_W, HIP_H, 0.0)
    ankle = np.asarray(ankle, float)
    d = float(np.linalg.norm(ankle - hip))
    short = max(0.0, d - REACH)
    if short > 0:
        ankle = hip + (ankle - hip) / d * REACH
    knee, ankle = M.ik(hip, ankle, L1, L2, (side * 0.15, 0.0, 1.0))
    return hip, knee, ankle, short


def arm_short(pose, key):
    """How far a hand's wrist is beyond his arm's reach (0: he has hold of what the pose says)."""
    side = -1 if key == 'hand_l' else 1
    body = T(0, 0.06, 0) @ Rx(pose.get('lean', 0.0)) @ Ry(pose.get('twist', 0.0))
    sh = (body @ np.array([side * 0.172, SHOULDER_Y + 0.03 * pose.get('hunch', 0.0) - 0.005, 0.0, 1.0]))[:3]
    tgt = np.asarray(pose[key], float) - np.asarray(pose[key + '_fw'], float) * 0.06
    return max(0.0, float(np.linalg.norm(tgt - sh)) - ARM)


def twinsen(s, pose):
    """Twinsen in his racing overalls in the current frame (his own: `root`), his legs to pose['ank_l'/'ank_r'] (ankles) with
    the feet along pose['fwd_l'/'fwd_r']. Returns models8.twinsen's places (head, hands: world) and 'short': how far each leg
    was from reaching."""
    out = M8.twinsen(s, pose)
    for g in ('tw_legs', 'tw_shoe_l', 'tw_shoe_r'):
        s.groups.pop(g, None)
    lg = 'tw_legs'
    out['short'] = []
    for side, key in ((-1, 'l'), (1, 'r')):
        hip, knee, ankle, short = leg_solve(side, pose['ank_' + key])
        out['short'].append(short)
        fwd = unit(pose['fwd_' + key])
        dn = -unit(np.cross(np.cross(fwd, (0, 1, 0)), fwd))
        toe = ankle + fwd * 0.13 + dn * 0.035
        heel = ankle - fwd * 0.03 + dn * 0.045
        cuff = ankle + (knee - ankle) * 0.12
        s.rcone(lg, 'suit', hip, knee, 0.074, 0.074 * 0.81, k=0.03)
        s.rcone(lg, 'suit', knee, cuff, 0.057, 0.057 * 0.83, k=0.03)
        M._stripe(s, lg, hip + (knee - hip) * 0.2, knee, 0.074 * 0.9, (side, 0, 0))
        M._stripe(s, lg, knee, cuff, 0.057 * 0.92, (side, 0, 0))
        b = 'tw_shoe_l' if side < 0 else 'tw_shoe_r'
        s.rcone(b, 'shoe', cuff, ankle, 0.057 * 0.72, 0.057 * 0.82, k=0.02)
        s.rcone(b, 'shoe', ankle + dn * 0.012 - fwd * 0.02, toe, 0.05, 0.045, k=0.025)
        s.rcone(b, 'sole', heel + fwd * 0.01 + dn * 0.002, toe + dn * 0.028, 0.02, 0.02, k=0.006)
    return out
