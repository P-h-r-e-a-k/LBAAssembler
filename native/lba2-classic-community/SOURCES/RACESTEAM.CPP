// RACESTEAM.CPP -- steam that pushes back and never kills: the jets of the Francos' refinery, and its running belt (LBA Assembler's
// FrancoRefinery, scenes 140 to 143; the user, 2026-12-27: "re-design the inside of the gazogem refinery, keeping the same original
// ideas and principles but giving it a refresh ... Still with switches and steam that Twinsen has to manipulate"; the plan of the same
// day: "Steam pushes back and takes one life point; it never takes the last ones").
//
// The game's own zone that hurts (type 8) hits whoever stands in it with the hit's animation, which throws him the way HE faces turned
// round: walked into, a jet put him back a step, and backed into or jumped into, it threw him through to the other side -- a jet that is
// in the way has to hold whichever way he comes at it. And it goes on hitting till he is dead or out.
//
// So a zone of type 8 named by a line of the race file is a jet of this kind, on while its damage (Info1: the scripts' set_hit_zone) is
// not 0:
//   steam_zone=<scene> <zone> <dx> <dz> <under>
//     dx dz    0 0: he is blown back the way he came -- along the ground he last walked clear of every jet of the scene, on or off, which
//              is floor for sure, however he came into it. Else the way this jet blows along (1, 0: to the east): he is swept that way
//              as long as he is in it (the organ's pipes, one after another, carry him along with them).
//     under    1: in the discreet mood he passes under it (the steam curtain, the retail hall's own way).
//   steam_jet=<scene> <zone> <x> <y> <z> <size>
//     the steam seen: a column of it from there (the retail halls' own: impact 37's sprites and its hiss) for as long as zone <zone> is
//     on, so that what is seen is what is in the way; size in the sprite's own hundredths (35 as the game's). Its scripts then have only
//     the zones to turn on and off.
// He is hit once for each time he is caught (the game's two hits' animations), a point of life gone if he has five or more, no more than
// one in three seconds; nobody else in the scene feels it.
#include <math.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include "C_EXTERN.H"
#include "COMMON.H"
#include "AMBIANCE.H"
#include "EXTRA.H"
#include "OBJECT.H"
#include "GRILLE.H"
#include "RACEMOD.H"
#include "RACESTEAM.H"
#include <SYSTEM/LOG.H>

#define STEAM_MAX 64
#define STEAM_TRAIL 48          // places behind him, STEAM_STEP apart at the least
#define STEAM_STEP 70
#define STEAM_FAR 3500          // the last of them further off than this: he didn't walk here from it (the widest jet is less across)
#define STEAM_BACK 560          // out of the jet, and this much further
#define STEAM_PACE 2600         // units a second
#define STEAM_LIFE 5            // no life taken below this
#define STEAM_HURT_MS 3000

static struct { S32 Scene, Zone, Dx, Dz, Under; } s_jet[STEAM_MAX];
static int s_nbJets;

#define STEAM_MAX_SEEN 96
#define STEAM_SPRITE 100        // impact 37's: SPRIRAW 100 to 109 over 800 ms, half see-through; its hiss, SAMPLES.HQR's 16
#define STEAM_SPRITE_END 109
#define STEAM_PUFF_MS 800
#define STEAM_EVERY_MS 380
#define STEAM_HISS 16
#define STEAM_HISS_MS 900
static struct { S32 Scene, Zone, X, Y, Z, Size, Next, On; } s_seen[STEAM_MAX_SEEN];
static int s_nbSeen;
static S32 s_hissAt;

static struct { S32 X, Y, Z; } s_trail[STEAM_TRAIL];   // (the newest last)
static int s_nbTrail;
static S32 s_cube = -1, s_hurtAt, s_lastAt;
enum { ST_NONE, ST_BACK, ST_SWEPT };
static int s_state = ST_NONE;
static float s_path[STEAM_TRAIL + 1][3];
static int s_nbPath;
static float s_long, s_gone, s_x, s_y, s_z, s_clear, s_held;
static S32 s_dx, s_dz;
static int s_mayTurn;           // out over an edge of a jet that has no way of its own: the other edge, if a wall is there

void RaceSteam_Reset(void) {
    s_nbJets = 0; s_nbSeen = 0; s_nbTrail = 0; s_state = ST_NONE; s_cube = -1;
}

void RaceSteam_Key(const char *key, char *v) {
    if (!strcmp(key, "steam_jet") && s_nbSeen < STEAM_MAX_SEEN) {
        int scene, zone, x, y, z, size = 35;
        if (sscanf(v, "%d %d %d %d %d %d", &scene, &zone, &x, &y, &z, &size) < 5) return;
        s_seen[s_nbSeen].Scene = scene; s_seen[s_nbSeen].Zone = zone; s_seen[s_nbSeen].Size = size;
        s_seen[s_nbSeen].X = x; s_seen[s_nbSeen].Y = y; s_seen[s_nbSeen].Z = z; s_seen[s_nbSeen].On = 0; s_seen[s_nbSeen].Next = 0;
        s_nbSeen++;
        return;
    }
    if (strcmp(key, "steam_zone") || s_nbJets >= STEAM_MAX) return;
    int scene, zone, dx = 0, dz = 0, under = 0;
    if (sscanf(v, "%d %d %d %d %d", &scene, &zone, &dx, &dz, &under) < 2) return;
    s_jet[s_nbJets].Scene = scene; s_jet[s_nbJets].Zone = zone;
    s_jet[s_nbJets].Dx = dx; s_jet[s_nbJets].Dz = dz; s_jet[s_nbJets].Under = under;
    s_nbJets++;
}

static int JetOf(const T_ZONE *z) {
    if (z->Type != 8) return -1;
    for (int i = 0; i < s_nbJets; i++)
        if (s_jet[i].Scene == (S32)NumCube && s_jet[i].Zone == z->Num) return i;
    return -1;
}

// the jet's zone that (x, y, z) is in: only one that blows, if `on`; -1 none
static int JetAt(S32 x, S32 y, S32 z, int on) {
    const T_ZONE *zn = ListZone;
    for (int n = 0; n < NbZones; n++, zn++) {
        if (zn->Type != 8 || (on && !zn->Info1)) continue;
        if (x < zn->X0 || x >= zn->X1 || y < zn->Y0 || y > zn->Y1 || z < zn->Z0 || z >= zn->Z1) continue;
        const int j = JetOf(zn);
        if (j < 0 || (on && s_jet[j].Under && Comportement == C_DISCRET)) continue;
        return j;
    }
    return -1;
}

S32 RaceSteam_Zone(S32 numobj, const T_ZONE *ptrz) {
    const int j = JetOf(ptrz);
    if (j < 0) return FALSE;
    if (numobj != NUM_PERSO || !ptrz->Info1 || s_state != ST_NONE) return TRUE;
    if (s_jet[j].Under && Comportement == C_DISCRET) return TRUE;
    T_OBJET *o = &ListObjet[NUM_PERSO];
    if (o->LifePoint <= 0) return TRUE;

    s_x = (float)o->Obj.X; s_y = (float)o->Obj.Y; s_z = (float)o->Obj.Z;
    s_gone = 0; s_clear = 0; s_held = 0; s_mayTurn = 0;
    s_dx = s_jet[j].Dx; s_dz = s_jet[j].Dz;
    if (s_dx || s_dz) s_state = ST_SWEPT;
    else {
        // (put into it from somewhere far off: his way there isn't one to be blown back along)
        if (s_nbTrail && (abs((S32)s_x - s_trail[s_nbTrail - 1].X) > STEAM_FAR || abs((S32)s_z - s_trail[s_nbTrail - 1].Z) > STEAM_FAR)) s_nbTrail = 0;
        // (back along the places he walked, the newest first, till he is STEAM_BACK past the jet's edge)
        s_nbPath = 0; s_long = 0;
        s_path[0][0] = s_x; s_path[0][1] = s_y; s_path[0][2] = s_z; s_nbPath = 1;
        float out = 0;
        for (int i = s_nbTrail - 1; i >= 0 && out < STEAM_BACK; i--) {
            float *a = s_path[s_nbPath - 1], *b = s_path[s_nbPath];
            b[0] = (float)s_trail[i].X; b[1] = (float)s_trail[i].Y; b[2] = (float)s_trail[i].Z;
            const float d = sqrtf((b[0] - a[0]) * (b[0] - a[0]) + (b[2] - a[2]) * (b[2] - a[2]));
            if (d < 1) continue;
            if (s_nbPath > 1) {
                if (out + d > STEAM_BACK) for (int k = 0; k < 3; k++) b[k] = a[k] + (b[k] - a[k]) * (STEAM_BACK - out) / d;
                out += d;
            }
            s_long += out > STEAM_BACK ? d - (out - STEAM_BACK) : d;
            s_nbPath++;
        }
        s_state = ST_BACK;
        // (nowhere he walked before it: in at a door or put down in it -- out over the jet's nearer edge)
        if (s_nbPath < 2) {
            const S32 w = (S32)s_x - ptrz->X0, e = ptrz->X1 - (S32)s_x, n = (S32)s_z - ptrz->Z0, s = ptrz->Z1 - (S32)s_z;
            s_dx = w <= e && w <= n && w <= s ? -1 : e <= n && e <= s ? 1 : 0;
            s_dz = s_dx ? 0 : n <= s ? -1 : 1;
            s_state = ST_SWEPT; s_mayTurn = 1;
        }
    }
    // the hit's animation (HitObj's own two), and a point of his life
    InitAnim((TimerRefHR & 1) ? GEN_ANIM_CHOC : GEN_ANIM_CHOC2, ANIM_ALL_THEN, NUM_PERSO);
    LastJoyFlag = TRUE;
    if (o->LifePoint >= STEAM_LIFE && TimerRefHR - s_hurtAt >= STEAM_HURT_MS) { o->LifePoint--; s_hurtAt = TimerRefHR; }
    Log_Info("[steam] scene %d zone %d at (%d, %d, %d): %s, life %d", (int)NumCube, (int)ptrz->Num, (int)o->Obj.X, (int)o->Obj.Y, (int)o->Obj.Z,
             s_state == ST_SWEPT ? "swept along" : "blown back", (int)o->LifePoint);
    return TRUE;
}

// The steam seen: each jet's column again every STEAM_EVERY_MS, half of the one before it still in the air; the hiss from the one nearest
// to Twinsen
static void SteamSeen(S32 now) {
    const T_OBJET *o = &ListObjet[NUM_PERSO];
    int near = -1;
    float best = 0;
    for (int i = 0; i < s_nbSeen; i++) {
        if (s_seen[i].Scene != s_cube) continue;
        int on = 0;
        const T_ZONE *zn = ListZone;
        for (int n = 0; n < NbZones && !on; n++, zn++) on = zn->Type == 8 && zn->Num == s_seen[i].Zone && zn->Info1;
        if (!on) { s_seen[i].On = 0; continue; }
        // (one that starts blows at once; the columns of a row not all in step)
        if (!s_seen[i].On || now < s_seen[i].Next - 2 * STEAM_EVERY_MS) { s_seen[i].On = 1; s_seen[i].Next = now; }
        if (now >= s_seen[i].Next) {
            InitExtraAnimSprite(255, s_seen[i].X, s_seen[i].Y, s_seen[i].Z, STEAM_SPRITE, STEAM_SPRITE_END, STEAM_PUFF_MS, s_seen[i].Size, 1, 0);
            s_seen[i].Next = now + STEAM_EVERY_MS + (i * 37) % 60;
        }
        const float dx = (float)(s_seen[i].X - o->Obj.X), dz = (float)(s_seen[i].Z - o->Obj.Z), dy = (float)(s_seen[i].Y - o->Obj.Y);
        const float d = dx * dx + dy * dy + dz * dz;
        if (near < 0 || d < best) { near = i; best = d; }
    }
    if (near >= 0 && (now >= s_hissAt || now < s_hissAt - STEAM_HISS_MS)) {
        s_hissAt = now + STEAM_HISS_MS;
        ParmSampleVolume = 35;
        HQ_3D_MixSample(STEAM_HISS, 4500, 1000, 1, s_seen[near].X, s_seen[near].Y, s_seen[near].Z);
    }
}

static void PutHero(T_OBJET *o) {
    o->Obj.X = (S32)s_x; o->Obj.Y = (S32)s_y; o->Obj.Z = (S32)s_z;
    o->OldPosX = o->Obj.X; o->OldPosY = o->Obj.Y; o->OldPosZ = o->Obj.Z;
    o->WorkFlags &= ~FALLING;
}

void RaceSteam_Frame(void) {
    if (!s_nbJets && !s_nbSeen) return;
    const S32 now = TimerRefHR;
    float dt = (float)(now - s_lastAt) / 1000.0f;
    s_lastAt = now;
    if (dt < 0) dt = 0;
    if (dt > 0.1f) dt = 0.1f;
    if (s_cube != (S32)NumCube) {
        s_cube = (S32)NumCube; s_nbTrail = 0; s_state = ST_NONE; s_hurtAt = now - STEAM_HURT_MS;
    }
    if (NewCube == -1) SteamSeen(now);
    int here = 0;
    for (int i = 0; i < s_nbJets && !here; i++) here = s_jet[i].Scene == s_cube;
    if (!here || NewCube != -1) return;
    T_OBJET *o = &ListObjet[NUM_PERSO];
    if (o->LifePoint <= 0) { s_state = ST_NONE; return; }

    if (s_state == ST_BACK) {
        // fast off, slower as he comes to a stand
        const float left = s_long - s_gone;
        s_gone += (left > 500 ? STEAM_PACE : 700 + (STEAM_PACE - 700) * left / 500) * dt;
        const int done = s_gone >= s_long - 1;
        float at = done ? s_long : s_gone;
        for (int i = 1; i < s_nbPath; i++) {
            const float *a = s_path[i - 1], *b = s_path[i];
            const float d = sqrtf((b[0] - a[0]) * (b[0] - a[0]) + (b[2] - a[2]) * (b[2] - a[2]));
            if (at > d && i < s_nbPath - 1) { at -= d; continue; }
            const float t = d > 0 ? (at > d ? 1 : at / d) : 1;
            s_x = a[0] + (b[0] - a[0]) * t; s_z = a[2] + (b[2] - a[2]) * t;
            // (down to the floor there, never up through it)
            s_y = b[1] > a[1] ? b[1] : a[1] + (b[1] - a[1]) * t;
            break;
        }
        PutHero(o);
        if (done) { s_state = ST_NONE; s_nbTrail = s_nbTrail > 1 ? s_nbTrail - 1 : s_nbTrail; }
        return;
    }
    if (s_state == ST_SWEPT) {
        const float step = STEAM_PACE * dt;
        const float nx = s_x + s_dx * step, nz = s_z + s_dz * step;
        const S32 ahead = 260;
        // (a wall ahead: there he stays)
        if (!WorldColBrickFull((S32)nx + s_dx * ahead, (S32)s_y + 20, (S32)nz + s_dz * ahead, o->YMax - 40)) { s_x = nx; s_z = nz; }
        else {
            s_clear += step; s_held += dt;
            if (s_mayTurn && s_held > 0.3f) { s_dx = -s_dx; s_dz = -s_dz; s_mayTurn = 0; }
        }
        PutHero(o);
        if (JetAt(o->Obj.X, o->Obj.Y, o->Obj.Z, 1) < 0) s_clear += step; else if (s_clear < 300) s_clear = 0;
        if (s_clear >= 300) s_state = ST_NONE;
        return;
    }
    // where he walks, on the floor and clear of every jet, on or off
    if (Comportement == C_BUGGY || (o->WorkFlags & FALLING) || o->CarryBy != -1) return;
    const S32 x = o->Obj.X, y = o->Obj.Y, z = o->Obj.Z;
    if (JetAt(x, y, z, 0) >= 0 || !WorldColBrick(x, y - 1, z)) return;
    if (s_nbTrail) {
        const S32 dx = x - s_trail[s_nbTrail - 1].X, dz = z - s_trail[s_nbTrail - 1].Z;
        const S32 far2 = dx * dx + dz * dz;
        if (far2 < STEAM_STEP * STEAM_STEP) return;
        // (put somewhere else -- a script's, the console's: his way there isn't one to be blown back along)
        if (abs(dx) > STEAM_FAR || abs(dz) > STEAM_FAR) s_nbTrail = 0;
    }
    if (s_nbTrail == STEAM_TRAIL) { memmove(s_trail, s_trail + 1, sizeof(s_trail[0]) * (STEAM_TRAIL - 1)); s_nbTrail--; }
    s_trail[s_nbTrail].X = x; s_trail[s_nbTrail].Y = y; s_trail[s_nbTrail].Z = z;
    s_nbTrail++;
}
