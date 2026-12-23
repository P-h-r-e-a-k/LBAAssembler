"""The opening film's theme: one tune (a lilting waltz whose first phrase leaps up to the ninth) carried through the film's scenes.

    python theme.py [out.wav]      run where vsco/ is (README.md); 44.1 kHz stereo, 91 s, in about 7 s
"""
import sys
from sampler import *
import wave
TUNE = json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'tuning.json'))); rng = np.random.default_rng(1997)
BANK = {}
for k, f, g, c in TUNE: BANK.setdefault(k, {}).setdefault(g, []).append((f, c))
CACHE = {}
def sample(k, m, pick=0):
    g = min(BANK[k], key=lambda q: (abs(q - m), q)); f, c = BANK[k][g][pick % len(BANK[k][g])]
    if (k, f) not in CACHE:
        x, sr = read(f'vsco/{k}/{f}'); x = trim(x, sr)
        x = np.repeat(x, 2, 1) if x.shape[1] == 1 else x[:, :2]
        a = x[:int(1.0 * sr)]; CACHE[k, f] = (x / (np.sqrt((a ** 2).mean()) + 1e-9) * 0.1, sr)
    x, sr = CACHE[k, f]; return x, sr * 2 ** ((m - g) / 12 - c / 1200)
LEN = 97.0; dry = np.zeros((int(LEN * SR), 2)); wet = np.zeros_like(dry)
#            level  pan   room  attack release  (seconds)
MIXER = dict(vln=(.80,-.35,.45,.10,.45), vla=(.62,.12,.45,.12,.45), vc=(.85,.30,.42,.09,.45), vlntr=(.50,-.3,.5,.4,.8), vlnpz=(.50,-.35,.35,0,.5),
             vcpz=(.55,.25,.35,0,.6), cbpz=(.80,.35,.25,0,.7), harp=(.55,-.15,.45,0,1.6), glock=(.20,.15,.5,0,1.8), horn=(.75,-.45,.6,.06,.5),
             cl=(.72,.05,.35,.03,.16), bn=(.80,.22,.35,.02,.16), fl=(.55,-.10,.42,.03,.2), ob=(.62,-.02,.42,.03,.2), mar=(.42,.45,.35,0,.5))
def note(k, m, t, d, v=1.0, pick=0):
    lv, pan, room, at, rel = MIXER[k]; t = max(0, t + rng.uniform(-.008, .010)); v *= rng.uniform(.94, 1.05)
    x, step = sample(k, m, pick); n = int((d + rel) * SR); pos = np.arange(n) * step / SR; pos = pos[pos < len(x) - 2]; n = len(pos)
    i = pos.astype(int); fr = (pos - i)[:, None]; y = x[i] * (1 - fr) + x[i + 1] * fr
    e = np.ones(n); a = int(at * SR)
    if a: e[:min(a, n)] *= np.sin(np.linspace(0, np.pi / 2, a))[:n]
    r0 = int(d * SR)
    if r0 < n: e[r0:] *= np.cos(np.linspace(0, np.pi / 2, n - r0)) ** 2
    e[-64:] *= np.linspace(1, 0, min(64, n))[-64:]
    g = np.array([np.cos((pan + 1) * np.pi / 4), np.sin((pan + 1) * np.pi / 4)]) * 1.41
    y = y * e[:, None] * lv * v * g; p = int(t * SR); y = y[:max(0, len(dry) - p)]
    dry[p:p + len(y)] += y; wet[p:p + len(y)] += y * room
    if TUNE_ON[0]: LEAD[p:p + len(y)] += y
def raw(path, t, d, v, fade_in, fade_out):
    x, sr = read(path); x = trim(x, sr); x = np.repeat(x, 2, 1) if x.shape[1] == 1 else x[:, :2]
    pos = np.arange(int(d * SR)) * sr / SR; pos = pos[pos < len(x) - 2]; y = x[pos.astype(int)] / (np.abs(x).max()) * v; s = np.arange(len(y)) / SR
    y = y * (np.clip(s / fade_in, 0, 1) ** 2 * np.clip((len(y) / SR - s) / fade_out, 0, 1))[:, None]; p = int(t * SR); y = y[:len(dry) - p]
    dry[p:p + len(y)] += y; wet[p:p + len(y)] += y * .4
D4, E4, Fs4, G4, A4, B4, Cs5, D5, E5, Fs5, G5 = 62, 64, 66, 67, 69, 71, 73, 74, 76, 78, 79
A = [[(Fs4,1),(A4,1),(E5,1)], [(D5,2),(B4,1)], [(A4,1),(B4,.5),(A4,.5),(Fs4,1)], [(E4,3)],
     [(Fs4,1),(A4,1),(E5,1)], [(Fs5,2),(D5,1)], [(B4,1),(Cs5,1),(E5,.5),(Cs5,.5)], [(D5,3)]]
B = [[(B4,1.5),(D5,.5),(G5,1)], [(Fs5,2),(A4,1)], [(E5,1),(D5,.5),(E5,.5),(G5,1)], [(E5,3)],
     [(Cs5,1.5),(E5,.5),(A4,1)], [(D5,2),(B4,1)], [(G4,1),(B4,1),(Cs5,1)], [(E5,3)]]
#      bass, then the chord's upper notes
CH = dict(D=(38,(57,62,66)), G=(43,(59,62,67)), DF=(42,(57,62,66)), A=(45,(57,61,64)), Bm=(47,(59,62,66)), A7=(45,(55,61,64)), Em=(40,(59,64,67)), Fsm=(42,(57,61,66)), Bb=(46,(58,62,65)))
CA = ['D','G','DF','A','D','Bm','A7','D']; CB = ['G','DF','Em','A','Fsm','Bm','Em','A7']
TUNE_ON = [0]; LEAD = np.zeros_like(dry)
def sing(k, bars, t, beat, v=1.0, up=0, legato=1.03, stretch=None):
    TUNE_ON[0] = 1
    for bar in bars:
        for m, b in bar:
            note(k, m + up, t, b * beat * legato, v * (1.06 if b >= 1.5 else 1)); t += b * beat
    TUNE_ON[0] = 0
    return t
def waltz(ch, t, beat, bass='cbpz', chord='vcpz', v=1.0):
    for i, c in enumerate(ch):
        b, up = CH[c]; note(bass, b if b >= 40 else b + 0, t, beat * .9, v)
        for j in (1, 2):
            for n in up: note(chord, n, t + j * beat, beat * .7, v * .55)
        t += 3 * beat
def pad(ch, t, beat, v=.5, ks=(('vla',1),('vla',2),('vc',0))):
    for c in ch:
        b, up = CH[c]
        for k, w in ks: note(k, up[w] if k != 'vc' else (b if b >= 40 else b + 12), t, 3 * beat * 1.04, v)
        t += 3 * beat
def harpy(ch, t, beat, v=.7, up=12):
    for c in ch:
        b, u = CH[c]
        for j, n in enumerate((b, u[0], u[1], u[2], u[1] + up, u[2] + up)[:6]): note('harp', n, t + j * beat / 2, beat * 1.4, v * (1 if j == 0 else .62))
        t += 3 * beat
MARKS = []
def mark(t, s): MARKS.append((round(t, 1), s))
# 1. the title: dark, then the headlamps
mark(0, 'dark; the headlamps light the title')
for m, v in ((38, .5), (45, .4)): note('vc', m, .2, 8.2, v)
raw('vsco/timpr/Timpani2_Roll_v3_rr1_Sum.wav', .4, 3.0, .12, 2.4, .5)
for j, m in enumerate((50,57,62,64,66,69,74,76,78,81,86)): note('harp', m, 3.0 + j * .085, 1.6, .75)
note('glock', 90, 3.95, 2, .8)
for m, t, d in ((Fs4-12,4.1,.62),(A4-12,4.72,.62),(E5-12,5.34,1.2),(D5-12,6.6,1.9)): note('horn', m, t, d, .8)
for m in (62, 66, 69): note('vlntr', m, 4.0, 4.6, .45)
# 2. the glide through the carport and the house
t = 9.0; beat = .53; mark(t, 'the glide: carport and house')
waltz(CA, t, beat); sing('cl', A, t, beat, 1.0)
for i, m in ((3, 88), (3.33, 85), (3.66, 81), (7, 86), (7.33, 90)): note('glock', m, t + i * 3 * beat, 1.2, .55)
t += 24 * beat
# 3. the town at dusk
mark(t, 'the town: the Tavern carried off, Raph'); beat = .47
waltz(CB, t, beat, v=1.1); sing('ob', B, t, beat, 1.12); sing('bn', B, t, beat, .92, up=-12, legato=.75)
for i, c in enumerate(CB):
    for j in (1, 2): note('mar', CH[c][1][2] + 12, t + (3 * i + j) * beat, .3, .6)
t += 24 * beat; pad(CA[:4], t, beat, .75); waltz(CA[:4], t, beat, v=1.1)
sing('vln', A[:4], t, beat, 1.28); sing('vlnpz', A[:4], t, beat, .5, up=12); sing('horn', [[(Fs4,3)],[(D4,3)],[(D4,3)],[(Cs5-12,3)]], t, beat, .5)
t += 12 * beat
# 4. the harbour wall
beat = .74; mark(t, 'the harbour wall: Twinsen and Zoe'); t += .5
harpy(CA[:7], t, beat); pad(CA[:7], t, beat, .5); sing('ob', A[:4], t, beat, 1.0)
u = t + 12 * beat; sing('vln', A[4:7], u, beat, 1.2); sing('cl', [[(D4,3)],[(Fs4,3)],[(G4,3)]], u, beat, .45); t += 21 * beat
mark(t, 'the first raindrop')
for k, m, v in (('vla',58,.5),('vla',65,.5),('vc',46,.6)): note(k, m, t + .05, 2.6, v)   # not home to D: B flat
note('glock', 98, t + .5, 1.5, .9); note('glock', 93, t + 1.5, 1.5, .6); t += 2.7
# 5. above the clouds
mark(t, 'above the clouds: lights that turn back')
for i, (lo, a, b, c) in enumerate(((43,58,62,67),(39,55,63,67),(36,60,63,69),(38,57,62,66))):
    for k, m, v in (('vc', lo, .7), ('vla', a, .55), ('vlntr', b + 12, .5), ('vlntr', c + 12, .5)): note(k, m, t + i * 2.0, 2.15, v * (1 + .16 * i if i < 3 else .8))
for m, a, d in ((58,.3,.6),(62,.95,.6),(69,1.6,2.0),(67,4.0,1.1),(63,5.2,.9),(62,6.3,1.4)): note('horn', m - 12, t + a, d, .8)
raw('vsco/timpr/Timpani3_Roll_v3_rr1_Sum.wav', t + 2.6, 3.6, .22, 3.0, .5); t += 8.2
# 6. the dark workshop: the tune gone crooked
mark(t, 'the workshop: a black car, a glove, glasses'); beat = .6
for i, m in enumerate((38, 38, 37, 37, 36)): note('cbpz', m, t + i * 3 * beat, 1.2, 1.1); note('vc', m + 0, t + i * 3 * beat, 1.7, .35)
sing('bn', [[(50,1),(53,1),(61,1)],[(60,2),(56,1)],[(57,1),(58,.5),(57,.5),(53,1)],[(51,3)]], t, beat, 1.0, legato=.8)
for m in (74, 80): note('glock', m + 12, t + 10.2 * beat, 2, .8)
for m in (63, 69): note('vlntr', m, t + 9 * beat, 2.6, .4)
t += 14 * beat
# 7. rain, buckets, home, bed
mark(t, 'days of rain, home, bed'); beat = .72
drops = (86, 81, 78, 88, 85, 81, 90, 86)
for i in range(26): note('harp', drops[(i * 5) % 8], t + i * .41 + rng.uniform(-.07, .07), .7, .42 * (1 - i / 60))
pad(CA[:4], t + 1.4, beat, .4); sing('cl', A[:4], t + 1.4, beat, .98); t += 1.4 + 12 * beat
mark(t, 'the light goes out; his hands steer')
for i, (m, d) in enumerate(((Fs4, .85), (A4, 1.0), (E5, 3.4))): note('cl', m, t + (0, .85, 1.85)[i], d, .72)   # the tune's leap, left hanging
note('glock', 88, t + 1.9, 2.5, .4)
for m, v in ((38, .13), (45, .10)): note('vc', m, t + .2, 6.2, v)
raw('vsco/timpr/Timpani1_Roll_v3_rr1_Sum.wav', t + 2.6, 4.2, .10, 3.6, .3); mark(t + 6.4, 'an engine: the dream'); END = t + 6.9
# the room, the level
REST = dry - LEAD
for i, (a, q) in enumerate(MARKS[1:8], 1):
    b = MARKS[i + 1][0]; f = lambda z: 20 * np.log10(np.sqrt((z[int(a * SR):int(b * SR)] ** 2).mean()) + 1e-9)
    print('tune against the rest %-42s %+5.1f dB' % (q[:42], f(LEAD) - f(REST)))
n = int(END * SR); dry = dry[:n]; wet = wet[:n]; L = int(2.1 * SR); s = np.arange(L) / SR
ir = rng.standard_normal((L, 2)) * np.exp(-s * 3.3)[:, None] * np.clip((s - .012) / .02, 0, 1)[:, None]; N = 1 << (n + L).bit_length()
fr = np.fft.rfftfreq(N, 1 / SR); damp = 1 / (1 + (fr / 4200) ** 2) * (fr / (fr + 140))
rev = np.fft.irfft(np.fft.rfft(wet, N, axis=0) * np.fft.rfft(ir, N, axis=0) * damp[:, None], N, axis=0)[:n]
out = dry + rev * (np.sqrt((wet ** 2).mean()) / np.sqrt((rev ** 2).mean())) * .75
out[-int(.4 * SR):] *= np.linspace(1, 0, int(.4 * SR))[:, None]
pk = np.abs(out).max(); out = np.tanh(out / pk * 1.25) / np.tanh(1.25) * .89
w = wave.open(sys.argv[1] if len(sys.argv) > 1 else 'opening_theme.wav', 'wb'); w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes((out * 32767).astype('<i2').tobytes()); w.close()
print('%.1f s' % END); [print('%5.1f  %s' % m) for m in MARKS]
for i, (a, s) in enumerate(MARKS):
    b = MARKS[i + 1][0] if i + 1 < len(MARKS) else END; q = out[int(a * SR):int(b * SR)]
    if len(q): print('%-45s rms %5.1f dB  peak %5.1f dB' % (s[:45], 20 * np.log10(np.sqrt((q ** 2).mean()) + 1e-9), 20 * np.log10(np.abs(q).max() + 1e-9)))
