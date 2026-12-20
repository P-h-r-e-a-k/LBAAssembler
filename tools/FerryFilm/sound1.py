"""Ferry film 1's sound, made from nothing but arithmetic (no recordings, none of the game's samples): the sea, the ferry's
engine, gulls, a little jig for the crossing, a low pulse as the fin comes up the wake, a stab of strings for the fright, the
post's squeaking wheels and a sagging trombone when it shows what it is, a splash as it goes over.

    soundtrack() -> int16 stereo samples (interleaved) at 22,050 Hz for the whole film
    sound1.py <out.wav>     writes it as a .wav to listen to

No words are spoken. Timed against film1.SHOTS.
"""
import math
import sys
import wave
import numpy as np
import film1

RATE = 22050
rng = np.random.default_rng(1997)


def secs(n):
    return np.arange(int(n * RATE)) / RATE


def shaped_noise(n, lo, hi, slope=0.0):
    """Noise between lo and hi Hz (soft edges), tilted by `slope` (a power of the frequency)."""
    x = rng.standard_normal(n)
    f = np.fft.rfftfreq(n, 1 / RATE)
    g = 1 / (1 + (lo / np.maximum(f, 1e-3)) ** 4) / (1 + (f / hi) ** 4)
    if slope:
        g = g * np.maximum(f, 20.0) ** slope
    y = np.fft.irfft(np.fft.rfft(x) * g, n)
    return y / (np.abs(y).max() + 1e-9)


def lowpass(x, cutoff):
    f = np.fft.rfftfreq(len(x), 1 / RATE)
    return np.fft.irfft(np.fft.rfft(x) / (1 + (f / cutoff) ** 4), len(x))


def env(n, a, d, s, r, hold=None):
    """An attack-decay-sustain-release shape over n samples (times in seconds)."""
    t = np.arange(n) / RATE
    total = n / RATE
    hold = total - r if hold is None else hold
    e = np.where(t < a, t / max(a, 1e-6), np.where(t < a + d, 1 - (1 - s) * (t - a) / max(d, 1e-6), s))
    e = np.where(t > hold, e * np.clip(1 - (t - hold) / max(r, 1e-6), 0, 1), e)
    return e


def saw(phase):
    return 2 * (phase / (2 * np.pi) % 1.0) - 1


def note_freq(name):
    names = {'C': 0, 'D': 2, 'E': 4, 'F': 5, 'G': 7, 'A': 9, 'B': 11}
    n = names[name[0]]; rest = name[1:]
    if rest[0] == '#':
        n += 1; rest = rest[1:]
    elif rest[0] == 'b':
        n -= 1; rest = rest[1:]
    return 440.0 * 2 ** ((n - 9 + (int(rest) - 4) * 12) / 12)


def squeezebox(freq, dur, vol=1.0):
    """A reedy note: a few detuned saws, softened, with a quick swell."""
    t = secs(dur + 0.08)
    y = sum(saw(2 * np.pi * freq * d * t + p) for d, p in ((1.0, 0.0), (1.006, 1.0), (0.5, 2.0), (2.0, 0.5))) / 4
    y = lowpass(y, 2600) * (1 + 0.15 * np.sin(2 * np.pi * 5.5 * t))
    return y * env(len(t), 0.02, 0.06, 0.75, 0.07) * vol


def whistle(freq, dur, vol=1.0):
    t = secs(dur + 0.05)
    vib = 1 + 0.006 * np.sin(2 * np.pi * 6 * t)
    y = np.sin(2 * np.pi * freq * vib * t) + 0.18 * np.sin(4 * np.pi * freq * vib * t) + 0.04 * shaped_noise(len(t), 2000, 6000)
    return y * env(len(t), 0.03, 0.05, 0.8, 0.05) * vol


def bass(freq, dur, vol=1.0):
    t = secs(dur)
    y = np.sin(2 * np.pi * freq * t) + 0.35 * np.sin(4 * np.pi * freq * t) + 0.12 * np.sin(6 * np.pi * freq * t)
    return y * np.exp(-t * 5.0) * env(len(t), 0.005, 0.0, 1.0, 0.03) * vol


def cello(freq, dur, vol=1.0):
    t = secs(dur)
    y = sum(saw(2 * np.pi * freq * d * t + p) for d, p in ((1.0, 0.0), (1.004, 2.0), (0.996, 4.0))) / 3
    y = lowpass(y, 900)
    return y * env(len(t), 0.04, 0.1, 0.7, min(0.12, dur * 0.4)) * vol


def strings_stab(dur, vol=1.0):
    """A shriek of high strings: a cluster, bowed fast."""
    t = secs(dur)
    y = 0
    for f in (note_freq('E6'), note_freq('F6'), note_freq('B5'), note_freq('Bb6')):
        for d in (0.995, 1.0, 1.007):
            y = y + saw(2 * np.pi * f * d * t + rng.uniform(0, 6))
    y = lowpass(y / 12, 5200) * (0.7 + 0.3 * np.sign(np.sin(2 * np.pi * 15 * t)))
    return y * env(len(t), 0.01, 0.2, 0.75, dur * 0.45) * vol


def trombone_sag(notes, each, vol=1.0):
    """The let-down: a few falling notes, the last one sliding away."""
    out = []
    for i, nm in enumerate(notes):
        last = i == len(notes) - 1
        dur = each * (2.4 if last else 1.0)
        t = secs(dur)
        f = note_freq(nm) * (1 - (0.11 * (t / dur) ** 2 if last else 0)) * (1 + 0.012 * np.sin(2 * np.pi * 5.5 * t) * (t / dur))
        ph = 2 * np.pi * np.cumsum(f) / RATE
        y = saw(ph)
        wah = 500 + 1300 * np.exp(-t * (3 if last else 7))
        # the mute's wah: a cutoff that closes over the note (done in short pieces)
        z = np.zeros_like(y); step = 512
        for a in range(0, len(y), step):
            seg = y[max(0, a - step):a + 2 * step]
            fl = lowpass(seg, wah[a])
            z[a:a + step] = fl[a - max(0, a - step):a - max(0, a - step) + min(step, len(y) - a)]
        out.append(z * env(len(t), 0.03, 0.08, 0.8, 0.1 if not last else 0.5) * vol)
    return np.concatenate(out)


def squeak(vol=1.0, up=True):
    """One turn of a dry wooden axle."""
    dur = 0.11
    t = secs(dur)
    f0, f1 = (2100, 3100) if up else (3000, 2200)
    f = f0 + (f1 - f0) * (t / dur) ** 0.7 + 60 * np.sin(2 * np.pi * 90 * t)
    ph = 2 * np.pi * np.cumsum(f) / RATE
    y = np.sin(ph) + 0.4 * np.sin(2 * ph) + 0.2 * np.sin(3 * ph)
    return y * env(len(t), 0.008, 0.02, 0.8, 0.04) * vol


def gull(vol=1.0):
    out = []
    for k in range(3):
        dur = 0.24 - 0.03 * k
        t = secs(dur)
        f = 2300 - 700 * (t / dur) ** 1.5 + 150 * np.sin(2 * np.pi * 28 * t)
        ph = 2 * np.pi * np.cumsum(f) / RATE
        y = (np.sin(ph) + 0.5 * np.sin(2 * ph) + 0.25 * np.sin(3 * ph)) * env(len(t), 0.02, 0.05, 0.7, 0.08)
        out.append(y); out.append(np.zeros(int(0.07 * RATE)))
    return np.concatenate(out) * vol


def splash(vol=1.0):
    n = int(1.6 * RATE)
    t = np.arange(n) / RATE
    hiss = shaped_noise(n, 900, 7000) * np.exp(-t * 3.2) * (1 - np.exp(-t * 60))
    body = shaped_noise(n, 120, 700) * np.exp(-t * 6.0)
    bloop = np.sin(2 * np.pi * (140 * np.exp(-t * 4) + 60) * t) * np.exp(-t * 7)
    return (0.8 * hiss + 0.9 * body + 0.6 * bloop) * vol


class Mix:
    def __init__(self, seconds):
        self.l = np.zeros(int(seconds * RATE) + RATE); self.r = np.zeros_like(self.l)

    def add(self, at, y, vol=1.0, pan=0.0):
        a = int(at * RATE)
        if a < 0:
            y = y[-a:]; a = 0
        n = min(len(y), len(self.l) - a)
        if n <= 0:
            return
        gl = math.cos((pan + 1) * math.pi / 4); gr = math.sin((pan + 1) * math.pi / 4)
        self.l[a:a + n] += y[:n] * vol * gl * 1.4142; self.r[a:a + n] += y[:n] * vol * gr * 1.4142


# the jig (6/8, an eighth 0.19 s): bars of six eighths, '-' holds the note before
JIG = ['D5 B4 G4 B4 D5 G5', 'E5 C5 A4 C5 E5 A5', 'G5 F#5 E5 D5 C5 B4', 'A4 B4 C5 D5 - -',
       'D5 B4 G4 B4 D5 G5', 'E5 G5 E5 C5 A4 C5', 'B4 D5 G5 F#5 E5 F#5', 'G5 - - G4 - -']
CHORDS = ['G', 'Am', 'G', 'D', 'G', 'C', 'D', 'G']
ROOTS = {'G': ('G2', ['G3', 'B3', 'D4']), 'Am': ('A2', ['A3', 'C4', 'E4']), 'D': ('D2', ['F#3', 'A3', 'D4']), 'C': ('C2', ['G3', 'C4', 'E4'])}
EIGHTH = 0.19


def jig(mix, start, bars, vol=1.0, first_bar=0):
    for b in range(bars):
        bar = (first_bar + b) % len(JIG)
        t0 = start + b * 6 * EIGHTH
        cells = JIG[bar].split()
        i = 0
        while i < 6:
            j = i + 1
            while j < 6 and cells[j] == '-':
                j += 1
            f = note_freq(cells[i]); dur = (j - i) * EIGHTH * 0.92
            mix.add(t0 + i * EIGHTH, squeezebox(f, dur), 0.22 * vol, -0.15)
            mix.add(t0 + i * EIGHTH, whistle(f * 2, dur), 0.07 * vol, 0.25)
            i = j
        root, chord = ROOTS[CHORDS[bar]]
        mix.add(t0, bass(note_freq(root), 0.5), 0.5 * vol)
        mix.add(t0 + 3 * EIGHTH, bass(note_freq(root) * 1.5, 0.4), 0.35 * vol)
        for at in (2, 5):
            for nm in chord:
                mix.add(t0 + at * EIGHTH, squeezebox(note_freq(nm), EIGHTH * 0.6), 0.07 * vol, 0.1)


def soundtrack():
    fps = film1.FPS
    start = {}
    acc = 0
    for name, n in film1.SHOTS:
        start[name] = acc / fps; acc += n
    total = acc / fps
    mix = Mix(total)
    n = len(mix.l)
    t = np.arange(n) / RATE

    # the sea: a wash that swells and falls, different in each ear; nearer the water for the fin's shot
    near = np.zeros(n)
    a, b = int(start['fin'] * RATE), int(start['deadpan'] * RATE)
    near[a:b] = 1.0
    near = lowpass(near, 3.0)
    for pan, ph in ((-0.7, 0.0), (0.7, 1.9)):
        wash = shaped_noise(n, 180, 2600, -0.35) * (0.55 + 0.45 * np.sin(2 * np.pi * 0.23 * t + ph) * np.sin(2 * np.pi * 0.071 * t + ph * 2))
        mix.add(0, wash, 0.16, pan)
        lap = shaped_noise(n, 500, 5000) * np.clip(np.sin(2 * np.pi * 0.9 * t + ph * 3), 0, 1) ** 3
        mix.add(0, lap * near, 0.14, pan)
    # the engine: a slow two-stroke thump, further off when we are down by the fin or astern
    beat = 6.5
    ph = (t * beat) % 1.0
    thump = np.sin(2 * np.pi * 62 * t) * np.exp(-ph * 9) + 0.5 * np.sin(2 * np.pi * 124 * t + 1) * np.exp(-ph * 14)
    putt = shaped_noise(n, 300, 1400) * np.exp(-ph * 22)
    far = np.ones(n)
    far[a:b] = 0.3
    a2 = int((start['away'] + 1.0) * RATE)
    far[a2:] = np.clip(1.0 - (np.arange(n - a2) / RATE) * 0.22, 0.25, 1)
    far = lowpass(far, 2.0)
    mix.add(0, (thump * 0.8 + putt * 0.35) * far, 0.20, 0.1)

    # gulls over the island left behind
    mix.add(0.5, gull(), 0.10, -0.6)
    mix.add(2.3, gull(), 0.06, 0.5)
    mix.add(start['away'] + 2.2, gull(), 0.07, -0.5)

    # the jig, from the start until the fin slides in: it stops short, in the middle of a bar
    stop = start['wake'] + 1.35
    bars = int((stop - 0.25) / (6 * EIGHTH))
    jm = Mix(total)
    jig(jm, 0.25, bars + 1)
    cut = int(stop * RATE)
    fade = int(0.12 * RATE)
    gate = np.ones(n); gate[cut:] = 0; gate[cut - fade:cut] = np.linspace(1, 0, fade)
    mix.l += jm.l * gate; mix.r += jm.r * gate

    # the fin: a low pulse of two notes, quickening, up to the fright
    at = stop + 0.15
    gap = 0.62
    k = 0
    end = start['fin'] + 1.25
    while at < end:
        nm = 'E2' if k % 2 == 0 else 'G2'
        mix.add(at, cello(note_freq(nm), max(0.14, gap * 0.8)), 0.42 + 0.02 * k)
        mix.add(at, cello(note_freq(nm) * 2, max(0.14, gap * 0.8)), 0.12 + 0.01 * k)
        at += gap; gap = max(0.17, gap * 0.9); k += 1
    mix.add(start['fright'] + 0.05, strings_stab(1.9), 0.30)
    # ... and the post: the pulse stops dead, the wheels squeak, a trombone sags
    rise = start['fin'] + 1.3
    for i in range(14):
        mix.add(rise + 0.05 + i * 0.21, squeak(up=i % 2 == 0), 0.16 * (1.0 if i < 8 else 0.6), 0.3)
    mix.add(rise + 0.75, trombone_sag(['D4', 'C#4', 'C4', 'B3'], 0.36), 0.30, -0.1)
    # the look at us: one dry knock
    tk = secs(0.09)
    mix.add(start['deadpan'] + 1.75, np.sin(2 * np.pi * 820 * tk) * np.exp(-tk * 60), 0.35)
    # the fin goes over
    for i in range(4):
        mix.add(start['away'] + 0.15 + i * 0.2, squeak(up=i % 2 == 0), 0.12, 0.4)
    mix.add(start['away'] + 1.15, splash(), 0.55, 0.3)
    for i in range(6):
        mix.add(start['away'] + 1.9 + i * 0.26, squeak(up=i % 2 == 0), 0.10 * (1 - i / 8), 0.4)
    # the jig again to see the ferry off, ending on its last bar
    jm2 = Mix(total)
    jig(jm2, start['away'] + 1.5, 2, 0.9, first_bar=6)
    mix.l += jm2.l; mix.r += jm2.r

    out_n = int(total * RATE)
    st = np.stack([mix.l[:out_n], mix.r[:out_n]], 1)
    # in from silence, out with the picture
    fi = int(0.3 * RATE); fo = int(0.6 * RATE)
    st[:fi] *= np.linspace(0, 1, fi)[:, None]; st[-fo:] *= np.linspace(1, 0, fo)[:, None]
    st = np.tanh(st * 1.15) / 1.02
    return (st * 30000).astype(np.int16).reshape(-1)


if __name__ == '__main__':
    pcm = soundtrack()
    with wave.open(sys.argv[1], 'wb') as w:
        w.setnchannels(2); w.setsampwidth(2); w.setframerate(RATE); w.writeframes(pcm.tobytes())
    print('wrote', sys.argv[1], len(pcm) / 2 / RATE, 's')
