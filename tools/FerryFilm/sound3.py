"""Film 3's sound (the Polar dream's two endings, DREAMF and DREAMT): the two engines in the air and the wind past them, the
wheels coming down and sliding; the crystal's hum, its light's chime, the burst as it opens; FunFrock growing (a low swell, a
drum as he stands whole) and his laugh -- no voice: a brass-like growl in bursts; the finger's flick and the digger whizzing
off; the fall's whistle; the white, and the soft end by the bed. For DREAMT also the red car's crunch on the plateau's lip,
its bumper creaking and slipping, and a music box by the candle while he steers in his sleep.

    soundtrack(film) -> int16 stereo samples (interleaved) at 22,050 Hz for the whole film ('F' or 'T')
    sound3.py F|T <out.wav>

The engines are recordings (CC0: racing-car-engine-sound-loops by domasx2, opengameart.org; E:/dump/TEMP/films/sounds,
SOURCES.txt), read as 22,050 Hz mono from DREAMFILM_SOUNDS (`sound3.py fetch` makes them there with ffmpeg); without them the
engines are synthesized. Everything else is arithmetic, as films 1 and 2; none of the game's samples. Levels as sound2's.
Timed against film3's marks.
"""
import math
import os
import subprocess
import sys
import wave
import numpy as np
import film3 as F
from sound1 import RATE, secs, shaped_noise, lowpass, env, saw, note_freq, Mix
from sound2 import bandpass, follow, celesta, pad, bassoon, timp, crackle, whoosh, sproing, tok, glass, pizz

rng = np.random.default_rng(2027)
SOUNDS = os.environ.get('DREAMFILM_SOUNDS', os.path.join(F.WORK, 'sounds'))
SOURCE = os.environ.get('DREAMFILM_SOUND_SOURCE', 'E:/dump/TEMP/films/sounds/racing-car-engine-sound-loops')
LOOPS = {'red': 'loop_3_0.wav', 'digger': 'loop_0.wav'}


def fetch():
    import imageio_ffmpeg
    os.makedirs(SOUNDS, exist_ok=True)
    for f in LOOPS.values():
        subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(), '-y', '-loglevel', 'error', '-i', os.path.join(SOURCE, f), '-ac', '1', '-ar', str(RATE), os.path.join(SOUNDS, f)], check=True)
        print('wrote', os.path.join(SOUNDS, f))


def _loop(which):
    p = os.path.join(SOUNDS, LOOPS[which])
    if not os.path.exists(p):
        return None
    with wave.open(p, 'rb') as w:
        y = np.frombuffer(w.readframes(w.getnframes()), np.int16).astype(float) / 32768.0
    return y / (np.abs(y).max() + 1e-9)


def engine(which, rev, n):
    """An engine for n samples, its speed following rev (an array, 1: the recording's own): the loop read at that rate (a
    cross-fade over its join); synthesized (a rough saw and its firing) where there is no recording."""
    y = _loop(which)
    if y is None:
        f0 = 55.0 if which == 'digger' else 95.0
        ph = 2 * np.pi * np.cumsum(f0 * rev) / RATE
        out = saw(ph) * 0.6 + 0.5 * np.sign(np.sin(ph * 0.5)) * (0.5 + 0.5 * np.sin(ph * 3)) + 0.25 * shaped_noise(n, 200, 2500) * (0.5 + 0.5 * np.sin(ph))
        return lowpass(out, 1800 if which == 'digger' else 3200) * 0.8
    L = len(y); x = int(0.03 * RATE)
    fade = np.linspace(0, 1, x)
    y = np.concatenate([y[:L - x], y[L - x:] * (1 - fade) + y[:x] * fade])[x // 2:]       # (the join smoothed)
    L = len(y)
    pos = np.cumsum(rev) % (L - 1)
    i = pos.astype(int); fr = pos - i
    return y[i] * (1 - fr) + y[i + 1] * fr


def thud(vol=1.0, low=70.0):
    t = secs(0.5)
    f = low * (1 + 1.4 * np.exp(-t * 30))
    body = np.sin(2 * np.pi * np.cumsum(f) / RATE) * np.exp(-t * 11)
    slap = shaped_noise(len(t), 300, 5000) * np.exp(-t * 45)
    return (body + 0.6 * slap) * vol


def screech(dur, vol=1.0, f0=1500.0):
    """Tyres sliding: a squeal that sags, grit under it."""
    n = int(dur * RATE); t = np.arange(n) / RATE
    f = f0 * (1 - 0.35 * t / dur) * (1 + 0.02 * np.sin(2 * np.pi * 31 * t))
    sq = np.sin(2 * np.pi * np.cumsum(f) / RATE) * (0.6 + 0.4 * shaped_noise(n, 20, 90))
    grit = shaped_noise(n, 900, 5000)
    return (0.5 * sq + 0.6 * grit) * np.exp(-t * (2.6 / dur)) * (1 - np.exp(-t * 80)) * vol


def clang(vol=1.0):
    """Metal on rock: the red car's nose on the plateau's lip."""
    t = secs(0.9)
    y = sum(np.sin(2 * np.pi * f * t + i) * np.exp(-t * d) for i, (f, d) in enumerate(((311, 7), (523, 9), (847, 12), (1290, 16), (2110, 22))))
    return (y * 0.3 + shaped_noise(len(t), 400, 7000) * np.exp(-t * 30) + thud(0.8, 90)[:1].sum() * 0) * vol


def creak(dur, vol=1.0, f0=420.0):
    """Metal creaking: a rubbed, stuttering squeal."""
    n = int(dur * RATE); t = np.arange(n) / RATE
    f = f0 * (1 + 0.25 * np.sin(2 * np.pi * 1.3 * t) + 0.5 * t / dur)
    stick = (np.sin(2 * np.pi * np.cumsum(18 + 30 * t / dur) / RATE) > 0.2).astype(float)
    y = saw(2 * np.pi * np.cumsum(f) / RATE) * lowpass(stick, 200)
    return bandpass(y, 300, 3500) * np.sin(np.pi * t / dur) ** 0.5 * vol


def hum(dur, vol=1.0, root=110.0, rise=0.0):
    """The crystal's hum: a stack of pure tones a fifth and an octave apart, beating slowly; rise: its pitch climbing."""
    n = int(dur * RATE); t = np.arange(n) / RATE
    k = 1 + rise * (t / dur) ** 2
    y = 0
    for mul, a in ((1, 1.0), (1.5, 0.6), (2, 0.5), (3, 0.3), (4.02, 0.2), (6.01, 0.1)):
        y = y + a * np.sin(2 * np.pi * np.cumsum(root * mul * k * (1 + 0.002 * np.sin(2 * np.pi * (0.7 + 0.13 * mul) * t))) / RATE)
    return y / 2.7 * (0.8 + 0.2 * np.sin(2 * np.pi * 5.5 * t)) * vol


def growl(dur, f0=62.0, vol=1.0, fall=0.12):
    """A growl from the giant's chest: brass-like, low, its pitch sagging."""
    n = int(dur * RATE); t = np.arange(n) / RATE
    ph = 2 * np.pi * np.cumsum(f0 * (1 - fall * t / dur) * (1 + 0.012 * np.sin(2 * np.pi * 23 * t))) / RATE
    y = saw(ph) + 0.6 * saw(ph * 2.005) + 0.3 * saw(ph * 3.01)
    y = lowpass(y, 500) + 0.5 * bandpass(y, 700, 1300)
    return y * env(n, 0.03, 0.06, 0.7, dur * 0.45) * vol


def swell(dur, vol=1.0, f0=38.0, up=2.0):
    """A low swell, rising: the giant growing."""
    n = int(dur * RATE); t = np.arange(n) / RATE
    f = f0 * up ** (t / dur)
    y = 0
    for mul, a in ((1, 1.0), (1.5, 0.5), (2.01, 0.6), (3.02, 0.35), (4.03, 0.2)):
        y = y + a * saw(2 * np.pi * np.cumsum(f * mul) / RATE + mul)
    y = lowpass(y, 260 + 700 * (t / dur) ** 2 if False else 700)
    return y / 2.5 * (t / dur) ** 1.5 * vol + shaped_noise(n, 30, 160) * (t / dur) ** 2 * 0.6 * vol


def whistle_fall(dur, vol=1.0, f0=2100.0, f1=520.0):
    """The falling whistle (the cartoons')."""
    n = int(dur * RATE); t = np.arange(n) / RATE
    f = f0 * (f1 / f0) ** ((t / dur) ** 0.8) * (1 + 0.012 * np.sin(2 * np.pi * 6.5 * t))
    y = np.sin(2 * np.pi * np.cumsum(f) / RATE) + 0.2 * np.sin(4 * np.pi * np.cumsum(f) / RATE)
    return y * env(n, 0.05, 0.0, 1.0, dur * 0.3) * vol


def rustle(vol=1.0, dur=0.25):
    n = int(dur * RATE); t = np.arange(n) / RATE
    return shaped_noise(n, 1200, 6000) * np.sin(np.pi * t / dur) ** 2 * (0.6 + 0.4 * shaped_noise(n, 10, 40)) * vol


def music_box(freq, vol=1.0):
    t = secs(1.4)
    y = np.sin(2 * np.pi * freq * t) + 0.4 * np.sin(2 * np.pi * freq * 3.01 * t) * np.exp(-t * 7) + 0.25 * np.sin(2 * np.pi * freq * 5.4 * t) * np.exp(-t * 14)
    return y * np.exp(-t * 3.6) * env(len(t), 0.002, 0, 1, 0.05) * vol


def soundtrack(film='F'):
    total = F.total(film) / F.FPS
    mix = Mix(total)
    n = len(mix.l)
    t = np.arange(n) / RATE

    def m(name, u=0.0):
        return F.mark(film, name, u)

    def gate(a, b, fa=0.08, fb=0.15):
        return np.clip((t - a) / fa, 0, 1) * np.clip((b - t) / fb, 0, 1)

    first, second = ('red', 'digger') if film == 'F' else ('digger', 'red')
    land = m('land')
    # the wind: past the cars in the air; up on the peak; howling by as he falls; none in the bedroom
    out_end = m('hand') if film == 'F' else m('bed')
    air = gate(0.0, land, 0.25, 0.1)
    w = shaped_noise(n, 250, 2600, -0.2)
    mix.add(0, w * air * (0.7 + 0.3 * np.sin(2 * np.pi * 0.9 * t)), 0.2, -0.3)
    mix.add(0, np.roll(w, RATE) * air, 0.16, 0.4)
    top = gate(land, out_end, 0.3, 0.5)
    mix.add(0, shaped_noise(n, 150, 1100, -0.3) * top * (0.6 + 0.4 * np.sin(2 * np.pi * 0.23 * t + 1)), 0.07, 0.2)
    mix.add(0, shaped_noise(n, 60, 420, -0.4) * top, 0.05, -0.2)           # (the sea, far below)

    # the engines: both flat out in the air (the first one past us first), then down, sliding, ticking over, off
    for who, lag, pan, t_touch, t_off in ((first, 0.0, -0.25, land + F.TOUCH1, land + F.STOP1 + 0.5), (second, 0.35, 0.3, land + F.TOUCH2, land + F.TOUCH2 + 1.2)):
        base = 1.0 if who == 'red' else 0.62
        rev = follow(lambda x: base * (1.45 + 0.1 * math.sin(x * 9) if x < t_touch else 0.55 + 0.9 * math.exp(-(x - t_touch) * 4)), n)
        e = engine(who, rev, n)
        near = np.exp(-((t - (0.9 + lag)) / 0.7) ** 2)                      # (it passes us in the leap)
        g = gate(0.0, t_off, 0.2, 0.45) * (0.45 + 0.75 * near) * np.where(t > t_touch, 0.6, 1.0)
        mix.add(0, e * g, 0.2 if who == 'red' else 0.24, pan)
    mix.add(land + F.TOUCH1 - 0.01, thud(1.0, 70), 0.5, -0.1)
    mix.add(land + F.TOUCH1 + 0.36, thud(0.6, 85), 0.35, -0.1)
    mix.add(land + F.TOUCH1 + 0.38, screech(0.75, 1.0, 1500 if first == 'red' else 1100), 0.2, -0.15)
    if film == 'F':
        mix.add(land + F.TOUCH2 - 0.01, thud(0.9, 60), 0.4, 0.3)
        mix.add(land + F.TOUCH2 + 0.36, screech(0.6, 1.0, 1100), 0.14, 0.3)
    else:
        mix.add(land + F.TOUCH2 - 0.01, clang(1.0), 0.4, 0.3)
        mix.add(land + F.TOUCH2 + 0.0, thud(0.9, 55), 0.35, 0.3)
        mix.add(land + F.TOUCH2 + 0.25, creak(0.6, 1.0, 380), 0.12, 0.3)

    # the crystal: its hum from the moment it lights, a chime of glass as it does
    c0 = m('crystal', F.LIGHT_UP)
    if film == 'F':
        c1 = m('fall', 0.6)
        mix.add(c0 - 0.1, hum(c1 - c0 + 0.1, 1.0, 110.0) * np.clip(np.arange(int((c1 - c0 + 0.1) * RATE)) / (0.3 * RATE), 0, 1) * np.clip((c1 - c0 + 0.1 - np.arange(int((c1 - c0 + 0.1) * RATE)) / RATE) / 0.5, 0, 1), 0.085, 0.2)
        for i, nm in enumerate(('A5', 'E6', 'A6', 'C#7')):
            mix.add(c0 + i * 0.05, glass(note_freq(nm), 1.4), 0.09, 0.2)
        mix.add(c0 - 0.05, whoosh(0.7), 0.12, 0.2)
        # he grows: the swell, a drum as he stands whole
        g0, g1 = m('giant', F.GROW[0]), m('giant', F.GROW[1])
        mix.add(m('crystal', 14 / F.FPS), swell(g1 - m('crystal', 14 / F.FPS), 1.0), 0.34, 0.0)
        mix.add(g1 - 0.03, timp(note_freq('D2')), 0.5, 0.0)
        mix.add(g1 - 0.03, thud(1.0, 45), 0.5, 0.0)
        mix.add(g1, pad([note_freq(x) for x in ('D2', 'A2', 'F3', 'Ab3')], m('look') - g1 + 0.3, attack=0.05, release=0.4, cutoff=900), 0.16, 0.0)
        # no laugh: a deep, slow rumble from his chest as his head comes down toward the peak
        la = m('giant', F.TURN)
        mix.add(la, growl(m('look') - la + 0.3, 36.0, 1.0, fall=-0.12), 0.36, 0.0)
        mix.add(la + 0.1, thud(1.0, 38), 0.3, 0.0)
        # he looks: a low held note, the air moving as the face comes down
        lk = m('look')
        mix.add(lk, pad([note_freq(x) for x in ('D2', 'Eb3', 'A3')], 1.9, attack=0.4, release=0.3, cutoff=700), 0.17, 0.0)
        mix.add(lk + F.FACE_DOWN[0], whoosh(1.0, 1.0, up=False), 0.2, -0.2)
        mix.add(lk + F.FACE_DOWN[1] - 0.1, growl(0.8, 40.0, 1.0, fall=-0.2), 0.3, 0.0)   # (the rumble again as he stops over the digger)
        # the flick: the finger cocked (a string tightening), let go (a crack and a sproing), the digger whizzing off
        fk = m('flick')
        mix.add(fk, whoosh(0.5, 1.0, up=False), 0.16, 0.4)
        mix.add(fk + 0.45, thud(0.7, 50), 0.3, 0.4)                                  # (the hand down on the plateau)
        nt = int((F.FLICK - F.COCK) * RATE)
        tt = np.arange(nt) / RATE
        mix.add(fk + F.COCK, np.sin(2 * np.pi * np.cumsum(300 + 900 * (tt / tt[-1]) ** 2) / RATE) * (0.5 + 0.5 * np.sin(2 * np.pi * 28 * tt)) * (tt / tt[-1]), 0.1, 0.2)
        mix.add(fk + F.FLICK - 0.01, tok(), 0.5, 0.1)
        mix.add(fk + F.FLICK, thud(0.8, 120), 0.4, 0.1)
        mix.add(fk + F.FLICK + 0.01, sproing(), 0.25, 0.0)
        mix.add(fk + F.FLICK + 0.05, whistle_fall(0.75, 1.0, 900, 2600), 0.1, -0.4)  # (off it goes, up and away)
        # the fall: the whistle down, the wind, the digger's engine coughing; all of it drowned in the white
        fl = m('fall')
        mix.add(fl - 0.05, whistle_fall(m('hand') - fl + 0.3), 0.15, 0.0)
        fw = gate(fl, m('hand', 0.3), 0.15, 0.5)
        mix.add(0, shaped_noise(n, 300, 3500, -0.1) * fw * (0.5 + 0.5 * np.clip((t - fl) / 1.2, 0, 1)), 0.2, 0.0)
        # the white and the hand: a far, thin chord; the hand lands (soft, deep); the room: quiet, warm, cloth as she shakes him
        hd = m('hand')
        mix.add(hd - 0.3, pad([note_freq(x) for x in ('A4', 'E5', 'B5')], 1.3, attack=0.4, release=0.5, cutoff=3000), 0.07, 0.0)
        mix.add(hd + F.TOUCH - 0.02, thud(0.8, 55), 0.3, 0.2)
        mix.add(hd + F.TOUCH, celesta(note_freq('A5'), 1.2), 0.1, 0.2)
        mix.add(hd + F.TOUCH + 0.05, pad([note_freq(x) for x in ('D3', 'A3', 'F#4', 'A4')], total - hd - F.TOUCH, attack=0.5, release=0.6, cutoff=1500), 0.1, 0.0)
        for a in F.SHAKES:
            mix.add(hd + a - 0.02, rustle(1.0, 0.28), 0.1, 0.25)
            mix.add(hd + a, thud(0.3, 110), 0.08, 0.2)
        for i, nm in enumerate(('F#5', 'A5', 'D6')):
            mix.add(hd + F.SHAKES[1] + 0.2 + i * 0.28, music_box(note_freq(nm)), 0.06, -0.2)
    else:
        c1 = m('bed', 0.5)
        dur = c1 - c0 + 0.1
        e_ = np.clip(np.arange(int(dur * RATE)) / (0.3 * RATE), 0, 1) * np.clip((dur - np.arange(int(dur * RATE)) / RATE) / 0.6, 0, 1)
        mix.add(c0 - 0.1, hum(dur, 1.0, 110.0, rise=0.0) * e_, 0.08, 0.2)
        for i, nm in enumerate(('A5', 'E6', 'A6', 'C#7')):
            mix.add(c0 + i * 0.05, glass(note_freq(nm), 1.4), 0.09, 0.2)
        # it opens: a chord unfolding upward, a sparkle
        o0 = m('crystal', F.OPEN[0])
        for i, nm in enumerate(('A3', 'E4', 'A4', 'C#5', 'E5', 'B5')):
            mix.add(o0 + i * 0.14, pad([note_freq(nm)], m('edge') - o0 - i * 0.14 + 0.4, attack=0.25, release=0.5, cutoff=2600), 0.075, 0.1)
        for i in range(12):
            mix.add(o0 + 0.2 + i * 0.09, celesta(note_freq(('A5', 'C#6', 'E6', 'B6', 'A6', 'E6')[i % 6]) * (2 if i > 7 else 1), 0.9), 0.06, 0.4 - 0.07 * i)
        mix.add(o0 - 0.05, whoosh(1.0), 0.14, 0.2)
        # his face in the light: one high note
        mix.add(m('wonder') + 0.1, celesta(note_freq('E6'), 1.2), 0.07, -0.2)
        # the edge: he hangs from the bumper; a low held note, the metal creaking as he hauls himself up; the bumper bends (a
        # creak, a clunk); a breath of silence; it breaks (a crack), and the air rushing as he falls -- no whistle: he is no clown
        ed = m('edge')
        mix.add(ed, pad([note_freq(x) for x in ('D2', 'A2', 'Eb3')], F.SLIPS[1] + 0.2, attack=0.3, release=0.3, cutoff=700), 0.15, 0.0)
        mix.add(ed + F.PULLS[0], creak(0.5, 1.0, 330), 0.1, 0.0)
        mix.add(ed + F.PULLS[0] + 0.6, creak(0.45, 1.0, 380), 0.1, 0.1)
        mix.add(ed + F.PULLS[0] + 0.3, growl(0.9, 44.0, 1.0, fall=0.1), 0.2, 0.0)     # (his effort: a low growl)
        b1, b2 = F.SLIPS
        mix.add(ed + b1 - 0.04, creak(0.3, 1.0, 700), 0.17, 0.0)
        mix.add(ed + b1 + 0.04, clang(0.6), 0.22, 0.0)
        mix.add(ed + b1 + 0.06, thud(0.6, 80), 0.22, 0.0)
        mix.add(ed + b1 + 0.3, creak(0.5, 1.0, 300), 0.11, 0.1)
        mix.add(ed + b2 - 0.02, tok(), 0.45, 0.0)
        mix.add(ed + b2, clang(0.8), 0.25, 0.0)
        mix.add(ed + b2 + 0.02, whoosh(m('light') - ed - b2 + 0.2, 1.0, up=False), 0.22, 0.0)
        # the light: the chord swells with it, a rush up, and at the full white only a thin high note left
        lt = m('light')
        mix.add(lt, pad([note_freq(x) for x in ('A3', 'E4', 'A4', 'C#5', 'E5', 'A5')], 1.9, attack=1.1, release=0.6, cutoff=3200), 0.2, 0.0)
        mix.add(lt + F.WHITE_T[0] - 0.2, whoosh(1.1), 0.22, 0.0)
        mix.add(lt + F.WHITE_T[1] - 0.25, glass(note_freq('A6'), 1.6), 0.07, 0.0)
        # the bed: a music box, slow; the faintest engine as he steers; her hand on the covers
        bd = m('bed')
        tune = [('A5', 0), ('C#6', 1), ('E6', 2), ('C#6', 3), ('D6', 4), ('B5', 5), ('A5', 6), ('E5', 7), ('A5', 8)]
        for nm, i in tune:
            mix.add(bd + 0.35 + i * 0.3, music_box(note_freq(nm)), 0.09, -0.2 + 0.05 * i)
            if i % 2 == 0:
                mix.add(bd + 0.35 + i * 0.3, music_box(note_freq(('A3', 'E4', 'F#3', 'D4', 'A3')[i // 2])), 0.06, 0.2)
        nb = int((total - bd - 1.0) * RATE)
        tb = np.arange(nb) / RATE
        purr = engine('digger', 0.5 + 0.12 * np.sin(2.6 * tb), nb)
        mix.add(bd + 0.9, lowpass(purr, 700) * np.clip(tb / 0.5, 0, 1) * np.clip((nb / RATE - tb) / 0.5, 0, 1), 0.035, 0.0)
        mix.add(bd + F.ZOE_IN + 0.3, rustle(1.0, 0.3), 0.09, 0.3)
        mix.add(bd + 0.2, pad([note_freq(x) for x in ('A2', 'E3', 'C#4')], total - bd - 0.2, attack=0.8, release=0.6, cutoff=1200), 0.08, 0.0)

    out_n = int(total * RATE)
    st = np.stack([mix.l[:out_n], mix.r[:out_n]], 1)
    fi = int(0.25 * RATE); fo = int(0.5 * RATE)
    st[:fi] *= np.linspace(0, 1, fi)[:, None]; st[-fo:] *= np.linspace(1, 0, fo)[:, None]
    st = np.tanh(st * 1.15) * 0.86                    # (sound2's levels: about -20 LUFS, the peaks under -1 dBFS)
    st *= 0.85 / max(0.85, np.abs(st).max())
    return np.round(st * 32767).astype(np.int16).reshape(-1)


if __name__ == '__main__':
    if sys.argv[1] == 'fetch':
        fetch()
    else:
        pcm = soundtrack(sys.argv[1])
        with wave.open(sys.argv[2], 'wb') as w:
            w.setnchannels(2); w.setsampwidth(2); w.setframerate(RATE)
            w.writeframes(pcm.tobytes())
        print('wrote', sys.argv[2], len(pcm) // 2 / RATE, 's')
