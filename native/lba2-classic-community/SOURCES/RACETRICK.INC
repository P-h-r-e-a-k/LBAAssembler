// A jump's trick, seen (the user, 2026-12-29: "Let's make some random trick animations for Twinsen's car when he does a trick on a jump").
// Included by RACEMOD.CPP before TrickFrame, which starts one as the handbrake's key is tapped in the air: till then a trick was a ring of
// sparks and a word, the car flying on level as ever. Now it is one of the tricks below, another one each time, among those the rest of the
// flight has the time for -- over a small jump a whip or a roll, over a long one a double roll or a flip with a spin in it.
//
// Drawn only: the car is where its flight has it and faces its way, for the race, the camera, the ghost's record and the landing. Round its
// drawing (RaceMod_TrickPose, OBJECT.CPP; a car he drives as, DrawDriveAsOn) it is turned in its own frame about its middle -- rolled about
// its length, then pitched, then yawed -- and put back after. The turning is done before the car is down: what is left of the flight is
// read from its animation (a jump of the track's) or its way (a carried jump, from its lip on: up the ramp the car is still on the ground).

#define TRICK_AFTER_LIP 110                // ms into a flight before a car is turned: clear of its ramp
#define TRICK_BEFORE_LAND 90               // ... and done so long before it is down
#define TRICK_LEAST 330                    // no turning in less than this
#define TRICK_LIFT 170.0                   // drawn so much higher at the turn's middle: its corners clear of the ramps
#define TRICK_MIDDLE 400.0                 // the car's middle over the ground it stands on (its body 906 high, its wheels' axles at 200)
#define TRICK_END 110                      // ms for the rest of a turn once the car is down, or put back on the road, before it was done

// How a turning goes: whole turns eased in and out, or a lean out and back (out by TRICK_OUT of its time, held, back in the last of it)
enum { TRICK_SPIN, TRICK_OUT_AND_BACK };
typedef struct {
    const char *Name;
    S32 Least, Most;                       // the time it needs, and the longest it is drawn out to
    double Roll, Pitch, Yaw;               // whole turns: its own, + rolled to its left, + nose down, + to its left
    double LeanRoll, LeanPitch, LeanYaw;   // radians out and back, over the turns
} T_CAR_TRICK;
static const T_CAR_TRICK s_carTricks[] = {
    {"whip", TRICK_LEAST, 700, 0, 0, 0, 0.38, -0.12, 0.95},
    {"table top", 480, 1000, 0, 0, 0, 1.45, -0.20, 0.35},
    {"barrel roll", 520, 1000, 1, 0, 0, 0, -0.12, 0},
    {"flat spin", 560, 1050, 0, 0, 1, -0.22, -0.10, 0},
    {"backflip", 620, 1150, 0, -1, 0, 0, 0, 0},
    {"front flip", 620, 1150, 0, 1, 0, 0, 0, 0},
    {"off-axis spin", 680, 1200, 0, 0, 1, 0.95, -0.45, 0},
    {"rocket", 700, 1200, 1, 0, 0, 0, -1.30, 0},
    {"double roll", 1000, 1700, 2, 0, 0, 0, -0.12, 0},
    {"backflip with a spin", 1000, 1700, 0, -1, 1, 0, 0, 0},
    {"double spin", 1050, 1700, 0, 0, 2, 0.35, -0.15, 0},
};
#define TRICK_KINDS ((int)(sizeof(s_carTricks) / sizeof(s_carTricks[0])))
static struct { int Wanted, On, Kind, Side, Last, Last2; S32 From, Ms; U32 Seed; } s_carTrick = {0, 0, 0, 1, -1, -1, 0, 0, 0};
static struct { int On; S32 X, Y, Z, Alpha, Beta, Gamma; } s_trickPosed;

// How long the car still flies, ms (0: about to land, or not off its ramp yet -- `*waits` then)
static S32 TrickAirLeft(S32 now, int *waits) {
    *waits = 0;
    if (s_arcOn >= 0) {
        const T_RACE_ARC *a = &s_arcs[s_arcOn];
        const double lip = a->S[a->Lip - a->Foot], land = a->S[a->Land - a->Foot];
        const double v = a->FlightMs > 0 ? (land - lip) * 1000.0 / a->FlightMs : s_arcV;
        if (v <= 0) return 0;
        if (s_arcS < lip + v * TRICK_AFTER_LIP / 1000) { *waits = 1; return 0; }
        return s_arcS >= land ? 0 : (S32)((land - s_arcS) * 1000 / v);
    }
    if (s_flying < 0) return 0;
    if (now - s_airFrom < TRICK_AFTER_LIP) { *waits = 1; return 0; }
    const T_OBJ_3D *obj = &ListObjet[NUM_PERSO].Obj;
    const U8 *anim = (const U8 *)obj->Anim.Ptr;
    if (TransFctAnim) anim = (const U8 *)TransFctAnim(obj->Anim.Num);
    if (!anim) return 0;
    // (its last two keyframes are the landing: down on its wheels, and its springs)
    const S32 frames = ((const U16 *)anim)[0], groups = ((const U16 *)anim)[1], down = frames - 2;
    if (obj->NextFrame >= down) return 0;
    double ms = (S32)(obj->NextTimer - now) > 0 ? (double)(S32)(obj->NextTimer - now) : 0;
    for (S32 k = obj->NextFrame + 1; k < down; k++) ms += *(const U16 *)(anim + 8 + k * (groups + 1) * 8);
    return (S32)(ms / (s_jumpRate > 0 ? s_jumpRate : 1));
}

static U32 TrickRandom(void) {
    s_carTrick.Seed = s_carTrick.Seed * 1103515245u + 12345u;
    return (s_carTrick.Seed >> 8) & 0xFFFF;
}

// A trick asked for: begun as soon as the car is clear of its ramp, one of those there is the time for and not one of the last two.
static void TrickStart(S32 now) {
    int waits;
    const S32 left = TrickAirLeft(now, &waits) - TRICK_BEFORE_LAND;
    if (waits) return;
    s_carTrick.Wanted = 0;
    if (left < TRICK_LEAST) { Log_Info("[racemod] jump trick: %d ms of the flight left, no turning in that", (int)left); return; }
    if (!s_carTrick.Seed) s_carTrick.Seed = (U32)SDL_GetTicks() | 1;
    int fits[TRICK_KINDS], n = 0;
    for (int pass = 0; pass < 2 && !n; pass++)
        for (int k = 0; k < TRICK_KINDS; k++)
            if (s_carTricks[k].Least <= left && (pass || (k != s_carTrick.Last && k != s_carTrick.Last2))) fits[n++] = k;
    // (over a long jump a small one less often: the lean ones only when little else fits)
    int kind = fits[TrickRandom() % (U32)n];
    if (left >= 800 && s_carTricks[kind].Least < 520) kind = fits[TrickRandom() % (U32)n];
    // (LBA2_TRICK=<number>: that one every time, to look at it)
    const char *env = getenv("LBA2_TRICK");
    if (env && env[0]) kind = (int)((U32)atoi(env) % (U32)TRICK_KINDS);
    const T_CAR_TRICK *t = &s_carTricks[kind];
    s_carTrick.Last2 = s_carTrick.Last; s_carTrick.Last = kind;
    s_carTrick.On = 1; s_carTrick.Kind = kind; s_carTrick.Side = TrickRandom() & 1 ? 1 : -1;
    s_carTrick.From = now; s_carTrick.Ms = left < t->Most ? left : t->Most;
    Log_Info("[racemod] jump trick: %s%s, %d ms of the %d left", t->Name, s_carTrick.Side < 0 ? " to the right" : "", (int)s_carTrick.Ms, (int)left);
}

// Every frame the car is driven (TrickFrame): the turning begun, and brought to its end if the flight is over before it.
static void TrickTurning(S32 now, int driving, int air) {
    if (!driving || s_rescue) { s_carTrick.Wanted = s_carTrick.On = 0; return; }
    if (s_carTrick.Wanted) { if (air) TrickStart(now); else s_carTrick.Wanted = 0; }
    if (!s_carTrick.On) return;
    const S32 gone = now - s_carTrick.From;
    if (gone < 0 || gone >= s_carTrick.Ms) { s_carTrick.On = 0; return; }
    if (!air && s_carTrick.Ms - gone > TRICK_END) {
        // (the rest of it in TRICK_END: as far on as it is, from now on that much quicker)
        const double done = (double)gone / s_carTrick.Ms;
        const S32 ms = (S32)(TRICK_END / (1 - done));
        Log_Info("[racemod] jump trick: down %d ms before its end", (int)(s_carTrick.Ms - gone));
        s_carTrick.From = now - (S32)(ms * done); s_carTrick.Ms = ms;
    }
}

// `obj` as the trick has it now; FALSE when there is none
static int TrickTurn(T_OBJ_3D *obj) {
    if (!s_carTrick.On || Comportement != C_BUGGY) return 0;
    double p = (double)(TimerRefHR - s_carTrick.From) / s_carTrick.Ms;
    if (p <= 0 || p >= 1) return 0;
    const T_CAR_TRICK *t = &s_carTricks[s_carTrick.Kind];
    // (a turn: quickest in its middle, never at a stand; a lean: out, held, back)
    const double turn = 2 * RACE_PI * (p - 0.7 * sin(2 * RACE_PI * p) / (2 * RACE_PI));
    double lean = p < 0.35 ? p / 0.35 : p > 0.65 ? (1 - p) / 0.35 : 1;
    lean = lean * lean * (3 - 2 * lean);
    const double side = s_carTrick.Side;
    const double roll = side * (t->Roll * turn + t->LeanRoll * lean), pitch = t->Pitch * turn + t->LeanPitch * lean, yaw = side * (t->Yaw * turn + t->LeanYaw * lean);
    // M, the car's own turning -- M(Alpha) M(Gamma) M(Beta), see CarPose --, times T = Mb(yaw) Ma(pitch) Mg(-roll)
    const double a = Radians(obj->Alpha & 4095), b = Radians(obj->Beta & 4095), g = Radians(obj->Gamma & 4095);
    const double sa = sin(a), ca = cos(a), sb = sin(b), cb = cos(b), sg = sin(g), cg = cos(g);
    const double m[3][3] = {{cg * cb, -sg, cg * sb}, {ca * sg * cb + sa * sb, ca * cg, ca * sg * sb - sa * cb}, {sa * sg * cb - ca * sb, sa * cg, sa * sg * sb + ca * cb}};
    const double sy = sin(yaw), cy = cos(yaw), sp = sin(pitch), cp = cos(pitch), sr = sin(-roll), cr = cos(-roll);
    const double q[3][3] = {{cy * cr + sy * sp * sr, -cy * sr + sy * sp * cr, sy * cp}, {cp * sr, cp * cr, -sp}, {-sy * cr + cy * sp * sr, sy * sr + cy * sp * cr, cy * cp}};
    double r[3][3];
    for (int i = 0; i < 3; i++)
        for (int j = 0; j < 3; j++) r[i][j] = m[i][0] * q[0][j] + m[i][1] * q[1][j] + m[i][2] * q[2][j];
    // (about its middle, and a little higher while it turns)
    obj->X += (S32)lround((m[0][1] - r[0][1]) * TRICK_MIDDLE);
    obj->Y += (S32)lround((m[1][1] - r[1][1]) * TRICK_MIDDLE + TRICK_LIFT * sin(RACE_PI * p));
    obj->Z += (S32)lround((m[2][1] - r[2][1]) * TRICK_MIDDLE);
    obj->Gamma = TurnRound(asin(fmax(-1.0, fmin(1.0, -r[0][1]))));
    if (fabs(r[0][1]) > 0.99999) {
        // (on its side across the world's X: Alpha and Beta turn about the same line, all of it Beta's)
        obj->Alpha = 0;
        obj->Beta = TurnRound(atan2(-r[2][0], r[2][2]));
    } else {
        obj->Alpha = TurnRound(atan2(r[2][1], r[1][1]));
        obj->Beta = TurnRound(atan2(r[0][2], r[0][0]));
    }
    return 1;
}

// Twinsen's own car, round its drawing (OBJECT.CPP): turned (`before` TRUE), and put back (FALSE)
void RaceMod_TrickPose(void *obj3d, S32 before) {
    T_OBJ_3D *obj = (T_OBJ_3D *)obj3d;
    if (!before) {
        if (!s_trickPosed.On) return;
        s_trickPosed.On = 0;
        obj->X = s_trickPosed.X; obj->Y = s_trickPosed.Y; obj->Z = s_trickPosed.Z;
        obj->Alpha = s_trickPosed.Alpha; obj->Beta = s_trickPosed.Beta; obj->Gamma = s_trickPosed.Gamma;
        return;
    }
    s_trickPosed.X = obj->X; s_trickPosed.Y = obj->Y; s_trickPosed.Z = obj->Z;
    s_trickPosed.Alpha = obj->Alpha; s_trickPosed.Beta = obj->Beta; s_trickPosed.Gamma = obj->Gamma;
    s_trickPosed.On = TrickTurn(obj);
}
