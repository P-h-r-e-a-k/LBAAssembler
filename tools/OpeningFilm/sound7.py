"""The second opening film's sound (film7.py's pictures), on the film's clock, 44.1 kHz stereo:

    python sound7.py <theme.wav> <voices folder> <out folder>

    <out>/intro_music_fx.wav        the music (theme.py's, 5 dB down, lower still under the lines) with the effects in it
    <out>/intro_talk_<Language>.wav the six languages' talk alone (Twinsen and Zoe, a small room round them)
    <out>/intro_mix_<Language>.wav  the two together, to listen to
    <work>/mouth.npy                how far a mouth is open in each frame of each line: the six recordings' loudness, averaged
                                    (film7.talk: the one picture serves every language)

The voices are the first version's fourteen lines (lines.py; <voices>/<Language>/<who>/<n>_<n>.wav), treated as talkmix.py
treats them. The effects are the free recordings fx6.py uses (FX_DIR) and a few made here (a lamp's clank, a door, a thud, a
drop, a swish): none is the game's.
"""
import os
import sys
import wave

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
os.environ.setdefault('OPENINGFILM_FX', 'E:/dump/TEMP/films/intro2/work/fx')
import fx6 as FX           # noqa: E402
from lines import lines, WORDS   # noqa: E402

FPS = 15
FRAMES = 1364
SR = 44100
LANGS = ('English', 'French', 'German', 'Spanish', 'Italian', 'Portuguese')
db = FX.db


def rd(p):
    w = wave.open(p)
    x = np.frombuffer(w.readframes(w.getnframes()), '<i2').reshape(-1, w.getnchannels()) / 32768
    return x, w.getframerate()


def wr(p, x):
    w = wave.open(p, 'wb'); w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR)
    w.writeframes((np.clip(x, -1, 1) * 32767).astype('<i2').tobytes()); w.close()


def voice(path):
    """A line's clip as talkmix.py makes it: trimmed, at 44.1 kHz, no rumble, levelled."""
    x, sr = rd(path); x = x.mean(1)
    a = np.abs(x) > .012; i0, i1 = a.argmax(), len(a) - a[::-1].argmax(); x = x[max(0, i0 - int(.02 * sr)):i1 + int(.12 * sr)]
    n = int(len(x) * SR / sr); y = np.interp(np.arange(n) * sr / SR, np.arange(len(x)), x)
    S = np.fft.rfft(y); f = np.fft.rfftfreq(n, 1 / SR); y = np.fft.irfft(S * (f / np.sqrt(f ** 2 + 90 ** 2)), n)
    loud = np.abs(y) > .25 * np.abs(y).max(); y = y * 10 ** (-17 / 20) / np.sqrt((y[loud] ** 2).mean()); y = np.tanh(y * 1.1) / 1.1
    return y


def talk(lang, voices, N):
    """A language's talk alone, and each line's (start sample, clip)."""
    out = np.zeros((N, 2)); prev = 0; clips = []
    for i, (who, t, words) in enumerate(lines(lang), 1):
        y = voice(os.path.join(voices, lang, who, '%03d_%03d.wav' % (i, i)))
        pan = -.18 if who == 'Twinsen' else .18; g = np.array([np.cos((pan + 1) * np.pi / 4), np.sin((pan + 1) * np.pi / 4)]) * 1.41
        if t < prev + .15:
            t = prev + .25
        p = int(t * SR); y = y[:N - p]
        out[p:p + len(y)] += y[:, None] * g
        clips.append((p, y)); prev = t + len(y) / SR
    rng = np.random.default_rng(3)
    L = int(.5 * SR); s = np.arange(L) / SR; ir = rng.standard_normal((L, 2)) * np.exp(-s * 13)[:, None]; F = 1 << (N + L).bit_length()
    fr = np.fft.rfftfreq(F, 1 / SR)
    rev = np.fft.irfft(np.fft.rfft(out, F, axis=0) * np.fft.rfft(ir, F, axis=0) / (1 + (fr / 3500) ** 2)[:, None], F, axis=0)[:N]
    out += rev * 10 ** ((db(out) - db(rev) - 17) / 20)
    return out, clips


def ping(f, d, decay, n_part=5, seed=0):
    r = np.random.default_rng(seed); t = np.arange(int(d * SR)) / SR; y = np.zeros(len(t))
    for k in range(n_part):
        y += np.sin(2 * np.pi * f * (1 + k * r.uniform(0.9, 1.6)) * t + r.uniform(0, 6)) * np.exp(-t * decay * (1 + k * 0.6)) / (1 + k)
    return y


def noise(d, lo, hi, seed=0):
    r = np.random.default_rng(seed); n = int(d * SR); x = r.standard_normal(n)
    S = np.fft.rfft(x); f = np.fft.rfftfreq(n, 1 / SR); S[(f < lo) | (f > hi)] = 0
    y = np.fft.irfft(S, n); return y / (np.abs(y).max() + 1e-9)


def put(fx, y, at, level_db, pan=0.0):
    y = y / (np.sqrt((y ** 2).mean()) + 1e-9) * 10 ** (level_db / 20)
    g = np.array([np.cos((pan + 1) * np.pi / 4), np.sin((pan + 1) * np.pi / 4)]) * 1.41
    p = int(at * SR); y = y[:max(0, len(fx) - p)]
    fx[p:p + len(y)] += y[:, None] * g


def effects(N):
    fx = np.zeros((N, 2)); V = FX.VOICE_DB
    env = lambda y, a, r: y * np.minimum(1, np.arange(len(y)) / (a * SR)) * np.minimum(1, (len(y) - np.arange(len(y))) / (r * SR))
    # the title: the sea; gulls as the sun comes
    sea = noise(9.6, 80, 900, 1); t = np.arange(len(sea)) / SR
    put(fx, env(sea * (0.6 + 0.4 * np.sin(2 * np.pi * t / 4.1)), 1.5, 1.2), 0.0, V - 18)
    FX.once(fx, SR, 'gull3', 5.3, V - 17, pan=0.5); FX.once(fx, SR, 'gull2', 7.6, V - 20, pan=-0.4)
    # home: the cloth on the bonnet, the pat, the lamp's clank and its roll; her board's wheels out and back
    for k in range(6):
        put(fx, env(noise(0.11, 1500, 5000, 10 + k), 0.03, 0.05), 13.62 + k * 0.105, V - 20, 0.2)
    put(fx, env(noise(0.05, 200, 900, 3), 0.002, 0.04), 14.55, V - 12, 0.2)
    put(fx, ping(1650, 0.5, 9, seed=2), 15.15, V - 7, 0.3)
    put(fx, ping(2100, 0.3, 14, seed=3), 15.42, V - 12, 0.3); put(fx, ping(1900, 0.25, 16, seed=4), 15.6, V - 16, 0.35)
    for a, d in ((16.27, 0.8), (20.55, 1.0)):
        r = noise(d, 300, 1800, 7); tt = np.arange(len(r)) / SR
        put(fx, env(r * (0.6 + 0.4 * np.sin(2 * np.pi * 23 * tt)), 0.08, 0.2), a, V - 15, 0.0)
    # the town: the cart's rumble and creak, the door, the car behind it, the door's fall; Raph round and round
    r = noise(5.8, 30, 160, 5); tt = np.arange(len(r)) / SR
    put(fx, env(r * (0.7 + 0.3 * np.sin(2 * np.pi * 2.6 * tt)), 0.4, 0.8), 21.6, V - 11, -0.4)
    for k, a in enumerate((22.3, 23.9, 25.2, 26.4)):
        c = np.sin(2 * np.pi * (420 + 60 * k) * np.arange(int(0.35 * SR)) / SR + 6 * np.sin(2 * np.pi * 7 * np.arange(int(0.35 * SR)) / SR))
        put(fx, env(c, 0.05, 0.2), a, V - 24, -0.5)
    tim = 410 / FPS
    c = np.sin(2 * np.pi * np.cumsum(520 + 240 * np.linspace(0, 1, int(0.6 * SR)) ** 2) / SR)
    put(fx, env(c, 0.05, 0.15), tim + 0.2, V - 20, 0.0)
    put(fx, env(noise(0.09, 150, 1200, 8), 0.002, 0.07), tim + 2.55, V - 9, 0.0)                    # it shuts
    FX.car_pass(fx, SR, tim + 4.25, V - 4)
    put(fx, env(noise(0.5, 30, 220, 9), 0.004, 0.45), tim + 5.2, V - 3, 0.0)                       # ... and falls
    for tp in (34.3, 35.7, 36.9, 37.95):
        FX.car_pass(fx, SR, tp, V - 4)
    # the harbour: gulls; a swish as she catches him; the first drops
    FX.once(fx, SR, 'gull3', 39.0, V - 16, pan=-0.5); FX.once(fx, SR, 'gull2', 44.0, V - 18, pan=0.5)
    FX.once(fx, SR, 'gull1', 48.4, V - 20, pan=-0.2, cut=(0.0, 1.6))
    put(fx, env(noise(0.22, 600, 4000, 11), 0.1, 0.1), 50.25, V - 12, -0.2)
    for a, f in ((55.05, 1500), (56.25, 1250), (56.6, 1700), (56.85, 1400)):
        put(fx, ping(f, 0.12, 40, 2, seed=int(f)), a, V - 12, 0.2)
    FX.bed(fx, SR, 'rain', 56.2, 57.6, V - 9, fade_in=1.2, fade_out=0.25)
    FX.once(fx, SR, 'thunder', 57.38 + 2.75, V - 10, cut=FX.THUNDER[0], fade=0.15)
    FX.once(fx, SR, 'thunder', 57.38 + 4.05, V - 9, cut=(FX.THUNDER[1][0], FX.THUNDER[1][0] + 3.3), fade=0.15, ratio=0.84)
    # days of rain: outside, at the pane, outside by night, in the bedroom; the lamp's click; the engine
    FX.bed(fx, SR, 'rain', 73.98, 77.6, V - 6, fade_in=0.5, fade_out=0.3, start=20.0)
    FX.bed(fx, SR, 'gutter', 73.98, 77.6, V - 12, fade_in=0.5, fade_out=0.3, start=5.0)
    FX.bed(fx, SR, 'window', 77.45, 82.0, V - 7, fade_in=0.2, fade_out=0.3)
    FX.bed(fx, SR, 'rain', 81.8, 85.2, V - 6, fade_in=0.3, fade_out=0.5, start=31.0)
    put(fx, env(noise(0.03, 800, 5000, 12), 0.001, 0.02), 84.0, V - 12, -0.2)
    FX.bed(fx, SR, 'window', 85.0 - 0.3, N / SR, V - 10, fade_in=0.5, fade_out=0.05)
    FX.once(fx, SR, 'start', 90.42 - 0.12, V - 9, fade=0.02)
    return fx


def mouth(all_clips):
    """Each line's mouth: the languages' loudness (a syllable's worth of smoothing), averaged, per frame, 0..1."""
    out = np.zeros((14, FRAMES + 2))
    for clips in all_clips:
        for k, (p, y) in enumerate(clips):
            e = np.sqrt(FX.box(y ** 2, int(0.045 * SR)))
            e = np.clip(e / (np.percentile(e, 90) + 1e-9), 0, 1.2) / 1.2
            for f in range(FRAMES + 2):
                j = int(f / FPS * SR) - p
                if 0 <= j < len(e):
                    out[k, f] += e[j] / len(all_clips)
    return np.clip(out * 1.5, 0, 1)


def main(argv):
    theme, voices, outd = argv[0], argv[1], argv[2]
    os.makedirs(outd, exist_ok=True)
    mus, sr = rd(theme); assert sr == SR
    N = len(mus)
    talks = {}; clips = {}
    for lang in LANGS:
        talks[lang], clips[lang] = talk(lang, voices, N)
    # the music: 5 dB down, 11 more wherever any language speaks (talkmix.py's, over the six)
    busy = np.zeros(N)
    for lang in LANGS:
        for p, y in clips[lang]:
            busy[p:p + len(y)] = 1
    c = np.cumsum(np.r_[0, busy]); W1, W2 = int(.35 * SR), int(1.0 * SR); ix = np.arange(N)
    ease = np.clip((c[np.minimum(ix + W1, N)] - c[np.maximum(ix - W2, 0)]) / (.30 * SR), 0, 1); k = int(.25 * SR)
    q = np.cumsum(np.r_[np.zeros(1), np.pad(ease, (k // 2, k - k // 2), 'edge')]); ease = (q[k:k + N] - q[:N]) / k
    m = mus * (10 ** ((-5 - 11 * ease) / 20))[:, None]
    FX.THUNDER = FX.find_thunder()
    if len(argv) > 3 and argv[3] == 'plain':          # the film's own sound, for a player with no voices: nobody speaks, so nothing dips
        bed = mus * 10 ** (-5 / 20) + effects(N)
        wr(os.path.join(outd, 'intro_music_fx_plain.wav'), bed * min(1.0, 0.9 / np.abs(bed).max()))
        return
    fx = effects(N) * (10 ** (-6 * ease / 20))[:, None]
    bed = m + fx
    pk = np.abs(bed).max()
    if pk > 0.9:
        bed *= 0.9 / pk
    wr(os.path.join(outd, 'intro_music_fx.wav'), bed)
    for lang in LANGS:
        wr(os.path.join(outd, 'intro_talk_%s.wav' % lang), talks[lang])
        mix = bed + talks[lang]; pk = np.abs(mix).max()
        wr(os.path.join(outd, 'intro_mix_%s.wav' % lang), mix * min(1.0, 0.97 / pk))
        print('%-10s peak %.2f   lines end %s' % (lang, pk, ' '.join('%.1f' % ((p + len(y)) / SR) for p, y in clips[lang])))
    work = os.environ.get('OPENINGFILM_WORK', 'E:/dump/TEMP/films/intro2/work')
    np.save(os.path.join(work, 'mouth.npy'), mouth([clips[l] for l in LANGS]))
    print('length %.2f s; effects %.1f dB, music %.1f dB' % (N / SR, db(fx), db(m)))


if __name__ == '__main__':
    main(sys.argv[1:])
