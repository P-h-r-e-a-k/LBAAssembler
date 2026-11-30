// RACESKATE.CPP -- the Wannies' mine skate park: the Hoverboard in park mode.
//
// The user, 2026-11-30: "Can you start a full redesign of the Wannie's mines please. We want to turn this into a skatepark for Twinsen
// to use the hoverboard in. Twinsen should be able to perform all skateboarding tricks" -- then the plan (one 3D space of the mine's
// rooms, the skate engine first: E:/dump/TEMP/nov30/skate/M1_engine_spec.md, the design page). This is milestone 1's engine.
//
// In a skate_park= scene, outside, with Twinsen on the Hoverboard (the protopack's behaviour on Twinsun, the jet-pack's elsewhere --
// RACEMOD.CPP RaceMod_HoverPack), the board moves him itself instead of the behaviour's walk or flight:
//   - GROUND: the park's floor (or the island's ground) and its flat shapes under him; gravity along the slope, the board's thrust,
//     a brake, carving, very little drag (a hoverboard has no wheels to roll on); Space held crouches, let go it pops an ollie.
//   - QUARTER: a quarter-pipe or a bowl's wall, followed on its own curve -- a circle of the given radius, then straight up for the
//     vert where it has one -- so a wall can be truly vertical, which no ground can be. Up on the curve pumps. Up past a vertical
//     coping he is in the AIR straight above it and comes back down the same wall: a vert air.
//   - AIR: thrown as he left the ground, the wall or a rail; left/right spin him. Down onto the ground, onto a curve or back into the
//     vert: landed if the board points along the way he goes (forward or fakie, within RACESKATE_LAND_DEG), else a BAIL. Landed
//     going backward, he is turned round to face the way he goes (fakie).
//   - RAIL: a rail, a ledge's edge or a coping (skate_rail=), locked onto with Dodge held near it going along it, or landed onto
//     from above. The board slides along it; his balance drifts, more the longer he holds it, and left/right bring it back; too far either
//     way is a bail. Space pops off it; its end throws him off into the air.
//   - BAIL: he falls off, lies for RACESKATE_BAIL_MS, then is up again on the board, stopped.
//   Over lava (skate_lava=) the board hovers on, but the heat builds -- fast when slow, slowly at speed; full, he burns as the game's
//   own lava burns him.
// Units: the game's (a brick 512 across, a layer 256 high); Twinsen's 1,240 tall makes a metre about RACESKATE_UNITS_PER_M.
//
// The shapes are the race file's lines, written by the park's builder with the same numbers that shape its 3D models (LBA Assembler,
// Terrain/SkatePark*.cs): the models themselves are scenery that collides with nothing, and the physics reads only these. Each shape
// is the scene's that the last skate_scene= named (the first skate_park= scene before any).
//   skate_park=<scene> [<scene>...]                the park's scenes
//   skate_scene=<scene>                            the scene of the shapes on the lines after it
//   skate_floor=<x0> <z0> <x1> <z1> <y>            the park's floor: inside it the ground is exactly y, whatever the island's is
//   skate_quarter=<x> <z> <coping y> <length> <facing beta> <radius> <vert> [<deck>]
//       the coping's middle at (x, z); the riding face looks along beta (0..4095); the wall runs <length> across it; a circle of
//       <radius> rises from the floor (coping y - radius - vert) to vertical, then <vert> straight up; a deck <deck> deep behind it.
//       A negative vert stops the circle short of vertical: a mini ramp's wall (radius + vert high).
//   skate_bowl=<cx> <cz> <coping y> <rim> <depth> <radius>
//       a round bowl sunk in the floor: its coping a circle of <rim> round (cx, cz), <depth> down to its flat bottom, its wall a
//       circle of <radius> (vertical at the top where depth is more than radius)
//   skate_box=<x0> <z0> <x1> <z1> <top y> <bank>   a funbox, ledge or manual pad top; its sides slope over <bank> (0: upright)
//   skate_bank=<x0> <z0> <x1> <z1> <y0> <y1> <axis>  a plane ramp rising from y0 to y1 along x (axis 0) or z (axis 1)
//   skate_rail=<x0> <y0> <z0> <x1> <y1> <z1> <kind>  a grind line: 0 a rail, 1 a ledge's edge, 2 a coping
//   skate_lava=<x0> <z0> <x1> <z1>                 lava under the board: the heat builds
//   skate_trace=1    a line in the log every half second while he rides (the harness's checks); 20 or more: every that many ms

#include <math.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include "C_EXTERN.H"
#include "COMMON.H"
#include "INPUT.H"
#include "RACEMOD.H"
#include "RACESKATE.H"
#include "3DEXT/MAPTOOLS.H"
#include <3D/CAMERA.H>
#include <3D/LROT2D.H>
#include <SYSTEM/LOG.H>

#define RACESKATE_UNITS_PER_M 710.0
#define RACESKATE_G (9.81 * RACESKATE_UNITS_PER_M)           // gravity, units/s^2
#define RACESKATE_PUSH (3.2 * RACESKATE_UNITS_PER_M)         // the board's thrust, units/s^2 (a hoverboard: up a 15-degree slope too)
#define RACESKATE_PUSH_TOP (6.0 * RACESKATE_UNITS_PER_M)     // the thrust stops adding past this speed
#define RACESKATE_BRAKE (4.0 * RACESKATE_UNITS_PER_M)        // Down on the ground
#define RACESKATE_PUMP (1.8 * RACESKATE_UNITS_PER_M)         // Up on a curve: a pump, along the way he goes (none on the vert)
#define RACESKATE_DRAG 0.03                                  // per second, of the speed (no wheels: the air's and the field's)
#define RACESKATE_TURN_SLOW 3.2                              // radians/s, standing
#define RACESKATE_TURN_FAST 1.5                              // radians/s, at RACESKATE_PUSH_TOP
#define RACESKATE_CARVE_WALL (1.5 * RACESKATE_UNITS_PER_M)   // left/right on a wall: along it, units/s^2
#define RACESKATE_OLLIE_MIN (2.6 * RACESKATE_UNITS_PER_M)    // an ollie's lift, units/s (about 0.35 m)
#define RACESKATE_OLLIE_MAX (3.7 * RACESKATE_UNITS_PER_M)    // after RACESKATE_CROUCH_MS crouched (about 0.7 m)
#define RACESKATE_CROUCH_MS 600
#define RACESKATE_SPIN 8.4                                   // radians/s in the air (a 180 in about 0.37 s)
#define RACESKATE_LAND_DEG 30.0                              // the board within this of the way he goes, forward or fakie
#define RACESKATE_BAIL_MS 1200
#define RACESKATE_STEP_UP 160                                // more than this up in one step is a wall, not ground
#define RACESKATE_HOVER 24                                   // the board's height over what it rides
#define RACESKATE_RAIL_REACH 200                             // Dodge locks onto a rail this near (across it)
#define RACESKATE_RAIL_LAND 120                              // ... and a rail landed on from above, this near
#define RACESKATE_RELOCK_S 0.35                              // no rail locked onto for this long after leaving one
#define RACESKATE_RAIL_MIN (0.5 * RACESKATE_UNITS_PER_M)     // a grind needs this much speed along the rail
#define RACESKATE_RAIL_DEG 40.0                              // going along the rail within this
#define RACESKATE_RAIL_FRICTION (0.4 * RACESKATE_UNITS_PER_M) // a grind's slowing, units/s^2
#define RACESKATE_BALANCE_RATE 1.1                           // the balance's drift (per second, of itself), and its growth with time
#define RACESKATE_BALANCE_GROW 0.5
#define RACESKATE_BALANCE_KEY 1.6                            // left/right on a rail, per second
#define RACESKATE_HEAT_SLOW 1.2                              // the lava's heat per second standing; at speed v m/s: / (1 + v)
#define RACESKATE_HEAT_COOL 0.5                              // per second off the lava
#define RACESKATE_MAX_SCENES 8
#define RACESKATE_MAX_QUARTERS 64
#define RACESKATE_MAX_BOXES 64
#define RACESKATE_MAX_BANKS 32
#define RACESKATE_MAX_FLOORS 16
#define RACESKATE_MAX_RAILS 96
#define RACESKATE_MAX_LAVAS 16
#define RACESKATE_PITCH_SIGN 1                               // the hero's Alpha for the nose up (the renderer's way round)
#define RACESKATE_OLLIE_GEN 200                              // the rider's ollie (RACEMOD.CPP RACE_OLLIE_GEN: the story's animation)

enum { SK_OFF, SK_GROUND, SK_QUARTER, SK_AIR, SK_RAIL, SK_BAIL, SK_BURNT };
static const char *const s_modeName[] = {"off", "ground", "quarter", "air", "rail", "bail", "burnt"};

// A quarter-pipe, or a bowl (Bowl: its wall the same profile turned round its centre)
typedef struct {
    int Scene, Bowl;
    double X, Z;                     // the coping's middle; a bowl's centre
    double Top, Length, Radius, Height, Deck, Rim;
    double Fx, Fz, Tx, Tz;           // a quarter's face (from the wall into the park) and along the wall
    double ThTop, UTop, Dc;          // the curve's angle at the coping (pi/2: it reaches vertical), U there, and how far out from the wall
} T_SK_QUARTER;
// A quarter's frame at a place: its face, along it, and the foot of its (virtual) vertical wall
typedef struct { double Fx, Fz, Tx, Tz, Wx, Wz; } T_SK_FRAME;
typedef struct { int Scene; double X0, Z0, X1, Z1, Top, Bank; } T_SK_BOX;
typedef struct { int Scene; double X0, Z0, X1, Z1, Y0, Y1; int Axis; } T_SK_BANK;
typedef struct { int Scene; double X0, Z0, X1, Z1, Y; } T_SK_FLOOR;
typedef struct { int Scene, Kind; double X0, Y0, Z0, X1, Y1, Z1, Hx, Hz, Len; } T_SK_RAIL;
typedef struct { int Scene; double X0, Z0, X1, Z1; } T_SK_LAVA;

static int s_scenes[RACESKATE_MAX_SCENES], s_nbScenes = 0, s_trace = 0, s_shapeScene = -1;
static T_SK_QUARTER s_q[RACESKATE_MAX_QUARTERS];
static T_SK_BOX s_box[RACESKATE_MAX_BOXES];
static T_SK_BANK s_bank[RACESKATE_MAX_BANKS];
static T_SK_FLOOR s_floor[RACESKATE_MAX_FLOORS];
static T_SK_RAIL s_rail[RACESKATE_MAX_RAILS];
static T_SK_LAVA s_lava[RACESKATE_MAX_LAVAS];
static int s_nbQ = 0, s_nbBox = 0, s_nbBank = 0, s_nbFloor = 0, s_nbRail = 0, s_nbLava = 0;

// The rider: where he is (the game's units, kept as doubles between frames), how fast, which way the board points.
static struct {
    int Mode, Cube, Quarter, Rail;
    double X, Y, Z, Vx, Vy, Vz, Yaw;
    double U, W, Vu, Vw;          // on a quarter: along its curve from the floor (U), along the wall (W), and their speeds
    double T, Vt, Balance, RailFrom, RailLeft;   // on a rail: along it from its start, the speed along it, the balance (-1..1), when locked, when last left (s)
    double SpinDone, AirTop, AirFrom;
    double Pitch;                 // the board's nose up (radians) along what it rides: drawn as the hero's Alpha
    double Heat;                  // the lava's heat, 0..1
    double Clock;                 // seconds ridden (the rail's balance)
    S32 Last, CrouchFrom, Since, TraceAt;
    S32 OutX, OutY, OutZ;         // where the board put him last frame
    int SpaceWas, DodgeWas, Fakie;
} s;

static double Clampd(double v, double lo, double hi) { return v < lo ? lo : v > hi ? hi : v; }
static double YawOfBeta(S32 beta) { return (double)(beta & 4095) * (2.0 * M_PI / 4096.0); }
static S32 BetaOfYaw(double yaw) {
    S32 b = (S32)floor(yaw * (4096.0 / (2.0 * M_PI)) + 0.5);
    return b & 4095;
}
// The board's forward direction for a yaw, as the game turns things (LongRotate: (0, d) turned by beta).
static void Forward(double yaw, double *fx, double *fz) {
    LongRotate(0, 65536, BetaOfYaw(yaw));
    *fx = X0 / 65536.0;
    *fz = Z0 / 65536.0;
}
static double Speed3(void) { return sqrt(s.Vx * s.Vx + s.Vz * s.Vz + s.Vy * s.Vy); }
static double SpeedH(void) { return sqrt(s.Vx * s.Vx + s.Vz * s.Vz); }
static void SetMode(int mode, const char *why) {
    if (s.Mode != mode) {
        Log_Info("[skate] %s -> %s (%s) at %.0f %.0f %.0f speed %.2f m/s", s_modeName[s.Mode], s_modeName[mode], why, s.X, s.Y, s.Z,
                 Speed3() / RACESKATE_UNITS_PER_M);
    }
    s.Mode = mode;
    s.Since = TimerRefHR;
}

void RaceSkate_Reset(void) {
    s_nbScenes = s_nbQ = s_nbBox = s_nbBank = s_nbFloor = s_nbRail = s_nbLava = 0;
    s_trace = 0;
    s_shapeScene = -1;
    memset(&s, 0, sizeof(s));
}

// ---- the race file ----
static void QuarterProfile(T_SK_QUARTER *q, double vert) {
    q->Height = q->Radius + vert;
    if (vert >= 0) {
        q->ThTop = M_PI / 2;
        q->UTop = q->Radius * M_PI / 2 + vert;
        q->Dc = 0;
    } else {
        q->ThTop = acos(Clampd(1 - q->Height / q->Radius, -1, 1));
        q->UTop = q->Radius * q->ThTop;
        q->Dc = q->Radius - q->Radius * sin(q->ThTop);
    }
}

S32 RaceSkate_Key(const char *key, const char *v) {
    if (strncmp(key, "skate_", 6)) return FALSE;
    if (!strcmp(key, "skate_park")) {
        s_nbScenes = 0;
        int n = 0, used = 0, scene;
        while (s_nbScenes < RACESKATE_MAX_SCENES && sscanf(v + n, "%d%n", &scene, &used) == 1) { s_scenes[s_nbScenes++] = scene; n += used; }
        if (s_nbScenes && s_shapeScene < 0) s_shapeScene = s_scenes[0];
    } else if (!strcmp(key, "skate_scene")) {
        s_shapeScene = atoi(v);
    } else if (!strcmp(key, "skate_quarter") && s_nbQ < RACESKATE_MAX_QUARTERS) {
        T_SK_QUARTER q;
        memset(&q, 0, sizeof(q));
        int beta = 0;
        double vert = 0;
        q.Deck = 1400;
        if (sscanf(v, "%lf %lf %lf %lf %d %lf %lf %lf", &q.X, &q.Z, &q.Top, &q.Length, &beta, &q.Radius, &vert, &q.Deck) >= 7 && q.Radius > 0
                && q.Radius + vert > 0) {
            q.Scene = s_shapeScene;
            Forward(YawOfBeta(beta), &q.Fx, &q.Fz);
            q.Tx = q.Fz; q.Tz = -q.Fx;
            QuarterProfile(&q, vert);
            s_q[s_nbQ++] = q;
        }
    } else if (!strcmp(key, "skate_bowl") && s_nbQ < RACESKATE_MAX_QUARTERS) {
        T_SK_QUARTER q;
        memset(&q, 0, sizeof(q));
        double depth = 0;
        if (sscanf(v, "%lf %lf %lf %lf %lf %lf", &q.X, &q.Z, &q.Top, &q.Rim, &depth, &q.Radius) == 6 && q.Radius > 0 && depth > 0
                && q.Rim > q.Radius) {
            q.Scene = s_shapeScene;
            q.Bowl = 1;
            q.Length = 1e9;
            q.Deck = 1e9;
            QuarterProfile(&q, depth - q.Radius);
            s_q[s_nbQ++] = q;
        }
    } else if (!strcmp(key, "skate_box") && s_nbBox < RACESKATE_MAX_BOXES) {
        T_SK_BOX b;
        b.Scene = s_shapeScene;
        if (sscanf(v, "%lf %lf %lf %lf %lf %lf", &b.X0, &b.Z0, &b.X1, &b.Z1, &b.Top, &b.Bank) == 6) s_box[s_nbBox++] = b;
    } else if (!strcmp(key, "skate_bank") && s_nbBank < RACESKATE_MAX_BANKS) {
        T_SK_BANK b;
        b.Scene = s_shapeScene;
        if (sscanf(v, "%lf %lf %lf %lf %lf %lf %d", &b.X0, &b.Z0, &b.X1, &b.Z1, &b.Y0, &b.Y1, &b.Axis) == 7) s_bank[s_nbBank++] = b;
    } else if (!strcmp(key, "skate_floor") && s_nbFloor < RACESKATE_MAX_FLOORS) {
        T_SK_FLOOR f;
        f.Scene = s_shapeScene;
        if (sscanf(v, "%lf %lf %lf %lf %lf", &f.X0, &f.Z0, &f.X1, &f.Z1, &f.Y) == 5) s_floor[s_nbFloor++] = f;
    } else if (!strcmp(key, "skate_rail") && s_nbRail < RACESKATE_MAX_RAILS) {
        T_SK_RAIL r;
        r.Scene = s_shapeScene;
        if (sscanf(v, "%lf %lf %lf %lf %lf %lf %d", &r.X0, &r.Y0, &r.Z0, &r.X1, &r.Y1, &r.Z1, &r.Kind) == 7) {
            const double dx = r.X1 - r.X0, dz = r.Z1 - r.Z0;
            r.Len = sqrt(dx * dx + dz * dz);
            if (r.Len > 1) { r.Hx = dx / r.Len; r.Hz = dz / r.Len; s_rail[s_nbRail++] = r; }
        }
    } else if (!strcmp(key, "skate_lava") && s_nbLava < RACESKATE_MAX_LAVAS) {
        T_SK_LAVA l;
        l.Scene = s_shapeScene;
        if (sscanf(v, "%lf %lf %lf %lf", &l.X0, &l.Z0, &l.X1, &l.Z1) == 4) s_lava[s_nbLava++] = l;
    } else if (!strcmp(key, "skate_trace")) {
        s_trace = atoi(v);
    }
    return TRUE;
}

S32 RaceSkate_On(void) {
    if (!s_nbScenes || !RaceMod_Active() || CubeMode != CUBE_EXTERIEUR) return FALSE;
    if (Comportement != C_PROTOPACK && Comportement != C_JETPACK) return FALSE;
    const T_OBJET *hero = &ListObjet[NUM_PERSO];
    if (hero->LifePoint <= 0 || hero->Move != MOVE_MANUAL || hero->GenAnim == GEN_ANIM_FEU) return FALSE;
    for (int i = 0; i < s_nbScenes; i++)
        if (s_scenes[i] == (S32)NumCube) return TRUE;
    return FALSE;
}

S32 RaceSkate_Dir(void) {
    return RaceSkate_On();
}

// ---- the shapes ----
// A quarter's (or a bowl's) frame at a point, and the point's place in it: D from the wall into the park, W along the wall
static void Frame(const T_SK_QUARTER *q, double x, double z, T_SK_FRAME *f, double *d, double *w) {
    if (q->Bowl) {
        double ox = x - q->X, oz = z - q->Z;
        const double rho = sqrt(ox * ox + oz * oz);
        if (rho < 1) { ox = 1; oz = 0; } else { ox /= rho; oz /= rho; }
        f->Fx = -ox; f->Fz = -oz;
        f->Tx = f->Fz; f->Tz = -f->Fx;
        const double rw = q->Rim + q->Dc;
        f->Wx = q->X + ox * rw;
        f->Wz = q->Z + oz * rw;
        *d = rw - rho;
        *w = 0;
        return;
    }
    f->Fx = q->Fx; f->Fz = q->Fz; f->Tx = q->Tx; f->Tz = q->Tz;
    f->Wx = q->X - q->Fx * q->Dc;
    f->Wz = q->Z - q->Fz * q->Dc;
    const double dx = x - f->Wx, dz = z - f->Wz;
    *d = dx * f->Fx + dz * f->Fz;
    *w = dx * f->Tx + dz * f->Tz;
}
// A quarter's profile at a point U along its curve from the floor: how far from the wall (D, into the park) and how high (H) over
// the floor
static void QuarterAt(const T_SK_QUARTER *q, double u, double *d, double *h) {
    const double arc = q->Radius * q->ThTop;
    if (u <= arc) {
        const double th = u / q->Radius;
        *d = q->Radius - q->Radius * sin(th);
        *h = q->Radius - q->Radius * cos(th);
    } else {
        *d = 0;
        *h = q->Radius + (u - arc);
    }
}
static double QuarterFloor(const T_SK_QUARTER *q) { return q->Top - q->Height; }
// The curve's height over the floor D from the wall (D between Dc and the radius)
static double CurveH(const T_SK_QUARTER *q, double d) {
    const double r = q->Radius, k = r - d;
    return r - sqrt(Clampd(r * r - k * k, 0, r * r));
}
// U on the curve D from the wall
static double CurveU(const T_SK_QUARTER *q, double d) { return q->Radius * asin(Clampd((q->Radius - d) / q->Radius, 0, 1)); }

// The floor under a point: the park's own where it has one, the island's ground elsewhere
static double BaseY(double x, double z) {
    for (int i = 0; i < s_nbFloor; i++) {
        const T_SK_FLOOR *f = &s_floor[i];
        if (f->Scene == (S32)NumCube && x >= f->X0 && x <= f->X1 && z >= f->Z0 && z <= f->Z1) return f->Y;
    }
    return (double)CalculAltitudeObjet((S32)x, (S32)z, -1);
}
// The ground under a point: a bowl's inside where it is in one; else the floor, the park's shapes over it, a quarter's curve and
// the deck behind its coping
static double GroundY(double x, double z) {
    T_SK_FRAME f;
    double d, w;
    for (int i = 0; i < s_nbQ; i++) {
        const T_SK_QUARTER *q = &s_q[i];
        if (!q->Bowl || q->Scene != (S32)NumCube) continue;
        const double ox = x - q->X, oz = z - q->Z;
        if (ox * ox + oz * oz >= q->Rim * q->Rim) continue;
        Frame(q, x, z, &f, &d, &w);
        return QuarterFloor(q) + (d >= q->Radius ? 0 : CurveH(q, d));
    }
    const double floorY = BaseY(x, z);
    double y = floorY;
    for (int i = 0; i < s_nbBox; i++) {
        const T_SK_BOX *b = &s_box[i];
        if (b->Scene != (S32)NumCube) continue;
        const double x0 = b->X0 - b->Bank, x1 = b->X1 + b->Bank, z0 = b->Z0 - b->Bank, z1 = b->Z1 + b->Bank;
        if (x < x0 || x > x1 || z < z0 || z > z1) continue;
        double t = 1.0;
        if (b->Bank > 0) {
            const double in = fmin(fmin(x - x0, x1 - x), fmin(z - z0, z1 - z));
            t = Clampd(in / b->Bank, 0, 1);
        }
        const double h = floorY + (b->Top - floorY) * t;
        if (h > y) y = h;
    }
    for (int i = 0; i < s_nbBank; i++) {
        const T_SK_BANK *b = &s_bank[i];
        if (b->Scene != (S32)NumCube || x < b->X0 || x > b->X1 || z < b->Z0 || z > b->Z1) continue;
        const double t = b->Axis ? (z - b->Z0) / (b->Z1 - b->Z0) : (x - b->X0) / (b->X1 - b->X0);
        const double h = b->Y0 + (b->Y1 - b->Y0) * Clampd(t, 0, 1);
        if (h > y) y = h;
    }
    for (int i = 0; i < s_nbQ; i++) {
        const T_SK_QUARTER *q = &s_q[i];
        if (q->Bowl || q->Scene != (S32)NumCube) continue;
        Frame(q, x, z, &f, &d, &w);
        if (fabs(w) > q->Length / 2) continue;
        double h = -1e9;
        if (d <= q->Dc && d >= q->Dc - q->Deck) h = q->Top;
        else if (d > q->Dc && d < q->Radius) h = QuarterFloor(q) + CurveH(q, d);
        if (h > y) y = h;
    }
    return y;
}
// The quarter (or bowl) whose curve is under a point, if any: its floor-to-coping stretch, within its length
static int QuarterUnder(double x, double z, double y, T_SK_FRAME *f, double *d, double *w) {
    for (int i = 0; i < s_nbQ; i++) {
        const T_SK_QUARTER *q = &s_q[i];
        if (q->Scene != (S32)NumCube) continue;
        Frame(q, x, z, f, d, w);
        if (fabs(*w) <= q->Length / 2 && *d > q->Dc && *d < q->Radius && y >= QuarterFloor(q) - 200 && y <= q->Top + 200) return i;
    }
    return -1;
}
static int OnLava(double x, double z) {
    for (int i = 0; i < s_nbLava; i++) {
        const T_SK_LAVA *l = &s_lava[i];
        if (l->Scene == (S32)NumCube && x >= l->X0 && x <= l->X1 && z >= l->Z0 && z <= l->Z1) return TRUE;
    }
    return FALSE;
}

// ---- the rider ----
extern S32 SearchAnim(U16 numanim, S32 numobj);   // FICHE.H
static void Anim(int gen, int mode) {
    T_OBJET *hero = &ListObjet[NUM_PERSO];
    if (hero->GenAnim == gen) return;
    if (gen >= 200 && SearchAnim((U16)gen, NUM_PERSO) == -1) return;   // (the board's own animations: only on the board's bodies)
    InitAnim((U16)gen, (U8)mode, NUM_PERSO);
}

static void Start(const T_OBJET *hero) {
    memset(&s, 0, sizeof(s));
    s.X = hero->Obj.X; s.Z = hero->Obj.Z;
    s.Y = GroundY(s.X, s.Z);
    s.Yaw = YawOfBeta(hero->Obj.Beta);
    s.Cube = NumCube;
    s.Last = TimerRefHR;
    s.Quarter = s.Rail = -1;
    s.OutX = hero->Obj.X; s.OutY = hero->Obj.Y; s.OutZ = hero->Obj.Z;
    s.Mode = SK_OFF;
    SetMode(SK_GROUND, "on the board");
}

// Into the air from where he is, at the velocity he has
static void TakeOff(const char *why) {
    if (s.Mode == SK_RAIL) s.RailLeft = s.Clock;
    s.SpinDone = 0;
    s.AirFrom = s.Y;
    s.AirTop = s.Y;
    s.Quarter = s.Rail = -1;
    SetMode(SK_AIR, why);
    Anim(RACESKATE_OLLIE_GEN, ANIM_ALL_THEN);
}

// The board along a direction within the landing's leeway (forward or fakie); no direction to speak of, any way
static int Along(double vx, double vz, double deg) {
    const double sp = sqrt(vx * vx + vz * vz);
    if (sp < 1e-6) return TRUE;
    double fx, fz;
    Forward(s.Yaw, &fx, &fz);
    return fabs((vx * fx + vz * fz) / sp) >= cos(deg * M_PI / 180.0);
}
static int Lands(double vx, double vz) {
    if (sqrt(vx * vx + vz * vz) < 0.8 * RACESKATE_UNITS_PER_M) return TRUE;
    return Along(vx, vz, RACESKATE_LAND_DEG);
}

// Riding backward after an air, a wall or a rail (fakie): the rider turned round to face the way he goes -- the board has no nose
// (the stance is the tricks' business: M2)
static void FaceTravel(void) {
    double fx, fz;
    Forward(s.Yaw, &fx, &fz);
    const double sp = s.Vx * fx + s.Vz * fz;
    s.Fakie = sp < -0.5 * RACESKATE_UNITS_PER_M;
    if (s.Fakie) s.Yaw += M_PI;
}

static void Bail(const char *why) {
    if (s.Mode == SK_RAIL) s.RailLeft = s.Clock;
    s.Vx = s.Vz = 0;
    if (s.Vy > 0) s.Vy = 0;
    s.Vu = s.Vw = s.Vt = 0;
    s.Quarter = s.Rail = -1;
    SetMode(SK_BAIL, why);
    Anim(GEN_ANIM_CHOC, ANIM_ALL_THEN);
}

// The rail near him going along it, if any: across it within reach, the board at its height or a little over (falling onto it:
// from above it). T: where along it.
static int RailNear(double x, double y, double z, double vx, double vz, double reach, int fromAbove, double *t) {
    const double sp = sqrt(vx * vx + vz * vz);
    if (sp < RACESKATE_RAIL_MIN) return -1;
    int best = -1;
    double bestAcross = reach;
    for (int i = 0; i < s_nbRail; i++) {
        const T_SK_RAIL *r = &s_rail[i];
        if (r->Scene != (S32)NumCube) continue;
        const double ox = x - r->X0, oz = z - r->Z0;
        const double along = ox * r->Hx + oz * r->Hz, across = fabs(ox * r->Hz - oz * r->Hx);
        if (along < 0 || along > r->Len || across >= bestAcross) continue;
        if (fabs((vx * r->Hx + vz * r->Hz) / sp) < cos(RACESKATE_RAIL_DEG * M_PI / 180.0)) continue;
        const double ry = r->Y0 + (r->Y1 - r->Y0) * along / r->Len;
        if (fromAbove ? (y < ry || y > ry + 160) : (y < ry - 150 || y > ry + 250)) continue;
        best = i; bestAcross = across; *t = along;
    }
    return best;
}
static void LockRail(int i, double t, const char *why) {
    const T_SK_RAIL *r = &s_rail[i];
    const double sp = s.Vx * r->Hx + s.Vz * r->Hz;
    // the balance starts off by how far off the rail he came, and by how far the board is off its line
    double fx, fz;
    Forward(s.Yaw, &fx, &fz);
    const double across = (s.X - r->X0) * r->Hz - (s.Z - r->Z0) * r->Hx;
    const double off = 1 - fabs(fx * r->Hx + fz * r->Hz);
    s.Balance = (across >= 0 ? 1 : -1) * (0.08 + 0.3 * off + 0.2 * fabs(across) / RACESKATE_RAIL_REACH);
    s.Rail = i;
    s.T = t;
    s.Vt = sp;
    s.RailFrom = s.Clock;
    s.Quarter = -1;
    SetMode(SK_RAIL, why);
    Log_Info("[skate] %s: %.1f m long, %.2f m/s along it, balance %.2f", r->Kind == 2 ? "coping" : r->Kind == 1 ? "ledge" : "rail",
             r->Len / RACESKATE_UNITS_PER_M, fabs(sp) / RACESKATE_UNITS_PER_M, s.Balance);
    Anim(GEN_ANIM_MARCHE, ANIM_REPEAT);
}
// Dodge held, and not just off a rail (held through a pop, it would lock him straight back on)
static int DodgeNow(U32 input) { return (input & I_ESQUIVE) && s.Clock - s.RailLeft >= RACESKATE_RELOCK_S; }

static void Ground(double dt, U32 input) {
    double fx, fz;
    Forward(s.Yaw, &fx, &fz);
    // speed along the board (negative: rolling back), the rest of the velocity bled off (the board goes where it points)
    double sp = s.Vx * fx + s.Vz * fz;
    const double asp = fabs(sp);
    // carve
    const double turn = RACESKATE_TURN_SLOW + (RACESKATE_TURN_FAST - RACESKATE_TURN_SLOW) * Clampd(asp / RACESKATE_PUSH_TOP, 0, 1);
    if (input & I_LEFT) s.Yaw += turn * dt;
    if (input & I_RIGHT) s.Yaw -= turn * dt;
    Forward(s.Yaw, &fx, &fz);
    // the thrust (Up drives the way the board points: rolled back down a slope, it slows the roll first), brake, the slope, drag
    if ((input & I_UP) && sp < RACESKATE_PUSH_TOP) sp += RACESKATE_PUSH * dt;
    if (input & I_DOWN) sp = sp > 0 ? fmax(0, sp - RACESKATE_BRAKE * dt) : fmin(0, sp + RACESKATE_BRAKE * dt);
    const double ahead = GroundY(s.X + fx * 48, s.Z + fz * 48), behind = GroundY(s.X - fx * 48, s.Z - fz * 48);
    const double slope = (ahead - behind) / 96.0;
    s.Pitch = atan(slope);
    sp -= RACESKATE_G * slope / sqrt(1 + slope * slope) * dt;
    sp -= sp * RACESKATE_DRAG * dt;
    // Dodge by a rail: onto it
    double t;
    const int ri = DodgeNow(input) ? RailNear(s.X, s.Y, s.Z, fx * sp, fz * sp, RACESKATE_RAIL_REACH, FALSE, &t) : -1;
    if (ri >= 0) { s.Vx = fx * sp; s.Vz = fz * sp; LockRail(ri, t, "Dodge by a rail"); return; }
    const double nx = s.X + fx * sp * dt, nz = s.Z + fz * sp * dt;
    // a quarter's curve (or a bowl's) ahead: onto it
    T_SK_FRAME f;
    double d, w;
    const int qi = QuarterUnder(nx, nz, s.Y, &f, &d, &w);
    if (qi >= 0) {
        const T_SK_QUARTER *q = &s_q[qi];
        const double into = fx * sp * f.Fx + fz * sp * f.Fz;   // > 0: away from the wall, into the park
        s.Quarter = qi;
        s.W = w;
        s.Vw = fx * sp * f.Tx + fz * sp * f.Tz;
        s.Vx = fx * sp; s.Vz = fz * sp;
        if (s.Y > q->Top - 64) {
            // from the deck over the coping: a drop-in, down the wall from its top
            if (into <= 0) { s.Quarter = -1; s.Vx = s.Vz = 0; return; }   // (backing off the deck's edge the wrong way: held)
            s.U = q->UTop - 1;
            s.Vu = -into;
            SetMode(SK_QUARTER, "drop-in");
            return;
        }
        s.U = CurveU(q, d);
        s.Vu = -into;
        SetMode(SK_QUARTER, "onto a quarter");
        return;
    }
    const double ny = GroundY(nx, nz);
    // a wall ahead: stop, or off at speed
    if (ny - s.Y > RACESKATE_STEP_UP) {
        if (asp > 1.5 * RACESKATE_UNITS_PER_M) Bail("into a wall");
        else { s.Vx = s.Vz = 0; }
        return;
    }
    const double vy = (ny - s.Y) / dt;
    // the ground falls away faster than he would: off its lip into the air, keeping his rise
    if (s.Vy > 0 && ny < s.Y + s.Vy * dt - RACESKATE_G * dt * dt * 0.5 - 4) {
        s.X = nx; s.Z = nz; s.Y += s.Vy * dt;
        s.Vx = fx * sp; s.Vz = fz * sp;
        TakeOff("off a lip");
        return;
    }
    if (ny < s.Y - 120) {   // off an edge: falling
        s.X = nx; s.Z = nz;
        s.Vx = fx * sp; s.Vz = fz * sp; s.Vy = 0;
        TakeOff("off an edge");
        return;
    }
    s.X = nx; s.Z = nz; s.Y = ny;
    s.Vx = fx * sp; s.Vz = fz * sp; s.Vy = vy;
    // Space: held crouches, let go pops
    const int space = (input & I_ACTION_M) != 0;
    if (space && !s.SpaceWas) s.CrouchFrom = TimerRefHR;
    if (!space && s.SpaceWas) {
        const double held = Clampd((double)(TimerRefHR - s.CrouchFrom) / RACESKATE_CROUCH_MS, 0, 1);
        s.Vy = (s.Vy > 0 ? s.Vy : 0) + RACESKATE_OLLIE_MIN + (RACESKATE_OLLIE_MAX - RACESKATE_OLLIE_MIN) * held;
        s.SpaceWas = space;
        TakeOff("ollie");
        return;
    }
    s.SpaceWas = space;
    Anim(asp > 0.3 * RACESKATE_UNITS_PER_M ? GEN_ANIM_MARCHE : GEN_ANIM_RIEN, ANIM_REPEAT);
}

// Where he is on the quarter now (U, W), his velocity from its speeds, and the board's pitch along the curve
static void PlaceOnQuarter(const T_SK_QUARTER *q, const T_SK_FRAME *f) {
    double d, h;
    const double arc = q->Radius * q->ThTop, th = s.U < arc ? s.U / q->Radius : q->ThTop;
    QuarterAt(q, s.U, &d, &h);
    s.X = f->Wx + f->Fx * d + f->Tx * s.W;
    s.Z = f->Wz + f->Fz * d + f->Tz * s.W;
    s.Y = QuarterFloor(q) + h;
    s.Vx = f->Fx * (-s.Vu * cos(th)) + f->Tx * s.Vw;
    s.Vz = f->Fz * (-s.Vu * cos(th)) + f->Tz * s.Vw;
    s.Vy = s.Vu * sin(th);
    // the board along the curve: nose up the wall when it points at the wall, down it when it points away
    double fx, fz;
    Forward(s.Yaw, &fx, &fz);
    s.Pitch = (fx * f->Fx + fz * f->Fz) < 0 ? th : -th;
}

static void Quarter(double dt, U32 input) {
    const T_SK_QUARTER *q = &s_q[s.Quarter];
    const double arc = q->Radius * q->ThTop;
    const double th = s.U < arc ? s.U / q->Radius : q->ThTop;
    const double vuWas = s.Vu;
    // gravity along the curve; a pump on it; carving along the wall
    s.Vu -= RACESKATE_G * sin(th) * dt;
    if ((input & I_UP) && s.U < arc) s.Vu += (s.Vu >= 0 ? 1 : -1) * RACESKATE_PUMP * cos(th) * dt;
    if (input & I_LEFT) s.Vw += RACESKATE_CARVE_WALL * dt;
    if (input & I_RIGHT) s.Vw -= RACESKATE_CARVE_WALL * dt;
    s.Vu -= s.Vu * RACESKATE_DRAG * dt;
    s.Vw -= s.Vw * RACESKATE_DRAG * dt;
    if (vuWas > 0 && s.Vu <= 0) {
        double d, h;
        QuarterAt(q, s.U, &d, &h);
        Log_Info("[skate] turned on the wall %.2f m up (its coping %.2f m)", h / RACESKATE_UNITS_PER_M, q->Height / RACESKATE_UNITS_PER_M);
    }
    // Dodge by the coping (or a rail along the wall): onto it
    double t;
    const int ri = DodgeNow(input) ? RailNear(s.X, s.Y, s.Z, s.Vx, s.Vz, RACESKATE_RAIL_REACH, FALSE, &t) : -1;
    if (ri >= 0) { LockRail(ri, t, "Dodge by the coping"); return; }
    s.U += s.Vu * dt;
    T_SK_FRAME f;
    double d, w;
    if (q->Bowl) {
        // round the bowl: along its wall, then the frame turned to where that brought him
        Frame(q, s.X, s.Z, &f, &d, &w);
        Frame(q, s.X + f.Tx * s.Vw * dt, s.Z + f.Tz * s.Vw * dt, &f, &d, &w);
        s.W = 0;
    } else {
        s.W += s.Vw * dt;
        Frame(q, s.X, s.Z, &f, &d, &w);
    }
    if (s.U <= 0) {
        // back down onto the floor: the ground's again, going out from the wall
        s.U = 0;
        PlaceOnQuarter(q, &f);
        s.Vy = 0;
        s.Quarter = -1;
        FaceTravel();
        SetMode(SK_GROUND, s.Fakie ? "off the quarter, fakie" : "off the quarter");
        return;
    }
    if (s.U >= q->UTop) {
        s.U = q->UTop;
        PlaceOnQuarter(q, &f);
        if (q->ThTop >= M_PI / 2 - 1e-6) {
            // past a vertical coping going up: straight up above it, coming back down the same wall
            s.Vx = f.Tx * s.Vw;
            s.Vz = f.Tz * s.Vw;
            s.Vy = s.Vu;
            TakeOff("off the coping");
        } else {
            TakeOff("off the lip");   // (a mini ramp's: out over the deck, or back in)
        }
        return;
    }
    if (fabs(s.W) > q->Length / 2) {
        // off the wall's end: into the air as he is
        PlaceOnQuarter(q, &f);
        TakeOff("off the end of the wall");
        return;
    }
    PlaceOnQuarter(q, &f);
    Anim(GEN_ANIM_MARCHE, ANIM_REPEAT);
}

static void Rail(double dt, U32 input) {
    const T_SK_RAIL *r = &s_rail[s.Rail];
    const double slope = (r->Y1 - r->Y0) / r->Len;
    s.Vt -= RACESKATE_G * slope / sqrt(1 + slope * slope) * dt;
    s.Vt -= (s.Vt >= 0 ? 1 : -1) * fmin(fabs(s.Vt) / dt, RACESKATE_RAIL_FRICTION) * dt;
    s.Vt -= s.Vt * RACESKATE_DRAG * dt;
    // the balance: drifts off, faster the longer he holds it; left/right bring it back
    const double held = s.Clock - s.RailFrom;
    s.Balance += s.Balance * (RACESKATE_BALANCE_RATE + RACESKATE_BALANCE_GROW * held) * dt;
    if (input & I_LEFT) s.Balance -= RACESKATE_BALANCE_KEY * dt;
    if (input & I_RIGHT) s.Balance += RACESKATE_BALANCE_KEY * dt;
    s.T += s.Vt * dt;
    s.X = r->X0 + r->Hx * s.T;
    s.Z = r->Z0 + r->Hz * s.T;
    s.Y = r->Y0 + (r->Y1 - r->Y0) * s.T / r->Len;
    s.Vx = r->Hx * s.Vt;
    s.Vz = r->Hz * s.Vt;
    s.Vy = s.Vt * slope;
    double fx, fz;
    Forward(s.Yaw, &fx, &fz);
    s.Pitch = atan(slope) * ((fx * r->Hx + fz * r->Hz) >= 0 ? 1 : -1);
    if (fabs(s.Balance) >= 1) {
        Log_Info("[skate] lost his balance after %.2f s on the %s", held, r->Kind == 2 ? "coping" : r->Kind == 1 ? "ledge" : "rail");
        Bail("off balance");
        return;
    }
    const int space = (input & I_ACTION_M) != 0;
    if (space && !s.SpaceWas) {
        s.SpaceWas = space;
        Log_Info("[skate] popped off after %.2f s grinding", held);
        s.Vy = (s.Vy > 0 ? s.Vy : 0) + RACESKATE_OLLIE_MIN;
        TakeOff("popped off the rail");
        return;
    }
    s.SpaceWas = space;
    if (s.T < 0 || s.T > r->Len) {
        Log_Info("[skate] off the end after %.2f s grinding", held);
        TakeOff("off the rail's end");
        return;
    }
}

static void Air(double dt, U32 input) {
    const double ease = 3.0 * dt;   // (the board brought level in the air: a third of a second from the vert)
    s.Pitch = fabs(s.Pitch) <= ease ? 0 : s.Pitch - (s.Pitch > 0 ? ease : -ease);
    if (input & I_LEFT) { s.Yaw += RACESKATE_SPIN * dt; s.SpinDone += RACESKATE_SPIN * dt; }
    if (input & I_RIGHT) { s.Yaw -= RACESKATE_SPIN * dt; s.SpinDone += RACESKATE_SPIN * dt; }
    s.Vy -= RACESKATE_G * dt;
    const double nx = s.X + s.Vx * dt, ny = s.Y + s.Vy * dt, nz = s.Z + s.Vz * dt;
    if (ny > s.AirTop) s.AirTop = ny;
    const double spins = s.SpinDone * 180.0 / M_PI;
    double t;
    // Dodge by a rail, or coming down onto one: onto it
    int ri = DodgeNow(input) ? RailNear(nx, ny, nz, s.Vx, s.Vz, RACESKATE_RAIL_REACH, FALSE, &t) : -1;
    if (ri < 0 && s.Vy < 0) ri = RailNear(s.X, s.Y, s.Z, s.Vx, s.Vz, RACESKATE_RAIL_LAND, TRUE, &t);
    if (ri >= 0) {
        const T_SK_RAIL *r = &s_rail[ri];
        const double ry = r->Y0 + (r->Y1 - r->Y0) * t / r->Len;
        if (ny <= ry || DodgeNow(input)) {
            s.X = r->X0 + r->Hx * t; s.Z = r->Z0 + r->Hz * t; s.Y = ry;
            LockRail(ri, t, "onto the rail");
            return;
        }
    }
    T_SK_FRAME f;
    double d, w;
    // back into a vertical wall's vert, coming down
    if (s.Vy < 0) {
        for (int i = 0; i < s_nbQ; i++) {
            const T_SK_QUARTER *q = &s_q[i];
            if (q->Scene != (S32)NumCube || q->ThTop < M_PI / 2 - 1e-6) continue;
            Frame(q, nx, nz, &f, &d, &w);
            // (within the deck's landing tolerance too: the deck behind the coping must not catch him first)
            if (fabs(w) > q->Length / 2 || d < -96 || d > 96 || ny > q->Top + 2 || s.Y < q->Top - 64) continue;
            if (!Along(f.Fx, f.Fz, RACESKATE_LAND_DEG)) { s.X = nx; s.Y = q->Top; s.Z = nz; Bail("sideways into the vert"); return; }
            s.Quarter = i;
            s.U = fmin(q->UTop - 1, q->UTop - (q->Top - ny));
            s.W = w;
            s.Vu = s.Vy;
            s.Vw = s.Vx * f.Tx + s.Vz * f.Tz;
            Log_Info("[skate] vert air: %.2f m over the coping, %.0f degrees turned", (s.AirTop - q->Top) / RACESKATE_UNITS_PER_M, spins);
            SetMode(SK_QUARTER, "back into the vert");
            return;
        }
    }
    const double g = GroundY(nx, nz);
    if (g - s.Y > RACESKATE_STEP_UP) {
        // the side of something higher in the way (a box, a deck): off it at speed, else stopped against it
        if (SpeedH() > 1.5 * RACESKATE_UNITS_PER_M) { Bail("into the side of something"); return; }
        s.Vx = s.Vz = 0;
        s.Y = ny;
        return;
    }
    if (s.Vy > 0 && ny <= g + 2) { s.X = nx; s.Z = nz; s.Y = fmax(ny, g); return; }   // (still rising off it)
    if (ny <= g + 2) {
        s.X = nx; s.Z = nz; s.Y = g;
        const int qi = QuarterUnder(nx, nz, g, &f, &d, &w);
        if (qi >= 0) {
            // onto a curve: the speed along its surface carried on, the rest lost in the landing
            const T_SK_QUARTER *q = &s_q[qi];
            const double th = asin(Clampd((q->Radius - d) / q->Radius, 0, 1));
            const double out = s.Vx * f.Fx + s.Vz * f.Fz;   // into the park
            const double vu = -out * cos(th) + s.Vy * sin(th), vw = s.Vx * f.Tx + s.Vz * f.Tz;
            const double hx = f.Fx * (-vu * cos(th)) + f.Tx * vw, hz = f.Fz * (-vu * cos(th)) + f.Tz * vw;
            const int ok = sqrt(hx * hx + hz * hz) < 0.8 * RACESKATE_UNITS_PER_M ? Along(f.Fx, f.Fz, RACESKATE_LAND_DEG) : Along(hx, hz, RACESKATE_LAND_DEG);
            if (!ok) { Bail("landed sideways on the wall"); return; }
            Log_Info("[skate] landed on a wall: %.2f m high, %.0f degrees turned, %.2f m/s along it", (s.AirTop - s.AirFrom) / RACESKATE_UNITS_PER_M,
                     spins, sqrt(vu * vu + vw * vw) / RACESKATE_UNITS_PER_M);
            s.Quarter = qi;
            s.U = CurveU(q, d);
            s.W = w;
            s.Vu = vu;
            s.Vw = vw;
            SetMode(SK_QUARTER, "landed on the wall");
            return;
        }
        if (!Lands(s.Vx, s.Vz)) { Bail("landed sideways"); return; }
        Log_Info("[skate] landed: %.2f m high, %.0f degrees turned, %.2f m/s", (s.AirTop - s.AirFrom) / RACESKATE_UNITS_PER_M, spins,
                 SpeedH() / RACESKATE_UNITS_PER_M);
        s.Vy = 0;
        FaceTravel();
        SetMode(SK_GROUND, s.Fakie ? "landed fakie" : "landed");
        return;
    }
    s.X = nx; s.Y = ny; s.Z = nz;
}

static void Fallen(double dt) {
    // down to the ground where he fell, then up again on the board
    const double g = GroundY(s.X, s.Z);
    if (s.Y > g) {
        s.Vy -= RACESKATE_G * dt;
        s.Y += s.Vy * dt;
        if (s.Y <= g) { s.Y = g; s.Vy = 0; }
    }
    s.Pitch = 0;
    if (s.Y <= g && TimerRefHR - s.Since >= RACESKATE_BAIL_MS) {
        s.Y = g;
        SetMode(SK_GROUND, "up again");
    }
}

// The lava's heat: on the ground over it (the board's field on it), faster the slower he goes; full, he burns as the game burns him
static int Heat(double dt) {
    if ((s.Mode == SK_GROUND || s.Mode == SK_BAIL) && OnLava(s.X, s.Z)) {
        const double was = s.Heat;
        s.Heat += RACESKATE_HEAT_SLOW / (1 + SpeedH() / RACESKATE_UNITS_PER_M) * dt;
        if (was < 0.5 && s.Heat >= 0.5) Log_Info("[skate] lava: the heat half way");
        if (s.Heat >= 1) {
            Log_Info("[skate] lava: burnt at %.2f m/s", SpeedH() / RACESKATE_UNITS_PER_M);
            s.Heat = 1;
            SetMode(SK_BURNT, "the lava");
            // (as the game's own lava burns him: OBJECT.CPP GereCodesJeu)
            T_OBJET *hero = &ListObjet[NUM_PERSO];
            InitBody(GEN_BODY_FEU, NUM_PERSO);
            InitAnim(GEN_ANIM_FEU, ANIM_FINAL, NUM_PERSO);
            ClearRealAngle(hero);
            hero->Flags |= OBJ_IN_WATER;
            FlagWater = TRUE;
            hero->Move = NO_MOVE;
            hero->LifePoint = -1;
            hero->Flags |= NO_SHADOW;
            return TRUE;
        }
    } else if (s.Heat > 0) {
        s.Heat = fmax(0, s.Heat - RACESKATE_HEAT_COOL * dt);
    }
    return FALSE;
}

S32 RaceSkate_Frame(S32 oldx, S32 oldy, S32 oldz, S32 *nx, S32 *ny, S32 *nz) {
    (void)oldx; (void)oldy; (void)oldz;
    T_OBJET *hero = &ListObjet[NUM_PERSO];
    if (!RaceSkate_On()) {
        if (s.Mode != SK_OFF && s.Mode != SK_BURNT) { SetMode(SK_OFF, "park mode over"); hero->Obj.Alpha = 0; }
        if (s.Mode == SK_BURNT && hero->GenAnim != GEN_ANIM_FEU) { s.Mode = SK_OFF; hero->Obj.Alpha = 0; }
        return FALSE;
    }
    // first frame, or a new cube (the game moved him into its frame): start again from where he stands, keeping his speed
    if (s.Mode == SK_OFF || s.Mode == SK_BURNT) Start(hero);
    else if (s.Cube == (S32)NumCube && (abs(hero->Obj.X - s.OutX) > 100 || abs(hero->Obj.Z - s.OutZ) > 100 || abs(hero->Obj.Y - s.OutY) > 300)) {
        // put somewhere else by the game (a script, the console's teleport): on the board there, stopped
        Log_Info("[skate] moved by the game: %d %d %d -> %d %d %d", (int)s.OutX, (int)s.OutY, (int)s.OutZ, (int)hero->Obj.X, (int)hero->Obj.Y, (int)hero->Obj.Z);
        Start(hero);
    } else if (s.Cube != (S32)NumCube) {
        const double vx = s.Vx, vz = s.Vz, vy = s.Vy, yaw = s.Yaw;
        const int mode = s.Mode == SK_QUARTER ? SK_GROUND : s.Mode == SK_RAIL ? SK_AIR : s.Mode;
        s.X = hero->Obj.X; s.Y = hero->Obj.Y - RACESKATE_HOVER; s.Z = hero->Obj.Z;
        s.Vx = vx; s.Vz = vz; s.Vy = vy; s.Yaw = yaw; s.Cube = NumCube; s.Quarter = s.Rail = -1;
        s.Mode = mode;
        Log_Info("[skate] into scene %d, %s", (int)NumCube, s_modeName[mode]);
    }
    double dt = (TimerRefHR - s.Last) / 1000.0;
    s.Last = TimerRefHR;
    if (dt <= 0) dt = 0;
    if (dt > 0.05) dt = 0.05;
    const U32 input = Input;
    // four steps a frame: a fast board on a tight curve keeps to it
    for (int k = 0; k < 4 && dt > 0; k++) {
        const double h = dt / 4;
        s.Clock += h;
        switch (s.Mode) {
        case SK_GROUND: Ground(h, input); break;
        case SK_QUARTER: Quarter(h, input); break;
        case SK_AIR: Air(h, input); break;
        case SK_RAIL: Rail(h, input); break;
        case SK_BAIL: Fallen(h); break;
        }
        s.DodgeWas = (input & I_ESQUIVE) != 0;
        if (s.Mode == SK_BURNT || Heat(h)) break;
    }
    if (s.Mode == SK_BURNT) {
        hero->Obj.Alpha = 0;
        *nx = s.OutX = (S32)floor(s.X + 0.5); *ny = s.OutY = (S32)floor(s.Y + 0.5); *nz = s.OutZ = (S32)floor(s.Z + 0.5);
        return TRUE;
    }
    hero->Obj.Beta = BetaOfYaw(s.Yaw);
    hero->Obj.Alpha = s.Mode == SK_BAIL ? 0 : BetaOfYaw(s.Pitch * RACESKATE_PITCH_SIGN);
    *nx = s.OutX = (S32)floor(s.X + 0.5);
    *ny = s.OutY = (S32)floor(s.Y + 0.5) + RACESKATE_HOVER;
    *nz = s.OutZ = (S32)floor(s.Z + 0.5);
    if (s_trace && TimerRefHR - s.TraceAt >= (U32)(s_trace >= 20 ? s_trace : 500)) {
        s.TraceAt = TimerRefHR;
        Log_Info("[skate] %s at %.0f %.0f %.0f speed %.2f m/s up %.2f m/s yaw %d pitch %d%s", s_modeName[s.Mode], s.X, s.Y, s.Z,
                 SpeedH() / RACESKATE_UNITS_PER_M, s.Vy / RACESKATE_UNITS_PER_M, BetaOfYaw(s.Yaw), hero->Obj.Alpha,
                 s.Mode == SK_RAIL ? " (rail)" : "");
        if (s.Mode == SK_RAIL) Log_Info("[skate]   balance %.2f", s.Balance);
        if (s.Heat > 0) Log_Info("[skate]   heat %.2f", s.Heat);
    }
    return TRUE;
}
