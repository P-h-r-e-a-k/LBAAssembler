// RACEAIM.CPP -- free aim with the laser pistol.
//
// The user, 2026-12-31: "Can we make a free aim camera for the laser pistol. Tapping the fire button should enter and exit free aim.
// Escape should also exit free aim. Holding the fire button down should fire. Let's allow the free aim target of the laser pistol to be
// controlled by the arrow keys."
//
// With the pistol in his hand and on his feet, a tap of the fire button (let go within RACEAIM_TAP_MS: the pistol's own animation takes
// 0.8 s to its shot, so a tap never fired) takes him into free aim, another or Esc out of it. Held down it fires: outside free aim as it
// always has, in it every RACEAIM_EVERY_MS. In free aim the arrows are the aim's and he stands where he is, the pistol held out:
//   - outside, the view comes in over his right shoulder and turns with the aim, the crosshair in the middle of it;
//   - in a room, whose bricks are pictures from one side only, the view stays and the crosshair goes over it: on somebody, the pistol is
//     aimed at their middle, up or down to them; elsewhere it is aimed level at the place under it.
// A shot is the game's own (the pistol's animation's throw, FICHE.CPP: its bolt, its sound, its force and its mark), sent at the
// crosshair instead of level along his heading, and twice as fast. The car's guns and every other weapon are as they were.
//
// The view is set in the camera's own variables (VueOffsetX.. AlphaCam, BetaCam, VueDistance) and they are put back as he leaves: the
// player's view, whichever camera it was, is there again as he left it.

#include <math.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include "C_EXTERN.H"
#include "COMMON.H"
#include "INPUT.H"
#include "RACEMOD.H"
#include "RACEAIM.H"
#include "RACEHENS.H"   // RaceHens_Loose, RaceHens_Has: the farm's clockwork hens
#include "RACETX.H"
#include "EXTFOV.H"
#include "FOLLOWCAM.H"
#include <3D/CAMERA.H>
#include <3D/LPROJ.H>
#include <ANIM/LIBINIT.H>
#include <SYSTEM/KEYBOARD_KEYS.H>
#include <SYSTEM/LOG.H>
#include <SVGA/CLIP.H>
#include <SVGA/DIRTYBOX.H>
#include <SVGA/FONT.H>
#include <SVGA/SCREEN.H>
#include "FLOW.H"   // GpuOverlay_Black: the text's shadow

extern U8 *SearchPtrAnimAction;   // FICHE.CPP: the actions of the animation SearchAnim found last

#define RACEAIM_TAP_MS 250        // the fire button let go within this: a tap
#define RACEAIM_EVERY_MS 420      // held down in free aim: a shot this often
#define RACEAIM_SPEED 200         // the bolt's, a 20 ms frame's way (100 out of free aim)
#define RACEAIM_FAR 20000.0       // aimed at nothing: the aim's point this far off
// the arrows: slow at first, for the small moves, then faster the longer one is held
#define RACEAIM_RAMP 0.7          // seconds to the full speed
#define RACEAIM_YAW_SLOW 0.16     // radians/s
#define RACEAIM_YAW_FAST 1.75
#define RACEAIM_PITCH_SLOW 0.12
#define RACEAIM_PITCH_FAST 0.95
#define RACEAIM_PITCH_MOST 0.80   // up or down (about 46 degrees)
#define RACEAIM_CROSS_SLOW 60.0   // in a room: 1997 pixels/s
#define RACEAIM_CROSS_FAST 420.0
#define RACEAIM_START 2600.0      // ... the crosshair this far ahead of him to begin with
// outside: the eye, from his feet
#define RACEAIM_EYE_UP 1330.0
#define RACEAIM_EYE_SIDE 430.0    // to his right
#define RACEAIM_EYE_BACK 1900.0   // (at 640x480: nearer on a bigger screen, which sees more round him -- EyeBack)
#define RACEAIM_EYE_LEAST 250.0   // no nearer than this, something behind him
#define RACEAIM_EYE_CLEAR 140     // the eye this far over what is under it
#define RACEAIM_VIEW_DIST 4000    // (the camera's distance to the point it looks at: only the way it looks counts)
#define RACEAIM_VIEW_S 0.4        // seconds for the view to come in, and to go back
#define RACEAIM_NEAR 300          // the near plane meanwhile (the cars' inside view's: RACEMOD.CPP InsideNear)
// the pistol: its animation's frame with both hands out, and the shot in its actions (FICHE.CPP counts from 1)
#define RACEAIM_POSE_FRAME 2
#define RACEAIM_SHOT_FRAME 2
#define RACEAIM_POSE_S 0.18       // seconds to raise it
#define RACEAIM_SHOULDER 930.0    // the height he turns the pistol up and down about
#define RACEAIM_MUZZLE_FWD 587.0  // the animation's own muzzle: ahead, up, and to his right
#define RACEAIM_MUZZLE_UP 850.0
#define RACEAIM_MUZZLE_SIDE 41.0
#define RACEAIM_KICK 0.13         // radians the pistol jumps up at a shot
#define RACEAIM_KICK_S 0.16
#define RACEAIM_HELP_MS 5000      // the keys' words on the screen this long
#define RACEAIM_HELPS 3           // ... the first times he aims
#define RACEAIM_RED (4 * 16 + 11) // the display's colours (the race HUD's: RACEMOD.CPP)

enum { BONE_CHEST = 3, BONE_ARM_R = 4, BONE_ARM_L = 6, BONE_HEAD = 14, BONES_LEAST = 15 };   // (Twinsen's: RACESKATE.CPP)

static struct {
    int On;                       // aiming
    double Yaw, Pitch;            // the way he aims (radians, up +); in a room worked out from the crosshair
    double Cx, Cy;                // in a room: the crosshair from him, in 1997 pixels
    double Held[4];               // how long left, right, up, down have been down
    S32 Last;                     // the clock at the last frame's keys
    double Raise, Kick;           // the pistol's rise (0 to 1), and its jump at a shot
    // the fire button
    int Down, Long;
    S32 DownAt, ShotAt;
    int EatFire, EatEsc;          // down since before he left it: nobody else's till it is let go
    U32 EatArrows;                // (and the arrows he walked with as he came in: not the aim's till then)
    // what he aims at
    double Tx, Ty, Tz;
    int Who, Red;                 // the actor there (-1 none), and one a shot hurts
    int Throwing;                 // his shot being made now
    // the view (outside)
    int View;
    double W, Back;
    S32 ViewLast, Seen[7];
    double FromEye[3];
    S32 FromAlpha, FromBeta, FromGamma;
    S32 OldAlpha, OldBeta, OldGamma, OldDist, OldX, OldY, OldZ, OldSx, OldSy, OldSz;
    S32 HelpAt, OutAt;
    int Helps, Hinted;
} s;

static double Clampd(double v, double lo, double hi) { return v < lo ? lo : v > hi ? hi : v; }
static S32 AngleOf(double radians) { return (S32)floor(radians * (4096.0 / (2.0 * M_PI)) + 0.5) & 4095; }
static double Radians(S32 angle) { return (double)(((angle & 4095) ^ 2048) - 2048) * (2.0 * M_PI / 4096.0); }
static double Smooth(double w) { return w * w * (3 - 2 * w); }

// ---- whether he can ----
static int PistolOut(void) {
    return RaceMod_Active() && Weapon == FLAG_PISTOLASER && ListVarGame[FLAG_PISTOLASER] && TabInv[FLAG_PISTOLASER].IdObj3D == 2
        && Comportement <= C_DISCRET && (PtrComportement->Flags & CF_WEAPON);
}
static int CanAim(void) {
    const T_OBJET *h = &ListObjet[NUM_PERSO];
    if (!PistolOut() || h->Move != MOVE_MANUAL || CinemaMode || NumObjFollow != NUM_PERSO || NewCube != -1 || h->LifePoint <= 0) return 0;
    if ((h->WorkFlags & (FALLING | ANIM_MASTER_GRAVITY | OBJ_DEAD)) || (h->Flags & INVISIBLE) || h->Obj.Body.Num == -1 || FlagClimbing) return 0;
    // (standing, walking or turning: not hit, jumping, seated or in anything else's animation)
    switch (h->GenAnim) {
    case GEN_ANIM_RIEN: case GEN_ANIM_MARCHE: case GEN_ANIM_RECULE: case GEN_ANIM_GAUCHE: case GEN_ANIM_DROITE: case GEN_ANIM_PISTOLASER: return 1;
    }
    return 0;
}

// ---- what he aims at ----
static void Way(double yaw, double pitch, double *d) { d[0] = cos(pitch) * sin(yaw); d[1] = sin(pitch); d[2] = cos(pitch) * cos(yaw); }
static void Muzzle(double *m) {
    const T_OBJ_3D *h = &ListObjet[NUM_PERSO].Obj;
    const double sy = sin(s.Yaw), cy = cos(s.Yaw), sp = sin(s.Pitch), cp = cos(s.Pitch), up = RACEAIM_MUZZLE_UP - RACEAIM_SHOULDER;
    const double f = RACEAIM_MUZZLE_FWD * cp - up * sp;
    m[0] = h->X + sy * f - cy * RACEAIM_MUZZLE_SIDE;
    m[1] = h->Y + RACEAIM_SHOULDER + RACEAIM_MUZZLE_FWD * sp + up * cp;
    m[2] = h->Z + cy * f + sy * RACEAIM_MUZZLE_SIDE;
}
// Somebody a bolt of his stops at (EXTRA.CPP ExtraCheckObjCol)
static int Stops(int n) {
    const T_OBJET *o = &ListObjet[n];
    return n != NUM_PERSO && o->Obj.Body.Num != -1 && !(o->WorkFlags & OBJ_DEAD) && o->XMax > o->XMin && !RaceMod_BallThrough(n) && !RaceHens_FliesThrough(n);
}
static int InCube(const double *p) { return p[0] >= 0 && p[0] <= 32256 && p[2] >= 0 && p[2] <= 32256 && p[1] >= 0; }
// From `from` along `d`, from `near` to `far` at most: how far to the first thing a bolt stops at, and who it is (-1: a wall, the ground
// or nothing)
static double Cast(const double *from, const double *d, double near_, double far_, int *who) {
    double best = far_;
    *who = -1;
    for (int n = 1; n < (int)NbObjets; n++) {
        if (!Stops(n) || (ListObjet[n].Flags & INVISIBLE)) continue;
        const T_OBJET *o = &ListObjet[n];
        const double lo[3] = {(double)o->Obj.X + o->XMin, (double)o->Obj.Y + o->YMin, (double)o->Obj.Z + o->ZMin};
        const double hi[3] = {(double)o->Obj.X + o->XMax, (double)o->Obj.Y + o->YMax, (double)o->Obj.Z + o->ZMax};
        double t0 = near_, t1 = best;
        for (int k = 0; k < 3 && t0 <= t1; k++) {
            if (fabs(d[k]) < 1e-9) { if (from[k] < lo[k] || from[k] > hi[k]) t1 = -1; continue; }
            double a = (lo[k] - from[k]) / d[k], b = (hi[k] - from[k]) / d[k];
            if (a > b) { const double c = a; a = b; b = c; }
            if (a > t0) t0 = a;
            if (b < t1) t1 = b;
        }
        if (t0 <= t1 && t0 < best) { best = t0; *who = n; }
    }
    T_OBJET *was = APtObj;
    APtObj = &ListObjet[NUM_PERSO];   // (the exterior's test asks how deep in water the one who moves is)
    const double step = CubeMode == CUBE_EXTERIEUR ? 120 : 90;
    for (double t = near_; t < best; t += step) {
        const double p[3] = {from[0] + d[0] * t, from[1] + d[1] * t, from[2] + d[2] * t};
        if (!InCube(p) || PtrWorldColBrick((S32)p[0], (S32)p[1], (S32)p[2])) {
            // (closer: the last clear place)
            double a = t > near_ ? t - step : near_, b = t;
            for (int k = 0; k < 6; k++) {
                const double m = (a + b) / 2, q[3] = {from[0] + d[0] * m, from[1] + d[1] * m, from[2] + d[2] * m};
                if (!InCube(q) || PtrWorldColBrick((S32)q[0], (S32)q[1], (S32)q[2])) b = m; else a = m;
            }
            best = a;
            *who = -1;
            break;
        }
    }
    APtObj = was;
    return best;
}
static int Hurts(int n) { return n > 0 && ListObjet[n].LifePoint > 0 && (ListObjet[n].Armure < 51 || RaceHens_Loose(n)); }   // (armour 51 and over: nothing hurts them)

static double EyeBack(void) { return RACEAIM_EYE_BACK * Clampd(0.4 + 0.6 * 480 / ModeDesiredY, 0.5, 1); }
// Outside: the eye over his shoulder, drawn in where something stands behind him
static void ShoulderEye(double *eye) {
    const T_OBJ_3D *h = &ListObjet[NUM_PERSO].Obj;
    double d[3];
    Way(s.Yaw, s.Pitch, d);
    const double pv[3] = {h->X - cos(s.Yaw) * RACEAIM_EYE_SIDE, h->Y + RACEAIM_EYE_UP, h->Z + sin(s.Yaw) * RACEAIM_EYE_SIDE};
    const double back = EyeBack();
    double room = back;
    T_OBJET *was = APtObj;
    APtObj = &ListObjet[NUM_PERSO];
    for (double t = 0; t < back + 60; t += 60) {
        const S32 x = (S32)(pv[0] - d[0] * t), y = (S32)(pv[1] - d[1] * t) - RACEAIM_EYE_CLEAR, z = (S32)(pv[2] - d[2] * t);
        if (x < 0 || x > 32256 || z < 0 || z > 32256 || PtrWorldColBrick(x, y, z)) { room = t - 120; break; }
    }
    APtObj = was;
    room = Clampd(room, RACEAIM_EYE_LEAST, back);
    // (in at once, out again gently)
    if (room < s.Back || s.Back <= 0) s.Back = room; else s.Back += (room - s.Back) * 0.08;
    for (int k = 0; k < 3; k++) eye[k] = pv[k] - d[k] * s.Back;
}

static void AimOutside(void) {
    double eye[3], d[3];
    ShoulderEye(eye);
    Way(s.Yaw, s.Pitch, d);
    const double t = Cast(eye, d, s.Back + 200, RACEAIM_FAR, &s.Who);
    s.Tx = eye[0] + d[0] * t; s.Ty = eye[1] + d[1] * t; s.Tz = eye[2] + d[2] * t;
}

// In a room: the picture is the same wherever he stands in it, so a pixel is so much of the way along the floor (its two axes projected
// from him); somebody under the crosshair is aimed at, else the place under it at the pistol's own height
static double ViewScale(void) { return PtrViewPixels(1000) / 1000.0; }
static void At(double x, double y, double z, double *px, double *py) { PtrProjectPoint((S32)x, (S32)y, (S32)z); *px = Xp; *py = Yp; }
static void AimInside(void) {
    const T_OBJ_3D *h = &ListObjet[NUM_PERSO].Obj;
    const double k = ViewScale(), y = h->Y + RACEAIM_MUZZLE_UP, w = 6000;
    double ox, oy, ax, ay, bx, by;
    At(h->X, y, h->Z, &ox, &oy);
    At(h->X + w, y, h->Z, &ax, &ay);
    At(h->X, y, h->Z + w, &bx, &by);
    ax = (ax - ox) / w; ay = (ay - oy) / w; bx = (bx - ox) / w; by = (by - oy) / w;
    // (kept on the screen)
    const double margin = 16 * k;
    s.Cx = Clampd(ox + s.Cx * k, margin, ModeDesiredX - margin) / k - ox / k;
    s.Cy = Clampd(oy + s.Cy * k, margin, ModeDesiredY - margin) / k - oy / k;
    const double cx = ox + s.Cx * k, cy = oy + s.Cy * k, det = ax * by - ay * bx;
    double dx = 0, dz = 0;
    if (fabs(det) > 1e-12) { dx = ((cx - ox) * by - (cy - oy) * bx) / det; dz = ((cy - oy) * ax - (cx - ox) * ay) / det; }
    s.Tx = h->X + dx; s.Ty = y; s.Tz = h->Z + dz;
    s.Who = -1;
    double best = 1e18;
    for (int n = 1; n < (int)NbObjets; n++) {
        if (!Stops(n) || (ListObjet[n].Flags & INVISIBLE)) continue;
        const T_OBJET *o = &ListObjet[n];
        const double mx = o->Obj.X + (o->XMin + o->XMax) / 2.0, mz = o->Obj.Z + (o->ZMin + o->ZMax) / 2.0;
        const double lo = o->Obj.Y + o->YMin, hi = o->Obj.Y + o->YMax, half = ((o->XMax - o->XMin) + (o->ZMax - o->ZMin)) / 4.0;
        double x0, y0, x1, y1;
        At(mx, lo, mz, &x0, &y0);
        At(mx, hi, mz, &x1, &y1);
        const double wide = fmax(half * (fabs(ax) + fabs(bx)) * 0.8, 9 * k), top = fmin(y0, y1) - 4 * k, bottom = fmax(y0, y1) + 6 * k;
        if (fabs(cx - x0) > wide || cy < top || cy > bottom) continue;
        const double e = (cx - x0) * (cx - x0) + (cy - (y0 + y1) / 2) * (cy - (y0 + y1) / 2);
        if (e < best) { best = e; s.Who = n; s.Tx = mx; s.Ty = (lo + hi) / 2; s.Tz = mz; }
    }
    // the way he turns to it (over his own place: as he was)
    const double fx = s.Tx - h->X, fz = s.Tz - h->Z, flat = sqrt(fx * fx + fz * fz);
    if (flat > 250) s.Yaw = atan2(fx, fz);
    s.Pitch = 0;
    if (flat > 250) {
        double m[3];
        Muzzle(m);
        s.Pitch = Clampd(atan2(s.Ty - m[1], fmax(flat - RACEAIM_MUZZLE_FWD, 200)), -RACEAIM_PITCH_MOST, RACEAIM_PITCH_MOST);
    }
}

// ---- in and out ----
static void Restore(void) {
    if (!s.View) return;
    s.View = 0;
    AlphaCam = s.OldAlpha; BetaCam = s.OldBeta; GammaCam = s.OldGamma; VueDistance = s.OldDist;
    VueOffsetX = s.OldX; VueOffsetY = s.OldY; VueOffsetZ = s.OldZ;
    StartXCube = s.OldSx; StartYCube = s.OldSy; StartZCube = s.OldSz;
    NearClip = ExtFov_NearClipNow(CLIP_NEAR);
}
static void Enter(void) {
    T_OBJET *h = &ListObjet[NUM_PERSO];
    s.On = 1;
    s.Yaw = Radians(h->Obj.Beta);
    s.Pitch = 0;
    s.Kick = 0;
    s.Who = -1;
    memset(s.Held, 0, sizeof(s.Held));
    if (CubeMode == CUBE_EXTERIEUR) {
        if (!s.View) {
            s.View = 1;
            s.W = 0;
            s.OldAlpha = AlphaCam; s.OldBeta = BetaCam; s.OldGamma = GammaCam; s.OldDist = VueDistance;
            s.OldX = VueOffsetX; s.OldY = VueOffsetY; s.OldZ = VueOffsetZ;
            s.OldSx = StartXCube; s.OldSy = StartYCube; s.OldSz = StartZCube;
            s.FromEye[0] = CameraX; s.FromEye[1] = CameraY; s.FromEye[2] = CameraZ;
            s.FromAlpha = CameraAlpha; s.FromBeta = CameraBeta; s.FromGamma = CameraGamma;
        }
        s.ViewLast = TimerRefHR;
        s.Back = 0;
    } else {
        double ox, oy, ax, ay;
        const double k = ViewScale(), y = h->Obj.Y + RACEAIM_MUZZLE_UP;
        At(h->Obj.X, y, h->Obj.Z, &ox, &oy);
        At(h->Obj.X + sin(s.Yaw) * RACEAIM_START, y, h->Obj.Z + cos(s.Yaw) * RACEAIM_START, &ax, &ay);
        s.Cx = (ax - ox) / k; s.Cy = (ay - oy) / k;
    }
    if (s.Helps < RACEAIM_HELPS) { s.Helps++; s.HelpAt = TimerRefHR ? TimerRefHR : 1; }
    s.Hinted = 1; s.OutAt = 0;
    Log_Info("[aim] free aim, scene %d at (%d,%d,%d) facing %d", (int)NumCube, (int)h->Obj.X, (int)h->Obj.Y, (int)h->Obj.Z, (int)h->Obj.Beta);
}
static void Leave(const char *why) {
    if (!s.On) return;
    s.On = 0;
    s.HelpAt = 0;
    s.ViewLast = TimerRefHR;
    Log_Info("[aim] out of free aim: %s", why);
}
void RaceAim_Drop(void) {
    Leave("another scene or screen");
    Restore();
    s.Raise = s.Kick = 0;
    s.Down = s.Long = 0;
}

static void Shoot(void) {
    T_OBJET *h = &ListObjet[NUM_PERSO];
    if (SearchAnim(GEN_ANIM_PISTOLASER, NUM_PERSO) == -1 || !SearchPtrAnimAction) return;
    U8 *actions = h->PtrAnimAction;
    const S32 frame = h->Obj.LastFrame;
    h->PtrAnimAction = SearchPtrAnimAction;
    h->Obj.LastFrame = RACEAIM_SHOT_FRAME;
    s.Throwing = 1;
    GereAnimAction(h, NUM_PERSO);
    s.Throwing = 0;
    h->Obj.LastFrame = RACEAIM_SHOT_FRAME + 1;   // (its sounds: the animation has them a frame later)
    GereAnimAction(h, NUM_PERSO);
    h->PtrAnimAction = actions;
    h->Obj.LastFrame = frame;
    s.ShotAt = TimerRefHR;
    s.Kick = 1;
}
S32 RaceAim_Throw(S32 numobj, S32 *x, S32 *y, S32 *z, S32 *alpha, S32 *beta, S32 *speed) {
    if (!s.Throwing || numobj != NUM_PERSO) return FALSE;
    double m[3], d[3];
    Muzzle(m);
    d[0] = s.Tx - m[0]; d[1] = s.Ty - m[1]; d[2] = s.Tz - m[2];
    const double flat = sqrt(d[0] * d[0] + d[2] * d[2]);
    if (flat < 200) Way(s.Yaw, s.Pitch, d);   // (something right at the muzzle: on the way he aims)
    *x = (S32)floor(m[0] + 0.5); *y = (S32)floor(m[1] + 0.5); *z = (S32)floor(m[2] + 0.5);
    *alpha = AngleOf(atan2(d[1], sqrt(d[0] * d[0] + d[2] * d[2])));
    *beta = AngleOf(atan2(d[0], d[2]));
    *speed = RACEAIM_SPEED;
    Log_Info("[aim] shot from (%d,%d,%d) at (%.0f,%.0f,%.0f), actor %d", (int)*x, (int)*y, (int)*z, s.Tx, s.Ty, s.Tz, s.Who);
    return TRUE;
}

// How fast an arrow held `t` seconds moves the aim
static double Ramp(double t, double slow, double fast) { const double w = Clampd(t / RACEAIM_RAMP, 0, 1); return slow + (fast - slow) * w * w; }

U32 RaceAim_Input(U32 input) {
    double dt = (TimerRefHR - s.Last) / 1000.0;
    s.Last = TimerRefHR;
    dt = Clampd(dt, 0, 0.1);
    s.Raise = Clampd(s.Raise + (s.On ? dt : -dt) / RACEAIM_POSE_S, 0, 1);
    s.Kick = Clampd(s.Kick - dt / RACEAIM_KICK_S, 0, 1);
    const int fire = (input & I_THROW) != 0, esc = (input & I_MENUS) || MyKey == K_ESC;
    if (s.EatFire && !fire) s.EatFire = 0;
    if (s.EatEsc && !esc) s.EatEsc = 0;
    if (s.EatEsc) { input &= ~(U32)I_MENUS; MyKey = 0; }
    if (s.EatFire) input &= ~(U32)I_THROW;
    if (!PistolOut()) {
        Leave("the pistol put away");
        s.Down = 0; s.OutAt = 0;
        return input;
    }
    if (!s.Hinted) {
        // (the pistol in his hand and he able to use it: told of free aim, once)
        if (!CanAim()) s.OutAt = 0;
        else if (!s.OutAt) s.OutAt = TimerRefHR ? TimerRefHR : 1;
        else if (TimerRefHR - s.OutAt > RACEAIM_HELP_MS + 600) s.Hinted = 1;
    }
    // the fire button: a tap or held
    int tapped = 0;
    if (fire && !s.EatFire) {
        if (!s.Down) { s.Down = 1; s.Long = 0; s.DownAt = TimerRefHR; }
        else if (TimerRefHR - s.DownAt >= RACEAIM_TAP_MS) s.Long = 1;
    } else if (s.Down) {
        tapped = !s.Long;
        s.Down = 0;
    }
    if (!s.On) {
        if (!tapped || !CanAim()) return input;
        Enter();
        s.EatArrows = input & (I_LEFT | I_RIGHT | I_UP | I_DOWN);
    } else if (tapped) Leave("the fire button");
    else if (esc && !s.EatEsc) { Leave("Esc"); s.EatEsc = 1; }
    else if (!CanAim()) Leave("he can't");
    else if (input & (I_HELP | I_OPTIONS | I_SAVE | I_LOAD | I_INVENTORY | I_HOLOMAP | I_COMPORTEMENT)) { RaceAim_Drop(); return input; }   // (another screen: the view back first)
    if (!s.On) {
        if (s.EatEsc) { input &= ~(U32)I_MENUS; MyKey = 0; }
        if (fire) { s.EatFire = 1; s.Down = 0; }
        return input & ~(U32)I_THROW;
    }
    // the arrows
    static const U32 keys[4] = {I_LEFT, I_RIGHT, I_UP, I_DOWN};
    s.EatArrows &= input;
    const U32 arrows = input & ~s.EatArrows;
    for (int k = 0; k < 4; k++) s.Held[k] = (arrows & keys[k]) && !(arrows & keys[k ^ 1]) ? s.Held[k] + dt : 0;
    const double across = s.Held[1] > 0 ? 1 : s.Held[0] > 0 ? -1 : 0, up = s.Held[2] > 0 ? 1 : s.Held[3] > 0 ? -1 : 0;
    const double ta = s.Held[0] + s.Held[1], tu = s.Held[2] + s.Held[3];
    if (CubeMode == CUBE_EXTERIEUR) {
        s.Yaw -= across * Ramp(ta, RACEAIM_YAW_SLOW, RACEAIM_YAW_FAST) * dt;
        s.Pitch = Clampd(s.Pitch + up * Ramp(tu, RACEAIM_PITCH_SLOW, RACEAIM_PITCH_FAST) * dt, -RACEAIM_PITCH_MOST, RACEAIM_PITCH_MOST);
        AimOutside();
    } else {
        s.Cx += across * Ramp(ta, RACEAIM_CROSS_SLOW, RACEAIM_CROSS_FAST) * dt;
        s.Cy -= up * Ramp(tu, RACEAIM_CROSS_SLOW, RACEAIM_CROSS_FAST) * dt;
        AimInside();
    }
    s.Red = Hurts(s.Who);
    ListObjet[NUM_PERSO].Obj.Beta = AngleOf(s.Yaw);
    if (s.Long && s.Down && s.Raise >= 1 && TimerRefHR - s.ShotAt >= RACEAIM_EVERY_MS) Shoot();
    MyKey = MyKey == K_ESC ? 0 : MyKey;
    return input & ~(U32)(I_JOY | I_THROW | I_ACTION_M | I_ACTION_ALWAYS | I_ESQUIVE | I_MENUS | I_RETURN | I_CAMERA | I_CAMERA_LEVEL_PLUS | I_CAMERA_LEVEL_MOINS);
}

// ---- the view ----
// How a view sees him: the way to him, how far along the ground and how much higher he is, and how far from the way it looks
typedef struct { double Way, Flat, Up, OffYaw, OffPitch; } T_AIM_SIGHT;
static double Turn(double a) { return a - 2 * M_PI * floor((a + M_PI) / (2 * M_PI)); }
static T_AIM_SIGHT SightOf(const double *him, const double *eye, double yaw, double pitch) {
    const double x = him[0] - eye[0], y = him[1] - eye[1], z = him[2] - eye[2], flat = fmax(sqrt(x * x + z * z), 1), way = atan2(x, z);
    const T_AIM_SIGHT v = {way, flat, y, Turn(yaw - way), pitch - atan2(y, flat)};
    return v;
}
S32 RaceAim_HasView(void) { return s.View; }
S32 RaceAim_PlaceView(void) {
    if (!s.View) return FALSE;
    if (CubeMode != CUBE_EXTERIEUR || CinemaMode || (!s.On && NumObjFollow != NUM_PERSO)) {
        Leave("a scene plays");
        Restore();
        if (CubeMode == CUBE_EXTERIEUR) FollowCamSetView();
        return TRUE;
    }
    const double dt = Clampd((TimerRefHR - s.ViewLast) / 1000.0, 0, 0.1);
    s.ViewLast = TimerRefHR;
    s.W = Clampd(s.W + (s.On ? dt : -dt) / RACEAIM_VIEW_S, 0, 1);
    if (!s.On && s.W <= 0) {
        Restore();
        FollowCamSetView();
        return TRUE;
    }
    // between the view he left and the one over his shoulder: round him, so that he stays in the picture on the way
    const T_OBJ_3D *h = &ListObjet[NUM_PERSO].Obj;
    const double w = Smooth(s.W), him[3] = {(double)h->X, h->Y + RACEAIM_SHOULDER, (double)h->Z};
    double eye[3], d[3];
    ShoulderEye(eye);
    const T_AIM_SIGHT a = SightOf(him, s.FromEye, M_PI - Radians(s.FromBeta), -Radians(s.FromAlpha)), b = SightOf(him, eye, s.Yaw, s.Pitch);
    const double way = a.Way + Turn(b.Way - a.Way) * w, flat = a.Flat + (b.Flat - a.Flat) * w, up = a.Up + (b.Up - a.Up) * w;
    eye[0] = him[0] - sin(way) * flat; eye[1] = him[1] - up; eye[2] = him[2] - cos(way) * flat;
    AlphaCam = AngleOf(-(atan2(up, flat) + a.OffPitch + (b.OffPitch - a.OffPitch) * w));
    BetaCam = AngleOf(M_PI - (way + a.OffYaw + (b.OffYaw - a.OffYaw) * w));
    GammaCam = AngleOf(Radians(s.FromGamma) * (1 - w));
    VueDistance = RACEAIM_VIEW_DIST;
    Way(M_PI - Radians(BetaCam), -Radians(AlphaCam), d);
    VueOffsetX = (S32)floor(eye[0] + d[0] * RACEAIM_VIEW_DIST + 0.5);
    VueOffsetY = (S32)floor(eye[1] + d[1] * RACEAIM_VIEW_DIST + 0.5);
    VueOffsetZ = (S32)floor(eye[2] + d[2] * RACEAIM_VIEW_DIST + 0.5);
    StartXCube = h->X / SIZE_BRICK_XZ; StartYCube = h->Y / SIZE_BRICK_Y; StartZCube = h->Z / SIZE_BRICK_XZ;
    if (NearClip > RACEAIM_NEAR) NearClip = RACEAIM_NEAR;
    FollowCamSetView();
    const S32 now[7] = {AlphaCam, BetaCam, GammaCam, VueDistance, VueOffsetX, VueOffsetY, VueOffsetZ};
    const S32 moved = memcmp(now, s.Seen, sizeof(now)) != 0;
    memcpy(s.Seen, now, sizeof(now));
    return moved;
}

// ---- him ----
// (the game's turning of a bone and the angles that give a turning: RACESKATE.CPP MatStd, MatAngles)
typedef struct { double M[3][3]; } T_AIM_MAT;
typedef struct { U16 OrgGroupe, OrgPoint, NbPts, NbNorm; } T_AIM_GROUPE;
static T_AIM_MAT MatStd(double a, double b, double g) {
    const double sa = sin(a), ca = cos(a), sb = sin(b), cb = cos(b), sg = sin(g), cg = cos(g);
    const T_AIM_MAT m = {{{cg * cb, -sg, cg * sb}, {sg * ca * cb + sb * sa, ca * cg, sb * sg * ca - cb * sa}, {sa * sg * cb - ca * sb, sa * cg, sa * sg * sb + ca * cb}}};
    return m;
}
static T_AIM_MAT MatMul(const T_AIM_MAT &a, const T_AIM_MAT &b) {
    T_AIM_MAT m;
    for (int i = 0; i < 3; i++)
        for (int j = 0; j < 3; j++) m.M[i][j] = a.M[i][0] * b.M[0][j] + a.M[i][1] * b.M[1][j] + a.M[i][2] * b.M[2][j];
    return m;
}
static T_AIM_MAT MatBack(const T_AIM_MAT &a) {
    T_AIM_MAT m;
    for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) m.M[i][j] = a.M[j][i];
    return m;
}
static void MatAngles(const T_AIM_MAT &m, double *a, double *b, double *g) {
    const double sg = Clampd(-m.M[0][1], -1, 1);
    *g = asin(sg);
    if (fabs(sg) > 0.99999) { *a = 0; *b = atan2(m.M[1][2] / sg, m.M[1][0] / sg); }
    else { *a = atan2(m.M[2][1], m.M[1][1]); *b = atan2(m.M[0][2], m.M[0][0]); }
}
static T_AIM_MAT BoneMat(const T_GROUP_INFO *f) { return f->Type == TYPE_ROTATE ? MatStd(Radians(f->Alpha), Radians(f->Beta), Radians(f->Gamma)) : MatStd(0, 0, 0); }
// A bone (and all that hangs on it) turned up by `up` radians about his own width, wherever the bones it hangs on have turned it
static void Tilt(const T_AIM_GROUPE *groups, T_GROUP_INFO *frame, int bone, double up) {
    T_GROUP_INFO *f = &frame[bone - 1];
    if (f->Type != TYPE_ROTATE) return;
    T_AIM_MAT hangs = MatStd(0, 0, 0);
    for (int g = groups[bone].OrgGroupe, n = 0; g > 0 && n < 30; g = groups[g].OrgGroupe, n++) hangs = MatMul(BoneMat(&frame[g - 1]), hangs);
    const T_AIM_MAT turned = MatMul(MatMul(MatBack(hangs), MatStd(-up, 0, 0)), MatMul(hangs, BoneMat(f)));
    double a, b, g;
    MatAngles(turned, &a, &b, &g);
    f->Alpha = (S16)AngleOf(a); f->Beta = (S16)AngleOf(b); f->Gamma = (S16)AngleOf(g);
}
static struct { int On; T_GROUP_INFO Frame[30]; } s_posed;
void RaceAim_Pose(T_OBJ_3D *obj, S32 before) {
    if (!before) {
        if (s_posed.On) memcpy(obj->CurrentFrame, s_posed.Frame, sizeof(s_posed.Frame));
        s_posed.On = 0;
        return;
    }
    if (s.Raise <= 0 || !PistolOut()) return;
    const S32 num = SearchAnim(GEN_ANIM_PISTOLASER, NUM_PERSO);
    if (num == -1 || !TransFctAnim) return;
    const U16 *anim = (const U16 *)TransFctAnim(num);
    const T_BODY_HEADER *body = (const T_BODY_HEADER *)(TransFctBody ? TransFctBody(obj->Body.Num) : obj->Body.Ptr);
    if (!anim || !body || anim[0] <= RACEAIM_POSE_FRAME || obj->NbGroups < BONES_LEAST || anim[1] < obj->NbGroups || anim[1] > 30 || body->NbGroupes < anim[1]) return;
    s_posed.On = 1;
    memcpy(s_posed.Frame, obj->CurrentFrame, sizeof(s_posed.Frame));
    // his frame over to the pistol's, both hands out (FRAME.CPP ObjectSetFrame: where a frame's bones are)
    const T_GROUP_INFO *aim = (const T_GROUP_INFO *)((const U8 *)anim + (anim[1] * 8 + 8) * RACEAIM_POSE_FRAME + 8 + 16);
    T_GROUP_INFO *fr = obj->CurrentFrame;
    const double w = Smooth(s.Raise);
    for (U32 k = 0; k + 1 < anim[1]; k++) {
        if (k + 1 >= obj->NbGroups) { fr[k] = aim[k]; continue; }   // (the pistol's own bone: his other animations have none)
        if (fr[k].Type != aim[k].Type) { if (w > 0.5) fr[k] = aim[k]; continue; }
        S16 *to = &fr[k].Alpha;
        const S16 *at = &aim[k].Alpha;
        for (int i = 0; i < 3; i++) {
            if (fr[k].Type == TYPE_ROTATE) to[i] = (S16)((to[i] + (S32)floor((double)((((at[i] - to[i]) & 4095) ^ 2048) - 2048) * w + 0.5)) & 4095);
            else to[i] = (S16)(to[i] + (S32)floor((at[i] - to[i]) * w + 0.5));
        }
    }
    // ... and up or down to what he aims at: his chest half of it, his arms the rest, his head a little
    const T_AIM_GROUPE *groups = (const T_AIM_GROUPE *)((const U8 *)body + body->OffGroupes);
    const double up = s.Pitch * w, kick = RACEAIM_KICK * s.Kick * w;
    Tilt(groups, fr, BONE_CHEST, up * 0.5);
    Tilt(groups, fr, BONE_ARM_R, up * 0.5 + kick);
    Tilt(groups, fr, BONE_ARM_L, up * 0.5 + kick);
    Tilt(groups, fr, BONE_HEAD, up * 0.35);
}

// ---- the display ----
static void AimLineOfText(S32 x, S32 y, char *buf) {
    if (RaceMod_UnderBox(y, y + 38)) return;   // (not over what someone says)
    const S32 w = SizeFont(buf), x0 = x - w / 2;
    ColorFont(GpuOverlay_Black());
    Font(x0 + 2, y + 2, buf);
    ColorFont(LBAWHITE);
    Font(x0, y, buf);
    BoxMovingAdd(x0 - 4, y - 4, x0 + w + 6, y + 38);
}
// The words in the game's language, on two lines at their gap where one is too wide for the screen: the next free line's place. From
// the top down, or (`up`) with the last line at `y`.
static S32 AimText(S32 x, S32 y, const char *text, int up = 0) {
    char buf[200];
    snprintf(buf, sizeof(buf), "%s", RaceTxCp(text));
    char *gap = SizeFont(buf) > (S32)ModeDesiredX - 12 ? strstr(buf, "   ") : NULL;
    if (gap) {
        *gap = 0;
        AimLineOfText(x, up ? y - 38 : y, buf);
        AimLineOfText(x, up ? y : y + 38, gap + 3);
        return y + 76;
    }
    AimLineOfText(x, y, buf);
    return y + 38;
}
static void AimLine(double x0, double y0, double x1, double y1, S32 thick, S32 colour) {
    const int steep = fabs(y1 - y0) > fabs(x1 - x0);
    for (S32 k = -(thick - 1) / 2; k <= thick / 2; k++) {
        const S32 ax = (S32)floor(x0 + 0.5) + (steep ? k : 0), ay = (S32)floor(y0 + 0.5) + (steep ? 0 : k);
        const S32 bx = (S32)floor(x1 + 0.5) + (steep ? k : 0), by = (S32)floor(y1 + 0.5) + (steep ? 0 : k);
        Line(ax, ay, bx, by, colour);
    }
}
static void Cross(double x, double y, double r, S32 thick, S32 colour) {
    double px = x + r, py = y;
    for (int i = 1; i <= 24; i++) {
        const double a = i * (2 * M_PI / 24), qx = x + r * cos(a), qy = y + r * sin(a);
        AimLine(px, py, qx, qy, thick, colour);
        px = qx; py = qy;
    }
    for (int i = 0; i < 4; i++) {
        const double c = i == 0 ? 1 : i == 2 ? -1 : 0, q = i == 1 ? 1 : i == 3 ? -1 : 0;
        AimLine(x + c * r * 0.6, y + q * r * 0.6, x + c * r * 1.5, y + q * r * 1.5, thick, colour);
    }
    AimLine(x - thick / 2, y, x + thick / 2, y, thick, colour);
}
void RaceAim_Draw(void) {
    const S32 width = (S32)ModeDesiredX, height = (S32)ModeDesiredY;
    const int hint = !s.On && !s.Hinted && s.OutAt && TimerRefHR - s.OutAt > 600 && CanAim();
    if (!s.On && !hint) return;
    MemoClipWindow();
    UnsetClipWindow();
    const double k = height / 480.0;
    const S32 thick = k > 1.6 ? 2 : 1;
    if (s.On && !(CubeMode == CUBE_EXTERIEUR && s.W < 0.6)) {
        double x, y;
        if (CubeMode == CUBE_EXTERIEUR) At(s.Tx, s.Ty, s.Tz, &x, &y);
        else {
            // in a room: where the bolt goes, in dashes, as far as it gets
            double m[3], d[3], ox, oy, ex, ey;
            Muzzle(m);
            d[0] = s.Tx - m[0]; d[1] = s.Ty - m[1]; d[2] = s.Tz - m[2];
            const double far_ = sqrt(d[0] * d[0] + d[1] * d[1] + d[2] * d[2]);
            const T_OBJ_3D *h = &ListObjet[NUM_PERSO].Obj;
            At(h->X, h->Y + RACEAIM_MUZZLE_UP, h->Z, &ox, &oy);
            x = ox + s.Cx * ViewScale(); y = oy + s.Cy * ViewScale();
            if (far_ > 300) {
                int who;
                for (int i = 0; i < 3; i++) d[i] /= far_;
                const double t = Cast(m, d, 60, far_, &who);
                At(m[0], m[1], m[2], &ox, &oy);
                At(m[0] + d[0] * t, m[1] + d[1] * t, m[2] + d[2] * t, &ex, &ey);
                const double len = sqrt((ex - ox) * (ex - ox) + (ey - oy) * (ey - oy)), dash = 9 * k;
                for (double a = dash; a < len; a += dash * 2) {
                    const double b = fmin(a + dash * 0.6, len);
                    AimLine(ox + (ex - ox) * a / len, oy + (ey - oy) * a / len, ox + (ex - ox) * b / len, oy + (ey - oy) * b / len, thick + 1, RACEAIM_RED);
                }
                BoxMovingAdd((S32)fmin(ox, ex) - 4, (S32)fmin(oy, ey) - 4, (S32)fmax(ox, ex) + 4, (S32)fmax(oy, ey) + 4);
            }
        }
        const double r = 11 * k;
        // (red the palette has only dark: thicker, to be seen)
        Cross(x + 1, y + 1, r, thick + 1 + s.Red, GpuOverlay_Black());
        Cross(x, y, r, thick + s.Red, s.Red ? RACEAIM_RED : LBAWHITE);
        BoxMovingAdd((S32)(x - r * 1.7) - 4, (S32)(y - r * 1.7) - 4, (S32)(x + r * 1.7) + 5, (S32)(y + r * 1.7) + 5);
    }
    if (LbaFont && (hint || (s.HelpAt && TimerRefHR - s.HelpAt < RACEAIM_HELP_MS))) {
        void *font = PtrFont;
        const S32 leave = InterLeave, space = InterSpace;
        SetFont(LbaFont, 2, 8);
        if (hint) AimText(width / 2, height - 60, "Tap fire: free aim   Hold fire: shoot", 1);
        else {
            // (at the top: he stands at the bottom)
            const S32 y = RaceHens_Has((S32)NumCube) ? 58 : 14;   // (under the hens' and the barley's counts)
            AimText(width / 2, AimText(width / 2, y, "Arrows: aim   Hold fire: shoot"), "Tap fire or Esc: stop aiming");
        }
        PtrFont = font;
        InterLeave = leave;
        InterSpace = space;
    }
    RestoreClipWindow();
}
