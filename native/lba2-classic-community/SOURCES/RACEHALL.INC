// RACEHALL.INC -- the velodrome's hall: its floor and its walls. A part of RACEMOD.CPP (included there after the
// bowl's shape: VeloDeck, VeloOut).
//
// The Dome of the Slate's velodrome is an outside scene of real models (LBA Assembler's DomeVelodrome -- the user, 2027-01-01: "Let's
// remodel the velodrome as an outside scene so it's fully 3D, as there's still invisible blocks that stop Twinsen walking straight such as
// past the edge of the seating area, this may help make the cycling better too"). The island's ground under it is flat, black and low: what
// he walks on is the hall's own shape, worked out here to the unit as the models have it (VELOMAP.TXT's bowl, axis, hall and stand lines).
//   - The floor (RaceMod_HallFloor: 3DEXT/MAPTOOLS.CPP asks it in place of the ground): the infield and its podium, the banking up to the fence,
//     the floor round the bowl at the straights' top edges, the stands' rows.
//   - The walls (HallWalls, his move's last step on foot and on the bike: RaceMod_Rail): the fence on the boards' top edge, open at its
//     two gates; the stands, their fronts and their ends; the dome's wall in front of its columns, open at the doorway. Each a smooth
//     line, met at his own width whatever way it runs: he slides along it, and round its corners.
// Its view on the bike, behind him and turned after him round the bends, is with the bike (RACEBIKE.INC HallCamera).

// ---- the hall's shape: VELOMAP.TXT's hall, stand and hide lines ----
#define HALL_STANDS 8
#define HALL_STEPS 8
typedef struct { int Side; double A0, A1, Front, RowD, RowR; int Rows; } T_HALL_STAND;
typedef struct { double A0, A1, B0, B1, Top; } T_HALL_STEP;     // (one of the podium's, in the infield)
static struct { int On; double Wall, DoorHalf, Deep; int N; T_HALL_STAND Stand[HALL_STANDS]; int Steps; T_HALL_STEP Step[HALL_STEPS]; } s_hall;
// (its decors that go while the view is behind them: VELOMAP.TXT's hide lines, by their number in the island's cube)
#define HALL_DECORS 1000
typedef struct { float A, B, R; } T_HALL_HIDE;
static T_HALL_HIDE s_hallHide[HALL_DECORS];
static int HallHere(void) {
    VeloLoad();
    return s_hall.On && s_bowl.On && (S32)NumCube == s_veloScene && CubeMode == CUBE_EXTERIEUR;
}
// Whether `scene` is the hall's: going in or out of it is by a door (OBJECT.CPP ChangeCube)
S32 RaceMod_HallScene(S32 scene) {
    VeloLoad();
    return s_hall.On && s_bowl.On && scene >= 0 && scene == s_veloScene;
}
// the oval's own frame: `a` along its straights, `b` across them to the side of the way in; and back
static void HallTo(double x, double z, double *a, double *b) {
    const double ax = x - s_bowl.Xc, az = z - s_bowl.Zc;
    *a = ax * s_bowl.Ax + az * s_bowl.Az; *b = az * s_bowl.Ax - ax * s_bowl.Az;
}
static void HallFrom(double a, double b, double *x, double *z) {
    *x = s_bowl.Xc + a * s_bowl.Ax - b * s_bowl.Az; *z = s_bowl.Zc + a * s_bowl.Az + b * s_bowl.Ax;
}

// ---- the floor ----
#define HALL_STEP_RISE 4.0     // a step of the podium: up this much for one in
#define HALL_STEP_MOST 300.0   // ... and one higher than this over his feet is a wall to him, any on the bike
static double HallFloorAt(double x, double z) {
    double d, a, b;
    int straight;
    const double deck = VeloDeck(x, z, &d, &straight, &b);
    HallTo(x, z, &a, &b);
    if (d <= s_bowl.R3 + s_bowl.Ft) {
        // (the podium: up onto a step in a stride, not at once)
        double top = deck;
        for (int i = 0; i < s_hall.Steps && d < s_bowl.R0; i++) {
            const T_HALL_STEP *s = &s_hall.Step[i];
            const double in = fmin(fmin(a - s->A0, s->A1 - a), fmin(b - s->B0, s->B1 - b));
            if (in > 0) top = fmax(top, fmin(s->Top, deck + in * HALL_STEP_RISE));
        }
        return top;
    }
    for (int i = 0; i < s_hall.N; i++) {
        const T_HALL_STAND *s = &s_hall.Stand[i];
        const double q = s->Side * b - s->Front;
        if (q < 0 || a < s->A0 || a > s->A1) continue;
        int row = (int)(q / s->RowD);
        if (row > s->Rows - 1) row = s->Rows - 1;
        return s_bowl.FOut + (row + 1) * s->RowR;
    }
    return s_bowl.FOut;
}
// The height to stand at in the hall, for anyone: FALSE anywhere else
S32 RaceMod_HallFloor(S32 x, S32 z, S32 *y) {
    if (!HallHere()) return FALSE;
    *y = (S32)floor(HallFloorAt(x, z) + 0.5);
    return TRUE;
}

// Whether decor `i` of the hall's is a piece that stands out from its wall -- a column, a length of the entablature, a door -- with the
// view behind it, further out that way than it (3DEXT/DECORS.CPP leaves it out: the view looks in past it)
S32 RaceMod_HallHides(S32 i) {
    if (i < 0 || i >= HALL_DECORS || !HallHere()) return FALSE;
    const T_HALL_HIDE *p = &s_hallHide[i];
    if (p->R <= 0) return FALSE;
    double a, b;
    HallTo(CameraX, CameraZ, &a, &b);
    return a * p->A + b * p->B > p->R;
}

// Whether somebody is right at the view on the bike, riding through where it looks from: not drawn (OBJECT.CPP AffScene), or a back fills the
// picture as the riders come past
#define HALL_NEAR 1300.0
S32 RaceMod_HallNear(S32 numobj) {
    if (numobj == NUM_PERSO || !RaceMod_HallBike()) return FALSE;
    const T_OBJ_3D *o = &ListObjet[numobj].Obj;
    const double dx = o->X - CameraX, dy = o->Y + 700.0 - CameraY, dz = o->Z - CameraZ;
    return dx * dx + dy * dy + dz * dz < HALL_NEAR * HALL_NEAR;
}

// ---- the walls ----
#define HALL_FOOT 170.0        // his half width on foot, at least
#define HALL_FOOT_MOST 330.0   // ... and at most, whatever box he has on
// How far he reaches toward (na, nb), unit, in the oval's frame: on foot his half width; on the bike its front tyre, its back one or its side
typedef struct { int Bike; double Half, Ha, Hb; } T_HALL_BODY;
static double HallReach(const T_HALL_BODY *w, double na, double nb) {
    if (!w->Bike) return w->Half;
    const double along = w->Ha * na + w->Hb * nb;
    return (along > 0 ? along * s_bikeFront : -along * s_bikeRear) + sqrt(fmax(0.0, 1 - along * along)) * s_bikeHalf + 20;
}
// Off the nearest point (pa, pb) of something solid
static int HallOff(const T_HALL_BODY *w, double pa, double pb, double *a, double *b) {
    const double da = *a - pa, db = *b - pb, l = sqrt(da * da + db * db);
    if (l < 1e-3) return 0;
    const double r = HallReach(w, -da / l, -db / l);
    if (l >= r - 0.01) return 0;
    *a = pa + da / l * r; *b = pb + db / l * r;
    return 1;
}
// The fence, on foot (on the bike it is VeloBike's): on the side he was on, and round a gate's posts
static int HallFence(const T_HALL_BODY *w, double oa, double ob, double *a, double *b) {
    const double in = s_bowl.R3, out = s_bowl.R3 + s_bowl.Ft, ea = fabs(*a) - s_bowl.Lu, oea = fabs(oa) - s_bowl.Lu;
    const double d = ea <= 0 ? fabs(*b) : sqrt(ea * ea + *b * *b), od = oea <= 0 ? fabs(ob) : sqrt(oea * oea + ob * ob);
    if (d <= in - w->Half || d >= out + w->Half) {
        // (a step right over it)
        if ((d < in) == (od < (in + out) / 2)) return 0;
    }
    if (ea <= 0 && fabs(*a) < s_bowl.GateHalf) {
        const double side = *b < 0 ? -1 : 1, post = *a < 0 ? -s_bowl.GateHalf : s_bowl.GateHalf;
        return HallOff(w, post, side * fmin(fmax(d, in), out), a, b);
    }
    const double to = od < (in + out) / 2 ? in - w->Half : out + w->Half;
    if ((od < (in + out) / 2) == (d <= to) || d < 1) return 0;
    if (ea <= 0) *b = *b < 0 ? -to : to;
    else { const double k = to / d; *b *= k; *a = (*a < 0 ? -1 : 1) * (s_bowl.Lu + ea * k); }
    return 1;
}
static int HallStand(const T_HALL_BODY *w, const T_HALL_STAND *s, double oa, double ob, double *a, double *b) {
    const double q = s->Side * *b - s->Front, ca = fmin(fmax(*a, s->A0), s->A1);
    if (ca != *a || q < 0) return HallOff(w, ca, s->Side * (s->Front + fmax(q, 0.0)), a, b);
    // (in it: out the way he came in)
    const double oq = s->Side * ob - s->Front;
    if (oa < s->A0 && oq > 0) *a = s->A0 - HallReach(w, 1, 0);
    else if (oa > s->A1 && oq > 0) *a = s->A1 + HallReach(w, -1, 0);
    else *b = s->Side * (s->Front - HallReach(w, 0, s->Side));
    return 1;
}
// A step of the podium too high to walk up
static int HallStep(const T_HALL_BODY *w, const T_HALL_STEP *s, double y, double *a, double *b) {
    if (!w->Bike && s->Top - y <= HALL_STEP_MOST) return 0;
    return HallOff(w, fmin(fmax(*a, s->A0), s->A1), fmin(fmax(*b, s->B0), s->B1), a, b);
}
// The dome's wall: round the hall, and through it at the doorway, in the middle of the way in's side
static int HallDome(const T_HALL_BODY *w, double *a, double *b) {
    const double l = sqrt(*a * *a + *b * *b);
    if (l < 1) return 0;
    const double to = s_hall.Wall - HallReach(w, *a / l, *b / l);
    if (l <= to) return 0;
    const double half = s_hall.DoorHalf - HallReach(w, *a < 0 ? -1 : 1, 0), deep = s_hall.Deep - (w->Bike ? HALL_FOOT : w->Half);     // (on the bike in to its middle: out)
    const double ra = *a * to / l, rb = *b * to / l;
    if (*b > 0 && half > 0 && fabs(*a) < s_hall.DoorHalf) {
        const double ca = fmin(fmax(*a, -half), half), cb = fmin(*b, deep);
        if (ca == *a && cb == *b) return 0;
        // (the nearer: in front of the wall, or the doorway's side)
        if ((ca - *a) * (ca - *a) + (cb - *b) * (cb - *b) <= (ra - *a) * (ra - *a) + (rb - *b) * (rb - *b)) { *a = ca; *b = cb; return 1; }
    }
    *a = ra; *b = rb;
    return 1;
}
static void HallWalls(S32 ox, S32 oz, S32 *nx, S32 *nz) {
    const T_OBJET *h = &ListObjet[NUM_PERSO];
    double oa, ob, a, b;
    HallTo(ox, oz, &oa, &ob);
    HallTo(*nx, *nz, &a, &b);
    T_HALL_BODY w;
    w.Bike = Comportement == C_VELO;
    w.Half = fmin(HALL_FOOT_MOST, fmax(HALL_FOOT, fmax(h->XMax - h->XMin, h->ZMax - h->ZMin) / 2.0));
    {
        const double ang = Radians(h->Obj.Beta & 4095), hx = sin(ang), hz = cos(ang);
        w.Ha = hx * s_bowl.Ax + hz * s_bowl.Az; w.Hb = hz * s_bowl.Ax - hx * s_bowl.Az;
    }
    const double wa = a, wb = b;
    int moved = 0, round;
    for (round = 0; round < 6; round++) {
        int again = 0;
        if (!w.Bike) again |= HallFence(&w, oa, ob, &a, &b);
        for (int i = 0; i < s_hall.Steps; i++) again |= HallStep(&w, &s_hall.Step[i], h->Obj.Y, &a, &b);
        for (int i = 0; i < s_hall.N; i++) again |= HallStand(&w, &s_hall.Stand[i], oa, ob, &a, &b);
        again |= HallDome(&w, &a, &b);
        if (!again) break;
        moved = 1;
    }
    if (!moved) return;
    // (a corner too tight to stand in: where he was)
    if (round == 6 && (a - wa) * (a - wa) + (b - wb) * (b - wb) > 1) {
        if ((a - oa) * (a - oa) + (b - ob) * (b - ob) > 400.0 * 400.0) return;
        *nx = ox; *nz = oz;
        return;
    }
    double x, z;
    HallFrom(a, b, &x, &z);
    *nx = (S32)lround(x); *nz = (S32)lround(z);
}
