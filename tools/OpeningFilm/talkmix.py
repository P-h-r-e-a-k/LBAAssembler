"""The theme low under Twinsen and Zoe: python talkmix.py <Language> <theme.wav> <out.wav>, the clips in talk/<Language>/"""
import sys, wave, numpy as np
from lines import lines
LANG = sys.argv[1]; LINES = lines(LANG)
def rd(p):
    w = wave.open(p); x = np.frombuffer(w.readframes(w.getnframes()), '<i2').reshape(-1, w.getnchannels()) / 32768; return x, w.getframerate()
mus, SR = rd(sys.argv[2]); N = len(mus); db = lambda x: 20 * np.log10(np.sqrt((x ** 2).mean()) + 1e-9)
talk = np.zeros((N, 2)); busy = np.zeros(N); rng = np.random.default_rng(3); prev = 0; spans = []; clips = []
for i, (who, t, words) in enumerate(LINES, 1):
    x, sr = rd(f'talk/{LANG}/{who}/{i:03d}_{i:03d}.wav'); x = x.mean(1)
    a = np.abs(x) > .012; i0, i1 = a.argmax(), len(a) - a[::-1].argmax(); x = x[max(0, i0 - int(.02 * sr)):i1 + int(.12 * sr)]
    n = int(len(x) * SR / sr); y = np.interp(np.arange(n) * sr / SR, np.arange(len(x)), x)
    S = np.fft.rfft(y); f = np.fft.rfftfreq(n, 1 / SR); y = np.fft.irfft(S * (f / np.sqrt(f ** 2 + 90 ** 2)), n)     # no rumble
    loud = np.abs(y) > .25 * np.abs(y).max(); y = y * 10 ** (-17 / 20) / np.sqrt((y[loud] ** 2).mean()); y = np.tanh(y * 1.1) / 1.1
    pan = -.18 if who == 'Twinsen' else .18; g = np.array([np.cos((pan + 1) * np.pi / 4), np.sin((pan + 1) * np.pi / 4)]) * 1.41
    if t < prev + .15: print('  line', i, 'starts', round(prev + .25 - t, 2), 's late, the one before is long'); t = prev + .25
    p = int(t * SR); clips.append((p, y[:N - p, None] * g)); busy[p:p + n] = 1; prev = t + n / SR; spans.append((i, who, t, prev, words))
# the music: 5 dB down all through, 11 more under a voice (eased in over a third of a second, out over a second)
c = np.cumsum(np.r_[0, busy]); W1, W2 = int(.35 * SR), int(1.0 * SR); ix = np.arange(N)
ease = np.clip((c[np.minimum(ix + W1, N)] - c[np.maximum(ix - W2, 0)]) / (.30 * SR), 0, 1); k = int(.25 * SR)
q = np.cumsum(np.r_[np.zeros(1), np.pad(ease, (k // 2, k - k // 2), 'edge')]); ease = (q[k:k + N] - q[:N]) / k
gain = 10 ** ((-5 - 11 * ease) / 20); m = mus * gain[:, None]
for p, y in clips:   # a voice at least 5 dB over the music under it
    talk[p:p + len(y)] += y * 10 ** (max(0, 5 - (db(y) - db(m[p:p + len(y)]))) / 20)
L = int(.5 * SR); s = np.arange(L) / SR; ir = rng.standard_normal((L, 2)) * np.exp(-s * 13)[:, None]; F = 1 << (N + L).bit_length()   # a small room
fr = np.fft.rfftfreq(F, 1 / SR); rev = np.fft.irfft(np.fft.rfft(talk, F, axis=0) * np.fft.rfft(ir, F, axis=0) / (1 + (fr / 3500) ** 2)[:, None], F, axis=0)[:N]
talk += rev * 10 ** ((db(talk) - db(rev) - 17) / 20)
out = m + talk; pk = np.abs(out).max()
g = .89 / pk; out = np.tanh(out * g * 1.15) / np.tanh(1.15) * .89 if g > 1 else out * g
w = wave.open(sys.argv[3], 'wb'); w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes((out * 32767).astype('<i2').tobytes()); w.close()
print('peak %.2f' % pk)
for i, who, a, b, words in spans:
    j = slice(int(a * SR), int(b * SR)); print('%2d %-7s %5.1f-%5.1f  voice over music %+5.1f dB  %s' % (i, who, a, b, db(talk[j]) - db(m[j]), words))
