# How much of a race is a race (2026-12-10, the user: "We've had a lot of complaints that the racing isn't actually fun"). The test pilot
# races each track at several paces -- 100 % of the racing line's speed (a perfect lap), 90 % (a good player), 80 % (an ordinary one) --
# with the engine's racewatch on: every car's gap to Twinsen's twice a second, and what holds each. From that and the log's own lines:
# how close the cars race, how often places change, how much of the race Twinsen drives alone with nothing happening, what the items do
# and how long a hit costs.
#   python fun.py files [keys...]            each track's race file (stress.py's base car, the track's opponents and power-ups, 3 laps)
#   python fun.py run <variant> [keys...]    the races: FUN_PACES (default 100,90,80) x RUNS seeds, PAR at a time, with FUN_ENG
#   python fun.py report <variant>...        per track and pace, and overall; <variant>/fun.json
#   python fun.py compare <a> <b>            the overall figures side by side, as a markdown table
# FUN_ROOT: the folder of runs (<root>/<key>/base.txt, <root>/<variant>/<key>/<tag>/run.log); FUN_GAME: the built game; FUN_ENG, FUN_SR:
# the engine and ScriptRoundTrip. FUN_EXTRA: lines added to every race file of the run (a switch tried: "drift_boost=0").
import json, os, re, subprocess, sys, statistics, concurrent.futures as cf
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from stress import TRACKS, car_keys
import items

ROOT = os.environ.get('FUN_ROOT', 'E:/dump/TEMP/dec10/racefun/bench')
GAME = os.environ.get('FUN_GAME', 'E:/dump/TEMP/dec10/racefun/build/game')
ENG = os.environ.get('FUN_ENG', 'E:/dump/TEMP/wt/racefun/native/lba2-classic-community/out/build/windows_ucrt64_static/SOURCES/lba2cc.exe')
SR = os.environ.get('FUN_SR', 'E:/dump/TEMP/wt/racefun/tools/ScriptRoundTrip/bin/Release/net10.0/ScriptRoundTrip.exe')
RUNS = int(os.environ.get('RUNS', '2'))
PACES = [int(x) for x in os.environ.get('FUN_PACES', '100,90,80').split(',')]
EXTRA = os.environ.get('FUN_EXTRA', '').replace(';', '\n')
NEAR_S = 1.5      # a car within this many seconds of Twinsen's: he is racing someone
ALONE_S = 3.0     # none within this: he drives alone

def files(keys):
    t = json.load(open(GAME + '/RACETRACK.JSON', encoding='utf-8'))
    tracks = {}
    for x in [t] + (t.get('Others') or []):
        tracks.setdefault(x['Island'], x)
        if x.get('Twin'): tracks[x['Island'] + '#twin'] = x['Twin']
    for key, name, ile, env in TRACKS:
        if keys and key not in keys: continue
        if name not in tracks: continue
        d = f'{ROOT}/{key}'
        os.makedirs(d, exist_ok=True)
        subprocess.run([SR, 'racecarfile', GAME, d + '/race.txt'], env=dict(os.environ, RT_RACE=ile, **env), capture_output=True, text=True)
        if not os.path.exists(d + '/race.txt'): print(f'{key:12} no race file'); continue
        text = open(d + '/race.txt', encoding='utf-8').read()
        sprint = re.search(r'^sprint=1', text, re.M) is not None
        laps = 1 if sprint else int((re.findall(r'^race_laps=(\d+)', text, re.M) or [3])[0])
        extra = '' if sprint or re.search(r'^race_laps=', text, re.M) else 'race_laps=3\n'
        open(d + '/base.txt', 'w', encoding='utf-8').write(text + car_keys() + 'start_in_car=1\nqualifying=0\n' + extra)
        scene = tracks[name + '#twin' if key == 'citabau' else name]['StartScene']
        opp = len(re.findall(r'^opponent\d*_path=', text, re.M))
        json.dump({'key': key, 'scene': scene, 'sprint': sprint, 'laps': laps, 'mushrooms': len(re.findall(r'^mushroom=', text, re.M)), 'opponents': opp},
                  open(d + '/track.json', 'w'))
        print(f'{key:12} scene {scene:4} laps {laps} opponents {opp} mushrooms {len(re.findall(r"^mushroom=", text, re.M))}')

def run_one(job):
    v, key, pace, seed = job
    d = f'{ROOT}/{key}'
    t = json.load(open(d + '/track.json'))
    tag = f'p{pace}s{seed}'
    run = f'{ROOT}/{v}/{key}/{tag}'
    os.makedirs(run + '/user', exist_ok=True)
    car = f'{run}/car.txt'
    open(car, 'w', encoding='utf-8').write(open(d + '/base.txt', encoding='utf-8').read() + f'qualifying_seed={seed}\n' + (EXTRA + '\n' if EXTRA else ''))
    ticks = int((t['laps'] * items.PLANNED[key] * 100.0 / pace * 1.7 + 30) / 0.02)
    cmd = [ENG, '--headless', '--no-audio', '--game-dir', GAME, '--user-dir', run + '/user', '--no-autosave', '--resolution', '640x480',
           '--fixed-dt', '20', '--exec-at', '4', 'skipmodals 1', '--exec-at', '6', f"cube {t['scene']}", '--exec-at', '88', 'racewatch 1',
           '--exec-at', '90', f'autodrive 1 5 0 {pace}', '--tick', str(ticks), '--exit']
    with open(run + '/run.log', 'w', encoding='utf-8', errors='replace') as log:
        try: code = subprocess.run(cmd, env=dict(os.environ, LBA2_RACETRACK_FILE=car), stdout=log, stderr=subprocess.STDOUT, timeout=1800).returncode
        except subprocess.TimeoutExpired: code = -99
    s = read(run, t)
    s.update(variant=v, key=key, pace=pace, seed=seed, exit=code)
    json.dump(s, open(run + '/fun.json', 'w'))
    return s

def run(v, keys):
    keys = [k for k in keys if os.path.exists(f'{ROOT}/{k}/track.json')]
    jobs = [(v, k, p, s) for p in PACES for s in range(1, RUNS + 1) for k in keys]
    with cf.ThreadPoolExecutor(int(os.environ.get('PAR', '6'))) as ex:
        for s in ex.map(run_one, jobs):
            print(f"{s['variant']:8} {s['key']:12} pace {s['pace']:3} seed {s['seed']} exit {s['exit']} {'END' if s['finished'] else 'NO END'} place {s['place']} of {s['cars']} "
                  f"alone {s['alone']:.2f} near {s['near']:.2f} tw moves {s['tw_moves']} hits {s['tw_hit']}/{s['op_hit']} rescues {s['rescues']}", flush=True)

WATCH = re.compile(r'watch t ([\d.]+) Twinsen v (-?\d+) item (-?\d+) \[(\w*)\] finished (\d+) \|(.*)$')
CAR = re.compile(r' (\d+) ([+-][\d.]+) (-?\d+) \[(\w*)\]')

def read(run, t):
    # (items.py's places wants the track's race file beside the runs, for its racecars trace: none here -- the watch lines have the order)
    beside = os.path.dirname(run) + '/race.txt'
    if not os.path.exists(beside): open(beside, 'w').close()
    s = items.read(run, t)
    info = [l[len('[INFO] [racemod] '):] for l in items.lines_of(run) if l.startswith('[INFO] [racemod] ')]
    samples = []
    for l in info:
        m = WATCH.match(l)
        if not m or int(m.group(5)): continue
        cars = {int(a): (float(b), int(c), d) for a, b, c, d in CAR.findall(m.group(6)) if 'F' not in d}
        samples.append((float(m.group(1)), int(m.group(2)), int(m.group(3)), m.group(4), cars))
    s['samples'] = len(samples)
    for k in ['alone', 'near', 'dead', 'lead', 'spread', 'nearest', 'tw_stop_s', 'hit_cost_s', 'max_lead', 'max_behind', 'swaps_min', 'first_third_place', 'drift_s', 'boost_s']: s[k] = 0
    s['tw_moves'] = 0
    if len(samples) < 4: return s
    n = len(samples)
    alone = near = dead = lead = 0
    spread, nearest, places = [], [], []
    swaps = moves = 0
    prev = None
    for (tt, v, item, flags, cars) in samples:
        gaps = sorted(cars.values(), key=lambda c: c[0])
        g = [c[0] for c in gaps]
        if not g: continue
        nr = min(abs(x) for x in g)
        nearest.append(nr)
        alone += nr > ALONE_S
        near += nr <= NEAR_S
        # nothing happening: alone, nothing holding or lifting the car, nothing in the box
        dead += nr > ALONE_S and not flags and item < 0
        place = 1 + sum(1 for x in g if x > 0)
        places.append(place)
        lead += place == 1
        spread.append(max(g + [0]) - min(g + [0]))
        order = {**{k: c[0] for k, c in cars.items()}, -1: 0.0}
        if prev:
            common = [c for c in order if c in prev]
            for i in range(len(common)):
                for j in range(i + 1, len(common)):
                    a, b = common[i], common[j]
                    if (order[a] - order[b]) * (prev[a] - prev[b]) < 0:
                        swaps += 1
                        if -1 in (a, b): moves += 1
        prev = order
    race_s = samples[-1][0] - samples[0][0]
    s.update(alone=alone / n, near=near / n, dead=dead / n, lead=lead / n, spread=statistics.mean(spread), nearest=statistics.median(nearest),
             swaps_min=swaps / (race_s / 60) if race_s > 0 else 0, tw_moves=moves, race_watch_s=race_s,
             max_lead=max([-min(c[0] for c in sm[4].values()) for sm in samples if sm[4]] + [0]),
             max_behind=max([max(c[0] for c in sm[4].values()) for sm in samples if sm[4]] + [0]),
             first_third_place=places[len(places) // 3] if places else 0, places_seen=sorted(set(places)))
    # what a hit costs: from each stop or spin (H or S coming on) until the car is back at 80 % of the speed it had
    costs, stopped = [], 0
    i = 1
    while i < n:
        was, now = samples[i - 1][3], samples[i][3]
        if any(c in now and c not in was for c in 'HS'):
            v0 = max(samples[i - 1][1], 1)
            j = i
            while j < n and samples[j][1] < 0.8 * v0: j += 1
            costs.append(samples[min(j, n - 1)][0] - samples[i][0] + 0.5)
            i = max(j, i + 1)
        else: i += 1
    s['tw_stops'] = len(costs)
    s['hit_cost_s'] = statistics.mean(costs) if costs else 0
    s['tw_stop_s'] = sum(costs)
    s['stop_share'] = sum(costs) / race_s if race_s > 0 else 0
    s['drift_s'] = sum(0.5 for sm in samples if 'L' in sm[3])
    s['boost_s'] = sum(0.5 for sm in samples if 'B' in sm[3] or 'J' in sm[3])
    s['draft_s'] = sum(0.5 for sm in samples if 'D' in sm[3])
    # the new mechanics' own lines
    s['mini_turbos'] = sum(1 for l in info if l.startswith('mini-turbo'))
    s['start_boosts'] = sum(1 for l in info if l.startswith('start boost'))
    s['spins'] = sum(1 for l in info if 'spun' in l)
    return s

METRICS = [('finished', 'races finished', 2), ('place', "Twinsen's place at the finish", 2), ('lead', 'share of the race he leads', 2),
           ('near', f'share with a car within {NEAR_S} s', 2), ('alone', f'share with no car within {ALONE_S} s', 2),
           ('dead', 'share alone with nothing happening', 2), ('nearest', 'median gap to the nearest car (s)', 2),
           ('spread', 'first to last (s), mean', 1), ('max_lead', 'his biggest lead over the last car (s)', 1), ('max_behind', 'furthest behind the leader (s)', 1),
           ('swaps_min', 'places changed a minute (all cars)', 2), ('tw_moves', "Twinsen's place changes a race", 1),
           ('tw_take', "Twinsen's pickups a race", 1), ('tw_use', "Twinsen's items used a race", 1), ('op_take', "the opponents' pickups a race (all)", 1),
           ('tw_hit', 'item hits on Twinsen a race', 2), ('op_hit', 'item hits on the opponents a race (all)', 2),
           ('tw_stops', 'times his car is stopped or spun a race', 2), ('hit_cost_s', 'seconds a stop costs (to 80 % of his speed)', 2),
           ('stop_share', 'share of the race spent stopped', 3), ('boost_s', 'seconds boosted a race', 1), ('draft_s', 'seconds in a slipstream a race', 1),
           ('drift_s', 'seconds sliding a race', 1), ('mini_turbos', 'mini-turbos a race', 1), ('start_boosts', 'start boosts a race', 2), ('rescues', 'rescues a race', 2)]

def gather(v):
    rows = {}
    for key, *_ in TRACKS:
        d = f'{ROOT}/{v}/{key}'
        if not os.path.isdir(d): continue
        t = json.load(open(f'{ROOT}/{key}/track.json'))
        for tag in sorted(os.listdir(d)):
            m = re.match(r'p(\d+)s(\d+)$', tag)
            if not m or not os.path.exists(f'{d}/{tag}/fun.json'): continue   # (a race still running has none)
            r = read(f'{d}/{tag}', t)
            r['finished'] = 1 if r['finished'] else 0
            rows.setdefault((key, int(m.group(1))), []).append(r)
    return rows

def mean(xs):
    xs = [x for x in xs if x is not None]
    return sum(xs) / len(xs) if xs else None

def report(variants):
    for v in variants:
        rows = gather(v)
        out = {}
        print(f"{v}: {'track':12} {'pace':>4} {'runs':>4} {'end':>3} {'place':>5} {'lead':>5} {'near':>5} {'alone':>5} {'dead':>5} {'gap':>5} {'spread':>6} {'swaps':>5} {'moves':>5} {'take':>4} {'ophit':>5} {'twhit':>5} {'stops':>5} {'cost':>5} {'resc':>4}")
        f = lambda x, w=5, p=2: f'{x:{w}.{p}f}' if x is not None else ' ' * (w - 1) + '-'
        for (key, pace), runs in sorted(rows.items(), key=lambda kv: (kv[0][1], kv[0][0])):
            r = {m: mean(x.get(m) for x in runs) for m, _, _ in METRICS}
            r['runs'] = len(runs)
            out[f'{key}/{pace}'] = r
            print(f"{v}: {key:12} {pace:4} {len(runs):4} {f(r['finished'], 3, 1)} {f(r['place'])} {f(r['lead'])} {f(r['near'])} {f(r['alone'])} {f(r['dead'])} {f(r['nearest'])} {f(r['spread'], 6, 1)} "
                  f"{f(r['swaps_min'])} {f(r['tw_moves'], 5, 1)} {f(r['tw_take'], 4, 1)} {f(r['op_hit'])} {f(r['tw_hit'])} {f(r['tw_stops'])} {f(r['hit_cost_s'])} {f(r['rescues'], 4, 1)}")
        for pace in sorted({p for _, p in rows}, reverse=True):
            agg = {m: mean(out[k][m] for k in out if k.endswith(f'/{pace}')) for m, _, _ in METRICS}
            out[f'ALL/{pace}'] = agg
            print(f"{v}: {'ALL':12} {pace:4} " + ' '.join(f'{m} {x:.2f}' for m, x in agg.items() if x is not None))
        json.dump(out, open(f'{ROOT}/{v}/fun.json', 'w'), indent=1)

def compare(variants):
    data = {v: json.load(open(f'{ROOT}/{v}/fun.json')) for v in variants}
    paces = sorted({int(k.split('/')[1]) for k in data[variants[0]] if k.startswith('ALL/')}, reverse=True)
    for pace in paces:
        print(f'\n**The pilot at {pace} % of the racing line\'s speed** (mean of the tracks):\n')
        print('| | ' + ' | '.join(variants) + ' |')
        print('|---|' + '---|' * len(variants))
        for m, title, p in METRICS:
            cells = [data[v].get(f'ALL/{pace}', {}).get(m) for v in variants]
            print(f'| {title} | ' + ' | '.join('-' if x is None else f'{x:.{p}f}' for x in cells) + ' |')

if __name__ == '__main__':
    what = sys.argv[1]
    if what == 'files': files(sys.argv[2:])
    elif what == 'run': run(sys.argv[2], sys.argv[3:] or [t[0] for t in TRACKS])
    elif what == 'report': report(sys.argv[2:])
    elif what == 'compare': compare(sys.argv[2:])
