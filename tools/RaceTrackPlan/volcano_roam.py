# Volcano Island by car, off the race (2026-12-13; run with --write after volcano_design.py's own --write): the user, 2026-12-13, "Let's also
# change the island so that a car can drive around it - there's a large lava river that runs though the island let's add a bridge".
#
# The island as the car finds it (the survey: ScriptRoundTrip groundcells <ILE> csv, islandheights, decorpoints over a built game): five
# patches of ground a car can be on, every one walled from the others by blocking rock or lava --
#   A  the sand plateau (x 454-508, z 456-500; 12,750), the start, the pit lane and the climb on it, the lap 400 over its sand;
#   B  the north-east ground (x 522-568, z 452-475; 1,200-6,100): the hide-out's door (524.5, 466) -- the hot spring's -- on its west side;
#   C  the middle and south (x 514-557, z 485-568; 1,800-7,400);
#   D  the east ridge and its islet, past the river's arm to the sea;
# the lava river from its fall under the plateau's east cliff (x 512) east between B and C, then south between C and D. The lap is a
# raised road, railed: 2,000 to 19,000 over B, C and D. So a car could not leave the lap at all.
#
# The way round, in the lap's own direction: the start straight -> at the climb's mouth, where the lap bends right into its circle, straight
# on down a spur (the NORTH SPUR: north-east off the plateau, east along the north coast high over B, round a hairpin over B's low east end
# and back west down onto B's high ground) -> over B's ground west to the hot spring's door or south to the river -> the BRIDGE over the
# lava river in the open middle of the lap's double spiral (x 531.2-536.2, z 473.5-486.5) -> C's ground south -> up the SOUTH SPUR, a hook
# onto the lap's flank road, joining it the way the lap runs -> the lap up the flank, along the plateau's south edge and its west side to
# the start. Both spurs are shut while a race is on, a barrier across each (raceShut: RACEMOD.CPP raised_branch='s fifth number); the bridge
# and the ground are off the lap, railed away from it. No jump anywhere on the way: slopes only.
#
# Written into the plan: branches (the two spurs), bridges (the deck: RaceTrackBridge, RACEMOD.CPP open_area='s seventh number) and
# groundWays (the ground graded and opened for the car between them: RaceTrackGroundWay).
import json, math, sys
import numpy as np

P = r'e:/dump/TEMP/wt/volcano/docs/racetrack/volcano_track_plan.json' if '--here' not in sys.argv else sys.argv[sys.argv.index('--here') + 1]
SURVEY = 'E:/dump/TEMP/dec13/volcano/survey/grid.npz'     # (the built island's ground: survey.py over islandheights + groundcells csv)
raw = open(P, encoding='utf-8').read()
p = json.loads(raw)
for k in ('branches', 'bridges', 'groundWays'): p.pop(k, None)
O = p['originCellX']
assert O == p['originCellZ'] == 448
lap = [(x + O, z + O) for x, z in p['points']]
lapH = p['heights']
lapHalf = p['raisedHalfs']
N = len(lap)
g = np.load(SURVEY)
H = np.nan_to_num(g['H'])
def ground(x, z):
    x = min(127.99, max(0.0, x - O)); z = min(127.99, max(0.0, z - O))
    xi, zi = int(x), int(z); fx, fz = x - xi, z - zi
    return H[zi, xi] * (1 - fx) * (1 - fz) + H[zi, xi + 1] * fx * (1 - fz) + H[zi + 1, xi] * (1 - fx) * fz + H[zi + 1, xi + 1] * fx * fz

HALF = 3.25                       # a spur's half width (the lap's 4.75: a side road)

def catmull(pts, steps=40):
    out = []
    ext = [pts[0]] + pts + [pts[-1]]
    for i in range(1, len(ext) - 2):
        p0, p1, p2, p3 = ext[i - 1], ext[i], ext[i + 1], ext[i + 2]
        for k in range(steps):
            t = k / steps; t2, t3 = t * t, t * t * t
            out.append(tuple(0.5 * ((2 * p1[j]) + (-p0[j] + p2[j]) * t + (2 * p0[j] - 5 * p1[j] + 4 * p2[j] - p3[j]) * t2 + (-p0[j] + 3 * p1[j] - 3 * p2[j] + p3[j]) * t3) for j in range(2)))
    out.append(pts[-1])
    return out
def line(a, b, step=0.25):
    n = max(1, int(math.dist(a, b) / step))
    return [(a[0] + (b[0] - a[0]) * k / n, a[1] + (b[1] - a[1]) * k / n) for k in range(1, n + 1)]
def arc(cx, cz, r, a0, a1, step=2.0):
    n = max(2, int(abs(a1 - a0) / step))
    return [(cx + r * math.cos(math.radians(a0 + (a1 - a0) * k / n)), cz + r * math.sin(math.radians(a0 + (a1 - a0) * k / n))) for k in range(1, n + 1)]
def resample(dense, step=0.5):
    pts = [dense[0]]; acc = 0.0
    for a, b in zip(dense, dense[1:]):
        d = math.dist(a, b)
        while acc + d >= step:
            f = (step - acc) / d
            a = (a[0] + (b[0] - a[0]) * f, a[1] + (b[1] - a[1]) * f)
            d = math.dist(a, b); pts.append(a); acc = 0.0
        acc += d
    if math.dist(pts[-1], dense[-1]) > 0.2: pts.append(dense[-1])
    return pts
def lap_dist(q, near, span=70):
    best = (1e9, 0.0, 0.0)
    for k in range(near - span, near + span):
        a, b = lap[k % N], lap[(k + 1) % N]
        dx, dz = b[0] - a[0], b[1] - a[1]; L2 = dx * dx + dz * dz
        t = max(0.0, min(1.0, ((q[0] - a[0]) * dx + (q[1] - a[1]) * dz) / L2))
        d = math.dist(q, (a[0] + dx * t, a[1] + dz * t))
        if d < best[0]: best = (d, lapH[k % N] + (lapH[(k + 1) % N] - lapH[k % N]) * t, lapHalf[k % N])
    return best

def spur(name, mouth, dense, foot_y, EASE=5.0):
    # `dense`: the spur's middle from the lap's point `mouth` to its foot. Heights: the lap's own (less 8) while on its deck, then one
    # grade, eased in and out, down to the foot, the last 3 cells level on the ground.
    pts = resample(dense)
    n = len(pts)
    s = [0.0]
    for a, b in zip(pts, pts[1:]): s.append(s[-1] + math.dist(a, b))
    on = [lap_dist(q, mouth) for q in pts]
    hidden_last = max(i for i in range(n) if all(on[k][0] < on[k][2] - 2.0 for k in range(i + 1)))
    leave = next(i for i in range(n) if on[i][0] > on[i][2] + 0.5)
    deck = on[leave][1] - 8
    flat = n - 1 - 6
    L = s[flat] - s[leave]; drop = deck - foot_y
    gr = drop / (L - EASE)        # (eased in over EASE cells and out over EASE: each takes half the grade's drop of its length)
    def fall(u):
        if u < EASE: return gr * u * u / (2 * EASE)
        if u > L - EASE: w = L - u; return drop - gr * w * w / (2 * EASE)
        return gr * (u - EASE / 2)
    heights = []
    for i in range(n):
        if i <= leave: heights.append(round(on[i][1] - 8, 1))
        elif i >= flat: heights.append(float(foot_y))
        else: heights.append(round(deck - fall(s[i] - s[leave]), 1))
    grades = [abs(heights[i + 1] - heights[i]) / (512 * (s[i + 1] - s[i])) for i in range(n - 1)]
    over = [heights[i] - ground(*pts[i]) for i in range(leave, n)]
    print(f'{name}: {n} points, {s[-1]:.1f} cells from lap point {mouth} {lap[mouth]}; hidden 0..{hidden_last}; off the lap at {leave} '
          f'({pts[leave][0]:.1f}, {pts[leave][1]:.1f}) at {deck:.0f}; foot ({pts[-1][0]:.1f}, {pts[-1][1]:.1f}) at {foot_y} (ground {ground(*pts[-1]):.0f}); '
          f'grade {gr * 100 / 512:.1f}% (steepest {max(grades) * 100:.1f}%); least over the ground {min(over):.0f} at {leave + over.index(min(over))}')
    bad = 0
    for i in range(leave + 14, n):
        d, y, hw = lap_dist(pts[i], mouth, span=N // 2 + 1)
        if d < hw + HALF + 0.25 and abs(heights[i] - y) < 2800:
            print(f'  WARNING: point {i} ({pts[i][0]:.1f}, {pts[i][1]:.1f}) at {heights[i]:.0f} is {d:.1f} from the lap at {y:.0f}'); bad += 1; break
    for i, q in enumerate(pts):
        if not (O + 1.5 + HALF <= q[0] <= O + 128 - 1.5 - HALF and O + 1.5 + HALF <= q[1]):
            print(f'  WARNING: point {i} {q} reaches off the island\'s cubes'); bad += 1; break
    return {'points': [[round(x - O, 3), round(z - O, 3)] for x, z in pts], 'heights': heights, 'halfs': [HALF] * n, 'from': mouth, 'to': -1,
            'hidden': [[0, hidden_last]], 'raceShut': True}, bad, pts, heights

# ---- the north spur: straight on where the lap bends right into the climb's circle
mN = min(range(0, 120), key=lambda k: math.dist(lap[k], (491.0, lap[k][1])) + abs(lap[k][0] - 491.0))
NZ, RZ, UX, UR = 452.9, 465.5, 564.5, 6.3      # the coast straight's z, the way back's z, the hairpin's middle x and its radius
assert abs((RZ - NZ) / 2 - UR) < 1e-6
m = lap[mN]
entry = catmull([m, (m[0] + 4.0, m[1] - 0.9), (501.0, m[1] - 4.2), (507.0, 456.6), (513.0, NZ + 0.5), (518.0, NZ)])
north = entry + line((518.0, NZ), (UX, NZ)) + arc(UX, NZ + UR, UR, -90, 90) + line((UX, RZ), (553.5, RZ))
FOOT_N = 5200
bN, badN, ptsN, hN = spur('north spur', mN, north, FOOT_N)

# ---- the south spur: a hook down off the flank road's left side onto C's ground, joining the lap the way it runs
mS = min(range(1085, 1125), key=lambda k: math.dist(lap[k], (549.3, 549.1)))
t = (lap[mS + 1][0] - lap[mS - 1][0], lap[mS + 1][1] - lap[mS - 1][1]); tl = math.hypot(*t); t = (t[0] / tl, t[1] / tl)
RS = 5.5
# (the circle the hook turns on: on the lap's left, touching its middle line at the mouth -- left of a heading (tx, tz) is (tz, -tx))
cS = (lap[mS][0] + t[1] * RS, lap[mS][1] - t[0] * RS)
a_m = math.degrees(math.atan2(lap[mS][1] - cS[1], lap[mS][0] - cS[0]))
# (backwards from the mouth: round the circle to its west point, the car there heading north when it leaves -- south when it comes up)
south = [lap[mS]] + arc(cS[0], cS[1], RS, a_m, 180.0) + line((cS[0] - RS, cS[1]), (cS[0] - RS, cS[1] - 14.0))
FOOT_S = 4600
bS, badS, ptsS, hS = spur('south spur', mS, south, FOOT_S, EASE=3.0)

# ---- the bridge: a level deck over the lava river, north to south, in the open middle of the lap's double spiral
# (the rectangle the car's middle is kept in: 1.8 cells wide -- the deck as built is 2.5 cells to each side of its middle line, between the
# spiral's pier at (530.5, 484.75) and the lava geyser at (537, 479))
BX0, BX1, BZ0, BZ1, BY = 532.8, 534.6, 473.5, 486.5, 5600
BXM = (BX0 + BX1) / 2
print('the bridge: x %.1f..%.1f, z %.1f..%.1f, its deck %d; the ground under it:' % (BX0, BX1, BZ0, BZ1, BY))
for z in range(471, 490):
    print('  z %d: ' % z + ' '.join('%5.0f' % ground(x + 0.5, z + 0.5) for x in range(531, 538)))
bridge = {'from': [round(BX0 - O, 2), BZ0 - O], 'to': [round(BX1 - O, 2), BZ1 - O], 'floor': BY, 'deck': 2.5}

# ---- the ground between: each way a line of [x, z, height] -- the ground's corners within `half` of it set to its height (none: left as
# they are), eased back to the ground as it is over `feather` cells more, and its cells opened for the car (the rock's blocking taken off)
def way(pts, half=2.0, feather=2.0):
    return {'points': [[round(x - O, 2), round(z - O, 2)] + ([h] if h is not None else []) for x, z, h in pts], 'half': half, 'feather': feather}
fx, fz = ptsN[-1]
ways = [
    # the north spur's foot west over B's high ground, and on to the hot spring's door (the hide-out's: 524.5, 466.5)
    way([(fx + 3.0, fz, FOOT_N), (fx - 2.0, fz, FOOT_N), (548.5, 464.0, None), (542.0, 465.5, None)]),
    way([(542.0, 465.5, None), (536.0, 470.0, None), (BXM, 471.5, 5650), (BXM, BZ0 + 0.75, BY)], half=2.5),
    way([(536.0, 470.0, None), (530.0, 467.5, None), (526.5, 466.5, None)], half=1.5, feather=1.0),
    # the bridge's south end onto C, and C's ground south to the south spur's foot
    way([(BXM, BZ1 - 0.75, BY), (BXM, 488.0, BY), (535.6, 490.8, None)], half=2.5),
]
# (C, from the bridge to the spur: found on the survey's open cells, clear of the lap's piers -- see the print below)
# (east of the island's own crystals at 530.7..534.4, 492..495.2, which stop a car: over the bench beside them, graded)
ROUTE_C = [(535.6, 490.8), (536.0, 493.2, 4750), (535.6, 496.2, 4850), (534.5, 499.5, 4900), (532.5, 503.0), (533.0, 509.0), (536.5, 514.0), (538.0, 519.5), (541.5, 523.5), (543.0, 527.0)]
sx, sz = ptsS[-1]
ways.append(way([(q[0], q[1], q[2] if len(q) > 2 else None) for q in ROUTE_C] + [(sx + 0.5, sz - 2.0, FOOT_S), (sx, sz + 3.0, FOOT_S)], half=1.75, feather=1.5))
ok = np.load('E:/dump/TEMP/dec13/volcano/survey/ok.npz')['ok']
for w in ways:
    d = [(q[0] + O, q[1] + O) for q in w['points']]
    walled = sum(1 for a, b in zip(d, d[1:]) for q in line(a, b, 0.5) if not ok[int(q[1] - O), int(q[0] - O)])
    print('a way of %d points from (%.1f, %.1f) to (%.1f, %.1f): %d half-cell steps over ground that blocks or burns today' % (len(d), *d[0], *d[-1], walled))

p['branches'] = [bN, bS]
p['bridges'] = [bridge]
p['groundWays'] = ways
if '--dump' in sys.argv:
    for nm, pts, hs in (('N', ptsN, hN), ('S', ptsS, hS)):
        for i in range(0, len(pts), 6): print(nm, i, round(pts[i][0], 2), round(pts[i][1], 2), hs[i], round(ground(*pts[i])))
if '--picture' in sys.argv:
    from PIL import Image, ImageDraw
    Z = 8
    img = Image.open('E:/dump/TEMP/dec13/volcano/survey/ov.png').convert('RGB'); d = ImageDraw.Draw(img)
    for pts, c in ((ptsN, (0, 255, 0)), (ptsS, (0, 255, 0))): d.line([((x - O) * Z, (z - O) * Z) for x, z in pts], fill=c, width=3)
    d.rectangle([(BX0 - O) * Z, (BZ0 - O) * Z, (BX1 - O) * Z, (BZ1 - O) * Z], outline=(255, 255, 0), width=2)
    for w in ways: d.line([(q[0] * Z, q[1] * Z) for q in w['points']], fill=(0, 200, 255), width=2)
    img.save(sys.argv[sys.argv.index('--picture') + 1])
if '--write' in sys.argv and not (badN or badS):
    open(P, 'w', encoding='utf-8', newline='').write(json.dumps(p))
    print('written')
