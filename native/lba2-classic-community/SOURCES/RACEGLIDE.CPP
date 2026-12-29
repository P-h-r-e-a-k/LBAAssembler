// RACEGLIDE.CPP -- Beacon Head's flight school on the island of the Mosquibees: Old Tock's clockwork wings.
//
// The user, 2026-12-17: "Let's implement number 8, number 5 and 16 seem related, we could have Twinsen have to get clockwork wings to
// take part in the flight-school" (LBA Assembler, Terrain/Beacon: Beacon Head, scene 408, its course and its people). Once Tock has
// given him the wings (the quest's variable at glide_need='s step or past it), Action on the launch deck off the crag sends him off along
// it, and the wings carry him instead of his legs:
//   - he glides on at a pace and sinks slowly; Up dives (faster, sinking more), Down holds him up (slower, sinking less); Left/Right
//     turn him, banked into the turn.
//   - Action flaps: a lift up, the wings beating once. The spring has glide_flaps= of them in it: each unwinds it a notch, and with none
//     left he can only glide.
//   - the hoops count in order, each flown through its way within its ring; one flown past (through its plane outside its ring, or a
//     later one first) is missed.
//   - down on the landing deck: the flight over -- passed with every hoop (the time kept if his best; gold under the gold time), else a
//     hoop missed; down anywhere else, off the deck; down onto the sea, a splash: he is put on the beach (glide_reset=), wet. Nothing
//     hurts him. The result goes in the result variable for the instructor's script, which puts it back to 0.
// The game's ground, gravity and collisions are left out while he flies (as the skate park's board does: RACESKATE.CPP): the island's
// ground under him (CalculAltitudeObjet), the launch's and the landing deck's tops over it; he is kept off the cube's edges (their zones
// would take him into the next scene in the air).
//
// The course's lines, in the race file or else in the game folder's BEACON.TXT (LBA Assembler's Beacon.BeaconScene writes it, as the
// skate park's builder writes SKATEPARK.TXT):
//   glide_scene=<scene>                                     the course's scene (outside)
//   glide_need=<var> <step>                                 the wings his once the game variable is at <step> or past it
//   glide_launch=<x0> <z0> <x1> <z1> <top y> <beta>         the launch deck's top: Action standing on it sends him off, facing beta
//   glide_hoop=<x> <y> <z> <radius> <beta>                  a hoop's middle, its ring's radius, the way it is flown through; in order
//   glide_deck=<x> <z> <radius> <top y>                     the landing deck
//   glide_reset=<x> <y> <z> <beta>                          where he is put after a splash
//   glide_vars=<result> <best> <gold var> <gold hundredths> the result (1 flying, 2 passed, 3 a hoop missed, 4 the sea, 5 off the deck),
//                                                           his best time (hundredths), 1 once under the gold time
//   glide_wings=<actor> <folded> <open> <flap>              the scene's actor drawn as the wings on his back, and its entity's bodies
//                                                           (generics): folded while he walks, spread in flight, the down-beat
//   glide_wear=<scene> <actor>                              another scene's actor drawn as the same wings, folded on his back there
//                                                           (Old Tock's tower, where they become his); up to 4
//   glide_door=<scene> <x0> <z0> <x1> <z1> <x> <y> <z> <beta>
//                                                           a door zone of <scene> (its box) that brings Twinsen out exactly at
//                                                           (x, y, z), facing beta -- a door at an angle, which a zone's own quarter
//                                                           turns can't face him out of (the Hall of Queens' doors); up to 8
//   glide_flaps=<n>                                         the spring's flaps (12)
//   glide_sounds=<flap> <hoop> <splash> <land> <wind>       SAMPLES.HQR's (-1 none); wind looped in flight
//   glide_trace=1                                           a line in the log every half second in flight (the harness's checks)
//   glide_auto=1                                            the harness's pilot: steers for the next hoop (then the deck), flaps when
//                                                           low for it, dives when high -- the course flown without hands

#include <math.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include "C_EXTERN.H"
#include "COMMON.H"
#include "INPUT.H"
#include "RACEMOD.H"
#include "RACEGLIDE.H"
#include "RACETX.H"
#include "AMBIANCE.H"
#include "DIRECTORIES.H"
#include "3DEXT/MAPTOOLS.H"
#include <3D/CAMERA.H>
#include <3D/LROT2D.H>
#include <3D/LPROJ.H>
#include <SYSTEM/LOG.H>
#include <SVGA/BOX.H>
#include <SVGA/CLIP.H>
#include <SVGA/DIRTYBOX.H>
#include <SVGA/FONT.H>
#include <SVGA/SCREEN.H>
#include "FLOW.H"   // GpuOverlay_Black: the text's shadow

#define GLIDE_SPEED 1150.0        // units/s along: gliding on
#define GLIDE_DIVE 1900.0         // ... Up held
#define GLIDE_SLOW 760.0          // ... Down held
#define GLIDE_PACE 1.1            // the speed's pull toward that, per second
#define GLIDE_SINK 170.0          // units/s down: gliding on
#define GLIDE_SINK_DIVE 560.0     // ... Up held
#define GLIDE_SINK_SLOW 80.0      // ... Down held
#define GLIDE_SETTLE 2.4          // the climb's or the sink's pull toward the sink, per second
#define GLIDE_FLAP 860.0          // a flap's lift, units/s up (about 360 higher at the top of it)
#define GLIDE_FLAP_MS 420         // a flap's beat: no other till it is over
#define GLIDE_TURN 1.45           // radians/s, Left/Right
#define GLIDE_BANK 0.55           // radians of bank at a full turn
#define GLIDE_LEAN 1.15           // radians forward he lies in the air (about 66 degrees)
#define GLIDE_LAUNCH_SPEED 950.0  // off the launch: along it, and up
#define GLIDE_LAUNCH_UP 420.0
#define GLIDE_LAUNCH_REACH 160    // standing on the launch's top: this near it
#define GLIDE_EDGE 760            // kept this far inside the cube's edges (its zones 512 deep)
#define GLIDE_SEA_Y 120           // ground this low under him is the sea's
#define GLIDE_MISS_RING 3.0       // flown past a hoop's plane within this many radii of its middle, outside its ring: missed
#define GLIDE_SHOW_MS 4500        // the result on the screen this long
#define GLIDE_HELP_MS 4000        // the keys on the screen as he sets off
#define GLIDE_WING_UP 830         // the wings' drum this high up his back (standing), and this far behind his middle
#define GLIDE_WING_BACK 80
#define GLIDE_MAX_HOOPS 16
#define GLIDE_GOLD (6 * 16 + 13)  // the display's colours (the race HUD's: RACEMOD.CPP)
#define GLIDE_RED (4 * 16 + 10)
#define GLIDE_GREEN (8 * 16 + 8)

enum { GL_OFF, GL_FLY };
enum { GR_NONE, GR_FLYING, GR_PASSED, GR_MISSED, GR_SEA, GR_OFFDECK, GR_GOLD };

typedef struct { double X, Y, Z, R, Nx, Nz; } T_GL_HOOP;

static int s_scene = -1, s_needVar = -1, s_needStep = 0, s_nbHoop = 0, s_trace = 0, s_auto = 0;
static double s_lx0, s_lz0, s_lx1, s_lz1, s_lTop;
static S32 s_lBeta = 0;
static int s_hasLaunch = 0, s_hasDeck = 0, s_hasReset = 0;
static double s_dx, s_dz, s_dR, s_dTop;
static S32 s_rx, s_ry, s_rz, s_rBeta;
static int s_resultVar = -1, s_bestVar = -1, s_goldVar = -1, s_goldCs = 0;
static int s_wingActor = -1, s_wingBody[3] = {-1, -1, -1};
#define GLIDE_MAX_DOORS 8
static struct { S32 Scene, X0, Z0, X1, Z1, X, Y, Z, Beta; } s_door[GLIDE_MAX_DOORS];
static int s_nbDoor;
#define GLIDE_MAX_WEAR 4
static int s_nbWear, s_wearScene[GLIDE_MAX_WEAR], s_wearActor[GLIDE_MAX_WEAR];
static int s_wingNow = -1;       // the actor on his back this frame (s_wingActor, or a glide_wear scene's)
static int s_wingOn;             // the pair on his back this frame, its back (the way out of his back, a unit vector) below
static double s_wingBack[3];
static int s_flaps = 12;
static int s_sFlap = -1, s_sHoop = -1, s_sSplash = -1, s_sLand = -1, s_sWind = -1;
static T_GL_HOOP s_hoop[GLIDE_MAX_HOOPS];
static int s_fileTried = 0;

// The flight: where he is (the game's units, kept as doubles between frames), how fast, which way
static struct {
    int Mode, Next, Missed, Flaps, ActWas, Result, NewBest, Gold;
    double X, Y, Z, Vy, Speed, Yaw, Bank, Lean;
    S32 Last, T0, FlapAt, EndAt, Time, TraceAt, MissAt, HoopAt;
    S32 OutX, OutY, OutZ;
    U32 Wind;
} s;

static double Clampd(double v, double lo, double hi) { return v < lo ? lo : v > hi ? hi : v; }
static double YawOfBeta(S32 beta) { return (double)(beta & 4095) * (2.0 * M_PI / 4096.0); }
static S32 BetaOfYaw(double yaw) { return (S32)floor(yaw * (4096.0 / (2.0 * M_PI)) + 0.5) & 4095; }
// The forward direction for a yaw, as the game turns things (LongRotate: (0, d) turned by beta)
static void Forward(double yaw, double *fx, double *fz) {
    LongRotate(0, 65536, BetaOfYaw(yaw));
    *fx = X0 / 65536.0;
    *fz = Z0 / 65536.0;
}

void RaceGlide_Reset(void) {
    s_scene = s_needVar = -1; s_needStep = 0; s_nbHoop = 0; s_trace = 0; s_auto = 0;
    s_hasLaunch = s_hasDeck = s_hasReset = 0;
    s_resultVar = s_bestVar = s_goldVar = -1; s_goldCs = 0;
    s_wingActor = -1; s_wingBody[0] = s_wingBody[1] = s_wingBody[2] = -1;
    s_nbWear = 0; s_wingNow = -1; s_wingOn = 0;
    s_nbDoor = 0;
    s_flaps = 12;
    s_sFlap = s_sHoop = s_sSplash = s_sLand = s_sWind = -1;
    s_fileTried = 0;
    memset(&s, 0, sizeof(s));
    s.Wind = 0xFFFFFFFFu;
}

S32 RaceGlide_Key(const char *key, const char *v) {
    if (strncmp(key, "glide_", 6)) return FALSE;
    if (!strcmp(key, "glide_scene")) s_scene = atoi(v);
    else if (!strcmp(key, "glide_need")) { if (sscanf(v, "%d %d", &s_needVar, &s_needStep) != 2 || s_needVar < 0 || s_needVar >= MAX_VARS_GAME) s_needVar = -1; }
    else if (!strcmp(key, "glide_launch")) {
        int beta = 0;
        s_hasLaunch = sscanf(v, "%lf %lf %lf %lf %lf %d", &s_lx0, &s_lz0, &s_lx1, &s_lz1, &s_lTop, &beta) == 6;
        s_lBeta = beta & 4095;
    } else if (!strcmp(key, "glide_hoop") && s_nbHoop < GLIDE_MAX_HOOPS) {
        T_GL_HOOP *h = &s_hoop[s_nbHoop];
        int beta = 0;
        if (sscanf(v, "%lf %lf %lf %lf %d", &h->X, &h->Y, &h->Z, &h->R, &beta) == 5 && h->R > 0) {
            Forward(YawOfBeta(beta), &h->Nx, &h->Nz);
            s_nbHoop++;
        }
    } else if (!strcmp(key, "glide_deck")) s_hasDeck = sscanf(v, "%lf %lf %lf %lf", &s_dx, &s_dz, &s_dR, &s_dTop) == 4;
    else if (!strcmp(key, "glide_reset")) s_hasReset = sscanf(v, "%d %d %d %d", &s_rx, &s_ry, &s_rz, &s_rBeta) == 4;
    else if (!strcmp(key, "glide_vars")) {
        if (sscanf(v, "%d %d %d %d", &s_resultVar, &s_bestVar, &s_goldVar, &s_goldCs) != 4) s_resultVar = s_bestVar = s_goldVar = -1;
        if (s_resultVar >= MAX_VARS_GAME) s_resultVar = -1;
        if (s_bestVar >= MAX_VARS_GAME) s_bestVar = -1;
        if (s_goldVar >= MAX_VARS_GAME) s_goldVar = -1;
    } else if (!strcmp(key, "glide_wings")) {
        if (sscanf(v, "%d %d %d %d", &s_wingActor, &s_wingBody[0], &s_wingBody[1], &s_wingBody[2]) != 4) s_wingActor = -1;
    } else if (!strcmp(key, "glide_door")) {
        if (s_nbDoor < GLIDE_MAX_DOORS) {
            int n[9];
            if (sscanf(v, "%d %d %d %d %d %d %d %d %d", &n[0], &n[1], &n[2], &n[3], &n[4], &n[5], &n[6], &n[7], &n[8]) == 9) {
                s_door[s_nbDoor].Scene = n[0]; s_door[s_nbDoor].X0 = n[1]; s_door[s_nbDoor].Z0 = n[2]; s_door[s_nbDoor].X1 = n[3];
                s_door[s_nbDoor].Z1 = n[4]; s_door[s_nbDoor].X = n[5]; s_door[s_nbDoor].Y = n[6]; s_door[s_nbDoor].Z = n[7];
                s_door[s_nbDoor].Beta = n[8] & 4095;
                s_nbDoor++;
            }
        }
    } else if (!strcmp(key, "glide_wear")) {
        if (s_nbWear < GLIDE_MAX_WEAR && sscanf(v, "%d %d", &s_wearScene[s_nbWear], &s_wearActor[s_nbWear]) == 2) s_nbWear++;
    } else if (!strcmp(key, "glide_flaps")) s_flaps = atoi(v) > 0 ? atoi(v) : 12;
    else if (!strcmp(key, "glide_sounds")) sscanf(v, "%d %d %d %d %d", &s_sFlap, &s_sHoop, &s_sSplash, &s_sLand, &s_sWind);
    else if (!strcmp(key, "glide_trace")) s_trace = atoi(v);
    else if (!strcmp(key, "glide_auto")) s_auto = atoi(v);
    return TRUE;
}

// The game folder's BEACON.TXT, once, when the race file has no course of its own
static void CourseFile(void) {
    if (s_scene >= 0 || s_fileTried) return;
    s_fileTried = 1;
    char path[ADELINE_MAX_PATH], line[256];
    GetResPath(path, ADELINE_MAX_PATH, "BEACON.TXT");
    FILE *f = fopen(path, "r");
    if (!f) return;
    while (fgets(line, sizeof(line), f)) {
        char *eq = strchr(line, '=');
        if (line[0] == '#' || !eq) continue;
        *eq = 0;
        char *v = eq + 1, *end = v + strlen(v);
        while (end > v && (end[-1] == '\n' || end[-1] == '\r' || end[-1] == ' ')) *--end = 0;
        RaceGlide_Key(line, v);
    }
    fclose(f);
    Log_Info("[glide] BEACON.TXT: scene %d, %d hoops, launch %s, deck %s, wings actor %d (and %d other scenes), %d doors", s_scene, s_nbHoop,
             s_hasLaunch ? "yes" : "no", s_hasDeck ? "yes" : "no", s_wingActor, s_nbWear, s_nbDoor);
}

// The course's scene, outside, the wings his, Twinsen himself (on foot, alive, his own to move)
static int Here(void) {
    CourseFile();
    if (s_scene < 0 || !s_hasLaunch || !RaceMod_Active() || CubeMode != CUBE_EXTERIEUR || (S32)NumCube != s_scene || NewCube != -1) return FALSE;
    if (s_needVar >= 0 && ListVarGame[s_needVar] < s_needStep) return FALSE;
    return Comportement != C_BUGGY;
}
static int Free(const T_OBJET *hero) { return hero->LifePoint > 0 && hero->Move == MOVE_MANUAL && hero->GenAnim != GEN_ANIM_FEU; }

S32 RaceGlide_Flying(void) { return s.Mode == GL_FLY; }
S32 RaceGlide_Has(S32 scene) {
    CourseFile();
    return s_scene >= 0 && s_scene == scene;
}

static void Sound(int sample, int vol) {
    if (sample >= 0) HQ_MixSample(sample, 0x1000, 0, 1, 64, vol);
}
static void Wind(int on) {
    if (on && s.Wind == 0xFFFFFFFFu && s_sWind >= 0) s.Wind = HQ_MixSample(s_sWind, 0x1000, 0, 0, 64, 70);
    else if (!on && s.Wind != 0xFFFFFFFFu) { HQ_StopOneSample(s.Wind); s.Wind = 0xFFFFFFFFu; }
}

extern S32 SearchAnim(U16 numanim, S32 numobj);   // FICHE.H
static void Anim(int gen, int mode) {
    T_OBJET *hero = &ListObjet[NUM_PERSO];
    if (hero->GenAnim == gen || SearchAnim((U16)gen, NUM_PERSO) == -1) return;
    InitAnim((U16)gen, (U8)mode, NUM_PERSO);
}

// The ground under him in flight: the island's, the launch's top and the landing deck's over it
static double FloorAt(double x, double z, int *what) {
    double y = (double)CalculAltitudeObjet((S32)x, (S32)z, -1);
    *what = y < GLIDE_SEA_Y ? 1 : 0;   // (1 the sea, 0 the ground, 2 the launch, 3 the landing deck)
    if (x >= fmin(s_lx0, s_lx1) && x <= fmax(s_lx0, s_lx1) && z >= fmin(s_lz0, s_lz1) && z <= fmax(s_lz0, s_lz1) && s_lTop > y) { y = s_lTop; *what = 2; }
    if (s_hasDeck && (x - s_dx) * (x - s_dx) + (z - s_dz) * (z - s_dz) <= s_dR * s_dR && s_dTop >= y - 60) { y = s_dTop; *what = 3; }
    return y;
}

static void SetResult(int result) {
    if (s_resultVar >= 0) ListVarGame[s_resultVar] = (S16)result;
}

static void Launch(T_OBJET *hero) {
    memset(&s, 0, sizeof(s));
    s.Wind = 0xFFFFFFFFu;
    s.Mode = GL_FLY;
    s.X = hero->Obj.X; s.Y = hero->Obj.Y; s.Z = hero->Obj.Z;
    s.Yaw = YawOfBeta(s_lBeta);
    s.Speed = GLIDE_LAUNCH_SPEED;
    s.Vy = GLIDE_LAUNCH_UP;
    s.Flaps = s_flaps;
    s.Last = s.T0 = TimerRefHR;
    s.FlapAt = TimerRefHR;
    s.ActWas = 1;
    s.OutX = hero->Obj.X; s.OutY = hero->Obj.Y; s.OutZ = hero->Obj.Z;
    hero->Obj.Beta = s_lBeta;
    hero->WorkFlags &= ~FALLING;
    SetResult(GR_FLYING);
    Sound(s_sFlap, 110);
    Wind(1);
    Anim(GEN_ANIM_TOMBE, ANIM_REPEAT);
    Log_Info("[glide] off the launch at %.0f %.0f %.0f facing %d -- %d hoops, %d flaps in the spring", s.X, s.Y, s.Z, (int)s_lBeta, s_nbHoop, s.Flaps);
}

// The flight over: where he came down, what it was
static void End(T_OBJET *hero, int result, const char *why) {
    const S32 now = TimerRefHR;
    s.Mode = GL_OFF;
    s.Result = result;
    s.EndAt = now;
    s.Time = now - s.T0;
    s.NewBest = s.Gold = 0;
    Wind(0);
    if (result == GR_PASSED) {
        const S32 cs = s.Time / 10;
        if (s_bestVar >= 0 && (ListVarGame[s_bestVar] <= 0 || cs < ListVarGame[s_bestVar])) {
            s.NewBest = ListVarGame[s_bestVar] > 0 ? 2 : 1;
            ListVarGame[s_bestVar] = (S16)(cs < 1 ? 1 : cs > 32767 ? 32767 : cs);
        }
        if (s_goldCs > 0 && cs < s_goldCs) {
            s.Gold = 1;
            if (s_goldVar >= 0) ListVarGame[s_goldVar] = 1;
        }
        Sound(s_sLand, 110);
    } else if (result == GR_SEA) Sound(s_sSplash, 120);
    else Sound(s_sLand, 90);
    SetResult(result == GR_PASSED && s.Gold ? GR_GOLD : result);   // (passed under the gold time: 6, for the instructor's word)
    hero->Obj.Alpha = 0; hero->Obj.Gamma = 0;
    hero->WorkFlags &= ~FALLING;
    if (result == GR_SEA && s_hasReset) {
        hero->Obj.X = s_rx; hero->Obj.Y = s_ry; hero->Obj.Z = s_rz; hero->Obj.Beta = s_rBeta & 4095;
        ClearRealAngle(hero);
    }
    Anim(GEN_ANIM_RIEN, ANIM_REPEAT);
    Log_Info("[glide] down (%s): %s after %d ms, %d of %d hoops%s%s", why,
             result == GR_PASSED ? "passed" : result == GR_MISSED ? "a hoop missed" : result == GR_SEA ? "into the sea" : "off the deck",
             (int)s.Time, s.Next, s_nbHoop, s.Missed ? " (one missed)" : "", s.Gold ? ", gold" : "");
}

// Through the hoops, the move (x0,y0,z0)->(x1,y1,z1)
static void Hoops(double x0, double y0, double z0, double x1, double y1, double z1) {
    for (int k = s.Next; k < s_nbHoop; k++) {
        const T_GL_HOOP *h = &s_hoop[k];
        const double d0 = (x0 - h->X) * h->Nx + (z0 - h->Z) * h->Nz, d1 = (x1 - h->X) * h->Nx + (z1 - h->Z) * h->Nz;
        if (!(d0 < 0 && d1 >= 0)) continue;
        const double t = d0 / (d0 - d1);
        const double qx = x0 + (x1 - x0) * t - h->X, qy = y0 + (y1 - y0) * t + 350 - h->Y, qz = z0 + (z1 - z0) * t - h->Z;   // (his middle)
        const double off = sqrt(qx * qx + qy * qy + qz * qz);
        if (off <= h->R) {
            if (k > s.Next) { s.Missed = 1; s.MissAt = TimerRefHR; Log_Info("[glide] hoop %d flown before hoop %d: missed", k + 1, s.Next + 1); }
            s.Next = k + 1;
            s.HoopAt = TimerRefHR;
            Sound(s_sHoop, 120);
            Log_Info("[glide] hoop %d of %d at %d ms (%.0f from its middle)", k + 1, s_nbHoop, (int)(TimerRefHR - s.T0), off);
            return;
        }
        if (k == s.Next && off <= h->R * GLIDE_MISS_RING) {
            s.Missed = 1; s.MissAt = TimerRefHR; s.Next = k + 1;
            Log_Info("[glide] hoop %d flown past, %.0f from its middle: missed", k + 1, off);
            return;
        }
    }
}

// The harness's pilot (glide_auto=): the keys a steady flier would hold -- for the next hoop's middle (then the deck's top), turned toward
// it; a flap when the glide would come in under it, a dive when well over it
static U32 AutoInput(void) {
    double tx, ty, tz;
    if (s.Next < s_nbHoop) { tx = s_hoop[s.Next].X; ty = s_hoop[s.Next].Y - 350; tz = s_hoop[s.Next].Z; }
    else { tx = s_dx; ty = s_dTop + 60; tz = s_dz; }
    U32 in = 0;
    double d = atan2(tx - s.X, tz - s.Z) - s.Yaw;
    while (d > M_PI) d -= 2 * M_PI;
    while (d < -M_PI) d += 2 * M_PI;
    if (d > 0.05) in |= I_LEFT; else if (d < -0.05) in |= I_RIGHT;
    const double dist = sqrt((tx - s.X) * (tx - s.X) + (tz - s.Z) * (tz - s.Z)), t = dist / (s.Speed > 300 ? s.Speed : 300);
    const double at = s.Y + s.Vy / GLIDE_SETTLE - GLIDE_SINK * t;   // (where the glide would bring him, the climb going now counted)
    // (over the deck: straight down onto it)
    if (s.Next >= s_nbHoop && dist < s_dR * 0.7) return in | I_UP;
    if (at < ty - 120 && !s.ActWas && TimerRefHR - s.FlapAt >= GLIDE_FLAP_MS) in |= I_ACTION_ALWAYS;
    else if (at > ty + 500 && fabs(d) < 0.6) in |= I_UP;
    return in;
}

// Action as the player means it (RACEMOD.CPP's): End in any behaviour, Space in Normal, where it is Action -- and in any once he flies
static int ActionHeld(U32 input, int flying) {
    return (input & I_ACTION_ALWAYS) || ((input & I_ACTION_M) && (flying || Comportement == C_NORMAL));
}

S32 RaceGlide_Dir(void) {
    T_OBJET *hero = &ListObjet[NUM_PERSO];
    if (!Here() || !Free(hero)) return s.Mode == GL_FLY;
    const int act = ActionHeld(Input, FALSE);
    if (s.Mode == GL_OFF) {
        // Action standing on the launch's top: off he goes
        const int on = hero->Obj.X >= fmin(s_lx0, s_lx1) && hero->Obj.X <= fmax(s_lx0, s_lx1) && hero->Obj.Z >= fmin(s_lz0, s_lz1)
                       && hero->Obj.Z <= fmax(s_lz0, s_lz1) && fabs(hero->Obj.Y - s_lTop) <= GLIDE_LAUNCH_REACH && !(hero->WorkFlags & FALLING);
        if (on && act && !s.ActWas) { Launch(hero); return TRUE; }
        s.ActWas = act;
        return FALSE;
    }
    return TRUE;
}

S32 RaceGlide_Frame(S32 oldx, S32 oldy, S32 oldz, S32 *nx, S32 *ny, S32 *nz) {
    (void)oldx; (void)oldy; (void)oldz;
    T_OBJET *hero = &ListObjet[NUM_PERSO];
    if (s.Mode != GL_FLY) return FALSE;
    if (!Here() || !Free(hero)) {
        // (out of the scene or held by a script mid-flight: on his feet where he is)
        s.Mode = GL_OFF; Wind(0);
        hero->Obj.Alpha = 0; hero->Obj.Gamma = 0;
        if (s_resultVar >= 0 && ListVarGame[s_resultVar] == GR_FLYING) SetResult(GR_NONE);
        Log_Info("[glide] the flight broken off (%s)", (S32)NumCube != s_scene ? "another scene" : "not his to move");
        return FALSE;
    }
    if (abs(hero->Obj.X - s.OutX) > 200 || abs(hero->Obj.Z - s.OutZ) > 200 || abs(hero->Obj.Y - s.OutY) > 400) {
        // (put somewhere by the game: the console's teleport, a script) -- the flight over, on his feet there
        s.Mode = GL_OFF; Wind(0);
        hero->Obj.Alpha = 0; hero->Obj.Gamma = 0;
        SetResult(GR_NONE);
        Log_Info("[glide] moved by the game mid-flight: the flight off");
        return FALSE;
    }
    double dt = (TimerRefHR - s.Last) / 1000.0;
    s.Last = TimerRefHR;
    if (dt <= 0) dt = 0;
    if (dt > 0.05) dt = 0.05;
    const U32 input = s_auto ? AutoInput() : Input;
    const int up = (input & I_UP) != 0, down = (input & I_DOWN) != 0, left = (input & I_LEFT) != 0, right = (input & I_RIGHT) != 0;
    const int act = ActionHeld(input, TRUE);
    // a flap: Action going down, the last beat over, a notch of spring left
    if (act && !s.ActWas && TimerRefHR - s.FlapAt >= GLIDE_FLAP_MS && s.Flaps > 0) {
        s.Flaps--;
        s.FlapAt = TimerRefHR;
        s.Vy = (s.Vy > 0 ? s.Vy : 0) + GLIDE_FLAP;
        Sound(s_sFlap, 110);
        Log_Info("[glide] a flap at %.0f %.0f %.0f: %d left in the spring", s.X, s.Y, s.Z, s.Flaps);
    }
    s.ActWas = act;
    const double target = up && !down ? GLIDE_DIVE : down && !up ? GLIDE_SLOW : GLIDE_SPEED;
    const double sink = up && !down ? GLIDE_SINK_DIVE : down && !up ? GLIDE_SINK_SLOW : GLIDE_SINK;
    const double turn = (left && !right) ? 1 : (right && !left) ? -1 : 0;
    for (int k = 0; k < 4 && dt > 0; k++) {
        const double h = dt / 4;
        s.Speed += (target - s.Speed) * Clampd(GLIDE_PACE * h, 0, 1);
        s.Vy += (-sink - s.Vy) * Clampd(GLIDE_SETTLE * h, 0, 1);
        s.Yaw += turn * GLIDE_TURN * h;
        s.Bank += (turn * GLIDE_BANK - s.Bank) * Clampd(4.0 * h, 0, 1);
        s.Lean += (GLIDE_LEAN + (up && !down ? 0.25 : down && !up ? -0.35 : 0) - s.Lean) * Clampd(3.0 * h, 0, 1);
        double fx, fz;
        Forward(s.Yaw, &fx, &fz);
        const double x0 = s.X, y0 = s.Y, z0 = s.Z;
        s.X = Clampd(s.X + fx * s.Speed * h, GLIDE_EDGE, 32768 - GLIDE_EDGE);
        s.Z = Clampd(s.Z + fz * s.Speed * h, GLIDE_EDGE, 32768 - GLIDE_EDGE);
        s.Y += s.Vy * h;
        Hoops(x0, y0, z0, s.X, s.Y, s.Z);
        int what;
        const double ground = FloorAt(s.X, s.Z, &what);
        if (s.Y <= ground) {
            // down: on the landing deck, the launch, the ground or the sea
            if (what == 2 && s.Vy > 0) { s.Y = ground; continue; }   // (still rising off the launch: along its top)
            if (what == 2 && TimerRefHR - s.T0 < 1500) { s.Y = ground; if (s.Vy < 0) s.Vy = 0; continue; }   // (along the launch as he sets off)
            s.Y = ground;
            End(hero, what == 3 ? (s.Next >= s_nbHoop && !s.Missed ? GR_PASSED : GR_MISSED) : what == 1 ? GR_SEA : GR_OFFDECK,
                what == 3 ? "on the landing deck" : what == 1 ? "the sea" : what == 2 ? "back on the launch" : "the ground");
            if (s.Result == GR_SEA && s_hasReset) { *nx = hero->Obj.X; *ny = hero->Obj.Y; *nz = hero->Obj.Z; }
            else { *nx = (S32)floor(s.X + 0.5); *ny = (S32)floor(s.Y + 0.5); *nz = (S32)floor(s.Z + 0.5); }
            s.OutX = *nx; s.OutY = *ny; s.OutZ = *nz;
            return TRUE;
        }
    }
    // the hero: along the way he flies, lying forward into it, banked into his turn; the wings beating in a flap
    Anim(GEN_ANIM_TOMBE, ANIM_REPEAT);
    hero->Obj.Beta = BetaOfYaw(s.Yaw);
    hero->Obj.Alpha = BetaOfYaw(-s.Lean);
    hero->Obj.Gamma = BetaOfYaw(s.Bank);
    *nx = s.OutX = (S32)floor(s.X + 0.5);
    *ny = s.OutY = (S32)floor(s.Y + 0.5);
    *nz = s.OutZ = (S32)floor(s.Z + 0.5);
    if (s_trace && TimerRefHR - s.TraceAt >= 500) {
        s.TraceAt = TimerRefHR;
        Log_Info("[glide] at %.0f %.0f %.0f speed %.0f up %.0f yaw %d hoop %d/%d flaps %d", s.X, s.Y, s.Z, s.Speed, s.Vy, BetaOfYaw(s.Yaw), s.Next,
                 s_nbHoop, s.Flaps);
    }
    return TRUE;
}

// ---- the wings on his back ----
// The scene's wings actor put on Twinsen every frame: folded while he walks, spread in flight, the down-beat for a moment after each flap;
// tipped with him. Not his yet: out of sight under the ground. In a glide_wear scene (Old Tock's tower) that scene's actor, folded.
void RaceGlide_People(void) {
    CourseFile();
    s_wingOn = 0; s_wingNow = -1;
    if (s_scene < 0 || NewCube != -1) return;
    if ((S32)NumCube == s_scene && CubeMode == CUBE_EXTERIEUR) s_wingNow = s_wingActor;
    else
        for (int k = 0; k < s_nbWear; k++)
            if (s_wearScene[k] == (S32)NumCube) s_wingNow = s_wearActor[k];
    if (s_wingNow <= 0 || s_wingNow >= NbObjets) { s_wingNow = -1; return; }
    T_OBJET *w = &ListObjet[s_wingNow];
    const T_OBJET *hero = &ListObjet[NUM_PERSO];
    const int his = s_needVar < 0 || ListVarGame[s_needVar] >= s_needStep;
    s_wingOn = 0;
    if (!his || Comportement == C_BUGGY || hero->LifePoint <= 0) {
        w->Obj.X = hero->Obj.X; w->Obj.Z = hero->Obj.Z; w->Obj.Y = -20000;
        return;
    }
    const int flying = s.Mode == GL_FLY && s_wingNow == s_wingActor;
    const int body = !flying ? s_wingBody[0] : TimerRefHR - s.FlapAt < GLIDE_FLAP_MS / 2 ? s_wingBody[2] : s_wingBody[1];
    if (body >= 0 && w->GenBody != body) InitBody((U8)body, (U8)s_wingNow);
    // (his back's place in his body -- up his spine by GLIDE_WING_UP, back by GLIDE_WING_BACK: (0, up, -back), a body facing +z -- turned
    // as the renderer turns his body, by its own matrix (LIB386 InitMatrixStdF: alpha, beta, gamma, a body's points multiplied by its rows),
    // so the pair stays on his back however he leans and banks; and the pair turned the same)
    const S32 al = hero->Obj.Alpha, be = hero->Obj.Beta, ga = hero->Obj.Gamma;
    const double k = 2 * M_PI / 4096;
    const double sa = sin(al * k), ca = cos(al * k), sb = sin(be * k), cb = cos(be * k), sg = sin(ga * k), cg = cos(ga * k);
    const double vy = GLIDE_WING_UP, vz = -GLIDE_WING_BACK;
    const double ox = -sg * vy + cg * sb * vz;
    const double oy = ca * cg * vy + (sb * sg * ca - cb * sa) * vz;
    const double oz = sa * cg * vy + (sa * sg * sb + ca * cb) * vz;
    w->Obj.X = hero->Obj.X + (S32)lround(ox);
    w->Obj.Y = hero->Obj.Y + (S32)lround(oy);
    w->Obj.Z = hero->Obj.Z + (S32)lround(oz);
    w->Obj.Beta = be;
    w->Obj.Alpha = al;
    w->Obj.Gamma = ga;
    s_wingBack[0] = -cg * sb; s_wingBack[1] = -(sb * sg * ca - cb * sa); s_wingBack[2] = -(sa * sg * sb + ca * cb);
    s_wingOn = 1;
}

// (the pair and Twinsen in the sort: the pair after him while the camera sees his back, before him while it sees his front. By their boxes
// alone the sort drew the pair first from behind -- its boxes overlap his -- and only the ribs past his shoulders showed. The camera's
// axis as SORT.CPP takes it: further along it, nearer the camera)
S32 RaceGlide_DrawnAfter(S32 a, S32 b) {
    if (!s_wingOn || s_wingNow <= 0) return 0;
    if (!((a == s_wingNow && b == NUM_PERSO) || (a == NUM_PERSO && b == s_wingNow))) return 0;
    const double k = 2 * M_PI / 4096;
    const double cb = CameraBeta * k, ca = CameraAlpha * k;
    const double toward = -s_wingBack[0] * sin(cb) * cos(ca) + s_wingBack[2] * cos(cb) * cos(ca) + s_wingBack[1] * sin(ca);
    return a == s_wingNow ? toward > 0 : toward <= 0;
}

// ---- the doors ----
// Twinsen through a door zone (OBJECT.CPP's change of scene, its new place and his turn set from the zone): a glide_door's zone puts him
// at its own place, facing its own way
void RaceGlide_DoorTo(T_OBJET *obj, const T_ZONE *zn) {
    CourseFile();
    if (obj != &ListObjet[NUM_PERSO]) return;
    for (int i = 0; i < s_nbDoor; i++)
        if (s_door[i].Scene == (S32)NumCube && zn->X0 == s_door[i].X0 && zn->Z0 == s_door[i].Z0 && zn->X1 == s_door[i].X1 && zn->Z1 == s_door[i].Z1) {
            NewPosX = s_door[i].X; NewPosY = s_door[i].Y; NewPosZ = s_door[i].Z;
            obj->Obj.Beta = s_door[i].Beta;
            ClearRealAngle(obj);   // (a turn he was in the middle of goes no further: it had him come in facing elsewhere)
            Log_Info("[glide] door: out of scene %d into %d at (%d,%d,%d) facing %d", (int)NumCube, (int)NewCube, (int)NewPosX, (int)NewPosY,
                     (int)NewPosZ, (int)s_door[i].Beta);
            return;
        }
}

// ---- the display ----
static void GlText(S32 x, S32 y, const char *text, int align, S32 colour) {
    if (RaceMod_UnderBox(y, y + 38)) return;   // (not over what someone says)
    char buf[160];
    snprintf(buf, sizeof(buf), "%s", RaceTxCp_Line(text));
    const S32 w = SizeFont(buf), x0 = align > 0 ? x - w : align == 0 ? x - w / 2 : x;
    ColorFont(GpuOverlay_Black());
    Font(x0 + 2, y + 2, buf);
    ColorFont(colour);
    Font(x0, y, buf);
    BoxMovingAdd(x0 - 4, y - 4, x0 + w + 6, y + 38);
}
static void GlBox(S32 x0, S32 y0, S32 x1, S32 y1, S32 colour) {
    if (RaceMod_UnderBox(y0, y1)) return;
    Box(x0, y0, x1, y1, colour);
    BoxMovingAdd(x0 - 1, y0 - 1, x1 + 1, y1 + 1);
}
static void GlSeg(S32 x0, S32 y0, S32 x1, S32 y1, S32 colour) {
    const S32 t = 3;
    ScreenXMin = (x0 < x1 ? x0 : x1) - t; ScreenXMax = (x0 < x1 ? x1 : x0) + t;
    ScreenYMin = (y0 < y1 ? y0 : y1) - t; ScreenYMax = (y0 < y1 ? y1 : y0) + t;
    SetClip(ScreenXMin, ScreenYMin, ScreenXMax, ScreenYMax);
    if (ClipXMin <= ClipXMax && ClipYMin <= ClipYMax) {
        const int steep = abs(y1 - y0) > abs(x1 - x0);
        for (S32 k = -1; k <= 1; k++)
            if (steep) Line(x0 + k, y0, x1 + k, y1, colour); else Line(x0, y0 + k, x1, y1 + k, colour);
        BoxMovingAdd(ClipXMin, ClipYMin, ClipXMax, ClipYMax);
    }
    UnsetClip();
}
static void Clock(char *out, size_t size, S32 ms) {
    if (ms < 0) ms = 0;
    snprintf(out, size, "%d.%02d", (int)(ms / 1000), (int)(ms % 1000) / 10);
}

void RaceGlide_Draw(void) {
    if (!LbaFont || s_scene < 0 || (S32)NumCube != s_scene || CubeMode != CUBE_EXTERIEUR) return;
    const S32 now = TimerRefHR, width = (S32)ModeDesiredX, height = (S32)ModeDesiredY;
    const int flying = s.Mode == GL_FLY, over = !flying && s.EndAt && now - s.EndAt < GLIDE_SHOW_MS;
    if (!flying && !over) return;
    void *font = PtrFont;
    const S32 leave = InterLeave, space = InterSpace;
    SetFont(LbaFont, 2, 8);
    MemoClipWindow();
    UnsetClipWindow();
    char line[200], t[32];
    if (flying) {
        // the next hoop's ring, gold, round its middle
        if (s.Next < s_nbHoop) {
            const T_GL_HOOP *h = &s_hoop[s.Next];
            S32 px = 0, py = 0;
            int had = 0;
            for (int i = 0; i <= 24; i++) {
                const double a = i * (2 * M_PI / 24);
                const double sx = h->Nz, sz = -h->Nx;   // (across the hoop, level)
                const S32 x = (S32)(h->X + sx * h->R * cos(a)), y = (S32)(h->Y + h->R * sin(a)), z = (S32)(h->Z + sz * h->R * cos(a));
                const int seen = PtrProjectPoint(x, y, z);
                const S32 qx = Xp, qy = Yp;
                if (seen && had) GlSeg(px, py, qx, qy, GLIDE_GOLD);
                px = qx; py = qy; had = seen;
            }
        }
        snprintf(line, sizeof(line), RaceTxCp("Hoops %d/%d"), s.Next, s_nbHoop);
        GlText(16, 12, line, -1, LBAWHITE);
        Clock(t, sizeof(t), now - s.T0);
        GlText(width - 16, 12, t, 1, LBAWHITE);
        // the spring: a notch for each flap left
        GlText(16, height - 64, "Spring", -1, LBAWHITE);
        const S32 n = s_flaps > 0 ? s_flaps : 1, x0 = 16, y0 = height - 28, w = 14;
        for (int i = 0; i < n; i++) GlBox(x0 + i * (w + 4), y0, x0 + i * (w + 4) + w, y0 + 10, i < s.Flaps ? GLIDE_GOLD : GpuOverlay_Black());
        if (now - s.T0 < GLIDE_HELP_MS) GlText(width / 2, height - 124, "Action: flap   Up: dive   Down: slow", 0, LBAWHITE);
        if (s.MissAt && now - s.MissAt < 1500) GlText(width / 2, height / 3, "Hoop missed!", 0, GLIDE_RED);
        else if (s.HoopAt && now - s.HoopAt < 700) GlText(width / 2, height / 3, s.Next >= s_nbHoop ? "Now land on the deck!" : "Hoop!", 0, GLIDE_GOLD);
        if (!s.Flaps && now - s.FlapAt < 2500) GlText(width / 2, height / 3 + 40, "The spring has run down!", 0, LBAWHITE);
    } else {
        const char *what = s.Result == GR_PASSED ? "Passed!" : s.Result == GR_MISSED ? "A hoop missed!" : s.Result == GR_SEA ? "Splash!" : "Off the deck!";
        GlText(width / 2, height / 3 - 40, what, 0, s.Result == GR_PASSED ? GLIDE_GOLD : GLIDE_RED);
        if (s.Result == GR_PASSED) {
            Clock(t, sizeof(t), s.Time);
            GlText(width / 2, height / 3, t, 0, LBAWHITE);
            if (s.Gold) GlText(width / 2, height / 3 + 40, "Gold time!", 0, GLIDE_GOLD);
            else if (s.NewBest == 2) GlText(width / 2, height / 3 + 40, "New best!", 0, GLIDE_GOLD);
        }
    }
    RestoreClipWindow();
    PtrFont = font;
    InterLeave = leave;
    InterSpace = space;
}
