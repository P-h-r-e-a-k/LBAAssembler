"""The sound of the lift's third film (film10.py: LIFTS, super up): all of it synthesized, as the other lift films' is, and timed
from the film's own functions and marks.

    soundtrack() -> int16 stereo samples (interleaved) at 22,050 Hz for the whole film
    final()      -> the same at 44,100 Hz and the films' level (what goes into the film file)
    sound10.py <out.wav> [--final]

The motor straining, its pitch climbing with the cab, the girders thumping by faster and faster, the platform's deck going by
with a whoosh; the blow as the roof takes the drum off its bearings, the cables parting, the drum's ring dying away below; wind.
Over the cloud, calm: a thin air, a rumble coming up from under it; the burst, the cloud falling back in a long hiss; then real
quiet -- at the top of the leap nothing but a breath and the cab's creak. Air sighing by with each swing on the way down; a soft
landing, a long sigh of cloud squeezed out. The lift's bell; the gate's two leaves; his shoe patting the cloud, twice; two soft
steps. Then, as he looks up the path, the first bar of the cloud's own tune (Terrain/Heaven/HeavenMusic.cs: F major with the
raised fourth, 66 beats a minute -- a soft bell, the harp rising through the chord, the celesta over it), no more. No words.
"""
import math
import sys
import wave
import numpy as np
import film10 as F
import sound8 as S8
from sound1 import RATE, secs, shaped_noise, lowpass, env, saw, note_freq, Mix
from sound2 import bandpass, follow, pad, glass, celesta
from sound3 import thud, creak
from sound4 import master

rng = np.random.default_rng(10)
NEAR = {'past': 1.0, 'off': 0.6}


def speed(t):
    """The cab's speed (metres a second) on the way up the shaft."""
    name, k, n = F.shot_at(t)
    a = F.mark(name); b = a + n / F.FPS
    t0 = min(max(t, a), b - 0.03)
    return abs(F.cab(t0 + 0.02)['y'] - F.cab(t0)['y']) / 0.02


def harp(freq, dur=2.2, vol=1.0):
    """A harp's string: its harmonics dying away, the high ones first."""
    t = secs(dur)
    y = sum(np.sin(2 * np.pi * freq * k * t + 0.3 * k) * np.exp(-t * (1.6 + 1.1 * k)) / k ** 1.3 for k in range(1, 7))
    return y * env(len(t), 0.004, 0, 1, 0.1) * vol


def bell(freq, dur=3.5, vol=1.0):
    """A soft bell: a church bell's partials over its hum, ringing long."""
    t = secs(dur)
    y = sum(a * np.sin(2 * np.pi * freq * r * t + i) * np.exp(-t * d) for i, (r, a, d) in enumerate(((0.5, 0.5, 0.7), (1.0, 1.0, 1.1), (1.2, 0.5, 1.6), (1.5, 0.35, 2.0),
                                                                                                    (2.0, 0.45, 2.4), (2.67, 0.2, 3.5), (3.0, 0.15, 4.5))))
    return y * env(len(t), 0.003, 0, 1, 0.3) * vol


def ding(vol=1.0):
    """The lift's bell: one bright stroke on a small cup."""
    t = secs(1.3)
    y = sum(a * np.sin(2 * np.pi * f * t) * np.exp(-t * d) for f, a, d in ((2093, 1.0, 3.6), (4186 * 1.004, 0.4, 6.0), (5730, 0.25, 9.0), (8400, 0.12, 14.0)))
    click = shaped_noise(len(t), 2500, 9000) * np.exp(-t * 220) * 0.5
    return (y + click) * vol


def pff(dur, vol=1.0, lo=120, hi=1800):
    """Cloud squeezed out or pressed: a soft breath of air, no edge to it."""
    n = int(dur * RATE); t = np.arange(n) / RATE
    return shaped_noise(n, lo, hi, -0.6) * np.sin(np.pi * (t / dur) ** 0.6) ** 2 * vol


def twang(vol=1.0):
    """A cable parting: a wire's falling shriek and its whip."""
    n = int(0.5 * RATE); t = np.arange(n) / RATE
    f = 2600 * np.exp(-t * 7) + 300
    y = np.sin(2 * np.pi * np.cumsum(f) / RATE) * np.exp(-t * 8) + 0.5 * shaped_noise(n, 1500, 7000) * np.exp(-t * 30)
    return y * vol


def soft_step(vol=1.0):
    """A shoe on the carpet, or on the cloud."""
    t = secs(0.2)
    return (np.sin(2 * np.pi * 90 * t) * np.exp(-t * 34) + 0.5 * shaped_noise(len(t), 200, 1400, -0.5) * np.exp(-t * 40)) * vol


def soundtrack():
    total = F.TOTAL / F.FPS
    mix = Mix(total)
    n = len(mix.l)
    u = np.arange(n) / RATE
    m = F.mark
    up_end = m('burst')                       # (the ride up the shaft: the first two shots)
    in_shaft = (u < up_end).astype(float)
    in_shaft = lowpass(in_shaft, 30.0)
    # the motor, straining: its pitch and loudness follow the cab's speed; a whine over it that climbs; the rattle of the cage
    v = lowpass(follow(lambda t: speed(t) if t < up_end else 0.0, n, 0.02), 6.0)
    v = np.clip(v, 0, 40)
    f = 46 + 7.5 * v
    ph = 2 * np.pi * np.cumsum(f) / RATE
    y = 0.6 * np.sin(ph) + 0.3 * saw(ph * 2.0) + 0.16 * saw(ph * 3.01)
    y = lowpass(y, 520)
    whine = 0.2 * np.sin(2 * np.pi * np.cumsum(f * 7.9) / RATE) * np.clip(v / 14, 0, 1) ** 1.5
    strain = np.clip(u / 2.0, 0, 1)
    rattle = bandpass((np.sin(2 * np.pi * np.cumsum(9 + 2.2 * v) / RATE) > 0.6).astype(float) * rng.standard_normal(n), 700, 4200) * 0.3 * strain
    nr = lowpass(follow(lambda t: NEAR.get(F.shot_at(t)[0], 0.0), n, 0.02), 12.0)
    hit_t = m('off', F.HIT)
    alive = np.where(u < hit_t, 1.0, np.exp(-(u - hit_t) * 5.0))          # (after the blow nothing drives it: the motor runs down, below)
    mo = ((y + whine) * np.clip(v / 3.0, 0, 1) ** 0.6 + rattle) * 0.25 * nr * alive * in_shaft
    mix.l += mo; mix.r += mo * 0.9
    shoes = shaped_noise(n, 1200, 5200) * np.clip(v / 12.0, 0, 1) ** 1.3 * 0.09 * nr * alive * in_shaft
    mix.l += shoes * 0.8; mix.r += np.roll(shoes, 97)
    # a thump of air with every girder it passes
    ts = np.arange(0, hit_t, 0.004)
    lv = [math.floor((F.cab(t)['y'] + 1.2) / 4.0) for t in ts]
    last = None
    for i in range(1, len(ts)):
        shot = F.shot_at(ts[i])[0]
        if shot != last:
            last = shot
            continue
        if lv[i] != lv[i - 1]:
            d = 0.12
            t = secs(d)
            mix.add(ts[i] - d / 2, shaped_noise(len(t), 70, 900) * np.sin(np.pi * t / d) ** 2, 0.13 * NEAR[shot], 0.25 * math.sin(i))
    # the wind: in the open on the way up, a thin air over the cloud, all but gone at the top of the leap
    def air(t):
        name, k, nn = F.shot_at(t)
        uu = t - F.mark(name)
        if name == 'past':
            return 0.5 + 0.3 * uu / 2.0
        if name == 'off':
            return 0.9
        if name == 'burst':
            vv = uu - F.TB
            return 0.22 if vv < 0 else 0.22 + 0.7 * math.exp(-vv / 0.9)
        if name == 'hang':
            return 0.05
        if name == 'float':
            w = F.TD - uu
            return 0.1 + (0.16 * abs(math.cos(2 * math.pi * (uu + 0.35) / 2.15)) * min(1.0, w / 2.0) if w > 0 else 0.0)
        return 0.1
    a = lowpass(follow(air, n, 0.02), 5.0)
    wind = shaped_noise(n, 300, 5200, -0.35) * (0.75 + 0.25 * lowpass(rng.standard_normal(n), 1.2) / 0.02).clip(0.3, 1.4)
    thin = shaped_noise(n, 1800, 6000, -0.2) * 0.35
    over = (u >= up_end).astype(float)
    bed = wind * a * 0.26 * (1 - 0.6 * over) + thin * a * 0.2 * over
    mix.l += bed; mix.r += np.roll(bed, 331)
    # the platform going by: a whoosh, its hum bent as it passes
    d0 = m('past', F.DECK)
    mix.add(d0 - 0.22, S8.wash(0.5, 1.0, 250, 4200), 0.5, 0.0)
    t = secs(0.45)
    mix.add(d0 - 0.2, np.sin(2 * np.pi * np.cumsum(330 * (1.25 - 0.5 * np.clip(t / 0.45, 0, 1))) / RATE) * np.sin(np.pi * t / 0.45) ** 2, 0.1, 0.2)
    mix.add(d0 + 0.1, S8.gasp(), 0.16, -0.1)
    # the blow: the roof takes the drum off; the cables part; the drum rings as it tumbles; iron raining back on the head frame
    mix.add(hit_t - 0.02, S8.clunk(1.2), 0.6, 0.0)
    mix.add(hit_t, thud(1.0, 50), 0.5, 0.0)
    t = secs(1.6)
    ring = sum(np.sin(2 * np.pi * fq * (1 - 0.04 * t) * t + i) * np.exp(-t * dd) for i, (fq, dd) in enumerate(((233, 2.2), (377, 2.8), (611, 3.6), (940, 5.0), (1480, 7.0))))
    mix.add(hit_t + 0.01, ring * (0.7 + 0.3 * np.sin(2 * np.pi * 11 * t)), 0.12, -0.2)
    mix.add(hit_t + 0.03, twang(), 0.2, -0.5); mix.add(hit_t + 0.09, twang(0.8), 0.16, 0.5)
    for k in range(5):
        mix.add(hit_t + 0.35 + 0.17 * k + 0.05 * math.sin(k * 3), S8.clunk(0.5), 0.1 * (1 - 0.15 * k), 0.4 * math.sin(k * 2.1))
    # the cab away up: a whistle of air, thinning
    wd = total - hit_t
    t = secs(1.25)
    mix.add(hit_t + 0.05, bandpass(shaped_noise(len(t), 600, 5000), 900, 4200) * np.exp(-t * 2.2) * (1 + 0.3 * np.sin(2 * np.pi * 7 * t)), 0.2, 0.0)
    # over the cloud: the rumble coming up under it, the burst, the cloud falling back
    b = m('burst', F.TB)
    t = secs(1.0)
    mix.add(b - 1.0, shaped_noise(len(t), 30, 160, -0.3) * (t / 1.0) ** 2.2, 0.75, 0.0)
    t = secs(0.8)
    mix.add(b - 0.8, np.sin(2 * np.pi * np.cumsum(240 + 900 * (t / 0.8) ** 2.5) / RATE) * (t / 0.8) ** 3, 0.05, 0.0)
    mix.add(b - 0.12, S8.wash(1.3, 1.0, 160, 5200), 0.85, 0.0)
    mix.add(b, thud(0.9, 44), 0.6, 0.0)
    mix.add(b + 0.03, pff(0.9, 1.0, 200, 3800), 0.5, 0.0)
    t = secs(2.6)
    fall = shaped_noise(len(t), 500, 4500, -0.4) * np.exp(-t * 1.6) * (0.7 + 0.3 * np.sin(2 * np.pi * 0.9 * t))
    mix.add(b + 0.35, fall, 0.17, -0.3); mix.add(b + 0.5, np.roll(fall, 3000), 0.14, 0.4)
    for k, nm in enumerate(('C6', 'F6', 'A6', 'C7')):        # (gold: a glint for each of its faces coming out of the cloud)
        mix.add(b + 0.5 + 0.16 * k, celesta(note_freq(nm), 1.2), 0.035, -0.4 + 0.25 * k)
    # the top of the leap: quiet. A breath; the cab's creak as it hangs; a high thin note
    h = m('hang')
    mix.add(h + 0.25, glass(note_freq('C6'), 2.2, 1.0, glide=0.01), 0.018, 0.0)
    mix.add(h + 0.4, S8.gasp(0.7), 0.08, -0.1)
    mix.add(h + 1.2, creak(0.45, 1.0, 620), 0.02, 0.3)
    mix.add(h + 1.55, S8.breath_out(0.8, 0.8), 0.05, 0.0)
    mix.add(h + F.LAND_H, soft_step(), 0.2, -0.1); mix.add(h + F.LAND_H + 0.08, soft_step(0.8), 0.16, 0.1)
    mix.add(h + F.LAND_H + 0.04, creak(0.3, 1.0, 380), 0.03, 0.0)
    mix.add(h + F.LAND_H + 0.45, S8.breath_out(0.6, 0.7), 0.04, 0.0)
    # floating down: a creak at the end of each swing; the landing, the cloud squeezed out
    fl = m('float')
    for k in range(4):
        at = fl + (0.5375 - 0.35) + k * 1.075          # (the swing's ends: where sway() turns)
        if at < fl + F.TD - 0.5:
            mix.add(at - 0.15, creak(0.4, 1.0, 300 + 60 * (k % 2)), 0.028 * (1 - 0.18 * k), 0.5 * (-1) ** k)
    td = fl + F.TD
    mix.add(td - 0.12, pff(1.5, 1.0, 90, 1500), 0.36, 0.0)
    mix.add(td + 0.02, np.sin(2 * np.pi * 52 * secs(0.45)) * np.exp(-secs(0.45) * 9), 0.3, 0.0)
    mix.add(td + 0.3, pff(1.6, 1.0, 400, 3000), 0.16, 0.3)
    mix.add(td + 0.12, creak(0.5, 1.0, 260), 0.03, -0.2)
    mix.add(td + 0.14, soft_step(0.7), 0.12, 0.0)
    # the door: the bell, the leaves swinging out on their hinges; his shoe on the cloud; two steps
    st = m('step')
    mix.add(st + F.DING, ding(), 0.2, 0.1)
    mix.add(st + F.DING + 0.2, creak(0.5, 1.0, 760), 0.03, -0.5); mix.add(st + F.DING + 0.25, creak(0.5, 1.0, 880), 0.03, 0.5)
    t = secs(0.05)
    mix.add(st + F.DING + 0.74, np.sin(2 * np.pi * 1500 * t) * np.exp(-t * 120), 0.06, -0.4); mix.add(st + F.DING + 0.78, np.sin(2 * np.pi * 1350 * t) * np.exp(-t * 120), 0.06, 0.4)
    mix.add(st + F.PAT1 + 0.06, pff(0.28, 1.0, 300, 2600), 0.2, 0.15)
    mix.add(st + F.PAT2 + 0.05, pff(0.34, 1.0, 250, 2600), 0.28, 0.15)
    mix.add(st + F.SHIFT + 0.2, pff(0.5, 1.0, 200, 2200), 0.26, 0.1); mix.add(st + F.SHIFT + 0.24, soft_step(0.6), 0.1, 0.1)
    mix.add(st + F.SWING + 0.38, pff(0.45, 1.0, 200, 2200), 0.24, 0.0); mix.add(st + F.SWING + 0.4, soft_step(0.6), 0.1, 0.0)
    mix.add(st + F.SETTLE + 0.3, S8.breath_out(0.7, 0.7), 0.05, 0.0)
    # the cloud's own tune, its first bar and a half: the bell on the beat, the harp rising through F in quavers, the celesta's twinkle
    q = 60.0 / 66 / 2
    t0 = st + F.SETTLE + 0.45
    left = total - t0
    mix.add(t0, bell(note_freq('F4'), min(4.0, left + 0.5)), 0.085, 0.0)
    mix.add(t0, pad([note_freq('F3'), note_freq('C4'), note_freq('A4')], left, 1.0, attack=0.9, release=0.6, cutoff=1500), 0.085, 0.0)
    for k, nm in enumerate(('F3', 'C4', 'F4', 'A4', 'C5', 'F5', 'A5', 'C6')):
        if t0 + k * q < total - 0.15:
            mix.add(t0 + k * q, harp(note_freq(nm)), 0.12, -0.35 + 0.1 * k)
    for k, nm in enumerate(('C6', 'B5', 'C6', 'F6')):              # (the raised fourth: B natural over F)
        at = t0 + 2 * q + k * q * 0.5 + 2 * q
        if at < total - 0.1:
            mix.add(at, celesta(note_freq(nm), 1.0), 0.05, 0.3 - 0.15 * k)
    wy = m('way')                              # (he sets off: a foot down on the cloud)
    mix.add(wy + F.WALK1, pff(0.4, 1.0, 200, 2200), 0.16, 0.1); mix.add(wy + F.WALK1 + 0.02, soft_step(0.6), 0.08, 0.1)
    return master(mix, total, fade_in=0.2, fade_out=0.55)


OUT_RATE = 44100
LEVEL = 0.84                      # (the gain to the level the films are sent out at: about -19 LUFS, measured with FFmpeg's ebur128)
CEILING = 0.66


def final():
    """The film's sound as it goes into the film file: int16 stereo (interleaved) at 44,100 Hz (sound8.final's way)."""
    x = soundtrack().astype(np.float64).reshape(-1, 2) / 32768.0
    n = len(x)
    y = np.stack([np.fft.irfft(np.fft.rfft(x[:, c]), 2 * n) * 2.0 for c in (0, 1)], 1) * LEVEL
    knee = 0.5
    a = np.abs(y)
    y = np.where(a > knee, np.sign(y) * (knee + (CEILING - knee) * np.tanh((a - knee) / (CEILING - knee))), y)
    return (y * 32767.0).round().astype(np.int16).reshape(-1)


if __name__ == '__main__':
    out = sys.argv[1]
    if '--final' in sys.argv:
        if '--gain' in sys.argv:
            LEVEL = float(sys.argv[sys.argv.index('--gain') + 1])
        pcm = final(); rate = OUT_RATE
    else:
        pcm = soundtrack(); rate = RATE
    with wave.open(out, 'wb') as w:
        w.setnchannels(2); w.setsampwidth(2); w.setframerate(rate); w.writeframes(pcm.tobytes())
    print('wrote', out, len(pcm) // 2 / rate, 's, peak', int(np.abs(pcm).max()))
