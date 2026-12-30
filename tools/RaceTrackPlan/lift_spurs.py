# The lift's two side roads (the user, 2026-12-30: "we should also make the entrance to the elevator accessibly by Twinsen in his car and
# allow him to drive out at the bottom too"), each a branch with to -1 (RaceTrackBuilder: a spur), shut by its barrier while racing:
#   - the Elevator Platform's: off the start straight, square to it, to the lift's front doors. The platform's own floor is level with the
#     road there (4028), so nothing is drawn (floor): the rail open, the barrier, and the floor for the car. Clear of the start line's
#     gantry (its post to x 473.75) to the west and of the red column (from x 479.2) to the east;
#   - Wannies Island's: off the start straight behind the start line, east, round over the gas in one wide turn and back under the road
#     between two of its piers (z 481.5 and 495), down onto the quay before the hall at the lift's foot (2600).
# Run after elevator_design.py and wannies_design.py, with --write.
import json, math, sys
D = r'e:/dump/LBAAssembler/docs/racetrack/'

def load(name):
    raw = open(D + name, encoding='utf-8').read()
    p = json.loads(raw)
    assert json.dumps(p) == raw.rstrip('\n'), name + ' does not round-trip'
    return p

def save(name, p):
    if '--write' in sys.argv:
        open(D + name, 'w', encoding='utf-8', newline='').write(json.dumps(p))
        print(name, 'written')

def spur(p, pts, heights, halfs, hidden=None, floor=False):
    lap = p['points']
    frm = min(range(len(lap)), key=lambda k: math.dist(lap[k], pts[0]) + abs(p['heights'][k] - heights[0]) / 512)
    b = {'points': [[round(x, 3), round(z, 3)] for x, z in pts], 'heights': [round(h, 1) for h in heights],
         'halfs': [round(h, 3) for h in halfs], 'from': frm, 'to': -1, 'raceShut': True}
    if hidden: b['hidden'] = hidden
    if floor: b['floor'] = True
    p['branches'] = [q for q in p.get('branches', []) if q['to'] != -1] + [b]
    grade = max(abs(heights[i + 1] - heights[i]) / (512 * math.dist(pts[i], pts[i + 1])) for i in range(len(pts) - 1))
    print(f'  {len(pts)} points from lap point {frm} {lap[frm]}, steepest {grade:.3f}, to {pts[-1]} at {heights[-1]}')

# ---- the platform's
p = load('elevator_track_plan.json')
OX, OZ = p['originCellX'], p['originCellZ']
X, HALF, FLOOR = 476.3, 2.2, 4028.0
zs = [492.9 - 0.5 * i for i in range(13)]                      # to z 486.9: the doors' wall is at 487.04
spur(p, [(X - OX, z - OZ) for z in zs], [FLOOR] * len(zs), [HALF] * len(zs), floor=True)
save('elevator_track_plan.json', p)

# ---- the Wannies'
p = load('wannies_track_plan.json')
OX, OZ = p['originCellX'], p['originCellZ']
ROAD, TOP, EDGE = 558.5, 492.5, 563.25                         # the straight's middle, the mouth's, the straight's east edge
QUAY, GROUND, FOOT = 486.0, 2600.0, 555.9                      # the way under the road, the quay there, the spur's last point
R, PHI, OUT = 4.5, math.radians(40), 6.0                       # the turn: its radius, the swing out before it, the straight before that
r1 = (QUAY - TOP + R * (1 + math.cos(PHI))) / (1 - math.cos(PHI))
line = [(ROAD, TOP), (ROAD + OUT, TOP)]
x, z = line[-1]
def arc(cx, cz, r, a0, a1):
    n = max(2, int(abs(a1 - a0) * r / 0.05))
    return [(cx + r * math.cos(a0 + (a1 - a0) * i / n), cz + r * math.sin(a0 + (a1 - a0) * i / n)) for i in range(1, n + 1)]
line += arc(x, z + r1, r1, -math.pi / 2, -math.pi / 2 + PHI)   # right, towards the south
x, z = line[-1]
cx, cz = x + R * math.sin(PHI), z - R * math.cos(PHI)
line += arc(cx, cz, R, math.atan2(z - cz, x - cx), math.atan2(z - cz, x - cx) - math.pi - PHI)   # and left, all the way round to the west
assert abs(line[-1][1] - QUAY) < 0.01, line[-1]
line.append((FOOT, QUAY))
pts, acc = [line[0]], 0.0
for a, b in zip(line, line[1:]):
    d = math.dist(a, b)
    while acc + d >= 0.5:
        f = (0.5 - acc) / d
        a = (a[0] + (b[0] - a[0]) * f, a[1] + (b[1] - a[1]) * f)
        d = math.dist(a, b); pts.append(a); acc = 0.0
    acc += d
if math.dist(pts[-1], line[-1]) > 0.2: pts.append(line[-1])
s = [0.0]
for a, b in zip(pts, pts[1:]): s.append(s[-1] + math.dist(a, b))
lap_y = p['heights'][min(range(len(p['points'])), key=lambda k: math.dist(p['points'][k], (ROAD - OX, TOP - OZ)) + abs(p['heights'][k] - 4622) / 512)]
leave = next(i for i, q in enumerate(pts) if q[0] > EDGE + 0.5)
flat = len(pts) - 1 - 3                                        # (its last cell and a half level on the quay)
L, BLEND = s[flat] - s[leave], 3.0
hs = []
for i in range(len(pts)):
    if i <= leave: hs.append(lap_y - 6); continue
    if i >= flat: hs.append(GROUND + 10); continue
    u, g = s[i] - s[leave], 1.0 / (L - BLEND)
    e = g * u * u / (2 * BLEND) if u < BLEND else 1 - g * (L - u) ** 2 / (2 * BLEND) if u > L - BLEND else g * (u - BLEND / 2)
    hs.append(lap_y - 6 + (GROUND + 10 - lap_y + 6) * e)
under = [h for q, h in zip(pts, hs) if q[0] < EDGE and abs(q[1] - QUAY) < 0.3 and q[0] > ROAD - 4.75]
halfs = [3.5 if i <= leave + 4 else max(3.0, 3.5 - 0.1 * (i - leave - 4)) for i in range(len(pts))]
hidden = max(i for i, q in enumerate(pts) if q[0] < EDGE - 1.25 and i < leave)
print(f'  {s[-1]:.1f} cells, leaves the road at {leave}, under it from {max(under):.0f} down to {min(under):.0f} (the road\'s underside {lap_y - 200:.0f})')
spur(p, [(a - OX, b - OZ) for a, b in pts], hs, halfs, hidden=[[0, hidden]])
save('wannies_track_plan.json', p)
