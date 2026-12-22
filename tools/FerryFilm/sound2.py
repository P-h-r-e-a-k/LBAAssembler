"""Film 2's sound (SPELL1), made from nothing but arithmetic, as film 1's (no recordings, none of the game's samples): the wind
and the rain on the lighthouse's top, the sea far below, thunder far off; the cork squeaking and popping, the little storm
fizzing in its pot; a sneaky pizzicato for the Wizard's pot, a celesta's sparkle for its magic, a rising whoosh as he pours it
up, the lightning's crackle and the thunder's crack as they jump (a sproing for Twinsen's pony tail); the rain easing, a glassy
shimmer for the lights over the gap, cut off as Twinsen looks; a bassoon's shrug, the pot's taps, and a little tune to go out.

    soundtrack() -> int16 stereo samples (interleaved) at 22,050 Hz for the whole film
    sound2.py <out.wav>     writes it as a .wav to listen to

No words are spoken (the game's own lines follow the film). Timed against film2's marks.
"""
import math
import sys
import wave
import numpy as np
import film2 as F
from sound1 import RATE, secs, shaped_noise, lowpass, env, saw, note_freq, Mix, squeak

rng = np.random.default_rng(2026)


def bandpass(x, lo, hi):
    f = np.fft.rfftfreq(len(x), 1 / RATE)
    g = 1 / (1 + (lo / np.maximum(f, 1e-3)) ** 4) / (1 + (f / hi) ** 4)
    return np.fft.irfft(np.fft.rfft(x) * g, len(x))


def follow(fn, n, step=0.02):
    """A control signal: fn(t) sampled every `step` seconds and smoothly joined, n samples long."""
    ts = np.arange(0, n / RATE + step, step)
    v = np.array([fn(t) for t in ts], float)
    return np.interp(np.arange(n) / RATE, ts, v)


# ---------------------------------------------------------------- the instruments
def pizz(freq, vol=1.0, dur=0.6):
    """A plucked string (Karplus-Strong), short and woody."""
    n = int(dur * RATE)
    p = max(2, int(RATE / freq))
    buf = rng.uniform(-1, 1, p)
    buf = lowpass(np.concatenate([buf] * 4), 3000)[:p]
    out = np.zeros(n)
    for i in range(n):
        out[i] = buf[i % p]
        buf[i % p] = 0.5 * (buf[i % p] + buf[(i + 1) % p]) * 0.992
    return out * env(n, 0.002, 0.0, 1.0, 0.05) * vol


def celesta(freq, dur=1.2, vol=1.0):
    t = secs(dur)
    y = np.sin(2 * np.pi * freq * t) + 0.35 * np.sin(2 * np.pi * freq * 4 * t) * np.exp(-t * 9) + 0.12 * np.sin(2 * np.pi * freq * 2.76 * t) * np.exp(-t * 5)
    return y * np.exp(-t * 3.2) * env(len(t), 0.002, 0, 1, 0.05) * vol


def clarinet(freq, dur, vol=1.0):
    t = secs(dur + 0.06)
    vib = 1 + 0.004 * np.sin(2 * np.pi * 5.2 * t) * np.clip(t / 0.3, 0, 1)
    ph = 2 * np.pi * freq * np.cumsum(vib) / RATE
    y = np.sin(ph) + 0.33 * np.sin(3 * ph) + 0.16 * np.sin(5 * ph) + 0.07 * np.sin(7 * ph)
    y = lowpass(y, 2400)
    return y * env(len(t), 0.03, 0.08, 0.8, 0.06) * vol


def bassoon(freq, dur, vol=1.0, bend=0.0):
    t = secs(dur)
    f = freq * (1 + bend * (t / dur) ** 2)
    ph = 2 * np.pi * np.cumsum(f) / RATE
    y = saw(ph) + 0.4 * np.sin(ph)
    y = lowpass(y, 900)
    return y * env(len(t), 0.03, 0.1, 0.75, min(0.15, dur * 0.4)) * vol


def pad(freqs, dur, vol=1.0, attack=0.8, release=1.0, cutoff=1400):
    """Strings, bowed softly: detuned saws, a slow swell."""
    t = secs(dur)
    y = 0
    for f in freqs:
        for d in (0.997, 1.0, 1.004):
            y = y + saw(2 * np.pi * f * d * t + rng.uniform(0, 6))
    y = lowpass(y / (3 * len(freqs)), cutoff)
    return y * env(len(t), attack, 0.2, 0.85, release) * vol


def glass(freq, dur, vol=1.0, glide=0.0):
    """The lights' shimmer: a pure tone with a slow wobble and its octave, beating against a twin a hair away."""
    t = secs(dur)
    f = freq * (1 + glide * t / dur) * (1 + 0.004 * np.sin(2 * np.pi * 4.3 * t))
    ph = 2 * np.pi * np.cumsum(f) / RATE
    y = np.sin(ph) + 0.6 * np.sin(ph * 1.003 + 1) + 0.25 * np.sin(2 * ph) * (0.5 + 0.5 * np.sin(2 * np.pi * 0.7 * t))
    return y * env(len(t), 0.35, 0.3, 0.8, 0.4) * vol


def drum_roll(dur, vol=1.0, rise=True):
    """A soft timpani roll: low thumps fast, swelling."""
    n = int(dur * RATE)
    t = np.arange(n) / RATE
    y = np.zeros(n)
    k = 0.0
    while k < dur:
        a = int(k * RATE)
        m = min(n - a, int(0.25 * RATE))
        tt = np.arange(m) / RATE
        y[a:a + m] += np.sin(2 * np.pi * 70 * tt + rng.uniform(0, 6)) * np.exp(-tt * 9) * rng.uniform(0.7, 1.0)
        k += 0.055
    y += 0.3 * shaped_noise(n, 40, 200)
    return y * ((t / dur) ** 1.5 if rise else 1.0) * vol


def timp(freq, vol=1.0):
    t = secs(1.4)
    f = freq * (1 + 0.15 * np.exp(-t * 30))
    ph = 2 * np.pi * np.cumsum(f) / RATE
    return (np.sin(ph) + 0.3 * shaped_noise(len(t), 60, 400) * np.exp(-t * 20)) * np.exp(-t * 2.8) * vol


# ---------------------------------------------------------------- the effects
def cork_squeak(n_turns=4, vol=1.0):
    """The cork worked in its neck: rubbery squeaks."""
    out = []
    for i in range(n_turns):
        dur = 0.09
        t = secs(dur)
        f = (700 + 260 * (i % 2)) * (1 + 0.25 * (t / dur)) + 40 * np.sin(2 * np.pi * 70 * t)
        ph = 2 * np.pi * np.cumsum(f) / RATE
        out.append((np.sin(ph) + 0.5 * np.sin(2 * ph)) * env(len(t), 0.01, 0.02, 0.8, 0.03))
        out.append(np.zeros(int(0.04 * RATE)))
    return np.concatenate(out) * vol


def pop(vol=1.0):
    t = secs(0.25)
    f = 900 * np.exp(-t * 14) + 260
    ph = 2 * np.pi * np.cumsum(f) / RATE
    click = shaped_noise(len(t), 800, 7000) * np.exp(-t * 120)
    return (np.sin(ph) * np.exp(-t * 18) + 0.8 * click) * vol


def crackle(n, density=60, vol=1.0, lo=1500, hi=7000):
    """Sparks: tiny clicks at random, `density` a second."""
    y = np.zeros(n)
    k = rng.random(n) < density / RATE
    y[k] = rng.uniform(-1, 1, k.sum())
    y = bandpass(y, lo, hi)
    return y / (np.abs(y).max() + 1e-9) * vol


def whoosh(dur, vol=1.0, up=True):
    """Air rushing upward: noise through a band sweeping up."""
    n = int(dur * RATE)
    x = rng.standard_normal(n)
    out = np.zeros(n)
    step = 1024
    for a in range(0, n, step):
        f = a / n
        c = 300 * (12 ** f) if up else 3600 / (12 ** f)
        seg = x[max(0, a - step):a + 2 * step]
        b = bandpass(seg, c * 0.6, c * 1.6)
        out[a:a + step] = b[a - max(0, a - step):a - max(0, a - step) + min(step, n - a)]
    t = np.arange(n) / RATE
    return out / (np.abs(out).max() + 1e-9) * np.sin(np.pi * np.clip(t / dur, 0, 1)) ** 0.7 * vol


def thunder_crack(vol=1.0, far=0.0):
    """Thunder: a crack (near: sharp, bright) and its long rolling rumble; `far` 0 near .. 1 far off (dull, slow)."""
    dur = 4.5 + 2 * far
    n = int(dur * RATE)
    t = np.arange(n) / RATE
    crack = shaped_noise(n, 300 if far < 0.5 else 80, 9000 * (1 - 0.85 * far)) * np.exp(-t * (14 - 10 * far)) * (1 - np.exp(-t * 400))
    rum = shaped_noise(n, 25, 260 - 120 * far)
    rolls = 0.55 + 0.45 * np.sin(2 * np.pi * 1.7 * t + 1) * np.sin(2 * np.pi * 0.6 * t)
    rumble = rum * rolls * np.exp(-t * (0.9 - 0.3 * far)) * (1 - np.exp(-t * (30 - 25 * far)))
    return (crack * (1 - far) * 1.2 + rumble * 1.4) * vol


def sizzle(dur, vol=1.0):
    """The bolt's own crackle, sharp, before its thunder."""
    n = int(dur * RATE)
    t = np.arange(n) / RATE
    return crackle(n, 900, 1.0, 1200, 9000) * np.exp(-t * 4) * vol + shaped_noise(n, 2000, 9000) * np.exp(-t * 9) * 0.4 * vol


def sproing(vol=1.0):
    t = secs(0.6)
    f = 220 * (1 + 0.9 * np.exp(-t * 6) * np.cos(2 * np.pi * 9 * t))
    ph = 2 * np.pi * np.cumsum(f) / RATE
    return (np.sin(ph) + 0.3 * np.sin(2 * ph)) * np.exp(-t * 5) * vol


def tok(vol=1.0):
    """A knuckle on a glazed pot."""
    t = secs(0.18)
    y = np.sin(2 * np.pi * 1040 * t) * np.exp(-t * 40) + 0.5 * np.sin(2 * np.pi * 2350 * t) * np.exp(-t * 60)
    return (y + 0.4 * shaped_noise(len(t), 1500, 6000) * np.exp(-t * 150)) * vol


def flap(vol=1.0):
    """A wet ear flapping: a soft slap with a spray."""
    t = secs(0.16)
    return (shaped_noise(len(t), 300, 2500) * np.exp(-t * 45) + 0.5 * shaped_noise(len(t), 3000, 9000) * np.exp(-t * 20)) * vol


# ---------------------------------------------------------------- the music
BEAT = 0.6           # 100 a minute


def sneak(mix, start, beats, vol=1.0):
    """The pot's tune: a pizzicato walk in D minor, celesta sparks on the off-beats."""
    walk = ['D3', 'F3', 'A3', 'F3', 'D3', 'E3', 'F3', 'G#3', 'A3', 'C4', 'A3', 'F3', 'E3', 'D3', 'C#3', 'E3']
    for k in range(beats):
        at = start + k * BEAT
        mix.add(at, pizz(note_freq(walk[k % len(walk)])), 0.5 * vol, -0.2)
        if k % 2 == 1:
            mix.add(at + BEAT * 0.5, celesta(note_freq(['A5', 'D6', 'F6', 'E6'][(k // 2) % 4]), 0.6), 0.10 * vol, 0.35)


def flourish(mix, at, notes, gap=0.06, vol=1.0, pan=0.3):
    for i, nm in enumerate(notes):
        mix.add(at + i * gap, celesta(note_freq(nm), 1.4), vol, pan)


def soundtrack():
    total = F.TOTAL / F.FPS
    mix = Mix(total)
    n = len(mix.l)
    t = np.arange(n) / RATE
    m = F.mark

    # the weather: the wind (gusting as the picture's does, easing with the rain), the rain (as much as the picture's), the sea
    gust = follow(lambda x: F.gust(x), n)
    rain = follow(F.rain_at, n)
    ease = 0.55 + 0.45 * (rain - 0.3) / 0.7
    for pan, k in ((-0.6, 0.0), (0.6, 2.3)):
        w = shaped_noise(n, 180, 1400, -0.3) * (0.35 + 0.65 * np.roll(gust, int(k * RATE)))
        mix.add(0, w * ease, 0.13, pan)
    howl = np.zeros(n)
    ph = 2 * np.pi * np.cumsum(420 + 160 * gust + 30 * np.sin(2 * np.pi * 0.3 * t)) / RATE
    howl = bandpass(shaped_noise(n, 200, 3000), 300, 900) * 0.5 + 0.25 * np.sin(ph) * shaped_noise(n, 2, 12)
    mix.add(0, howl * gust ** 2 * ease, 0.07, -0.3)
    for pan in (-0.8, 0.8):
        hiss = shaped_noise(n, 2500, 9500) * (0.8 + 0.2 * shaped_noise(n, 1, 6))
        mix.add(0, hiss * rain, 0.075, pan)
        mix.add(0, crackle(n, 260, 1.0, 1500, 8000) * rain, 0.05, pan)
    # (on the umbrella, near, in the shots on the balcony)
    near = follow(lambda x: 0.0 if F.shot_of(int(x * F.FPS))[0] in ('storm', 'bolt', 'sky', 'gone') else 1.0, n)
    near = lowpass(near, 4.0)
    mix.add(0, crackle(n, 90, 1.0, 400, 2500) * rain * near, 0.10, 0.1)
    sea = shaped_noise(n, 60, 500, -0.4) * (0.6 + 0.4 * np.sin(2 * np.pi * 0.11 * t))
    mix.add(0, sea, 0.10, 0.0)

    # thunder far off as it opens, and later once more, quieter
    mix.add(1.3 + 1.6, thunder_crack(far=1.0), 0.28, -0.4)
    mix.add(3.4 + 1.4, thunder_crack(far=0.9), 0.20, 0.5)
    mix.add(m('sky', 1.6) + 1.2, thunder_crack(far=1.0), 0.14, 0.3)
    mix.add(m('end', 2.6) + 1.5, thunder_crack(far=1.0), 0.10, -0.5)

    # the pot: his tune as he shows it off, the cork worked and popped, the storm fizzing in it
    sneak(mix, m('pot', 0.25), 10, 0.8)
    mix.add(F.POP - 0.56, cork_squeak(4), 0.16, 0.2)                      # (as he heaves at it)
    mix.add(F.STRAIN[0], pad([note_freq('A3'), note_freq('A3') * 1.006], F.POP - F.STRAIN[0], attack=0.4, release=0.02, cutoff=1800), 0.07, 0.0)
    mix.add(F.POP, pop(), 0.28, 0.2)
    flourish(mix, F.POP + 0.03, ['D5', 'F5', 'A5', 'D6', 'F6', 'A6'], 0.05, 0.13)
    live = follow(lambda x: 1.0 if F.POP <= x < F.STREAM[1] else 0.0, n)
    live = lowpass(live, 6.0)
    mix.add(0, crackle(n, 40, 1.0) * live, 0.06, 0.2)
    mix.add(0, shaped_noise(n, 50, 220) * live * (0.6 + 0.4 * np.sin(2 * np.pi * 3.1 * t)), 0.09, 0.2)
    # its magic, close: a held chord, the celesta rippling over it
    mix.add(m('close', 0.0), pad([note_freq(x) for x in ('D4', 'F4', 'A4', 'E5')], 2.7, attack=0.5, release=0.6), 0.13, -0.1)
    for i in range(10):
        mix.add(m('close', 0.1) + i * 0.22, celesta(note_freq(['A5', 'E6', 'D6', 'A5', 'F6', 'E6', 'D6', 'A6', 'F6', 'E6'][i]), 0.8), 0.09, 0.3 - 0.06 * i)

    # the pour: the strings rising, a roll swelling, the whoosh as it goes up; then a held breath -- the crackle -- the crack
    up = ['D4', 'E4', 'F4', 'G4', 'A4', 'Bb4', 'C5', 'D5']
    for i, nm in enumerate(up):
        mix.add(m('pour', 0.1) + i * 0.45, pad([note_freq(nm), note_freq(nm) * 1.5], 0.6, attack=0.08, release=0.2, cutoff=2200), 0.12 + 0.012 * i, 0.0)
    mix.add(m('pour', 0.6), drum_roll(3.2), 0.30, 0.0)
    mix.add(F.STREAM[0] - 0.1, whoosh(2.6), 0.30, 0.1)
    mix.add(F.STREAM[0] + 0.2, crackle(int(2.4 * RATE), 120, 1.0) * np.linspace(0.3, 1, int(2.4 * RATE)), 0.07, 0.3)
    mix.add(F.STREAM[1] - 0.3, thunder_crack(far=0.7) * 0.5, 0.20, 0.0)        # the clouds take it, grumbling
    mix.add(F.BOLT - 0.02, sizzle(0.9), 0.30, -0.1)
    mix.add(F.JOLT - 0.03, thunder_crack(far=0.0), 0.62, 0.0)
    mix.add(F.JOLT, timp(note_freq('D2')), 0.45, 0.0)
    mix.add(F.JOLT + 0.1, sproing(), 0.16, -0.1)
    for i in range(3):
        mix.add(F.JOLT + 0.05 + i * 0.1, flap(), 0.10, 0.5)
    # (down from it: the celesta tumbling)
    flourish(mix, F.JOLT + 1.3, ['A6', 'F6', 'D6', 'A5', 'F5', 'D5', 'A4'], 0.09, 0.08, -0.2)

    # the sky: calm, the strings low; the lights' shimmer; cut short as Twinsen looks
    mix.add(m('sky', 0.3), pad([note_freq(x) for x in ('D3', 'A3', 'F4')], 4.2, attack=1.2, release=1.2, cutoff=900), 0.16, 0.0)
    a, b = F.LIGHTS
    gl = Mix(total)
    for f, g, p in (('A5', 0.03, -0.3), ('E6', -0.02, 0.3), ('C#6', 0.015, 0.0)):
        gl.add(a - 0.1, glass(note_freq(f), b - a + 0.4, glide=g), 0.07, p)
    cut = int((m('zoe', 3.0)) * RATE)
    fade = int(0.25 * RATE)
    gate = np.ones(n); gate[cut:] = 0; gate[cut - fade:cut] = np.linspace(1, 0, fade)
    mix.l += gl.l * gate; mix.r += gl.r * gate
    # Zoe tugging his arm: a little tiptoe on the pizzicato; then, as he looks: nothing there -- one plink
    for i in range(6):
        mix.add(m('zoe', 1.2) + i * 0.2, pizz(note_freq(['A3', 'C#4'][i % 2])), 0.35, -0.2)
    mix.add(m('zoe', 3.05), celesta(note_freq('D7'), 1.0), 0.07, 0.0)
    mix.add(m('gone', 0.4), bassoon(note_freq('D3'), 1.0), 0.18, 0.0)

    # the end: the shrug (a bassoon's two notes down), the pot's taps, Raph's ears, and a little tune to go out on
    mix.add(m('end', 1.45), bassoon(note_freq('A2'), 0.32), 0.24, -0.1)
    mix.add(m('end', 1.82), bassoon(note_freq('E2'), 0.6, bend=-0.03), 0.24, -0.1)
    for i in range(4):
        mix.add(m('end', 1.4) + 0.03 + i * (2 * math.pi / 11), tok(), 0.13, 0.45)
    for i in range(6):
        mix.add(m('end', 1.62) + i * 0.24, flap(), 0.08, -0.5)
    tune = [('F4', 1), ('A4', 1), ('G4', 1), ('E4', 1), ('F4', 1), ('D4', 1), ('E4', 2), ('D4', 3)]
    at = m('end', 2.4)
    for nm, k in tune:
        mix.add(at, clarinet(note_freq(nm), k * 0.3 * 0.95), 0.12, 0.15)
        at += k * 0.3
    for i, nm in enumerate(['D3', 'A2', 'G2', 'A2', 'D3']):
        mix.add(m('end', 2.4) + i * 0.6, pizz(note_freq(nm)), 0.3, -0.2)
    mix.add(m('end', 2.4), pad([note_freq(x) for x in ('D4', 'F4', 'A4')], 2.6, attack=0.6, release=1.0), 0.10, 0.0)
    flourish(mix, at - 0.2, ['D6', 'F6', 'A6', 'D7'], 0.07, 0.07, 0.3)

    out_n = int(total * RATE)
    st = np.stack([mix.l[:out_n], mix.r[:out_n]], 1)
    fi = int(0.4 * RATE); fo = int(0.9 * RATE)
    st[:fi] *= np.linspace(0, 1, fi)[:, None]; st[-fo:] *= np.linspace(1, 0, fo)[:, None]
    st = np.tanh(st * 1.15) * 0.86                    # (about as loud as the game's own SORT: -20 LUFS)
    st *= 0.85 / max(0.85, np.abs(st).max())         # (its peaks under -1 dBFS: -1.4 at most)
    return np.round(st * 32767).astype(np.int16).reshape(-1)


if __name__ == '__main__':
    pcm = soundtrack()
    with wave.open(sys.argv[1], 'wb') as w:
        w.setnchannels(2); w.setsampwidth(2); w.setframerate(RATE)
        w.writeframes(pcm.tobytes())
    print('wrote', sys.argv[1], len(pcm) // 2 / RATE, 's')
