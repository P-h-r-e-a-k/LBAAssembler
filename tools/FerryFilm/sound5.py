"""Ferry film 3's sound ("The Car Alarm", film5.py): the sea, the engine and film 1's jig for the calm; the car's alarm,
which is arithmetic and reads film5.ALARM as the lamps do -- a toy two-tone wail, yelps when he clicks at it, a purr when he
strokes it, a blaring horn as his foot comes down, a little horn tune when he kicks it, everything at once for his tantrum,
a run-down, one last "meep", and the wail again at the end. It is kept soft-edged (no harmonics above 3 kHz) and well under
the level of film 1's loudest moment: an alarm that is funny and not painful.

    soundtrack() -> int16 stereo samples (interleaved) at 22,050 Hz for the whole film
    sound5.py <out.wav>     writes it as a .wav to listen to

No words. The gull is a recording where the sounds folder has them (see sound4.py).
"""
import math
import sys
import wave
import numpy as np
import film5 as F
from sound1 import RATE, secs, shaped_noise, lowpass, env, saw, note_freq, Mix, squeak, squeezebox, bass, jig, EIGHTH
from sound2 import pizz, bassoon, bandpass, celesta
from sound4 import gull_cry, ambience, flaps, thump, ting, clack, swish, slide, bump, master

ALARM_VOL = 0.17         # the wail's level in the mix (the sea is 0.16, the engine 0.20)


def _tone(f, a, bright=2600.0, odd=True):
    """A tone of pitch f (Hz, per sample) and loudness a (per sample): a hollow toy horn, nothing above `bright`."""
    ph = 2 * np.pi * np.cumsum(f) / RATE
    y = np.zeros(len(f))
    for k in (1, 3, 5, 7) if odd else (1, 2, 3, 4, 5, 6):
        y += np.sin(k * ph) / k * (f * k < bright)
    return lowpass(y, bright) * a


def _gate(n, edge=0.008):
    g = np.ones(n)
    k = max(1, min(n // 2, int(edge * RATE)))
    g[:k] = np.linspace(0, 1, k); g[-k:] = np.linspace(1, 0, k)
    return g


def _steps(u, period, on):
    """1 while the phase of `period` is under `on`, with soft edges."""
    ph = (u / period) % 1.0
    return np.clip(np.minimum(ph, on - ph) * period / 0.008, 0, 1)


def alarm_part(kind, L):
    """The alarm's sound for one row of film5.ALARM, L seconds long (mono)."""
    n = int(L * RATE)
    u = np.arange(n) / RATE
    if kind == 'weeoo':
        ph = (u / 0.8) % 1.0
        f = np.where(ph < 0.5, 620 + 300 * np.sin(np.pi * ph / 0.5 * 0.5), 920 - 400 * np.sin(np.pi * (ph - 0.5) / 0.5 * 0.5))
        y = _tone(f * (1 + 0.012 * np.sin(2 * np.pi * 6 * u)), 0.85 + 0.15 * np.sin(2 * np.pi * u / 0.4))
    elif kind == 'yelp':
        ph = (u / 0.24) % 1.0
        y = _tone(560 + 720 * ph ** 0.7, _steps(u, 0.24, 0.8) * 0.95)
    elif kind == 'purr':
        fade = np.clip(1.0 - u / L, 0, 1)
        ph = (u / 1.1) % 1.0
        a = np.sin(np.pi * np.clip(ph / 0.32, 0, 1)) ** 2 * (0.3 + 0.5 * fade)
        y = _tone(330 + 40 * np.sin(2 * np.pi * ph / 0.32) + 0 * u, a * (0.75 + 0.25 * np.sin(2 * np.pi * 24 * u)), 1500.0)
    elif kind == 'blare':
        a = _steps(u, 0.42, 0.6)
        y = (_tone(np.full(n, 349.0), a, 2200.0, odd=False) + _tone(np.full(n, 440.0), a, 2200.0, odd=False) * 0.8) * 0.8
    elif kind == 'tune':
        y = np.zeros(n)
        for b, ln, nm in ((0, 0.8, 'C5'), (1, 0.8, 'C5'), (2, 0.8, 'C5'), (3, 1.4, 'F5'), (4.5, 2.5, 'A5')):
            a0 = int(b * 0.2 * RATE); k = min(n - a0, int(ln * 0.2 * RATE))
            if k > 0:
                f = note_freq(nm)
                y[a0:a0 + k] += (_tone(np.full(k, f), _gate(k), 2800.0, odd=False) + 0.6 * _tone(np.full(k, f * 1.26), _gate(k), 2800.0, odd=False)) * 0.6
    elif kind == 'all':
        ph = (u / 0.3) % 1.0
        wail = _tone(620 + 420 * ph, np.full(n, 0.6))
        honk = _tone(np.full(n, 392.0), _steps(u, 0.2, 0.55), 2200.0, odd=False) * 0.45
        chirp = _tone(900 + 500 * ((u / 0.11) % 1.0), _steps(u + 0.05, 0.22, 0.35) * 0.3)
        y = wail + honk + chirp
    elif kind == 'die':
        w = u / L
        rate = 1.0 - 0.8 * w ** 1.3                                   # (a record slowing under a thumb)
        ph = (np.cumsum(rate) / RATE / 0.3) % 1.0
        y = _tone((620 + 420 * ph) * (1.0 - 0.72 * w ** 1.5), (1.0 - w) ** 0.6 * 0.8, 2200.0)
    elif kind == 'meep':
        y = _tone(np.full(n, 1040.0) * (1 + 0.1 * u / max(L, 1e-3)), _gate(n, 0.01) * 0.6)
    else:
        y = np.zeros(n)
    return y * _gate(n)


def shh(dur=0.7, vol=1.0):
    """Shhh."""
    t = secs(dur)
    return shaped_noise(len(t), 2200, 6500, -0.2) * env(len(t), 0.08, 0.1, 0.8, 0.25) * vol


def sigh(dur=0.75, vol=1.0):
    """A long breath out."""
    t = secs(dur)
    return bandpass(shaped_noise(len(t), 300, 2600, -0.5), 350, 1900) * np.sin(np.pi * (t / dur) ** 0.6) ** 2 * vol


def clang(vol=1.0):
    """A boot on a bumper."""
    t = secs(0.5)
    y = sum(np.sin(2 * np.pi * f * t + i) * np.exp(-t * d) for i, (f, d) in enumerate(((310, 9), (742, 13), (1190, 18), (1730, 26))))
    return y * 0.4 * vol


def soundtrack():
    total = F.TOTAL / F.FPS
    mix = Mix(total)
    n = len(mix.l)
    m = F.mark

    far = np.ones(n)
    a = int(F.AB * RATE)
    far[a:] = np.clip(1.0 - (np.arange(n - a) / RATE) * 0.25, 0.3, 1)
    far = lowpass(far, 2.0)
    ambience(mix, n, far)

    # the calm: the jig, a gull on the car's roll bar; all of it cut off by the alarm
    jm = Mix(total)
    jig(jm, 0.2, int(F.ALARM0 / (6 * EIGHTH)) + 1, 0.75)
    cut = int((F.ALARM0 - 0.02) * RATE); fade = int(0.05 * RATE)
    gate = np.ones(n); gate[cut:] = 0; gate[cut - fade:cut] = np.linspace(1, 0, fade)
    mix.l += jm.l * gate; mix.r += jm.r * gate
    mix.add(0.6, gull_cry('Seagull_Ambient_6'), 0.10, 0.5)
    mix.add(m('peace') + 0.5, sigh(0.9), 0.10, -0.2)

    # ---- the alarm
    al = np.zeros(n)
    for a0, b0, kind in F.ALARM:
        y = alarm_part(kind, min(b0, total) - a0)
        i = int(a0 * RATE)
        k = min(len(y), n - i)
        al[i:i + k] += y[:k]
    al *= ALARM_VOL * (0.45 + 0.55 * far)            # (from the far shot at the end it is half as loud)
    mix.l += al * 0.93; mix.r += al * 1.07

    # the first fright
    flaps(mix, F.ALARM0 + 0.03, 5, 0.1, 0.2, 0.2)
    mix.add(F.ALARM0 + 0.08, gull_cry('Seagull_Hit_2'), 0.16, 0.2)
    mix.add(F.ALARM0 + 0.02, slide(380, 1100, 0.2), 0.10, -0.2)
    mix.add(F.LANDED, bump(), 0.3, -0.2)
    mix.add(F.BACK, pizz(note_freq('E4')), 0.25, -0.2)

    # the fob: out of the pocket (a little flourish), a click over his shoulder... nothing. A peek. Click, click. He shakes it
    mix.add(F.SHOW - 0.1, celesta(note_freq('E6'), 0.8), 0.11, -0.2)
    mix.add(F.SHOW, celesta(note_freq('A6'), 0.8), 0.11, -0.1)
    for c in (F.CLICK1, F.CLICK2[0], F.CLICK2[1]):
        mix.add(c, clack(0.8, 3200), 0.2, -0.1)
    mix.add(F.PEEK, pizz(note_freq('B3')), 0.25, -0.2)
    k = 0
    while F.SHAKE[0] + 0.05 + k / 7.0 < F.SHAKE[1]:
        mix.add(F.SHAKE[0] + 0.05 + k / 7.0, clack(0.4, 4200 - 300 * (k % 2)), 0.10, -0.1)
        k += 1
    # nose to nose: frantic clicks; it yelps; the fob goes over the side
    k = 0
    while F.NB + 0.04 + k / 6.5 < F.YELP:
        mix.add(F.NB + 0.04 + k / 6.5, clack(0.8, 3200), 0.2, 0.3)
        k += 1
    mix.add(F.TOSS - 0.06, swish(0.25), 0.3, 0.2)
    g = secs(0.3)
    mix.add(F.TOSS + 0.75, shaped_noise(len(g), 400, 3000) * np.exp(-g * 14) + np.sin(2 * np.pi * (300 + 500 * g) * g) * np.exp(-g * 20), 0.10, -0.7)
    mix.add(F.SHUSH + 0.05, shh(0.6), 0.14, 0.3)
    k = 0
    while F.PATS[0] + k / 4.4 < F.PATS[1]:
        mix.add(F.PATS[0] + k / 4.4 + 0.1, thump(0.6, 300.0), 0.12, 0.3)
        k += 1
    # the tiptoe on plucked strings; it falls silent; his foot in the air -- a creak
    k = 0
    for nm in ['A3', 'C4', 'E4', 'C4', 'A3', 'B3']:
        at = F.TIP[0] + 0.1 + k * 0.44
        if at < F.HUSH + 0.05:
            mix.add(at, pizz(note_freq(nm)), 0.34, 0.1)
        k += 1
    mix.add(F.HUSH + 0.15, pizz(note_freq('E5')), 0.2, 0.1)
    mix.add(F.FOOT - 0.32, squeak(up=False), 0.06, 0.1)
    mix.add(F.FOOT - 0.01, thump(0.5, 200.0), 0.15, 0.1)
    mix.add(F.FOOT + 0.05, slide(420, 1250, 0.22), 0.10, -0.1)
    mix.add(F.FOOT + 0.52, bump(), 0.3, 0.0)

    # the kick: the wind-up, boot on bumper, his foot: hop, hop, hop; the tantrum's stamping
    mix.add(F.WINDK[0], slide(240, 400, F.KICK - F.WINDK[0] - 0.1), 0.07, 0.2)
    mix.add(F.KICK - 0.1, swish(0.14), 0.3, 0.2)
    mix.add(F.KICK, thump(1.0, 130.0), 0.4, 0.2)
    mix.add(F.KICK, clang(), 0.22, 0.2)
    mix.add(F.KICK + 0.14, slide(700, 1200, 0.25, 1.0, 0.05), 0.10, 0.3)
    k = 0
    while F.HOPS[0] + 0.3 + k / 3.2 < F.HOPS[1]:
        mix.add(F.HOPS[0] + 0.3 + k / 3.2, thump(0.8, 210.0), 0.22, 0.35)
        mix.add(F.HOPS[0] + 0.3 + k / 3.2, pizz(note_freq(['G3', 'Bb3', 'G3', 'C4'][k % 4])), 0.2, 0.35)
        k += 1
    k = 0
    while F.TANTRUM[0] + k / 7.2 < F.TANTRUM[1]:
        mix.add(F.TANTRUM[0] + k / 7.2, thump(0.9, 150.0 + 30 * (k % 2)), 0.26, 0.3 - 0.2 * (k % 2))
        k += 1
    # he gives up: down the wheel on a falling whistle, his seat on the deck. The alarm runs down by itself. Meep. One eye
    mix.add(F.TANTRUM[1] + 0.05, bassoon(note_freq('E3'), 0.35, ), 0.2, 0.0)
    mix.add(F.SLIDE[0], slide(700, 260, F.SLIDE[1] - F.SLIDE[0]), 0.10, 0.0)
    mix.add(F.PLONK, bump(), 0.4, 0.0)
    mix.add(F.ONE_EYE, pizz(note_freq('E4')), 0.25, 0.0)
    mix.add(F.BOTH + 0.05, pizz(note_freq('G#4')), 0.25, 0.0)
    # silence but for the sea. A look up at it; a great sigh; a few bars of the calm come back as he leans...
    mix.add(F.OVER[0] + 0.05, pizz(note_freq('B4')), 0.2, 0.0)
    mix.add(F.SIGH[0] + 0.3, sigh(0.9), 0.3, 0.0)
    jm2 = Mix(total)
    j0 = F.SIGH[0] + 0.5
    jig(jm2, j0, int((F.AGAIN - j0) / (6 * EIGHTH)) + 1, 0.6)
    cut = int((F.AGAIN - 0.02) * RATE)
    g2 = np.ones(n); g2[cut:] = 0; g2[cut - fade:cut] = np.linspace(1, 0, fade)
    a2 = int(j0 * RATE); k2 = int(0.5 * RATE); g2[:a2] = 0; g2[a2:a2 + k2] = np.linspace(0, 1, k2)
    mix.l += jm2.l * g2; mix.r += jm2.r * g2
    mix.add(F.AGAIN - 0.07, thump(0.7, 140.0), 0.25, 0.0)
    mix.add(F.DEADPAN + 0.3, bassoon(note_freq('D3'), 0.3), 0.2, -0.1)
    mix.add(F.DEADPAN + 0.62, bassoon(note_freq('Ab2'), 0.5), 0.22, -0.1)
    # the ferry sails on, wailing; the gulls laugh
    mix.add(F.AB + 0.4, gull_cry('Seagull_Ambient_3'), 0.13, -0.5)
    mix.add(F.AB + 1.2, gull_cry('Seagull_Ambient_7'), 0.12, 0.4)
    return master(mix, total)


if __name__ == '__main__':
    pcm = soundtrack()
    with wave.open(sys.argv[1], 'wb') as w:
        w.setnchannels(2); w.setsampwidth(2); w.setframerate(RATE)
        w.writeframes(pcm.tobytes())
    print('wrote', sys.argv[1], len(pcm) // 2 / RATE, 's')
