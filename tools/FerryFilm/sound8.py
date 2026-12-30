"""The sound of the lift's two films (film8.py): all of it synthesized -- the sounds folder has no lift, wind or gas -- and timed
from the film's own functions (the cab's height: its motor's pitch follows its speed, a soft thump goes by with every girder it
passes; the marks the acting is timed to).

    soundtrack('D' | 'U') -> int16 stereo samples (interleaved) at 22,050 Hz for the whole film
    sound8.py D|U <out.wav>     writes one as a .wav to listen to

Down: the wind over the platform, the brake's clunk, the motor and the cable; the wind closes to a muffled breath as the gas
comes over the cage; the lamp's flicker buzzes; in the murk a thin glassy note comes nearer (the lantern), then a moan from very
low down and the wash of something large passing, a gasp and two steps back, the tail's wash, two small pips hurrying after; his
heart, a swallow; the lava's rumble from below; the motor runs down, the brake squeals, the buffers land. Up: the clunk, the motor
climbing; the small one's pips; a chord that opens as the gas pales, the burst out into the wind, the chord in full. No words.
"""
import math
import sys
import wave
import numpy as np
import film8 as F
from sound1 import RATE, secs, shaped_noise, lowpass, env, saw, note_freq, Mix
from sound2 import bandpass, follow, pad, glass, celesta
from sound3 import thud, creak
from sound4 import master

rng = np.random.default_rng(8)
NEAR = {'top': 0.45, 'sink': 1.0, 'murk': 1.0, 'face': 0.9, 'arrive': 0.5, 'leave': 0.5, 'rise': 1.0, 'sun': 0.5}


def speed(film, t):
    """The cab's speed (metres a second) at a time, within its shot."""
    name, k, n = F.shot_at(film, t)
    a = F.mark(film, name); b = a + n / F.FPS
    t0 = min(max(t, a), b - 0.03)
    return abs(F.cab_y(film, t0 + 0.02) - F.cab_y(film, t0)) / 0.02


def near(film, t):
    return NEAR[F.shot_at(film, t)[0]]


def depth(film, t):
    """How deep in the gas the cab is: 0 over it, 1 well in it, 0 under it (-1: under it, by the lava)."""
    y = F.cab_y(film, t) + 1.0
    if y > 1.5:
        return 0.0
    if y < F.GAS_LOW - 3:
        return -1.0
    return min(1.0, (1.5 - y) / 5.0) * min(1.0, max(0.0, (y - (F.GAS_LOW - 3)) / 5.0))


def clunk(vol=1.0):
    """The brake: iron on iron, a low thud under it."""
    t = secs(0.7)
    y = sum(np.sin(2 * np.pi * f * t + i) * np.exp(-t * d) for i, (f, d) in enumerate(((196, 9), (287, 12), (431, 15), (733, 22), (1180, 30))))
    return (0.3 * y + 0.7 * shaped_noise(len(t), 200, 4000) * np.exp(-t * 38)) * vol + np.pad(thud(0.9 * vol, 58), (0, len(t) - len(thud())))[:len(t)]


def motor(film, n):
    """The winding motor: a hum whose pitch and loudness follow the cab's speed, a gear's whine over it, the cable's tick on the drum."""
    v = lowpass(follow(lambda t: speed(film, t), n, 0.02), 6.0)
    v = np.clip(v, 0, 14)
    f = 46 + 9.5 * v
    ph = 2 * np.pi * np.cumsum(f) / RATE
    y = 0.6 * np.sin(ph) + 0.3 * saw(ph * 2.0) + 0.16 * saw(ph * 3.01)
    y = lowpass(y, 420)
    whine = 0.07 * np.sin(2 * np.pi * np.cumsum(f * 7.9) / RATE) * np.clip(v / 6, 0, 1)
    tick = (np.sin(2 * np.pi * np.cumsum(1.2 + 2.6 * v) / RATE) > 0.93).astype(float)
    tick = bandpass(tick * rng.standard_normal(n), 900, 3800) * 0.45
    return (y + whine) * np.clip(v / 3.0, 0, 1) ** 0.6 + tick * np.clip(v / 2.0, 0, 1), v


def passes(film, mix, total):
    """A soft thump of air with every girder the cab passes."""
    ts = np.arange(0, total, 0.004)
    lv = [math.floor((F.cab_y(film, t) + 1.2) / 4.0) for t in ts]
    last_shot = None
    for i in range(1, len(ts)):
        shot = F.shot_at(film, ts[i])[0]
        if shot != last_shot:
            last_shot = shot
            continue
        if lv[i] != lv[i - 1]:
            v = speed(film, ts[i])
            d = 0.16
            t = secs(d)
            y = shaped_noise(len(t), 70, 520 + 60 * v) * np.sin(np.pi * t / d) ** 2
            mix.add(ts[i] - d / 2, y, 0.11 * min(1.6, v / 4.0) * near(film, ts[i]), 0.25 * math.sin(i))


def air(film, n):
    """The wind in the open, the gas's breath inside it, the lava's rumble under it: three beds, crossfaded by where the cab is."""
    d = lowpass(follow(lambda t: depth(film, t), n, 0.02), 4.0)
    open_ = np.clip(1 - np.abs(d) * 1.4, 0, 1) * (d > -0.5)
    gas = np.clip(d, 0, 1)
    under = np.clip(-d, 0, 1)
    u = np.arange(n) / RATE
    wind = shaped_noise(n, 300, 5200, -0.35) * (0.75 + 0.25 * lowpass(rng.standard_normal(n), 1.2) / 0.02).clip(0.3, 1.4)
    breath = shaped_noise(n, 60, 520, -0.6) * (0.6 + 0.4 * np.sin(2 * np.pi * 0.31 * u) * np.sin(2 * np.pi * 0.113 * u + 1))
    hiss = shaped_noise(n, 2600, 6000) * 0.12 * (0.5 + 0.5 * np.sin(2 * np.pi * 0.23 * u + 2))
    rumble = shaped_noise(n, 28, 150, -0.3) * (0.8 + 0.2 * np.sin(2 * np.pi * 0.7 * u))
    pops = np.zeros(n)
    for _ in range(int(n / RATE * 5)):
        a = int(rng.uniform(0, n - 4000)); f0 = rng.uniform(70, 170)
        t = np.arange(3000) / RATE
        pops[a:a + 3000] += np.sin(2 * np.pi * f0 * (1 + 1.5 * t) * t) * np.exp(-t * 26) * rng.uniform(0.3, 1.0)
    return wind * open_ * 0.13 + (breath * 0.5 + hiss) * gas * 0.30 + (rumble * 0.6 + pops * 0.22) * under * 0.42


def moan(dur, f0=58.0, vol=1.0):
    """The great fish: a moan from very low down, sagging and coming back, its overtones opening as it passes."""
    n = int(dur * RATE); t = np.arange(n) / RATE; x = t / dur
    f = f0 * (1 - 0.22 * np.sin(np.pi * x) + 0.1 * x) * (1 + 0.012 * np.sin(2 * np.pi * 4.3 * t))
    ph = 2 * np.pi * np.cumsum(f) / RATE
    y = np.sin(ph) + 0.55 * np.sin(2 * ph + 0.4) + (0.4 * np.sin(3 * ph) + 0.25 * np.sin(5.02 * ph)) * np.sin(np.pi * x) ** 2
    y = y + 0.5 * bandpass(saw(ph * 0.5), 200, 900) * np.sin(np.pi * x) ** 3
    return y / 2.2 * np.sin(np.pi * x) ** 0.8 * vol


def wash(dur, vol=1.0, lo=50, hi=700):
    """Something large moving the gas aside."""
    n = int(dur * RATE); t = np.arange(n) / RATE
    return shaped_noise(n, lo, hi, -0.5) * np.sin(np.pi * t / dur) ** 1.6 * vol


def pip(f0=1500.0, f1=2300.0, dur=0.11, vol=1.0):
    """The small one: a wet little chirp."""
    n = int(dur * RATE); t = np.arange(n) / RATE
    f = f0 * (f1 / f0) ** (t / dur)
    return (np.sin(2 * np.pi * np.cumsum(f) / RATE) + 0.3 * np.sin(4 * np.pi * np.cumsum(f) / RATE)) * np.sin(np.pi * t / dur) ** 1.5 * vol


def gasp(vol=1.0):
    """A sharp breath in."""
    n = int(0.3 * RATE); t = np.arange(n) / RATE
    y = bandpass(shaped_noise(n, 500, 4200, 0.2), 700 + 0 * t[0], 3800)
    return y * (t / 0.3) ** 1.3 * np.clip((0.3 - t) / 0.03, 0, 1) * vol


def breath_out(vol=1.0, dur=1.1):
    n = int(dur * RATE); t = np.arange(n) / RATE
    return bandpass(shaped_noise(n, 300, 2400, -0.5), 350, 1900) * np.sin(np.pi * (t / dur) ** 0.55) ** 2 * vol


def heart(vol=1.0):
    t = secs(0.36)
    one = lambda t0: np.sin(2 * np.pi * 52 * (1 + 0.5 * np.exp(-np.clip(t - t0, 0, None) * 40)) * (t - t0)) * np.exp(-np.clip(t - t0, 0, None) * 22) * (t >= t0)
    return (one(0.0) + 0.7 * one(0.15)) * vol


def gulp(vol=1.0):
    n = int(0.16 * RATE); t = np.arange(n) / RATE
    f = 170 + 260 * (t / 0.16) ** 2
    return np.sin(2 * np.pi * np.cumsum(f) / RATE) * np.sin(np.pi * t / 0.16) ** 2 * vol


def buzz(dur, vol=1.0):
    n = int(dur * RATE); t = np.arange(n) / RATE
    return bandpass(saw(2 * np.pi * 100 * t) * (1 + 0.5 * rng.standard_normal(n)), 800, 5000) * vol * np.clip(np.minimum(t, dur - t) / 0.004, 0, 1)


def step(vol=1.0):
    """A shoe on the cab's plate."""
    t = secs(0.18)
    return (np.sin(2 * np.pi * 140 * t) * np.exp(-t * 40) + 0.5 * shaped_noise(len(t), 500, 3000) * np.exp(-t * 70)
            + 0.2 * np.sin(2 * np.pi * 610 * t) * np.exp(-t * 30)) * vol


def tap(vol=1.0):
    """A finger's end on the windscreen's frame."""
    t = secs(0.05)
    return (np.sin(2 * np.pi * 1900 * t) * np.exp(-t * 160) + 0.6 * shaped_noise(len(t), 1500, 6000) * np.exp(-t * 300)) * vol


def click(vol=1.0):
    """The headlamps' switch: a snap, and the lamps' relay after it."""
    t = secs(0.09)
    one = lambda t0, f: np.sin(2 * np.pi * f * (t - t0)) * np.exp(-np.clip(t - t0, 0, None) * 190) * (t >= t0)
    return (one(0.0, 2600) + 0.5 * one(0.0, 4100) + 0.7 * one(0.035, 1700) + 0.6 * shaped_noise(len(t), 2000, 7000) * np.exp(-t * 240)) * vol


def slide(vol=1.0):
    """His overalls down the seat's back."""
    n = int(0.4 * RATE); t = np.arange(n) / RATE
    return bandpass(shaped_noise(n, 600, 3800, -0.2), 700, 3200) * np.sin(np.pi * t / 0.4) ** 1.5 * (0.7 + 0.3 * np.sin(2 * np.pi * 31 * t)) * vol


def engine_start(dur, vol=1.0):
    """The buggy's starter, two turns of it, and the engine catching: a small flat twin, a little rough."""
    n = int(dur * RATE); t = np.arange(n) / RATE
    crank = 0.2
    st = saw(2 * np.pi * 620 * t) * (0.55 + 0.45 * np.sin(2 * np.pi * 13 * t)) * (t < crank) * np.clip(t / 0.02, 0, 1)
    st = bandpass(st, 500, 3200) * 0.5
    v = np.clip((t - crank * 0.8) / 0.12, 0, 1)                       # the engine, once it has caught
    f = 27 + 16 * np.exp(-np.clip(t - crank, 0, None) * 5.0)          # (a flare of revs, settling)
    ph = 2 * np.pi * np.cumsum(f) / RATE
    fire = np.clip(np.sin(ph), 0, 1) ** 6
    body = lowpass(fire * (1 + 0.25 * rng.standard_normal(n)), 240) * 3.0 + 0.35 * np.sin(ph * 2 + 0.6) + 0.2 * np.sin(ph * 3)
    rasp = bandpass(shaped_noise(n, 300, 2600), 400, 2200) * fire * 0.8
    return (st + (body + rasp) * v * 0.6) * vol


def soundtrack(film='D', car=False):
    """car: the ride in his car (film8c.py's films) -- no steps on the cab's plate; his fingers drumming, the headlamps' switch,
    his slide down the seat, the engine started as the cab lands."""
    total = F.total(film) / F.FPS
    mix = Mix(total)
    n = len(mix.l)
    m = lambda name, u=0.0: F.mark(film, name, u)
    nr = lowpass(follow(lambda t: near(film, t), n, 0.02), 12.0)
    bed = air(film, n)
    mix.l += bed * 1.9; mix.r += np.roll(bed, 331) * 2.0
    mo, v = motor(film, n)
    mo = mo * 0.22 * nr
    mix.l += mo; mix.r += mo * 0.9
    # the guide shoes on the rails: a hiss that rises with the speed
    shoes = shaped_noise(n, 1200, 5200) * np.clip(v / 9.0, 0, 1) ** 1.3 * 0.07 * nr
    mix.l += shoes * 0.8; mix.r += np.roll(shoes, 97)
    passes(film, mix, total)
    if film == 'D':
        mix.add(m('top', F.JOLT_D) - 0.02, clunk(), 0.34, 0.1)
        mix.add(m('top', F.JOLT_D) + 0.05, creak(0.5, 1.0, 300), 0.09, -0.2)
        for a, d in ((F.LAMP_ON[0], 0.08), (F.LAMP_ON[2], 0.04), (F.LAMP_ON[3], 0.3)):
            mix.add(m('sink', a), buzz(d), 0.035, -0.3)
        # the lantern: a thin glassy note, coming nearer, bending as it goes by
        g = glass(note_freq('B5'), 3.4, 1.0, glide=-0.06)
        g = g * np.clip(np.arange(len(g)) / RATE / 2.2, 0.05, 1) ** 1.5
        mix.add(m('murk', -0.6), g, 0.075, -0.5)
        mix.add(m('murk', 0.5), glass(note_freq('F#6'), 1.6, 1.0, glide=-0.04), 0.022, -0.4)
        # the fish
        mix.add(m('murk', F.SEES - 0.25), moan(3.3, 56.0), 0.40, -0.15)
        mix.add(m('murk', F.SEES + 0.9), moan(2.0, 84.0), 0.10, 0.2)
        mix.add(m('murk', F.SEES - 0.1), wash(2.6), 0.30, -0.2)
        mix.add(m('murk', 2.55), wash(1.0, 1.0, 80, 1100), 0.26, 0.45)          # the tail
        mix.add(m('murk', F.RECOIL - 0.02), gasp(), 0.2, -0.1)
        if not car:
            mix.add(m('murk', F.RECOIL + 0.12), step(), 0.16, -0.1)
            mix.add(m('murk', F.RECOIL + 0.28), step(0.8), 0.14, -0.2)
        mix.add(m('murk', 2.95), pip(1500, 2300), 0.08, -0.5)
        mix.add(m('murk', 3.15), pip(1700, 2600, 0.09), 0.07, -0.2)
        mix.add(m('murk', 3.38), pip(1600, 2500, 0.08), 0.05, 0.3)
        # his heart, through the fish's passing and after; a swallow
        for k in range(7):
            at = m('murk', F.RECOIL + 0.35) + k * 0.43
            mix.add(at, heart(), 0.24 * (1.0 - 0.1 * k), 0.0)
        mix.add(m('face', 0.48), gulp(), 0.14, 0.0)
        if not car:
            mix.add(m('face', 1.05), step(0.6), 0.10, 0.1)
            mix.add(m('face', 1.3), step(0.5), 0.09, 0.0)
        # the landing
        mix.add(m('arrive', F.LAND_AT - 0.75), creak(0.8, 1.0, 520), 0.05, 0.1)
        mix.add(m('arrive', F.LAND_AT), clunk(), 0.36, 0.0)
        hiss = shaped_noise(int(0.5 * RATE), 1800, 6500) * np.exp(-np.arange(int(0.5 * RATE)) / RATE * 7)
        mix.add(m('arrive', F.LAND_AT + 0.06), hiss, 0.06, 0.0)
        if car:
            import film8c as FC
            for k in range(3):                      # (his fingers on the screen's frame: film8c's beat)
                mix.add(m('sink', (k + 0.25) / 3.4), tap(), 0.05 * (1.0 if k < 2 else 0.8), -0.25)
            mix.add(m('sink', FC.HEAD_ON), click(), 0.2, 0.15)
            mix.add(m('murk', F.RECOIL + 0.02), slide(), 0.11, -0.1)
            mix.add(m('face', 1.0), slide(0.7), 0.08, 0.0)
            mix.add(total - 0.6, engine_start(0.62), 0.3, 0.0)
        return master(mix, total, fade_in=0.25, fade_out=0.45)
    mix.add(0.04, clunk(), 0.34, 0.0)
    mix.add(m('rise', 0.5), pip(1500, 2300), 0.09, 0.5)
    mix.add(m('rise', 0.95), pip(1700, 2700, 0.1), 0.11, -0.3)
    mix.add(m('rise', 1.14), pip(1900, 2500, 0.08), 0.09, -0.3)
    mix.add(m('rise', 1.72), pip(2300, 1300, 0.14), 0.07, -0.5)
    # the gas pales: a chord opens (D, then its fifth and third as he comes out), the burst, the wind
    mix.add(m('rise', F.PALE), pad([note_freq('D3'), note_freq('A3')], 2.4, 1.0, attack=1.2, release=1.0, cutoff=900), 0.16, 0.0)
    b = m('sun', F.BURST)
    mix.add(b - 0.25, wash(1.1, 1.0, 200, 5000), 0.55, 0.0)
    mix.add(b, thud(0.6, 46), 0.4, 0.0)
    left = max(0.5, total - b)
    mix.add(b - 0.05, pad([note_freq('D3'), note_freq('A3'), note_freq('F#4'), note_freq('D5')], left, 1.0, attack=0.25, release=0.9, cutoff=2600), 0.22, 0.0)
    for k, nm in enumerate(('A5', 'D6', 'F#6')):
        mix.add(b + 0.12 + 0.13 * k, celesta(note_freq(nm), 1.4), 0.08, -0.3 + 0.3 * k)
    mix.add(m('sun', F.BURST + 0.75), breath_out(), 0.09, 0.0)
    return master(mix, total, fade_in=0.2, fade_out=0.5)


OUT_RATE = 44100
LEVEL = dict(D=0.82, U=0.84)        # (each film's gain to the level the films are sent out at: about -19 LUFS, measured with FFmpeg's ebur128)
CEILING = 0.66                    # (no sample over this: the true peak stays under -3 dB)


def final(film='D', car=False):
    """The film's sound as it goes into the film file: int16 stereo (interleaved) at 44,100 Hz -- soundtrack()'s, its samples
    doubled without adding anything above what it had (through its spectrum), brought to the films' level, its few peaks eased
    under the ceiling."""
    x = (soundtrack(film, car) if car else soundtrack(film)).astype(np.float64).reshape(-1, 2) / 32768.0
    n = len(x)
    y = np.stack([np.fft.irfft(np.fft.rfft(x[:, c]), 2 * n) * 2.0 for c in (0, 1)], 1) * LEVEL[film]
    knee = 0.5
    a = np.abs(y)
    y = np.where(a > knee, np.sign(y) * (knee + (CEILING - knee) * np.tanh((a - knee) / (CEILING - knee))), y)
    return (y * 32767.0).round().astype(np.int16).reshape(-1)


if __name__ == '__main__':
    film, out = sys.argv[1], sys.argv[2]
    car = '--car' in sys.argv
    if '--final' in sys.argv:
        if '--gain' in sys.argv:
            LEVEL[film] = float(sys.argv[sys.argv.index('--gain') + 1])
        pcm = final(film, car)
        with wave.open(out, 'wb') as w:
            w.setnchannels(2); w.setsampwidth(2); w.setframerate(OUT_RATE); w.writeframes(pcm.tobytes())
        print('wrote', out, len(pcm) // 2 / OUT_RATE, 's, peak', int(np.abs(pcm).max()))
        sys.exit(0)
    pcm = soundtrack(film, car)
    with wave.open(out, 'wb') as w:
        w.setnchannels(2); w.setsampwidth(2); w.setframerate(RATE); w.writeframes(pcm.tobytes())
    print('wrote', out, len(pcm) // 2 / RATE, 's, peak', int(np.abs(pcm).max()))
