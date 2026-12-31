"""The last film's sound (film9.py, ENDLB), on the film's clock, 44.1 kHz stereo:

    python sound9.py <out.wav>          26 s
    soundtrack() -> int16 stereo samples (interleaved) at RATE, for make_film.py (`--film film9`)

No word and no voice: the instruments speak. The music is the opening film's waltz (tools/OpeningFilm/theme.py: its tune, its
chords, its players and its room -- the same code, read from that file, with this film's own score in the place of its): the
first phrase on a clarinet over the harp while they coo, left hanging on its fourth bar as the engine coughs; the second phrase
at a gallop for the chase, the tune's leap as a horn call when the pram takes the line; and the first phrase's second half,
broad, on the strings, coming home to D on the last picture -- as it never did in the opening film. His coo is a bassoon's two
notes, hers a flute's; the baby's "brrm" is a raspberry and its giggles a glockenspiel's. The pram's engine, its cough, the
kerb, his landing on the step, the brake and the rattle are made here (no recording, none of the game's samples); the gulls
are the free recordings the ferry films use (solo-seagull-sound-effects, Rango Mango, CC0 1.0), where the sounds folder has them.

The orchestra's samples (VSCO 2 Community Edition, CC0 1.0: tools/OpeningFilm/README.md) are read from the folder SOUND9_VSCO
names (the one that holds `vsco/`).
"""
import math
import os
import sys
import wave

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
OPENING = os.path.join(HERE, '..', 'OpeningFilm')
sys.path.insert(0, OPENING)
sys.path.insert(0, HERE)
VSCO = os.environ.get('SOUND9_VSCO', 'E:/dump/TEMP/dec22/music')
GULLS = os.environ.get('FERRYFILM_SOUNDS', 'E:/dump/TEMP/films/sounds')
import film9 as F          # noqa: E402

RATE = 44100
SR = RATE
LEN = F.TOTAL / F.FPS
LEVEL = 0.54                # the whole mix's level: about -19 LUFS, its peaks under -3 dB (the other films' loudness)
PEAK = 0.66                 # no sample over this (-3.6 dB; the true peak comes out under -3 dB)


def _orchestra():
    """theme.py's players (its mixer, note(), sing(), waltz(), pad(), harpy(), the tune A and B, the chords) without its score:
    the file's own code up to where its score begins, run here with this film's length."""
    src = open(os.path.join(OPENING, 'theme.py'), encoding='utf-8').read()
    head = src[:src.index('MARKS = []')].replace('LEN = 97.0', 'LEN = %.1f' % (LEN + 4.0))
    ns = {'__name__': 'theme9', '__file__': os.path.join(OPENING, 'theme.py')}
    here = os.getcwd()
    os.chdir(VSCO)
    try:
        exec(compile(head, 'theme.py', 'exec'), ns)
    finally:
        os.chdir(here)
    return ns


def music():
    """The score: (stereo samples, the room's send)."""
    o = _orchestra()
    note, sing, waltz, pad, harpy, A, B, CA, CB, CH = (o[k] for k in ('note', 'sing', 'waltz', 'pad', 'harpy', 'A', 'B', 'CA', 'CB', 'CH'))
    here = os.getcwd()
    os.chdir(VSCO)
    try:
        # 1. they coo: the tune's first four bars, a clarinet over the harp; his coo a bassoon, hers a flute; it stops on the
        #    fourth bar's long note (the dominant) as the engine coughs
        beat = 0.39; t = 0.2
        harpy(CA[:4], t, beat, .6); sing('cl', A[:4], t, beat, .95)
        for m, d in ((57, 0.0), (62, 0.28)):
            note('bn', m, F.COO[0] + d, 0.26, .8)                    # "coo-oo"
        for m, d in ((81, 0.55), (86, 0.8), (83, 1.05)):
            note('fl', m, F.COO[0] + d, 0.2, .85)                    # hers, higher
        for j, m in enumerate((93, 90, 93, 90, 86)):
            note('glock', m, F.LAUGH + 0.05 + j * 0.09, 0.5, .5)     # the baby's giggle at its own "brrm"
        note('vcpz', 45, F.COUGH + 0.02, 0.5, 1.0); note('cbpz', 33 + 12, F.COUGH + 0.02, 0.5, 1.0)       # (plunk)
        for m in (61, 64, 67):
            note('vlntr', m, F.CATCH, F.GO + 0.7 - F.CATCH, .5)      # a held breath: A7, trembling
        # 2. the chase: the second phrase at a gallop (oboe and bassoon, marimba off the beat), then the first on the violins
        beat = 0.262; t = 6.4
        waltz(CB, t, beat, v=1.15); sing('ob', B, t, beat, 1.15); sing('bn', B, t, beat, .95, up=-12, legato=.7)
        for i, c in enumerate(CB):
            for j in (1, 2):
                note('mar', CH[c][1][2] + 12, t + (3 * i + j) * beat, .25, .6)
        t += 24 * beat                                               # 12.69: he is aboard
        pad(CA[:4], t, beat, .7); waltz(CA[:4], t, beat, v=1.15)
        sing('vln', A[:4], t, beat, 1.3); sing('vlnpz', A[:4], t, beat, .5, up=12)
        for j, m in enumerate((90, 93, 90, 86, 90, 93)):
            note('glock', m, F.GIGGLE + j * 0.085, 0.5, .55)         # the giggle from below
        t += 12 * beat                                               # 15.83: the straight
        run = ['A', 'A7', 'A', 'A7']
        waltz(run, t, beat, v=1.2); pad(run, t, beat, .7)
        k = 0
        for bar in range(4):                                         # a scale climbing to the line
            for j in range(3):
                m = (64, 66, 67, 69, 71, 73, 74, 76, 78, 79, 81, 83)[k]; k += 1
                if t + (3 * bar + j) * beat < F.CROSS - 0.05:
                    note('vln', m, t + (3 * bar + j) * beat, beat * .9, 1.1); note('fl', m + 12, t + (3 * bar + j) * beat, beat * .8, .7)
        # the line: the tune's leap as a horn call, a glockenspiel on top
        c = F.CROSS
        for m, a, d in ((66 - 12, 0.0, .2), (69 - 12, 0.2, .2), (76 - 12, 0.4, .75)):
            note('horn', m, c + a, d, 1.0); note('horn', m + 12, c + a, d, .6)
        note('glock', 88, c + 0.4, 1.5, .8)
        for m in (57, 61, 64, 67):
            note('vla' if m < 62 else 'vln', m, c + 0.4, F.STOP - c - 0.35, .6)          # A7 held while it rolls to a stop
        note('cbpz', 45, F.STOP + 0.02, 0.6, 1.0)
        # 3. home: the first phrase's second half, broad, on the strings; it lands on D as the last picture is there
        beat = (F.LAST + 0.2 - 19.62) / 9.0
        t = 19.62
        pad(CA[4:8], t, beat, .6, ks=(('vla', 1), ('vla', 2), ('vc', 0))); harpy(CA[4:7], t, beat, .55)
        sing('vln', A[4:7], t, beat, 1.15, legato=1.05); sing('cl', A[4:7], t, beat, .7, up=-12)
        for j, m in enumerate((90, 93, 90, 93, 86)):
            note('glock', m, F.CUP + 0.42 + j * 0.09, 0.5, .5)       # the giggle, the rattle held up
        t += 9 * beat                                                # home
        hold = LEN - t - 0.25
        for k_, m, v in (('vln', 74, 1.1), ('vln', 66, .6), ('vla', 62, .6), ('vla', 57, .55), ('vc', 50, .75), ('vc', 38, .7), ('cl', 62, .5), ('horn', 54, .45)):
            note(k_, m, t, hold, v)
        for j, m in enumerate((38, 50, 57, 62, 66, 69, 74, 78, 81, 86)):
            note('harp', m, t + j * 0.07, 2.2, .7)
        note('glock', 86, t + 0.72, 2.2, .7); note('glock', 90, t + 1.0, 2.2, .45)
        note('cbpz', 38, t, 1.2, 1.0)
    finally:
        os.chdir(here)
    return o['dry'], o['wet'], o['rng']


def room(dry, wet, rng):
    """theme.py's room and level (its last lines), for this film's length."""
    n = int(LEN * SR); dry = dry[:n]; wet = wet[:n]; L = int(2.1 * SR); s = np.arange(L) / SR
    ir = rng.standard_normal((L, 2)) * np.exp(-s * 3.3)[:, None] * np.clip((s - .012) / .02, 0, 1)[:, None]; N = 1 << (n + L).bit_length()
    fr = np.fft.rfftfreq(N, 1 / SR); damp = 1 / (1 + (fr / 4200) ** 2) * (fr / (fr + 140))
    rev = np.fft.irfft(np.fft.rfft(wet, N, axis=0) * np.fft.rfft(ir, N, axis=0) * damp[:, None], N, axis=0)[:n]
    out = dry + rev * (np.sqrt((wet ** 2).mean()) / np.sqrt((rev ** 2).mean())) * .75
    pk = np.abs(out).max()
    return np.tanh(out / pk * 1.25) / np.tanh(1.25) * .8


# ---------------------------------------------------------------- the effects
def _n(d):
    return int(d * SR)


def lowpass(x, hz):
    S = np.fft.rfft(x); f = np.fft.rfftfreq(len(x), 1 / SR)
    return np.fft.irfft(S / (1 + (f / hz) ** 4), len(x))


def bandpass(x, lo, hi):
    S = np.fft.rfft(x); f = np.fft.rfftfreq(len(x), 1 / SR)
    return np.fft.irfft(S * (f / (f + lo)) ** 2 / (1 + (f / hi) ** 4), len(x))


def put(out, y, t, vol=1.0, pan=0.0):
    p = int(t * SR)
    if p >= len(out) or p < 0:
        return
    y = y[:len(out) - p]
    g = np.array([math.cos((pan + 1) * math.pi / 4), math.sin((pan + 1) * math.pi / 4)]) * 1.41
    out[p:p + len(y)] += y[:, None] * g * vol


def engine(rng):
    """The pram's little two-stroke over the whole film (mono): a cough, another, then it catches -- a putt for every firing, the
    firings faster as the pram is (film9.gone), a pop as it cuts out."""
    n = _n(LEN); y = np.zeros(n)
    body = lambda d, f0: np.sin(2 * np.pi * f0 * np.arange(_n(d)) / SR * (1 - 0.25 * np.arange(_n(d)) / _n(d))) * np.exp(-np.arange(_n(d)) / SR * 38)

    def putt(t, f0=118.0, v=1.0):
        d = 0.085
        k = _n(d); u = np.arange(k) / SR
        p = body(d, f0) + 0.5 * body(d, f0 * 2.3) + 0.45 * bandpass(rng.standard_normal(k), 700, 3200) * np.exp(-u * 70)
        a = int(t * SR)
        if 0 <= a < n - k:
            y[a:a + k] += p * v
    for t, v in ((F.COUGH, 1.0), (F.COUGH + 0.11, 0.7), (F.COUGH + 0.2, 0.45), (F.CATCH - 0.12, 0.8)):     # the cough: it turns over, dies; again
        putt(t, 96.0, v)
    t = F.CATCH
    while t < F.STOP:
        v = (F.gone(t + 0.05) - F.gone(t - 0.05)) / 0.1          # metres a second
        rate = 7.5 + 5.2 * max(0.0, v)                          # firings a second
        putt(t, 104.0 + 9.0 * v + rng.uniform(-3, 3), 0.8 + 0.2 * rng.uniform())
        t += 1.0 / rate * (1 + rng.uniform(-0.06, 0.06))
    putt(F.STOP + 0.04, 80.0, 1.3)                               # the last pop
    return np.tanh(y * 1.6) / 1.6


def raspberry(rng, d=0.42):
    """ "Brrm": a baby's lips."""
    k = _n(d); u = np.arange(k) / SR
    f = 31.0 - 9.0 * u / d
    flap = (np.sin(2 * np.pi * np.cumsum(f) / SR) > 0.1).astype(float)
    flap = lowpass(flap, 900)
    tone = np.sin(2 * np.pi * np.cumsum(210 + 60 * np.sin(u * 9)) / SR) * 0.5 + bandpass(rng.standard_normal(k), 300, 2400) * 0.7
    return tone * flap * np.sin(np.pi * np.clip(u / d, 0, 1)) ** 0.5


def thud(rng, d=0.22, f0=70.0, noise=0.5):
    k = _n(d); u = np.arange(k) / SR
    return np.sin(2 * np.pi * f0 * u * (1 - 0.5 * u / d)) * np.exp(-u * 22) + noise * lowpass(rng.standard_normal(k), 900) * np.exp(-u * 45)


def clank(rng, d=0.35, fs=(1320.0, 2090.0, 3140.0)):
    k = _n(d); u = np.arange(k) / SR
    return sum(np.sin(2 * np.pi * f * u + i) * np.exp(-u * (18 + 9 * i)) / (1 + i) for i, f in enumerate(fs))


def swish(rng, d=0.4, lo=500, hi=4200):
    k = _n(d); u = np.arange(k) / SR
    return bandpass(rng.standard_normal(k), lo, hi) * np.sin(np.pi * u / d) ** 2


def squeal(d=0.55):
    """The brake: his shoes on the tarmac."""
    k = _n(d); u = np.arange(k) / SR
    f = 1500 - 500 * (u / d) ** 2
    ph = 2 * np.pi * np.cumsum(f * (1 + 0.01 * np.sin(u * 190))) / SR
    return (np.sin(ph) + 0.4 * np.sin(2 * ph) + 0.2 * np.sin(3 * ph)) * np.sin(np.pi * u / d) ** 0.7 * 0.5


def rattle(rng, d=0.9):
    k = _n(d); u = np.arange(k) / SR
    y = np.zeros(k)
    for j in range(int(d / 0.085)):
        a = _n(j * 0.085 + rng.uniform(0, 0.01)); m = _n(0.05)
        if a + m < k:
            y[a:a + m] += bandpass(rng.standard_normal(m), 3500, 9000) * np.exp(-np.arange(m) / SR * 90) * (0.6 + 0.4 * rng.uniform())
    return y


def footfalls():
    """Every foot that comes down in the film, from the runs' own plan (run9: film9.runs()): (time, who, what), what = 'step',
    'push' (the foot he leaps from), 'on' (a foot on the pram's step), 'stop' (her two feet as she stops at the pram)."""
    RR = F.runs()
    cut = F.shot_start('chase') / F.FPS
    rows = []
    for name, who, a, b in (('tw_off', 'tw', F.RUN, cut), ('zo_off', 'zo', F.RUN, cut), ('tw_chase', 'tw', cut, F.LEAP), ('zo', 'zo', cut, F.ZO_STOP + 0.01)):
        R = RR[name]
        for key in ('l', 'r'):
            for pl in R.plants[key]:
                t = float(pl[0])
                if a <= t < b:
                    rows.append((t, who, 'stop' if float(pl[1]) > 1e8 else 'step'))
    last = max(r for r in rows if r[1] == 'tw')
    rows[rows.index(last)] = (last[0], 'tw', 'push')
    rows += [(F.LAND - 0.02, 'tw', 'on'), (F.LAND + 0.03, 'tw', 'on')]       # (film9.chase_frame: his two feet meet the step)
    return sorted(rows)


def feet(rng):
    """The feet alone (the same sounds the mix has): running on earth, on the tarmac after the kerb, the push into the leap, both
    feet on the pram's step, her stop."""
    out = np.zeros((_n(LEN), 2))
    cut = F.shot_start('chase') / F.FPS; line = F.shot_start('line') / F.FPS
    for t, who, what in footfalls():
        pan = -0.15 if who == 'tw' else 0.2
        tar = t >= (F.BUMP if who == 'tw' else F.BUMP + 1.1)                 # (she comes over the kerb a second after the pram)
        if what == 'on':
            put(out, thud(rng, 0.2, 120.0, 0.8), t, 0.24, pan)
        elif what == 'push':
            put(out, thud(rng, 0.12, 170.0, 1.0) * 0.6, t, 0.42, pan)
        elif what == 'stop':
            put(out, thud(rng, 0.11, 180.0, 0.9) * 0.6, t, 0.26, pan)
        else:
            vol = 0.25 if t < cut else (0.32 if who == 'tw' else 0.14) if t < line else 0.2
            put(out, thud(rng, 0.09, 210.0 if tar else 150.0, 0.9) * 0.6, t, vol, pan)
    return out


def gull(name):
    p = os.path.join(GULLS, 'solo-seagull-sound-effects', name)
    if not os.path.exists(p):
        return None
    w = wave.open(p)
    x = np.frombuffer(w.readframes(w.getnframes()), '<i2').reshape(-1, w.getnchannels()).mean(1) / 32768
    if w.getframerate() != SR:
        x = np.interp(np.arange(int(len(x) * SR / w.getframerate())) * w.getframerate() / SR, np.arange(len(x)), x)
    return x / (np.abs(x).max() + 1e-9)


def effects():
    rng = np.random.default_rng(9)
    n = _n(LEN); out = np.zeros((n, 2))
    # the afternoon: a little sea, far off, two gulls
    sea = lowpass(rng.standard_normal(n), 500) * (0.6 + 0.4 * np.sin(2 * np.pi * np.arange(n) / SR / 5.3)) * 2.0
    put(out, sea, 0.0, 0.05, -0.2); put(out, np.roll(sea, SR), 0.0, 0.05, 0.3)
    for name, t, v, pan in (('Seagull_Ambient_1.wav', 0.5, 0.10, -0.5), ('Seagull_Ambient_5.wav', 20.2, 0.07, 0.5)):
        g = gull(name)
        if g is not None:
            put(out, g, t, v, pan)
    put(out, raspberry(rng), F.BRRM, 0.5)
    e = engine(rng)
    # how near the engine is: under us in the pram's shots, across the yard and down the track in the two others
    lvl = np.ones(n) * 0.42
    u = np.arange(n) / SR
    for a, b, v0, v1 in ((F.shot_start('off') / F.FPS, F.shot_start('chase') / F.FPS, 0.3, 0.42), (F.shot_start('line') / F.FPS, F.STOP + 0.3, 0.16, 0.42)):
        m = (u >= a) & (u < b)
        lvl[m] = v0 + (v1 - v0) * ((u[m] - a) / (b - a)) ** 2
    put(out, e * lvl, 0.0, 1.0)
    # their feet, where the runs put them down
    out += feet(rng)
    put(out, swish(rng, 0.3), F.REACH + 0.2, 0.2, -0.3)                  # his grab
    put(out, thud(rng, 0.25, 85.0), F.BUMP, 0.6)                         # the kerb
    put(out, clank(rng, 0.3, (900.0, 1730.0, 2600.0)), F.BUMP + 0.02, 0.25)
    put(out, thud(rng, 0.2, 100.0), F.BUMP + 0.4, 0.6)
    put(out, swish(rng, 0.36, 300, 2600), F.LEAP, 0.4, -0.2)             # the leap
    put(out, clank(rng), F.LAND + 0.03, 0.3)                             # on the step (his feet: feet())
    td = max(np.arange(F.LAND, F.LAND + 0.3, 0.005), key=lambda t_: F.spring_at(float(t_))[0])
    put(out, thud(rng, 0.3, 58.0, 0.25), float(td) - 0.06, 0.26)         # the pram goes down on its springs under him ...
    put(out, clank(rng, 0.25, (410.0, 660.0, 1040.0)), float(td), 0.12)  # ... to its lowest, and creaks
    put(out, squeal(), F.STOP - 0.62, 0.16)                              # his shoes
    put(out, rattle(rng, 0.8), F.CUP + 0.3, 0.3)                         # the rattle, held up
    put(out, rattle(rng, 0.3), F.LAST - 0.3, 0.15)
    return out


def mix():
    dry, wet, rng = music()
    m = room(dry, wet, rng)
    n = min(len(m), _n(LEN))
    out = np.zeros((_n(LEN), 2))
    out[:n] = m[:n] * 0.9
    out += effects()
    # the end: down with the picture
    u = np.arange(len(out)) / SR
    out *= np.clip((F.FADE[1] + 0.08 - u) / 0.55, 0, 1)[:, None]
    out = out * LEVEL                   # by level alone: nothing squeezed
    pk = np.abs(out).max()
    if pk > PEAK:                       # (the loudest knock: the whole mix down with it, not the knock flattened)
        out *= PEAK / pk
    return out


def soundtrack():
    return (np.clip(mix(), -1, 1) * 32767).astype('<i2').reshape(-1)


if __name__ == '__main__':
    pcm = soundtrack()
    w = wave.open(sys.argv[1] if len(sys.argv) > 1 else 'ending.wav', 'wb'); w.setnchannels(2); w.setsampwidth(2); w.setframerate(RATE)
    w.writeframes(pcm.tobytes()); w.close()
    x = pcm.reshape(-1, 2) / 32768
    print('%.2f s' % (len(x) / RATE))
    for a, b, what in ((0, F.COUGH, 'they coo'), (F.COUGH, 6.4, 'the engine'), (6.4, F.CROSS, 'the chase'), (F.CROSS, F.STOP + 0.5, 'the line'), (19.5, F.LAST, 'home'), (F.LAST, LEN, 'the last picture')):
        q = x[int(a * RATE):int(b * RATE)]
        print('%-18s rms %5.1f dB  peak %5.1f dB' % (what, 20 * np.log10(np.sqrt((q ** 2).mean()) + 1e-9), 20 * np.log10(np.abs(q).max() + 1e-9)))
