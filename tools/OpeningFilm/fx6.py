"""The opening film's sound effects, under the music and the talk: python fx6.py <mix.wav> <out.wav> [--fx-only fx.wav]

The mix (talkmix.py's) has the music and the voices and stays as it is; this lays recorded sounds low under it, on the
pictures' own times (film6.py): the gulls over the harbour wall, Raph's car past the doorstep, the rain from the first drop,
thunder under the ship, the gutter over the buckets, rain on the bedroom window, an engine as the dream begins. They are
well below the voices: each is set by its own loudness against the talk's (-17 dB), and ducked further under a line.

The sounds are free ones (CC0, E:/dump/TEMP/films/sounds/SOURCES.txt), read as 44.1 kHz stereo wav files from FX_DIR
(OPENINGFILM_FX, by default <work>/fx): rain, gutter, thunder, window, start, race, gull1..3. None is the game's.
"""
import os
import sys
import wave

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import lines as LINES      # noqa: E402

FX_DIR = os.environ.get('OPENINGFILM_FX', 'E:/dump/TEMP/films/openingfilm/work/fx')
FPS = 15
VOICE_DB = -17.0           # the talk's loudness in the mix (talkmix.py)


def rd(p):
    w = wave.open(p)
    x = np.frombuffer(w.readframes(w.getnframes()), '<i2').reshape(-1, w.getnchannels()) / 32768.0
    if x.shape[1] == 1:
        x = np.repeat(x, 2, axis=1)
    return x, w.getframerate()


def db(x):
    return 20 * np.log10(np.sqrt((x ** 2).mean()) + 1e-9)


def level(x, target_db):
    """x at target_db (the loudness of its louder half)."""
    e = np.abs(x).max(axis=1)
    loud = e > 0.25 * e.max()
    return x * 10 ** ((target_db - db(x[loud])) / 20)


def env(n, sr, pts):
    """A gain curve through [(seconds, gain)] over n samples."""
    t = np.arange(n) / sr
    return np.interp(t, [p[0] for p in pts], [p[1] for p in pts])[:, None]


def resample(x, ratio):
    n = int(len(x) / ratio)
    ix = np.arange(n) * ratio
    return np.stack([np.interp(ix, np.arange(len(x)), x[:, c]) for c in range(x.shape[1])], axis=1)


def box(x, w):
    """x averaged over w samples about each."""
    c = np.cumsum(np.r_[0.0, np.pad(x, (w // 2, w - w // 2), 'edge')])
    return np.maximum(0.0, (c[w:w + len(x)] - c[:len(x)]) / w)


def bed(out, sr, name, a, b, target_db, fade_in=0.6, fade_out=0.8, start=0.0):
    """A looping sound from a to b seconds."""
    x, s = rd(os.path.join(FX_DIR, name + '.wav'))
    assert s == sr
    n = int((b - a) * sr)
    x = level(x, target_db)
    i0 = int(start * sr) % len(x)
    y = np.take(x, (np.arange(n) + i0) % len(x), axis=0)
    y = y * env(n, sr, [(0, 0), (fade_in, 1), (b - a - fade_out, 1), (b - a, 0)])
    p = int(a * sr)
    y = y[:len(out) - p]
    out[p:p + len(y)] += y


def once(out, sr, name, at, target_db, pan=0.0, ratio=1.0, fade=0.05, cut=None):
    x, s = rd(os.path.join(FX_DIR, name + '.wav'))
    assert s == sr
    if cut:
        x = x[int(cut[0] * sr):int(cut[1] * sr)]
    if ratio != 1.0:
        x = resample(x, ratio)
    x = level(x, target_db)
    n = len(x); d = n / sr
    x = x * env(n, sr, [(0, 0), (fade, 1), (max(fade, d - 0.25), 1), (d, 0)])
    x = x * np.array([np.cos((pan + 1) * np.pi / 4), np.sin((pan + 1) * np.pi / 4)]) * 1.41
    p = int(at * sr)
    x = x[:max(0, len(out) - p)]
    out[p:p + len(x)] += x


def car_pass(out, sr, at, target_db):
    """A racing engine by: its loop rising as it comes, at its loudest abreast, its pitch falling as it goes."""
    x, s = rd(os.path.join(FX_DIR, 'race.wav'))
    assert s == sr
    d = 2.6; n = int(d * sr)
    t = np.arange(n) / sr - 1.1                          # seconds from abreast
    pitch = 1.22 - 0.34 / (1 + np.exp(-t * 9.0))         # the Doppler's fall
    ph = np.cumsum(pitch) % len(x)
    y = np.stack([np.interp(ph, np.arange(len(x)), x[:, c], period=len(x)) for c in range(2)], axis=1)
    y = level(y, target_db) * np.exp(-(t / 0.42) ** 2)[:, None] ** 0.8
    pan = np.clip(-t * 1.6, -0.8, 0.8)                   # (it comes from the right in the picture and goes off left... or the other way: mild)
    y = y * np.stack([np.cos((pan + 1) * np.pi / 4), np.sin((pan + 1) * np.pi / 4)], axis=1) * 1.41
    p = int((at - 1.1) * sr)
    y = y[:len(out) - p]
    out[p:p + len(y)] += y


def effects(n, sr):
    fx = np.zeros((n, 2))
    town = 495 / FPS                                      # Raph's shot (film6.SHOTS, RAPH_PASSES)
    for tp in (1.25, 4.15):
        car_pass(fx, sr, town + tp, VOICE_DB - 3)
    # the harbour: gulls between the lines
    once(fx, sr, 'gull3', 39.2, VOICE_DB - 16, pan=-0.5)
    once(fx, sr, 'gull2', 43.7, VOICE_DB - 18, pan=0.5)
    once(fx, sr, 'gull1', 48.2, VOICE_DB - 19, pan=-0.2, cut=(0.0, 2.2))
    # the rain: from the first drop to the cut above the clouds; thunder under the ship; then the days of rain to the end
    bed(fx, sr, 'rain', 55.3, 57.6, VOICE_DB - 8, fade_in=1.6, fade_out=0.25)
    once(fx, sr, 'thunder', 57.38 + 2.75, VOICE_DB - 10, cut=THUNDER[0], fade=0.15)
    once(fx, sr, 'thunder', 57.38 + 4.05, VOICE_DB - 9, cut=(THUNDER[1][0], THUNDER[1][0] + 3.3), fade=0.15, ratio=0.84)
    bed(fx, sr, 'rain', 73.98, 85.2, VOICE_DB - 6, fade_in=0.5, fade_out=0.6, start=20.0)
    bed(fx, sr, 'gutter', 1163 / FPS - 0.2, 1228 / FPS + 0.3, VOICE_DB - 8, fade_in=0.4, fade_out=0.5, start=5.0)
    bed(fx, sr, 'window', 1275 / FPS - 0.3, n / sr, VOICE_DB - 10, fade_in=0.5, fade_out=0.05)
    once(fx, sr, 'start', 90.42 - 0.12, VOICE_DB - 9, fade=0.02)
    return fx


THUNDER = ((0.0, 4.5), (0.0, 4.5))        # the thunder file's claps (seconds), found by ear's stand-in: find_thunder()


def find_thunder(sr=44100):
    """The two loudest stretches of the rain-with-thunder recording, below 200 Hz (where the thunder is and the rain is not)."""
    x, s = rd(os.path.join(FX_DIR, 'thunder.wav'))
    m = x.mean(1)
    S = np.fft.rfft(m); f = np.fft.rfftfreq(len(m), 1 / s); S[f > 200] = 0
    low = np.fft.irfft(S, len(m))
    e = np.sqrt(box(low ** 2, int(0.5 * s)))
    out = []
    e2 = e.copy()
    for _ in range(2):
        k = int(e2.argmax()); a = max(0.0, k / s - 1.0); b = min(len(m) / s, a + 4.5)
        out.append((a, b)); e2[int(max(0, a - 2) * s):int((b + 2) * s)] = 0
    return tuple(out)


def duck(n, sr, lang='English', depth_db=-8.0):
    """The effects' gain under the talk: down by depth_db while a line is spoken (the lines' times; each taken as 4 s at most)."""
    busy = np.zeros(n)
    L = LINES.lines(lang)
    for k, (who, t, words) in enumerate(L):
        d = min(4.0, 0.35 + 0.075 * len(words))
        busy[int(t * sr):int((t + d) * sr)] = 1
    c = box(busy, int(0.4 * sr))
    return (10 ** (depth_db * c / 20))[:, None]


def main(argv):
    global THUNDER
    mix, sr = rd(argv[0])
    n = len(mix)
    THUNDER = find_thunder()
    fx = effects(n, sr) * duck(n, sr)
    print('thunder claps at', THUNDER)
    for a, b, what in ((33.0, 38.6, 'town'), (38.6, 54.7, 'harbour'), (54.7, 57.4, 'first rain'), (57.4, 65.6, 'clouds'), (65.6, 74.0, 'workshop'), (74.0, 85.0, 'rain'),
                       (85.0, 90.9, 'bed')):
        j = slice(int(a * sr), int(b * sr))
        print('%-10s effects %6.1f dB   mix %6.1f dB   peak of effects %.3f' % (what, db(fx[j]), db(mix[j]), np.abs(fx[j]).max()))
    out = mix + fx
    pk = np.abs(out).max()
    if pk > 0.97:
        out *= 0.97 / pk
    for path, x in ((argv[1], out),) + (((argv[argv.index('--fx-only') + 1], fx),) if '--fx-only' in argv else ()):
        w = wave.open(path, 'wb'); w.setnchannels(2); w.setsampwidth(2); w.setframerate(sr); w.writeframes((np.clip(x, -1, 1) * 32767).astype('<i2').tobytes()); w.close()
    print('peak %.2f' % pk)


if __name__ == '__main__':
    main(sys.argv[1:])
