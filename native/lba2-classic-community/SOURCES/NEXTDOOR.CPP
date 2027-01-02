#include "C_EXTERN.H"

#include "DIRECTORIES.H"
#include "HQR_NAMES.H"
#include "MAPPACK.H"
#include "BEZIER.H" // AdjustShadowDecors
#include "NEXTDOOR.H"

#include <SYSTEM/LOG.H>

#include <math.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

/* See NEXTDOOR.H. */

extern const char *SceneIslandFileName(S32 scene); // EXTFUNC.CPP (ISLANDS.TXT: the island file a scene is drawn on, NULL its island's own)
extern S32 CalculAltitudeTerrain(S32 x, S32 z, S32 cj);

#define ND_PASSES 12       // the frames a scene's scripts are run for: the clock stands still, and they stop where they wait
#define ND_LIFE_STEPS 4000 // the most commands of an actor's life in a frame, and of his track: one of them going round for good
#define ND_TRACK_STEPS 400
#define ND_WAYS 32
#define ND_SCENES 24       // scenes kept as worked out: the eight round this one, and those just left
#define ND_REACH 40000.0   // as far as they are drawn (RACEMOD.CPP's far actors')
#define ND_NEAR 14000.0    // as near as one of them moving has the picture drawn again while nothing else does
#define ND_FLIP_MS 40
#define ND_GROUND_UNDER 600   // (how far under the height his scene gives him the ground may be ...
#define ND_GROUND_OVER 1500   // ... and how far over it)
#define ND_OUT_OF_SIGHT -4000 // (RACEMOD.CPP RACE_OUT_OF_SIGHT_Y's kind: put away under the ground)
#define ND_GAME_ENTITIES 346  // (RESS.HQR's entity table as sold: a story's own casts come after, many people to an entity)

#define ND_FAR 32000       // the engine's word for too far away
// (GERELIFE.CPP's own: what a condition answers in, and the eyes' cone)
#define RET_S8 0
#define RET_S16 1
#define RET_U8 4
#define CONE_VIEW 1024

// What a scene's scripts asked of the game, beside its variables
#define ASKED_KASHES 1
#define ASKED_ZLITOS 2
#define ASKED_KEYS 4
#define ASKED_MAGIC_LEVEL 8
#define ASKED_MAGIC_POINT 16
#define ASKED_BEHAVIOUR 32

typedef struct {
    U32 Flags;
    S32 Entity;
    S32 X, Y, Z, Beta;
    S16 GenBody, GenAnim;
    S16 Life, Zone;
    S16 Track, Prog; // where he is in each, -1: in none
    S16 Label, LabelAt, MemoLabel, MemoProg;
    S16 Info3;
    S16 Frame;   // SET_FRAME, -1: none
    U8 Move, Armour;
    U8 Dead;
    U8 Going;    // on his way to a point
    U8 WithHero; // put where Twinsen is
    U8 Car;      // the car (INIT_BUGGY)
    U8 SwitchType;
    S16 SwitchValue;
    U32 TrackAt, LifeAt; // his scripts in the scene's record
} T_ND_ACTOR;

typedef struct {
    S16 Actor;
    S16 GenBody, GenAnim, Frame;
    S16 Entity;
    S16 Ready; // 0 not yet, 1 still, 2 animated, -1 can't be
    S32 Body, Anim;
    S32 X, Y, Z, Beta; // the island's
    T_OBJ_3D Obj;
} T_ND_SHOWN;

typedef struct {
    S32 Scene; // -1: free
    S32 Island, CubeX, CubeZ;
    U8 *Raw;
    U32 Size;
    U32 Used; // when it was last wanted
    U8 Done;
    S16 Ways[ND_WAYS], NbWays;
    T_ND_SHOWN *Shown;
    S32 NbShown;
    U32 Asked;
    U8 AskedVar[MAX_VARS_GAME / 8];
    U8 AskedItem[MAX_INVENTORY];
    S16 Var[MAX_VARS_GAME]; // as they were when it was worked out
    U8 Item[MAX_INVENTORY];
    S32 Kashes, Zlitos, Keys, MagicLevel_, MagicPoint_, Behaviour;
} T_ND_SCENE;

typedef struct {
    S8 Island, X, Z, Outside;
} T_ND_HEAD;

static T_ND_SCENE s_scenes[ND_SCENES];
static S32 s_ready = 0;
static T_ND_HEAD *s_heads = NULL;
static S32 s_nbHeads = 0;
static S32 s_beside[3][3] = {{-1, -1, -1}, {-1, -1, -1}, {-1, -1, -1}}; // the scene of each cube round this one, -1: none
static S32 s_besideOf = -1;
static S32 s_besideAt = 0;
static U32 s_clock = 0;

/* ---- a scene's scripts, run on a copy ------------------------------------------------------------------------------------------- */

static T_ND_ACTOR s_a[MAX_OBJETS];
static S32 s_nb, s_scene;
static U8 *s_work = NULL;
static U32 s_workRoom = 0, s_size;
static T_ZONE *s_zones;
static S32 s_nbZones;
static T_TRACK *s_points;
static S32 s_nbPoints;
static S16 s_var[MAX_VARS_GAME];
static U8 s_cubeVar[256];
static S32 s_value, s_type;
static U32 s_pc; // the command being read, in the record
static U32 s_seed;
static T_ND_SCENE *s_for;
static S32 s_kashes, s_zlitos, s_keys, s_magicLevel, s_magicPoint;

static U32 Rand(void) {
    s_seed = s_seed * 1103515245u + 12345u;
    return (s_seed >> 16) & 0x7FFF;
}

// An actor's throws as his scene starts, all in the first of its frames he throws in (the first ND_DICE_FRAMES of them): number `nth` of
// his, the scene's throws till it has been walked into and left again (s_throws, a number for each scene; 0 not thrown yet)
#define ND_DICE_FRAMES 4
typedef struct { S16 Frame, Nb; } T_ND_DICE;
static U32 *s_throws = NULL;
static T_ND_DICE s_dice[MAX_OBJETS], s_diceHere[MAX_OBJETS]; // of the scene being worked out; of the one he is in
static S32 s_pass = 0, s_me = 0;                             // the one being worked out: its frame, its actor
static S32 s_hereScene = -1, s_hereFrame = 0;
static U32 Mixed(U32 a) {
    a ^= a >> 16; a *= 0x85EBCA6Bu;
    a ^= a >> 13; a *= 0xC2B2AE35u;
    return a ^ (a >> 16);
}
static S32 Thrown(S32 scene, S32 actor, S32 frame, T_ND_DICE *dice, S32 n, S32 *value) {
    if (!s_throws || scene < 0 || scene >= s_nbHeads || actor < 0 || actor >= MAX_OBJETS || frame >= ND_DICE_FRAMES) return FALSE;
    T_ND_DICE *d = &dice[actor];
    if (d->Nb && d->Frame != frame) return FALSE;
    d->Frame = (S16)frame;
    if (!s_throws[scene]) s_throws[scene] = Mixed((U32)scene * 2654435761u + (U32)TimerRefHR) | 1;
    const U32 thrown = Mixed(s_throws[scene] + (U32)actor * 7919u + (U32)d->Nb++ * 104729u);
    *value = n > 0 ? (S32)((thrown >> 8) % (U32)n) : 0;
    return TRUE;
}
S32 NextDoor_Dice(S32 actor, S32 n, S32 *value) {
    if (!RaceMod_NextDoorOn() || CubeMode != CUBE_EXTERIEUR || s_hereScene != (S32)NumCube) return FALSE;
    return Thrown(s_hereScene, actor, s_hereFrame, s_diceHere, n, value);
}

// (past the record's end, 0: END, in both languages)
static S32 B(void) { return s_pc < s_size ? s_work[s_pc++] : (s_pc++, 0); }
static S32 W(void) {
    const S32 lo = B();
    return (S16)(lo | (B() << 8));
}
static U8 *At(U32 at) { return s_work + (at < s_size ? at : s_size); } // (64 bytes of nothing after its end)
static T_ND_ACTOR *Who(S32 n) {
    static T_ND_ACTOR nobody;
    if (n >= 0 && n < s_nb) return &s_a[n];
    memset(&nobody, 0, sizeof(nobody));
    nobody.Dead = 1;
    nobody.Zone = -1;
    nobody.GenBody = NO_BODY;
    return &nobody;
}

static S32 Var(S32 n) {
    if (n < 0 || n >= MAX_VARS_GAME) return 0;
    s_for->AskedVar[n >> 3] |= (U8)(1 << (n & 7));
    return s_var[n];
}
static void SetVar(S32 n, S32 value) {
    if (n < 0 || n >= MAX_VARS_GAME) return;
    s_var[n] = (S16)(value > 32767 ? 32767 : value < -32768 ? -32768 : value);
}

static S32 Far(const T_ND_ACTOR *a, S32 n, S32 flat) {
    const T_ND_ACTOR *o = Who(n);
    if (n == NUM_PERSO || o->Dead || (flat && abs(o->Y - a->Y) >= 1500)) return ND_FAR;
    const double dx = o->X - a->X, dy = flat ? 0 : o->Y - a->Y, dz = o->Z - a->Z, d = sqrt(dx * dx + dy * dy + dz * dz);
    return d > ND_FAR ? ND_FAR : (S32)d;
}
static S32 AngleTo(const T_ND_ACTOR *a, const T_ND_ACTOR *o, S32 real) {
    S32 v = (a->Beta - GetAngle2D(a->X, a->Z, o->X, o->Z)) & (MAX_ANGLE - 1);
    if (v > 2048) v = 4096 - v;
    else if (real) v = -v;
    return v;
}

// An entity's body or animation of a generic number (FICHE.CPP SearchBody, SearchAnim), -1: it has none
static S32 EntityHas(S32 entity, U8 what, S32 generic) {
    if (entity < 0 || !BufferFile3D || (U32)entity + 1 >= *(U32 *)BufferFile3D / 4) return -1;
    const U8 *p = LoadFile3D(entity);
    for (U8 command; (command = *p++) != 255;) {
        if (command == F_ANIM) {
            const U16 g = *(const U16 *)p;
            p += 2;
            if (what == F_ANIM && g == generic) return *(const S16 *)(p + 1);
        } else {
            const U8 g = *p++;
            if (what == F_BODY && command == F_BODY && g == generic) return *(const S16 *)(p + 1);
        }
        p += *p;
    }
    return -1;
}

static void GiveBody(T_ND_ACTOR *a, S32 gen) {
    if (a->Flags & SPRITE_3D) return;
    gen &= 255;
    if (gen != NO_BODY && EntityHas(a->Entity, F_BODY, gen) < 0 && EntityHas(a->Entity, F_BODY, GEN_BODY_NORMAL) < 0) gen = NO_BODY;
    a->GenBody = (S16)gen;
}
static void GiveAnim(T_ND_ACTOR *a, S32 gen) {
    if (a->Flags & SPRITE_3D) return;
    gen &= 0xFFFF;
    if (EntityHas(a->Entity, F_ANIM, gen) < 0) gen = GEN_ANIM_RIEN;
    a->GenAnim = (S16)gen;
    a->Frame = -1;
}

static void InZone(T_ND_ACTOR *a) {
    a->Zone = -1;
    const S32 y = a->Y < 0 ? 0 : a->Y;
    for (S32 i = 0; i < s_nbZones; i++) {
        const T_ZONE *z = &s_zones[i];
        if (z->Type == 2 && a->X >= z->X0 && a->X < z->X1 && y >= z->Y0 && y <= z->Y1 && a->Z >= z->Z0 && a->Z < z->Z1) a->Zone = z->Num;
    }
}
static void ToPoint(T_ND_ACTOR *a, S32 n) {
    if (n < 0 || n >= s_nbPoints) return;
    a->X = s_points[n].X;
    a->Y = s_points[n].Y;
    a->Z = s_points[n].Z;
    a->WithHero = 0;
    InZone(a);
}

static S32 ZoneInfo1(S32 type, S32 num) {
    for (S32 i = 0; i < s_nbZones; i++)
        if (s_zones[i].Type == type && s_zones[i].Num == num) return s_zones[i].Info1;
    return 2;
}
static void SetZoneInfo1(S32 type, S32 num, S32 value) {
    for (S32 i = 0; i < s_nbZones; i++)
        if (s_zones[i].Type == type && s_zones[i].Num == num) s_zones[i].Info1 = value;
}

// A condition's left side: GERELIFE.CPP DoFuncLife. Twinsen is nowhere near, and does nothing.
static void Ask(T_ND_ACTOR *a) {
    s_type = RET_S8;
    const S32 f = B();
    switch (f) {
    case LF_COL: s_value = a->Life <= 0 ? -1 : 255; break;
    case LF_COL_OBJ: s_value = Who(B())->Life <= 0 ? -1 : 255; break;
    case LF_CHAPTER: s_value = Var(FLAG_CHAPTER); break;
    case LF_LIFE_POINT: s_value = a->Life; s_type = RET_S16; break;
    case LF_LIFE_POINT_OBJ: {
        const S32 n = B();
        s_value = n == NUM_PERSO ? MAX_LIFE_POINTS : Who(n)->Life;
        s_type = RET_S16;
        break;
    }
    case LF_HIT_BY: s_value = 255; break;
    case LF_HIT_OBJ_BY: B(); s_value = 255; break;
    case LF_ACTION: s_value = 0; break;
    case LF_DISTANCE: s_value = Far(a, B(), 1); s_type = RET_S16; break;
    case LF_DISTANCE_3D: s_value = Far(a, B(), 0); s_type = RET_S16; break;
    case LF_CONE_VIEW:
    case LF_DISTANCE_MESSAGE: {
        const S32 n = B(), d = Far(a, n, 1);
        s_value = d;
        if (d < ND_FAR) {
            const S32 half = f == LF_CONE_VIEW ? CONE_VIEW / 2 : 256 * MUL_ANGLE, most = f == LF_CONE_VIEW ? CONE_VIEW : 448 * MUL_ANGLE;
            const T_ND_ACTOR *o = Who(n);
            if (((a->Beta - GetAngle2D(a->X, a->Z, o->X, o->Z) + half) & (MAX_ANGLE - 1)) > most) s_value = ND_FAR;
        }
        s_type = RET_S16;
        break;
    }
    case LF_ZONE: s_value = a->Zone; break;
    case LF_ZONE_OBJ: s_value = Who(B())->Zone; break;
    case LF_NB_GOLD_PIECES:
        s_for->Asked |= MONEY_ZLITOS ? ASKED_ZLITOS : ASKED_KASHES;
        s_value = MONEY_ZLITOS ? s_zlitos : s_kashes;
        s_type = RET_S16;
        break;
    case LF_NB_LITTLE_KEYS: s_for->Asked |= ASKED_KEYS; s_value = s_keys; break;
    case LF_COMPORTEMENT_HERO: s_for->Asked |= ASKED_BEHAVIOUR; s_value = Comportement; break;
    case LF_MAGIC_LEVEL: s_for->Asked |= ASKED_MAGIC_LEVEL; s_value = s_magicLevel; break;
    case LF_MAGIC_POINT: s_for->Asked |= ASKED_MAGIC_POINT; s_value = s_magicPoint; break;
    case LF_CHOICE: s_value = 0; s_type = RET_S16; break;
    case LF_FUEL: s_value = 0; s_type = RET_S16; break;
    case LF_L_TRACK: s_value = a->Label; s_type = RET_U8; break;
    case LF_L_TRACK_OBJ: s_value = Who(B())->Label; s_type = RET_U8; break;
    case LF_VAR_CUBE: s_value = s_cubeVar[B() & 255]; s_type = RET_U8; break;
    case LF_VAR_GAME: s_value = Var(B()); s_type = RET_S16; break;
    case LF_VAR_GAME_W: s_value = Var((U16)W()); s_type = RET_S16; break;
    case LF_USE_INVENTORY: {
        const S32 n = B();
        s_value = 0;
        if (n < MAX_INVENTORY) {
            s_for->AskedItem[n] = 1;
            s_value = (TabInv[n].FlagInv & FLAG_INV_USED) && Var(n) > 0;
        }
        break;
    }
    case LF_BODY: s_value = a->GenBody; break;
    case LF_BODY_OBJ: s_value = Who(B())->GenBody; break;
    case LF_ANIM: s_value = (U16)a->GenAnim; s_type = RET_S16; break;
    case LF_ANIM_OBJ: s_value = (U16)Who(B())->GenAnim; s_type = RET_S16; break;
    case LF_CARRY_BY: s_value = -1; break;
    case LF_CARRY_OBJ_BY: B(); s_value = -1; break;
    case LF_CDROM: s_value = 1; break;
    case LF_ECHELLE: s_value = ZoneInfo1(6, B()); break;
    case LF_RAIL: s_value = ZoneInfo1(9, B()); break;
    case LF_RND: {
        const S32 n = B();
        if (!Thrown(s_scene, s_me, s_pass, s_dice, n, &s_value)) s_value = n > 0 ? (S32)(Rand() % (U32)n) : 0;
        s_type = RET_U8;
        break;
    }
    case LF_BETA: s_value = a->Beta; s_type = RET_S16; break;
    case LF_BETA_OBJ: s_value = Who(B())->Beta; s_type = RET_S16; break;
    case LF_ANGLE:
    case LF_ANGLE_OBJ:
    case LF_REAL_ANGLE: {
        const S32 n = B();
        const T_ND_ACTOR *o = Who(n);
        s_type = RET_S16;
        if (n == NUM_PERSO || o->Dead) s_value = n == NUM_PERSO ? 2048 : ND_FAR;
        else s_value = f == LF_ANGLE_OBJ ? AngleTo(o, a, 0) : AngleTo(a, o, f == LF_REAL_ANGLE);
        break;
    }
    case LF_DEMO: s_value = 0; break;
    case LF_COL_DECORS: s_value = a->Life <= 0 ? 255 : 0; s_type = RET_U8; break;
    case LF_COL_DECORS_OBJ: s_value = Who(B())->Life <= 0 ? 255 : 0; break;
    case LF_PROCESSOR: s_value = 0; break;
    case LF_OBJECT_DISPLAYED: B(); s_value = 0; break;
    }
}

// The comparison (DoTest)
static S32 Holds(void) {
    const S32 test = B();
    const S32 with = s_type == RET_S16 ? W() : s_type == RET_S8 ? (S8)B() : B();
    switch (test) {
    case LT_EQUAL: return s_value == with;
    case LT_SUP: return s_value > with;
    case LT_LESS: return s_value < with;
    case LT_SUP_EQUAL: return s_value >= with;
    case LT_LESS_EQUAL: return s_value <= with;
    case LT_DIFFERENT: return s_value != with;
    }
    return 0;
}

static U32 TrackEnd(const T_ND_ACTOR *a) { return a->LifeAt - 2; } // (his life's size is between the two)

// A track's label (GERETRAK.CPP SearchOffsetTrack), -1: it has none
static S32 FindLabel(T_ND_ACTOR *a, S32 label) {
    const U32 keep = s_pc, end = TrackEnd(a);
    S32 found = -1;
    for (s_pc = a->TrackAt; found == -1 && s_pc < end;) {
        const U32 at = s_pc;
        switch (B()) {
        case TM_LABEL:
            if (B() == label) found = (S32)(at - a->TrackAt);
            break;
        case TM_BODY: case TM_GOTO_POINT: case TM_GOTO_POINT_3D: case TM_GOTO_SYM_POINT: case TM_POS_POINT: case TM_BACKGROUND: case TM_SET_FRAME:
        case TM_SET_FRAME_3DS: case TM_SET_START_3DS: case TM_SET_END_3DS: case TM_START_ANIM_3DS: case TM_WAIT_FRAME_3DS: case TM_VOLUME:
            s_pc++;
            break;
        case TM_ANIM: case TM_SAMPLE: case TM_SAMPLE_RND: case TM_SAMPLE_ALWAYS: case TM_SAMPLE_STOP: case TM_REPEAT_SAMPLE: case TM_SIMPLE_SAMPLE:
        case TM_WAIT_NB_ANIM: case TM_ANGLE: case TM_FACE_TWINSEN: case TM_OPEN_LEFT: case TM_OPEN_RIGHT: case TM_OPEN_UP: case TM_OPEN_DOWN:
        case TM_BETA: case TM_GOTO: case TM_SPEED: case TM_SPRITE: case TM_DECALAGE: case TM_FREQUENCE:
            s_pc += 2;
            break;
        case TM_ANGLE_RND: case TM_LOOP: s_pc += 4; break;
        case TM_WAIT_NB_SECOND: case TM_WAIT_NB_SECOND_RND: case TM_WAIT_NB_DIZIEME: case TM_WAIT_NB_DIZIEME_RND: s_pc += 5; break;
        case TM_PLAY_ACF: while (s_pc < end && B()) {} break;
        case TM_END: s_pc = end; break;
        }
    }
    s_pc = keep;
    if (found >= 0) { a->Label = (S16)label; a->LabelAt = (S16)found; }
    return found;
}
static void Clean(T_ND_ACTOR *a) {
    // (only a loop's count is more than the clock's or the animation's: GERELIFE.CPP CleanTrack)
    if (a->Track < 0) return;
    U8 *p = At(a->TrackAt + a->Track);
    if (*p == TM_LOOP) p[2] = p[1];
    a->Going = 0;
}
static void SetTrack(T_ND_ACTOR *a, S32 offset) {
    a->Track = (S16)offset;
    if (offset < 0) return;
    const U8 *p = At(a->TrackAt + offset);
    if (*p == TM_LABEL) { a->Label = p[1]; a->LabelAt = (S16)offset; }
}

// A frame of an actor's track (GERETRAK.CPP DoTrack): up to where it waits
static void RunTrack(T_ND_ACTOR *a) {
    const S32 sprite = (a->Flags & SPRITE_3D) != 0;
    a->Going = 0;
    for (S32 step = 0; step < ND_TRACK_STEPS && a->Track >= 0; step++) {
        const S32 at = a->Track;
        s_pc = a->TrackAt + at;
        switch (B()) {
        case TM_SAMPLE: case TM_SAMPLE_RND: case TM_SAMPLE_ALWAYS: case TM_SAMPLE_STOP: case TM_REPEAT_SAMPLE: case TM_SIMPLE_SAMPLE: case TM_SPRITE:
        case TM_DECALAGE: case TM_FREQUENCE: case TM_OPEN_LEFT: case TM_OPEN_RIGHT: case TM_OPEN_UP: case TM_OPEN_DOWN: case TM_SPEED:
        case TM_FACE_TWINSEN:
            s_pc += 2;
            break;
        case TM_VOLUME: case TM_SET_FRAME_3DS: case TM_SET_START_3DS: case TM_SET_END_3DS: case TM_START_ANIM_3DS: case TM_WAIT_FRAME_3DS: s_pc++; break;
        case TM_ANGLE_RND: s_pc += 4; break;
        case TM_PLAY_ACF: while (s_pc < s_size && B()) {} break;
        case TM_BODY: GiveBody(a, B()); break;
        case TM_NO_BODY: GiveBody(a, NO_BODY); break;
        case TM_ANIM: GiveAnim(a, W()); break;
        case TM_SET_FRAME: a->Frame = (S16)B(); break;
        case TM_WAIT_ANIM:
            if (!sprite) return;
            break;
        case TM_WAIT_NB_ANIM:
            if (!sprite) return;
            s_pc += 2;
            break;
        case TM_WAIT_NB_SECOND: case TM_WAIT_NB_SECOND_RND: case TM_WAIT_NB_DIZIEME: case TM_WAIT_NB_DIZIEME_RND:
            if (B()) return;
            s_pc += 4;
            break;
        case TM_GOTO_POINT: case TM_GOTO_SYM_POINT: {
            const S32 n = B();
            if (n < s_nbPoints) {
                const double dx = s_points[n].X - a->X, dz = s_points[n].Z - a->Z;
                if (sqrt(dx * dx + dz * dz) > 500) { a->Going = 1; return; }
            }
            break;
        }
        case TM_GOTO_POINT_3D: {
            const S32 n = B();
            if (n < s_nbPoints && (sprite || (a->Flags & OBJ_CARRIER))) {
                const double dx = s_points[n].X - a->X, dy = s_points[n].Y - a->Y, dz = s_points[n].Z - a->Z;
                if (sqrt(dx * dx + dy * dy + dz * dz) > 50) { a->Going = 1; return; }
                ToPoint(a, n);
            }
            break;
        }
        case TM_ANGLE: {
            const S32 v = W() & 0x7FFF;
            if (!sprite) a->Beta = v & (MAX_ANGLE - 1);
            break;
        }
        case TM_BETA: a->Beta = W() & (MAX_ANGLE - 1); break;
        case TM_POS_POINT: ToPoint(a, B()); break;
        case TM_LABEL: a->Label = (S16)B(); a->LabelAt = (S16)at; break;
        case TM_GOTO: {
            const S32 to = W();
            a->Track = (S16)to;
            continue;
        }
        case TM_BACKGROUND:
            if (B()) a->Flags |= OBJ_BACKGROUND;
            else a->Flags &= ~(U32)OBJ_BACKGROUND;
            break;
        case TM_LOOP: {
            const S32 whole = B();
            U8 *left = At(s_pc);
            s_pc++;
            const S32 to = W();
            if (--*left > 0) { a->Track = (S16)to; continue; }
            *left = (U8)whole;
            break;
        }
        case TM_END: case TM_STOP: a->Track = -1; return;
        }
        a->Track = (S16)(s_pc - a->TrackAt);
    }
}

// Whom a SET_DIR has him follow, or the point he circles (GERELIFE.CPP AdjustDirObject reads it only for these)
static void SetMove(T_ND_ACTOR *a, S32 there) {
    const S32 move = B();
    const S32 more = move == MOVE_FOLLOW || move == MOVE_SAME_XZ || move == MOVE_SAME_XZ_BETA || move == MOVE_CIRCLE || move == MOVE_CIRCLE2;
    const S32 whom = more ? B() : -1;
    if (!there) return;
    a->Move = (U8)move;
    if (more) a->Info3 = (S16)whom;
    a->WithHero = (move == MOVE_SAME_XZ || move == MOVE_SAME_XZ_BETA) && whom == NUM_PERSO;
}
static void Dies(T_ND_ACTOR *a) { a->Dead = 1; a->Zone = -1; a->Life = 0; }
static void SetLife(T_ND_ACTOR *a, S32 life) {
    if (a->Dead) { a->Dead = 0; GiveBody(a, GEN_BODY_NORMAL); GiveAnim(a, GEN_ANIM_RIEN); }
    a->Life = (S16)(life > MAX_LIFE_POINTS ? MAX_LIFE_POINTS : life < 0 ? 0 : life);
}

// A frame of an actor's life (GERELIFE.CPP DoLife)
static void RunLife(S32 me) {
    T_ND_ACTOR *a = &s_a[me];
    const U32 base = a->LifeAt;
    s_pc = base + a->Prog;
    for (S32 step = 0; step < ND_LIFE_STEPS; step++) {
        const U32 at = s_pc;
        const S32 op = B();
        switch (op) {
        case LM_END: case LM_END_LIFE: a->Prog = -1; return;
        case LM_RETURN: case LM_END_COMPORTEMENT: case LM_GAME_OVER: case LM_THE_END: case LM_BRUTAL_EXIT: return;

        // what they say, play, give, show or do to Twinsen: passed over
        case LM_COMPORTEMENT: case LM_COMPORTEMENT_HERO: case LM_CAM_FOLLOW: case LM_FOUND_OBJECT: case LM_GIVE_BONUS: case LM_CHANGE_CUBE:
        case LM_ADD_FUEL: case LM_SUB_FUEL: case LM_SET_HOLO_POS: case LM_CLR_HOLO_POS: case LM_OBJ_COL: case LM_BRICK_COL: case LM_BULLE:
        case LM_PLAY_MUSIC: case LM_PALETTE: case LM_FADE_TO_PAL: case LM_CAMERA_CENTER: case LM_MEMO_ARDOISE: case LM_SET_FRAME_3DS:
        case LM_NO_CHOC: case LM_CINEMA_MODE: case LM_ANIM_TEXTURE: case LM_END_MESSAGE_OBJ: case LM_ECLAIR: case LM_PLUIE:
        case LM_SET_USED_INVENTORY:
            s_pc++;
            break;
        case LM_ADD_MESSAGE: case LM_MESSAGE: case LM_MESSAGE_ZOE: case LM_ADD_CHOICE: case LM_ASK_CHOICE: case LM_SAMPLE: case LM_SAMPLE_RND:
        case LM_SAMPLE_ALWAYS: case LM_SAMPLE_STOP: case LM_SET_ANIM_DIAL: case LM_SET_SPRITE: case LM_STATE_INVENTORY: case LM_SET_GRM:
        case LM_SET_CHANGE_CUBE: case LM_SET_CAMERA: case LM_SET_HIT_ZONE: case LM_ESCALATOR: case LM_HIT_OBJ: case LM_FLOW_POINT: case LM_FLOW_OBJ:
        case LM_PCX: case LM_SHADOW_OBJ: case LM_SET_DOOR_LEFT: case LM_SET_DOOR_RIGHT: case LM_SET_DOOR_UP: case LM_SET_DOOR_DOWN:
            s_pc += 2;
            break;
        case LM_MESSAGE_OBJ: case LM_ADD_MESSAGE_OBJ: case LM_ASK_CHOICE_OBJ: case LM_REPEAT_SAMPLE: case LM_IMPACT_POINT: s_pc += 3; break;
        case LM_IMPACT_OBJ: case LM_PCX_MESS_OBJ: case LM_PARM_SAMPLE: s_pc += 5; break;
        case LM_NEW_SAMPLE: s_pc += 7; break;
        case LM_PLAY_ACF: while (s_pc < s_size && B()) {} break;

        case LM_FALLABLE:
            if (B() == 1) a->Flags |= OBJ_FALLABLE;
            else a->Flags &= ~(U32)OBJ_FALLABLE;
            break;
        case LM_INVISIBLE:
            if (B()) a->Flags |= INVISIBLE;
            else a->Flags &= ~(U32)INVISIBLE;
            break;
        case LM_BACKGROUND:
            if (B()) a->Flags |= OBJ_BACKGROUND;
            else a->Flags &= ~(U32)OBJ_BACKGROUND;
            break;
        case LM_SET_MAGIC_LEVEL: s_magicLevel = B(); s_magicPoint = s_magicLevel * 20; break;
        case LM_SUB_MAGIC_POINT: { const S32 n = B(); s_magicPoint = s_magicPoint > n ? s_magicPoint - n : 0; break; }
        case LM_GIVE_GOLD_PIECES: {
            S32 *money = MONEY_ZLITOS ? &s_zlitos : &s_kashes;
            *money -= W();
            if (*money < 0) *money = 0;
            break;
        }
        case LM_ADD_GOLD_PIECES: if (MONEY_ZLITOS) s_zlitos += W(); else s_kashes += W(); break;
        case LM_USE_ONE_LITTLE_KEY: if (s_keys > 0) s_keys--; break;
        case LM_INC_CHAPTER: SetVar(FLAG_CHAPTER, Var(FLAG_CHAPTER) + 1); break;

        case LM_KILL_OBJ: Dies(Who(B())); break;
        case LM_SUICIDE: Dies(a); return;
        case LM_SET_LIFE_POINT_OBJ: { T_ND_ACTOR *o = Who(B()); SetLife(o, B()); break; }
        case LM_ADD_LIFE_POINT_OBJ: { T_ND_ACTOR *o = Who(B()); const S32 n = B(); SetLife(o, o->Life + n); break; }
        case LM_SUB_LIFE_POINT_OBJ: { T_ND_ACTOR *o = Who(B()); const S32 n = B(); o->Life = (S16)(o->Life > n ? o->Life - n : 0); break; }
        case LM_SET_ARMURE: a->Armour = (U8)B(); break;
        case LM_SET_ARMURE_OBJ: { T_ND_ACTOR *o = Who(B()); const S32 n = B(); if (o->Life > 0) o->Armour = (U8)n; break; }

        case LM_SET_DIR: SetMove(a, 1); break;
        case LM_SET_DIR_OBJ: { T_ND_ACTOR *o = Who(B()); SetMove(o, o->Life > 0); break; }

        case LM_SET_COMPORTEMENT: a->Prog = (S16)W(); break;
        case LM_SET_COMPORTEMENT_OBJ: { T_ND_ACTOR *o = Who(B()); const S32 to = W(); if (o->Life > 0) o->Prog = (S16)to; break; }
        case LM_SAVE_COMPORTEMENT: a->MemoProg = a->Prog; break;
        case LM_SAVE_COMPORTEMENT_OBJ: { T_ND_ACTOR *o = Who(B()); if (o->Life > 0) o->MemoProg = o->Prog; break; }
        case LM_RESTORE_COMPORTEMENT: a->Prog = a->MemoProg; break;
        case LM_RESTORE_COMPORTEMENT_OBJ: { T_ND_ACTOR *o = Who(B()); if (o->Life > 0) o->Prog = o->MemoProg; break; }

        case LM_SET_TRACK: { const S32 to = W(); Clean(a); SetTrack(a, to); break; }
        case LM_SET_TRACK_OBJ: { T_ND_ACTOR *o = Who(B()); const S32 to = W(); if (o->Life > 0) { Clean(o); SetTrack(o, to); } break; }
        case LM_STOP_L_TRACK: Clean(a); a->MemoLabel = a->LabelAt; a->Track = -1; break;
        case LM_STOP_L_TRACK_OBJ: { T_ND_ACTOR *o = Who(B()); if (o->Life > 0) { Clean(o); o->MemoLabel = o->LabelAt; o->Track = -1; } break; }
        case LM_RESTORE_L_TRACK: Clean(a); SetTrack(a, a->MemoLabel); break;
        case LM_RESTORE_L_TRACK_OBJ: { T_ND_ACTOR *o = Who(B()); if (o->Life > 0) { Clean(o); SetTrack(o, o->MemoLabel); } break; }
        case LM_TRACK_TO_VAR_GAME: { const S32 n = B(); SetVar(n, a->Label < 0 ? 0 : a->Label); break; }
        case LM_VAR_GAME_TO_TRACK: {
            const S32 n = B();
            Clean(a);
            S32 to = FindLabel(a, (U8)Var(n));
            if (to < 0) to = FindLabel(a, 0);
            a->Track = (S16)to;
            break;
        }

        case LM_IF: case LM_AND_IF: case LM_ONEIF: case LM_SWIF: {
            Ask(a);
            const S32 yes = Holds(), to = W();
            if (!yes) s_pc = base + to;
            else if (op == LM_ONEIF) *At(at) = LM_NEVERIF;
            else if (op == LM_SWIF) *At(at) = LM_SNIF;
            break;
        }
        case LM_OR_IF: { Ask(a); const S32 yes = Holds(), to = W(); if (yes) s_pc = base + to; break; }
        case LM_SNIF: { Ask(a); const S32 yes = Holds(), to = W(); if (!yes) *At(at) = LM_SWIF; s_pc = base + to; break; }
        case LM_NEVERIF: { Ask(a); Holds(); const S32 to = W(); s_pc = base + to; break; }
        case LM_OFFSET: case LM_ELSE: case LM_BREAK: { const S32 to = W(); s_pc = base + to; break; }
        case LM_SWITCH: Ask(a); a->SwitchValue = (S16)s_value; a->SwitchType = (U8)s_type; break;
        case LM_CASE: case LM_OR_CASE: {
            const S32 to = W();
            s_value = a->SwitchValue;
            s_type = a->SwitchType;
            const S32 yes = Holds();
            if (yes == (op == LM_OR_CASE)) s_pc = base + to;
            break;
        }

        case LM_BODY: GiveBody(a, B()); break;
        case LM_NO_BODY: GiveBody(a, NO_BODY); break;
        case LM_BODY_OBJ: { T_ND_ACTOR *o = Who(B()); const S32 n = B(); if (o->Life > 0) GiveBody(o, n); break; }
        case LM_ANIM: case LM_ANIM_SET: GiveAnim(a, W()); break;
        case LM_ANIM_OBJ: { T_ND_ACTOR *o = Who(B()); const S32 n = W(); if (o->Life > 0) GiveAnim(o, n); break; }
        case LM_SET_FRAME: a->Frame = (S16)B(); break;

        case LM_SET_VAR_CUBE: { const S32 n = B(); s_cubeVar[n] = (U8)B(); break; }
        case LM_ADD_VAR_CUBE: { const S32 n = B(), v = s_cubeVar[n] + B(); s_cubeVar[n] = (U8)(v < 255 ? v : 255); break; }
        case LM_SUB_VAR_CUBE: { const S32 n = B(), v = s_cubeVar[n] - B(); s_cubeVar[n] = (U8)(v > 0 ? v : 0); break; }
        case LM_SET_VAR_GAME: { const S32 n = B(); SetVar(n, W()); break; }
        case LM_ADD_VAR_GAME: { const S32 n = B(); SetVar(n, Var(n) + W()); break; }
        case LM_SUB_VAR_GAME: { const S32 n = B(); SetVar(n, Var(n) - W()); break; }
        case LM_SET_VAR_GAME_W: { const S32 n = (U16)W(); SetVar(n, W()); break; }
        case LM_ADD_VAR_GAME_W: { const S32 n = (U16)W(); SetVar(n, Var(n) + W()); break; }
        case LM_SUB_VAR_GAME_W: { const S32 n = (U16)W(); SetVar(n, Var(n) - W()); break; }
        case LM_ECHELLE: { const S32 n = B(); SetZoneInfo1(6, n, B()); break; }
        case LM_SET_RAIL: { const S32 n = B(); SetZoneInfo1(9, n, B()); break; }

        case LM_POS_POINT: ToPoint(a, B()); break;
        case LM_BETA: a->Beta = W() & (MAX_ANGLE - 1); break;
        case LM_INVERSE_BETA: a->Beta = (a->Beta + 512 * MUL_ANGLE) & (MAX_ANGLE - 1); break;
        case LM_POS_OBJ_AROUND: {
            const S32 whom = B();
            T_ND_ACTOR *o = Who(B());
            const T_ND_ACTOR *round = Who(whom);
            if (whom == NUM_PERSO) o->WithHero = 1;
            else if (round->Life > 0) {
                // (beside him: where there is room is his scene's to find -- OBJECT.CPP PosObjetAroundAnother)
                const double beta = round->Beta * 3.14159265358979 / 2048;
                o->X = round->X + (S32)(900 * cos(beta)); o->Y = round->Y; o->Z = round->Z - (S32)(900 * sin(beta));
                o->WithHero = 0;
            }
            break;
        }
        case LM_INIT_BUGGY: s_pc++; a->Car = 1; break;
        }
    }
}

// The scene's record read over the copy (DISKFUNC.CPP LoadScene), and its actors as they start (OBJECT.CPP InitObject)
static S32 Parse(void) {
    memset(s_a, 0, sizeof(s_a));
    s_pc = 6 + 1 + 4 + 4 * 10 + 4 + 1;  // island, cube, shadow, labyrinth, mode; a byte; light; ambiance; seconds; jingle
    T_ND_ACTOR *hero = &s_a[NUM_PERSO];
    hero->X = W(); hero->Y = W(); hero->Z = W();
    S32 size = (U16)W();
    hero->TrackAt = s_pc; s_pc += size;
    size = (U16)W();
    hero->LifeAt = s_pc; s_pc += size;
    hero->Life = MAX_LIFE_POINTS;
    hero->GenBody = GEN_BODY_NORMAL;
    hero->Zone = -1; hero->Track = -1; hero->Label = -1; hero->Frame = -1;
    hero->Move = MOVE_MANUAL;
    s_nb = W();
    if (s_nb < 1 || s_nb > MAX_OBJETS) return 0;
    for (S32 n = 1; n < s_nb; n++) {
        T_ND_ACTOR *a = &s_a[n];
        a->Flags = (U16)W();
        a->Flags |= (U32)(U16)W() << 16;
        a->Entity = MapPack_Entity(s_scene, W());
        const S32 body = B(), anim = W();
        s_pc += 2;
        a->X = W(); a->Y = W(); a->Z = W();
        s_pc += 1 + 2;
        a->Beta = W() & (MAX_ANGLE - 1);
        s_pc += 2;
        a->Move = (U8)B();
        s_pc += 6;
        a->Info3 = (S16)W();
        s_pc += 2 + 1;
        if (a->Flags & ANIM_3DS) s_pc += 6;
        a->Armour = (U8)B();
        a->Life = (S16)(S8)B();
        size = (U16)W();
        a->TrackAt = s_pc; s_pc += size;
        size = (U16)W();
        a->LifeAt = s_pc; s_pc += size;
        if (s_pc > s_size) return 0;
        a->Zone = -1; a->Track = -1; a->Label = -1; a->LabelAt = 0; a->Frame = -1;
        a->WithHero = (a->Move == MOVE_SAME_XZ || a->Move == MOVE_SAME_XZ_BETA) && a->Info3 == NUM_PERSO;
        if (!(a->Flags & SPRITE_3D)) {
            if ((U32)a->Entity + 1 >= *(U32 *)BufferFile3D / 4) a->Entity = 0;
            GiveBody(a, body);
            GiveAnim(a, anim);
        } else {
            a->GenBody = (S16)body;
            a->GenAnim = (S16)anim;
        }
        RaceMod_NextDoorPlace(s_scene, n, &a->X, &a->Y, &a->Z, &a->Beta);
    }
    s_pc += 4;
    s_nbZones = (U16)W();
    s_zones = (T_ZONE *)(s_work + s_pc);
    s_pc += s_nbZones * sizeof(T_ZONE);
    if (s_pc + 2 > s_size) return 0;
    for (S32 i = 0; i < s_nbZones; i++)
        if (s_zones[i].Type == 6 || s_zones[i].Type == 9) s_zones[i].Info1 = s_zones[i].Info0;
    s_nbPoints = (U16)W();
    s_points = (T_TRACK *)(s_work + s_pc);
    if (s_pc + s_nbPoints * sizeof(T_TRACK) > s_size) return 0;
    for (S32 i = 0; i < s_nbPoints; i++) {
        S32 x = s_points[i].X, y = s_points[i].Y, z = s_points[i].Z;
        RaceMod_NextDoorPoint(s_scene, i, &x, &y, &z);
        s_points[i].X = x; s_points[i].Y = y; s_points[i].Z = z;
    }
    return 1;
}

static S32 Run(T_ND_SCENE *s) {
    if (s->Size + 64 > s_workRoom) {
        if (s_work) Free(s_work);
        s_workRoom = s->Size + 64 + 65536;
        s_work = (U8 *)Malloc(s_workRoom);
        if (!s_work) { s_workRoom = 0; return 0; }
    }
    memcpy(s_work, s->Raw, s->Size);
    memset(s_work + s->Size, 0, 64);
    s_size = s->Size;
    s_scene = s->Scene;
    s_for = s;
    s_seed = (U32)s->Scene * 2654435761u + 1;
    s->Asked = 0;
    memset(s->AskedVar, 0, sizeof(s->AskedVar));
    memset(s->AskedItem, 0, sizeof(s->AskedItem));
    memcpy(s->Var, ListVarGame, sizeof(s->Var));
    for (S32 i = 0; i < MAX_INVENTORY; i++) s->Item[i] = (U8)(TabInv[i].FlagInv & FLAG_INV_USED);
    s->Kashes = s_kashes = NbGoldPieces;
    s->Zlitos = s_zlitos = NbZlitosPieces;
    s->Keys = s_keys = NbLittleKeys;
    s->MagicLevel_ = s_magicLevel = MagicLevel;
    s->MagicPoint_ = s_magicPoint = MagicPoint;
    s->Behaviour = Comportement;
    memcpy(s_var, ListVarGame, sizeof(s_var));
    memset(s_cubeVar, 0, sizeof(s_cubeVar));
    s_value = 0;
    if (!Parse()) {
        Log_Warn("[nextdoor] scene %d: its record can't be read", (int)s->Scene);
        return 0;
    }
    // (the meca-penguin's own place in every scene: none there till Twinsen sets one down)
    if (s_nb > NUM_PINGOUIN && s_a[NUM_PINGOUIN].Move == MOVE_PINGOUIN) Dies(&s_a[NUM_PINGOUIN]);
    memset(s_dice, 0, sizeof(s_dice));
    for (S32 pass = 0; pass < ND_PASSES; pass++)
        for (S32 n = 0; n < s_nb; n++) {
            T_ND_ACTOR *a = &s_a[n];
            s_pass = pass;
            s_me = n;
            if (a->Dead) continue;
            if ((a->Move == MOVE_SAME_XZ || a->Move == MOVE_SAME_XZ_BETA) && a->Info3 != NUM_PERSO) {
                const T_ND_ACTOR *o = Who(a->Info3);
                if (!o->Dead) { a->X = o->X; a->Z = o->Z; a->WithHero = o->WithHero; if (a->Move == MOVE_SAME_XZ_BETA) a->Beta = o->Beta; }
            }
            if (a->Track >= 0 && n != NUM_PERSO) RunTrack(a);
            if (a->Flags & CHECK_ZONE) InZone(a);
            if (a->Prog >= 0) RunLife(n);
        }
    return 1;
}

/* ---- the scenes worked out -------------------------------------------------------------------------------------------------------- */

static void ScenePath(char *path) { GetResPath(path, ADELINE_MAX_PATH, SCENE_HQR_NAME); }

// Every scene's island, cube and kind, read once
static void ReadHeads(void) {
    if (s_heads) return;
    char path[ADELINE_MAX_PATH];
    ScenePath(path);
    U32 first = 0;
    if (FILE *f = fopen(path, "rb")) {
        if (fread(&first, 4, 1, f) != 1) first = 0;
        fclose(f);
    }
    const S32 count = first >= 8 ? (S32)(first / 4) - 2 : 0;
    s_heads = (T_ND_HEAD *)Malloc((count > 0 ? count : 1) * sizeof(T_ND_HEAD));
    if (!s_heads) return;
    s_nbHeads = count > 0 ? count : 0;
    s_throws = (U32 *)Malloc((count > 0 ? count : 1) * sizeof(U32));
    if (s_throws) memset(s_throws, 0, (count > 0 ? count : 1) * sizeof(U32));
    for (S32 i = 0; i < s_nbHeads; i++) {
        T_ND_HEAD *h = &s_heads[i];
        memset(h, 0, sizeof(*h));
        h->Island = -1;
        U8 *raw = (U8 *)LoadMalloc_HQR(path, i + 1);
        if (!raw) continue;
        h->Island = (S8)raw[0]; h->X = (S8)raw[1]; h->Z = (S8)raw[2]; h->Outside = raw[5] == CUBE_EXTERIEUR;
        Free(raw);
    }
}

static S32 SameFile(S32 a, S32 b) {
    const char *fa = SceneIslandFileName(a);
    char keep[ADELINE_MAX_PATH] = "";
    if (fa) snprintf(keep, sizeof(keep), "%s", fa);
    const char *fb = SceneIslandFileName(b);
    return (!fa && !fb) || (fa && fb && !strcasecmp(keep, fb));
}

static void FreeScene(T_ND_SCENE *s) {
    if (s->Raw) Free(s->Raw);
    if (s->Shown) Free(s->Shown);
    memset(s, 0, sizeof(*s));
    s->Scene = -1;
}

// Where a scene's edges lead: the scenes its change-of-scene zones name, from its record as it is in the file
static void ReadWays(T_ND_SCENE *s) {
    U32 at = 6 + 1 + 4 + 4 * 10 + 4 + 1 + 6;
    const U32 size = s->Size;
    const U8 *raw = s->Raw;
    s->NbWays = 0;
#define ND_WORD(p) ((p) + 2 <= size ? (S32)raw[p] | (S32)raw[(p) + 1] << 8 : 0)
    at += 2 + ND_WORD(at);
    at += 2 + ND_WORD(at);
    const S32 nb = ND_WORD(at);
    at += 2;
    for (S32 n = 1; n < nb && at < size; n++) {
        const S32 is3ds = ND_WORD(at + 2) & (ANIM_3DS >> 16);
        at += 4 + 2 + 1 + 2 + 2 + 6 + 1 + 2 + 2 + 2 + 1 + 8 + 2 + 1 + (is3ds ? 6 : 0) + 2;
        at += 2 + ND_WORD(at);
        at += 2 + ND_WORD(at);
    }
    at += 4;
    const S32 zones = ND_WORD(at);
    at += 2;
#undef ND_WORD
    for (S32 i = 0; i < zones && at + sizeof(T_ZONE) <= size; i++, at += sizeof(T_ZONE)) {
        T_ZONE z;
        memcpy(&z, raw + at, sizeof(z));
        if (z.Type == 0 && s->NbWays < ND_WAYS) s->Ways[s->NbWays++] = (S16)MapPack_ZoneScene(s->Scene, z.Num);
    }
}
static S32 Leads(const T_ND_SCENE *s, S32 to) {
    for (S32 i = 0; s && i < s->NbWays; i++) if (s->Ways[i] == to) return 1;
    return 0;
}

static T_ND_SCENE *Slot(S32 scene, S32 make) {
    if (!s_ready) {
        s_ready = 1;
        for (S32 i = 0; i < ND_SCENES; i++) { memset(&s_scenes[i], 0, sizeof(s_scenes[i])); s_scenes[i].Scene = -1; }
    }
    T_ND_SCENE *oldest = NULL;
    for (S32 i = 0; i < ND_SCENES; i++) {
        T_ND_SCENE *s = &s_scenes[i];
        if (s->Scene == scene) return s;
        if (!oldest || s->Scene < 0 || (oldest->Scene >= 0 && s->Used < oldest->Used)) oldest = s;
    }
    if (!make) return NULL;
    FreeScene(oldest);
    char path[ADELINE_MAX_PATH];
    ScenePath(path);
    extern U32 LoadMallocFileSize;
    oldest->Raw = (U8 *)LoadMalloc_HQR(path, scene + 1);
    if (!oldest->Raw) return NULL;
    oldest->Size = LoadMallocFileSize;
    oldest->Scene = scene;
    oldest->Island = oldest->Raw[0];
    oldest->CubeX = (S8)oldest->Raw[1];
    oldest->CubeZ = (S8)oldest->Raw[2];
    oldest->Used = s_clock;
    ReadWays(oldest);
    return oldest;
}

// Nothing it asked about has changed
static S32 StillTrue(const T_ND_SCENE *s) {
    if (!s->Done) return 0;
    if (memcmp(s->Var, ListVarGame, sizeof(s->Var)))
        for (S32 i = 0; i < MAX_VARS_GAME; i++)
            if (s->Var[i] != ListVarGame[i] && (s->AskedVar[i >> 3] >> (i & 7) & 1)) return 0;
    if ((s->Asked & ASKED_KASHES && s->Kashes != NbGoldPieces) || (s->Asked & ASKED_ZLITOS && s->Zlitos != NbZlitosPieces)
        || (s->Asked & ASKED_KEYS && s->Keys != NbLittleKeys) || (s->Asked & ASKED_MAGIC_LEVEL && s->MagicLevel_ != MagicLevel)
        || (s->Asked & ASKED_MAGIC_POINT && s->MagicPoint_ != MagicPoint) || (s->Asked & ASKED_BEHAVIOUR && s->Behaviour != Comportement))
        return 0;
    for (S32 i = 0; i < MAX_INVENTORY; i++)
        if (s->AskedItem[i] && s->Item[i] != (U8)(TabInv[i].FlagInv & FLAG_INV_USED)) return 0;
    return 1;
}

// Why an actor of the scene just run isn't to be seen, NULL: he is
static const char *Unseen(const T_ND_ACTOR *a) {
    if (a->Dead) return "gone";
    if (a->Flags & SPRITE_3D) return "a sprite";
    if (a->Flags & INVISIBLE) return "invisible";
    if (a->GenBody == NO_BODY) return "no body";
    if (a->WithHero) return "with Twinsen";
    if (a->Car) return "the car";
    if (a->Y < ND_OUT_OF_SIGHT) return "put away";
    return NULL;
}

// The ground under each who can fall, his scene's own: its cube in the current one's place for a moment (as the horizon is drawn)
static void OnGround(const T_ND_SCENE *s) {
    S32 any = 0;
    for (S32 n = 1; n < s_nb && !any; n++) any = !Unseen(&s_a[n]) && (s_a[n].Flags & (OBJ_FALLABLE | CHECK_BRICK_COL));
    if (!any || CubeMode != CUBE_EXTERIEUR) return;
    if (LoadCube(s->CubeX, s->CubeZ)) {
        for (S32 n = 1; n < s_nb; n++) {
            T_ND_ACTOR *a = &s_a[n];
            if (Unseen(a) || !(a->Flags & (OBJ_FALLABLE | CHECK_BRICK_COL)) || a->X < 0 || a->X > 32767 || a->Z < 0 || a->Z > 32767) continue;
            // (on a boat, a lift or a cart of his scene's: his height is its)
            S32 carried = 0;
            for (S32 k = 1; k < s_nb && !carried; k++) {
                const T_ND_ACTOR *c = &s_a[k];
                carried = k != n && (c->Flags & OBJ_CARRIER) && !c->Dead && abs(c->X - a->X) < 2500 && abs(c->Z - a->Z) < 2500 && a->Y > c->Y;
            }
            S32 y = CalculAltitudeTerrain(a->X, a->Z, a->Y >= 0 ? 0 : -1);
            if (y != a->Y) y = AdjustShadowDecors(a->X, a->Z, y, a->Y);
            // (and no further from where his scene has him than a step or a slope: on a terrace or under a roof the height found is the
            // ground's below it or the hill's over it)
            const S32 falls = (a->Flags & OBJ_FALLABLE) != 0;
            if (y < -1000 || (carried && y < a->Y) || y < a->Y - ND_GROUND_UNDER) continue;
            // (one who doesn't fall is only ever put up: his first step does it, however high -- EXTFUNC.CPP ReajustPosExt)
            if (y < a->Y ? !falls : y > a->Y + ND_GROUND_OVER && (falls || !a->Going)) continue;
            a->Y = y;
        }
    }
    if (!LoadCube(CurrentCubeX, CurrentCubeY)) InitSeaCube();
}

// The scene's car ferry, as RACEMOD.CPP's FerryFrame has it: the game's own never seen, the deck where it is -- and gone when it is -- and
// the pilot in his place on the deck
static void CarFerry(const T_ND_SCENE *s) {
    T_ND_FERRY f;
    if (!RaceMod_NextDoorFerry(s->Scene, &f)) return;
    S32 deck = -1;
    for (S32 n = 1; n < s_nb && deck < 0; n++)
        if (s_a[n].Entity == f.DeckEntity && s_a[n].GenBody == f.DeckBody) deck = n;
    const S32 ferry = f.Ferry < 0 ? deck : f.Ferry;
    if (ferry < 1 || ferry >= s_nb) return;
    T_ND_ACTOR *on = &s_a[ferry];
    if (deck > 0 && deck != ferry) {
        T_ND_ACTOR *d = &s_a[deck];
        if (on->Dead) d->Flags |= INVISIBLE;
        d->X = on->X; d->Y = on->Y; d->Z = on->Z; d->Beta = on->Beta;
    }
    if (deck != ferry) on->Flags |= INVISIBLE;
    if (f.PilotEntity < 0 || on->Dead) return;
    for (S32 n = 1; n < s_nb; n++) {
        T_ND_ACTOR *him = &s_a[n];
        if (him->Entity != f.PilotEntity || him->GenBody != f.PilotBody || him->Dead) continue;
        const double a = on->Beta * 2 * 3.14159265358979 / MAX_ANGLE;
        him->X = (S32)floor(on->X + f.PilotX * cos(a) + f.PilotZ * sin(a) + 0.5);
        him->Y = on->Y + f.PilotY;
        him->Z = (S32)floor(on->Z - f.PilotX * sin(a) + f.PilotZ * cos(a) + 0.5);
        him->Beta = (on->Beta + f.PilotTurn) & (MAX_ANGLE - 1);
        return;
    }
}

static void WorkOut(T_ND_SCENE *s) {
    s->Done = 1;
    T_ND_SHOWN *was = s->Shown;
    const S32 nbWas = s->NbShown;
    s->Shown = NULL;
    s->NbShown = 0;
    if (!Run(s)) { if (was) Free(was); return; }
    OnGround(s);
    CarFerry(s);
    S32 count = 0;
    for (S32 n = 1; n < s_nb; n++) if (!Unseen(&s_a[n])) count++;
    if (count) s->Shown = (T_ND_SHOWN *)Malloc(count * sizeof(T_ND_SHOWN));
    for (S32 n = 1; n < s_nb && s->Shown; n++) {
        const T_ND_ACTOR *a = &s_a[n];
        if (Unseen(a)) continue;
        S32 x = a->X, y = a->Y, z = a->Z;
        // (past his cube's edge: a thing that reaches into the next one, which has its own of it)
        if (RaceMod_NextDoorBand(&x, &y, &z) || x < 0 || x > 32767 || z < 0 || z > 32767) continue;
        T_ND_SHOWN *o = &s->Shown[s->NbShown++];
        memset(o, 0, sizeof(*o));
        o->Actor = (S16)n;
        o->Entity = (S16)a->Entity;
        o->GenBody = a->GenBody;
        o->GenAnim = a->GenAnim;
        o->Frame = a->Frame;
        // (on his way somewhere, on foot: he sets off as the scene starts, so he stands where he will set off from -- a story's cast has
        // nobody standing under number 0, he holds his first step)
        if (a->Going && (a->Flags & OBJ_FALLABLE)) {
            if (a->Entity < ND_GAME_ENTITIES) o->GenAnim = GEN_ANIM_RIEN;
            else if (o->Frame < 0) o->Frame = 0;
        }
        o->Body = EntityHas(a->Entity, F_BODY, a->GenBody);
        if (o->Body < 0) o->Body = EntityHas(a->Entity, F_BODY, GEN_BODY_NORMAL);
        o->Anim = EntityHas(a->Entity, F_ANIM, (U16)o->GenAnim);
        o->X = s->CubeX * 32768 + x;
        o->Y = y;
        o->Z = s->CubeZ * 32768 + z;
        o->Beta = a->Beta;
        for (S32 k = 0; k < nbWas; k++)
            if (was[k].Actor == o->Actor && was[k].Body == o->Body && was[k].Anim == o->Anim && was[k].Frame == o->Frame && was[k].Ready > 0) {
                o->Obj = was[k].Obj;
                o->Ready = was[k].Ready;
                break;
            }
    }
    if (was) Free(was);
}

// The scene of a cube beside this one, of those that have it: the one this scene's edge leads to (its zones that are on first), the one a
// scene beside this leads to, one that leads here itself, the nearest in number.
static S32 SceneOf(S32 x, S32 z) {
    S32 found[16], nb = 0, best = -1, score = -1;
    for (S32 i = 0; i < s_nbHeads && nb < 16; i++) {
        const T_ND_HEAD *h = &s_heads[i];
        if (h->Outside && h->Island == (S8)Island && h->X == x && h->Z == z && i != (S32)NumCube && i != NUM_CUBE_PHANTOM && SameFile(i, NumCube)) found[nb++] = i;
    }
    if (nb < 2) return nb ? found[0] : -1;
    for (S32 i = 0; i < nb; i++) {
        S32 mine = 0;
        for (S32 k = 0; k < NbZones; k++)
            if (ListZone[k].Type == 0 && MapPack_ZoneScene(NumCube, ListZone[k].Num) == found[i]) mine = ade_max(mine, (ListZone[k].Info7 & ZONE_ON) ? 4000 : 3000);
        for (S32 k = 0; k < 9 && !mine; k++)
            if (s_beside[k / 3][k % 3] >= 0 && Leads(Slot(s_beside[k / 3][k % 3], 0), found[i])) mine = 2000;
        if (!mine && Leads(Slot(found[i], 1), NumCube)) mine = 1000;
        mine += ade_max(0, 900 - abs(found[i] - (S32)NumCube));
        if (mine > score) { score = mine; best = found[i]; }
    }
    return best;
}

static void FindBeside(void) {
    static const S8 order[8][2] = {{1, 0}, {0, 1}, {2, 1}, {1, 2}, {0, 0}, {2, 0}, {0, 2}, {2, 2}}; // (the four beside it, then the corners)
    for (S32 k = 0; k < 8; k++) {
        const S32 a = order[k][0], b = order[k][1], x = CurrentCubeX + a - 1, z = CurrentCubeY + b - 1;
        s_beside[a][b] = x < 0 || z < 0 || x > 15 || z > 15 ? -1 : SceneOf(x, z);
        if (s_beside[a][b] >= 0 && !Slot(s_beside[a][b], 1)) s_beside[a][b] = -1;
    }
    s_beside[1][1] = -1;
}

// Each frame: which scene he is in, and how many frames of it there have been (NextDoor_Dice). The one he has left throws again
static void Here(void) {
    if (s_hereScene == (S32)NumCube) { if (s_hereFrame < 30000) s_hereFrame++; return; }
    if (s_throws && s_hereScene >= 0 && s_hereScene < s_nbHeads) {
        s_throws[s_hereScene] = 0;
        T_ND_SCENE *left = Slot(s_hereScene, 0);
        if (left) left->Done = 0;
    }
    s_hereScene = NumCube;
    s_hereFrame = 0;
    memset(s_diceHere, 0, sizeof(s_diceHere));
}

void NextDoor_Frame(S32 whole) {
    Here();
    if (!RaceMod_NextDoorOn() || CubeMode != CUBE_EXTERIEUR || NewCube != -1 || !BufferFile3D || NumCube == NUM_CUBE_PHANTOM) return;
    ReadHeads();
    const S32 fresh = s_besideOf != (S32)NumCube;
    if (fresh || TimerRefHR - s_besideAt > 500 || TimerRefHR < s_besideAt) {
        s_besideAt = TimerRefHR;
        s_besideOf = NumCube;
        FindBeside();
    }
    s_clock++;
    const T_OBJET *hero = &ListObjet[NUM_PERSO];
    for (;;) {
        // (the nearest to him first)
        T_ND_SCENE *next = NULL;
        S32 nextScene = -1;
        double nearest = 1e30;
        for (S32 a = 0; a < 3; a++)
            for (S32 b = 0; b < 3; b++) {
                if (s_beside[a][b] < 0) continue;
                T_ND_SCENE *s = Slot(s_beside[a][b], 0);
                if (s) s->Used = s_clock;
                if (s && StillTrue(s)) continue;
                const double dx = (a - 1) * 32768.0 + 16384 - hero->Obj.X, dz = (b - 1) * 32768.0 + 16384 - hero->Obj.Z, d = dx * dx + dz * dz;
                if (d < nearest) { nearest = d; next = s; nextScene = s_beside[a][b]; }
            }
        if (nextScene < 0) break;
        if (!next) next = Slot(nextScene, 1);
        if (!next) { // (can't be read: left out)
            for (S32 a = 0; a < 3; a++) for (S32 b = 0; b < 3; b++) if (s_beside[a][b] == nextScene) s_beside[a][b] = -1;
            continue;
        }
        next->Used = s_clock;
        const S32 again = next->Done;
        WorkOut(next);
        Log_Info("[nextdoor] scene %d, beside %d: %d in sight%s", (int)next->Scene, (int)NumCube, (int)next->NbShown, again ? " (something it asks about has changed)" : "");
        if (!whole && !fresh) break;
    }
}

// Whether the scene Twinsen is in has him already: the same body, as near as makes no difference (a thing over the edge that both have, or
// somebody its own stand-in puts there)
static S32 HereAlready(S32 body, S32 x, S32 y, S32 z) {
    for (S32 i = 1; i < NbObjets && i < MAX_OBJETS; i++) {
        const T_OBJET *o = &ListObjet[i];
        if (o->Obj.Body.Num != body || (o->Flags & (INVISIBLE | SPRITE_3D)) || (o->WorkFlags & OBJ_DEAD)) continue;
        if (abs(o->Obj.X - x) < 600 && abs(o->Obj.Z - z) < 600 && abs(o->Obj.Y - y) < 1500) return 1;
    }
    return 0;
}
// Whether somebody of his kind follows Twinsen about here: he comes along over the edge, and doesn't wait behind it too
static S32 ComesAlong(S32 entity) {
    for (S32 i = 1; i < NbObjets && i < MAX_OBJETS; i++) {
        const T_OBJET *o = &ListObjet[i];
        if (o->IndexFile3D == entity && !(o->Flags & (INVISIBLE | SPRITE_3D)) && !(o->WorkFlags & OBJ_DEAD) && o->Move == MOVE_FOLLOW && o->Info3 == NUM_PERSO) return 1;
    }
    return 0;
}

static S32 s_drawn = 0, s_moving = 0, s_unshown = 0;
void NextDoor_Show(S32 on) { s_unshown = !on; }

void NextDoor_Draw(void) {
    if (!RaceMod_NextDoorOn() || s_unshown || CubeMode != CUBE_EXTERIEUR || NewCube != -1 || s_besideOf != (S32)NumCube) return;
    const U32 clut = PtrTruePal && PtrCLUTFog ? (U32)((PtrTruePal - PtrCLUTFog) >> 8) : (U32)PalLevel;
    const T_OBJET *hero = &ListObjet[NUM_PERSO];
    s_drawn = s_moving = 0;
    for (S32 a = 0; a < 3; a++)
        for (S32 b = 0; b < 3; b++) {
            T_ND_SCENE *s = s_beside[a][b] >= 0 ? Slot(s_beside[a][b], 0) : NULL;
            if (!s || !s->Done) continue;
            for (S32 i = 0; i < s->NbShown; i++) {
                T_ND_SHOWN *p = &s->Shown[i];
                if (p->Ready < 0) continue;
                const S32 x = p->X - CurrentCubeX * 32768, y = p->Y, z = p->Z - CurrentCubeY * 32768;
                const double dx = x - hero->Obj.X, dz = z - hero->Obj.Z, far2 = dx * dx + dz * dz;
                if (far2 > ND_REACH * ND_REACH) continue;
                LongWorldRotatePoint(x, y + 800, z);
                const S32 zr = CameraZr - Z0;
                if (zr < -4000 || zr > ClipZFar + 4000) continue;
                if (zr > 4000 && fabs((double)(X0 - CameraXr)) * LFactorX / zr > ModeDesiredX * 0.5 + 3000.0 * LFactorX / zr) continue;
                if (RaceMod_NextDoorAway(s->Scene, p->Actor, p->Body, p->X, y, p->Z) || HereAlready(p->Body, x, y, z) || ComesAlong(p->Entity)) continue;
                T_OBJ_3D *o = &p->Obj;
                if (!p->Ready) {
                    if (p->Body < 0 || !GivePtrBody(p->Body)) { p->Ready = -1; continue; }
                    if (p->Anim >= 0 && !GivePtrAnim(p->Anim)) p->Anim = -1;
                    ObjectClear(o);
                    o->Body.Num = -1;
                    ObjectInitBody(o, (void *)(uintptr_t)(U32)p->Body);
                    o->Texture = BufferTexture;
                    o->NextTexture = BufferTexture;
                    o->X = x; o->Y = y; o->Z = z; o->Beta = p->Beta;
                    p->Ready = 1;
                    if (p->Anim >= 0) {
                        o->Anim.Num = -1;
                        ObjectInitAnim(o, (void *)(uintptr_t)(U32)p->Anim);
                        o->Status |= FLAG_BODY;
                        if (p->Frame >= 0) { ObjectSetFrame(o, (U32)p->Frame); o->Status |= FLAG_BODY; }
                        else p->Ready = 2;
                    } else
                        memset(o->CurrentFrame, 0, sizeof(o->CurrentFrame));
                }
                if (p->Ready == 2) ObjectSetInterDep(o);
                o->X = x; o->Y = y; o->Z = z; o->Alpha = 0; o->Beta = p->Beta; o->Gamma = 0;
                if (p->Ready == 2) ObjectSetInterFrame(o);
                SetCLUT(PalLevel + 16 * BoundRegleTrois(0, 15, ClipZFar - StartZFog, zr - StartZFog)); // (RACEMOD.CPP FogClut)
                Switch_Fillers(FILL_POLY_FOG_ZBUFFER);
                UnsetClip();
                ObjectDisplay(o);
                SetCLUT(clut);
                s_drawn++;
                SetClip(ScreenXMin, ScreenYMin, ScreenXMax, ScreenYMax);
                if (ClipXMin <= ClipXMax && ClipYMin <= ClipYMax) {
                    BoxMovingAdd(ClipXMin, ClipYMin, ClipXMax, ClipYMax);
                    if (p->Ready == 2 && o->NbFrames > 1 && far2 < ND_NEAR * ND_NEAR) s_moving++;
                }
                UnsetClip();
            }
        }
    // (a frame of the objects alone leaves the background as it was: one of them moving near by, it is drawn whole again in a moment)
    static S32 flipAt = 0;
    if (s_moving && (TimerRefHR - flipAt >= ND_FLIP_MS || TimerRefHR < flipAt)) { flipAt = TimerRefHR; RaceMod_NextDoorFlip(); }
}

/* ---- for the console --------------------------------------------------------------------------------------------------------------- */

S32 NextDoor_Dump(S32 scene, const char *path) {
    ReadHeads();
    if (scene < 0 || scene >= s_nbHeads || !s_heads[scene].Outside) return FALSE;
    T_ND_SCENE *s = Slot(scene, 1);
    if (!s) return FALSE;
    FILE *f = fopen(path, "w");
    if (!f) return FALSE;
    if (Run(s)) {
        OnGround(s);
        CarFerry(s);
        for (S32 n = 1; n < s_nb; n++) {
            const T_ND_ACTOR *a = &s_a[n];
            const char *why = Unseen(a);
            S32 body = a->GenBody == NO_BODY || a->Flags & SPRITE_3D ? -1 : EntityHas(a->Entity, F_BODY, a->GenBody);
            if (body < 0 && a->GenBody != NO_BODY && !(a->Flags & SPRITE_3D)) body = EntityHas(a->Entity, F_BODY, GEN_BODY_NORMAL);
            if (!why && RaceMod_NextDoorAway(scene, n, body, s->CubeX * 32768 + a->X, a->Y, s->CubeZ * 32768 + a->Z)) why = "away";
            fprintf(f, "%d\t%d\t%d\t%d\t%d\t%d\t%d\t%d\t%d\t%u\t%d\t%d\t%d\t%d\t%s\n", (int)n, (int)a->Entity, (int)a->GenBody, (int)body, (int)(U16)a->GenAnim, (int)a->X, (int)a->Y, (int)a->Z,
                    (int)a->Beta, (unsigned)a->Flags, (int)a->Move, (int)a->Going, (int)a->Label, (int)a->Life, why ? why : "");
        }
        s->Done = 0; // (worked out again when it is wanted)
    }
    fclose(f);
    return TRUE;
}

// (the scene he is in, in the same form: what the working out is held against)
S32 NextDoor_DumpHere(const char *path) {
    FILE *f = fopen(path, "w");
    if (!f) return FALSE;
    fprintf(f, "# scene %d\n", (int)NumCube);
    for (S32 n = 1; n < NbObjets; n++) {
        const T_OBJET *o = &ListObjet[n];
        const char *why = o->WorkFlags & OBJ_DEAD ? "dead" : o->Flags & INVISIBLE ? "invisible" : o->Flags & SPRITE_3D ? "sprite" : o->Obj.Body.Num == -1 ? "no body" : o->Obj.Y <= ND_OUT_OF_SIGHT ? "put away" : "";
        fprintf(f, "%d\t%d\t%d\t%d\t%d\t%d\t%d\t%d\t%d\t%u\t%d\t%d\t%d\t%d\t%s\n", (int)n, (int)o->IndexFile3D, (int)o->GenBody, (int)(S16)o->Obj.Body.Num, (int)(U16)o->GenAnim, (int)o->Obj.X, (int)o->Obj.Y,
                (int)o->Obj.Z, (int)o->Obj.Beta, (unsigned)o->Flags, (int)o->Move, 0, (int)o->LabelTrack, (int)o->LifePoint, why);
    }
    fclose(f);
    return TRUE;
}

void NextDoor_Say(void (*print)(const char *line)) {
    char line[200];
    for (S32 b = 0; b < 3; b++)
        for (S32 a = 0; a < 3; a++) {
            if (s_beside[a][b] < 0 || s_besideOf != (S32)NumCube) continue;
            const T_ND_SCENE *s = Slot(s_beside[a][b], 0);
            snprintf(line, sizeof(line), "cube %+d %+d: scene %d, %d in sight", (int)a - 1, (int)b - 1, (int)s_beside[a][b], s ? (int)s->NbShown : -1);
            print(line);
        }
    snprintf(line, sizeof(line), "%d drawn, %d of them moving near by", (int)s_drawn, (int)s_moving);
    print(line);
}
