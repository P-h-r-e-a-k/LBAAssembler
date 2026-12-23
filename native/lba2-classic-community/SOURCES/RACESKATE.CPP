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
// Tricks (milestone 2) -- the keys as the research brief maps them (E:/dump/TEMP/nov30/skate/research.md 4.4):
//   - in the air: Throw (Alt) + a direction flips the board (Left kickflip, Right heelflip, Down pop shove-it, Up impossible, the
//     diagonals the varial flip, hardflip, 360 flip and laser flip) -- landed before it is round, a bail; Action (W) + a direction
//     grabs it, held as long as Action is (Up nosegrab, Down tailgrab, Left indy, Right melon, diagonals mute, Christ air, method,
//     stalefish); the direction is the trick's as Throw or Action goes down (or just after), then left/right spin again, so a grab
//     can be spun. Spins count in 180s (FS left, BS right; from fakie the half-cab and caballerial); a backside 540 off the vert with a
//     mute is the McTwist, five 180s the 900.
//   - on a rail: the direction held as he locks on picks the grind (none 50-50, Up nosegrind, Down 5-0, Left boardslide, Right
//     lipslide, diagonals crooked, smith, feeble, bluntslide).
//   - on the ground: Dodge + Up a manual, Dodge + Down a nose manual, held -- its balance on Up/Down; they keep a combo going.
//   - at a vertical coping, slowly: Action -- an axle stall (none), invert (Up), rock to fakie (Down), nose/tail stall (Left/Right),
//     eggplant, handplant, blunt to fakie, disaster on the diagonals.
//   - Dodge just before landing back on a wall: a revert, riding out forward and the combo kept going to the next wall.
//   A combo adds each trick's points and one to its multiplier (the same trick again worth half as much each time); it pays out
//   once he has ridden on RACESKATE_COMBO_QUIET_S with nothing going, and a bail loses it. The score and the combo are on screen.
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
//   skate_disc=<cx> <cz> <r> <y>                   the same in a circle of r round (cx, cz): a bowl's deck, its ground sunk under it
//   skate_quarter=<x> <z> <coping y> <length> <facing beta> <radius> <vert> [<deck>]
//       the coping's middle at (x, z); the riding face looks along beta (0..4095); the wall runs <length> across it; a circle of
//       <radius> rises from the floor (coping y - radius - vert) to vertical, then <vert> straight up; a deck <deck> deep behind it.
//       A negative vert stops the circle short of vertical: a mini ramp's wall (radius + vert high).
//   skate_bowl=<cx> <cz> <coping y> <rim> <depth> <radius>
//       a round bowl sunk in the floor: its coping a circle of <rim> round (cx, cz), <depth> down to its flat bottom, its wall a
//       circle of <radius> (vertical at the top where depth is more than radius). Bowls may overlap (a kidney): the deeper is the
//       ground, and a wall another bowl cuts away is left into the air.
//   skate_box=<x0> <z0> <x1> <z1> <top y> <bank>   a funbox, ledge or manual pad top; its sides slope over <bank> (0: upright)
//   skate_bank=<x0> <z0> <x1> <z1> <y0> <y1> <axis>  a plane ramp rising from y0 to y1 along x (axis 0) or z (axis 1)
//   skate_rail=<x0> <y0> <z0> <x1> <y1> <z1> <kind>  a grind line: 0 a rail, 1 a ledge's edge, 2 a coping, 3 a mine-cart track (its
//       middle: the board slides across both its rails, steadier). A rail that starts where another ends (or goes on in the next
//       cube) carries the grind on: a bent handrail, a track round a corner.
//   skate_lava=<x0> <z0> <x1> <z1>                 lava under the board: the heat builds
//   skate_trace=1    a line in the log every half second while he rides (the harness's checks); 20 or more: every that many ms
//   skate_steady=1   the balance on a rail holds (the harness's: a ride along a long line without a hand on left/right)
// Milestone 5 (the park's coach and its people -- LBA Assembler, Terrain/SkatePark and RaceTrackStory.SkatePark):
//   skate_goals=<var>                              the coach's goals' game variable: 0 none given yet, k the k-th going, past the last
//                                                  all done -- the next given as each is done ("Goal!" on screen)
//   skate_goal=<kind> <a> <b>|<trick>|<title>      the next goal: combo (a combo worth a points), tricks (a combo of a tricks), trick
//                                                  (a trick whose name has <trick> in it, landed in a combo), grind (one grind b
//                                                  seconds long on a rail of kind a, -1 any), air (a vert air a metres high), manual
//                                                  (a manual a seconds long); its title on the screen
//   skate_path=<id> <x> <z> [<hop>]                a point of a skater's loop (the scene's that skate_scene= named): on the park's own
//                                                  ground, an ollie <hop> high from it
//   skate_rider=<path> <actor> <board> <speed> <start>   a Wannie skater carried round a loop at <speed> units a second, <start>
//                                                  (thousandths) of the way round to begin, its board an actor of its own under it
//   skate_cheer=<sample>                           the crowd's cheer (SAMPLES.HQR): a goal done, a combo of RACESKATE_CHEER_PTS or more
//   skate_sounds=<landing> <grind>                 the board's sounds (SAMPLES.HQR): a clack as it lands, a scrape looped on a rail
// A gap over the lava (an air from off it, over it, down off it again) is a trick, the Lava Gap.

#include <math.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include "C_EXTERN.H"
#include "COMMON.H"
#include "INPUT.H"
#include "DIRECTORIES.H"
#include "RACEMOD.H"
#include "RACESKATE.H"
#include "RACETX.H"     // (the park's lines in the game's language)
#include "AMBIANCE.H"   // HQ_MixSample: the goal's sound
#include "3DEXT/MAPTOOLS.H"
#include <3D/CAMERA.H>
#include <3D/LROT2D.H>
#include <SYSTEM/LOG.H>
#include <SVGA/BOX.H>
#include <SVGA/CLIP.H>
#include <SVGA/DIRTYBOX.H>
#include <SVGA/FONT.H>
#include <SVGA/SCREEN.H>
#include "FLOW.H"   // GpuOverlay_Black: the text's shadow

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
#define RACESKATE_CLIMB_REACH 64                             // ... and ground ahead rising more than RACESKATE_MAX_CLIMB times this
#define RACESKATE_MAX_CLIMB 1.2                              //     far (50 degrees) a wall too, at any frame rate (the rock round a park)
#define RACESKATE_HOVER 24                                   // the board's height over what it rides
#define RACESKATE_RAIL_REACH 200                             // Dodge locks onto a rail this near (across it)
#define RACESKATE_RAIL_LAND 120                              // ... and a rail landed on from above, this near
#define RACESKATE_RELOCK_S 0.35                              // no rail locked onto for this long after leaving one
#define RACESKATE_POP_SIDE (1.0 * RACESKATE_UNITS_PER_M)     // popped off a rail: this fast off to the side
#define RACESKATE_RAIL_MIN (0.5 * RACESKATE_UNITS_PER_M)     // a grind needs this much speed along the rail
#define RACESKATE_RAIL_DEG 40.0                              // going along the rail within this
#define RACESKATE_RAIL_FRICTION (0.4 * RACESKATE_UNITS_PER_M) // a grind's slowing, units/s^2
#define RACESKATE_BALANCE_RATE 1.1                           // the balance's drift (per second, of itself), and its growth with time
#define RACESKATE_BALANCE_GROW 0.5
#define RACESKATE_BALANCE_KEY 1.6                            // left/right on a rail, per second
#define RACESKATE_TRACK_DRIFT 0.3                            // ... across a mine-cart track's two rails: its drift, not growing
#define RACESKATE_TRACK_FRICTION (0.2 * RACESKATE_UNITS_PER_M) // ... and its slowing (long and level along a park's rim: 0.4 stopped him half way)
#define RACESKATE_RAIL_STALL (0.25 * RACESKATE_UNITS_PER_M)  // stopped on a level rail: off it
#define RACESKATE_RAIL_JOIN 48                               // a rail this near where one ends (and his way along it) carries the grind on
#define RACESKATE_HEAT_SLOW 1.2                              // the lava's heat per second standing; at speed v m/s: / (1 + v)
#define RACESKATE_HEAT_COOL 0.5                              // per second off the lava
#define RACESKATE_MAX_SCENES 8
#define RACESKATE_MAX_QUARTERS 64
#define RACESKATE_MAX_BOXES 64
#define RACESKATE_MAX_BANKS 32
#define RACESKATE_MAX_FLOORS 16
#define RACESKATE_MAX_RAILS 128
#define RACESKATE_MAX_LAVAS 16
#define RACESKATE_PITCH_SIGN 1                               // the hero's Alpha for the nose up (the renderer's way round)
#define RACESKATE_OLLIE_GEN 200                              // the rider's ollie (RACEMOD.CPP RACE_OLLIE_GEN: the story's animation)
#define RACESKATE_PICK_S 0.12                                // a flip's or a grab's direction: held as Throw/Action goes down, or this soon after
#define RACESKATE_FLIP_LEEWAY_S 0.06                         // a flip this near round at the landing is round
#define RACESKATE_COMBO_QUIET_S 0.5                          // a combo pays out after this long riding with nothing going
#define RACESKATE_REVERT_S 0.25                              // Dodge this soon before landing back on a wall: a revert ...
#define RACESKATE_REVERT_GRACE_S 2.0                         // ... and the combo kept going this long, to the next wall
#define RACESKATE_LIP_GRACE_S 1.6                            // after a lip trick, the same
#define RACESKATE_LIP_REACH 200                              // a lip trick: Action this near the coping along the wall ...
#define RACESKATE_LIP_FAST (2.5 * RACESKATE_UNITS_PER_M)     // ... going up it slower than this
#define RACESKATE_LIP_MAX_S 3.0                              // a stall held at most this long
#define RACESKATE_ROCK_S 0.45                                // a rock (to fakie): this long on the coping
#define RACESKATE_MANUAL_MIN (0.5 * RACESKATE_UNITS_PER_M)   // a manual: going at least this fast
#define RACESKATE_HELD_PTS 150                               // a grab, a grind, a stall, a manual: points a second held
#define RACESKATE_MAX_COMBO 32
#define RACESKATE_MAX_GOALS 16
#define RACESKATE_GOAL_MS 3500                               // "Goal!" this long on the screen
#define RACESKATE_GAP_PTS 250                                // the Lava Gap's points
#define RACESKATE_CHEER_PTS 2000                             // the crowd cheers a combo worth this much
#define RACESKATE_MAX_PATHS 8
#define RACESKATE_PATH_POINTS 48
#define RACESKATE_MAX_RIDERS 12
#define RACESKATE_RIDER_DECK 74                              // a skater's feet over the ground: the board's deck, its wheels under it
#define RACESKATE_RIDER_BOARD 8                              // the board's own place over the ground (its wheels' foot)
#define RACESKATE_HOP_LEN 900.0f                             // a skater's ollie: this far along its loop
#define RACESKATE_RIDER_LOOK 450.0f                          // a skater stops for Twinsen this near ahead of it ...
#define RACESKATE_RIDER_CLEAR 380.0f                         // ... within this across
#define RACESKATE_GOLD (6 * 16 + 13)                         // the display's colours (the race HUD's: RACEMOD.CPP)
#define RACESKATE_RED (4 * 16 + 10)

enum { SK_OFF, SK_GROUND, SK_QUARTER, SK_AIR, SK_RAIL, SK_BAIL, SK_BURNT, SK_LIP };
static const char *const s_modeName[] = {"off", "ground", "quarter", "air", "rail", "bail", "burnt", "lip"};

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
typedef struct { int Scene; double X0, Z0, X1, Z1, Y, R; } T_SK_FLOOR;   // (R > 0: a disc of R round (X0, Z0))
typedef struct { int Scene, Kind; double X0, Y0, Z0, X1, Y1, Z1, Hx, Hz, Len; } T_SK_RAIL;
typedef struct { int Scene; double X0, Z0, X1, Z1; } T_SK_LAVA;

static int s_scenes[RACESKATE_MAX_SCENES], s_nbScenes = 0, s_trace = 0, s_steady = 0, s_shapeScene = -1;
static T_SK_QUARTER s_q[RACESKATE_MAX_QUARTERS];
static T_SK_BOX s_box[RACESKATE_MAX_BOXES];
static T_SK_BANK s_bank[RACESKATE_MAX_BANKS];
static T_SK_FLOOR s_floor[RACESKATE_MAX_FLOORS];
static T_SK_RAIL s_rail[RACESKATE_MAX_RAILS];
static T_SK_LAVA s_lava[RACESKATE_MAX_LAVAS];
static int s_nbQ = 0, s_nbBox = 0, s_nbBank = 0, s_nbFloor = 0, s_nbRail = 0, s_nbLava = 0;

// The rider: where he is (the game's units, kept as doubles between frames), how fast, which way the board points.
static struct {
    int Mode, Cube, Quarter, Rail, RailLast;
    double X, Y, Z, Vx, Vy, Vz, Yaw;
    double U, W, Vu, Vw;          // on a quarter: along its curve from the floor (U), along the wall (W), and their speeds
    double T, Vt, Balance, RailFrom, RailLeft;   // on a rail: along it from its start, the speed along it, the balance (-1..1), when locked, when last left (s)
    double SpinDone, AirTop, AirFrom;
    double Pitch;                 // the board's nose up (radians) along what it rides: drawn as the hero's Alpha
    double Slope;                 // on the ground: its slope along the board last frame (rise over run) ...
    int SlopeOn;                  // ... and whether he was on the ground then
    double Heat;                  // the lava's heat, 0..1
    double Clock;                 // seconds ridden (the rail's balance)
    S32 Last, CrouchFrom, Since, TraceAt;
    S32 OutX, OutY, OutZ;         // where the board put him last frame
    int SpaceWas, DodgeWas, Fakie;
    // the tricks
    int Stance, TakeoffStance;    // 0 regular, 1 fakie (switched by each landing that turns him round)
    int Manual;                   // on the ground: 0, 1 a manual, 2 a nose manual
    double ManBal, ManFrom;
    int Flip, Grab, Grind, Lip;   // the flip turning now, the grab held, the grind he is in, the lip trick (-1: none; else a SKD_ direction)
    double FlipLeft, GrabFrom, GrindFrom, LipFrom, PickUntil;
    int PickFlip, PickGrab;       // Throw / Action down, the direction not picked yet
    int AirTricks, AirVert, AirMute, AirOllie, AirLastFlip, AirFlips;   // this air's: tricks, off a vertical coping, a mute, an ollie, the last flip and how many
    double SpinNet;               // this air's turning, left +
    double DodgeAt, Grace;        // when Dodge last went down; the combo kept going until then
    int ThrowWas, ActWas;
    int AirLava;                  // this air: -1 taken off over the lava, 1 over it since, 0 neither (a Lava Gap landed off it)
    int GrindKind;                // the grind's rail's kind (the coach's grind goals)
} s;

// ---- the tricks ----
typedef struct { const char *Name; int Points; double Time; } T_SK_TRICKDEF;
// The directions held: none, up, down, left, right, and the diagonals
enum { SKD_NONE, SKD_UP, SKD_DOWN, SKD_LEFT, SKD_RIGHT, SKD_UL, SKD_UR, SKD_DL, SKD_DR };
static int DirOf(U32 input) {
    const int u = (input & I_UP) != 0, d = (input & I_DOWN) != 0, l = (input & I_LEFT) != 0, r = (input & I_RIGHT) != 0;
    if (u && !d) return l && !r ? SKD_UL : r && !l ? SKD_UR : SKD_UP;
    if (d && !u) return l && !r ? SKD_DL : r && !l ? SKD_DR : SKD_DOWN;
    return l && !r ? SKD_LEFT : r && !l ? SKD_RIGHT : SKD_NONE;
}
// Flips (Throw + a direction; none: the kickflip): the board's turn takes Time
static const T_SK_TRICKDEF s_flips[9] = {{"Kickflip", 100, 0.40},    {"Impossible", 250, 0.50}, {"Pop Shove-it", 100, 0.35},
                                         {"Kickflip", 100, 0.40},    {"Heelflip", 100, 0.40},   {"360 Flip", 300, 0.55},
                                         {"Laser Flip", 350, 0.60},  {"Varial Flip", 175, 0.45}, {"Hardflip", 250, 0.50}};
// Grabs (Action + a direction; none: the indy): held, worth more the longer
static const T_SK_TRICKDEF s_grabs[9] = {{"Indy", 100, 0}, {"Nosegrab", 100, 0}, {"Tailgrab", 100, 0}, {"Indy", 100, 0}, {"Melon", 100, 0},
                                         {"Mute", 150, 0}, {"Christ Air", 300, 0}, {"Method", 150, 0}, {"Stalefish", 150, 0}};
// Grinds and slides (the direction held as he locks on); the slides ride across the rail
static const T_SK_TRICKDEF s_grinds[9] = {{"50-50", 100, 0},         {"Nosegrind", 150, 0},   {"5-0", 150, 0},
                                          {"Boardslide", 150, 0},    {"Lipslide", 200, 0},    {"Crooked Grind", 200, 0},
                                          {"Smith Grind", 250, 0},   {"Feeble Grind", 250, 0}, {"Bluntslide", 300, 0}};
static int Slide(int g) { return g == SKD_LEFT || g == SKD_RIGHT || g == SKD_DR; }
static const char *RailName(int kind) { return kind == 3 ? "track" : kind == 2 ? "coping" : kind == 1 ? "ledge" : "rail"; }
// Lip tricks on a vertical coping (Action reaching it slowly); the rocks are a moment, back in backward
static const T_SK_TRICKDEF s_lips[9] = {{"Axle Stall", 150, 0}, {"Invert", 500, 0},    {"Rock to Fakie", 200, 0},
                                        {"Nose Stall", 150, 0}, {"Tail Stall", 150, 0}, {"Eggplant", 600, 0},
                                        {"Handplant", 500, 0},  {"Blunt to Fakie", 250, 0}, {"Disaster", 250, 0}};
static int Rock(int l) { return l == SKD_DOWN || l == SKD_DL; }
static int Upside(int l) { return l == SKD_UP || l == SKD_UL || l == SKD_UR; }

// The combo going: its tricks, their points added up and its multiplier
typedef struct { char Name[40]; int Points; } T_SK_DONE;
static struct { T_SK_DONE Item[RACESKATE_MAX_COMBO]; int Nb, Base, Mult; double QuietFrom; } s_combo;
static int s_score = 0, s_best = 0, s_paid = 0;
static S32 s_paidAt = -100000, s_lostAt = -100000;

static void AddTrick(const char *name, int points, int mult) {
    // (the same trick again in one combo: worth half as much each time)
    int k = 0;
    for (int i = 0; i < s_combo.Nb; i++)
        if (!strcmp(s_combo.Item[i].Name, name)) k++;
    int pts = points >> (k < 4 ? k : 4);
    if (pts < 1) pts = 1;
    if (s_combo.Nb < RACESKATE_MAX_COMBO) {
        snprintf(s_combo.Item[s_combo.Nb].Name, sizeof(s_combo.Item[0].Name), "%s", name);
        s_combo.Item[s_combo.Nb].Points = pts;
        s_combo.Nb++;
    }
    s_combo.Base += pts;
    s_combo.Mult += mult;
    s_combo.QuietFrom = s.Clock;
    if (s.Mode == SK_AIR) s.AirTricks++;
    Log_Info("[skate] trick: %s %d (combo %d x %d)", name, pts, s_combo.Base, s_combo.Mult > 0 ? s_combo.Mult : 1);
}
// The combo's last tricks' names, " + " between them
static void ComboNames(char *out, size_t size, int last) {
    out[0] = 0;
    const int from = s_combo.Nb > last ? s_combo.Nb - last : 0;
    for (int i = from; i < s_combo.Nb; i++) {
        const size_t n = strlen(out);
        snprintf(out + n, size - n, "%s%s", i > from ? " + " : "", s_combo.Item[i].Name);
    }
}
// The coach's goals (skate_goals=, skate_goal=): the one going is the game variable's, 1 the first; each done, the variable goes on to
// the next -- "Goal!" and its title on the screen, the found-it sound -- and the coach's word changes with it (RaceTrackStory.SkatePark)
enum { SKG_COMBO, SKG_TRICKS, SKG_TRICK, SKG_GRIND, SKG_AIR, SKG_MANUAL };
static const char *const s_goalKind[] = {"combo", "tricks", "trick", "grind", "air", "manual"};
typedef struct { int Kind; double A, B; char Trick[32], Title[80]; } T_SK_GOAL;
static T_SK_GOAL s_goal[RACESKATE_MAX_GOALS];
static int s_nbGoal = 0, s_goalVar = -1, s_cheer = -1;
static void Cheer(void) {
    if (s_cheer >= 0) HQ_MixSample(s_cheer, 0x1000, 0, 1, 64, 110);
}
// The board's sounds (skate_sounds=): a clack as it lands, a scrape looped while it grinds
static int s_landSample = -1, s_grindSample = -1;
static U32 s_grindHum = 0xFFFFFFFFu;   // the scrape's handle (none: 0xFFFFFFFF)
static int s_grindOn = 0;
static void GrindHum(int on) {
    if (on && s_grindSample >= 0) {
        if (!s_grindOn) Log_Info("[skate] the grind's scrape (sample %d) on", s_grindSample);
        s_grindOn = 1;
        // (repeat 0: looped until stopped; a driver that plays nothing gives no handle, and it isn't asked again this grind)
        if (s_grindHum != 0xFFFFFFFFu && IsSamplePlaying(s_grindHum)) return;
        if (s_grindHum == 0xFFFFFFFFu && !Sample_DriverPlaysSound()) return;
        const U32 h = HQ_MixSample(s_grindSample, 0x1000, 0, 0, 64, 92);
        s_grindHum = h == 0 || h == 0xFFFFFFFFu ? 0xFFFFFFFFu : h;
    } else if (s_grindOn) {
        Log_Info("[skate] the grind's scrape off");
        s_grindOn = 0;
        if (s_grindHum != 0xFFFFFFFFu) StopOneSample(s_grindHum);
        s_grindHum = 0xFFFFFFFFu;
    }
}
static S32 s_goalAt = -100000;
static char s_goalMet[80];
static const T_SK_GOAL *GoalNow(void) {
    if (s_goalVar < 0 || s_goalVar >= MAX_VARS_GAME) return NULL;
    const int k = ListVarGame[s_goalVar];
    return k >= 1 && k <= s_nbGoal ? &s_goal[k - 1] : NULL;
}
// A trick or a combo just done, against the goal going: done, the next one's (one a frame: a combo that does two goals at once does the
// first)
static void GoalCheck(int kind, double a, double b, const char *name) {
    const T_SK_GOAL *g = GoalNow();
    if (!g || g->Kind != kind || s_goalAt == TimerRefHR) return;
    int met = 0;
    if (kind == SKG_TRICK) met = name && g->Trick[0] && strstr(name, g->Trick) != NULL;
    else if (kind == SKG_GRIND) met = (g->A < 0 || (int)g->A == (int)a) && b >= g->B;
    else met = a >= g->A;
    if (!met) return;
    snprintf(s_goalMet, sizeof(s_goalMet), "%s", g->Title);
    ListVarGame[s_goalVar]++;
    s_goalAt = TimerRefHR;
    HQ_MixSample(SAMPLE_FOUND_OBJ, 0x1000, 0, 1, 64, 127);
    Cheer();
    Log_Info("[skate] goal %d of %d done: %s", ListVarGame[s_goalVar] - 1, s_nbGoal, g->Title);
}
static void ComboPay(void) {
    if (!s_combo.Nb) return;
    const int mult = s_combo.Mult > 0 ? s_combo.Mult : 1, total = s_combo.Base * mult;
    s_score += total;
    if (total > s_best) s_best = total;
    char names[512];
    ComboNames(names, sizeof(names), RACESKATE_MAX_COMBO);
    Log_Info("[skate] combo: %d x %d = %d (score %d, best %d): %s", s_combo.Base, mult, total, s_score, s_best, names);
    s_paid = total;
    s_paidAt = TimerRefHR;
    // (the coach's goal going: a combo worth so much, so many tricks in one, a trick by name landed in it)
    GoalCheck(SKG_COMBO, total, 0, NULL);
    GoalCheck(SKG_TRICKS, s_combo.Nb, 0, NULL);
    for (int i = 0; i < s_combo.Nb; i++) GoalCheck(SKG_TRICK, 0, 0, s_combo.Item[i].Name);
    // (the crowd: a big combo cheered -- once, a goal's done with it)
    if (total >= RACESKATE_CHEER_PTS && s_goalAt != TimerRefHR) Cheer();
    memset(&s_combo, 0, sizeof(s_combo));
}
static void ComboLose(const char *why) {
    if (s_combo.Nb) {
        char names[512];
        ComboNames(names, sizeof(names), RACESKATE_MAX_COMBO);
        Log_Info("[skate] combo lost (%s): %d x %d: %s", why, s_combo.Base, s_combo.Mult > 0 ? s_combo.Mult : 1, names);
    }
    s_lostAt = TimerRefHR;
    memset(&s_combo, 0, sizeof(s_combo));
}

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
    if (s.Mode != mode) s.SlopeOn = 0;
    // (down from the air onto the ground or a wall: the board's clack, louder the harder it comes down)
    if (s.Mode == SK_AIR && (mode == SK_GROUND || mode == SK_QUARTER) && s_landSample >= 0) {
        const int vol = 70 + (int)(fabs(s.Vy) / RACESKATE_UNITS_PER_M * 8);
        HQ_MixSample(s_landSample, 0x1000, 0, 1, 64, vol > 127 ? 127 : vol);
    }
    s.Mode = mode;
    s.Since = TimerRefHR;
}

// The park's skaters' loops and the skaters on them (skate_path=, skate_rider=: RaceSkate_People)
typedef struct { int Id, Scene, N; float X[RACESKATE_PATH_POINTS], Z[RACESKATE_PATH_POINTS], Hop[RACESKATE_PATH_POINTS], S[RACESKATE_PATH_POINTS + 1]; } T_SK_PATH;
typedef struct { int Path, Actor, Board; float Speed, V, S; } T_SK_RIDER;
static T_SK_PATH s_path[RACESKATE_MAX_PATHS];
static T_SK_RIDER s_rider[RACESKATE_MAX_RIDERS];
static int s_nbPath = 0, s_nbRider = 0;

static int s_parkFileTried = 0;
void RaceSkate_Reset(void) {
    s_nbScenes = s_nbQ = s_nbBox = s_nbBank = s_nbFloor = s_nbRail = s_nbLava = 0;
    s_nbGoal = 0;
    s_goalVar = -1;
    s_cheer = -1;
    s_landSample = s_grindSample = -1;
    GrindHum(0);
    s_nbPath = s_nbRider = 0;
    s_parkFileTried = 0;
    s_trace = 0;
    s_steady = 0;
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
        f.R = 0;
        if (sscanf(v, "%lf %lf %lf %lf %lf", &f.X0, &f.Z0, &f.X1, &f.Z1, &f.Y) == 5) s_floor[s_nbFloor++] = f;
    } else if (!strcmp(key, "skate_disc") && s_nbFloor < RACESKATE_MAX_FLOORS) {
        T_SK_FLOOR f;
        f.Scene = s_shapeScene;
        f.X1 = f.Z1 = 0;
        if (sscanf(v, "%lf %lf %lf %lf", &f.X0, &f.Z0, &f.R, &f.Y) == 4 && f.R > 0) s_floor[s_nbFloor++] = f;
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
    } else if (!strcmp(key, "skate_cheer")) {
        s_cheer = atoi(v);
    } else if (!strcmp(key, "skate_sounds")) {
        sscanf(v, "%d %d", &s_landSample, &s_grindSample);
    } else if (!strcmp(key, "skate_goals")) {
        s_goalVar = atoi(v);
    } else if (!strcmp(key, "skate_goal") && s_nbGoal < RACESKATE_MAX_GOALS) {
        T_SK_GOAL g;
        char kind[16];
        memset(&g, 0, sizeof(g));
        const char *bar = strchr(v, '|'), *bar2 = bar ? strchr(bar + 1, '|') : NULL;
        if (bar2 && sscanf(v, "%15s %lf %lf", kind, &g.A, &g.B) == 3) {
            g.Kind = -1;
            for (int k = 0; k < (int)(sizeof(s_goalKind) / sizeof(s_goalKind[0])); k++)
                if (!strcmp(kind, s_goalKind[k])) g.Kind = k;
            const int n = (int)(bar2 - bar - 1);
            snprintf(g.Trick, sizeof(g.Trick), "%.*s", n < (int)sizeof(g.Trick) - 1 ? n : (int)sizeof(g.Trick) - 1, bar + 1);
            snprintf(g.Title, sizeof(g.Title), "%s", bar2 + 1);
            if (g.Kind >= 0) s_goal[s_nbGoal++] = g;
        }
    } else if (!strcmp(key, "skate_path")) {
        int id;
        float x, z, hop = 0;
        if (sscanf(v, "%d %f %f %f", &id, &x, &z, &hop) >= 3) {
            int k = 0;
            while (k < s_nbPath && s_path[k].Id != id) k++;
            if (k == s_nbPath && s_nbPath < RACESKATE_MAX_PATHS) { memset(&s_path[k], 0, sizeof(s_path[k])); s_path[k].Id = id; s_path[k].Scene = s_shapeScene; s_nbPath++; }
            T_SK_PATH *p = k < s_nbPath ? &s_path[k] : NULL;
            if (p && p->N < RACESKATE_PATH_POINTS) { p->X[p->N] = x; p->Z[p->N] = z; p->Hop[p->N] = hop; p->N++; p->S[p->N] = 0; }
        }
    } else if (!strcmp(key, "skate_rider") && s_nbRider < RACESKATE_MAX_RIDERS) {
        T_SK_RIDER r;
        int start = 0;
        memset(&r, 0, sizeof(r));
        if (sscanf(v, "%d %d %d %f %d", &r.Path, &r.Actor, &r.Board, &r.Speed, &start) == 5) { r.S = -1.0f - start; r.V = r.Speed; s_rider[s_nbRider++] = r; }
    } else if (!strcmp(key, "skate_trace")) {
        s_trace = atoi(v);
    } else if (!strcmp(key, "skate_steady")) {
        s_steady = atoi(v);
    }
    return TRUE;
}

// The park's shapes also from the game folder's SKATEPARK.TXT -- its key=value lines, written with the park's island by LBA Assembler
// (Terrain/SkatePark) -- read once a race file's keys are in, when none of them gave a park (as the bout's BOXRING.TXT)
static void ParkFile(void) {
    if (s_nbScenes || s_parkFileTried) return;
    s_parkFileTried = 1;
    char path[ADELINE_MAX_PATH], line[256];
    GetResPath(path, ADELINE_MAX_PATH, "SKATEPARK.TXT");
    FILE *f = fopen(path, "r");
    if (!f) return;
    while (fgets(line, sizeof(line), f)) {
        char *eq = strchr(line, '=');
        if (line[0] == '#' || !eq) continue;
        *eq = 0;
        char *v = eq + 1, *end = v + strlen(v);
        while (end > v && (end[-1] == '\n' || end[-1] == '\r' || end[-1] == ' ')) *--end = 0;
        RaceSkate_Key(line, v);
    }
    fclose(f);
    Log_Info("[skate] SKATEPARK.TXT: %d scenes, %d walls, %d boxes, %d banks, %d floors, %d rails, %d lava, %d goals (var %d), %d skaters on %d loops",
             s_nbScenes, s_nbQ, s_nbBox, s_nbBank, s_nbFloor, s_nbRail, s_nbLava, s_nbGoal, s_goalVar, s_nbRider, s_nbPath);
}

S32 RaceSkate_On(void) {
    ParkFile();
    if (!s_nbScenes || !RaceMod_Active() || CubeMode != CUBE_EXTERIEUR) return FALSE;
    if (Comportement != C_PROTOPACK && Comportement != C_JETPACK) return FALSE;
    const T_OBJET *hero = &ListObjet[NUM_PERSO];
    if (hero->LifePoint <= 0 || hero->Move != MOVE_MANUAL || hero->GenAnim == GEN_ANIM_FEU) return FALSE;
    for (int i = 0; i < s_nbScenes; i++)
        if (s_scenes[i] == (S32)NumCube) return TRUE;
    return FALSE;
}

S32 RaceSkate_Has(S32 scene) {
    ParkFile();
    for (int i = 0; i < s_nbScenes; i++)
        if (s_scenes[i] == (int)scene) return TRUE;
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
        if (f->Scene != (S32)NumCube) continue;
        if (f->R > 0 ? (x - f->X0) * (x - f->X0) + (z - f->Z0) * (z - f->Z0) <= f->R * f->R : x >= f->X0 && x <= f->X1 && z >= f->Z0 && z <= f->Z1) return f->Y;
    }
    return (double)CalculAltitudeObjet((S32)x, (S32)z, -1);
}
// The ground in the bowls at a point: the deepest of those it is in (overlapping bowls, a kidney: past where two walls meet, the other
// bowl's inside) -- `in` how many it is in
static double BowlY(double x, double z, int *in) {
    T_SK_FRAME f;
    double d, w, y = 1e9;
    *in = 0;
    for (int i = 0; i < s_nbQ; i++) {
        const T_SK_QUARTER *q = &s_q[i];
        if (!q->Bowl || q->Scene != (S32)NumCube) continue;
        const double ox = x - q->X, oz = z - q->Z;
        if (ox * ox + oz * oz >= q->Rim * q->Rim) continue;
        Frame(q, x, z, &f, &d, &w);
        const double h = QuarterFloor(q) + (d >= q->Radius ? 0 : CurveH(q, d));
        if (h < y) y = h;
        (*in)++;
    }
    return y;
}
// The ground under a point: a bowl's inside where it is in one; else the floor, the park's shapes over it, a quarter's curve and
// the deck behind its coping
static double GroundY(double x, double z) {
    T_SK_FRAME f;
    double d, w;
    int inBowl;
    const double bowl = BowlY(x, z, &inBowl);
    if (inBowl) return bowl;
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
        if (fabs(*w) <= q->Length / 2 && *d > q->Dc && *d < q->Radius && y >= QuarterFloor(q) - 200 && y <= q->Top + 200) {
            // (a bowl's wall where another bowl has cut it away: not there)
            int in;
            if (q->Bowl && QuarterFloor(q) + CurveH(q, *d) > BowlY(x, z, &in) + 8) continue;
            return i;
        }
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
// The tricks' animations (M3: the board on its own bones, lifted and turned -- LBA Assembler's CitadelHoverboard.Tricks): the board's
// entities' (4 and 8) generics, by the trick going -- a flip's while the board turns, a grab's while it's held, a grind's on the rail, a
// manual's, a lip trick's on the coping. Missing (a game without them): the riding's, as before.
#define RACESKATE_TRICK_GEN0 201
#define RACESKATE_TRICK_GENN 249
static const U8 s_flipGen[9] = {201, 202, 203, 201, 204, 205, 206, 207, 208};    // (s_flips' order)
static const U8 s_grabGen[9] = {210, 211, 212, 210, 213, 213, 214, 215, 212};    // (s_grabs')
static const U8 s_grindGen[9] = {220, 221, 222, 223, 223, 224, 225, 225, 226};   // (s_grinds')
static const U8 s_lipGen[9] = {240, 241, 242, 243, 244, 241, 241, 244, 242};     // (s_lips')
static int TrickGen(void) {
    if (s.Mode == SK_AIR && s.Flip >= 0) return s_flipGen[s.Flip];
    if (s.Mode == SK_AIR && s.Grab >= 0) return s_grabGen[s.Grab];
    if (s.Mode == SK_RAIL && s.Grind >= 0) return s_grindGen[s.Grind];
    if (s.Mode == SK_LIP && s.Lip >= 0) return s_lipGen[s.Lip];
    if (s.Manual == 1 || s.Manual == 2) return 229 + s.Manual;
    return -1;
}
extern S32 SearchAnim(U16 numanim, S32 numobj);   // FICHE.H
static void Anim(int gen, int mode) {
    T_OBJET *hero = &ListObjet[NUM_PERSO];
    // (a trick going: its animation held over the riding the ground, the walls and the rails ask for every frame)
    if (gen < RACESKATE_TRICK_GEN0 && gen != GEN_ANIM_CHOC && gen != RACESKATE_OLLIE_GEN && gen != GEN_ANIM_FEU) {
        const int t = TrickGen();
        if (t >= 0 && SearchAnim((U16)t, NUM_PERSO) != -1) { gen = t; mode = ANIM_REPEAT; }
    }
    if (hero->GenAnim == gen) return;
    if (gen >= 200 && SearchAnim((U16)gen, NUM_PERSO) == -1) return;   // (the board's own animations: only on the board's bodies)
    // (a trick cuts the ollie short: it plays to its end (ANIM_ALL_THEN) and InitAnim would have the trick wait for it -- longer than
    // most airs last)
    if (gen >= RACESKATE_TRICK_GEN0 && gen <= RACESKATE_TRICK_GENN && hero->FlagAnim == ANIM_ALL_THEN) hero->FlagAnim = ANIM_REPEAT;
    InitAnim((U16)gen, (U8)mode, NUM_PERSO);
}

static void Start(const T_OBJET *hero) {
    if (s.Mode != SK_OFF && s.Mode != SK_BURNT && s.Mode != SK_BAIL) ComboPay();   // (moved by the game mid-combo: what it was worth)
    memset(&s, 0, sizeof(s));
    s.Flip = s.Grab = s.Grind = s.Lip = s.AirLastFlip = s.RailLast = -1;
    s.DodgeAt = -10;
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
    if (s.Mode == SK_RAIL) { s.RailLeft = s.Clock; s.RailLast = s.Rail; }
    s.SpinDone = 0;
    s.SpinNet = 0;
    s.AirTricks = s.AirMute = s.AirFlips = 0;
    s.AirLastFlip = -1;
    s.AirVert = !strcmp(why, "off the coping");
    s.AirOllie = !strcmp(why, "ollie");
    s.TakeoffStance = s.Stance;
    s.Flip = s.Grab = -1;
    s.FlipLeft = 0;
    s.PickFlip = s.PickGrab = 0;
    s.AirFrom = s.Y;
    s.AirTop = s.Y;
    s.AirLava = OnLava(s.X, s.Z) ? -1 : 0;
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
// A landing within the leeway is a clean one: the board put straight along a direction (forward or backward, whichever is nearer)
static void SnapYaw(double dx, double dz) {
    if (dx * dx + dz * dz < 1e-6) return;
    const double a = atan2(dx, dz);
    double off = fmod(s.Yaw - a, 2 * M_PI);
    if (off < 0) off += 2 * M_PI;
    s.Yaw = (off > M_PI / 2 && off < 3 * M_PI / 2) ? a + M_PI : a;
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
    if (s.Fakie) { s.Yaw += M_PI; s.Stance ^= 1; }
}

// The held tricks done: their points for the time held
static void GrabEnd(void) {
    if (s.Grab < 0) return;
    const double held = s.Clock - s.GrabFrom;
    if (held >= 0.1) AddTrick(s_grabs[s.Grab].Name, s_grabs[s.Grab].Points + (int)(RACESKATE_HELD_PTS * held), 1);
    s.Grab = -1;
}
static void GrindEnd(void) {
    if (s.Grind < 0) return;
    const double held = s.Clock - s.GrindFrom;
    AddTrick(s_grinds[s.Grind].Name, s_grinds[s.Grind].Points + (int)(RACESKATE_HELD_PTS * held), 1);
    GoalCheck(SKG_GRIND, s.GrindKind, held, NULL);
    s.Grind = -1;
}
static void ManualEnd(void) {
    if (!s.Manual) return;
    const double held = s.Clock - s.ManFrom;
    GoalCheck(SKG_MANUAL, held, 0, NULL);
    if (held >= 0.2) AddTrick(s.Manual == 1 ? "Manual" : "Nose Manual", (s.Manual == 1 ? 50 : 75) + (int)(RACESKATE_HELD_PTS * 0.7 * held), 1);
    s.Manual = 0;
}
// A flip round: its points (the same flip again in one air: a double, a triple)
static void FlipDone(void) {
    const T_SK_TRICKDEF *f = &s_flips[s.Flip];
    if (s.Flip == s.AirLastFlip && s.AirFlips >= 1 && s_combo.Nb > 0) {
        s.AirFlips++;
        T_SK_DONE *last = &s_combo.Item[s_combo.Nb - 1];
        snprintf(last->Name, sizeof(last->Name), "%s %s", s.AirFlips == 2 ? "Double" : s.AirFlips == 3 ? "Triple" : "Quad", f->Name);
        last->Points += f->Points;
        s_combo.Base += f->Points;
        s_combo.QuietFrom = s.Clock;
        Log_Info("[skate] trick: %s %d (combo %d x %d)", last->Name, last->Points, s_combo.Base, s_combo.Mult > 0 ? s_combo.Mult : 1);
    } else {
        AddTrick(f->Name, f->Points, 1);
        s.AirLastFlip = s.Flip;
        s.AirFlips = 1;
    }
    s.Flip = -1;
    s.FlipLeft = 0;
}
// An air over, however it ends (the ground, a wall, the vert, a rail): its tricks counted -- FALSE if the board was still flipping
static int AirFinish(void) {
    if (s.Flip >= 0 && s.FlipLeft > RACESKATE_FLIP_LEEWAY_S) return FALSE;
    if (s.Flip >= 0) FlipDone();
    GrabEnd();
    s.PickFlip = s.PickGrab = 0;
    const double net = fabs(s.SpinNet);
    const int k = (int)floor((net + M_PI / 6) / M_PI);
    if (k >= 1) {
        char name[40];
        int pts = 50 * k * (k + 1);
        if (k == 3 && s.SpinNet < 0 && s.AirMute && s.AirVert) { snprintf(name, sizeof(name), "McTwist"); pts = 1500; }
        else if (k == 5) { snprintf(name, sizeof(name), "The 900"); pts = 3000; }
        else if (s.TakeoffStance && k <= 2) snprintf(name, sizeof(name), "%s", k == 1 ? "Half-Cab" : "Caballerial");
        else snprintf(name, sizeof(name), "%s%s %d", s.TakeoffStance ? "Fakie " : "", s.SpinNet > 0 ? "FS" : "BS", k * 180);
        AddTrick(name, pts, 1);
    }
    const double h = (s.AirTop - s.AirFrom) / RACESKATE_UNITS_PER_M;
    if (s.AirVert && h >= 0.3) {
        char name[40];
        snprintf(name, sizeof(name), "%.1f m Air", h);
        AddTrick(name, (int)(100 * h), 0);
        GoalCheck(SKG_AIR, h, 0, NULL);
    } else if (s.AirOllie && !s.AirTricks && h >= 0.25) AddTrick(s.TakeoffStance ? "Fakie Ollie" : "Ollie", 25, 0);
    // (from off the lava, over it, down off it again: a gap)
    if (s.AirLava == 1 && !OnLava(s.X, s.Z)) AddTrick("Lava Gap", RACESKATE_GAP_PTS, 1);
    s.AirLava = 0;
    return TRUE;
}
// Dodge just before landing back on a wall: a revert -- turned to ride out forward, the combo kept going to the next wall
static void Revert(void) {
    if (s.Clock - s.DodgeAt >= RACESKATE_REVERT_S) return;
    s.Yaw += M_PI;   // (riding out forward: the landing at the wall's foot turns him round no more)
    AddTrick("Revert", 100, 1);
    s.Grace = s.Clock + RACESKATE_REVERT_GRACE_S;
}

static void Bail(const char *why) {
    if (s.Mode == SK_RAIL) { s.RailLeft = s.Clock; s.RailLast = s.Rail; }
    s.Vx = s.Vz = 0;
    if (s.Vy > 0) s.Vy = 0;
    s.Vu = s.Vw = s.Vt = 0;
    s.Quarter = s.Rail = -1;
    s.Flip = s.Grab = s.Grind = s.Lip = -1;
    s.FlipLeft = 0;
    s.Manual = 0;
    s.PickFlip = s.PickGrab = 0;
    ComboLose(why);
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
        if (r->Scene != (S32)NumCube || (i == s.RailLast && s.Clock - s.RailLeft < RACESKATE_RELOCK_S)) continue;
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
// The rail a grind carries on onto from where he is, the way he goes: one joined to the end of the last (within RACESKATE_RAIL_JOIN of
// him, going along it within RACESKATE_RAIL_DEG, with some of it ahead), or the same line on in the next cube; -1 none. T: where along it.
static int RailOn(int last, double *t) {
    const double sp = sqrt(s.Vx * s.Vx + s.Vz * s.Vz);
    if (sp < 1) return -1;
    int best = -1;
    double bestOff = RACESKATE_RAIL_JOIN;
    for (int i = 0; i < s_nbRail; i++) {
        const T_SK_RAIL *r = &s_rail[i];
        if (i == last || r->Scene != (S32)NumCube) continue;
        const double ox = s.X - r->X0, oz = s.Z - r->Z0;
        const double along = ox * r->Hx + oz * r->Hz, across = fabs(ox * r->Hz - oz * r->Hx);
        if (along < -RACESKATE_RAIL_JOIN || along > r->Len + RACESKATE_RAIL_JOIN || across >= bestOff) continue;
        const double go = (s.Vx * r->Hx + s.Vz * r->Hz) / sp;
        if (fabs(go) < cos(RACESKATE_RAIL_DEG * M_PI / 180.0)) continue;
        const double a = Clampd(along, 0, r->Len);
        // (some of it ahead of him: two rails side by side ending together would hand him back and forth)
        if ((go > 0 ? r->Len - a : a) < 8) continue;
        const double off = across + fabs(s.Y - (r->Y0 + (r->Y1 - r->Y0) * a / r->Len));
        if (off >= bestOff) continue;
        best = i; bestOff = off; *t = a;
    }
    return best;
}
// On along rail J, at T: the same grind, its balance and its time, his speed round the bend
static void CarryOn(int j, double t) {
    const T_SK_RAIL *n = &s_rail[j];
    const double way = s.Vx * n->Hx + s.Vz * n->Hz >= 0 ? 1 : -1;
    s.Rail = j;
    s.T = t;
    s.Vt = way * fabs(s.Vt);
    s.X = n->X0 + n->Hx * t;
    s.Z = n->Z0 + n->Hz * t;
    s.Y = n->Y0 + (n->Y1 - n->Y0) * t / n->Len;
    s.Vx = n->Hx * s.Vt;
    s.Vz = n->Hz * s.Vt;
    s.Yaw = atan2(n->Hx * way, n->Hz * way) + (Slide(s.Grind) ? M_PI / 2 : 0);
    Log_Info("[skate] on along the next %s, %.2f m/s", RailName(n->Kind), fabs(s.Vt) / RACESKATE_UNITS_PER_M);
}
// Into a new cube grinding, where the game put him: on along the line that goes on there (TRUE); else he comes in in the air
static int CarryInto(const T_OBJET *hero) {
    if (s.Mode != SK_RAIL) return FALSE;
    // (his height as it was: the cubes share theirs, and the game sets him down on the ground in the new one)
    const double x = s.X, z = s.Z;
    s.X = hero->Obj.X; s.Z = hero->Obj.Z;
    double t;
    const int j = RailOn(-1, &t);
    if (j < 0) { s.X = x; s.Z = z; return FALSE; }
    s.Cube = NumCube;
    Log_Info("[skate] into scene %d, grinding on", (int)NumCube);
    CarryOn(j, t);
    return TRUE;
}
static void LockRail(int i, double t, const char *why, U32 input) {
    const T_SK_RAIL *r = &s_rail[i];
    const double sp = s.Vx * r->Hx + s.Vz * r->Hz;
    // the balance starts off by how far off the rail he came, and by how far the board is off its line
    double fx, fz;
    Forward(s.Yaw, &fx, &fz);
    const double across = (s.X - r->X0) * r->Hz - (s.Z - r->Z0) * r->Hx;
    const double off = 1 - fabs(fx * r->Hx + fz * r->Hz);
    s.Balance = (across >= 0 ? 1 : -1) * (0.08 + 0.3 * off + 0.2 * fabs(across) / RACESKATE_RAIL_REACH);
    s.Rail = i;
    s.GrindKind = r->Kind;
    s.T = t;
    s.Vt = sp;
    s.RailFrom = s.Clock;
    s.Quarter = -1;
    // the grind: the direction held as he locks on; along the rail the way he goes (a slide: across it)
    s.Grind = DirOf(input);
    // (across a mine-cart track's two rails the board lies across it: a boardslide, unless he held another slide)
    if (r->Kind == 3 && !Slide(s.Grind)) s.Grind = SKD_LEFT;
    s.GrindFrom = s.Clock;
    s.Yaw = atan2(r->Hx * (sp >= 0 ? 1 : -1), r->Hz * (sp >= 0 ? 1 : -1)) + (Slide(s.Grind) ? M_PI / 2 : 0);
    SetMode(SK_RAIL, why);
    Log_Info("[skate] grind: %s", s_grinds[s.Grind].Name);
    Log_Info("[skate] %s: %.1f m long, %.2f m/s along it, balance %.2f", RailName(r->Kind),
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
    // a manual: Dodge with Up (nose up) or Down (nose down), going -- held, its balance on Up/Down instead of the thrust and brake
    const int dodge = (input & I_ESQUIVE) != 0;
    if (!s.Manual && dodge && (input & (I_UP | I_DOWN)) && asp > RACESKATE_MANUAL_MIN) {
        s.Manual = (input & I_UP) ? 1 : 2;
        s.ManFrom = s.Clock;
        s.ManBal = s.Manual == 1 ? 0.1 : -0.1;
        Log_Info("[skate] %s", s.Manual == 1 ? "manual" : "nose manual");
    } else if (s.Manual && (!dodge || asp < 0.2 * RACESKATE_UNITS_PER_M)) ManualEnd();
    if (s.Manual) {
        const double held = s.Clock - s.ManFrom;
        s.ManBal += s.ManBal * (RACESKATE_BALANCE_RATE + RACESKATE_BALANCE_GROW * held) * dt;
        if (input & I_UP) s.ManBal += RACESKATE_BALANCE_KEY * dt;
        if (input & I_DOWN) s.ManBal -= RACESKATE_BALANCE_KEY * dt;
        if (fabs(s.ManBal) >= 1) {
            Log_Info("[skate] lost his balance after %.2f s in a %s", held, s.Manual == 1 ? "manual" : "nose manual");
            Bail("off balance in a manual");
            return;
        }
    }
    // the thrust (Up drives the way the board points: rolled back down a slope, it slows the roll first), brake, the slope, drag
    if (!s.Manual && (input & I_UP) && sp < RACESKATE_PUSH_TOP) sp += RACESKATE_PUSH * dt;
    if (!s.Manual && (input & I_DOWN)) sp = sp > 0 ? fmax(0, sp - RACESKATE_BRAKE * dt) : fmin(0, sp + RACESKATE_BRAKE * dt);
    const double ahead = GroundY(s.X + fx * 48, s.Z + fz * 48), behind = GroundY(s.X - fx * 48, s.Z - fz * 48);
    const double slope = (ahead - behind) / 96.0;
    s.Pitch = atan(slope) + (s.Manual ? (s.Manual == 1 ? 0.3 : -0.3) + 0.15 * s.ManBal : 0);
    // (the speed is kept across the ground -- Vx, Vz: from one slope onto a steeper one the speed along the surface carries on, so across
    // the ground it drops, and gravity's pull along the surface counts by its share across the ground. Kept as it was, a bank ridden up
    // at speed threw the board off its top at up to 1.7 times that speed -- the lava moat's side, 2026-12-02. The surface he is on: the
    // gentler of the two halves -- at an edge, a lip or a step the other half is the drop or the rise past it: read whole at a kicker's
    // lip, it took three quarters of his speed just before he flew)
    const double sa = (ahead - s.Y) / 48.0, sb = (s.Y - behind) / 48.0, surf = fabs(sa) < fabs(sb) ? sa : sb;
    const double sq = 1 + surf * surf, spWas = sp;
    if (s.SlopeOn) sp *= sqrt((1 + s.Slope * s.Slope) / sq);
    s.Slope = surf;
    s.SlopeOn = 1;
    sp -= RACESKATE_G * surf / sq * dt;
    sp -= sp * RACESKATE_DRAG * dt;
    // Dodge by a rail: onto it
    double t;
    const int ri = DodgeNow(input) ? RailNear(s.X, s.Y, s.Z, fx * sp, fz * sp, RACESKATE_RAIL_REACH, FALSE, &t) : -1;
    if (ri >= 0) { ManualEnd(); s.Vx = fx * sp; s.Vz = fz * sp; LockRail(ri, t, "Dodge by a rail", input); return; }
    const double nx = s.X + fx * sp * dt, nz = s.Z + fz * sp * dt;
    // a quarter's curve (or a bowl's) ahead: onto it
    T_SK_FRAME f;
    double d, w;
    const int qi = QuarterUnder(nx, nz, s.Y, &f, &d, &w);
    if (qi >= 0) {
        const T_SK_QUARTER *q = &s_q[qi];
        const double into = fx * sp * f.Fx + fz * sp * f.Fz;   // > 0: away from the wall, into the park
        ManualEnd();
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
    // a wall ahead: stop, or off at speed -- more than a step up this frame, or the ground a little way ahead steeper than a board climbs
    // (a frame's step alone let a high frame rate ride up any slope: a board took the Wannies park's rock rim at 10 m/s and flew out of
    // the park, 2026-12-03)
    const double dir = sp < 0 ? -1 : 1;
    const double climb = GroundY(s.X + fx * dir * RACESKATE_CLIMB_REACH, s.Z + fz * dir * RACESKATE_CLIMB_REACH) - s.Y;
    if (ny - s.Y > RACESKATE_STEP_UP || (fabs(sp) > 0.3 * RACESKATE_UNITS_PER_M && climb > RACESKATE_MAX_CLIMB * RACESKATE_CLIMB_REACH)) {
        if (asp > 1.5 * RACESKATE_UNITS_PER_M) Bail("into a wall");
        else { s.Vx = s.Vz = 0; }
        return;
    }
    double vy = (ny - s.Y) / dt;
    // (a step up -- a curb, a seam between two shapes -- lifts him without throwing him: a rise past what the surface he is on slopes up
    // by is no upward speed. As a speed, a 60-unit step at a bowl's deck threw him off its far side at 10 m/s, 2026-12-03)
    const double up = fmax(0.0, sp >= 0 ? surf : -surf);
    if (ny - s.Y > up * fabs(sp) * dt * 1.5 + 12) vy = up * fabs(sp);
    // the ground falls away faster than he would: off its lip into the air, keeping his rise -- and the speed across the ground he came
    // up the slope with (not the flat's, past the lip, that the line above just gave him)
    if (s.Vy > 0 && ny < s.Y + s.Vy * dt - RACESKATE_G * dt * dt * 0.5 - 4) {
        s.X += fx * spWas * dt; s.Z += fz * spWas * dt; s.Y += s.Vy * dt;
        s.Vx = fx * spWas; s.Vz = fz * spWas;
        ManualEnd();
        TakeOff("off a lip");
        return;
    }
    if (ny < s.Y - 120) {   // off an edge: falling
        s.X = nx; s.Z = nz;
        s.Vx = fx * sp; s.Vz = fz * sp; s.Vy = 0;
        ManualEnd();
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
        ManualEnd();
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

static void Lip(double dt, U32 input) {
    (void)dt;
    const T_SK_QUARTER *q = &s_q[s.Quarter];
    T_SK_FRAME f;
    double d, w;
    Frame(q, s.X, s.Z, &f, &d, &w);
    const double held = s.Clock - s.LipFrom;
    s.Vx = s.Vz = s.Vy = 0;
    s.Pitch = Upside(s.Lip) ? M_PI : Rock(s.Lip) ? 0.35 : 0;   // (an invert: upside down on his hand)
    if (Rock(s.Lip) ? held < RACESKATE_ROCK_S : ((input & I_ACTION_ALWAYS) && held < RACESKATE_LIP_MAX_S)) return;
    AddTrick(s_lips[s.Lip].Name, s_lips[s.Lip].Points + (Rock(s.Lip) ? 0 : (int)(RACESKATE_HELD_PTS * held)), 1);
    // back in: turned to ride down the wall forward (a kick-turn), or after a rock backward (fakie)
    s.Yaw = Rock(s.Lip) ? atan2(-f.Fx, -f.Fz) : atan2(f.Fx, f.Fz);
    s.U = q->UTop - 1;
    s.Vu = -1.2 * RACESKATE_UNITS_PER_M;
    s.Vw = 0;
    s.Lip = -1;
    s.Grace = s.Clock + RACESKATE_LIP_GRACE_S;
    SetMode(SK_QUARTER, "back in");
    PlaceOnQuarter(q, &f);
}

static void Quarter(double dt, U32 input) {
    const T_SK_QUARTER *q = &s_q[s.Quarter];
    // Action held reaching a vertical coping slowly: a lip trick (the direction: which)
    if ((input & I_ACTION_ALWAYS) && q->ThTop >= M_PI / 2 - 1e-6 && s.U >= q->UTop - RACESKATE_LIP_REACH && s.Vu > -0.5 * RACESKATE_UNITS_PER_M
            && s.Vu < RACESKATE_LIP_FAST) {
        T_SK_FRAME f;
        double d, w;
        Frame(q, s.X, s.Z, &f, &d, &w);
        s.Lip = DirOf(input);
        s.LipFrom = s.Clock;
        s.U = q->UTop;
        s.Vu = s.Vw = 0;
        PlaceOnQuarter(q, &f);
        SetMode(SK_LIP, s_lips[s.Lip].Name);
        return;
    }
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
    if (ri >= 0) { LockRail(ri, t, "Dodge by the coping", input); return; }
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
    if (q->Bowl) {
        // carved round onto where another bowl cut the wall away (a kidney's waist): into the air over the other's inside
        // (this bowl's own ground here against the deepest's: on the wall's upright top he is over its own ground's height anyway)
        T_SK_FRAME g;
        double d, w;
        int in;
        Frame(q, s.X, s.Z, &g, &d, &w);
        const double own = QuarterFloor(q) + (d >= q->Radius ? 0 : CurveH(q, Clampd(d, 0, q->Radius)));
        if (BowlY(s.X, s.Z, &in) < own - 32) { TakeOff("off the wall, over the other bowl"); return; }
    }
    Anim(GEN_ANIM_MARCHE, ANIM_REPEAT);
}

static void Rail(double dt, U32 input) {
    const T_SK_RAIL *r = &s_rail[s.Rail];
    const double slope = (r->Y1 - r->Y0) / r->Len;
    s.Vt -= RACESKATE_G * slope / sqrt(1 + slope * slope) * dt;
    s.Vt -= (s.Vt >= 0 ? 1 : -1) * fmin(fabs(s.Vt) / dt, r->Kind == 3 ? RACESKATE_TRACK_FRICTION : RACESKATE_RAIL_FRICTION) * dt;
    s.Vt -= s.Vt * RACESKATE_DRAG * dt;
    // the balance: drifts off, faster the longer he holds it; left/right bring it back
    const double held = s.Clock - s.RailFrom;
    if (!s_steady) s.Balance += s.Balance * (r->Kind == 3 ? RACESKATE_TRACK_DRIFT : RACESKATE_BALANCE_RATE + RACESKATE_BALANCE_GROW * held) * dt;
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
        Log_Info("[skate] lost his balance after %.2f s on the %s", held, RailName(r->Kind));
        Bail("off balance");
        return;
    }
    const int space = (input & I_ACTION_M) != 0;
    if (space && !s.SpaceWas) {
        s.SpaceWas = space;
        Log_Info("[skate] popped off after %.2f s grinding", held);
        s.Vy = (s.Vy > 0 ? s.Vy : 0) + RACESKATE_OLLIE_MIN;
        // (off to the side he leans, clear of it: straight up he came down on it again)
        const double side = s.Balance >= 0 ? 1 : -1;
        s.Vx += r->Hz * side * RACESKATE_POP_SIDE;
        s.Vz -= r->Hx * side * RACESKATE_POP_SIDE;
        GrindEnd();
        if (fabs(s.Vt) > 1) s.Yaw = atan2(s.Vx, s.Vz);
        TakeOff("popped off the rail");
        return;
    }
    s.SpaceWas = space;
    // (stopped on a level rail he steps off it: he stood on it till his balance went)
    if (fabs(s.Vt) < RACESKATE_RAIL_STALL && fabs(slope) < 0.05) {
        Log_Info("[skate] stopped on the %s after %.2f s grinding", RailName(r->Kind), held);
        GrindEnd();
        TakeOff("stopped on the rail");
        return;
    }
    if (s.T < 0 || s.T > r->Len) {
        double t;
        const int j = RailOn(s.Rail, &t);
        if (j >= 0) { CarryOn(j, t); return; }
        Log_Info("[skate] off the end after %.2f s grinding", held);
        GrindEnd();
        if (fabs(s.Vt) > 1) s.Yaw = atan2(s.Vx, s.Vz);
        TakeOff("off the rail's end");
        return;
    }
}

static void Air(double dt, U32 input) {
    const double ease = 3.0 * dt;   // (the board brought level in the air: a third of a second from the vert)
    s.Pitch = fabs(s.Pitch) <= ease ? 0 : s.Pitch - (s.Pitch > 0 ? ease : -ease);
    // Throw: a flip; Action: a grab -- the direction held then (or just after) picks which
    const int dir = DirOf(input);
    if ((input & I_THROW) && !s.ThrowWas && s.Flip < 0) { s.PickFlip = 1; s.PickUntil = s.Clock + RACESKATE_PICK_S; }
    if ((input & I_ACTION_ALWAYS) && !s.ActWas && s.Grab < 0) { s.PickGrab = 1; s.PickUntil = s.Clock + RACESKATE_PICK_S; }
    if (s.PickFlip && (dir != SKD_NONE || s.Clock >= s.PickUntil)) {
        s.PickFlip = 0;
        s.Flip = dir;
        s.FlipLeft = s_flips[dir].Time;
    }
    if (s.PickGrab && !(input & I_ACTION_ALWAYS)) s.PickGrab = 0;
    if (s.PickGrab && (dir != SKD_NONE || s.Clock >= s.PickUntil)) {
        s.PickGrab = 0;
        s.Grab = dir;
        s.GrabFrom = s.Clock;
        if (dir == SKD_UL) s.AirMute = 1;
    }
    if (s.Grab >= 0 && !(input & I_ACTION_ALWAYS)) GrabEnd();
    if (s.Flip >= 0 && (s.FlipLeft -= dt) <= 0) FlipDone();
    // left/right spin him -- but not as a trick's direction is being picked
    if (!s.PickFlip && !s.PickGrab && s.Clock >= s.PickUntil) {
        if (input & I_LEFT) { s.Yaw += RACESKATE_SPIN * dt; s.SpinDone += RACESKATE_SPIN * dt; s.SpinNet += RACESKATE_SPIN * dt; }
        if (input & I_RIGHT) { s.Yaw -= RACESKATE_SPIN * dt; s.SpinDone += RACESKATE_SPIN * dt; s.SpinNet -= RACESKATE_SPIN * dt; }
    }
    s.Vy -= RACESKATE_G * dt;
    const double nx = s.X + s.Vx * dt, ny = s.Y + s.Vy * dt, nz = s.Z + s.Vz * dt;
    if (ny > s.AirTop) s.AirTop = ny;
    if (s.AirLava == 0 && OnLava(nx, nz)) s.AirLava = 1;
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
            if (!AirFinish()) { Bail("onto the rail mid-flip"); return; }
            LockRail(ri, t, "onto the rail", input);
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
            if (!AirFinish()) { s.X = nx; s.Y = q->Top; s.Z = nz; Bail("into the vert mid-flip"); return; }
            SnapYaw(f.Fx, f.Fz);
            Revert();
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
            if (!AirFinish()) { Bail("landed mid-flip"); return; }
            if (sqrt(hx * hx + hz * hz) < 0.8 * RACESKATE_UNITS_PER_M) SnapYaw(f.Fx, f.Fz); else SnapYaw(hx, hz);
            Revert();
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
        if (!AirFinish()) { Bail("landed mid-flip"); return; }
        if (SpeedH() >= 0.8 * RACESKATE_UNITS_PER_M) SnapYaw(s.Vx, s.Vz);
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
            ComboLose("the lava");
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

S32 RaceSkate_ModeNow(void) { return RaceSkate_On() ? s.Mode : SK_OFF; }
S32 RaceSkate_ModeByName(const char *name) {
    for (int i = 0; i < (int)(sizeof(s_modeName) / sizeof(s_modeName[0])); i++)
        if (!strcmp(s_modeName[i], name)) return i;
    return -1;
}

// The game's Action (talking, searching) only standing about on the board: in the air and at the coping it is the board's
S32 RaceSkate_MayAct(void) {
    if (!RaceSkate_On()) return TRUE;
    return s.Mode == SK_GROUND && !s.Manual && SpeedH() < 1.0 * RACESKATE_UNITS_PER_M;
}

// One line of the display: a dark shadow under it so it reads on any ground; its place marked to redraw
static void SkText(S32 x, S32 y, const char *text, int align, S32 colour) {
    char buf[160];
    // (a whole line that has a row in the table, a goal's title among them; a trick's name is the same in every language)
    snprintf(buf, sizeof(buf), "%s", RaceTxCp_Line(text));
    const S32 w = SizeFont(buf), x0 = align > 0 ? x - w : align == 0 ? x - w / 2 : x;
    ColorFont(GpuOverlay_Black());
    Font(x0 + 2, y + 2, buf);
    ColorFont(colour);
    Font(x0, y, buf);
    BoxMovingAdd(x0 - 4, y - 4, x0 + w + 6, y + 38);
}
static void SkBox(S32 x0, S32 y0, S32 x1, S32 y1, S32 colour) {
    Box(x0, y0, x1, y1, colour);
    BoxMovingAdd(x0 - 1, y0 - 1, x1 + 1, y1 + 1);
}
// The name of the trick going on now (a grab held, a grind, a manual, a stall), if any
static const char *Going(void) {
    if (s.Mode == SK_RAIL && s.Grind >= 0) return s_grinds[s.Grind].Name;
    if (s.Mode == SK_LIP && s.Lip >= 0) return s_lips[s.Lip].Name;
    if (s.Mode == SK_AIR && s.Grab >= 0) return s_grabs[s.Grab].Name;
    if (s.Mode == SK_AIR && s.Flip >= 0) return s_flips[s.Flip].Name;
    if (s.Manual) return s.Manual == 1 ? "Manual" : "Nose Manual";
    return NULL;
}

// The score at the top right; the combo going at the foot of the screen -- its last tricks and what it is worth -- or what the last
// paid, or the bail that lost it; on a rail or in a manual, the balance (RACEMOD.CPP RaceMod_Draw calls it)
void RaceSkate_Draw(void) {
    if (!LbaFont || s.Mode == SK_OFF || s.Mode == SK_BURNT || !RaceSkate_On()) return;
    const S32 now = TimerRefHR, width = (S32)ModeDesiredX, height = (S32)ModeDesiredY;
    void *font = PtrFont;
    const S32 leave = InterLeave, space = InterSpace;
    SetFont(LbaFont, 2, 8);
    MemoClipWindow();
    UnsetClipWindow();
    char line[200];
    snprintf(line, sizeof(line), "%d", s_score);
    SkText(width - 16, 12, line, 1, LBAWHITE);
    // the coach's goal going at the top left; one just done, "Goal!" and its title over the middle (all done: back to the coach)
    const T_SK_GOAL *goal = GoalNow();
    if (goal) {
        snprintf(line, sizeof(line), RaceTxCp("Goal: %s"), RaceTxCp_Line(goal->Title));
        SkText(16, 12, line, -1, LBAWHITE);
    }
    if (now - s_goalAt < RACESKATE_GOAL_MS) {
        SkText(width / 2, height / 3 - 40, "Goal!", 0, RACESKATE_GOLD);
        SkText(width / 2, height / 3, s_goalMet, 0, LBAWHITE);
        if (!goal) SkText(width / 2, height / 3 + 40, "Every goal done: back to the coach!", 0, LBAWHITE);
    }
    const char *going = Going();
    if (s_combo.Nb || going) {
        char names[200];
        for (int last = 3; last >= 1; last--) {
            ComboNames(names, sizeof(names), last);
            if (going) {
                const size_t n = strlen(names);
                snprintf(names + n, sizeof(names) - n, "%s%s", n ? " + " : "", going);
            }
            if (SizeFont(names) <= width - 64) break;
        }
        SkText(width / 2, height - 124, names, 0, LBAWHITE);
        if (s_combo.Nb) {
            snprintf(line, sizeof(line), "%d x %d", s_combo.Base, s_combo.Mult > 0 ? s_combo.Mult : 1);
            SkText(width / 2, height - 88, line, 0, RACESKATE_GOLD);
        }
    } else if (now - s_lostAt < 1500 && s_lostAt > s_paidAt) {
        SkText(width / 2, height - 88, "Bail", 0, RACESKATE_RED);
    } else if (now - s_paidAt < 2000 && s_paid) {
        snprintf(line, sizeof(line), "+%d", s_paid);
        SkText(width / 2, height - 88, line, 0, RACESKATE_GOLD);
    }
    if (s.Mode == SK_RAIL || s.Manual) {
        // the balance: across for a rail, up and down for a manual; red near its end
        const double b = Clampd(s.Mode == SK_RAIL ? s.Balance : s.ManBal, -1, 1);
        const S32 colour = fabs(b) > 0.7 ? RACESKATE_RED : LBAWHITE, cx = width / 2, cy = height - 150;
        if (s.Mode == SK_RAIL) {
            SkBox(cx - 80, cy, cx + 80, cy + 5, GpuOverlay_Black());
            SkBox(cx + (S32)(b * 80) - 3, cy - 5, cx + (S32)(b * 80) + 3, cy + 10, colour);
        } else {
            SkBox(cx + 110, cy - 70, cx + 115, cy + 70, GpuOverlay_Black());
            SkBox(cx + 104, cy - (S32)(b * 70) - 3, cx + 121, cy - (S32)(b * 70) + 3, colour);
        }
    }
    RestoreClipWindow();
    PtrFont = font;
    InterLeave = leave;
    InterSpace = space;
}

S32 RaceSkate_Frame(S32 oldx, S32 oldy, S32 oldz, S32 *nx, S32 *ny, S32 *nz) {
    (void)oldx; (void)oldy; (void)oldz;
    T_OBJET *hero = &ListObjet[NUM_PERSO];
    GrindHum(RaceSkate_On() && s.Mode == SK_RAIL);
    if (!RaceSkate_On()) {
        if (s.Mode != SK_OFF && s.Mode != SK_BURNT) { ComboPay(); SetMode(SK_OFF, "park mode over"); hero->Obj.Alpha = 0; }
        if (s.Mode == SK_BURNT && hero->GenAnim != GEN_ANIM_FEU) { s.Mode = SK_OFF; hero->Obj.Alpha = 0; }
        return FALSE;
    }
    // first frame, or a new cube (the game moved him into its frame): start again from where he stands, keeping his speed
    if (s.Mode == SK_OFF || s.Mode == SK_BURNT) Start(hero);
    else if (s.Cube == (S32)NumCube && (abs(hero->Obj.X - s.OutX) > 100 || abs(hero->Obj.Z - s.OutZ) > 100 || abs(hero->Obj.Y - s.OutY) > 300)) {
        // put somewhere else by the game (a script, the console's teleport): on the board there, stopped
        Log_Info("[skate] moved by the game: %d %d %d -> %d %d %d", (int)s.OutX, (int)s.OutY, (int)s.OutZ, (int)hero->Obj.X, (int)hero->Obj.Y, (int)hero->Obj.Z);
        Start(hero);
    } else if (s.Cube != (S32)NumCube && !CarryInto(hero)) {
        const double vx = s.Vx, vz = s.Vz, vy = s.Vy, yaw = s.Yaw;
        const int mode = s.Mode == SK_QUARTER || s.Mode == SK_LIP ? SK_GROUND : s.Mode == SK_RAIL ? SK_AIR : s.Mode;
        GrindEnd();
        s.Lip = -1;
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
        if ((input & I_ESQUIVE) && !s.DodgeWas) s.DodgeAt = s.Clock;
        switch (s.Mode) {
        case SK_GROUND: Ground(h, input); break;
        case SK_QUARTER: Quarter(h, input); break;
        case SK_AIR: Air(h, input); break;
        case SK_RAIL: Rail(h, input); break;
        case SK_BAIL: Fallen(h); break;
        case SK_LIP: Lip(h, input); break;
        }
        s.DodgeWas = (input & I_ESQUIVE) != 0;
        s.ThrowWas = (input & I_THROW) != 0;
        s.ActWas = (input & I_ACTION_ALWAYS) != 0;
        // the combo: going on while he is in the air, on a rail, in a manual or a lip trick; paid once he has ridden on a while without
        if (s.Mode == SK_AIR || s.Mode == SK_RAIL || s.Mode == SK_LIP || s.Manual) s_combo.QuietFrom = s.Clock;
        if (s_combo.Nb && (s.Mode == SK_GROUND || s.Mode == SK_QUARTER) && s.Clock >= s.Grace
                && s.Clock - s_combo.QuietFrom >= RACESKATE_COMBO_QUIET_S)
            ComboPay();
        if (s.Mode == SK_BURNT || Heat(h)) break;
    }
    if (s.Mode == SK_BURNT) {
        hero->Obj.Alpha = 0;
        *nx = s.OutX = (S32)floor(s.X + 0.5); *ny = s.OutY = (S32)floor(s.Y + 0.5); *nz = s.OutZ = (S32)floor(s.Z + 0.5);
        return TRUE;
    }
    // the trick's animation; back to riding once it's over (in the air: nothing else asks)
    if (s.Mode != SK_BAIL) {
        const int t = TrickGen();
        if (t >= 0) Anim(t, ANIM_REPEAT);
        else if (hero->GenAnim >= RACESKATE_TRICK_GEN0 && hero->GenAnim <= RACESKATE_TRICK_GENN) Anim(GEN_ANIM_MARCHE, ANIM_REPEAT);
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
        if (s.Manual) Log_Info("[skate]   manual balance %.2f", s.ManBal);
        if (Going()) Log_Info("[skate]   going: %s", Going());
        if (s.Heat > 0) Log_Info("[skate]   heat %.2f", s.Heat);
    }
    return TRUE;
}

// ---- the park's skaters ----
// Each carried round its loop (skate_rider=, skate_path=) on the park's own ground -- its shapes' heights, as Twinsen's board rides them
// -- at its pace, an ollie where its loop has one, its board an actor of its own under its feet, tipped along the slope. It slows to a
// stop short of Twinsen in its way and goes on once he is out of it (none of them in anyone's way: LBA Assembler gives them the armour
// that is walked through, RACEMOD.CPP RaceMod_NoCollide).
static void PathLengths(T_SK_PATH *p) {
    p->S[0] = 0;
    for (int i = 0; i < p->N; i++) {
        const int j = (i + 1) % p->N;
        const float dx = p->X[j] - p->X[i], dz = p->Z[j] - p->Z[i];
        p->S[i + 1] = p->S[i] + sqrtf(dx * dx + dz * dz);
    }
}
// Where along a loop `s` is, and how high its ollie has it there
static void PathAt(const T_SK_PATH *p, float s, float *x, float *z, float *hop) {
    const float len = p->S[p->N];
    s = fmodf(s, len);
    if (s < 0) s += len;
    int i = 0;
    while (i < p->N - 1 && p->S[i + 1] <= s) i++;
    const int j = (i + 1) % p->N;
    const float seg = p->S[i + 1] - p->S[i], u = seg > 0 ? (s - p->S[i]) / seg : 0;
    *x = p->X[i] + (p->X[j] - p->X[i]) * u;
    *z = p->Z[i] + (p->Z[j] - p->Z[i]) * u;
    *hop = 0;
    for (int k = 0; k < p->N; k++) {
        if (p->Hop[k] <= 0) continue;
        float d = s - p->S[k];
        if (d < 0) d += len;
        if (d < RACESKATE_HOP_LEN) { const float f = d / RACESKATE_HOP_LEN; *hop = p->Hop[k] * 4 * f * (1 - f); }
    }
}
void RaceSkate_People(void) {
    static S32 last = 0;
    const S32 now = TimerRefHR;
    float dt = (now - last) / 1000.0f;
    last = now;
    if (dt < 0) dt = 0;
    if (dt > 0.1f) dt = 0.1f;
    ParkFile();
    if (!s_nbRider || CubeMode != CUBE_EXTERIEUR || NewCube != -1) return;
    const T_OBJET *hero = &ListObjet[NUM_PERSO];
    for (int k = 0; k < s_nbRider; k++) {
        T_SK_RIDER *r = &s_rider[k];
        T_SK_PATH *p = NULL;
        for (int i = 0; i < s_nbPath; i++)
            if (s_path[i].Id == r->Path) p = &s_path[i];
        if (!p || p->N < 2 || p->Scene != (S32)NumCube || r->Actor <= 0 || r->Actor >= NbObjets) continue;
        if (p->S[p->N] <= 0) PathLengths(p);
        const float len = p->S[p->N];
        if (len <= 0) continue;
        if (r->S < 0) r->S = (-r->S - 1.0f) / 1000.0f * len;   // (where it starts)
        // (Twinsen ahead in its way: stopped short of him)
        float target = r->Speed;
        for (float ahead = 150; ahead <= RACESKATE_RIDER_LOOK; ahead += 150) {
            float ax, az, ah;
            PathAt(p, r->S + ahead, &ax, &az, &ah);
            const float hx = hero->Obj.X - ax, hz = hero->Obj.Z - az;
            if (hx * hx + hz * hz < RACESKATE_RIDER_CLEAR * RACESKATE_RIDER_CLEAR && fabs(hero->Obj.Y - GroundY(ax, az)) < 1200) target = 0;
        }
        const float dv = target - r->V;
        r->V += dv < 0 ? fmaxf(dv, -4000.0f * dt) : fminf(dv, 1500.0f * dt);
        r->S = fmodf(r->S + r->V * dt, len);
        float x, z, hop, nx, nz, nhop;
        PathAt(p, r->S, &x, &z, &hop);
        PathAt(p, r->S + 200, &nx, &nz, &nhop);
        const double y = GroundY(x, z), ny = GroundY(nx, nz);
        const S32 beta = BetaOfYaw(atan2(nx - x, nz - z));
        T_OBJET *a = &ListObjet[r->Actor];
        a->Obj.X = (S32)x;
        a->Obj.Y = (S32)(y + hop) + RACESKATE_RIDER_DECK;
        a->Obj.Z = (S32)z;
        a->Obj.Beta = beta;
        if (r->Board > 0 && r->Board < NbObjets) {
            T_OBJET *b = &ListObjet[r->Board];
            b->Obj.X = a->Obj.X;
            b->Obj.Y = (S32)(y + hop) + RACESKATE_RIDER_BOARD;
            b->Obj.Z = a->Obj.Z;
            b->Obj.Beta = beta;
            b->Obj.Alpha = BetaOfYaw(atan2(ny - y, 200.0) * RACESKATE_PITCH_SIGN);
        }
    }
}
