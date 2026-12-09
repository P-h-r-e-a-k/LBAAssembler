// RACEDANCE.CPP -- the secret ballroom's dancing couples (LBA Assembler's BallroomRoom, Celebration Island's scene 405).
//
// The game folder's BALLROOM.TXT (written by LBA Assembler with the ballroom's scene) says where the dance floor's line of dance runs and
// which actors dance together:
//   dance_line=<scene> <mx> <mz> <halfx> <halfz> <corner> <pace> <turn ms> <hold> <floor y>
//       the line of dance: a rounded oblong round (mx, mz), its straight sides halfx and halfz out, its corners of radius <corner>; every
//       couple carried round it anticlockwise as seen from above (north up: down the west side, along the south, up the east, back along
//       the north -- the ballroom's line of dance) at <pace> units a second, turning clockwise about its own middle once every <turn ms>
//       (the waltz's natural turn); <hold> each partner's distance from the middle when the couple has none of its own; <floor y> the
//       dancers' feet
//   dance_couple=<scene> <leader actor> <follower actor> <start 0-999> [<hold>]
//       a couple: its two actors, where along the line it starts (thousandths of the way round), each partner's distance from the
//       couple's middle
// Each frame in that scene each couple's middle moves on along the line, and its two actors are set either side of it, each facing the
// other (their animations -- the waltz's steps in place -- the scene's). A couple slows to a stop short of Twinsen standing in its way, and
// short of the couple ahead stopped for him, and goes on once the way is clear; stopped, it still turns on the spot.
#include <math.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include "C_EXTERN.H"
#include "COMMON.H"
#include "DIRECTORIES.H"
#include "RACEDANCE.H"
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

typedef struct {
    S32 Scene, Leader, Follower, Hold, Start;
    float S, V, Phase;
} T_DANCE_COUPLE;

static struct {
    S32 Scene, TurnMs, Hold, FloorY;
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
        int sc, a, b, c, d, e, g, h, k, fl;
        if (!strncmp(line, "dance_line=", 11) &&
            sscanf(line + 11, "%d %d %d %d %d %d %d %d %d %d", &sc, &a, &b, &c, &d, &e, &g, &h, &k, &fl) == 10 && c > 0 && d > 0 && e >= 0) {
            s_line.Scene = sc; s_line.MX = (float)a; s_line.MZ = (float)b; s_line.HX = (float)c; s_line.HZ = (float)d;
            s_line.R = (float)(e < c ? (e < d ? e : d) : (c < d ? c : d));
            s_line.Pace = (float)g; s_line.TurnMs = h > 0 ? h : 2400; s_line.Hold = k; s_line.FloorY = fl;
            BuildLine();
            s_hasLine = 1;
            continue;
        }
        if (!strncmp(line, "dance_couple=", 13) && s_nbCouples < DANCE_MAX_COUPLES) {
            T_DANCE_COUPLE *cp = &s_couple[s_nbCouples];
            memset(cp, 0, sizeof(*cp));
            const int got = sscanf(line + 13, "%d %d %d %d %d", &sc, &a, &b, &c, &d);
            if (got < 4) continue;
            cp->Scene = sc; cp->Leader = a; cp->Follower = b; cp->Start = c; cp->Hold = got >= 5 ? d : -1;
            cp->S = -1.0f;
            // (each couple's turn a little out of step with the others')
            cp->Phase = (float)((c * 7919) % 1000) / 1000.0f * (float)(2.0 * M_PI);
            s_nbCouples++;
        }
    }
    fclose(f);
    if (s_hasLine)
        Log_Info("[dance] BALLROOM.TXT: scene %d's line of dance round (%.0f, %.0f), %.0f by %.0f, corners %.0f, %.0f long; %d couples at %.0f a second, "
                 "a turn every %d ms",
                 (int)s_line.Scene, s_line.MX, s_line.MZ, s_line.HX, s_line.HZ, s_line.R, s_line.S[s_line.N], (int)s_nbCouples, s_line.Pace,
                 (int)s_line.TurnMs);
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
    if (len <= 0) return;
    // (in again: every couple back at its start)
    if (s_lastScene != (S32)NumCube) {
        for (int k = 0; k < s_nbCouples; k++) { s_couple[k].S = s_couple[k].Start / 1000.0f * len; s_couple[k].V = s_line.Pace; }
        s_lastScene = (S32)NumCube;
    }
    const T_OBJET *hero = &ListObjet[NUM_PERSO];
    const float turn = (float)(2.0 * M_PI) * (float)(now % (s_line.TurnMs * 1000)) / (float)s_line.TurnMs;
    for (int k = 0; k < s_nbCouples; k++) {
        T_DANCE_COUPLE *cp = &s_couple[k];
        if (cp->Scene != s_line.Scene || cp->Leader <= 0 || cp->Leader >= NbObjets || cp->Follower <= 0 || cp->Follower >= NbObjets) continue;
        // (Twinsen in the way ahead: stopped short of him)
        float target = s_line.Pace;
        for (float ahead = 0; ahead <= DANCE_LOOK; ahead += 150) {
            float ax, az;
            LineAt(cp->S + ahead, &ax, &az);
            const float hx = hero->Obj.X - ax, hz = hero->Obj.Z - az;
            if (hx * hx + hz * hz < DANCE_CLEAR * DANCE_CLEAR && labs(hero->Obj.Y - s_line.FloorY) < 1200) { target = 0; break; }
        }
        // (the couple ahead too near -- stopped for him itself: waiting behind it)
        for (int j = 0; j < s_nbCouples; j++) {
            if (j == k || s_couple[j].Scene != cp->Scene) continue;
            float d = fmodf(s_couple[j].S - cp->S, len);
            if (d < 0) d += len;
            if (d > 0 && d < DANCE_GAP) { const float slow = s_line.Pace * (d - DANCE_GAP * 0.6f) / (DANCE_GAP * 0.4f); if (slow < target) target = slow < 0 ? 0 : slow; }
        }
        const float dv = target - cp->V;
        cp->V += dv < 0 ? fmaxf(dv, -1500.0f * dt) : fminf(dv, 600.0f * dt);
        cp->S = fmodf(cp->S + cp->V * dt, len);
        float mx, mz;
        LineAt(cp->S, &mx, &mz);
        const float a = turn + cp->Phase, hold = (float)(cp->Hold > 0 ? cp->Hold : s_line.Hold);
        const float ox = cosf(a) * hold, oz = sinf(a) * hold;
        T_OBJET *l = &ListObjet[cp->Leader], *f = &ListObjet[cp->Follower];
        l->Obj.X = (S32)(mx + ox); l->Obj.Z = (S32)(mz + oz); l->Obj.Y = s_line.FloorY; l->Obj.Beta = BetaToward(-ox, -oz);
        f->Obj.X = (S32)(mx - ox); f->Obj.Z = (S32)(mz - oz); f->Obj.Y = s_line.FloorY; f->Obj.Beta = BetaToward(ox, oz);
    }
}

S32 RaceDance_Couple(S32 k, S32 *leader, S32 *follower, S32 *x, S32 *z) {
    DanceFile();
    if (!s_hasLine || k < 0 || k >= s_nbCouples || s_couple[k].Scene != (S32)NumCube) return FALSE;
    float mx, mz;
    LineAt(s_couple[k].S, &mx, &mz);
    *leader = s_couple[k].Leader; *follower = s_couple[k].Follower; *x = (S32)mx; *z = (S32)mz;
    return TRUE;
}
