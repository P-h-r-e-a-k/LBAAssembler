"""Ferry film 3, "The Car Alarm" (FERRY3C, toward Citadel Island): half-way across, Twinsen's car starts to wail. He
tries the key fob over his shoulder, then point-blank; he shushes it and tiptoes away; he kicks it; he jumps up and down;
he gives up and sits down by its wheel with his hands on his ears -- and it stops by itself. He sighs, leans back on the
car... and off it goes again.

    film5.py frames <out folder> [--only a-b] [--step n] [--size WxH] [--ss n] [--jobs n] [--work folder]
    film5.py still <frame> <out.png> [--size WxH] [--ss n]

15 frames a second. The storyboard is SHOTS; the acting is one performance in the film's own time (the marks), as film 4's,
whose stage, springs and rendering this uses. ALARM says what the car's alarm does when: its lamps, its jolts and the
sound (sound5.py) all read it.
"""
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, 'render'))
from scenelib import *     # noqa: E402
import models as M         # noqa: E402
import models4 as M4       # noqa: E402
import film4 as A          # noqa: E402
from film4 import FPS, D, env, pulse, blink, hs, fr, stand_rest, sit_rest, look_to, to_body   # noqa: E402

SHOTS = [
    ('sea', 27),         # the ferry at sea, the Desert Island astern; calm
    ('peace', 45),       # Twinsen at the stern breathes the sea air -- behind him the car's lamps flash: he jumps a foot, looks round
    ('fob', 54),         # he knows what to do: the key fob, over his shoulder, without a look. Nothing. Again. He shakes it
    ('lamp', 22),        # past the car's flashing lamp, his face: nose to nose with it, click click click -- it wails faster
    ('nose', 26),        # he throws the fob away; shushes it, pats it: it quietens
    ('tiptoe', 36),      # he tiptoes away; it falls silent; he stops, a foot in the air... puts it down -- it blares; he jumps out of his skin
    ('kick', 48),        # he kicks it. It plays a tune. He hops, holding his foot; he jumps up and down at it
    ('giveup', 51),      # he slides down by its wheel and sits, his hands on his ears. It runs down, and stops. One eye opens
    ('relief', 48),      # he listens; a great sigh; he leans back on the car -- and off it goes again. A look at us
    ('away', 33),        # the ferry sails on for Citadel Island, wailing
]
TOTAL = sum(n for _, n in SHOTS)


def shot_of(i):
    return A.shot_of(i, SHOTS)


def mark(name, u=0.0):
    return A.mark(name, u, SHOTS)


END = TOTAL / FPS
# ---- the marks (seconds)
ALARM0 = fr(47)                               # it starts: he jumps
LANDED = ALARM0 + 0.42
BACK = ALARM0 + 0.85                          # he looks over his shoulder
TURN1 = ALARM0 + 1.2                          # ... and turns to it
FB = mark('fob')
TURN2 = FB + 0.4                              # he turns to us
SHOW = FB + 0.8                               # the fob, shown
COOL = FB + 1.3                               # eyes shut, the fob over his shoulder
CLICK1 = fr(105)                              # 7.0
PEEK = CLICK1 + 0.5
CLICK2 = (CLICK1 + 0.8, CLICK1 + 0.95)
SHAKE = (CLICK2[1] + 0.3, FB + 3.3)
NB = mark('lamp')
FRANTIC = (NB, NB + 0.9)
YELP = fr(140)                                # it wails faster
TOSS = YELP + 0.55
SHUSH = TOSS + 0.25
PATS = (SHUSH + 0.3, SHUSH + 1.0)
PURR = SHUSH + 0.45
STAY = PATS[1] + 0.05
TB = mark('tiptoe')
TIP = (STAY + 0.3, TB + 0.95)                 # his tiptoe steps
HUSH = TB + 0.8                               # it falls silent
FOOT = fr(196)                                # his foot comes down: it blares
KB = mark('kick')
WINDK = (KB + 0.25, KB + 0.62)
KICK = fr(220)
HOPS = (KICK + 0.25, KICK + 1.2)
TANTRUM = (HOPS[1] + 0.05, KB + 2.9)
GB = mark('giveup')
SLIDE = (GB + 0.4, GB + 0.9)                  # he slides down the wheel
PLONK = SLIDE[1]
EARS = PLONK + 0.1
DIE = (GB + 1.8, GB + 2.3)                    # the alarm runs down
MEEP = DIE[1] + 0.25
ONE_EYE = MEEP + 0.25
BOTH = ONE_EYE + 0.25
RB = mark('relief')
OVER = (RB + 0.35, RB + 0.8)                  # a look up at the car over his shoulder
SIGH = (RB + 0.95, RB + 1.7)
LEAN = (RB + 1.75, fr(342))                   # he leans back: his head on the tyre
AGAIN = fr(343)
DEADPAN = AGAIN + 0.4
AB = mark('away')

# what the alarm does: (from, to, kind)
ALARM = [(ALARM0, YELP, 'weeoo'), (YELP, PURR, 'yelp'), (PURR, HUSH, 'purr'), (FOOT, KICK, 'blare'), (KICK, TANTRUM[0], 'tune'),
         (TANTRUM[0], DIE[0], 'all'), (DIE[0], DIE[1], 'die'), (MEEP, MEEP + 0.14, 'meep'), (AGAIN, END + 1.0, 'weeoo')]


def alarm_at(t):
    """The alarm at t: (kind, seconds into it, its length), or (None, 0, 0)."""
    for a, b, kind in ALARM:
        if a <= t < b:
            return kind, t - a, b - a
    return None, 0.0, 0.0


def alarm_show(t):
    """What the alarm shows at t: the lamps (head, amber left, amber right: 0..1), the car's jolt (hop, roll, squash)."""
    kind, u, L = alarm_at(t)
    o = dict(head=0.0, al=0.0, ar=0.0, hop=0.0, roll=0.0, squash=0.0, kind=kind)
    if kind == 'weeoo':
        ph = (u / 0.8) % 1.0
        o.update(head=1.0 if ph < 0.5 else 0.0, al=1.0 if ph < 0.5 else 0.0, ar=0.0 if ph < 0.5 else 1.0,
                 hop=0.026 * abs(math.sin(2 * math.pi * ph)), roll=2.2 * math.sin(2 * math.pi * ph), squash=0.05 * math.sin(2 * math.pi * ph * 2))
    elif kind == 'yelp':
        ph = (u / 0.24) % 1.0
        on = 1.0 if ph < 0.5 else 0.0
        o.update(head=on, al=on, ar=on, hop=0.022 * math.sin(math.pi * ph), roll=1.6 * math.sin(2 * math.pi * u / 0.48), squash=0.04 * (on - 0.5))
    elif kind == 'purr':
        ph = (u / 1.1) % 1.0
        fade = max(0.0, 1.0 - u / L)
        on = 1.0 if ph < 0.3 else 0.0
        o.update(al=on * (0.55 + 0.45 * fade), ar=on * (0.55 + 0.45 * fade), hop=0.005 * on * fade, roll=0.4 * math.sin(2 * math.pi * ph) * fade)
    elif kind == 'blare':
        ph = (u / 0.42) % 1.0
        honk = 1.0 if ph < 0.6 else 0.0
        fl = 1.0 if (u * 7) % 1.0 < 0.5 else 0.0
        o.update(head=honk, al=fl, ar=1 - fl, hop=0.05 * math.sin(math.pi * min(1.0, ph / 0.6)) * honk, roll=3.2 * math.sin(2 * math.pi * u * 3.5), squash=0.07 * (honk - 0.4))
    elif kind == 'tune':
        beat = u / 0.2
        ph = beat % 1.0
        k = int(beat) % 4
        o.update(head=1.0 if k in (0, 2) and ph < 0.6 else 0.0, al=1.0 if k == 1 and ph < 0.6 else 0.0, ar=1.0 if k == 3 and ph < 0.6 else 0.0,
                 hop=0.02 * math.sin(math.pi * ph), roll=4.0 * math.sin(2 * math.pi * u / 0.8), squash=0.04 * math.sin(2 * math.pi * ph))
    elif kind == 'all':
        ph = (u / 0.3) % 1.0
        fl = 1.0 if (u * 9) % 1.0 < 0.5 else 0.0
        o.update(head=1.0 if ph < 0.5 else 0.0, al=fl, ar=1 - fl, hop=0.035 * abs(math.sin(2 * math.pi * u / 0.3)), roll=3.0 * math.sin(2 * math.pi * u * 2.7),
                 squash=0.05 * math.sin(2 * math.pi * u / 0.15))
    elif kind == 'die':
        a = 1.0 - u / L
        fl = 1.0 if (u * (9 * a + 2)) % 1.0 < 0.5 else 0.0
        o.update(head=fl * a, al=fl * a, ar=(1 - fl) * a, hop=0.03 * a * abs(math.sin(u * 20 * a)), roll=3.0 * a * math.sin(u * 17 * a))
    elif kind == 'meep':
        o.update(al=1.0, hop=0.012 * math.sin(math.pi * u / L))
    return o


def car_shake(t):
    o = alarm_show(t)
    kick = 0.05 * math.exp(-max(0.0, t - KICK) * 9) * math.cos((t - KICK) * 40) if t >= KICK else 0.0
    bump = 0.012 * math.exp(-max(0.0, t - AGAIN + 0.07) * 14) * math.cos((t - AGAIN + 0.07) * 40) if t >= AGAIN - 0.07 else 0.0
    sq = np.eye(4); sq[0, 0] = sq[2, 2] = 1 - 0.5 * o['squash']; sq[1, 1] = 1 + o['squash']
    # (the car's own frame: its nose at +z, so a knock on the nose is along -z, a roll about z)
    return T(0, o['hop'], -kick + bump) @ Rz(o['roll']) @ Rx(-30 * kick) @ sq, o


# ---- where he stands (the ferry's x, z)
STERN = (-0.35, -2.25)
MID = (-0.62, -1.7)
NOSE = (1.2, 0.2)
NOSE_YAW = -90.0                 # facing the car's nose (the ferry's -x)
NOSE_TIP = vec(0.93, D + 0.33, 0.32)
SIT = (-0.1, -0.76)
CAR_LOOK = vec(0.24, D + 0.5, 0.32)
CUTS = [FB, NB, KB, GB]          # where he is put somewhere else between shots


def walk(ph, stride, lift=0.06):
    """A foot in a walk at phase ph (0..1): (z, lift) in his hips' frame -- on the ground going back half the time, swung forward the other half."""
    ph = ph % 1.0
    if ph < 0.5:
        return stride * (1 - 4 * ph), 0.0
    w = (ph - 0.5) * 2
    return -stride + 2 * stride * ease(w), lift * math.sin(math.pi * w)


def tw_raw(t):
    p = dict(sit=False, hip=M.HIP_H, y=D, smile=0.3)
    kind, au, aL = alarm_at(t)

    # ---- attitudes
    breathe = env(t, mark('peace', 0.05), ALARM0 - 0.55, 0.5, 0.35)
    content = env(t, 0.0, ALARM0, 0.1, 0.03)
    jump = env(t, ALARM0, LANDED, 0.05, 0.1)
    scared = env(t, ALARM0, TURN1 + 0.3, 0.05, 0.3)
    dart = env(t, LANDED, BACK, 0.05, 0.05)
    hurry = env(t, TURN1 + 0.3, FB + 0.25, 0.1, 0.15)
    knowing = env(t, FB + 0.3, COOL, 0.25, 0.15)
    cool = env(t, COOL, PEEK, 0.2, 0.08)
    peek = env(t, PEEK, CLICK2[0], 0.08, 0.1)
    doubt = env(t, CLICK2[0], NB, 0.15, 0.1)
    shakefob = env(t, SHAKE[0], SHAKE[1], 0.12, 0.12)
    frantic = env(t, FRANTIC[0], YELP, 0.05, 0.08)
    recoil = env(t, YELP, TOSS - 0.1, 0.07, 0.2)
    toss = env(t, TOSS - 0.18, TOSS + 0.2, 0.15, 0.15)
    shush = env(t, SHUSH, STAY, 0.2, 0.2)
    stay = env(t, STAY, TIP[0] + 0.1, 0.15, 0.2)
    sneak = env(t, TIP[0], FOOT, 0.2, 0.03)
    listen = env(t, HUSH + 0.1, FOOT, 0.12, 0.03)
    blast = env(t, FOOT, FOOT + 0.5, 0.04, 0.2)
    rage = env(t, FOOT + 0.45, KICK, 0.2, 0.05)
    ouch = env(t, KICK + 0.12, HOPS[1], 0.06, 0.1)
    tantrum = env(t, TANTRUM[0], TANTRUM[1], 0.1, 0.15)
    droop = env(t, TANTRUM[1], PLONK, 0.25, 0.1)
    beaten = env(t, PLONK, ONE_EYE, 0.1, 0.1)
    hark = env(t, ONE_EYE, SIGH[0], 0.1, 0.2)
    sigh_in = env(t, SIGH[0], SIGH[0] + 0.3, 0.28, 0.2)
    relief = env(t, SIGH[0] + 0.3, AGAIN, 0.35, 0.03)
    again = env(t, AGAIN, DEADPAN, 0.04, 0.12)
    deadpan = env(t, DEADPAN, 99, 0.2, 0.1)

    # ---- where he is, which way he faces
    if t < FB:
        go = keys(t, [(TURN1 + 0.35, 0.0), (FB, 0.45)])
        x, z = STERN[0] + 0.1 * go, STERN[1] + go
        yaw = keys(t, [(TURN1, 180.0), (TURN1 + 0.3, 360.0)])
    elif t < NB:
        x, z = MID[0], MID[1] + 0.1 * (1 - ease((t - FB) / 0.3))
        yaw = keys(t, [(TURN2, 360.0), (TURN2 + 0.3, 180.0), (NB - 0.25, 180.0), (NB, 330.0)])
    elif t < KB:
        w = keys(t, [(TIP[0], 0.0), (TIP[1], 1.0)])
        x, z = lerp(NOSE[0], 0.72, w), lerp(NOSE[1], -0.85, w)
        yaw = keys(t, [(STAY + 0.15, NOSE_YAW), (TIP[0] + 0.15, -172.0), (FOOT + 0.5, -172.0), (FOOT + 0.8, -30.0)])
    elif t < GB:
        x, z = NOSE[0] + 0.02, NOSE[1]
        yaw = keys(t, [(KICK + 0.15, NOSE_YAW), (KICK + 0.5, -150.0), (HOPS[1] - 0.1, -150.0), (TANTRUM[0] + 0.1, -100.0), (TANTRUM[1], -100.0), (GB, -160.0)])
    else:
        back = keys(t, [(GB, 0.0), (SLIDE[0], 1.0)])
        x, z = SIT[0], SIT[1] - 0.16 * (1 - back)
        yaw = 180.0
    p.update(x=x, z=z, yaw=yaw)

    # ---- the legs, the hips' height, the hops
    fl, fr_, ll, lr, hip, yy = (-0.1, 0.0), (0.1, 0.02), 0.0, 0.0, M.HIP_H, 0.0
    tl, tr = -8.0, 8.0
    # the first fright: off the deck, knees up, feet apart
    yy += 0.24 * pulse(t, ALARM0, 0.42)
    if jump > 0:
        fl, fr_, ll, lr = (-0.1 - 0.1 * jump, 0.05 * jump), (0.1 + 0.12 * jump, 0.0), 0.13 * jump, 0.09 * jump
    hip -= 0.1 * math.exp(-max(0.0, t - LANDED) * 7) * math.cos((t - LANDED) * 13) * (t >= LANDED) + 0.05 * scared
    # turns: a little hop each
    for tt in (TURN1, TURN2, STAY + 0.15):
        h = pulse(t, tt, 0.3)
        yy += 0.07 * h; ll += 0.05 * h; lr += 0.04 * h
    if hurry > 0 and t < FB:
        ph = (t - TURN1 - 0.35) / 0.3
        (zl, l1), (zr, l2) = walk(ph, 0.11, 0.1), walk(ph + 0.5, 0.11, 0.1)
        fl, fr_, ll, lr = (-0.09, zl), (0.09, zr), l1, l2
        yy += 0.025 * abs(math.sin(2 * math.pi * ph))
    # the fob over his shoulder: his weight on one leg
    if FB <= t < NB:
        w = cool + 0.6 * knowing
        fr_ = (0.1 + 0.04 * w, 0.03 * w); tr = 8 + 22 * w
        hip -= 0.01 * w
    # nose to nose: feet wide, knees bent, jabbing
    if frantic > 0 or recoil > 0:
        fl, fr_ = (-0.17, -0.06), (0.17, 0.08)
        hip -= 0.07 * frantic + 0.03 * abs(math.sin((t - NB) * 2 * math.pi * 6.5)) * frantic
        ll += 0.1 * pulse(t, YELP, 0.25); yy += 0.04 * pulse(t, YELP, 0.25)
    if shush > 0:
        hip -= 0.1 * shush
        fl, fr_ = (-0.1, -0.08 * shush), (0.1, 0.16 * shush)
    # the tiptoe: high knees, slow, on his toes
    if TIP[0] <= t < FOOT + 0.02:
        steps = (TIP[1] - TIP[0]) / 0.44
        ph = min((t - TIP[0]) / 0.88, steps / 2 - 0.25)
        if t >= HUSH:
            ph = steps / 2 - 0.25 + 0.0
        (zl, l1), (zr, l2) = walk(ph, 0.07, 0.17), walk(ph + 0.5, 0.07, 0.17)
        hold = env(t, HUSH, FOOT - 0.05, 0.1, 0.05)      # (the foot he has in the air: held there, then down, slowly... and all at once)
        fl, fr_, ll, lr = (-0.09, zl), (0.09, zr * (1 - hold) + 0.1 * hold), l1, lerp(l2, 0.2, hold) * (1.0 if t < FOOT - 0.3 else max(0.0, (FOOT - t) / 0.3))
        hip -= 0.07 * sneak
        yy += 0.03 * sneak
    yy += 0.33 * pulse(t, FOOT + 0.02, 0.5)
    if blast > 0:
        fl, fr_, ll, lr = (-0.13 - 0.1 * blast, 0.0), (0.13 + 0.1 * blast, 0.0), ll + 0.16 * blast, lr + 0.12 * blast
    # the kick: the leg toward us back, and through
    if KB <= t < GB:
        wk = keys(t, [(WINDK[0], 0.0), (WINDK[1], -1.0), (KICK - 0.02, 1.0), (KICK + 0.12, 1.0), (KICK + 0.3, 0.0)])
        if wk < 0:
            fl, ll = (-0.1, 0.3 * wk), 0.12 * -wk
        elif wk > 0:
            fl, ll = (-0.08, 0.36 * wk), 0.2 * wk
        if ouch > 0:      # hopping on the other, the hurt one held up
            h = abs(math.sin((t - HOPS[0]) * 2 * math.pi * 1.6))
            yy += 0.1 * h * ouch
            fl, ll = (-0.06, 0.2 * ouch + fl[1] * (1 - ouch)), lerp(ll, 0.27, ouch)
            hip -= 0.03 * ouch
        if tantrum > 0:
            k = (t - TANTRUM[0]) * 2 * math.pi * 3.6
            yy += 0.1 * tantrum * abs(math.sin(k))
            ll += 0.14 * tantrum * max(0.0, math.sin(k * 0.5)) ** 2; lr += 0.14 * tantrum * max(0.0, -math.sin(k * 0.5)) ** 2
            fl, fr_ = (-0.14, 0.0), (0.14, 0.0)
            hip -= 0.04 * tantrum
        hip -= 0.05 * droop
    # giving up: a step back, down the wheel, sitting
    if t >= GB:
        down = keys(t, [(SLIDE[0], 0.0), (SLIDE[1], 1.0)])
        hip = lerp(M.HIP_H - 0.05, 0.03, down ** 1.6)
        out = ease(down)
        fl, fr_ = (-0.1 - 0.03 * out, 0.02 + 0.5 * out), (0.1 + 0.03 * out, 0.06 + 0.48 * out)
        tl, tr = -8 - 20 * out, 8 + 24 * out
        if t >= PLONK:
            p['sit'] = True
            yy += 0.025 + 0.02 * math.exp(-(t - PLONK) * 10) * abs(math.cos((t - PLONK) * 14))
            wig = 3 * math.sin(t * 9) * beaten
            p['leg_l'] = 86 + wig - 6 * again; p['leg_r'] = 84 - wig - 8 * again
    p.update(foot_l=fl, foot_r=fr_, foot_l_lift=ll, foot_r_lift=lr, foot_l_turn=tl, foot_r_turn=tr, hip=hip)
    p['y'] = D + yy

    # ---- where he looks
    q = dict(x=p['x'], y=p['y'], z=p['z'], yaw=p['yaw'], sit=p['sit'], hip=hip)
    car = look_to(q, CAR_LOOK)
    us = look_to(q, vec(-0.4, 1.2, -5.0))
    nose = look_to(q, NOSE_TIP + vec(0, 0.2, 0))
    looks = [(0.0, (0.0, 4.0)), (ALARM0, (0.0, 10.0)), (LANDED + 0.05, (-45.0, 0.0)), (LANDED + 0.22, (45.0, 0.0)), (BACK, (150.0, -4.0)),
             (TURN1 + 0.3, car), (FB + 0.3, car), (TURN2 + 0.1, us), (COOL + 0.1, (0.0, 14.0)), (PEEK, (-95.0, 0.0)), (CLICK2[1] + 0.2, (-95.0, 0.0)),
             (CLICK2[1] + 0.3, (-40.0, -12.0)), (SHAKE[0], (-62.0, 6.0)), (SHAKE[1], (-62.0, 6.0)), (SHAKE[1] + 0.05, car), (NB, nose),
             (YELP + 0.3, (-30.0, -30.0)), (TOSS - 0.05, nose), (STAY + 0.1, nose), (TIP[0] + 0.3, us), (TIP[0] + 0.7, (125.0, 0.0)), (TIP[0] + 1.1, us),
             (HUSH + 0.1, (60.0, 8.0)), (HUSH + 0.45, (-60.0, 8.0)), (HUSH + 0.8, (0.0, -30.0)), (FOOT, (0.0, 10.0)), (FOOT + 0.55, car), (KB, nose),
             (KICK + 0.15, (0.0, -45.0)), (KICK + 0.4, us), (HOPS[1], us), (TANTRUM[0], nose), (TANTRUM[1], (0.0, -30.0)), (GB, (0.0, -24.0)),
             (ONE_EYE, (0.0, -10.0)), (ONE_EYE + 0.05, (50.0, 0.0)), (BOTH, (50.0, 0.0)), (BOTH + 0.05, (-50.0, 4.0)), (BOTH + 0.4, (-50.0, 4.0)),
             (RB + 0.05, (40.0, 10.0)), (OVER[0], (40.0, 10.0)), (OVER[0] + 0.05, (140.0, 30.0)), (OVER[1], (140.0, 30.0)), (OVER[1] + 0.05, (0.0, 0.0)),
             (SIGH[0], (0.0, 8.0)), (AGAIN, (0.0, 14.0)), (AGAIN + 0.03, (0.0, 4.0)), (DEADPAN + 0.25, (0.0, 4.0)), (DEADPAN + 0.3, us)]
    ly, lp = A.look_track(t, looks)
    p['look'] = (ly, lp)
    eyes_only = max(dart, peek, env(t, TIP[0] + 0.7, TIP[0] + 1.1, 0.05, 0.05), listen, hark * (1 - env(t, OVER[0], OVER[1], 0.1, 0.1)), deadpan)
    over = max(env(t, BACK, TURN1, 0.1, 0.05), env(t, OVER[0], OVER[1], 0.1, 0.1))
    p['head_share'] = 0.7 * (1 - eyes_only) + 0.12 * eyes_only - 0.2 * over
    p['body_share'] = 0.15 * (1 - eyes_only) + 0.12 * over
    p['pitch_share'] = 0.7

    # ---- the face
    yell = 0.5 + 0.5 * math.sin(t * 2 * math.pi * 3.6)
    p['smile'] = max(-1.0, min(1.0, 0.3 + 0.6 * content + 0.5 * knowing + 0.6 * cool - 0.7 * scared - 0.5 * doubt - 0.9 * frantic - 0.6 * recoil - 0.8 * toss
                               + 0.5 * shush + 0.6 * stay + 0.2 * sneak + 0.5 * listen - 1.2 * blast - 1.3 * rage - 0.9 * ouch - 1.2 * tantrum - 1.0 * droop
                               - 1.3 * beaten - 0.3 * hark + 1.0 * relief - 1.3 * again - 0.9 * deadpan - 0.3 * hurry))
    p['smirk'] = 0.6 * knowing + 0.5 * cool - 0.4 * doubt - 0.3 * deadpan
    p['mouth_open'] = max(0.0, min(1.0, 0.3 * breathe * env(t, mark('peace', 0.9), ALARM0 - 0.3, 0.3, 0.2) + 0.9 * jump + 0.3 * scared + 0.35 * frantic * yell + 0.5 * recoil
                                   + 0.22 * shush + 0.9 * blast + 0.2 * rage + 0.9 * ouch * (0.6 + 0.4 * yell) + 0.85 * tantrum * (0.4 + 0.6 * yell)
                                   + 0.5 * sigh_in + 0.3 * relief * env(t, SIGH[0] + 0.3, SIGH[1], 0.1, 0.3) + 0.4 * again * (1 - deadpan)))
    p['mouth_wide'] = 1.0 - 0.3 * jump - 0.45 * shush + 0.3 * rage + 0.3 * sneak + 0.25 * frantic - 0.2 * sigh_in + 0.2 * relief - 0.25 * deadpan - 0.2 * beaten
    p['lids'] = max(0.0, min(1.0, 0.1 + 0.9 * breathe + 0.35 * content * (1 - breathe) - 0.1 * scared + 0.25 * knowing + 0.92 * cool + 0.15 * doubt + 0.2 * frantic
                             + 0.3 * shush - 0.1 * sneak - 0.1 * blast + 0.3 * rage + 0.9 * ouch * env(t, KICK + 0.3, HOPS[1], 0.1, 0.1) + 0.8 * tantrum
                             + 0.5 * droop + 0.95 * beaten + 0.95 * relief * env(t, SIGH[0] + 0.35, AGAIN, 0.2, 0.02) + 0.4 * deadpan + 0.5 * sigh_in))
    if ONE_EYE <= t < BOTH:
        p['wink'] = 1.0
    p['lids_low'] = 0.3 * knowing + 0.3 * cool + 0.4 * rage + 0.5 * frantic + 0.5 * tantrum + 0.6 * beaten + 0.4 * relief + 0.4 * deadpan + 0.3 * sneak
    p['lid_tilt'] = (14 * scared + 10 * recoil - 12 * frantic - 6 * doubt + 8 * shush + 10 * sneak + 14 * blast - 16 * rage + 12 * ouch - 14 * tantrum + 8 * droop
                     + 10 * beaten + 8 * hark + 6 * relief + 14 * again * (1 - deadpan) - 8 * deadpan)
    p['eye_big'] = 1.0 + 0.24 * jump + 0.15 * scared + 0.12 * peek + 0.2 * recoil + 0.12 * sneak + 0.15 * listen + 0.28 * blast + 0.2 * ouch * env(t, KICK + 0.1, KICK + 0.35, 0.05, 0.1) \
        + 0.26 * again * (1 - deadpan) + 0.1 * hark
    p['pupil'] = 1.0 - 0.45 * jump - 0.25 * scared - 0.3 * recoil - 0.5 * blast - 0.55 * again * (1 - 0.6 * deadpan) - 0.2 * listen
    p['brow_up'] = (0.4 * content + 0.6 * breathe + 1.0 * jump + 0.7 * scared + 0.5 * knowing + 0.7 * cool + 0.5 * peek - 0.4 * doubt - 0.9 * frantic + 0.8 * recoil
                    + 0.7 * shush + 0.8 * stay + 0.8 * sneak + 0.6 * listen + 1.0 * blast - 1.0 * rage + 0.6 * ouch - 0.8 * tantrum - 0.2 * droop - 0.3 * beaten
                    + 0.7 * hark + 0.6 * sigh_in + 0.5 * relief + 1.0 * again * (1 - deadpan) - 0.5 * deadpan)
    p['brow_in'] = (0.7 * scared - 0.5 * doubt - 1.0 * frantic + 0.5 * recoil + 0.8 * shush + 0.6 * sneak + 0.6 * blast - 1.0 * rage + 0.9 * ouch - 1.0 * tantrum
                    + 0.7 * droop + 0.9 * beaten + 0.5 * hark + 0.4 * relief + 0.5 * again - 0.4 * deadpan)
    p['brow_asym'] = 0.5 * knowing + 0.4 * cool + 0.6 * peek + 0.4 * doubt + 0.5 * deadpan + 0.4 * listen
    p['tail_lift'] = 1.0 * env(t, ALARM0, LANDED + 0.5, 0.05, 0.3) + 1.0 * env(t, FOOT, FOOT + 0.8, 0.04, 0.3) + 0.8 * env(t, KICK + 0.1, KICK + 0.6, 0.05, 0.3) \
        + 1.0 * env(t, AGAIN, DEADPAN + 0.1, 0.04, 0.4) + 0.5 * pulse(t, YELP, 0.5)
    if cool > 0 or beaten > 0 or relief > 0 or deadpan > 0 or breathe > 0:
        p['noblink'] = 1.0
    if jump > 0 or blast > 0 or again > 0 or recoil > 0 or t < LANDED + 0.1:      # a fright: his eyes stay wide
        p['noblink'] = 1.0; p['turnblink'] = 0.0

    # ---- the body
    jab = max(0.0, math.sin((t - NB) * 2 * math.pi * 6.5)) * frantic
    p['lean'] = (-7 * breathe + 4 * content - 10 * jump + 8 * scared + 14 * hurry - 5 * cool + 3 * knowing + 12 * frantic + 8 * jab - 18 * recoil + 4 * toss + 22 * shush
                 + 8 * stay + 10 * sneak - 4 * listen - 12 * blast + 10 * rage - 16 * keys(t, [(WINDK[0], 0.0), (WINDK[1], 1.0), (KICK, -0.5), (KICK + 0.3, 0.0)]) * (KB <= t < GB)
                 + 16 * ouch + 10 * tantrum * yell + 24 * droop * (1 - env(t, SLIDE[0], 99, 0.4, 0.1)) + 30 * beaten + 14 * hark - 8 * sigh_in
                 - 24 * relief * keys(t, [(SIGH[1], 0.25), (LEAN[1], 1.0)]) - 22 * again)
    p['twist'] = 28 * over * (1 if t < FB else 1) + 16 * cool + 10 * shakefob * math.sin(t * 30) * 0 - 20 * toss + 8 * tantrum * math.sin(t * 2 * math.pi * 3.6)
    p['tilt'] = 3.0 * math.sin(2 * math.pi * (t - AGAIN) / 0.8) * (t >= AGAIN) - 5 * cool - 4 * knowing - 3 * sneak * math.sin((t - TIP[0]) * 2 * math.pi / 0.88) + 5 * ouch * math.sin((t - HOPS[0]) * 9)
    p['hunch'] = (0.5 * breathe * env(t, mark('peace', 0.3), mark('peace', 0.85), 0.4, 0.3) + 0.9 * jump + 0.7 * scared + 0.3 * cool + 0.6 * frantic + 0.5 * recoil + 0.5 * shush
                  + 0.9 * sneak + 1.0 * blast + 0.5 * rage + 0.8 * ouch + 0.7 * tantrum - 0.5 * droop + 0.9 * beaten + 0.5 * hark + 0.8 * sigh_in - 0.6 * relief + 1.0 * again)
    p['head_roll'] = (6 * content * math.sin(t * 1.3) + 10 * cool - 8 * knowing - 10 * shakefob - 8 * shush + 6 * listen * math.sin((t - HUSH) * 5) + 10 * droop
                      + 5 * relief - 6 * deadpan + 8 * tantrum * math.sin(t * 2 * math.pi * 3.6 + 1))
    p['head_pitch'] = (-14 * breathe - 12 * jump - 10 * cool + 4 * frantic - 10 * recoil + 6 * shush - 8 * blast + 6 * rage - 14 * ouch * env(t, KICK + 0.3, HOPS[1], 0.1, 0.1)
                       - 6 * tantrum * yell + 12 * droop + 16 * beaten - 12 * sigh_in + 6 * env(t, SIGH[0] + 0.35, SIGH[1], 0.2, 0.2)
                       - 16 * relief * keys(t, [(SIGH[1], 0.0), (LEAN[1], 1.0)]) + 6 * deadpan - 8 * again * (1 - deadpan))
    p['head_yaw'] = 18 * tantrum * math.sin(t * 2 * math.pi * 3.6 * 1.5)

    # ---- the hands (his body's frame)
    R_, L_ = stand_rest(1), stand_rest(-1)
    hip_l = hs((-0.17, 0.02, 0.06), (0.5, -0.6, 0.5), (1, 0, 0.3), 0.6, 0.2)
    hip_r = hs((0.17, 0.02, 0.06), (-0.5, -0.6, 0.5), (-1, 0, 0.3), 0.6, 0.2)
    k = t * 2 * math.pi * 0.9
    wide_l = hs((-0.4, 0.42 + 0.02 * math.sin(k), -0.06), (-0.8, 0.6, 0), (0, 0, 1), 0.05, 0.9)
    wide_r = hs((0.4, 0.42 + 0.02 * math.sin(k), -0.06), (0.8, 0.6, 0), (0, 0, 1), 0.05, 0.9)
    up_l = hs((-0.3, 0.52, 0.12), (-0.3, 1, 0.1), (0, 0, 1), 0.0, 1.0)
    up_r = hs((0.3, 0.5, 0.14), (0.3, 1, 0.1), (0, 0, 1), 0.0, 1.0)
    guard_l = hs((-0.16, 0.26, 0.2), (-0.2, 0.8, 0.5), (0.2, 0, 1), 0.3, 0.8)
    guard_r = hs((0.16, 0.24, 0.2), (0.2, 0.8, 0.5), (-0.2, 0, 1), 0.3, 0.8)
    pocket_r = hs((-0.19, -0.03, 0.03), (0.0, -1, 0.2), (1, 0, 0), 0.8, 0.0)
    show_r = hs((-0.27, 0.42 + 0.02 * math.sin(t * 12) * knowing, 0.14), (-0.1, 1, 0.1), (0.3, 0, 1), 0.85, 0.0)
    press = 0.05 * (pulse(t, CLICK1 - 0.05, 0.16) + pulse(t, CLICK2[0] - 0.05, 0.14) + pulse(t, CLICK2[1] - 0.05, 0.14))
    over_r = hs((-0.22, 0.46 + 0.5 * press, -0.07 - 1.6 * press), (-0.25, 0.25, -1), (0, 1, 0.2), 0.85, 0.0)
    sh = 0.05 * math.sin(t * 2 * math.pi * 7) * shakefob
    ear_fob = hs((-0.2, 0.5 + sh, 0.1), (-0.1, 1, 0.0), (1, 0, 0.2), 0.85, 0.0)
    jb = 0.05 * jab
    aim_l = hs((-0.04, 0.26, 0.4 + jb), (0.1, 0.05, 1), (0, -1, 0), 0.85, 0.0)
    fist_r = hs((0.2, 0.1, 0.08), (0, 0.2, 1), (-1, 0, 0), 0.95, 0.0)
    fist_l = hs((-0.2, 0.1, 0.08), (0, 0.2, 1), (1, 0, 0), 0.95, 0.0)
    fling_a = hs((-0.2, 0.3, 0.25), (-0.2, 0.5, 1), (1, 0, 0), 0.8, 0.0)
    fling_b = hs((-0.3, 0.5, -0.2), (-0.5, 0.5, -1), (0, 1, 0), 0.0, 0.8)
    lips_l = hs((-0.02, 0.44, 0.19), (0.15, 1, 0.0), (1, 0, 0), 0.25, 0.0)
    pt = 0.05 * abs(math.sin((t - PATS[0]) * 2 * math.pi * 2.2)) * env(t, PATS[0], PATS[1], 0.05, 0.05)
    q2 = A.tw_fin(dict(p))
    npt = to_body(q2, NOSE_TIP + vec(-0.06, 0.09, -0.02))
    pat_r = hs(npt + vec(0, pt, 0), (0, -0.1, 1), (0, -1, 0), 0.1, 0.4)
    stay_l = hs((-0.16, 0.2, 0.34), (-0.1, 1, 0.3), (0, 0, 1), 0.0, 0.7)
    stay_r = hs((0.16, 0.2, 0.34), (0.1, 1, 0.3), (0, 0, 1), 0.0, 0.7)
    bob = 0.03 * math.sin((t - TIP[0]) * 2 * math.pi / 0.44)
    paw_l = hs((-0.14, 0.3 + bob, 0.2), (0, -0.5, 1), (0, -1, -0.3), 0.3, 0.2)
    paw_r = hs((0.14, 0.3 - bob, 0.2), (0, -0.5, 1), (0, -1, -0.3), 0.3, 0.2)
    foot_l_ = hs((-0.1, -0.26, 0.3), (0.3, -0.8, 0.5), (0.5, 0, -1), 0.6, 0.2)
    foot_r_ = hs((0.02, -0.24, 0.36), (-0.5, -0.7, 0.4), (-0.5, 0, -1), 0.6, 0.2)
    kk = (t - TANTRUM[0]) * 2 * math.pi * 3.6
    rant_l = hs((-0.24, 0.36 + 0.14 * math.sin(kk), 0.14), (0, 1, 0.2), (1, 0, 0), 0.95, 0.0)
    rant_r = hs((0.24, 0.36 - 0.14 * math.sin(kk), 0.14), (0, 1, 0.2), (-1, 0, 0), 0.95, 0.0)
    hang_l = hs((-0.2, -0.12, 0.06), (0.1, -1, 0.1), (1, 0, 0.1), 0.2, 0.3)
    hang_r = hs((0.2, -0.12, 0.06), (-0.1, -1, 0.1), (-1, 0, 0.1), 0.2, 0.3)
    lift = 0.03 * env(t, BOTH + 0.2, SIGH[0] - 0.3, 0.2, 0.1)
    ear_l = hs((-0.155 - lift, 0.52, 0.03), (0.15, 1, -0.2), (1, 0, 0), 0.25, 0.1)
    ear_r = hs((0.155 + lift, 0.52, 0.03), (-0.15, 1, -0.2), (-1, 0, 0), 0.25, 0.1)
    lap_l = hs((-0.12, 0.05, 0.2), (0.2, -0.1, 1), (0, -1, 0), 0.3, 0.3)
    lap_r = hs((0.12, 0.05, 0.2), (-0.2, -0.1, 1), (0, -1, 0), 0.3, 0.3)
    brow_l = hs((-0.09, 0.705, 0.12), (1, 0.2, 0.0), (0, -0.3, -1), 0.2, 0.0)
    floor_l = hs((-0.24, -0.03, 0.04), (-0.4, 0, 1), (0, -1, 0), 0.2, 0.5)
    floor_r = hs((0.24, -0.03, 0.04), (0.4, 0, 1), (0, -1, 0), 0.2, 0.5)
    stiff_l = hs((-0.26, 0.12, 0.2), (-0.2, 0.6, 1), (0, -1, 0), 0.0, 1.0)
    stiff_r = hs((0.26, 0.12, 0.2), (0.2, 0.6, 1), (0, -1, 0), 0.0, 1.0)
    P = mark('peace')
    p['hl'] = keys(t, [(P + 0.15, L_), (P + 0.6, wide_l), (P + 1.0, wide_l), (ALARM0 - 0.2, hip_l), (ALARM0, hip_l), (ALARM0 + 0.08, up_l), (LANDED, up_l), (LANDED + 0.12, guard_l),
                       (TURN1 + 0.3, guard_l), (FB, L_), (FB + 0.3, hip_l), (TURN2, pocket_r), (TURN2 + 0.3, pocket_r), (SHOW, show_r), (COOL - 0.1, show_r), (COOL + 0.2, over_r),
                       (CLICK2[1] + 0.15, over_r), (SHAKE[0], ear_fob), (SHAKE[1], ear_fob), (NB, aim_l), (YELP, aim_l), (YELP + 0.12, guard_l), (TOSS - 0.3, fling_a),
                       (TOSS - 0.12, fling_a), (TOSS, fling_b), (TOSS + 0.15, fling_b), (SHUSH + 0.25, lips_l), (STAY - 0.1, lips_l), (STAY + 0.15, stay_l), (TIP[0], stay_l),
                       (TIP[0] + 0.25, paw_l), (FOOT, paw_l), (FOOT + 0.07, up_l), (FOOT + 0.45, up_l), (FOOT + 0.65, fist_l), (KB + 0.6, fist_l), (KICK, hs((-0.3, 0.25, -0.1), (-1, 0.3, -0.2), (0, -1, 0), 0.9, 0.0)),
                       (KICK + 0.15, up_l), (HOPS[0] + 0.1, foot_l_), (HOPS[1] - 0.05, foot_l_), (TANTRUM[0] + 0.1, rant_l), (TANTRUM[1], rant_l), (TANTRUM[1] + 0.3, hang_l),
                       (PLONK, hang_l), (EARS + 0.15, ear_l), (SIGH[0] - 0.25, ear_l), (SIGH[0] + 0.1, lap_l), (SIGH[0] + 0.35, lap_l), (SIGH[0] + 0.6, brow_l), (SIGH[1], brow_l),
                       (SIGH[1] + 0.3, floor_l), (AGAIN, floor_l), (AGAIN + 0.06, stiff_l)])
    p['hr'] = keys(t, [(P + 0.15, R_), (P + 0.6, wide_r), (P + 1.0, wide_r), (ALARM0 - 0.2, hip_r), (ALARM0, hip_r), (ALARM0 + 0.08, up_r), (LANDED, up_r), (LANDED + 0.12, guard_r),
                       (TURN1 + 0.3, guard_r), (FB, R_), (FB + 0.3, hip_r), (NB - 0.2, hip_r), (NB - 0.1, fist_r), (YELP, fist_r), (YELP + 0.12, guard_r), (TOSS, fist_r),
                       (SHUSH, fist_r), (PATS[0], pat_r), (PATS[1], pat_r), (STAY + 0.15, stay_r), (TIP[0], stay_r), (TIP[0] + 0.25, paw_r), (FOOT, paw_r), (FOOT + 0.07, up_r),
                       (FOOT + 0.45, up_r), (FOOT + 0.65, fist_r), (KB + 0.6, fist_r), (KICK, hs((0.28, 0.3, 0.2), (0.5, 0.5, 1), (0, -1, 0), 0.9, 0.0)), (KICK + 0.15, up_r),
                       (HOPS[0] + 0.1, foot_r_), (HOPS[1] - 0.05, foot_r_), (TANTRUM[0] + 0.1, rant_r), (TANTRUM[1], rant_r), (TANTRUM[1] + 0.3, hang_r), (PLONK, hang_r),
                       (EARS + 0.15, ear_r), (SIGH[0] - 0.25, ear_r), (SIGH[0] + 0.1, lap_r), (SIGH[1] + 0.3, floor_r), (AGAIN, floor_r), (AGAIN + 0.06, stiff_r)])
    return A.tw_fin(p)


def since(t):
    """The last time before t he was put somewhere else (None: never)."""
    c = [x for x in CUTS if x <= t]
    return c[-1] if c else None


def tw_now(t):
    return A.tw_alive(tw_raw, t, since=since(t))


def fob_at(t, tp, out):
    """The key fob's frame (world), or None: in his hand from the pocket to the throw, then through the air."""
    if t < TURN2 + 0.25 or t > TOSS + 0.5:
        return None
    key = 'hand_l'
    root = out['root']

    def w(v, k=0.0):
        return (root @ np.append(np.asarray(v, float), k))[:3]
    fw, pn = unit(w(tp[key + '_fw'])), unit(w(tp[key + '_palm']))
    x = unit(np.cross(pn, fw))
    m = np.eye(4); m[:3, 0] = x; m[:3, 1] = -pn if key == 'hand_r' else -pn; m[:3, 2] = fw
    m[:3, 3] = out[key] + fw * 0.035 + pn * 0.02
    if t > TOSS:
        u = t - TOSS
        m[:3, 3] = m[:3, 3] * 0 + out['toss0'] + vec(0.9, 2.2, -4.2) * u + vec(0, -4.9, 0) * u * u
        m = m @ Rx(900 * u)
    return m


_TOSS0 = []


def glow_post(lamps, gain=1.0, least=1.5):
    """Over the rendered picture: a soft glow round each lit lamp that isn't hidden."""
    def post(s, rgb, depth):
        h, w = depth.shape
        img = rgb.copy()
        yy, xx = np.mgrid[0:h, 0:w]
        for (pos, lit, col), (px, py, pz) in zip(lamps, A.project(s, [l[0] for l in lamps])):
            if lit < 0.05 or pz <= 0 or not (0 <= px < w and 0 <= py < h):
                continue
            seen = depth[int(py), int(px)]
            if seen > 0 and seen < pz - 0.12:
                continue
            r = max(least, 0.045 * h / (pz * math.tan(math.radians(s.fov) / 2)))
            g = np.exp(-((xx - px) ** 2 + (yy - py) ** 2) / (2 * r * r))
            img += g[:, :, None] * np.asarray(col)[None, None, :] * 0.7 * gain * lit
        return img
    return post


def frame(i, size=(640, 400), ss=3):
    name, k, n = shot_of(i)
    s, t, F = A.stage(i, size, ss)
    u = k / FPS
    L = n / FPS
    shake, show = car_shake(t)
    cm = A.draw_ferry(s, F, shake, lamps=False)
    lamps = M4.car_lamps(s, cm, show['head'], show['al'], show['ar'])
    tp = tw_now(t)
    with s.push(F):
        out = A.draw_twinsen(s, tp)
        out['root'] = F @ A.tw_root(tp) @ T(0, 0.0 if tp['sit'] else tp['hip'], 0)
        if t >= TOSS and not _TOSS0:
            tq = tw_now(TOSS)
            sc = Scene(8, 8, 1); M.materials(sc); M4.materials(sc)
            _TOSS0.append(A.draw_twinsen(sc, tq)['hand_l'])
        if _TOSS0:
            out['toss0'] = (F @ np.append(_TOSS0[0], 1.0))[:3]
        fm = fob_at(t, tp, out)
        if fm is not None:
            M4.key_fob(s, np.linalg.inv(s.M) @ fm @ Sc(1.5), press=1.0 if any(abs(t - c) < 0.05 for c in (CLICK1, CLICK2[0], CLICK2[1])) else 0.0)
        # a gull on the car, until the alarm; one over the ferry at the end
        perch = vec(0.47, D + 0.665, 0.32)
        if t < ALARM0:
            ty, tr = A.tick(t, 9, 1.0, 1.0)
            A.draw_gull(s, 'g', dict(pos=perch, yaw=200.0, size=1.1, head_yaw=ty * 3, head_roll=tr))
        elif t < ALARM0 + 1.6:
            v = t - ALARM0
            g = dict(pos=perch + vec(-1.6 * v, 0.25 + 2.6 * v - 0.5 * v * v, 1.2 * v), yaw=-50.0, size=1.1, beak=0.8)
            g.update(M4.flying((v * 5.0) % 1.0, amp=1.3)); g['pitch'] = 30.0
            A.draw_gull(s, 'g', g)
        if name == 'away':
            for j in range(2):
                A.draw_gull(s, 'k%d' % j, A.sky_gull(j + 3, t))

    behind, ahead = 'desert', 'citadel'
    if name == 'sea':
        e0, tg = vec(-9.6, 2.0, -8.4), vec(-0.1, 1.05, -1.2)
        s.look(e0 + vec(1.3, -0.1, 1.0) * (u / L), tg, 30)
        A.place_island(s, behind, e0, tg, -13.0, A.ISLANDS[behind][4] * 1.3, A.SPEED * u)
    elif name == 'peace':
        s.look(vec(-1.2, 1.22, -5.0 + 0.1 * u / L), (-0.22, 1.72 + 0.7 * (tp['y'] - D), -2.25), 28)
    elif name == 'fob':
        s.look(vec(-0.85, 1.2, -4.5 + 0.2 * u / L), (-0.3, 1.6, -1.7), 27)
    elif name == 'lamp':
        s.look(vec(0.36 + 0.04 * u / L, 1.2, -0.5), (1.05, 1.49, 0.2), 58)
    elif name == 'nose':
        s.look(vec(0.75, 1.3, -2.4 + 0.1 * u / L), (0.98, 1.52, 0.2), 33)
    elif name == 'tiptoe':
        s.look(vec(0.2, 1.2, -2.5), (lerp(0.95, tp['x'], 0.6), tp['y'] + 0.78, tp['z']), 46)        # (up with him as he jumps)
    elif name == 'kick':
        s.look(vec(0.7, 1.3, -2.45), (0.95, 1.6 + 0.6 * (tp['y'] - D), 0.2), 38)
    elif name == 'giveup':
        dn = keys(t, [(SLIDE[0], 0.0), (SLIDE[1] + 0.2, 1.0)])
        s.look(vec(-0.7, 1.05, -2.5 + 0.1 * u / L), (-0.02, lerp(1.7, 1.32, ease(dn)), -0.7), lerp(54, 44, ease(dn)))
    elif name == 'relief':
        s.look(vec(-0.3, 1.05, -2.9 + 0.12 * u / L), (-0.0, 1.36, -0.7), 27)
    elif name == 'away':
        back = A.SPEED * 0.8 * max(0.0, u) ** 1.1
        e0, t0 = vec(-4.4, 1.3, -8.0), vec(-0.4, 1.2, -1.0)
        s.look(e0 + vec(0, 0.1 * u, -back), t0 + vec(0, 0, -back * 0.25), 38)
        A.place_island(s, ahead, e0, t0, -4.0, A.ISLANDS[ahead][4], A.SPEED * u)
    if i < 5:
        s.fade = min(s.fade, (i + 1) / 6.0)
    s.post = glow_post(lamps, 1.6, 3.0 * size[1] / 400) if name in ('away', 'sea') else glow_post(lamps)
    return s


def _post(s, rgb, depth):
    return s.post(s, rgb, depth)


if __name__ == '__main__':
    A.run(sys.argv[1:], frame, TOTAL, __doc__, post=_post, tag='f5')
