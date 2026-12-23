"""Ferry film 2's sound ("The Sandwich", film4.py): the sea and the ferry's engine as film 1 has them, its jig for the
crossing (it stops as the gull lands); the gulls are recordings (CC0: E:/dump/TEMP/films/sounds/solo-seagull-sound-effects,
see SOURCES.txt there; FERRYFILM_SOUNDS names the folder; without it they are film 1's synthesized cries), everything else
arithmetic: wings, feet on the rail, his teeth meeting on nothing, a slide whistle for his wobble on the edge, plucked
strings for the sidling, a bell for the idea, a pop for the pluck, the crunch of the bite, and the thumps of the flock.

    soundtrack() -> int16 stereo samples (interleaved) at 22,050 Hz for the whole film
    sound4.py <out.wav>     writes it as a .wav to listen to

No words. Timed against film4's marks. (sound5.py, film 3's, takes its sea, engine, samples and small noises from here.)
"""
import math
import os
import subprocess
import sys
import wave
import numpy as np
import film4 as F
from sound1 import RATE, secs, shaped_noise, lowpass, env, saw, note_freq, Mix, squeak, squeezebox, whistle, bass, cello, jig, EIGHTH
from sound1 import gull as synth_gull
from sound2 import pizz, celesta, pop, bassoon, bandpass, tok

rng = np.random.default_rng(1723)
SOUNDS = os.environ.get('FERRYFILM_SOUNDS', 'E:/dump/TEMP/films/sounds')
_CACHE = {}


def sample(name, folder='solo-seagull-sound-effects'):
    """A recording as mono floats at RATE (None if it is not there): converted once with ffmpeg into the work folder."""
    if name in _CACHE:
        return _CACHE[name]
    src = os.path.join(SOUNDS, folder, name + '.wav')
    y = None
    if os.path.exists(src):
        cache = os.path.join(F.WORK, 'snd_cache')
        os.makedirs(cache, exist_ok=True)
        dst = os.path.join(cache, name + '_22050.wav')
        if not os.path.exists(dst):
            ffmpeg = os.environ.get('FFMPEG')
            if not ffmpeg:
                import imageio_ffmpeg
                ffmpeg = imageio_ffmpeg.get_ffmpeg_exe()
            subprocess.run([ffmpeg, '-y', '-loglevel', 'error', '-i', src, '-ac', '1', '-ar', str(RATE), '-c:a', 'pcm_s16le', dst], check=True)
        with wave.open(dst, 'rb') as w:
            y = np.frombuffer(w.readframes(w.getnframes()), np.int16).astype(float) / 32768.0
        y = y / (np.abs(y).max() + 1e-9)
    _CACHE[name] = y
    return y


def gull_cry(name, speed=1.0):
    """A gull's cry: the recording `name` (played faster or slower), or film 1's synthesized one."""
    y = sample(name)
    if y is None:
        return synth_gull()
    if speed != 1.0:
        n = int(len(y) / speed)
        y = np.interp(np.arange(n) * speed, np.arange(len(y)), y)
    k = int(0.01 * RATE)
    y = y.copy(); y[:k] *= np.linspace(0, 1, k); y[-k:] *= np.linspace(1, 0, k)
    return y


def ambience(mix, n, far=None, sea=0.16, engine=0.20):
    """Film 1's sea (a wash that swells and falls, different in each ear) and the ferry's engine (a slow two-stroke thump;
    far: its level over the film, 1 aboard)."""
    t = np.arange(n) / RATE
    for pan, ph in ((-0.7, 0.0), (0.7, 1.9)):
        wash = shaped_noise(n, 180, 2600, -0.35) * (0.55 + 0.45 * np.sin(2 * np.pi * 0.23 * t + ph) * np.sin(2 * np.pi * 0.071 * t + ph * 2))
        mix.add(0, wash, sea, pan)
    beat = 6.5
    ph = (t * beat) % 1.0
    thump = np.sin(2 * np.pi * 62 * t) * np.exp(-ph * 9) + 0.5 * np.sin(2 * np.pi * 124 * t + 1) * np.exp(-ph * 14)
    putt = shaped_noise(n, 300, 1400) * np.exp(-ph * 22)
    mix.add(0, (thump * 0.8 + putt * 0.35) * (1.0 if far is None else far), engine, 0.1)


def flap(vol=1.0, dur=0.11):
    """One beat of a wing: a soft whuff."""
    t = secs(dur)
    return shaped_noise(len(t), 250, 2200, -0.4) * np.sin(np.pi * t / dur) ** 2 * vol


def flaps(mix, at, count, gap=0.14, vol=0.2, pan=0.0):
    for i in range(count):
        mix.add(at + i * gap, flap(1.0 - 0.4 * i / max(1, count)), vol, pan)


def thump(vol=1.0, f=150.0):
    """Something landing: a dull knock."""
    t = secs(0.2)
    return (np.sin(2 * np.pi * f * np.exp(-t * 9) * t) * np.exp(-t * 26) + 0.5 * shaped_noise(len(t), 300, 1800) * np.exp(-t * 60)) * vol


def ting(f=1250.0, vol=1.0, dur=0.5):
    """A rail's post struck: a small bright ring."""
    t = secs(dur)
    y = np.sin(2 * np.pi * f * t) + 0.5 * np.sin(2 * np.pi * f * 2.76 * t) * np.exp(-t * 8) + 0.3 * np.sin(2 * np.pi * f * 5.4 * t) * np.exp(-t * 16)
    return y * np.exp(-t * 9) * vol


def clack(vol=1.0, f=1900.0):
    """Teeth, or a beak: a dry wooden click."""
    t = secs(0.07)
    return (np.sin(2 * np.pi * f * t) * np.exp(-t * 90) + 0.6 * shaped_noise(len(t), 1500, 7000) * np.exp(-t * 160)) * vol


def swish(dur=0.22, vol=1.0, up=True):
    """Something quick through the air."""
    n = int(dur * RATE)
    t = np.arange(n) / RATE
    x = shaped_noise(n, 500, 6000)
    c = 700 + 3800 * ((t / dur) if up else (1 - t / dur))
    y = np.zeros(n); step = 256
    for a in range(0, n, step):
        seg = x[max(0, a - step):a + 2 * step]
        fl = lowpass(seg, c[a])
        o = a - max(0, a - step)
        y[a:a + step] = fl[o:o + min(step, n - a)]
    return y * np.sin(np.pi * t / dur) ** 1.5 * vol


def slide(f0, f1, dur, vol=1.0, wobble=0.0):
    """A slide whistle from f0 to f1 (wobble: how much it wavers, of its pitch)."""
    t = secs(dur)
    f = f0 * (f1 / f0) ** (t / dur) * (1 + wobble * np.sin(2 * np.pi * 7.5 * t))
    ph = 2 * np.pi * np.cumsum(f) / RATE
    y = np.sin(ph) + 0.2 * np.sin(2 * ph) + 0.05 * shaped_noise(len(t), 1500, 6000)
    return y * env(len(t), 0.03, 0.05, 0.85, 0.08) * vol


def crunch(vol=1.0, dur=0.16):
    """A bite of bread and lettuce."""
    n = int(dur * RATE)
    t = np.arange(n) / RATE
    grains = np.zeros(n)
    for _ in range(14):
        a = rng.integers(0, max(1, n - 300))
        k = rng.integers(60, 280)
        grains[a:a + k] += rng.uniform(-1, 1, k)[:len(grains[a:a + k])] * rng.uniform(0.4, 1.0)
    return (bandpass(grains, 700, 5500) * np.exp(-t * 9) + 0.3 * shaped_noise(n, 200, 900) * np.exp(-t * 30)) * vol


def bump(vol=1.0):
    """A seat on the deck: a soft double thud."""
    return np.concatenate([thump(vol, 110.0), thump(vol * 0.5, 95.0)])


def master(mix, total, fade_in=0.3, fade_out=0.0):
    """The mix as the film's samples: in from silence, about as loud as the game's own films, its peaks under -1 dBFS."""
    out_n = int(total * RATE)
    st = np.stack([mix.l[:out_n], mix.r[:out_n]], 1)
    fi = int(fade_in * RATE)
    st[:fi] *= np.linspace(0, 1, fi)[:, None]
    if fade_out > 0:
        fo = int(fade_out * RATE)
        st[-fo:] *= np.linspace(1, 0, fo)[:, None]
    st = np.tanh(st * 1.15) * 0.86
    st *= 0.85 / max(0.85, np.abs(st).max())
    return np.round(st * 32767).astype(np.int16).reshape(-1)


def soundtrack():
    total = F.TOTAL / F.FPS
    mix = Mix(total)
    n = len(mix.l)
    t = np.arange(n) / RATE
    m = F.mark

    far = np.ones(n)
    a = int(m('away') * RATE)
    far[a:] = np.clip(1.0 - (np.arange(n - a) / RATE) * 0.25, 0.3, 1)
    ambience(mix, n, lowpass(far, 2.0))

    # the jig of the crossing, until the gull lands: it stops short
    jm = Mix(total)
    jig(jm, 0.2, int(F.LAND / (6 * EIGHTH)) + 1, 0.8)
    cut = int((F.LAND - 0.02) * RATE); fade = int(0.08 * RATE)
    gate = np.ones(n); gate[cut:] = 0; gate[cut - fade:cut] = np.linspace(1, 0, fade)
    mix.l += jm.l * gate; mix.r += jm.r * gate

    # the gull: far off, coming; its wings as it brakes; its feet on the rail
    mix.add(0.5, gull_cry('Seagull_Ambient_3'), 0.10, -0.6)
    mix.add(1.7, gull_cry('Seagull_Ambient_6'), 0.13, -0.3)
    flaps(mix, F.LAND - 0.5, 5, 0.1, 0.22, 0.3)
    mix.add(F.LAND, thump(1.0, 240.0), 0.3, 0.3)
    mix.add(F.LAND + 0.01, ting(1500, 1.0, 0.4), 0.10, 0.3)
    mix.add(F.LAND + 0.2, flap(), 0.12, 0.3)
    # the looks: a plucked note for each
    mix.add(F.EYE, pizz(note_freq('E4')), 0.3, -0.1)
    mix.add(F.GLOOK, pizz(note_freq('B4')), 0.25, 0.3)
    mix.add(F.GUARD + 0.1, bassoon(note_freq('D3'), 0.3), 0.2, -0.2)
    mix.add(F.GAWAY, pizz(note_freq('G4')), 0.22, 0.3)
    mix.add(F.GAWAY + 0.15, gull_cry('Seagull_Ambient_7', 1.1), 0.12, 0.35)
    for i in range(3):
        mix.add(F.GSTEP[0] + 0.05 + i * 0.13, clack(0.6, 2600), 0.10, 0.3)

    # the bite that isn't: a rising held note as he opens wide, the snatch, his teeth, two chews of nothing
    d = F.SNAP - F.ANT2[0]
    mix.add(F.ANT2[0], slide(330, 520, d, 1.0), 0.07, -0.2)
    mix.add(F.SNAP - 0.12, swish(0.16), 0.3, 0.2)
    mix.add(F.SNAP - 0.02, gull_cry('Seagull_Hit_3'), 0.22, 0.3)
    mix.add(F.CLACK, clack(), 0.4, -0.15)
    mix.add(F.CLACK + 0.2, clack(0.5, 1500), 0.25, -0.15)
    mix.add(F.CLACK + 0.42, clack(0.4, 1400), 0.2, -0.15)
    mix.add(F.EYES + 0.1, bassoon(note_freq('F3'), 0.25), 0.2, -0.2)
    mix.add(F.LOOKG + 0.08, pizz(note_freq('C5')), 0.3, 0.0)
    mix.add(F.LOOKG + 0.15, slide(700, 300, 0.4), 0.10, -0.1)
    mix.add(F.LOOKG + 0.55, gull_cry('Seagull_Ambient_4', 1.05), 0.12, 0.4)

    # the grab: a wind-up, the lunge, his hands on nothing, the gull's hop, the wobble on the edge
    mix.add(F.WIND[0], slide(260, 420, F.LUNGE - F.WIND[0], 1.0), 0.07, -0.3)
    mix.add(F.LUNGE - 0.03, swish(0.2), 0.35, 0.0)
    mix.add(F.CLAP, clack(1.0, 900), 0.4, 0.2)
    flaps(mix, F.LUNGE, 4, 0.09, 0.24, 0.4)
    mix.add(F.LUNGE + 0.05, gull_cry('Seagull_Hit_2'), 0.2, 0.4)
    mix.add(F.CLAP + 0.1, slide(520, 760, F.RECOVER[0] - F.CLAP - 0.1, 1.0, wobble=0.06), 0.11, -0.2)
    mix.add(F.LUNGE + 0.43, thump(0.8, 240.0), 0.22, 0.5)
    mix.add(F.RECOVER[0] + 0.25, bump(), 0.3, -0.2)
    mix.add(F.RECOVER[1] + 0.1, clack(0.6, 2400), 0.14, 0.5)
    mix.add(F.RECOVER[1] + 0.26, clack(0.6, 2400), 0.14, 0.5)

    # the sidling: a tiptoe on plucked strings; his seat's bumps, the gull's quick feet
    walk = ['D3', 'F3', 'A3', 'F3', 'D3', 'E3', 'F3', 'G#3', 'A3']
    for k, nm in enumerate(walk):
        at = F.INNOCENT + 0.1 + k * 0.27
        if at < F.BONK - 0.1:
            mix.add(at, pizz(note_freq(nm)), 0.36, -0.2)
    for sc in F.SCOOT:
        mix.add(sc + 0.2, bump(), 0.3, -0.2)
        mix.add(sc + 0.02, squeak(up=True), 0.05, -0.2)
    for g0, steps in ((F.GSID[0], 3), (F.GSID[1], 4)):
        for i in range(steps):
            mix.add(g0 + 0.03 + i * 0.36 / steps, clack(0.6, 2700), 0.11, 0.5)
    mix.add(F.BONK, ting(820, 1.0, 0.7), 0.3, 0.1)
    mix.add(F.BONK, thump(1.0, 180.0), 0.3, 0.1)
    mix.add(F.BONK + 0.3, gull_cry('Seagull_Ambient_2', 1.1), 0.13, 0.5)

    # the trick: he thinks (a bassoon mutters), the idea (a bell), the gasp, the gull's "?", the pluck (pop), its beak on nothing
    for i, nm in enumerate(['D3', 'E3', 'F3']):
        mix.add(F.THINK[0] + 0.15 + i * 0.18, bassoon(note_freq(nm), 0.15), 0.18, -0.2)
    mix.add(F.IDEA, celesta(note_freq('A6'), 1.0), 0.16, 0.0)
    mix.add(F.IDEA + 0.07, celesta(note_freq('E7'), 1.0), 0.12, 0.1)
    mix.add(F.GASP, slide(500, 1300, 0.22), 0.14, -0.2)
    mix.add(F.GASP + 0.05, swish(0.2), 0.2, -0.4)
    mix.add(F.GLOOKS, pizz(note_freq('E5')), 0.25, 0.4)
    mix.add(F.GLOOKS + 0.08, gull_cry('Seagull_Ambient_7', 1.25), 0.11, 0.4)
    d = F.PLUCK - F.CRANE
    mix.add(F.CRANE, slide(400, 620, d, 1.0), 0.06, 0.3)
    mix.add(F.PLUCK - 0.02, pop(), 0.32, 0.1)
    for i, nm in enumerate(['G4', 'B4', 'D5', 'G5']):
        mix.add(F.SMUG + i * 0.09, squeezebox(note_freq(nm), 0.12 if i < 3 else 0.4), 0.16, -0.1)
    mix.add(F.GBEAK + 0.16, clack(0.8, 2300), 0.2, 0.5)
    mix.add(F.GBEAK + 0.32, clack(0.8, 2300), 0.2, 0.5)
    mix.add(F.GBEAK + 0.5, gull_cry('Seaguall_Hit_1'), 0.2, 0.5)

    # the proud bite: a fanfare on the squeezebox, the crunch, the chewing -- and the flock: wings and thumps, more and more
    for i, nm in enumerate(['G4', 'G4', 'B4', 'D5']):
        mix.add(F.TROPHY[0] + 0.02 + i * 0.14, squeezebox(note_freq(nm), 0.12 if i < 3 else 0.3), 0.2, -0.1)
        mix.add(F.TROPHY[0] + 0.02 + i * 0.14, bass(note_freq('G2'), 0.2), 0.3)
    mix.add(F.BITE - 0.04, crunch(1.0, 0.2), 0.5, -0.1)
    k = 1
    while F.BITE + k / 2.2 * 0.5 < F.FROZEN:
        mix.add(F.BITE + k / 2.2 * 0.5 + 0.1, crunch(0.5, 0.1), 0.2 * max(0.3, 1 - k * 0.07), -0.1)
        k += 1
    for j, q in enumerate(F.PERCHES):
        pan = max(-0.8, min(0.8, -q['pos'][0] / 1.5))
        near = 0.6 if q['far'] else 1.0
        flaps(mix, q['land'] - 0.35, 3, 0.1, 0.13 * near, pan)
        mix.add(q['land'], thump(1.0, 170.0 + 25 * (j % 5)), 0.2 * near, pan)
        if j % 3 == 0:
            mix.add(q['land'] + 0.1, gull_cry(['Seagull_Ambient_4', 'Seagull_Ambient_7', 'Seagull_Hit_4', 'Seagull_Ambient_3'][(j // 3) % 4], 0.9 + 0.05 * (j % 5)),
                    0.10 * near, pan)
    # all of them, looking: the music holds its breath (a low string), a gulp, a creak as they lean in
    mix.add(F.FROZEN + 0.2, cello(note_freq('D2'), F.NOSE - F.FROZEN), 0.2, 0.0)
    mix.add(F.FROZEN + 0.2, cello(note_freq('Ab2'), F.NOSE - F.FROZEN), 0.12, 0.0)
    g = secs(0.22)
    mix.add(F.GULP + 0.12, np.sin(2 * np.pi * (240 - 500 * g + 2400 * g * g) * g) * np.sin(np.pi * g / 0.22) ** 2, 0.3, -0.1)
    for i in range(4):
        mix.add(F.LEAN_IN + i * 0.06, squeak(up=i % 2 == 0), 0.07, 0.2 - 0.15 * i)
    mix.add(F.NOSE + 0.15, gull_cry('Seagull_Ambient_5', 0.85), 0.22, 0.2)
    # the ferry sails on under its cloud of gulls: the jig again, and all of them at once
    jm2 = Mix(total)
    jig(jm2, m('away') + 0.1, 3, 0.9, first_bar=5)
    mix.l += jm2.l; mix.r += jm2.r
    names = ['Seagull_Big_Ambient_2', 'Seagull_Ambient_1', 'Seagull_Big_Hit_2', 'Seagull_Ambient_2', 'Seagull_Ambient_5', 'Seagull_Hit_5', 'Seagull_Ambient_6']
    for i, nm in enumerate(names):
        mix.add(m('away') - 0.15 + i * 0.27, gull_cry(nm, 0.9 + 0.06 * (i % 4)), 0.13, -0.7 + 0.23 * i)
    return master(mix, total)


if __name__ == '__main__':
    pcm = soundtrack()
    with wave.open(sys.argv[1], 'wb') as w:
        w.setnchannels(2); w.setsampwidth(2); w.setframerate(RATE)
        w.writeframes(pcm.tobytes())
    print('wrote', sys.argv[1], len(pcm) // 2 / RATE, 's')
