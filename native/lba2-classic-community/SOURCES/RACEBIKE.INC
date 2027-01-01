// RACEBIKE.INC -- Twinsen's bike, ridden. A part of RACEMOD.CPP (included there after the velodrome's bowl: VeloDeck, VeloOut, the riders).
//
// The user, 2026-12-24: "it still doesn't cycle well when Twinsen is riding, the bike doesn't lean like the other racers and it just
// doesn't feel pleasant". He went by the step of a walking animation: one speed, there at once and gone at once, turned on the spot as a
// man on foot, bolt upright on boards banked 42 degrees.
//
// On the bike (the behaviour C_VELO, bike=) the bike moves him itself, not the behaviour's walk: a thing with a speed, a heading, a
// lean and a crank angle, stepped BIKE_STEP at a time whatever the frame rate.
//   - Up pedals: a strong push from rest that falls away as the speed comes (BIKE_POWER over the speed), against the air's drag (with
//     the speed's square) and the tyres'. Letting go coasts a long way. Down brakes; held on once stopped, he backs it up slowly with
//     his feet. Stopped, left and right shuffle it round on the spot, a foot down -- so facing a wall is never a trap.
//   - Left and right steer by leaning: the turn is a sideways pull (BIKE_KEY_ACC at most), so its circle is wide at speed and tight
//     when slow, no tighter than BIKE_RMIN. The steering comes on and off over a moment (BIKE_STEER_IN, BIKE_STEER_OUT), and the lean
//     that is drawn follows the turn. A pad's left stick steers by how far it is pushed.
//   - On the velodrome's boards the banking carries him round: riding along the oval, the oval's own turn at his place is his without
//     a key (the boards push a rider round as a real banking does), eased in where a straight meets a turn, and with no hand on the
//     steering his heading settles along the boards (BIKE_ALIGN). So Up alone rides a lap, a tap moves him up or down the track, and
//     a key held turns him across it. Riding up the banking costs speed and coming down it gives the speed back (BIKE_SLOPE_G along
//     the slope under his wheels). The banking holds only what his speed presses onto it: too slow high on a turn and he slips down
//     the boards; too fast round the flat band inside them and he runs wide, up onto the banking (BIKE_GRIP).
//   - Close behind a rider going his way the air is easier: the slipstream (BIKE_DRAFT of the drag gone).
//   - The fence turns him along itself and takes speed by how squarely he met it; a rider brushed pushes him aside and takes a
//     little. Neither stops him dead.
//   - Off the boards -- the infield, the walkway, the gates -- the same bike on flat ground, the game's own walls and people in its way:
//     what a wall takes of a frame's ride is taken from his speed.
// Drawn from that state (RaceMod_BikePose, round his drawing): both wheels on the boards (BikeWheels), the lean over the line between
// them whichever way he heads (RACEMOD.CPP BikeLeanPose); his legs and the cranks at the crank angle, between the pedalling animation's
// own keyframes, turning with the distance ridden under power and still when he coasts; his chest lower as the speed comes, rocking with
// each push of the pedals when he sprints from slow; a foot down when stopped.
// The game's animation stays his still one all the while.
// In the velodrome the view is the bike's own, behind him and turned after him round the bends (HallCamera), as his car has its own.
// Units: the game's (a brick 512 across); a metre about 710, as the skate park has it.

#define BIKE_STEP 0.004                    // the bike's own step, seconds
#define BIKE_G 6965.0                      // gravity: what a turn and a banking are weighed against (9.81 m/s^2)
#define BIKE_SLOPE_G (0.30 * BIKE_G)       // ... and what a slope under the wheels gives and takes: the room's banking is tall for its bikes
#define BIKE_PUSH 3000.0                   // the pedals' push from rest, units/s^2
#define BIKE_POWER 4.0e6                   // ... falling away as this over the speed
#define BIKE_ROLL 110.0                    // the tyres' drag, units/s^2
#define BIKE_AIR 2.35e-5                   // the air's, times the speed squared (with BIKE_POWER: about 5,200 a second flat out)
#define BIKE_BRAKE 5200.0                  // Down
#define BIKE_BACK 420.0                    // backed up with his feet, units/s
#define BIKE_BACK_WAIT 0.25                // Down held this long once stopped, then he backs
#define BIKE_KEY_ACC (0.62 * BIKE_G)       // the sideways pull a key held gives (a lean of some 32 degrees)
#define BIKE_RMIN 620.0                    // the tightest circle
#define BIKE_STEER_IN 7.0                  // the steering comes on (a second), and goes off
#define BIKE_STEER_OUT 9.0
#define BIKE_PIVOT 1.9                     // stopped: shuffled round on the spot, radians/s
#define BIKE_EASE 700.0                    // the oval's turn comes in over this, each side of where a straight meets a turn
#define BIKE_ALIGN 2.2                     // no key: the heading back along the boards, a second
#define BIKE_ALIGN_WITHIN 0.70             // ... while he rides within this (cosine) of along them
#define BIKE_GRIP 0.72                     // the tyres hold this much of his weight sideways; past it he slips ...
#define BIKE_SLIP 2600.0                   // ... this fast for each 1 over, units/s
#define BIKE_SLIP_MAX 1700.0
#define BIKE_DRAFT 0.6                     // the slipstream: this part of the air's drag gone right behind a rider
#define BIKE_DRAFT_LONG 3600.0             // ... from this far behind him
#define BIKE_DRAFT_WIDE 800.0              // ... and this far to a side
#define BIKE_BRUSH 520.0                   // a rider this near is brushed
#define BIKE_CRANK_TURN 3600.0             // the cranks once round each this far ridden (the riders' own gear)
#define BIKE_LEAN_G BIKE_G                 // the lean drawn for a turn
#define BIKE_LEAN_MAX 0.80
#define BIKE_LEAN_S 0.11                   // ... reached in about this long
#define BIKE_KMH (3.6 / 710.0)

typedef struct {
    int On;
    double X, Z, Yaw, V;                   // his place, heading (radians, the game's Beta) and speed along it (under 0: backing)
    double Steer, Lean, Crank;             // the steering now (-1 right .. 1 left), the lean drawn (+ to his left), the cranks
    double Foot, Effort, Tuck, Draft;      // a foot down (0..1), sprinting from slow (0..1), down over the bars (0..1), in a slipstream (0..1)
    double Slide;                          // slipping across the boards now, units/s to his left
    double StepX, StepZ;                   // the last frame's ride
    double StopFor;                        // stopped with Down held, seconds
    S32 OutX, OutZ, OutBeta;               // where the last frame put him, and facing
    U32 Input;
    int Fresh, Ring, Brushed;
    S32 Last;
    // (the velodrome's lap clock, riding free)
    float LapS;
    S32 LapAt, LapMs, BestMs, LapShown;
    int LapOn;
} T_BIKE;
static T_BIKE s_bk;
static float VeloHeroS(void);
#define BIKE_LINE_STEP 34                  // (the display's lines: RACE_LINE_STEP)
static int s_bikeTrace = -1;
// (s_bikeHintAt, with the bike's own variables in RACEMOD.CPP: got on the bike then -- its keys shown for a while)
// (the console's walks -- WalkInput: his speed, for the brake before a turn too tight for it)
static double BikeSpeed(void) { return s_bk.On ? s_bk.V : 0; }
static S32 s_bikeTraceAt = 0;

static double BikeWrap(double a) { while (a > RACE_PI) a -= 2 * RACE_PI; while (a < -RACE_PI) a += 2 * RACE_PI; return a; }
static double BikeClamp(double v, double lo, double hi) { return v < lo ? lo : v > hi ? hi : v; }
static double BikeTo(double v, double to, double by) { return v < to ? fmin(to, v + by) : fmax(to, v - by); }

// On the boards at (x, z), headed `yaw`: the climb (radians) that stands both wheels on them, and in `lift` how far over the boards under
// his middle that carries it -- a bike's length on a curve of them. The axles from the bike's reach: a tyre's radius (0.176 of the
// bike's length, LBA Assembler's CitadelProps.TrackBike) in from each end.
static double BikeWheels(double x, double z, double yaw, double *lift) {
    const double tyre = 0.176 * (s_bikeFront + s_bikeRear), front = s_bikeFront - tyre, rear = s_bikeRear - tyre;
    const double hx = sin(yaw), hz = cos(yaw);
    double d, a;
    int st;
    const double yf = VeloDeck(x + hx * front, z + hz * front, &d, &st, &a), yr = VeloDeck(x - hx * rear, z - hz * rear, &d, &st, &a);
    *lift = yr + (yf - yr) * rear / (front + rear) - VeloDeck(x, z, &d, &st, &a);
    return atan2(yf - yr, front + rear);
}

// On the bike, and the bike his to ride: alive, his own keys moving him
static int BikeRides(void) {
    if (s_bikeEntity < 0 || Comportement != C_VELO || NewCube != -1) return 0;
    const T_OBJET *h = &ListObjet[NUM_PERSO];
    return h->LifePoint > 0 && h->Move == MOVE_MANUAL && h->Obj.Body.Num != -1;
}
// ... on the velodrome's oval, carried on the boards (VeloBike has his falling and his collision with the ground off)
static int BikeOnRing(void) { return s_bowl.On && s_bowlRide && (S32)NumCube == s_veloScene; }

// On the boards a rider's box does not hold the bike (OBJECT.CPP CheckObjCol): boxes square to the room rub a bike riding beside
// another at any angle across it, and stopped him dead in a bend; BikeRiders below moves him off a rider he touches
S32 RaceMod_BikeThrough(S32 numobj) {
    if (!BikeRides() || !BikeOnRing()) return FALSE;
    for (int k = 0; k < s_vrN; k++) if (s_vr[k].Actor == numobj) return TRUE;
    return FALSE;
}

// The hero's direction step (OBJECT.CPP DoDir): TRUE on the bike -- its own frame turns and moves him, by these keys
S32 RaceMod_BikeDir(U32 input) {
    if (!BikeRides()) return FALSE;
    s_bk.Input = input;
    s_bk.Fresh = 1;
    // (the behaviour's walking and turning animations are not the bike's: his still one, posed by RaceMod_BikePose)
    T_OBJET *h = &ListObjet[NUM_PERSO];
    if (h->GenAnim == GEN_ANIM_MARCHE || h->GenAnim == GEN_ANIM_RECULE || h->GenAnim == GEN_ANIM_GAUCHE || h->GenAnim == GEN_ANIM_DROITE)
        InitAnim(GEN_ANIM_RIEN, ANIM_REPEAT, NUM_PERSO);
    return TRUE;
}

// The riders about him: the slipstream of one close ahead going his way, and one brushed -- pushed off it, a little speed gone
static void BikeRiders(double dt) {
    T_BIKE *b = &s_bk;
    double draft = 0;
    b->Brushed = 0;
    if ((S32)NumCube == s_veloScene) {
        const T_OBJET *h = &ListObjet[NUM_PERSO];
        const double hx = sin(b->Yaw), hz = cos(b->Yaw);
        for (int k = 0; k < s_vrN; k++) {
            const T_VELO_RIDER *r = &s_vr[k];
            if (r->Actor <= 0 || r->Actor >= NbObjets) continue;
            const T_OBJET *a = &ListObjet[r->Actor];
            if ((a->Flags & INVISIBLE) || abs(a->Obj.Y - h->Obj.Y) > 700) continue;
            const double rx = a->Obj.X - b->X, rz = a->Obj.Z - b->Z, along = rx * hx + rz * hz, side = rx * hz - rz * hx;   // (side: + to his left)
            const double ang = Radians(r->Head), same = sin(ang) * hx + cos(ang) * hz;
            if (same > 0.7 && r->V > 1500 && along > 300 && along < BIKE_DRAFT_LONG && fabs(side) < BIKE_DRAFT_WIDE)
                draft = fmax(draft, (1 - along / BIKE_DRAFT_LONG) * (1 - fabs(side) / BIKE_DRAFT_WIDE) * 1.6);
            const double near = sqrt(rx * rx + rz * rz);
            if (near < BIKE_BRUSH && BikeOnRing()) {
                // (aside, off the rider: along the way from it to him, or to the side he is on already)
                double px = -rx, pz = -rz;
                if (near < 1) { px = hz; pz = -hx; } else { px /= near; pz /= near; }
                const double push = (BIKE_BRUSH - near) * 10.0 * dt;
                b->X += px * push; b->Z += pz * push;
                b->V -= b->V * 0.5 * dt;
                b->Brushed = 1;
            }
        }
    }
    b->Draft = BikeTo(b->Draft, fmin(1.0, draft), dt * 2.5);
}

// A step of the ride: `up`, `down` the pedals and the brake, `steer` the steering asked for (-1 right .. 1 left), `ring` on the boards
static void BikeStep(double h, int up, int down, double steer, int ring) {
    T_BIKE *b = &s_bk;
    b->Steer = BikeTo(b->Steer, steer, h * (fabs(steer) > fabs(b->Steer) || steer * b->Steer < 0 ? BIKE_STEER_IN : BIKE_STEER_OUT));
    const double hx = sin(b->Yaw), hz = cos(b->Yaw), lx = hz, lz = -hx;   // ahead, and to his left (a turn to the left adds to Beta)
    const double v = b->V, speed = fabs(v);
    double gx = 0, gz = 0, kTrack = 0, align = 0, d = 0, a = 0;
    float ox = 0, oz = 0, dOut = 0;
    int straight = 1;
    if (ring) {
        // the boards under him: their slope, the oval's turn at his place, his heading against the way along them
        const double e = 8;
        double dd, aa;
        int st;
        gx = (VeloDeck(b->X + e, b->Z, &dd, &st, &aa) - VeloDeck(b->X - e, b->Z, &dd, &st, &aa)) / (2 * e);
        gz = (VeloDeck(b->X, b->Z + e, &dd, &st, &aa) - VeloDeck(b->X, b->Z - e, &dd, &st, &aa)) / (2 * e);
        VeloDeck(b->X, b->Z, &d, &straight, &a);
        VeloOut((float)b->X, (float)b->Z, &ox, &oz, &dOut);
        // (along the oval anticlockwise, as it is raced: the way out on his right, the turns' middles on his left)
        const double tx = oz, tz = -ox, along = hx * tx + hz * tz, out = hx * ox + hz * oz;
        const double ea = fabs(a) - s_bowl.Lu, w0 = BikeClamp((ea + BIKE_EASE) / (2 * BIKE_EASE), 0, 1), w = w0 * w0 * (3 - 2 * w0);
        kTrack = w * along / fmax(d, 1200.0);
        if (fabs(along) > BIKE_ALIGN_WITHIN) align = BIKE_ALIGN * out * (along > 0 ? 1 : -1) * (1 - fmin(1.0, fabs(b->Steer))) * fmin(1.0, speed / 1500.0);
    }
    // the turn: the boards' own, the key's, the settling; no tighter than the bike turns
    const double kKey = b->Steer * fmin(1 / BIKE_RMIN, BIKE_KEY_ACC / fmax(speed * speed, 1.0));
    double k = kTrack + kKey + (speed > 1 ? align / fmax(speed, 600.0) * (v < 0 ? -1 : 1) : 0);
    k = BikeClamp(k, -1 / BIKE_RMIN, 1 / BIKE_RMIN);
    const double aLat = v * v * k;   // (to his left)
    // what the boards hold: their banking gives its part of the turn's pull; the tyres' grip the rest, or he slips
    double slide = 0;
    if (ring) {
        const double bank = -BIKE_G * (gx * lx + gz * lz), n = (aLat - bank) / BIKE_G;
        if (n > BIKE_GRIP) slide = -fmin(BIKE_SLIP_MAX, (n - BIKE_GRIP) * BIKE_SLIP);
        else if (n < -BIKE_GRIP) slide = fmin(BIKE_SLIP_MAX, (-n - BIKE_GRIP) * BIKE_SLIP);
    }
    b->Slide = BikeTo(b->Slide, slide, h * 6000.0);
    // the speed: the pedals, the brake, the air and the tyres, the slope
    const double sl = gx * hx + gz * hz, run = sqrt(1 + sl * sl), sinp = sl / run, cosp = 1 / run;
    double acc = 0;
    int backing = 0;
    if (down && !up) {
        if (v > 20) { acc -= BIKE_BRAKE; b->StopFor = 0; }
        else { b->StopFor += h; if (b->StopFor >= BIKE_BACK_WAIT) backing = 1; }
    } else b->StopFor = 0;
    if (up && !down) acc += v < -5 ? BIKE_BRAKE : fmin(BIKE_PUSH, BIKE_POWER / fmax(v, 1.0));
    if (backing) acc += v > -BIKE_BACK ? -1500.0 : 0;
    const double drag = BIKE_ROLL + BIKE_AIR * v * v * (1 - BIKE_DRAFT * b->Draft) + fabs(b->Slide) * 0.25;
    const int still = !up && !backing && speed < 60;
    if (!still) acc -= BIKE_SLOPE_G * sinp;
    double nv = v + acc * h;
    // (the drag and the brake stop him; they never push him the other way)
    if (nv > 0) nv = fmax(0.0, nv - drag * h);
    else if (nv < 0 && !backing) nv = 0;
    if (still && fabs(nv) < 60) nv = 0;
    b->V = nv;
    // where it takes him
    b->Yaw = BikeWrap(b->Yaw + nv * k * h);
    if (speed < 120 && !up && !backing && fabs(steer) > 0.1) b->Yaw = BikeWrap(b->Yaw + (steer > 0 ? 1 : -1) * BIKE_PIVOT * h);
    b->X += (hx * nv * cosp + lx * b->Slide) * h;
    b->Z += (hz * nv * cosp + lz * b->Slide) * h;
    // the fence: the bike's reach inside it (as VeloBike has it, a little more), turned along it the way he goes, speed gone by how
    // squarely he met it -- but through a gate, which is VeloBike's
    if (ring && !s_bowlGate) {
        double d2, a2;
        int st2;
        VeloDeck(b->X, b->Z, &d2, &st2, &a2);
        VeloOut((float)b->X, (float)b->Z, &ox, &oz, &dOut);
        const double nhx = sin(b->Yaw), nhz = cos(b->Yaw), out = nhx * ox + nhz * oz;
        const double across = sqrt(fmax(0.0, 1 - out * out)) * s_bikeHalf;
        const double reach = (out > 0 ? out * s_bikeFront : -out * s_bikeRear) + across;
        const double inner = s_bowl.R3 - fmax(160.0, reach + 40) - 3;
        const int gap = st2 && fabs(a2) <= s_bowl.GateHalf;
        if (d2 > inner && !gap) {
            b->X -= ox * (d2 - inner); b->Z -= oz * (d2 - inner);
            const double into = out * (b->V >= 0 ? 1 : -1);
            if (into > 0.02 && fabs(b->V) > 40) {
                const double tx = oz, tz = -ox;
                double way = nhx * tx + nhz * tz;
                if (fabs(way) < 0.15) way = b->Steer != 0 ? b->Steer : 1;   // (square on: the way he steers, or round as the race goes)
                const double want = atan2(way > 0 ? tx : -tx, way > 0 ? tz : -tz);
                const double turn = BikeWrap(want - b->Yaw), rate = (2.5 + 7.0 * into) * h;
                b->Yaw = BikeWrap(b->Yaw + BikeClamp(turn, -rate, rate));
                b->V -= b->V * into * 3.5 * h;
                b->Brushed = 1;
            }
        }
    }
    // the cranks: round with the distance under power, level again when he coasts
    if (up && !down && nv > 0) b->Crank = fmod(b->Crank + 2 * RACE_PI * nv * h / BIKE_CRANK_TURN, 2 * RACE_PI);
    else {
        const double level = floor(b->Crank / RACE_PI + 0.5) * RACE_PI;
        b->Crank = BikeTo(b->Crank, level, h * 5.0);
    }
    // what is drawn: the lean of the turn he really makes, no further from square to the boards than a rider leans; a foot down when
    // stopped; over the bars at speed; the sprint
    double lean = atan2(nv * nv * k, BIKE_LEAN_G);
    if (ring) {
        const double bankL = atan(-(gx * lx + gz * lz));
        lean = BikeClamp(lean, bankL - 0.52, bankL + 0.52);
    }
    lean = BikeClamp(lean, -BIKE_LEAN_MAX, BIKE_LEAN_MAX);
    b->Lean += (lean - b->Lean) * fmin(1.0, h / BIKE_LEAN_S);
    b->Foot = BikeTo(b->Foot, fabs(nv) < 90 && !(up && !down) ? 1 : 0, h * (fabs(nv) < 90 ? 4.0 : 7.0));
    b->Tuck = BikeTo(b->Tuck, BikeClamp((fabs(nv) - 2200) / 2400.0, 0, 1), h * 1.5);
    b->Effort = BikeTo(b->Effort, up && !down && nv > 150 && nv < 3000 ? 1 : 0, h * 3.0);
}

// The hero's move (EXTFUNC.CPP DoAnimExtGround, and indoors OBJECT.CPP DoAnim, after his animation's step): on the bike the bike's ride from where he is -- the new place set; the
// game's walls, people and zones after it as for any step of his. On the velodrome's boards the height is the boards'.
S32 RaceMod_BikeMove(S32 oldx, S32 oldy, S32 oldz, S32 *nx, S32 *ny, S32 *nz) {
    T_BIKE *b = &s_bk;
    T_OBJET *h = &ListObjet[NUM_PERSO];
    if (!BikeRides()) { b->On = 0; return FALSE; }
    const S32 now = TimerRefHR, beta = h->Obj.Beta & 4095;
    if (s_bikeTrace < 0) { const char *e = getenv("LBA2_BIKE_TRACE"); s_bikeTrace = e ? atoi(e) : 0; }
    if (!b->On) {
        memset(b, 0, sizeof(*b));
        b->On = 1; b->X = oldx; b->Z = oldz; b->Yaw = BikeWrap(beta * 2 * RACE_PI / 4096.0);
        b->OutX = oldx; b->OutZ = oldz; b->OutBeta = beta; b->Last = now; b->Foot = 1;
    }
    double dt = (now - b->Last) / 1000.0;
    b->Last = now;
    if (dt < 0) dt = 0;
    if (dt > 0.1) dt = 0.1;
    // put somewhere else since the last frame, or turned: a wall or a person held him (what was really ridden of the frame's ride is
    // his speed now), or he was set down elsewhere (the race's line, a script, a load)
    if (beta != b->OutBeta) b->Yaw = BikeWrap(beta * 2 * RACE_PI / 4096.0);
    if (oldx != b->OutX || oldz != b->OutZ) {
        const double ex = oldx - b->OutX, ez = oldz - b->OutZ, off = sqrt(ex * ex + ez * ez);
        if (off > 3) {
            const double want = b->StepX * b->StepX + b->StepZ * b->StepZ;
            if (s_bikeTrace > 0) Log_Info("[bike] moved: asked (%d,%d), at (%d,%d), %.0f off, speed %.0f, against object %d", (int)b->OutX, (int)b->OutZ, (int)oldx, (int)oldz, off, b->V, (int)h->ObjCol);
            if (off < 700 && want > 1) {
                const double got = ((b->StepX + ex) * b->StepX + (b->StepZ + ez) * b->StepZ) / want;
                b->V *= BikeClamp(got, 0, 1);
            } else b->V = 0;
        }
        b->X = oldx; b->Z = oldz;
    }
    // (falling, or held on the race's line through its count: no ride)
    const int held = s_vrace.State == 1 && (S32)NumCube == s_veloScene;
    if ((h->WorkFlags & FALLING) || held) {
        b->V = 0; b->Slide = 0; b->StepX = b->StepZ = 0; b->OutX = oldx; b->OutZ = oldz; b->OutBeta = beta; b->Fresh = 0;
        b->Lean *= 0.8; b->Foot = held ? 1 : b->Foot;
        return FALSE;
    }
    // the keys (none this frame -- a script has him: the brake); a pad's stick pushed part of the way steers by that much
    const int fresh = b->Fresh;
    b->Fresh = 0;
    const U32 in = fresh ? b->Input : 0;
    const int up = (in & I_UP) != 0, down = fresh ? (in & I_DOWN) != 0 : b->V > 20;
    double steer = (in & I_LEFT) ? 1 : (in & I_RIGHT) ? -1 : 0;
    if (steer != 0 && JoystickIsPresent()) {
        const S16 lx = JoystickGetLeftStickX();
        const double dz = JoystickDeadzone, part = (abs(lx) - dz) / (32767.0 - dz);
        if ((lx < -dz && steer > 0) || (lx > dz && steer < 0)) steer *= BikeClamp(0.25 + 0.75 * part, 0.25, 1);
    }
    const int ring = BikeOnRing();
    b->Ring = ring;
    const double x0 = b->X, z0 = b->Z;
    BikeRiders(dt);
    for (double left = dt; left > 1e-6; left -= BIKE_STEP) BikeStep(fmin(BIKE_STEP, left), up, down, steer, ring);
    b->StepX = b->X - x0; b->StepZ = b->Z - z0;
    *nx = (S32)lround(b->X); *nz = (S32)lround(b->Z);
    b->OutX = *nx; b->OutZ = *nz;
    b->OutBeta = TurnRound(b->Yaw);
    h->Obj.Beta = b->OutBeta;
    if (ring) {
        double dd, aa;
        int st;
        const double y = VeloDeck(*nx, *nz, &dd, &st, &aa);
        *ny = (S32)(s_bowlGate && dd > s_bowl.R3 ? s_bowl.FOut : y);
    } else *ny = oldy;
    // the velodrome's lap clock, riding free: from the line round to the line, on the boards all the way
    if (ring && s_vlN > 0 && s_vl[0].N >= 3 && s_vrace.On) {
        const float len = s_vl[0].S[s_vl[0].N];
        const float rel = fmodf(VeloHeroS() - s_vrace.FinishS + 2 * len, len);
        if (b->LapOn && b->LapS < 0.25f * len && rel > 0.75f * len) b->LapOn = 0;   // (back over the line the wrong way)
        else if (b->LapS > 0.75f * len && rel < 0.25f * len) {
            if (b->LapOn == 1 && s_vrace.State != 1) {
                b->LapMs = now - b->LapAt; b->LapShown = now;
                if (b->LapMs > 3000 && (!b->BestMs || b->LapMs < b->BestMs)) b->BestMs = b->LapMs;
                Log_Info("[racemod] the bike: a lap of the boards in %d ms (best %d)", (int)b->LapMs, (int)b->BestMs);
            }
            b->LapOn = 1; b->LapAt = now;
        }
        b->LapS = rel;
    } else if (!ring) b->LapOn = 0;
    if (s_bikeTrace > 0 && now - s_bikeTraceAt >= s_bikeTrace) {
        s_bikeTraceAt = now;
        double dd = 0, aa = 0;
        int st = 0;
        double lift = 0, climb = 0;
        if (s_bowl.On) VeloDeck(b->X, b->Z, &dd, &st, &aa);
        if (ring) climb = BikeWheels(b->X, b->Z, b->Yaw, &lift);
        Log_Info("[bike] t=%d x=%.0f z=%.0f y=%d v=%.0f yaw=%d lean=%.1f pitch=%.1f steer=%.2f slide=%.0f draft=%.2f ring=%d d=%.0f a=%.0f keys=%s%s%s%s", (int)now, b->X, b->Z, (int)*ny, b->V,
                 (int)b->OutBeta, b->Lean * 180 / RACE_PI, climb * 180 / RACE_PI, b->Steer, b->Slide, b->Draft, ring, dd, aa, up ? "U" : "", down ? "D" : "", (in & I_LEFT) ? "L" : "", (in & I_RIGHT) ? "R" : "");
    }
    return TRUE;
}

// The hero as he is drawn on the bike (OBJECT.CPP, round his ObjectDisplay): `before` TRUE poses him -- the climb and the lean, his legs
// and the cranks at the crank angle, his chest, a foot down -- over his still animation's frame; FALSE puts the frame back.
#define BIKE_BONES 21
#define BIKE_B_CHEST 3
#define BIKE_B_LEGS 8        // (right thigh, shin, foot, left thigh, shin, foot: 8..13)
#define BIKE_B_HEAD 14
#define BIKE_B_CRANKS 20
static struct { int On; S32 Y, Alpha, Beta, Gamma; T_GROUP_INFO Frame[30]; } s_bikePosed;
static S32 BikeAngle(double radians) { return (S32)floor(radians * 4096 / (2 * RACE_PI) + 0.5) & 4095; }
static S16 BikeMix(S16 a, S16 b, double t) {
    const S32 by = (((b - a) & 4095) ^ 2048) - 2048;
    return (S16)((a + (S32)floor(by * t + 0.5)) & 4095);
}
void RaceMod_BikePose(void *obj3d, S32 before) {
    T_OBJ_3D *obj = (T_OBJ_3D *)obj3d;
    if (!before) {
        if (!s_bikePosed.On) return;
        s_bikePosed.On = 0;
        obj->Y = s_bikePosed.Y; obj->Alpha = s_bikePosed.Alpha; obj->Beta = s_bikePosed.Beta; obj->Gamma = s_bikePosed.Gamma;
        memcpy(obj->CurrentFrame, s_bikePosed.Frame, sizeof(s_bikePosed.Frame));
        return;
    }
    const T_BIKE *b = &s_bk;
    if (!b->On || !BikeRides()) return;
    s_bikePosed.On = 1;
    s_bikePosed.Y = obj->Y; s_bikePosed.Alpha = obj->Alpha; s_bikePosed.Beta = obj->Beta; s_bikePosed.Gamma = obj->Gamma;
    memcpy(s_bikePosed.Frame, obj->CurrentFrame, sizeof(s_bikePosed.Frame));
    // (the sprint: the bike rocked under him with each push of the pedals)
    const double rock = 0.07 * b->Effort * sin(b->Crank);
    double climb = 0, lift = 0;
    if (BikeOnRing() && !s_bowlGate) climb = BikeWheels(obj->X, obj->Z, Radians(obj->Beta & 4095), &lift);
    // (stopped, over onto the foot that is down: his left)
    BikeLeanPose(obj, obj->Beta & 4095, -climb, b->Lean + rock + 0.06 * b->Foot * (1 - fmin(1.0, fabs(b->Lean) * 6)));
    obj->Y += (S32)lround(lift);
    if (obj->NbGroups != BIKE_BONES || !TransFctAnim) return;
    T_GROUP_INFO *fr = obj->CurrentFrame;
    // his legs and the cranks: between the pedalling's keyframes, at the crank angle
    const S32 num = SearchAnim(GEN_ANIM_MARCHE, NUM_PERSO);
    const U8 *anim = num >= 0 ? (const U8 *)TransFctAnim(num) : NULL;
    if (anim) {
        const U16 *head = (const U16 *)anim;
        const int frames = head[0], groups = head[1];
        if (frames >= 2 && groups == BIKE_BONES) {
            const double at = b->Crank / (2 * RACE_PI) * frames;
            const int k0 = ((int)floor(at) % frames + frames) % frames, k1 = (k0 + 1) % frames;
            const double t = at - floor(at);
            const int size = groups * 8 + 8;
            const T_GROUP_INFO *f0 = (const T_GROUP_INFO *)(anim + 8 + k0 * size + 8), *f1 = (const T_GROUP_INFO *)(anim + 8 + k1 * size + 8);
            static const int bones[7] = {BIKE_B_LEGS, BIKE_B_LEGS + 1, BIKE_B_LEGS + 2, BIKE_B_LEGS + 3, BIKE_B_LEGS + 4, BIKE_B_LEGS + 5, BIKE_B_CRANKS};
            for (int i = 0; i < 7; i++) {
                const int g = bones[i];
                if (f0[g].Type != TYPE_ROTATE || f1[g].Type != TYPE_ROTATE) continue;
                fr[g - 1].Type = f0[g].Type;
                fr[g - 1].Alpha = BikeMix(f0[g].Alpha, f1[g].Alpha, t);
                fr[g - 1].Beta = BikeMix(f0[g].Beta, f1[g].Beta, t);
                fr[g - 1].Gamma = BikeMix(f0[g].Gamma, f1[g].Gamma, t);
            }
        }
    }
    // a foot down: his left leg off its pedal, straight to the ground as he stands
    if (b->Foot > 0.01) {
        for (int g = BIKE_B_LEGS + 3; g <= BIKE_B_LEGS + 5; g++) {
            if (fr[g - 1].Type != TYPE_ROTATE) continue;
            fr[g - 1].Alpha = BikeMix(fr[g - 1].Alpha, 0, b->Foot);
            fr[g - 1].Beta = BikeMix(fr[g - 1].Beta, 0, b->Foot);
            fr[g - 1].Gamma = BikeMix(fr[g - 1].Gamma, 0, b->Foot);
        }
    }
    // his chest: lower over the bars as the speed comes (his head up by as much), rocked against the bike in the sprint
    T_GROUP_INFO *chest = &fr[BIKE_B_CHEST - 1], *hd = &fr[BIKE_B_HEAD - 1];
    if (chest->Type == TYPE_ROTATE && hd->Type == TYPE_ROTATE) {
        const S32 down = BikeAngle(0.10 * b->Tuck - 0.16 * b->Foot);
        chest->Alpha = (S16)((chest->Alpha + down) & 4095);
        hd->Alpha = (S16)((hd->Alpha - (((down & 4095) ^ 2048) - 2048) * 4 / 5) & 4095);
        chest->Gamma = (S16)((chest->Gamma + BikeAngle(rock * 0.8)) & 4095);
    }
}

// ---- the view on the bike ----
// Behind him, close over the boards and turned after him: into a bend it looks the way he is going round it. Kept inside the fence while he
// is on the boards, inside the hall's wall anywhere, and over whatever is under it -- the banking, the stands' rows.
#define HALL_CAM_BACK 2900.0      // behind him ...
#define HALL_CAM_BACK_V 0.09      // ... and further off by this much of his speed
#define HALL_CAM_UP 1500.0        // over his wheels
#define HALL_CAM_LOOK 620.0       // the point looked at: this far over them ...
#define HALL_CAM_AHEAD 1500.0     // ... and ahead of him
#define HALL_CAM_TURN 3.2         // the view turned after him, a second of what is left
#define HALL_CAM_LEAD 0.34        // ... toward where he will be heading in this many seconds
#define HALL_CAM_CLEAR 620.0      // the eye this far over what is under it
#define HALL_CAM_IN 350.0         // ... this far inside the fence,
#define HALL_CAM_WALL 500.0       // ... and inside the wall he is held at
extern S32 FollowCamReengageDelay;   // FOLLOWCAM.CPP
static struct { int On, Moves; double Yaw, Was, Rate, Back, Ty, Ey, X, Y, Z; S32 Last; } s_hallCam;
// On his bike in the hall: the follow camera's (PERSO.CPP), whatever the Options have on foot -- as in his car
S32 RaceMod_HallBike(void) { return Comportement == C_VELO && NewCube == -1 && HallHere(); }
// Whether the view has somewhere to go though he stands still: just got on, or a save loaded on it, or still coming round behind him
// (FOLLOWCAM.CPP FollowCamNeedsUpdate)
S32 RaceMod_HallCamDue(void) { return RaceMod_HallBike() && (!s_hallCam.On || s_hallCam.Moves); }
static S32 HallCamera(S32 *eye, S32 *target) {
    if (!RaceMod_HallBike() || ManualCameraOrbitActive || FollowCamReengageDelay > 0) { s_hallCam.On = 0; return FALSE; }
    const T_OBJ_3D *h = &ListObjet[NUM_PERSO].Obj;
    const double dt = fmin(0.1, fmax(0.0, (TimerRefHR - s_hallCam.Last) / 1000.0)), yaw = Radians(h->Beta & 4095), speed = fabs(BikeSpeed());
    s_hallCam.Last = TimerRefHR;
    if (!s_hallCam.On) {
        s_hallCam.On = 1;
        s_hallCam.Yaw = s_hallCam.Was = yaw; s_hallCam.Rate = 0; s_hallCam.Back = HALL_CAM_BACK; s_hallCam.Ty = h->Y; s_hallCam.Ey = -1e9;
    }
    // (how fast he is turning, eased: the view leads into a bend by it)
    if (dt > 0) s_hallCam.Rate += (BikeWrap(yaw - s_hallCam.Was) / dt - s_hallCam.Rate) * (1 - exp(-dt / 0.18));
    s_hallCam.Was = yaw;
    const double lead = BikeClamp(s_hallCam.Rate * (HALL_CAM_LEAD + 1 / HALL_CAM_TURN) * fmin(1.0, speed / 1500), -0.9, 0.9);
    s_hallCam.Yaw = BikeWrap(s_hallCam.Yaw + BikeWrap(yaw + lead - s_hallCam.Yaw) * (1 - exp(-dt * HALL_CAM_TURN)));
    s_hallCam.Back += (HALL_CAM_BACK + HALL_CAM_BACK_V * speed - s_hallCam.Back) * (1 - exp(-dt / 0.5));
    s_hallCam.Ty += (h->Y - s_hallCam.Ty) * (1 - exp(-dt / 0.10));
    const double fx = sin(s_hallCam.Yaw), fz = cos(s_hallCam.Yaw);
    double ex = h->X - fx * s_hallCam.Back, ez = h->Z - fz * s_hallCam.Back, a, b, d;
    // inside the fence while he is, and inside the wall
    float ox, oz, dd;
    VeloOut((float)h->X, (float)h->Z, &ox, &oz, &dd);
    const int onBoards = dd < s_bowl.R3 + s_bowl.Ft / 2;
    HallTo(ex, ez, &a, &b);
    if (onBoards) {
        const double ea = fmax(0.0, fabs(a) - s_bowl.Lu), most = s_bowl.R3 - HALL_CAM_IN;
        d = sqrt(ea * ea + b * b);
        if (d > most) { b *= most / d; a = (a < 0 ? -1 : 1) * (fmin(fabs(a), s_bowl.Lu) + ea * most / d); }
    }
    d = sqrt(a * a + b * b);
    if (d > s_hall.Wall - HALL_CAM_WALL) { const double k = (s_hall.Wall - HALL_CAM_WALL) / d; a *= k; b *= k; }
    HallFrom(a, b, &ex, &ez);
    // over what is under it, and never so low that what lies between hides him
    double want = s_hallCam.Ty + HALL_CAM_UP;
    for (double t = 0.35; t < 1.01; t += 0.13) {
        const double over = HallFloorAt(h->X + (ex - h->X) * t, h->Z + (ez - h->Z) * t) + HALL_CAM_CLEAR * t, look = s_hallCam.Ty + HALL_CAM_LOOK;
        want = fmax(want, look + (over - look) / t);
    }
    if (s_hallCam.Ey < -1e8) s_hallCam.Ey = want;
    else s_hallCam.Ey += (want - s_hallCam.Ey) * (1 - exp(-dt / (want > s_hallCam.Ey ? 0.12 : 0.35)));
    s_hallCam.Moves = fabs(ex - s_hallCam.X) + fabs(s_hallCam.Ey - s_hallCam.Y) + fabs(ez - s_hallCam.Z) > 1;
    s_hallCam.X = ex; s_hallCam.Y = s_hallCam.Ey; s_hallCam.Z = ez;
    eye[0] = (S32)floor(ex + 0.5); eye[1] = (S32)floor(s_hallCam.Ey + 0.5); eye[2] = (S32)floor(ez + 0.5);
    target[0] = (S32)floor(h->X + fx * HALL_CAM_AHEAD + 0.5); target[2] = (S32)floor(h->Z + fz * HALL_CAM_AHEAD + 0.5);
    // (looked at: over the boards ahead of him as they rise, by half)
    target[1] = (S32)floor(s_hallCam.Ty + HALL_CAM_LOOK + 0.5);
    return TRUE;
}

// His speed and, riding free, his lap of the boards: over the picture
static void BikeDraw(void) {
    const T_BIKE *b = &s_bk;
    if (!b->On || !BikeRides() || !s_bowl.On || (S32)NumCube != s_veloScene) return;
    char line[64], lap[24];
    const int racing = s_vrace.On && s_vrace.State != 0;
    snprintf(line, sizeof(line), "%d km/h", (int)(fabs(b->V) * BIKE_KMH + 0.5));
    HudLine(16, racing ? 40 + BIKE_LINE_STEP : 40, line, -1);
    if (b->Draft > 0.3 && b->V > 1500) HudLine(16, racing ? 40 + 2 * BIKE_LINE_STEP : 40 + BIKE_LINE_STEP, Tx("Slipstream"), -1);
    const S32 w = (S32)ModeDesiredX;
    // (the bike's keys, for a while as he gets on it)
    if (s_bikeHintAt && TimerRefHR - s_bikeHintAt < 9000 && TimerRefHR >= s_bikeHintAt) HudCentred(w, (S32)ModeDesiredY - 70, Tx("Up: pedal -- Down: brake -- Left, Right: lean and steer"), 1);
    if (racing) return;
    if (b->LapMs && TimerRefHR - b->LapShown < 5000) {
        snprintf(lap, sizeof(lap), "%d.%02d", (int)(b->LapMs / 1000), (int)(b->LapMs / 10 % 100));
        snprintf(line, sizeof(line), Tx("Lap  %s"), lap);
        HudLine(w - 16, 40, line, 1);
    }
    if (b->BestMs) {
        snprintf(lap, sizeof(lap), "%d.%02d", (int)(b->BestMs / 1000), (int)(b->BestMs / 10 % 100));
        snprintf(line, sizeof(line), Tx("Best lap  %s"), lap);
        HudLine(w - 16, 40 + BIKE_LINE_STEP, line, 1);
    }
}
