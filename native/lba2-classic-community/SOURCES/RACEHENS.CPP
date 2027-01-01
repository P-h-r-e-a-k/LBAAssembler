// RACEHENS.CPP -- the Francos' farm's barley field and its ten clockwork hens (LBA Assembler's FarmRoom, the field's scene; the user,
// 2026-12-14: "a mini-game featuring the mechanical chickens ... a field of crops and Twinsen has to destroy all of the mechanical
// chickens, perhaps 10 in order to further the story line, and to prevent the mechanical chickens destroying the crops. When he shoots
// a chicken it should explode and scatter a mixture of cogs and other mechanical parts in the air").
//
// The game folder's HENFIELD.TXT (written by LBA Assembler with the field's scene) says what is where:
//   hen_field=<scene> <quest var> <lent var> <fail cube var> <won cube var> <floor y> <x0> <z0> <x1> <z1> <west x> <east x>
//       the field's scene; the quest's game variable (0 nobody has asked, 1 asked, 2 all ten down, 3 thanked: the round is on while it
//       is under 2, and all ten down sets it 2); the game variable that is 1 while the farm's ball is lent (Twinsen with no magic ball of
//       his own has one for the field, and gives it up as he leaves); the scene variable set 1 when the field is eaten bare (the
//       gardener's script says her line and sets it 2: sown again, the hens wound back up, the round from its start) and the one set 1
//       when the tenth hen is down (her script's line); the floor; the room a part stays in; the headlands at the rows' two ends, where a
//       hen goes from one aisle to the next
//   hen_anims=<walk> <peck> <stand>            the hens' animations (their entity's generics)
//   hen_sounds=<burst> <peck>                  SAMPLES.HQR: a hen's clockwork going off, a peck at the barley (-1 none)
//   hen_part=<model> <rest>                    a part a burst hen throws (OBJFIX.HQR), and how high its middle lies over the floor at rest
//   hen=<actor> <x> <z> <look>                 a hen, where the round starts it, and its body (its entity's generic)
//   hen_patch=<actor> <x0> <z0> <x1> <z1> <full> <pecked> <bare>
//       a patch of barley: its actor, its ground, and its three bodies (its entity's generics) -- standing, pecked over, bare
// The hens never go for Twinsen (the user: "This isn't a world where people hate Twinsen"): each walks the aisles between the rows to a
// patch that still has barley, pecks at it, and the patch is a stage barer; then on to another. They are solid to him, and one he stands
// in the way of waits, then goes elsewhere (HisPlace). His laser pistol's bolt that hits a hen
// (since 2026-12-14 the hunt is the pistol's: RaceHens_Struck) bursts it: the hen gone in a flash and a bang, its clockwork's sound,
// and a shower of its parts thrown up in arcs -- cogs, springs, plates, its key, rivets -- that tumble, bounce on the floor, lie a
// moment, blink and go. All ten down: the quest's variable 2. The
// field bare first: the round again. The round is the visit's: he leaves, or loads a game, and it begins again when he is back.
#include <math.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include "C_EXTERN.H"
#include "COMMON.H"
#include "DIRECTORIES.H"
#include "RACEHENS.H"
#include "RACETX.H"
#include "AMBIANCE.H"
#include "EXTRA.H"
#include "IMPACT.H"
#include "OBJECT.H"
#include "FLOW.H"   // GpuOverlay_Black: the text's shadow
#include <SYSTEM/LOG.H>
#include <SVGA/BOX.H>
#include <SVGA/CLIP.H>
#include <SVGA/DIRTYBOX.H>
#include <SVGA/FONT.H>
#include <SVGA/SCREEN.H>

#ifndef M_PI
#define M_PI 3.14159265358979323846
#endif

#define HENS_MAX 16
#define HENS_MAX_PATCHES 96
#define HENS_MAX_MODELS 16
#define HENS_MAX_PARTS 44
// (a hen's pace along the aisles, units a second; how fast it turns, angle units a second; how long it pecks at a patch for a stage of
// it; how far from a row's edge it stands to peck)
#define HENS_PACE 300.0f
#define HENS_TURN 5000.0f
#define HENS_PECK_MS 9000
#define HENS_PECK_OFF 430.0f
// (a hen stops this far short of Twinsen's box; kept waiting this long, it looks for another patch)
#define HENS_KEEP_OFF 24
#define HENS_WAIT_MS 2200
// (a burst: its parts, their speeds up and out in units a second, the pull on them, what a bounce keeps, how long one lies before it
// blinks and how long it blinks; extras left free for the game's own)
#define HENS_BURST_PARTS 14
#define HENS_UP_MIN 1500.0f
#define HENS_UP_MORE 1700.0f
#define HENS_OUT_MIN 180.0f
#define HENS_OUT_MORE 760.0f
#define HENS_GRAVITY 3400.0f
#define HENS_BOUNCE 0.46f
#define HENS_LIE_MS 1900
#define HENS_BLINK_MS 700
#define HENS_EXTRAS_FREE 4
// (the display's colours: the race HUD's gold and red)
#define HENS_GOLD (6 * 16 + 13)
#define HENS_RED (4 * 16 + 10)
#define HENS_SHOW_MS 3500

enum { HEN_GONE, HEN_CHOOSE, HEN_WALK, HEN_PECK };

typedef struct {
    S32 Actor, StartX, StartZ, Look;
    S32 Mode, Target, Leg, NbLegs, Until, Anim, Struck, Waits, Shy;
    float X, Z, Beta, LegX[3], LegZ[3], FaceBeta;
} T_HEN;
typedef struct { S32 Actor, X0, Z0, X1, Z1, Gen[3], State, Claimed; } T_HEN_PATCH;
typedef struct {
    S32 Extra, Model, Born, RestAt, Bounces;
    float X, Y, Z, VX, VY, VZ, Alpha, Beta, SpinA, SpinB, Rest;
} T_HEN_PART;

static struct {
    S32 Scene, QuestVar, LentVar, FailCube, WonCube, FloorY, X0, Z0, X1, Z1, WestX, EastX;
    S32 AnimWalk, AnimPeck, AnimStand, SampleBurst, SamplePeck;
} s_field = { -1 };
static T_HEN s_hen[HENS_MAX];
static T_HEN_PATCH s_patch[HENS_MAX_PATCHES];
static S32 s_model[HENS_MAX_MODELS], s_modelRest[HENS_MAX_MODELS];
static T_HEN_PART s_part[HENS_MAX_PARTS];
static S32 s_nbHens = 0, s_nbPatches = 0, s_nbModels = 0, s_fileTried = 0;
// (the visit: the scene the round was set up in, the round on, hens down, when the last went down, when the field was eaten bare)
static S32 s_inScene = -1, s_roundOn = 0, s_down = 0, s_wonAt = 0, s_failed = 0, s_lastFrame = 0, s_gaveBall = 0;
static U32 s_seed = 0x2f6e2b1u;

extern void InitHitExtraPof(S32 x, S32 y, S32 z, S32 hitforce);   // (OBJECT.CPP: the star over what is hit)

static float Rnd01(void) {
    s_seed = s_seed * 1664525u + 1013904223u;
    return (float)((s_seed >> 8) & 0xffff) / 65536.0f;
}

static void HensFile(void) {
    if (s_fileTried) return;
    s_fileTried = 1;
    char path[ADELINE_MAX_PATH], line[256];
    GetResPath(path, ADELINE_MAX_PATH, "HENFIELD.TXT");
    FILE *f = fopen(path, "r");
    if (!f) return;
    s_field.AnimWalk = 1; s_field.AnimPeck = 0; s_field.AnimStand = 0; s_field.SampleBurst = -1; s_field.SamplePeck = -1;
    while (fgets(line, sizeof(line), f)) {
        int a[12];
        if (!strncmp(line, "hen_field=", 10)) {
            if (sscanf(line + 10, "%d %d %d %d %d %d %d %d %d %d %d %d", &a[0], &a[1], &a[2], &a[3], &a[4], &a[5], &a[6], &a[7], &a[8], &a[9], &a[10], &a[11]) == 12 &&
                a[1] >= 0 && a[1] < MAX_VARS_GAME && a[2] >= 0 && a[2] < MAX_VARS_GAME && a[3] >= 0 && a[3] < MAX_VARS_CUBE && a[4] >= 0 && a[4] < MAX_VARS_CUBE) {
                s_field.Scene = a[0]; s_field.QuestVar = a[1]; s_field.LentVar = a[2]; s_field.FailCube = a[3]; s_field.WonCube = a[4]; s_field.FloorY = a[5];
                s_field.X0 = a[6]; s_field.Z0 = a[7]; s_field.X1 = a[8]; s_field.Z1 = a[9]; s_field.WestX = a[10]; s_field.EastX = a[11];
            }
        } else if (!strncmp(line, "hen_anims=", 10)) {
            if (sscanf(line + 10, "%d %d %d", &a[0], &a[1], &a[2]) == 3) { s_field.AnimWalk = a[0]; s_field.AnimPeck = a[1]; s_field.AnimStand = a[2]; }
        } else if (!strncmp(line, "hen_sounds=", 11)) {
            if (sscanf(line + 11, "%d %d", &a[0], &a[1]) == 2) { s_field.SampleBurst = a[0]; s_field.SamplePeck = a[1]; }
        } else if (!strncmp(line, "hen_part=", 9)) {
            if (s_nbModels < HENS_MAX_MODELS && sscanf(line + 9, "%d %d", &a[0], &a[1]) == 2 && a[0] >= 0) { s_model[s_nbModels] = a[0]; s_modelRest[s_nbModels++] = a[1]; }
        } else if (!strncmp(line, "hen_patch=", 10)) {
            if (s_nbPatches < HENS_MAX_PATCHES && sscanf(line + 10, "%d %d %d %d %d %d %d %d", &a[0], &a[1], &a[2], &a[3], &a[4], &a[5], &a[6], &a[7]) == 8 && a[0] > 0) {
                T_HEN_PATCH *p = &s_patch[s_nbPatches++];
                memset(p, 0, sizeof(*p));
                p->Actor = a[0]; p->X0 = a[1]; p->Z0 = a[2]; p->X1 = a[3]; p->Z1 = a[4]; p->Gen[0] = a[5]; p->Gen[1] = a[6]; p->Gen[2] = a[7];
                p->Claimed = -1;
            }
        } else if (!strncmp(line, "hen=", 4)) {
            if (s_nbHens < HENS_MAX && sscanf(line + 4, "%d %d %d %d", &a[0], &a[1], &a[2], &a[3]) == 4 && a[0] > 0) {
                T_HEN *h = &s_hen[s_nbHens++];
                memset(h, 0, sizeof(*h));
                h->Actor = a[0]; h->StartX = a[1]; h->StartZ = a[2]; h->Look = a[3];
            }
        }
    }
    fclose(f);
    if (s_field.Scene < 0 || !s_nbHens) { s_field.Scene = -1; return; }
    for (int i = 0; i < HENS_MAX_PARTS; i++) s_part[i].Extra = -1;
    Log_Info("[hens] HENFIELD.TXT: scene %d, %d hens, %d patches of barley, %d parts' models; the quest's variable %d, the lent ball's %d",
             (int)s_field.Scene, (int)s_nbHens, (int)s_nbPatches, (int)s_nbModels, (int)s_field.QuestVar, (int)s_field.LentVar);
}

static int ActorOk(S32 n) { return n > 0 && n < (S32)NbObjets; }

static void HenAnim(T_HEN *h, S32 anim) {
    if (h->Anim == anim || !ActorOk(h->Actor)) return;
    h->Anim = anim;
    InitAnim((U16)anim, ANIM_REPEAT, (U8)h->Actor);
}

static void PatchBody(T_HEN_PATCH *p) {
    if (ActorOk(p->Actor)) InitBody((U8)p->Gen[p->State], (U8)p->Actor);
}

// The barley left, 0-100: every patch two stages from standing to bare
static S32 BarleyLeft(void) {
    if (!s_nbPatches) return 100;
    int left = 0;
    for (int i = 0; i < s_nbPatches; i++) left += 2 - s_patch[i].State;
    return (left * 100 + s_nbPatches) / (2 * s_nbPatches);
}

// Which aisle a z is in: the rows north of it, counted (a row's patches share its z)
static int AisleOf(float z) {
    int rows = 0;
    for (int i = 0; i < s_nbPatches; i++) {
        if ((float)s_patch[i].Z1 >= z) continue;
        int seen = 0;
        for (int j = 0; j < i; j++) if (s_patch[j].Z0 == s_patch[i].Z0) { seen = 1; break; }
        rows += !seen;
    }
    return rows;
}

// The round from its start: the barley standing, the hens wound up on their spots (`on`), or put away
static void RoundStart(int on) {
    for (int i = 0; i < s_nbPatches; i++) { s_patch[i].State = 0; s_patch[i].Claimed = -1; PatchBody(&s_patch[i]); }
    for (int i = 0; i < s_nbHens; i++) {
        T_HEN *h = &s_hen[i];
        if (!ActorOk(h->Actor)) { h->Mode = HEN_GONE; continue; }
        T_OBJET *o = &ListObjet[h->Actor];
        h->X = (float)h->StartX; h->Z = (float)h->StartZ; h->Target = -1; h->Anim = -1; h->Struck = 0; h->Waits = 0; h->Shy = 0;
        o->HitBy = 255;
        if (on) {
            h->Mode = HEN_CHOOSE; h->Until = TimerRefHR + (S32)(Rnd01() * 900);
            h->Beta = (float)o->Obj.Beta;
            InitBody((U8)h->Look, (U8)h->Actor);
            if (o->LifePoint <= 0) o->LifePoint = 50;
            o->Obj.X = h->StartX; o->Obj.Y = s_field.FloorY; o->Obj.Z = h->StartZ;
            HenAnim(h, s_field.AnimStand);
        } else {
            h->Mode = HEN_GONE;
            InitBody(NO_BODY, (U8)h->Actor);
        }
    }
    s_down = 0; s_wonAt = 0; s_failed = 0; s_roundOn = on;
    Log_Info("[hens] the round %s: %d hens, %d patches", on ? "starts" : "is over (the hens put away)", (int)s_nbHens, (int)s_nbPatches);
}

// A hen's next patch: one with barley left that no other hen is at, the nearer the likelier (a way round a row's end counted long)
static void Choose(T_HEN *h, int self) {
    int best[4] = { -1, -1, -1, -1 };
    float bestD[4] = { 1e12f, 1e12f, 1e12f, 1e12f };
    const int aisle = AisleOf(h->Z);
    // (kept waiting by Twinsen: away from him along the aisle, 1 east, -1 west)
    const float away = !h->Shy ? 0.0f : (float)ListObjet[NUM_PERSO].Obj.X < h->X ? 1.0f : -1.0f;
    h->Shy = 0;
    for (int i = 0; i < s_nbPatches; i++) {
        const T_HEN_PATCH *p = &s_patch[i];
        if (p->State >= 2 || (p->Claimed >= 0 && p->Claimed != self)) continue;
        const float mx = (p->X0 + p->X1) * 0.5f, mz = (p->Z0 + p->Z1) * 0.5f;
        float d = fabsf(mx - h->X) + fabsf(mz - h->Z) * 2.5f;
        // (a row away: round its end)
        const int north = AisleOf((float)p->Z0 - 1), south = north + 1;
        if (aisle != north && aisle != south) d += 2500;
        else if ((mx - h->X) * away < 0) d += 9000;
        d *= 0.6f + Rnd01() * 0.8f;
        for (int k = 0; k < 4; k++)
            if (d < bestD[k]) {
                for (int j = 3; j > k; j--) { best[j] = best[j - 1]; bestD[j] = bestD[j - 1]; }
                best[k] = i; bestD[k] = d;
                break;
            }
    }
    if (best[0] < 0) { h->Target = -1; h->Until = TimerRefHR + 1500; HenAnim(h, s_field.AnimStand); return; }
    const int pick = best[0];
    T_HEN_PATCH *p = &s_patch[pick];
    if (h->Target >= 0 && h->Target < s_nbPatches && s_patch[h->Target].Claimed == self) s_patch[h->Target].Claimed = -1;
    p->Claimed = self; h->Target = pick;
    // the side of the row to peck from: its south, the camera's side, where a hen is seen whole (north of a row its barley hides all
    // but her comb) -- unless she is in the aisle north of it already, one time in four; the spot along it
    const float northZ = (float)p->Z0 - HENS_PECK_OFF, southZ = (float)p->Z1 + HENS_PECK_OFF;
    const int fromNorth = AisleOf(h->Z) == AisleOf(northZ) && Rnd01() < 0.25f;
    const float goalZ = fromNorth ? northZ : southZ, goalX = (float)p->X0 + 180 + Rnd01() * (float)(p->X1 - p->X0 - 360);
    h->FaceBeta = fromNorth ? 0.0f : 2048.0f;
    h->NbLegs = 0; h->Leg = 0;
    if (AisleOf(goalZ) != AisleOf(h->Z)) {
        // (another aisle: out to the nearer headland, along it, back in)
        const float viaWest = fabsf(h->X - (float)s_field.WestX) + fabsf(goalX - (float)s_field.WestX);
        const float viaEast = fabsf(h->X - (float)s_field.EastX) + fabsf(goalX - (float)s_field.EastX);
        const float endX = (float)((away != 0 ? away < 0 : viaWest <= viaEast) ? s_field.WestX : s_field.EastX) + (Rnd01() - 0.5f) * 300;
        h->LegX[h->NbLegs] = endX; h->LegZ[h->NbLegs++] = h->Z;
        h->LegX[h->NbLegs] = endX; h->LegZ[h->NbLegs++] = goalZ;
    }
    h->LegX[h->NbLegs] = goalX; h->LegZ[h->NbLegs++] = goalZ;
    h->Mode = HEN_WALK;
    HenAnim(h, s_field.AnimWalk);
}

static float TurnTo(float beta, float want, float most) {
    float d = fmodf(want - beta, 4096.0f);
    if (d > 2048) d -= 4096;
    if (d < -2048) d += 4096;
    if (d > most) d = most;
    if (d < -most) d = -most;
    beta = fmodf(beta + d, 4096.0f);
    return beta < 0 ? beta + 4096 : beta;
}

// A hen hit: gone in a flash and a bang, its parts thrown up
static void Burst(T_HEN *h, int self) {
    T_OBJET *o = &ListObjet[h->Actor];
    const S32 x = o->Obj.X, y = o->Obj.Y, z = o->Obj.Z, now = TimerRefHR;
    if (h->Target >= 0 && h->Target < s_nbPatches && s_patch[h->Target].Claimed == self) s_patch[h->Target].Claimed = -1;
    h->Mode = HEN_GONE; h->Target = -1; h->Struck = 0;
    InitBody(NO_BODY, (U8)h->Actor);
    o->HitBy = 255;
    // the bang: the game's own small explosion (the clockwork penguin's: its flash, its smoke, its sound -- Twinsen's own, so it never
    // hurts him; a hen beside it goes up with it), the hit's star over it, and its clockwork running down
    DoImpact(IMPACT_PINGOUIN, x, y + 400, z, NUM_PERSO);
    InitHitExtraPof(x, y + 850, z, 30);
    if (s_field.SampleBurst >= 0) HQ_3D_MixSample(s_field.SampleBurst, 0x1000 + 0x500, 0, 1, x, y, z);
    int freeExtras = 0;
    for (int i = 0; i < MAX_EXTRAS; i++) freeExtras += ListExtra[i].Sprite == -1;
    // (the list short for this shower -- another hen's parts still about: the oldest of those go, to make room)
    while (freeExtras < HENS_BURST_PARTS + HENS_EXTRAS_FREE) {
        int oldest = -1;
        for (int i = 0; i < HENS_MAX_PARTS; i++)
            if (s_part[i].Extra >= 0 && (oldest < 0 || s_part[i].Born < s_part[oldest].Born)) oldest = i;
        if (oldest < 0) break;
        T_EXTRA *old = &ListExtra[s_part[oldest].Extra];
        if (old->Sprite == (S16)(3 + 32768) && old->Body == (S16)s_part[oldest].Model && (old->Flags & EXTRA_TIME_OUT) && !(old->Flags & EXTRA_FLY)) { old->Sprite = -1; freeExtras++; }
        s_part[oldest].Extra = -1;
    }
    int thrown = 0;
    for (int k = 0; k < HENS_BURST_PARTS && s_nbModels > 0 && freeExtras - thrown > HENS_EXTRAS_FREE; k++) {
        T_HEN_PART *p = NULL;
        for (int i = 0; i < HENS_MAX_PARTS; i++) if (s_part[i].Extra < 0) { p = &s_part[i]; break; }
        if (!p) break;
        // (each burst the same mixture, its models in the file's order: cogs, springs, plates, the key, rivets)
        const int m = k % s_nbModels;
        const float out = HENS_OUT_MIN + Rnd01() * HENS_OUT_MORE, way = (float)(Rnd01() * 2.0 * M_PI);
        p->X = (float)x + cosf(way) * 40; p->Y = (float)y + 350 + Rnd01() * 450; p->Z = (float)z + sinf(way) * 40;
        p->VX = cosf(way) * out; p->VZ = sinf(way) * out; p->VY = HENS_UP_MIN + Rnd01() * HENS_UP_MORE;
        p->Alpha = Rnd01() * 4096; p->Beta = Rnd01() * 4096;
        p->SpinA = (Rnd01() < 0.5f ? -1 : 1) * (2600 + Rnd01() * 5200); p->SpinB = (Rnd01() - 0.5f) * 5000;
        p->Model = s_model[m]; p->Rest = (float)s_modelRest[m]; p->Born = now; p->RestAt = 0; p->Bounces = 0;
        const S32 e = ThrowExtraObj(255, (S32)p->X, (S32)p->Y, (S32)p->Z, p->Model, 0, 0, 0, -1, 0, 0);
        if (e < 0) break;
        // (ours to move: no flight, no hit, no end of the game's -- only its own time out, should the round forget it)
        T_EXTRA *ex = &ListExtra[e];
        ex->Flags = EXTRA_TIME_OUT | EXTRA_NO_SHADOW;
        ex->Timer = now; ex->TimeOut = 9000; ex->HitForce = 0;
        ex->Scale = (S32)p->Alpha & 4095; ex->Beta = (S16)((S32)p->Beta & 4095);
        p->Extra = e;
        thrown++;
    }
    s_down++;
    Log_Info("[hens] hen %d (actor %d) burst at %d %d %d: %d parts thrown; %d of %d down", self, (int)h->Actor, (int)x, (int)y, (int)z, thrown, (int)s_down, (int)s_nbHens);
}

// The parts in the air and on the floor, a frame
static void Parts(float dt, S32 now) {
    for (int i = 0; i < HENS_MAX_PARTS; i++) {
        T_HEN_PART *p = &s_part[i];
        if (p->Extra < 0) continue;
        T_EXTRA *ex = &ListExtra[p->Extra];
        // (the slot's no longer ours: timed out, or the scene's extras cleared)
        if (ex->Sprite != (S16)(3 + 32768) || ex->Body != (S16)p->Model || !(ex->Flags & EXTRA_TIME_OUT) || (ex->Flags & EXTRA_FLY)) { p->Extra = -1; continue; }
        const float floorY = (float)s_field.FloorY + p->Rest;
        if (!p->RestAt) {
            p->VY -= HENS_GRAVITY * dt;
            p->X += p->VX * dt; p->Y += p->VY * dt; p->Z += p->VZ * dt;
            p->Alpha += p->SpinA * dt; p->Beta += p->SpinB * dt;
            // the room's sides: back off them
            if (p->X < (float)s_field.X0) { p->X = (float)s_field.X0; p->VX = fabsf(p->VX) * 0.5f; }
            if (p->X > (float)s_field.X1) { p->X = (float)s_field.X1; p->VX = -fabsf(p->VX) * 0.5f; }
            if (p->Z < (float)s_field.Z0) { p->Z = (float)s_field.Z0; p->VZ = fabsf(p->VZ) * 0.5f; }
            if (p->Z > (float)s_field.Z1) { p->Z = (float)s_field.Z1; p->VZ = -fabsf(p->VZ) * 0.5f; }
            if (p->Y <= floorY && p->VY < 0) {
                p->Y = floorY;
                p->Bounces++;
                if (p->VY > -420 || p->Bounces >= 4) {
                    // (lying: flat on the floor, as it turned)
                    p->RestAt = now; p->VX = p->VY = p->VZ = 0; p->Alpha = 0;
                } else {
                    p->VY = -p->VY * HENS_BOUNCE; p->VX *= 0.62f; p->VZ *= 0.62f; p->SpinA *= 0.55f; p->SpinB *= 0.6f;
                    if (p->Bounces == 1) HQ_3D_MixSample(SAMPLE_BONUS, 0x1000 + 0x900 + (S32)(Rnd01() * 0x600), 0, 1, (S32)p->X, (S32)p->Y, (S32)p->Z);
                }
            }
        } else if (now - p->RestAt > HENS_LIE_MS + HENS_BLINK_MS) {
            ex->Sprite = -1; p->Extra = -1;
            continue;
        } else if (now - p->RestAt > HENS_LIE_MS) ex->Flags |= EXTRA_CLIGNOTE;
        ex->PosX = (S32)p->X; ex->PosY = (S32)p->Y; ex->PosZ = (S32)p->Z;
        ex->Scale = (S32)p->Alpha & 4095; ex->Beta = (S16)((S32)p->Beta & 4095);
    }
}

// How far into Twinsen's place a hen's box would be at (x, z), HENS_KEEP_OFF round it (0: clear of him). A hen moves itself, so the
// engine's own collision, which stops him at a hen, never stops a hen at him
static float HisPlace(const T_OBJET *o, float x, float z) {
    const T_OBJET *t = &ListObjet[NUM_PERSO];
    if (t->Obj.Body.Num == -1 || t->LifePoint <= 0) return 0;
    if (s_field.FloorY + o->YMin >= t->Obj.Y + t->YMax || s_field.FloorY + o->YMax <= t->Obj.Y + t->YMin) return 0;
    const float dx = fminf(x + o->XMax - (t->Obj.X + t->XMin), t->Obj.X + t->XMax - (x + o->XMin)) + HENS_KEEP_OFF;
    const float dz = fminf(z + o->ZMax - (t->Obj.Z + t->ZMin), t->Obj.Z + t->ZMax - (z + o->ZMin)) + HENS_KEEP_OFF;
    return fmaxf(0.0f, fminf(dx, dz));
}

static void HenFrame(T_HEN *h, int self, float dt, S32 now) {
    if (h->Mode == HEN_GONE || !ActorOk(h->Actor)) return;
    T_OBJET *o = &ListObjet[h->Actor];
    // hit (his laser pistol's bolt -- or, with no pistol that fires, anything of his: HitObj says so, RaceHens_Struck): it bursts
    if (h->Struck || o->LifePoint <= 0) { Burst(h, self); return; }
    switch (h->Mode) {
    case HEN_CHOOSE:
        if (now >= h->Until) Choose(h, self);
        break;
    case HEN_WALK: {
        float left = HENS_PACE * dt;
        const float wasX = h->X, wasZ = h->Z;
        const S32 wasLeg = h->Leg;
        while (left > 0 && h->Leg < h->NbLegs) {
            const float dx = h->LegX[h->Leg] - h->X, dz = h->LegZ[h->Leg] - h->Z, d = sqrtf(dx * dx + dz * dz);
            if (d <= left) { h->X = h->LegX[h->Leg]; h->Z = h->LegZ[h->Leg]; left -= d; h->Leg++; continue; }
            h->X += dx / d * left; h->Z += dz / d * left;
            h->Beta = TurnTo(h->Beta, (float)(atan2((double)dx, (double)dz) * (4096.0 / (2.0 * M_PI))), HENS_TURN * dt);
            left = 0;
        }
        // he is in its way: it stands where it is till he is gone, or goes to another patch (beside him, along his side, is no matter)
        if (HisPlace(o, h->X, h->Z) > HisPlace(o, wasX, wasZ)) {
            h->X = wasX; h->Z = wasZ; h->Leg = wasLeg;
            HenAnim(h, s_field.AnimStand);
            if (!h->Waits) h->Waits = now ? now : 1;
            else if (now - h->Waits > HENS_WAIT_MS) { h->Waits = 0; h->Shy = 1; h->Mode = HEN_CHOOSE; h->Until = now; }
            break;
        }
        if (h->Waits) { h->Waits = 0; HenAnim(h, s_field.AnimWalk); }
        if (h->Leg >= h->NbLegs) {
            // (there: if another got its barley first, on to the next)
            if (h->Target < 0 || s_patch[h->Target].State >= 2) { h->Mode = HEN_CHOOSE; h->Until = now; break; }
            h->Mode = HEN_PECK; h->Until = now + HENS_PECK_MS;
            HenAnim(h, s_field.AnimPeck);
        }
        break;
    }
    case HEN_PECK:
        h->Beta = TurnTo(h->Beta, h->FaceBeta, HENS_TURN * dt);
        if (now >= h->Until) {
            if (h->Target >= 0 && s_patch[h->Target].State < 2) {
                T_HEN_PATCH *p = &s_patch[h->Target];
                p->State++;
                PatchBody(p);
                if (s_field.SamplePeck >= 0) HQ_3D_MixSample(s_field.SamplePeck, 0x1000 + (S32)(Rnd01() * 0x300), 0, 1, (S32)h->X, s_field.FloorY, (S32)h->Z);
                // (straw off the stalks: a small pale puff at the row's edge)
                InitExtraPof((S32)h->X, s_field.FloorY + 150, (S32)(h->Z + (h->FaceBeta < 1024 ? 200 : -200)), 1, 0, 0, 0, 0, 180, 620, 220, 0, 220);
            }
            h->Mode = HEN_CHOOSE; h->Until = now + 1200 + (S32)(Rnd01() * 2200);
            HenAnim(h, s_field.AnimStand);
        }
        break;
    }
    o->Obj.X = (S32)floorf(h->X + 0.5f); o->Obj.Z = (S32)floorf(h->Z + 0.5f); o->Obj.Y = s_field.FloorY;
    o->Obj.Beta = (S32)h->Beta & 4095;
}

static int s_pistolOut = 0;   // (the pistol put in his hand this visit)
void RaceHens_Loaded(void) { s_inScene = -1; }
S32 RaceHens_Has(S32 scene) {
    HensFile();
    return s_field.Scene >= 0 && s_field.Scene == scene;
}

void RaceHens_Frame(void) {
    HensFile();
    if (s_field.Scene < 0) return;
    const S32 now = TimerRefHR;
    float dt = (now - s_lastFrame) / 1000.0f;
    s_lastFrame = now;
    if (dt < 0) dt = 0;
    if (dt > 0.1f) dt = 0.1f;
    S16 *quest = &ListVarGame[s_field.QuestVar], *lent = &ListVarGame[s_field.LentVar];
    if ((S32)NumCube != s_field.Scene || CubeMode != CUBE_INTERIEUR || NewCube != -1) {
        // (out of the field: the farm's ball given up at the door -- his own, if he has one, was never lent)
        if (NewCube == -1 && (S32)NumCube != s_field.Scene && *lent == 1) {
            *lent = 0;
            ListVarGame[FLAG_BALLE_MAGIQUE] = 0;
            Log_Info("[hens] out of the field: the farm's ball given back");
        }
        if ((S32)NumCube != s_field.Scene) { s_inScene = -1; s_roundOn = 0; }
        return;
    }
    if (s_inScene != (S32)NumCube) {
        // in (or a game loaded here): the round from its start while the hens are loose
        s_inScene = (S32)NumCube;
        for (int i = 0; i < HENS_MAX_PARTS; i++) s_part[i].Extra = -1;
        s_seed ^= (U32)now * 2654435761u;
        ListVarCube[s_field.FailCube] = 0; ListVarCube[s_field.WonCube] = 0;
        RoundStart(*quest < 2);
        s_pistolOut = 0;
    }
    // (no ball of his own: the farm's, for the field -- the gardener's script says so, by the lent ball's variable)
    // (since 2026-12-14 the hunt is the laser pistol's -- the field's gate is shut to him till it fires, FarmRoom.Pistol.cs: with a pistol
    // that fires nothing is lent, and it is in his hand as the round starts)
    const int pistol = ListVarGame[FLAG_PISTOLASER] && TabInv[FLAG_PISTOLASER].IdObj3D == 2;
    if (s_roundOn && pistol && !s_pistolOut) {
        s_pistolOut = 1; Weapon = FLAG_PISTOLASER;
        Log_Info("[hens] the laser pistol in Twinsen's hand for the round");
    }
    if (s_roundOn && !pistol && ListVarGame[FLAG_BALLE_MAGIQUE] == 0 && *lent == 0) {
        ListVarGame[FLAG_BALLE_MAGIQUE] = 1; *lent = 1; Weapon = FLAG_BALLE_MAGIQUE;
        Log_Info("[hens] Twinsen has no magic ball: the farm's lent for the field");
    }
    Parts(dt, now);
    if (!s_roundOn) return;
    // the gardener has said the field is bare and sown it again (her script: the fail variable 2): the round from its start
    if (s_failed) {
        if (ListVarCube[s_field.FailCube] == 2) { ListVarCube[s_field.FailCube] = 0; RoundStart(1); }
        return;
    }
    for (int i = 0; i < s_nbHens; i++) HenFrame(&s_hen[i], i, dt, now);
    if (s_down >= s_nbHens) {
        // all down: the quest's variable, the gardener's word, the barley that is left stays as it is
        if (*quest < 2) *quest = 2;
        ListVarCube[s_field.WonCube] = 1;
        s_roundOn = 0; s_wonAt = now ? now : 1;
        HQ_MixSample(SAMPLE_BONUS_TROUVE, 0x1000, 0, 1, 64, 127);
        Log_Info("[hens] all %d hens down: game variable %d at %d; %d%% of the barley left", (int)s_nbHens, (int)s_field.QuestVar, (int)*quest, (int)BarleyLeft());
        return;
    }
    if (s_nbPatches && BarleyLeft() == 0) {
        int bare = 1;
        for (int i = 0; i < s_nbPatches; i++) bare &= s_patch[i].State >= 2;
        if (bare) {
            s_failed = 1;
            ListVarCube[s_field.FailCube] = 1;
            for (int i = 0; i < s_nbHens; i++) if (s_hen[i].Mode != HEN_GONE) HenAnim(&s_hen[i], s_field.AnimStand);
            Log_Info("[hens] the field eaten bare with %d of %d hens down: the round again once the gardener has sown it", (int)s_down, (int)s_nbHens);
        }
    }
}

// HitObj's: `numobj` hit -- a hen of the round's, loose: it bursts on the round's next frame, and the hit is done with (TRUE). The
// actor's own HitBy is no use to the round: the engine clears it after the actor's script, every frame.
// The hunt is the laser pistol's once it fires (the user, 2026-12-14: "Let's require the laser pistol for the chicken hunt"; the farm's
// manager, giving it: "A ball only bounces off their brass: it takes a laser bolt to stop a clockwork hen"): with the pistol whole only
// a thrown thing's hit (EXTRA.CPP, RaceMod_ExtraHit) with the pistol in his hand -- its bolt -- bursts a hen; his magic ball bounces off
// it, a kick does nothing, and the hit is done with all the same. Without a pistol that fires (a round he came into some other way)
// anything of his still does, as before.
S32 RaceHens_Struck(S32 numobj) {
    if (s_field.Scene < 0 || (S32)NumCube != s_field.Scene || s_inScene != (S32)NumCube) return FALSE;
    const int pistol = ListVarGame[FLAG_PISTOLASER] && TabInv[FLAG_PISTOLASER].IdObj3D == 2;
    for (int i = 0; i < s_nbHens; i++)
        if (s_hen[i].Actor == numobj) {
            if (pistol && !(RaceMod_ExtraHit && Weapon == FLAG_PISTOLASER)) {
                Log_Info("[hens] hen %d hit by something not the laser pistol's bolt: it shrugs it off", i);
                return TRUE;
            }
            if (s_hen[i].Mode != HEN_GONE && s_roundOn && !s_failed) s_hen[i].Struck = 1;
            return TRUE;
        }
    return FALSE;
}

// A hen of the round's still loose: one his bolt bursts (free aim's crosshair is red on it -- RACEAIM.CPP)
S32 RaceHens_Loose(S32 numobj) {
    if (s_field.Scene < 0 || (S32)NumCube != s_field.Scene || s_inScene != (S32)NumCube || !s_roundOn || s_failed) return FALSE;
    for (int i = 0; i < s_nbHens; i++) if (s_hen[i].Actor == numobj) return s_hen[i].Mode != HEN_GONE;
    return FALSE;
}

S32 RaceHens_FliesThrough(S32 numobj) {
    if (s_field.Scene < 0 || (S32)NumCube != s_field.Scene) return FALSE;
    for (int i = 0; i < s_nbPatches; i++) if (s_patch[i].Actor == numobj) return TRUE;
    return FALSE;
}

static void HensText(S32 x, S32 y, const char *text, int align, S32 colour) {
    if (RaceMod_UnderBox(y, y + 38)) return;   // (not over what someone says)
    const S32 w = SizeFont((char *)text), x0 = align > 0 ? x - w : align == 0 ? x - w / 2 : x;
    ColorFont(GpuOverlay_Black());
    Font(x0 + 2, y + 2, (char *)text);
    ColorFont(colour);
    Font(x0, y, (char *)text);
    BoxMovingAdd(x0 - 4, y - 4, x0 + w + 6, y + 38);
}

void RaceHens_Draw(void) {
    if (s_field.Scene < 0 || !LbaFont || s_inScene != (S32)NumCube || (S32)NumCube != s_field.Scene || CubeMode != CUBE_INTERIEUR) return;
    const S32 now = TimerRefHR, width = (S32)ModeDesiredX, height = (S32)ModeDesiredY;
    const int won = s_wonAt && now - s_wonAt < HENS_SHOW_MS;
    if (!s_roundOn && !won) return;
    void *font = PtrFont;
    const S32 leave = InterLeave, space = InterSpace;
    SetFont(LbaFont, 2, 8);
    MemoClipWindow();
    UnsetClipWindow();
    char line[120];
    snprintf(line, sizeof(line), RaceTxCp("Hens: %d/%d"), (int)s_down, (int)s_nbHens);
    HensText(16, 12, line, -1, won ? HENS_GOLD : LBAWHITE);
    const S32 left = BarleyLeft();
    snprintf(line, sizeof(line), RaceTxCp("Barley: %d%%"), (int)left);
    HensText(width - 16, 12, line, 1, left <= 25 ? HENS_RED : LBAWHITE);
    if (won) HensText(width / 2, height / 3, RaceTxCp("All the hens stopped!"), 0, HENS_GOLD);
    else if (s_failed) HensText(width / 2, height / 3, RaceTxCp("The field is bare!"), 0, HENS_RED);
    RestoreClipWindow();
    PtrFont = font;
    InterLeave = leave;
    InterSpace = space;
}

void RaceHens_Test(S32 what) {
    HensFile();
    if (s_field.Scene < 0) { Log_Info("[hens] no HENFIELD.TXT"); return; }
    if (what == 0 || s_inScene != (S32)NumCube) {
        Log_Info("[hens] state: scene %d (the field %d), round %s, %d of %d down, barley %d%%, failed %d, quest %d, lent %d", (int)NumCube, (int)s_field.Scene,
                 s_roundOn ? "on" : "off", (int)s_down, (int)s_nbHens, (int)BarleyLeft(), (int)s_failed, (int)ListVarGame[s_field.QuestVar], (int)ListVarGame[s_field.LentVar]);
        for (int i = 0; i < s_nbHens && what == 0; i++)
            Log_Info("[hens]   hen %d actor %d mode %d at %.0f %.0f target %d", i, (int)s_hen[i].Actor, (int)s_hen[i].Mode, s_hen[i].X, s_hen[i].Z, (int)s_hen[i].Target);
        return;
    }
    if (what == 1 || what == 2) {
        const T_OBJET *hero = &ListObjet[NUM_PERSO];
        int best = -1;
        float bestD = 1e12f;
        for (int i = 0; i < s_nbHens; i++) {
            if (s_hen[i].Mode == HEN_GONE || !ActorOk(s_hen[i].Actor)) continue;
            if (what == 2) { HitObj(NUM_PERSO, (U8)s_hen[i].Actor, 1, -1); continue; }
            const float dx = s_hen[i].X - hero->Obj.X, dz = s_hen[i].Z - hero->Obj.Z, d = dx * dx + dz * dz;
            if (d < bestD) { bestD = d; best = i; }
        }
        if (best >= 0) HitObj(NUM_PERSO, (U8)s_hen[best].Actor, 1, -1);
    } else if (what == 3) {
        for (int i = 0; i < s_nbPatches; i++) { s_patch[i].State = 2; PatchBody(&s_patch[i]); }
    }
}
