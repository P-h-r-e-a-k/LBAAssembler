// TALKTEST.CPP -- the console's `talktest`: does every character of a scene answer Twinsen's Action? (2026-12-26, the user: "Do a full game
// sweep for any NPCs that don't have dialogue"). A test, off unless its command is given; nothing of the game's own calls into it.
//
//   talktest <scene>[:<actor>,<actor>...] ...    those scenes in turn, in the story state the run is in (a save loaded, `vargame` set)
//   talktest @<file>                             the same, read from a file
//   environment LBA2_TALKTEST_HARD=1             the second look, at those that said nothing: from the script's own zones near the actor as well (a counter's), more
//                                                places, walking up to it until he touches it, and more time for the answer
//   environment LBA2_TALKTEST_ENTITIES=<file>    the entities to try (numbers, or entity:body, any white space between); without it every actor with a body
//
// Each scene is started afresh for each actor tried, with the game variables as they were when the scene's own arrival was over. Twinsen is
// put beside the actor -- before it first, then round it, nearer and further, wherever CheckValidObjPos lets him stand on a floor about the
// actor's own -- facing it, in sporty behaviour, let land, and Action pressed. Any line that comes (every dialogue: MESSAGE.CPP Dial, and a
// question's: GERELIFE.CPP) is an answer; then Action is pressed twice more there. The log (stderr):
//   [talk] scene S: start ... / who N ... (each actor there) / leaves for scene M (the arrival took him elsewhere)
//   [talk] scene S actor N entity E body B at x,y,z: press P place K ang A dist D said <text>/<speaker>... | silent
//   [talk] scene S actor N ... result answers|silent|noplace|gone tried T
//   [talk] done
#include <math.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include "C_EXTERN.H"
#include "COMMON.H"
#include "CONSOLE/CONSOLE.H"
#include "CONTROL.H"
#include "OBJECT.H"
#include "INPUT.H"
#include "INTEXT.H"
#include <SYSTEM/LOG.H>

extern S32 ConsoleCubeJump;

#define TALK_SCENES 400
#define TALK_ACTORS 80
#define TALK_SETTLE 30        // ticks after a scene starts before anything is done in it
#define TALK_HOLD 700         // ... and at most this many more for its arrival (the bars, Twinsen not the player's)
#define TALK_LAND 7           // ticks from putting him there to the press
#define TALK_LISTEN 30        // ticks a line is waited for after it
#define TALK_LONG 90          // ... when the scene's or the game's variables changed with it
#define TALK_QUIET 10         // ticks with no line before the next press
#define TALK_PLACES 16        // at most this many places tried round one actor
#define TALK_PRESSES 3
#define TALK_LINES 12

struct T_TALK_SCENE { S32 Cube; int Nb; U8 Only[TALK_ACTORS]; };
static T_TALK_SCENE s_scene[TALK_SCENES];
static int s_nbScenes, s_at, s_on, s_step, s_wait, s_total;
static S16 s_vars[MAX_VARS_GAME];
static S16 s_varsStart[MAX_VARS_GAME];
static U8 s_cubeVars[MAX_VARS_CUBE];
static S32 s_gold, s_zlitos, s_goldStart, s_zlitosStart;
static int s_haveVars;                 // the scene's own (after its arrival)
static int s_hold;                     // how long its arrival may last: TALK_HOLD, less once that was not enough
static int s_actor, s_press, s_place, s_tried, s_answered, s_dirty;
static int s_said, s_saidQuiet;        // lines since the press; ticks since the last
static struct { S32 Text; int By; } s_lines[TALK_LINES];
static int s_nbLines;
static int s_moved;                    // variables changed, no line
static int s_before;                   // lines before the press (said of itself as he came up)
static double s_ang; static int s_dist;
static int s_zone, s_inZone = -1, s_walk;
static int s_others;                   // places where only somebody else answered
static U8 *s_entities;
static struct { int Entity, Gen; } s_bodies[64];
static int s_nbBodies;

// (45 degrees each, round from the way the actor faces; the distance)
static int s_hard;
static int Ticks(int t) { return s_hard ? 3 * t : t; }
static const struct { S8 Turn; S16 Dist; } s_places[] = {
    {0, 650}, {1, 650}, {-1, 650}, {2, 650}, {-2, 650}, {0, 480}, {1, 480}, {-1, 480}, {3, 650}, {-3, 650}, {4, 650}, {0, 850}, {2, 480}, {-2, 480}, {1, 850}, {-1, 850},
    {4, 480}, {3, 480}, {-3, 480}, {2, 850}, {-2, 850}, {0, 1100}, {1, 1100}, {-1, 1100}, {4, 850}, {3, 850}, {-3, 850}, {2, 1100}, {-2, 1100}, {0, 1500}, {4, 1100}, {1, 1500}, {-1, 1500},
    {3, 1100}, {-3, 1100}, {2, 1500}, {-2, 1500}, {4, 1500}, {3, 1500}, {-3, 1500}, {0, 2000}, {2, 2000}, {-2, 2000}, {4, 2000}};
#define TALK_ALL ((int)(sizeof(s_places) / sizeof(s_places[0])))

// a line said, by whom (MESSAGE.CPP Dial; GERELIFE.CPP's questions)
void TalkTest_Said(S32 text) {
    if (!s_on) return;
    s_said++; s_saidQuiet = 0;
    if (s_nbLines < TALK_LINES) { s_lines[s_nbLines].Text = text; s_lines[s_nbLines].By = NumObjDial; s_nbLines++; }
}

static void ReadEntities(void) {
    const char *path = getenv("LBA2_TALKTEST_ENTITIES");
    if (!path || !*path || s_entities) return;
    FILE *f = fopen(path, "rt");
    if (!f) { Log_Info("[talk] no file %s", path); return; }
    s_entities = (U8 *)calloc(4096, 1);
    // ("404:20": only that entity's body 20 -- its generic number -- where one entity has a scene's things and its people)
    char word[32];
    while (fscanf(f, "%31s", word) == 1) {
        const int n = atoi(word);
        const char *g = strchr(word, ':');
        if (n < 0 || n >= 4096) continue;
        if (g && s_nbBodies < 64) { s_bodies[s_nbBodies].Entity = n; s_bodies[s_nbBodies].Gen = atoi(g + 1); s_nbBodies++; }
        else s_entities[n] = 1;
    }
    fclose(f);
}

static int Wanted(int n) {
    const T_OBJET *o = &ListObjet[n];
    if ((o->Flags & (INVISIBLE | SPRITE_3D)) || (o->WorkFlags & OBJ_DEAD) || o->LifePoint <= 0 || o->GenBody == NO_BODY || o->Obj.Body.Num == -1) return 0;
    if (o->Obj.Y < -5000) return 0;
    const T_TALK_SCENE *s = &s_scene[s_at];
    if (s->Nb) { for (int i = 0; i < s->Nb; i++) if (s->Only[i] == n) return 1; return 0; }
    if (!s_entities || (o->IndexFile3D >= 0 && o->IndexFile3D < 4096 && s_entities[o->IndexFile3D])) return 1;
    for (int i = 0; i < s_nbBodies; i++) if (s_bodies[i].Entity == o->IndexFile3D && s_bodies[i].Gen == (o->GenBody & 255)) return 1;
    return 0;
}

// Out of doors a floor that is one of the island's objects (the palace's, a deck's) is a wall at its very height, and a unit over it.
static S32 FloorGap(void) { return CubeMode == CUBE_INTERIEUR ? 0 : 2; }

// The second look: how near he gets to each of them on his own feet -- a flood over the floor, a step of half a brick, from where he comes in
// and from every way out of the scene, the doors and whoever is in the way left out of it: once as he walks (a step up of a brick), once as
// he climbs (four). Ladders are followed, lifts and other carriers are not: a far one is looked at again by hand.
#define REACH_NODES (1 << 17)
static int s_reach[2][256];
struct T_REACH { S16 X, Z; S32 Y; };
static T_REACH *s_queue; static U32 *s_seen; static int s_tail;
static void ReachGo(S32 x, S32 from, S32 z, S32 lowest) {
    if (x < 256 || z < 256 || x > 32500 || z > 32500 || s_tail >= REACH_NODES) return;
    PtrGetShadow(x, from, z);
    const S32 y = ShadowY + FloorGap();
    if (y < lowest) return;
    const U32 key = (U32)(x >> 8) | (U32)(z >> 8) << 7 | (U32)((y + 16384) >> 8 & 1023) << 14;
    U32 at = key * 2654435761u >> 14;
    while (s_seen[at] != 0xffffffffu) { if (s_seen[at] == key) return; at = (at + 1) & (2 * REACH_NODES - 1); }
    T_OBJET *h = &ListObjet[NUM_PERSO];
    h->Obj.X = x; h->Obj.Y = y; h->Obj.Z = z;
    const S32 objects = NbObjets;
    NbObjets = 1;
    const S32 ok = CheckValidObjPos(NUM_PERSO, NUM_PERSO);
    NbObjets = objects;
    if (!ok) return;
    s_seen[at] = key;
    s_queue[s_tail].X = (S16)x; s_queue[s_tail].Y = y; s_queue[s_tail].Z = (S16)z; s_tail++;
}
static void Reach(void) {
    if (!s_queue) { s_queue = (T_REACH *)malloc(REACH_NODES * sizeof(T_REACH)); s_seen = (U32 *)malloc(2 * REACH_NODES * sizeof(U32)); }
    if (!s_queue || !s_seen) return;
    T_OBJET *h = &ListObjet[NUM_PERSO];
    const S32 ox = h->Obj.X, oy = h->Obj.Y, oz = h->Obj.Z;
    for (int climb = 0; climb < 2; climb++) {
        const S32 up = climb ? 1100 : 350;
        int head = 0;
        s_tail = 0;
        for (int i = 0; i < 256; i++) s_reach[climb][i] = -1;
        memset(s_seen, 255, 2 * REACH_NODES * sizeof(U32));
        ReachGo(ox, oy + 200, oz, oy - 3000);
        for (int i = 0; i < (int)NbZones; i++)
            if (ListZone[i].Type == 0) ReachGo((ListZone[i].X0 + ListZone[i].X1) / 2, ListZone[i].Y0 + 300, (ListZone[i].Z0 + ListZone[i].Z1) / 2, ListZone[i].Y0 - 600);
        // (outdoors: from the edges to the scenes beside, at the height of each of them)
        if (CubeMode != CUBE_INTERIEUR)
            for (int i = 1; i < (int)NbObjets && i < 256; i++) {
                if (!Wanted(i)) continue;
                const S32 y = ListObjet[i].Obj.Y;
                for (S32 e = 384; e < 32500; e += 512) {
                    ReachGo(e, y + 500, 384, y - 1200); ReachGo(e, y + 500, 32384, y - 1200);
                    ReachGo(384, y + 500, e, y - 1200); ReachGo(32384, y + 500, e, y - 1200);
                }
            }
        while (head < s_tail) {
            const S32 x = s_queue[head].X, y = s_queue[head].Y, z = s_queue[head].Z; head++;
            for (int i = 1; i < (int)NbObjets && i < 256; i++) {
                const S32 dy = ListObjet[i].Obj.Y - y;
                if (dy > 700 || dy < -700) continue;
                const double dx = ListObjet[i].Obj.X - x, dz = ListObjet[i].Obj.Z - z;
                const int d = (int)sqrt(dx * dx + dz * dz);
                if (s_reach[climb][i] < 0 || d < s_reach[climb][i]) s_reach[climb][i] = d;
            }
            static const S8 kx[8] = {1, -1, 0, 0, 1, 1, -1, -1}, kz[8] = {0, 0, 1, -1, 1, -1, 1, -1};
            for (int d = 0; d < 8; d++) ReachGo(x + kx[d] * 256, y + up, z + kz[d] * 256, y - 3000);
            for (int i = 0; i < (int)NbZones; i++) {
                const T_ZONE *k = &ListZone[i];
                if (k->Type != 6 || x < k->X0 - 300 || x > k->X1 + 300 || z < k->Z0 - 300 || z > k->Z1 + 300 || y < k->Y0 - 600 || y > k->Y1) continue;
                for (S32 a = -768; a <= 768; a += 256) for (S32 b = -768; b <= 768; b += 256) ReachGo(x + a, k->Y1 + 400, z + b, k->Y1 - 700);
            }
        }
    }
    h->Obj.X = ox; h->Obj.Y = oy; h->Obj.Z = oz;
}

static void StartScene(void) {
    memcpy(ListVarGame, s_haveVars ? s_vars : s_varsStart, sizeof(s_vars));
    NbGoldPieces = s_haveVars ? s_gold : s_goldStart; NbZlitosPieces = s_haveVars ? s_zlitos : s_zlitosStart;
    ListObjet[NUM_PERSO].LifePoint = 255;
    ListObjet[NUM_PERSO].Move = MOVE_MANUAL;   // (a save from the middle of a story scene carries on being nobody's: the next scene keeps his way of moving)
    Control_InputClear();
    NewCube = s_scene[s_at].Cube;
    ConsoleCubeJump = TRUE;
    CinemaMode = FALSE;
    s_step = 1; s_wait = 0; s_dirty = 0;
}

static int NextPlace(void) {
    T_OBJET *h = &ListObjet[NUM_PERSO];
    const T_OBJET *a = &ListObjet[s_actor];
    // (the second look: first the middle of each of the scene's own zones about the actor, where its script may want him)
    while (s_hard && s_zone < (int)NbZones) {
        const T_ZONE *k = &ListZone[s_zone++];
        if (k->Type != 2) continue;
        const S32 x = (k->X0 + k->X1) / 2, z = (k->Z0 + k->Z1) / 2;
        const double d = sqrt((double)(x - a->Obj.X) * (x - a->Obj.X) + (double)(z - a->Obj.Z) * (z - a->Obj.Z));
        if (d > 5000 || a->Obj.Y < k->Y0 - 2000 || a->Obj.Y > k->Y1 + 1500) continue;
        PtrGetShadow(x, k->Y1, z);
        const S32 y = ShadowY > k->Y0 ? ShadowY : k->Y0;
        if (y > k->Y1) continue;
        const S32 ox = h->Obj.X, oy = h->Obj.Y, oz = h->Obj.Z;
        h->Obj.X = x; h->Obj.Y = y; h->Obj.Z = z;
        if (!CheckValidObjPos(NUM_PERSO, NUM_PERSO)) { h->Obj.X = ox; h->Obj.Y = oy; h->Obj.Z = oz; continue; }
        s_ang = 0; s_dist = (int)d; s_inZone = k->Num;
        return 1;
    }
    s_inZone = -1;
    while (++s_place < TALK_ALL) {
        s_ang = s_places[s_place].Turn * 512; s_dist = s_places[s_place].Dist;
        const double t = (a->Obj.Beta + s_ang) * 6.283185307179586 / 4096;
        const S32 x = a->Obj.X + (S32)(sin(t) * s_dist), z = a->Obj.Z + (S32)(cos(t) * s_dist);
        if (x < 300 || z < 300 || x > 32768 - 300 || z > 32768 - 300) continue;
        PtrGetShadow(x, a->Obj.Y + 400, z);
        const S32 y = ShadowY + FloorGap();
        if (y < a->Obj.Y - 900 || y > a->Obj.Y + 400) continue;
        const S32 ox = h->Obj.X, oy = h->Obj.Y, oz = h->Obj.Z;
        h->Obj.X = x; h->Obj.Y = y; h->Obj.Z = z;
        if (!CheckValidObjPos(NUM_PERSO, NUM_PERSO)) { h->Obj.X = ox; h->Obj.Y = oy; h->Obj.Z = oz; continue; }
        return 1;
    }
    return 0;
}

static void Face(void) {
    T_OBJET *h = &ListObjet[NUM_PERSO];
    const T_OBJET *a = &ListObjet[s_actor];
    h->Obj.Beta = ((int)(atan2((double)(a->Obj.X - h->Obj.X), (double)(a->Obj.Z - h->Obj.Z)) * 4096 / 6.283185307179586) + 4096) & 4095;
    ClearRealAngle(h);
}

static void Report(const char *what) {
    const T_OBJET *a = &ListObjet[s_actor];
    Log_Info("[talk] scene %d actor %d entity %d body %d gen %d at %d,%d,%d: result %s tried %d%s", (int)s_scene[s_at].Cube, s_actor, (int)a->IndexFile3D, (int)a->Obj.Body.Num,
             (int)a->GenBody, (int)a->Obj.X, (int)a->Obj.Y, (int)a->Obj.Z, what, s_tried, s_moved && !s_answered ? " (variables changed)" : s_others && !s_answered ? " (only others' lines)" : "");
}
static void ReportPress(void) {
    char said[256] = "";
    for (int i = 0; i < s_nbLines; i++) snprintf(said + strlen(said), sizeof(said) - strlen(said), " %d/%d", (int)s_lines[i].Text, s_lines[i].By);
    Log_Info("[talk] scene %d actor %d: press %d place %d zone %d ang %d dist %d hero %d,%d,%d%s%s", (int)s_scene[s_at].Cube, s_actor, s_press, s_place, s_inZone, (int)s_ang, s_dist,
             (int)ListObjet[NUM_PERSO].Obj.X, (int)ListObjet[NUM_PERSO].Obj.Y, (int)ListObjet[NUM_PERSO].Obj.Z, s_nbLines ? (s_before ? " saidfirst" : " said") : " silent", said);
}

static int Changed(void) {
    return memcmp(s_vars, ListVarGame, sizeof(s_vars)) || memcmp(s_cubeVars, ListVarCube, sizeof(s_cubeVars)) || CinemaMode || ListObjet[NUM_PERSO].LifePoint <= 0;
}

static void NextScene(void) {
    s_haveVars = 0; s_actor = 0; s_hold = TALK_HOLD;
    if (++s_at >= s_nbScenes) {
        Log_Info("[talk] done");
        s_on = 0;
        Console_Execute("exit");
        return;
    }
    StartScene();
}

static void NextActor(void) {
    const int dirty = s_dirty || s_answered || Changed();
    do s_actor++; while (s_actor < (int)NbObjets && !Wanted(s_actor));
    if (s_actor >= (int)NbObjets) { NextScene(); return; }
    s_press = 0; s_place = -1; s_zone = 0; s_others = 0; s_tried = 0; s_answered = 0; s_moved = 0;
    if (dirty) StartScene();
    else s_step = 3;
}

// once a tick (PERSO.CPP MainLoop, after Control_TickHook)
void TalkTest_Frame(void) {
    if (!s_on) return;
    s_wait++; s_saidQuiet++;
    T_OBJET *h = &ListObjet[NUM_PERSO];
    if (s_step == 1) {   // the scene starting
        if (NewCube != -1 || NumCube != s_scene[s_at].Cube) {
            if (NewCube == -1 && s_wait > 200) { Log_Info("[talk] scene %d: leaves for scene %d", (int)s_scene[s_at].Cube, (int)NumCube); NextScene(); }
            return;
        }
        s_step = 2; s_wait = 0; s_nbLines = 0;
        return;
    }
    if (NewCube != -1 || NumCube != s_scene[s_at].Cube) {   // (taken to another scene)
        if (s_step == 2) {
            if (NewCube == -1 && s_wait < TALK_HOLD) return;
            Log_Info("[talk] scene %d: leaves for scene %d", (int)s_scene[s_at].Cube, (int)(NewCube != -1 ? NewCube : NumCube));
            NextScene();
            return;
        }
        if (s_nbLines && !s_answered) { ReportPress(); s_answered = 1; }
        Log_Info("[talk] scene %d actor %d: result %s tried %d (taken to scene %d)", (int)s_scene[s_at].Cube, s_actor, s_answered ? "answers" : "silent", s_tried, (int)(NewCube != -1 ? NewCube : NumCube));
        // (the next actor: the scene's own list is read again once it is back)
        s_dirty = 1; s_actor++; s_press = 0; s_place = -1; s_zone = 0; s_others = 0; s_tried = 0; s_answered = 0;
        StartScene();
        return;
    }
    if (s_step == 2) {   // its arrival
        if (s_wait < TALK_SETTLE) return;
        if ((CinemaMode || h->Move != MOVE_MANUAL || s_saidQuiet < TALK_QUIET) && s_wait < s_hold) return;
        if (Comportement != C_SPORTIF && s_wait < TALK_HOLD) { SetComportement(C_SPORTIF); return; }
        if (!s_haveVars) {
            s_haveVars = 1;
            if (s_wait >= s_hold) s_hold = 2 * TALK_SETTLE;
            memcpy(s_vars, ListVarGame, sizeof(s_vars));
            s_gold = NbGoldPieces; s_zlitos = NbZlitosPieces;
            Log_Info("[talk] scene %d: start chapter %d tick %d%s", (int)NumCube, (int)ListVarGame[253], s_wait, CinemaMode ? " (the bars still on)" : h->Move != MOVE_MANUAL ? " (Twinsen not the player's)" : "");
            if (s_hard) Reach();
            for (int i = 1; i < (int)NbObjets; i++)
                if (s_hard && i < 256 && Wanted(i)) Log_Info("[talk] scene %d: reach %d walk %d climb %d", (int)NumCube, i, s_reach[0][i], s_reach[1][i]);
            for (int i = 1; i < (int)NbObjets; i++)
                if (Wanted(i)) Log_Info("[talk] scene %d: who %d entity %d body %d gen %d at %d,%d,%d armour %d move %d", (int)NumCube, i, (int)ListObjet[i].IndexFile3D, (int)ListObjet[i].Obj.Body.Num,
                                        (int)ListObjet[i].GenBody, (int)ListObjet[i].Obj.X, (int)ListObjet[i].Obj.Y, (int)ListObjet[i].Obj.Z, (int)ListObjet[i].Armure, (int)ListObjet[i].Move);
        }
        memcpy(s_cubeVars, ListVarCube, sizeof(s_cubeVars));
        if (s_actor == 0) { s_answered = 0; s_dirty = 0; NextActor(); return; }
        while (s_actor < (int)NbObjets && !Wanted(s_actor)) s_actor++;
        if (s_actor >= (int)NbObjets) { NextScene(); return; }
        s_step = 3;
    }
    if (s_step == 3) {   // put beside the actor
        if (!Wanted(s_actor)) { Report(s_answered ? "answers" : "gone"); s_dirty = 1; NextActor(); return; }
        if (s_tried >= (s_hard ? 60 : TALK_PLACES) || !NextPlace()) { Report(s_answered ? "answers" : s_tried ? "silent" : "noplace"); NextActor(); return; }
        s_tried++; s_press = 0;
        Face();
        SetAnim(NUM_PERSO, GEN_ANIM_RIEN);
        s_nbLines = 0; s_before = 0; s_step = 4; s_wait = 0; s_walk = 0;
        return;
    }
    if (s_step == 4) {   // landed: the press
        if (s_wait < TALK_LAND) return;
        // (the second look, every other place: he walks into it first)
        if (s_hard && s_inZone < 0 && !s_press && (s_place & 1) == 0 && !s_walk && !s_nbLines) { s_walk = 1; Face(); Control_InputHold(I_UP, 25 + s_dist / 25); s_wait = -(18 + s_dist / 25); return; }
        if ((s_saidQuiet < TALK_QUIET || CinemaMode || h->Move != MOVE_MANUAL) && s_wait < 400) return;
        s_before = s_nbLines;
        if (s_before && !s_press) { ReportPress(); }
        if (!Wanted(s_actor)) { s_step = 3; return; }
        s_nbLines = 0; s_before = 0; s_press++;
        Face();
        Control_InputHold(I_ACTION_ALWAYS, 3);
        s_step = 5; s_wait = 0;
        return;
    }
    if (s_step == 5) {   // listening
        if (s_wait < Ticks(TALK_LISTEN)) return;
        if (s_nbLines && (s_saidQuiet < TALK_QUIET || CinemaMode || h->Move != MOVE_MANUAL) && s_wait < 700) return;
        // (the second look: only somebody else's line -- another place, he may still have one of his own)
        if (s_nbLines && s_hard && !s_answered) {
            int own = 0;
            for (int i = 0; i < s_nbLines; i++) own |= s_lines[i].By == s_actor;
            if (!own) { ReportPress(); s_others++; s_dirty = 1; s_step = 3; s_wait = 0; return; }
        }
        if (s_nbLines) {
            ReportPress();
            s_answered = 1;
            if (s_press < TALK_PRESSES) { s_step = 4; s_wait = 0; s_nbLines = 0; return; }
            Report("answers");
            NextActor();
            return;
        }
        if (s_answered) { ReportPress(); if (s_press < TALK_PRESSES) { s_step = 4; s_wait = 0; return; } Report("answers"); NextActor(); return; }
        // (something moved on without a line yet: listened to for longer, then the next place)
        if (Changed()) { if (s_wait < Ticks(TALK_LONG)) return; s_moved = 1; }
        if (s_hard) ReportPress();
        s_step = 3; s_wait = 0;
        return;
    }
}

static void AddScene(const char *word) {
    if (s_nbScenes >= TALK_SCENES) return;
    T_TALK_SCENE *s = &s_scene[s_nbScenes++];
    memset(s, 0, sizeof(*s));
    s->Cube = atoi(word);
    const char *p = strchr(word, ':');
    while (p && s->Nb < TALK_ACTORS) { s->Only[s->Nb++] = (U8)atoi(p + 1); p = strchr(p + 1, ','); }
}
void TalkTest_Start(int argc, const char *argv[]) {
    ReadEntities();
    s_hard = getenv("LBA2_TALKTEST_HARD") != NULL;
    s_nbScenes = 0;
    if (argc > 1 && argv[1][0] == '@') {   // (@<file>: the scenes in a file, one a line or with blanks between)
        FILE *f = fopen(argv[1] + 1, "rt");
        if (!f) { Log_Info("[talk] no file %s", argv[1] + 1); return; }
        char word[512];
        while (fscanf(f, "%511s", word) == 1) AddScene(word);
        fclose(f);
    } else for (int i = 1; i < argc; i++) AddScene(argv[i]);
    if (!s_nbScenes) return;
    memcpy(s_varsStart, ListVarGame, sizeof(s_varsStart));
    s_goldStart = NbGoldPieces; s_zlitosStart = NbZlitosPieces;
    s_at = -1; s_on = 1;
    NextScene();
}
