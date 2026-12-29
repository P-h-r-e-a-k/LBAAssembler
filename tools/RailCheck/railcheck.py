"""Looks for holes in the race cars' rail: places on a track's raised road where a car driven straight on leaves it with nothing
letting it go. Uses the engine's own functions, taken out of RACEMOD.CPP and built with g++ (MSYS2's, C:/msys64/ucrt64/bin).

    python railcheck.py <folder with the race files> [step] [RACEMOD.CPP]

The folder: a player's (User/Players/<name>, its STORY_TRACK*.TXT) or a build's car folder (racecar_track*.txt). step: how far the car
goes in a frame, 250 unless given (130 km/h at 60 frames a second is 370). Found by it, 2026-12-29: the Emerald Moon's pit lane, whose
inner edge had no rail for as far as the spur down to the crater is wide.

A count of 1 to 5 at a segment on or by the ground is the road's end there, or a slope steeper than the step; tens and hundreds, a hole.
"""
import glob, os, re, subprocess, sys, tempfile
from concurrent.futures import ThreadPoolExecutor

HERE = os.path.dirname(os.path.abspath(__file__))
GPP = r'C:\msys64\ucrt64\bin\g++.exe'
DEFINES = ('RAISED_BANK_UNITS', 'RAISED_BUCKET', 'RAISED_STEP', 'RAISED_LEVEL', 'RAISED_PAD', 'RAISED_INSET', 'RAISED_SIGHT', 'RAISED_OWN',
           'RAISED_GROUNDED', 'RAISED_BESIDE')
BEFORE = ('static int LapPoints(', 'static int BranchOf(', 'static int LapApart(', 'static int RaisedApart(', 'static int RaisedOpenEnd(',
          'static int RaisedBeside(', 'static int OnStrip(')
AFTER = ('static void RaisedWalk(', 'static int RaisedNext(', 'static int RaisedAt(', 'static int RailOpenAt(', 'static int RaisedPastEnd(',
         'static int OnSomeDeck(', 'static int RaisedHolds(', 'static double RailBounds(', 'static int BesideBranchEnd(', 'void RaceMod_Rail(')


def extract(path):
    src = open(path, encoding='utf-8').read()

    def body(sig):
        i = src.index(sig)
        while True:
            b, s = src.find('{', i), src.find(';', i)
            if b != -1 and (s == -1 or b < s):
                break
            i = src.index(sig, i + 1)   # (a declaration)
        depth, k = 0, b
        while True:
            depth += {'{': 1, '}': -1}.get(src[k], 0)
            if not depth:
                return src[i:k + 1] + '\n'
            k += 1

    out = [re.search(r'^#define ' + d + r' .*$', src, re.M).group(0) + '\n' for d in DEFINES]
    out += [body(s) for s in BEFORE]
    i = src.index('typedef struct {\n    double Wx, Wz;')
    out.append(src[i:src.index('T_RAISED_WALK;', i) + len('T_RAISED_WALK;')] + '\nstatic int s_lapOnly = 0;\n')
    return ''.join(out + [body(s) for s in AFTER])


def main():
    folder, step = sys.argv[1], sys.argv[2] if len(sys.argv) > 2 else '250'
    engine = sys.argv[3] if len(sys.argv) > 3 else os.path.join(HERE, '../../native/lba2-classic-community/SOURCES/RACEMOD.CPP')
    work = tempfile.mkdtemp(prefix='railcheck')
    open(os.path.join(work, 'rail.inc'), 'w', encoding='utf-8').write(extract(engine))
    exe = os.path.join(work, 'railcheck.exe')
    env = dict(os.environ, PATH=os.path.dirname(GPP) + os.pathsep + os.environ['PATH'])
    subprocess.run([GPP, '-O2', '-std=c++17', '-DSTEP=' + step, '-I', work, '-o', exe, os.path.join(HERE, 'railcheck.cpp')], check=True, env=env)
    files = glob.glob(os.path.join(folder, 'STORY_TRACK*.TXT')) or [f for f in glob.glob(os.path.join(folder, 'racecar_track*.txt')) if 'drive' not in f]
    tracks, seen = [], set()
    for f in sorted(files, key=lambda f: int(re.findall(r'\d+', os.path.basename(f))[0])):
        kv = [l.strip().split('=', 1) for l in open(f, encoding='latin-1') if '=' in l]
        raised = [v for k, v in kv if k == 'raised']
        args = []
        for k, v in kv:
            if k == 'raised_lap': args += ['lap', v]
            elif k == 'raised_branch': args += ['branch'] + v.split()[:4]
            elif k == 'rail_open': args += ['open'] + v.split()
        if not raised or (raised[0], tuple(args)) in seen: continue
        seen.add((raised[0], tuple(args)))
        tracks.append((os.path.basename(f), raised[0], args, sum(1 for l in open(raised[0]) if l.strip())))
    # (a track in pieces, side by side)
    jobs = [(t, a) for t in tracks for a in range(0, t[3], 150)]

    def run(job):
        (name, raised, args, _), a = job
        out = subprocess.run([exe, name, raised] + args, env=dict(env, FROM=str(a), TO=str(a + 150)), capture_output=True, text=True).stdout.splitlines()
        return name, int(out[0].split()[1]), [l.split(' ', 2) for l in out[1:]]
    tries, off = {}, {}
    with ThreadPoolExecutor(max(1, (os.cpu_count() or 4) - 4)) as ex:
        for name, n, holes in ex.map(run, jobs):
            tries[name] = tries.get(name, 0) + n
            for seg, count, eg in holes:
                h = off.setdefault(name, {}).setdefault(int(seg), [0, eg]); h[0] += int(count)
    bad = 0
    for name, _, _, points in tracks:
        o = off.get(name, {}); bad += sum(h[0] > 5 for h in o.values())
        print(f"{name}: {points} points, {tries[name]} drives, {sum(h[0] for h in o.values())} off the road")
        for seg in sorted(o): print(f"   segment {seg}: {o[seg][0]}, {o[seg][1]}")
    print('no holes' if not bad else f'{bad} segment(s) to look at')


main()
