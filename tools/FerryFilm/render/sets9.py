"""The last film's places (film9.py): Twinsen's house and yard -- the intro's own set (sets6.carport), its lean-to empty now -- set
down on Citadel Island where the game's house stands, and the way from its door to the town circuit's start line: 35 m of flat
dirt, the top bend's kerbs, the chequered gantry (the island's own faces, tools/FerryFilm/Export)."""
import math
import os
import numpy as np
from scenelib import *

# The film's frame is the house set's (sets6: the long wall z = 0, its face and the yard toward +z, the ground y = 0). The island
# is turned half round and moved so that the game's house (x 270..284, z 329..341 there, its front toward the circuit) is where
# the set's is.
ISLE_AT = (277.0, 333.5)                # the island's place (x, z) that is the set's origin (metres); heights are the island's own
YARD = 0.285                            # the set's ground over the sea: the island's is 0.25 there
HOUSE_BOX = (269.5, 284.6, 328.8, 341.2)
GANTRY_Z = ISLE_AT[1] - 300.0           # the start line's gantry across the track, in the film's frame: z
GANTRY_X = (ISLE_AT[0] - 289.5, ISLE_AT[0] - 276.5)
GANTRY_Y = (3.6, 4.24)


def island_matrix():
    return Ry(180) @ Sc(0.001) @ T(-ISLE_AT[0] * 1000, 0, -ISLE_AT[1] * 1000)


def to_film(p):
    """A place on the island (metres) in the film's frame."""
    return vec(ISLE_AT[0] - p[0], p[1], ISLE_AT[1] - p[2])


def island_mesh(assets):
    """The island without the game's own house (the set's stands there): written once."""
    out = os.path.join(assets, 'citadel9.tri')
    if not os.path.exists(out):
        mats, tris = read_tri(os.path.join(assets, 'citadel.tri'))
        c = tris['v'][:, :, :3].mean(1) / 1000.0
        top = tris['v'][:, :, 1].max(1) / 1000.0
        x0, x1, z0, z1 = HOUSE_BOX
        gone = (c[:, 0] > x0) & (c[:, 0] < x1) & (c[:, 2] > z0) & (c[:, 2] < z1) & (top > 0.45)
        write_tri_raw(out, mats, tris[~gone])
    return out


_TRIS = {}


def ground_y(assets, x, z):
    """The island's ground under a place of the film's frame (the highest face below 1.2 m: not the gantry, not a roof)."""
    if 'v' not in _TRIS:
        mats, tris = read_tri(island_mesh(assets))
        v = tris['v'][:, :, :3].astype(float) / 1000.0
        v = np.stack([ISLE_AT[0] - v[:, :, 0], v[:, :, 1], ISLE_AT[1] - v[:, :, 2]], 2)
        keep = (v[:, :, 1].max(1) < 1.5)
        _TRIS['v'] = v[keep]
    v = _TRIS['v']
    a, b, c = v[:, 0], v[:, 1], v[:, 2]
    d = (b[:, 2] - c[:, 2]) * (a[:, 0] - c[:, 0]) + (c[:, 0] - b[:, 0]) * (a[:, 2] - c[:, 2])
    ok = np.abs(d) > 1e-9
    d = np.where(ok, d, 1.0)
    w0 = ((b[:, 2] - c[:, 2]) * (x - c[:, 0]) + (c[:, 0] - b[:, 0]) * (z - c[:, 2])) / d
    w1 = ((c[:, 2] - a[:, 2]) * (x - c[:, 0]) + (a[:, 0] - c[:, 0]) * (z - c[:, 2])) / d
    w2 = 1 - w0 - w1
    hit = ok & (w0 >= -1e-6) & (w1 >= -1e-6) & (w2 >= -1e-6)
    if not hit.any():
        return 0.25
    y = w0[hit] * a[hit, 1] + w1[hit] * b[hit, 1] + w2[hit] * c[hit, 1]
    return float(y.max())
