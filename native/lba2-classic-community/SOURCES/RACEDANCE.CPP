// RACEDANCE.CPP -- the secret ballroom's dancing couples (LBA Assembler's BallroomRoom, Celebration Island's scene 405).
//
// The game folder's BALLROOM.TXT (written by LBA Assembler with the ballroom's scene) says where the dance floor's line of dance runs and
// which actors dance together:
//   dance_line=<scene> <mx> <mz> <halfx> <halfz> <corner> <pace> <turn ms> <hold> <floor y> [<beat ms>]
//       the line of dance: a rounded oblong round (mx, mz), its straight sides halfx and halfz out, its corners of radius <corner>; every
//       couple carried round it anticlockwise as seen from above (north up: down the west side, along the south, up the east, back along
//       the north -- the ballroom's line of dance) at <pace> units a second, turning clockwise about its own middle once every <turn ms>
//       (the waltz's natural turn); <hold> each partner's distance from the middle when the couple has none of its own; <floor y> the
//       dancers' feet; <beat ms> the music's beat (400 if not given)
//   dance_couple=<scene> <leader actor> <follower actor> <start 0-999> [<hold> [<turn ms> [<spot x> <spot z>]]]
//       a couple: its two actors, where along the line it starts (thousandths of the way round, and as far through its turn), each
//       partner's distance from the couple's middle, how often it turns (the line's if not given); a couple with a spot of its own turns
//       there, in the floor's middle, and doesn't go round the line
// Each couple keeps a dance clock of its own, and everything about it goes by that clock: its middle carried along the line, the couple
// turned about it, the two actors set either side of it facing each other -- and the two actors' animations (the steps, made by LBA
// Assembler against just that going and turning, a key every <turn ms> / the animation's keys) set to the clock's key and the time into
// it each frame. So the feet LBA Assembler sets down on the floor stay where they were set down, however the couple goes and turns. A
// couple slows to a stop short of Twinsen standing in its way (or near its spot), and short of the couple ahead stopped for him: its clock
// slowing with it, then -- the step under way finished, at the beat's end, both feet down -- standing still in its hold, and going on
// once the way is clear.
#include <math.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include "C_EXTERN.H"
#include "COMMON.H"
#include "DIRECTORIES.H"
#include "RACEDANCE.H"
#include <ANIM.H>
#include <ANIM/FRAME.H>
#include <SYSTEM/LOG.H>

#ifndef M_PI
#define M_PI 3.14159265358979323846
#endif

#define DANCE_MAX_COUPLES 24
#define DANCE_LINE_POINTS 160
// (how far ahead along the line a couple looks for Twinsen, how near the line he stops it; how near the couple ahead may come)
#define DANCE_LOOK 1400.0f
#define DANCE_CLEAR 650.0f
#define DANCE_GAP 1300.0f
// (a couple's clock never slower than this part of the music's -- slower still is stopping: the step finished at this rate, then still)
#define DANCE_SLOWEST 0.35f

typedef struct {
    S32 Scene, Leader, Follower, Hold, Start, TurnMs, Spot, Standing;
    float SpotX, SpotZ;
    // (where along the line, how fast it goes, its clock in ms -- one turn its period)
    float S, V, Phi;
} T_DANCE_COUPLE;

static struct {
    S32 Scene, TurnMs, Hold, FloorY, BeatMs;
    float MX, MZ, HX, HZ, R, Pace;
    S32 N;
    float X[DANCE_LINE_POINTS + 1], Z[DANCE_LINE_POINTS + 1], S[DANCE_LINE_POINTS + 1];
} s_line;
static T_DANCE_COUPLE s_couple[DANCE_MAX_COUPLES];
static S32 s_nbCouples = 0, s_hasLine = 0, s_fileTried = 0, s_lastScene = -1;

// The line of dance as a closed polyline, anticlockwise from the north-west corner's start (westward first), its lengths along it
static void BuildLine(void) {
    const float hx = s_line.HX - s_line.R, hz = s_line.HZ - s_line.R, r = s_line.R;
    // the four corners' middles and the angles their arcs run (direction (cos a, sin a) in (x, z): 0 east, pi/2 south)
    const float cx[4] = { -hx, -hx, hx, hx }, cz[4] = { -hz, hz, hz, -hz };
    const float a0[4] = { (float)(1.5 * M_PI), (float)M_PI, (float)(0.5 * M_PI), 0.0f };
    const int per = DANCE_LINE_POINTS / 4;
    int n = 0;
    for (int c = 0; c < 4; c++)
        for (int i = 0; i < per; i++) {
            // (each corner's arc, the straight side after it drawn by the next corner's first point)
            const float a = a0[c] - (float)(0.5 * M_PI) * i / (per - 1);
            s_line.X[n] = s_line.MX + cx[c] + r * cosf(a);
            s_line.Z[n] = s_line.MZ + cz[c] + r * sinf(a);
            n++;
        }
    s_line.N = n;
    s_line.S[0] = 0;
    for (int i = 0; i < n; i++) {
        const int j = (i + 1) % n;
        const float dx = s_line.X[j] - s_line.X[i], dz = s_line.Z[j] - s_line.Z[i];
        s_line.S[i + 1] = s_line.S[i] + sqrtf(dx * dx + dz * dz);
    }
}

static void LineAt(float s, float *x, float *z) {
    const float len = s_line.S[s_line.N];
    s = fmodf(s, len);
    if (s < 0) s += len;
    int i = 0;
    while (i < s_line.N - 1 && s_line.S[i + 1] <= s) i++;
    const int j = (i + 1) % s_line.N;
    const float seg = s_line.S[i + 1] - s_line.S[i], u = seg > 0 ? (s - s_line.S[i]) / seg : 0;
    *x = s_line.X[i] + (s_line.X[j] - s_line.X[i]) * u;
    *z = s_line.Z[i] + (s_line.Z[j] - s_line.Z[i]) * u;
}

// The line's heading at s: the angle of its way on, (cos h, sin h) in (x, z)
static float LineHeading(float s) {
    float x0, z0, x1, z1;
    LineAt(s - 40.0f, &x0, &z0);
    LineAt(s + 40.0f, &x1, &z1);
    return atan2f(z1 - z0, x1 - x0);
}

static S32 BetaToward(float dx, float dz) {
    S32 b = (S32)floor(atan2((double)dx, (double)dz) * (4096.0 / (2.0 * M_PI)) + 0.5);
    return b & 4095;
}

static void DanceFile(void) {
    if (s_fileTried) return;
    s_fileTried = 1;
    char path[ADELINE_MAX_PATH], line[256];
    GetResPath(path, ADELINE_MAX_PATH, "BALLROOM.TXT");
    FILE *f = fopen(path, "r");
    if (!f) return;
    while (fgets(line, sizeof(line), f)) {
        int sc, a, b, c, d, e, g, h, k, fl, bt;
        int got;
        if (!strncmp(line, "dance_line=", 11) &&
            (got = sscanf(line + 11, "%d %d %d %d %d %d %d %d %d %d %d", &sc, &a, &b, &c, &d, &e, &g, &h, &k, &fl, &bt)) >= 10 && c > 0 && d > 0 && e >= 0) {
            s_line.Scene = sc; s_line.MX = (float)a; s_line.MZ = (float)b; s_line.HX = (float)c; s_line.HZ = (float)d;
            s_line.R = (float)(e < c ? (e < d ? e : d) : (c < d ? c : d));
            s_line.Pace = (float)g; s_line.TurnMs = h > 0 ? h : 2400; s_line.Hold = k; s_line.FloorY = fl;
            s_line.BeatMs = got >= 11 && bt > 0 ? bt : 400;
            BuildLine();
            s_hasLine = 1;
            continue;
        }
        if (!strncmp(line, "dance_couple=", 13) && s_nbCouples < DANCE_MAX_COUPLES) {
            T_DANCE_COUPLE *cp = &s_couple[s_nbCouples];
            memset(cp, 0, sizeof(*cp));
            got = sscanf(line + 13, "%d %d %d %d %d %d %d %d", &sc, &a, &b, &c, &d, &e, &g, &h);
            if (got < 4) continue;
            cp->Scene = sc; cp->Leader = a; cp->Follower = b; cp->Start = c; cp->Hold = got >= 5 ? d : -1;
            cp->TurnMs = got >= 6 && e > 0 ? e : 0;
            if (got >= 8) { cp->Spot = 1; cp->SpotX = (float)g; cp->SpotZ = (float)h; }
            cp->S = -1.0f;
            s_nbCouples++;
        }
    }
    fclose(f);
    if (s_hasLine)
        Log_Info("[dance] BALLROOM.TXT: scene %d's line of dance round (%.0f, %.0f), %.0f by %.0f, corners %.0f, %.0f long; %d couples at %.0f a second, "
                 "a turn every %d ms, a beat %d ms",
                 (int)s_line.Scene, s_line.MX, s_line.MZ, s_line.HX, s_line.HZ, s_line.R, s_line.S[s_line.N], (int)s_nbCouples, s_line.Pace,
                 (int)s_line.TurnMs, (int)s_line.BeatMs);
}

// An actor's animation set to the couple's clock: its key (one turn the animation's keys, each turnMs / keys long) and the time into it,
// as though the engine had played it there itself
static void DanceKey(T_OBJET *o, float phi, S32 turnMs) {
    T_OBJ_3D *obj = &o->Obj;
    if (obj->NbFrames < 2 || turnMs <= 0) return;
    const float keyMs = (float)turnMs / (float)obj->NbFrames;
    float p = fmodf(phi, (float)turnMs);
    if (p < 0) p += (float)turnMs;
    U32 key = (U32)(p / keyMs);
    if (key >= obj->NbFrames) key = obj->NbFrames - 1;
    float into = p - (float)key * keyMs;
    if (into < 0) into = 0;
    if (obj->LastFrame != (S32)key || obj->LastOfsIsPtr) ObjectSetFrame(obj, key);
    obj->LastTimer = TimerRefHR - (U32)into;
    obj->NextTimer = obj->LastTimer + (U32)(keyMs + 0.5f);
    obj->Time = TimerRefHR;
    U32 t = (U32)(into / keyMs * 65536.0f);
    obj->Interpolator = t > 65535 ? 65535 : t;
    obj->Status = FLAG_CHANGE;
}

void RaceDance_Frame(void) {
    static S32 last = 0;
    const S32 now = TimerRefHR;
    float dt = (now - last) / 1000.0f;
    last = now;
    if (dt < 0) dt = 0;
    if (dt > 0.1f) dt = 0.1f;
    DanceFile();
    if (!s_hasLine || (S32)NumCube != s_line.Scene || CubeMode != CUBE_INTERIEUR || NewCube != -1) { s_lastScene = -1; return; }
    const float len = s_line.S[s_line.N];
    if (len <= 0 || s_line.Pace <= 0) return;
    // (in again: every couple back at its start, as far through its turn, at a beat's start)
    if (s_lastScene != (S32)NumCube) {
        for (int k = 0; k < s_nbCouples; k++) {
            T_DANCE_COUPLE *cp = &s_couple[k];
            const S32 turnMs = cp->TurnMs > 0 ? cp->TurnMs : s_line.TurnMs;
            cp->S = cp->Start / 1000.0f * len; cp->V = s_line.Pace; cp->Standing = 0;
            cp->Phi = floorf(cp->Start / 1000.0f * turnMs / s_line.BeatMs) * s_line.BeatMs;
        }
        s_lastScene = (S32)NumCube;
    }
    const T_OBJET *hero = &ListObjet[NUM_PERSO];
    const int heroDown = labs(hero->Obj.Y - s_line.FloorY) < 1200;
    for (int k = 0; k < s_nbCouples; k++) {
        T_DANCE_COUPLE *cp = &s_couple[k];
        if (cp->Scene != s_line.Scene || cp->Leader <= 0 || cp->Leader >= NbObjets || cp->Follower <= 0 || cp->Follower >= NbObjets) continue;
        const S32 turnMs = cp->TurnMs > 0 ? cp->TurnMs : s_line.TurnMs;
        const float hold = (float)(cp->Hold > 0 ? cp->Hold : s_line.Hold);
        float target = s_line.Pace;
        if (cp->Spot) {
            // (Twinsen near its spot: stopped)
            const float hx = hero->Obj.X - cp->SpotX, hz = hero->Obj.Z - cp->SpotZ, r = hold + DANCE_CLEAR;
            if (heroDown && hx * hx + hz * hz < r * r) target = 0;
        } else {
            // (Twinsen in the way ahead: stopped short of him)
            for (float ahead = 0; ahead <= DANCE_LOOK; ahead += 150) {
                float ax, az;
                LineAt(cp->S + ahead, &ax, &az);
                const float hx = hero->Obj.X - ax, hz = hero->Obj.Z - az;
                if (heroDown && hx * hx + hz * hz < DANCE_CLEAR * DANCE_CLEAR) { target = 0; break; }
            }
            // (the couple ahead too near -- stopped for him itself: waiting behind it)
            for (int j = 0; j < s_nbCouples; j++) {
                if (j == k || s_couple[j].Scene != cp->Scene || s_couple[j].Spot) continue;
                float d = fmodf(s_couple[j].S - cp->S, len);
                if (d < 0) d += len;
                if (d > 0 && d < DANCE_GAP) { const float slow = s_line.Pace * (d - DANCE_GAP * 0.6f) / (DANCE_GAP * 0.4f); if (slow < target) target = slow < 0 ? 0 : slow; }
            }
        }
        // (slower than the slowest a couple dances: stopping)
        if (target < s_line.Pace * DANCE_SLOWEST) target = 0;
        const float dv = target - cp->V;
        cp->V += dv < 0 ? fmaxf(dv, -1500.0f * dt) : fminf(dv, 600.0f * dt);
        // (the clock: as fast as the couple goes; stopping, the step under way finished to the beat's end, then still)
        float rate = cp->V / s_line.Pace, step;
        if (rate > 1) rate = 1;
        if (target <= 0 && rate < DANCE_SLOWEST) {
            if (cp->Standing) step = 0;
            else {
                const float end = (floorf(cp->Phi / s_line.BeatMs) + 1) * s_line.BeatMs;
                step = DANCE_SLOWEST * dt * 1000.0f;
                if (cp->Phi + step >= end) { step = end - cp->Phi; cp->Standing = 1; }
            }
        } else {
            if (rate < DANCE_SLOWEST) rate = DANCE_SLOWEST;
            cp->Standing = 0;
            step = rate * dt * 1000.0f;
        }
        cp->Phi = fmodf(cp->Phi + step, (float)turnMs);
        float mx = cp->SpotX, mz = cp->SpotZ, h = 0;
        if (!cp->Spot) {
            cp->S = fmodf(cp->S + s_line.Pace * step / 1000.0f, len);
            LineAt(cp->S, &mx, &mz);
            h = LineHeading(cp->S);
        }
        // (the turn as LBA Assembler made the steps: the leader on the middle's back side at the clock's start, the line's way on its +x)
        const float a = (float)M_PI + (float)(2.0 * M_PI) * cp->Phi / (float)turnMs + h;
        const float ox = cosf(a) * hold, oz = sinf(a) * hold;
        T_OBJET *l = &ListObjet[cp->Leader], *f = &ListObjet[cp->Follower];
        l->Obj.X = (S32)floorf(mx + ox + 0.5f); l->Obj.Z = (S32)floorf(mz + oz + 0.5f); l->Obj.Y = s_line.FloorY; l->Obj.Beta = BetaToward(-ox, -oz);
        f->Obj.X = (S32)floorf(mx - ox + 0.5f); f->Obj.Z = (S32)floorf(mz - oz + 0.5f); f->Obj.Y = s_line.FloorY; f->Obj.Beta = BetaToward(ox, oz);
        DanceKey(l, cp->Phi, turnMs);
        DanceKey(f, cp->Phi, turnMs);
    }
}

S32 RaceDance_Has(S32 scene) {
    DanceFile();
    return s_hasLine && s_line.Scene == scene;
}

S32 RaceDance_Couple(S32 k, S32 *leader, S32 *follower, S32 *x, S32 *z) {
    DanceFile();
    if (!s_hasLine || k < 0 || k >= s_nbCouples || s_couple[k].Scene != (S32)NumCube) return FALSE;
    float mx = s_couple[k].SpotX, mz = s_couple[k].SpotZ;
    if (!s_couple[k].Spot) LineAt(s_couple[k].S, &mx, &mz);
    *leader = s_couple[k].Leader; *follower = s_couple[k].Follower; *x = (S32)mx; *z = (S32)mz;
    return TRUE;
}
