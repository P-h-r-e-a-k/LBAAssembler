// A race car's rail tried on a track's raised road, with the engine's own functions: rail.inc, which railcheck.py takes out of
// RACEMOD.CPP. From every segment, across all the rail allows, a car is driven straight on in 32 directions; where it is then on no road,
// the rail let it off. Jumps, open ends and rail_open= are left out, and the ground counts as far below everywhere.
#include <cstdio>
#include <cstdlib>
#include <cmath>
#include <cstring>
#include <map>
#include <vector>
#include <string>
typedef int S32; typedef unsigned U32;
#define RACE_RAIL_OPEN_CORNERS 32
#define C_BUGGY 13
#define CUBE_EXTERIEUR 1
typedef struct { double X, Z, Y, Half, Bank; S32 StripLo, StripHi, Under; } T_RACE_RAISED;
typedef struct { double Y0, Y1; int N; double X[RACE_RAIL_OPEN_CORNERS], Z[RACE_RAIL_OPEN_CORNERS]; } T_RACE_RAIL_OPEN;
typedef struct { int First, Last, From, To, Shut; } T_RACE_BRANCH;
static T_RACE_RAISED *s_raised; static int s_nbRaised, s_raisedLoop, s_nbLap; static T_RACE_BRANCH s_branches[8]; static int s_nbBranches, s_branchShut;
static T_RACE_RAIL_OPEN s_railOpen[8]; static int s_nbRailOpen;
static int s_rbX0, s_rbZ0, s_rbW, s_rbH, s_rbExtra, *s_rbStart, *s_rbItem; static int s_onlyNear = -1; static S32 s_raisedStep = 700;
static int CubeMode = 1, Comportement = 13, CurrentCubeX = 0, CurrentCubeY = 0, s_flying = -1, s_arcOn = -1, s_nbRoadWalls = 0, s_railHeld = 0, s_railTouch, s_railSeg, s_railWhy, s_railLetGo;
static double s_railLat, s_railLo, s_railHi;
#ifndef M_PI
#define M_PI 3.14159265358979323846
#endif
#define RACE_PI M_PI
#define RAIL_NOTE(n) (s_railWhy = (n))
static S32 CalculAltitudeTerrain(S32, S32, S32) { return -20000; }
static void FootDeckWall(S32, S32, S32, S32 *, S32 *) {}
static void LoopFootHold(S32, S32, S32, S32 *, S32 *) {}
static void RoadWallRail(S32, S32 *, S32 *) {}
static void RailLetGo(double, S32, double) { s_railLetGo = 1; }
#include "rail.inc"
#ifndef STEP
#define STEP 370
#endif
int main(int c, char **v) {
    // railcheck <name> <raised file> [lap n] [branch f l from to shut]... [open y0 y1 x z ...]...
    FILE *f = fopen(v[2], "r"); std::vector<T_RACE_RAISED> r; char l[256];
    while (f && fgets(l, 256, f)) { int a[8] = {0}; if (sscanf(l, "%d %d %d %d %d %d %d %d", a, a+1, a+2, a+3, a+4, a+5, a+6, a+7) < 4) continue;
        T_RACE_RAISED p; p.X = a[0]; p.Z = a[1]; p.Y = a[2]; p.Half = a[3]; p.Bank = a[4]; p.StripLo = a[5]; p.StripHi = a[6]; p.Under = a[7]; r.push_back(p); }
    if (r.size() < 2) { printf("%s: no road\n", v[1]); return 1; }
    s_raised = r.data(); s_nbRaised = (int)r.size(); int first = 0;
    for (int i = 3; i < c;) {
        if (!strcmp(v[i], "lap")) { s_nbLap = atoi(v[i+1]); i += 2; }
        else if (!strcmp(v[i], "branch")) { T_RACE_BRANCH b; b.First = atoi(v[i+1]); b.Last = atoi(v[i+2]); b.From = atoi(v[i+3]); b.To = atoi(v[i+4]); b.Shut = 0; s_branches[s_nbBranches++] = b; i += 5; }
        else if (!strcmp(v[i], "open")) { T_RACE_RAIL_OPEN o; o.Y0 = atof(v[i+1]); o.Y1 = atof(v[i+2]); o.N = 0; i += 3; while (i + 1 < c && (v[i][0] == '-' || (v[i][0] >= '0' && v[i][0] <= '9'))) { o.X[o.N] = atof(v[i]); o.Z[o.N++] = atof(v[i+1]); i += 2; } s_railOpen[s_nbRailOpen++] = o; }
        else i++;
    }
    const int lap = LapPoints();
    // (a loop: the lap's own ends, as LoadRaised and raised_lap= have it)
    s_raisedLoop = lap > 3 && r[0].X == r[lap-1].X && r[0].Z == r[lap-1].Z && r[0].Y == r[lap-1].Y;
    int x0 = 1<<30, z0 = 1<<30, x1 = -(1<<30), z1 = -(1<<30), widest = 0;
    for (auto &p : r) { int bx = (int)floor(p.X/2048), bz = (int)floor(p.Z/2048); if (bx<x0) x0=bx; if (bx>x1) x1=bx; if (bz<z0) z0=bz; if (bz>z1) z1=bz;
        if (p.Half > widest) widest = (int)p.Half; if (p.StripHi > p.StripLo) { if (abs(p.StripLo) > widest) widest = abs(p.StripLo); if (abs(p.StripHi) > widest) widest = abs(p.StripHi); } }
    s_rbX0=x0; s_rbZ0=z0; s_rbW=x1-x0+1; s_rbH=z1-z0+1; s_rbExtra=widest/2048;
    s_rbStart=(int*)calloc(s_rbW*s_rbH+1,4); s_rbItem=(int*)malloc(r.size()*4);
    #define B(p) (((int)floor((p).Z/2048)-z0)*s_rbW+(int)floor((p).X/2048)-x0)
    for (auto &p : r) s_rbStart[B(p)+1]++; for (int b=0;b<s_rbW*s_rbH;b++) s_rbStart[b+1]+=s_rbStart[b];
    { std::vector<int> fill(s_rbW*s_rbH); for (int i=0;i<s_nbRaised;i++) { int b=B(r[i]); s_rbItem[s_rbStart[b]+fill[b]++]=i; } }
    const int from = getenv("FROM") ? atoi(getenv("FROM")) : 0, to = getenv("TO") ? atoi(getenv("TO")) : 1<<30;
    long tries = 0; std::map<int, int> at; std::map<int, std::string> eg;
    for (int i = from; i < s_nbRaised - 1 && i < to; i++) {
        const T_RACE_RAISED *a = &r[i], *e = a + 1; if (a->Half <= 0 || e->Half <= 0) continue; if (i == lap - 1) continue;
        const double sx = e->X-a->X, sz = e->Z-a->Z, len = sqrt(sx*sx+sz*sz); if (len <= 0) continue;
        double lo, hi, slo, shi; RailBounds(a, e, 0.5, &lo, &hi, &slo, &shi);
        std::vector<double> lats; for (int k = 0; k <= 6; k++) lats.push_back(lo + (hi-lo)*k/6); if (shi > slo) for (int k = 0; k <= 4; k++) lats.push_back(slo + (shi-slo)*k/4);
        for (double lat : lats) for (int h = 0; h < 32; h++) {
            const double an = h*2*M_PI/32, ux = cos(an), uz = sin(an);
            S32 x = (S32)floor(a->X+sx*.5 - sz/len*lat+.5), z = (S32)floor(a->Z+sz*.5 + sx/len*lat+.5), y, seg; double la, t;
            // (its own level there, not another's over or under it)
            const S32 y0 = (S32)floor(a->Y+(e->Y-a->Y)*.5 + lat*(a->Bank+e->Bank)*.5/RAISED_BANK_UNITS+.5);
            if (!RaisedAt(x, z, y0, RAISED_PAD, &y, &seg, &la, &t) || abs(y-y0) > 300) continue;
            tries++;
            for (int k = 0; k < 14; k++) {
                S32 nx = x+(S32)floor(ux*STEP+.5), nz = z+(S32)floor(uz*STEP+.5), ny; s_railLetGo = 0;
                RaceMod_Rail(x, y, z, &nx, &nz);
                if (s_railLetGo) break;
                if (s_railWhy == 2 && RaisedPastEnd(nx, nz, y)) break;
                if (nx == x && nz == z) break;
                if (!RaisedAt(nx, nz, y, RAISED_PAD, &ny, &seg, &la, &t) || ny < y-600) {
                    char s[300]; snprintf(s, 300, "from (%d,%d,%d) way %d to (%d,%d): the rail said %d at segment %d, %.0f across", x, y, z, h*128, nx, nz, s_railWhy, s_railSeg, s_railLat);
                    at[s_railSeg]++; if (!eg.count(s_railSeg)) eg[s_railSeg] = s; break;
                }
                x = nx; z = nz; y = ny;
            }
        }
    }
    // (one line a segment, for railcheck.py: the count and an example)
    printf("tries %ld\n", tries);
    for (auto &p : at) printf("%d %d %s\n", p.first, p.second, eg[p.first].c_str());
}
