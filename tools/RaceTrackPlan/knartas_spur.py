# The Island of the Francos' spiral (2026-12-12; run with --write): a way off the lap and back onto it, down to the island's ground, by
# the giant taxi's berth -- the user, 2026-12-12: "We need to add in a road to allow driving on and off the track on the island of the
# francos, perhaps a spiral somewhere that won't be confusing when racing, this needs to be in the taxi landing area". Added to the plan as
# a branch with to -1 (RaceTrackBuilder: a spur, its last point on the ground).
#
# Where: the lap comes south down the channel (x 570) at 7,100, round the U at the dock's south end (its bottom z 562, 7,035) and north up
# the start straight (x 548); the giant taxi is moored at the U's bottom on its south side (x 556-563, z 566-575) and comes down onto it
# from the east. Open sea east of it (x 562-598, z 560-590 -- past z 576 only east of x 576: cube (8, 9) is not the island's), the east
# shore past it, a shelf there at 1,800-2,300 (x 604-612, z 563-570) and the dirt road from the refinery's south gate down to the village
# beside it. The spur leaves the U's outer edge part way round (its south-east, lap point 2754) at an angle -- a side road off the
# bend's outside, not a fork ahead of it -- curves east over the sea, past the taxi's berth and clear of its way down, round a spiral of
# one turn clockwise (seen from above) over the sea and east off it at the turn's north, under its first quarter, down onto the shelf.
# While a race is on the spur is shut (RACEMOD.CPP raised_branch='s fifth number): its mouth a rail like the lap's, a barrier across it.
import json, math, sys
P = r'e:/dump/LBAAssembler/docs/racetrack/knartas_track_plan.json'
raw = open(P, encoding='utf-8').read()
p = json.loads(raw)
assert json.dumps(p) == raw.rstrip('\n'), 'the plan does not round-trip'
p.pop('branches', None)
O = p['originCellX']
assert O == p['originCellZ']
lap = [(x + O, z + O) for x, z in p['points']]
lapH = p['heights']
HALF_LAP = p['raisedHalf']

# the spiral: its middle, the road's radius round it, the spur's half width (narrower than the lap's: a side road)
CX, CZ, R = 588.5, 575.5, 7.0
HALF = 3.5
MOUTH = 2754                       # the lap's point it leaves from (the U's south-east, its outer edge facing south-east)
FOOT_X, FOOT_Y = 610.5, 2150.0     # the foot on the shelf (ground 2,000-2,300 at x 607-611, z 568)

def catmull(pts, steps=40):
    out = []
    ext = [pts[0]] + pts + [pts[-1]]
    for i in range(1, len(ext) - 2):
        p0, p1, p2, p3 = ext[i - 1], ext[i], ext[i + 1], ext[i + 2]
        for k in range(steps):
            t = k / steps
            t2, t3 = t * t, t * t * t
            out.append(tuple(0.5 * ((2 * p1[j]) + (-p0[j] + p2[j]) * t + (2 * p0[j] - 5 * p1[j] + 4 * p2[j] - p3[j]) * t2 + (-p0[j] + 3 * p1[j] - 3 * p2[j] + p3[j]) * t3) for j in range(2)))
    out.append(pts[-1])
    return out

# the way in: from the lap's middle at MOUTH out past its edge at an angle, curving east onto the spiral's north point, heading east
nx, nz = CX, CZ - R
m = lap[MOUTH]
entry = catmull([m, (572.5, 561.0), (577.5, 564.2), (583.0, 567.6), (nx - 1.5, nz), (nx, nz)])
# the turn: clockwise seen from above (x east, z south): north -> east -> south -> west -> north, a full one
turn = [(CX + R * math.sin(a), CZ - R * math.cos(a)) for a in (2 * math.pi * k / 360 for k in range(1, 361))]
# the way out: east from the north point, under the turn's first quarter, onto the shelf
out = [(nx + 0.25 * k, nz) for k in range(1, int((FOOT_X - nx) / 0.25) + 1)]
dense = entry + turn + out
# resample every half cell
pts = [dense[0]]
acc = 0.0
for a, b in zip(dense, dense[1:]):
    d = math.dist(a, b)
    while acc + d >= 0.5:
        f = (0.5 - acc) / d
        a = (a[0] + (b[0] - a[0]) * f, a[1] + (b[1] - a[1]) * f)
        d = math.dist(a, b)
        pts.append(a)
        acc = 0.0
    acc += d
if math.dist(pts[-1], dense[-1]) > 0.2:
    pts.append(dense[-1])
n = len(pts)
s = [0.0]
for a, b in zip(pts, pts[1:]):
    s.append(s[-1] + math.dist(a, b))

def lap_dist(q):
    # the distance to the lap's middle line near the mouth, and the lap's height there
    best = (1e9, 0.0)
    for k in range(MOUTH - 60, MOUTH + 60):
        a, b = lap[k % len(lap)], lap[(k + 1) % len(lap)]
        dx, dz = b[0] - a[0], b[1] - a[1]
        L2 = dx * dx + dz * dz
        t = max(0.0, min(1.0, ((q[0] - a[0]) * dx + (q[1] - a[1]) * dz) / L2))
        d = math.dist(q, (a[0] + dx * t, a[1] + dz * t))
        if d < best[0]: best = (d, lapH[k % len(lap)] + (lapH[(k + 1) % len(lap)] - lapH[k % len(lap)]) * t)
    return best

# where it is on the lap's deck (its own deck hidden there two cells in from the lap's edge, 8 under the lap's surface: the lap's drawn
# over it, no gap where they meet -- the Emerald Moon's spur, 2026-11-17), and where it is past the lap's edge
on = [lap_dist(q) for q in pts]
hidden_last = max(i for i in range(n) if on[i][0] < HALF_LAP - 2.0 and all(on[k][0] < HALF_LAP - 2.0 for k in range(i + 1)))
leave = next(i for i in range(n) if on[i][0] > HALF_LAP + 0.5)
deck = on[leave][1] - 8
iN1 = min(range(n), key=lambda i: math.dist(pts[i], (nx, nz)) + (0 if s[i] < s[-1] / 2 else 1e9))
iN2 = min(range(n), key=lambda i: math.dist(pts[i], (nx, nz)) + (0 if s[i] > s[iN1] + 10 else 1e9))
flat = n - 1 - 4
# heights: the lap's (less 8) to where it leaves the lap's edge, then down at one grade (eased in) round the turn -- each level LEVELS
# over the one under it, the way in over the turn's last quarter as much -- and eased out down onto the shelf, level there
LEVELS = 3250.0
g = LEVELS / (s[iN2] - s[iN1])
EASE = 4.0
def descent(u):
    # (the drop u cells past where it leaves the lap's edge: a quadratic ease over EASE cells, then the grade g)
    return g * u * u / (2 * EASE) if u < EASE else g * (u - EASE / 2)
knots = None
heights = []
yN2 = deck - descent(s[iN2] - s[leave])
for i in range(n):
    if i <= leave: heights.append(round(on[i][1] - 8, 1))
    elif i <= iN2: heights.append(round(deck - descent(s[i] - s[leave]), 1))
    elif i >= flat: heights.append(FOOT_Y)
    else:
        # (from the turn's foot to the shelf: the grade g easing to level, a cubic from (yN2, -g) to (FOOT_Y, 0))
        L = s[flat] - s[iN2]; u = (s[i] - s[iN2]) / L
        a0, a1 = yN2, -g * L
        # y(u) = a0 + a1 u + c2 u^2 + c3 u^3, y(1) = FOOT_Y, y'(1) = 0
        c3 = (a1 + 2 * (a0 - FOOT_Y)) ; c2 = -(a1 + 3 * (a0 - FOOT_Y)) + 0.0
        c2 = 3 * (FOOT_Y - a0) - 2 * a1; c3 = a1 - 2 * (FOOT_Y - a0) + 0.0 - a1 + a1
        c3 = 2 * (a0 - FOOT_Y) + a1
        heights.append(round(a0 + a1 * u + c2 * u * u + c3 * u ** 3, 1))
grades = [abs(heights[i + 1] - heights[i]) / (512 * (s[i + 1] - s[i])) for i in range(n - 1)]
print(f'{n} points, {s[-1]:.1f} cells; hidden 0..{hidden_last}; leaves the lap at {leave} ({pts[leave][0]:.2f}, {pts[leave][1]:.2f}) at {deck:.0f};'
      f' north point {iN1} ({heights[iN1]:.0f}), again {iN2} ({heights[iN2]:.0f}); flat from {flat}; steepest grade {max(grades):.3f} at {grades.index(max(grades))}')

# checks: a level over another anywhere their decks overlap; the taxi's berth and its way down; cube (8, 9); the ground at the foot
bad = 0
for i in range(n):
    for j in range(i + 40, n):
        if math.dist(pts[i], pts[j]) < 2 * HALF and abs(heights[i] - heights[j]) < 2600:
            print(f'  WARNING: points {i} and {j} {math.dist(pts[i], pts[j]):.1f} apart, {abs(heights[i] - heights[j]):.0f} over one another'); bad += 1
            break
# the taxi (CitadelProps.GiantTaxi, moored at (559.1, 570.1) beta 1024, its bow east): the hull x -5.7..+8.4 cells of its middle, z
# +-3.25, its keel 5,367; the ramps down +-3.9 cells; coming down from 6.25 cells east and 1,700 up (RaceTrackStory.GiantTaxi)
def taxi_clear(q, y):
    worst = 1e9
    for f in [k / 10 for k in range(11)]:
        x0, x1, z0, z1, keel = 553.4 + 6.25 * f, 567.5 + 6.25 * f, 566.85 if f > 0 else 566.2, 573.35 if f > 0 else 574.0, 5367 + 1700 * f
        if y + 800 < keel: continue
        dx = max(x0 - q[0], 0, q[0] - x1); dz = max(z0 - q[1], 0, q[1] - z1)
        worst = min(worst, math.hypot(dx, dz) - HALF)
    return worst
near = min(taxi_clear(q, heights[i]) for i, q in enumerate(pts))
print(f'  the taxi: the deck {near:.2f} cells from the hull at the nearest (moored or coming down)')
out_of = [i for i, q in enumerate(pts) if q[0] - HALF - 0.5 < 576 and q[1] + HALF + 0.5 >= 576]
print(f'  cube (8, 9): {len(out_of)} points reach into it')
lapbad = [i for i in range(leave + 1, n) if lap_dist(pts[i])[0] < HALF_LAP + HALF + 0.5 and abs(heights[i] - lap_dist(pts[i])[1]) < 2800 and i > leave + 12]
print(f'  the lap: {len(lapbad)} points of the spur beside it, not below it')

frm = min(range(len(lap)), key=lambda k: math.dist(lap[k], pts[0]))
print('from lap point', frm, lap[frm])
p['branches'] = [{
    'points': [[round(x - O, 3), round(z - O, 3)] for x, z in pts],
    'heights': heights,
    'halfs': [HALF] * n,
    'from': frm,
    'to': -1,
    'hidden': [[0, hidden_last]],
    'raceShut': True,
}]
if '--dump' in sys.argv:
    for i in range(0, n, 6): print(i, round(pts[i][0], 2), round(pts[i][1], 2), heights[i], round(s[i], 1))
if '--write' in sys.argv and not bad:
    open(P, 'w', encoding='utf-8', newline='').write(json.dumps(p))
    print('written')
