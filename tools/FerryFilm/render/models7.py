"""The intro film's own changes to the figures (the shared models stay as the other films have them).

zoe_torso: Zoe with a waist, as her body in the game has it (models3's torso is the retail film's: she expecting).
install(): every Zoe drawn after it in this process -- zoe_bust, zoe_body, film6's zoe_sitting -- gets that torso.
"""
import models3 as M3
from scenelib import *


def zoe_torso(s, p, dress, sy):
    """Her body from the shoulders' line (y = sy) down to her hips, in the red one-piece suit: hips, a narrow waist, the
    chest; slim shoulders, the V at the neck, the green necklace. With oil, a soft smudge on it. (pose['belly'] is not used.)"""
    bd = 'zo_body'
    cloth = 'zo_suit'
    s.rcone(bd, cloth, (0, sy - 0.345, 0.0), (0, sy - 0.215, 0.004), 0.104, 0.07, k=0.05)                  # the hips up to the waist
    s.rcone(bd, cloth, (0, sy - 0.215, 0.004), (0, sy - 0.075, 0.0), 0.07, 0.088, k=0.05)                  # the waist up to the chest
    s.capsule(bd, cloth, (-0.085, sy - 0.012, 0), (0.085, sy - 0.012, 0), 0.05, k=0.06)                     # slim shoulders
    for side in (-1, 1):
        s.sphere(bd, cloth, (side * 0.048, sy - 0.1, 0.058), 0.054, k=0.04)
    if p['oil'] > 0:
        s.sphere(bd, 'zo_suit_dark', (-0.05, sy - 0.2, 0.075), 0.028 * p['oil'], k=0.03)
    s.box(bd, 'zoe_skin', (0, sy + 0.035, 0.1), (0.05, 0.05, 0.09), rot=Rz(45), rnd=0, op=PAINT, k=0.003)   # the V of the neck
    s.torus('zo_necklace', 'zo_green', (0, sy + 0.022, 0.006), 0.05, 0.0065, rot=Rx(-24))
    s.ellipsoid('zo_necklace', 'zo_green', (0, sy - 0.03, 0.072), (0.013, 0.015, 0.007), rot=Rx(-20))


def install():
    """From here on this process draws Zoe with zoe_torso."""
    M3._zoe_torso = zoe_torso
