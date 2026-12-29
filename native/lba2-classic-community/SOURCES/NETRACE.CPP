// Online races: one player hosts, the others join them (the user, 2026-10-30), over netkit (NET/: a friend's UDP room library, free to use).
//
// The game's loop stops for seconds at a time -- a scene loading, the pause menu -- and netkit lets a player go after 6 s of silence, so netkit runs on a
// thread of its own here, behind a lock, and the game only reads and writes this file's state.
//
// What crosses the network, by type (first byte):
//   HELLO   reliable   to all, on joining: the protocol, the game's content key, its version and the player's name (netkit calls a host "host")
//   ASK     reliable   host to a new player, with a race that has a password: a number to answer with
//   PASS    reliable   to the host: that number and the password, hashed
//   WRONG   reliable   host to a player it is turning away: its own version, to tell them
//   TRACK   reliable   host to all: the race, its laps, whether it's a qualifying lap, its track's name; to a player joining a race under way, how long it has been going too
//   STAGE   reliable   host to all: where the round has got to, how long it has left, the track won (RaceNet_SetStage)
//   VOTE    reliable   to all: the track this player votes for
//   CHOSEN  reliable   to all: this player has its car
//   INRACE  reliable   to all: this game is racing, or back in the lobby
//   GRID    reliable   host to all: the grid's order, each player's id and qualifying time
//   QDONE   reliable   host to all: qualifying is over, whoever is still out there
//   CHAT    reliable   to all: a line typed in the lobby
//   READY   reliable   to the host: this game's car is at the start
//   GO      reliable   host to all: count down now
//   CAR     as it may  to all, 30 a second: as a ghost's sample, so a car is drawn as a ghost is (RACEMOD.CPP DrawNetCars)
//   EVENT   reliable   to all: a mushroom taken, an item used, a car hit (T_RACENET_EVENT)
//   FINISH  reliable   to all: this player's time
//   PING    as it may  each player to each, once a second, and PONG back: how far behind its samples arrive
//   STORY   reliable   Story Mode with two players (2026-11-11, player 2 is Zoe): player 1's game to player 2's -- a save to load (the story kept
//                      as player 1 entered a scene: its path, the same PC), or the game's and the scene's variables as they are now
// Each car is drawn where it is now, RACENET_DELAY_MS ago at most: cars touch by what the player sees, and at 150 km/h 100 ms is two car lengths. So the clock is the
// sender's, moved on by half the round trip, and past the newest sample the car goes on as it was going (RACENET_AHEAD_MS at most), the jump a late sample
// would make eased out (RACENET_EASE_MS).
#include "NETRACE.H"
#include "NET/netkit.h"
#include "NETUPNP.H"
#include "RACETX.H"                   // (what the player is told, in the game's language)

#include <SDL3/SDL.h>
#include <SYSTEM/LOG.H>
#include <SYSTEM/TIMER.H>
#include "INPUT_BINDINGS.H"         // (two players at one keyboard: TwoKeys)

#include <math.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#ifdef _WIN32
#include <windows.h>
#endif

#define RACENET_PROTOCOL 4
#define RACENET_DELAY_MS 40                 // how far behind a car is drawn
#define RACENET_AHEAD_MS 250                // how far past its newest sample
#define RACENET_EASE_MS 90.0                // a car's correction eased out over this long ...
#define RACENET_EASE_MOST 1500              // ... up to this much; further is a jump (a rescue)
#define RACENET_PING_MS 1000
#define RACENET_ASK_MS 60000                // how long a player has to give the password
#define RACENET_QUIET_MS 2000               // a car not heard from this long isn't drawn
#define RACENET_GO_WAIT_MS 30000            // the slowest loader waited for this long
#define RACENET_POLL_MS 5
#define RACENET_SAMPLES 16
#define RACENET_TRACK 96
#define RACENET_VERSION 32
#define RACENET_EVENTS 128
#define RACENET_QUAL_AFTER_MS 30000         // qualifying: how long the others have once the first is over the line ...
#define RACENET_QUAL_MOST_MS 240000         // ... and how long it can go on at all

enum { M_HELLO = 1, M_TRACK, M_READY, M_GO, M_CAR, M_FINISH, M_ASK, M_PASS, M_WRONG, M_EVENT, M_PING, M_PONG, M_STAGE, M_VOTE, M_CHOSEN, M_INRACE, M_GRID, M_QDONE, M_CHAT, M_STORY };
enum { RN_STORY_LOAD = 1, RN_STORY_VARS };

typedef struct {
    uint32_t T;                             // the sender's clock
    int32_t X, Y, Z, Speed;
    int16_t Alpha, Beta, Gamma, Body, Anim, Island, Flags;
} T_RN_SAMPLE;

typedef struct {
    uint32_t Id;
    char Name[RACENET_NAME + 1];
    int Ready, Finish, Lap, Progress, Hello;
    int Vote, Chosen, InRace;               // Vote: the track + 1, 0 none
    int Pending, Admitted;                  // (the host) yet to give the password; let in
    uint32_t Nonce, AskedAt;
    int Rtt;                                // the round trip to it, ms (0: not known yet)
    double ShownX, ShownY, ShownZ;          // where it was last drawn ...
    uint32_t ShownAt;                       // ... and when (0: not yet)
    T_RN_SAMPLE S[RACENET_SAMPLES];
    int N, Head;                            // samples held, and the newest
    int32_t Offset;                         // our clock less the sender's, at its quickest arrival: their clock on ours, plus the fastest trip
    int HasOffset;
    uint32_t HeardAt;
} T_RN_PEER;

static SDL_Mutex *s_lock = NULL;
static SDL_Thread *s_thread = NULL;
static SDL_AtomicInt s_quit;
static struct NetKit *s_kit = NULL;
static T_RN_PEER s_peer[RACENET_MAX_OTHERS];
static int s_nbPeers = 0;
static char s_error[220] = "";
static char s_ipv6[64] = "";
static int s_hosting = 0, s_local = 0;
static char s_name[RACENET_NAME + 1] = "";
static int s_selfReady = 0, s_goSent = 0, s_goPending = 0;
static uint32_t s_announcedAt = 0, s_wentAt = 0, s_pingAt = 0;
static int s_racing = 0;                    // a race announced and not yet gone
static int s_live = 0;                      // (the host) a race under way
static uint32_t s_stallsAtGo = 0;           // Timer_StallsDropped() at the race's go
static int s_lateMs = 0;                    // this game joined a race under way, this long after its go
static uint32_t s_lateAt = 0;
static uint32_t s_content = 0;
static char s_version[RACENET_VERSION] = "";
static char s_password[64] = "", s_hostVersion[RACENET_VERSION] = "", s_turned[96] = "";
static uint32_t s_nonce = 0;                // the host's number, once it has asked for the password ...
static int s_asked = 0;                     // ... and not yet answered
static T_RACENET_EVENT s_events[RACENET_EVENTS];
static int s_evHead = 0, s_evCount = 0;
static char s_track[RACENET_TRACK] = "";
static int s_trackLaps = 0, s_trackPending = 0;
static T_RACENET_CAR s_own;                 // (only for the Lap and Progress a player's list shows)
static int s_stage = RACENET_STAGE_LOBBY, s_stageMs = 0, s_stageTrack = -1;
static uint32_t s_stageAt = 0;
static int s_selfVote = 0, s_selfChosen = 0, s_selfFinish = 0;
static int s_qualifying = 0, s_qualOver = 0;
static uint32_t s_firstOverAt = 0;
static char s_chat[RACENET_CHAT_LINES][RACENET_NAME + RACENET_CHAT + 3];
static int s_chatN = 0;                     // said so far: the newest is s_chat[(s_chatN - 1) % RACENET_CHAT_LINES]
// (Story Mode's two players: the newest save to load and variables, as player 1's game sent them -- taken once each by player 2's)
static char s_storyLoad[RACENET_STORY_PATH] = "";
static int s_storyLoadCube = -1, s_storyLoadNew = 0;
static int16_t s_storyVars[RACENET_STORY_VARS];
static uint8_t s_storyCubeVars[RACENET_STORY_CUBE_VARS];
static int s_storyVarsCube = -1, s_storyVarsNew = 0;
typedef struct { uint32_t Id; int Ms; } T_RN_GRID;
static T_RN_GRID s_grid[RACENET_MAX_OTHERS + 1];
static int s_gridN = 0;

// ---- bytes on the wire: little-endian, whatever the machine ----

static void Put16(uint8_t **p, int v) { (*p)[0] = (uint8_t)v; (*p)[1] = (uint8_t)(v >> 8); *p += 2; }
static void Put32(uint8_t **p, int32_t v) { (*p)[0] = (uint8_t)v; (*p)[1] = (uint8_t)(v >> 8); (*p)[2] = (uint8_t)(v >> 16); (*p)[3] = (uint8_t)(v >> 24); *p += 4; }
static int Get16(const uint8_t **p) { const int v = (int16_t)((*p)[0] | (*p)[1] << 8); *p += 2; return v; }
static int32_t Get32(const uint8_t **p) { const uint32_t v = (uint32_t)(*p)[0] | (uint32_t)(*p)[1] << 8 | (uint32_t)(*p)[2] << 16 | (uint32_t)(*p)[3] << 24; *p += 4; return (int32_t)v; }

static uint32_t PasswordHash(uint32_t nonce, const char *password) {
    uint32_t h = 2166136261u;
    for (int i = 0; i < 4; i++) h = (h ^ (uint8_t)(nonce >> (i * 8))) * 16777619u;
    for (const char *c = password; *c; c++) h = (h ^ (uint8_t)*c) * 16777619u;
    return h;
}

static T_RN_PEER *PeerOf(uint32_t id) {
    for (int i = 0; i < s_nbPeers; i++) if (s_peer[i].Id == id) return &s_peer[i];
    return NULL;
}

static void SendHello(void) {
    uint8_t b[8 + RACENET_VERSION + RACENET_NAME], *p = b;
    *p++ = M_HELLO;
    *p++ = RACENET_PROTOCOL;
    Put32(&p, (int32_t)s_content);
    const int v = (int)strlen(s_version);
    *p++ = (uint8_t)v;
    memcpy(p, s_version, v);
    p += v;
    const int n = (int)strlen(s_name);
    memcpy(p, s_name, n);
    p += n;
    NetKit_Broadcast(s_kit, b, (int)(p - b), 1);
}

// (to everyone, or a player who joins with it on: `late` how long the race has been going, 0 not yet)
static void SendTrack(uint32_t to, int late) {
    uint8_t b[7 + RACENET_TRACK], *p = b;
    *p++ = M_TRACK;
    *p++ = (uint8_t)s_trackLaps;
    *p++ = (uint8_t)s_qualifying;
    Put32(&p, late);
    const int n = (int)strlen(s_track);
    memcpy(p, s_track, n);
    p += n;
    if (to) NetKit_Send(s_kit, to, b, (int)(p - b), 1);
    else NetKit_Broadcast(s_kit, b, (int)(p - b), 1);
}

static void ChatAdd(const char *name, const char *text, int size) {
    char *line = s_chat[s_chatN++ % RACENET_CHAT_LINES];
    int n = snprintf(line, sizeof(s_chat[0]), "%s: ", name);
    for (int i = 0; i < size && i < RACENET_CHAT && text[i] && n < (int)sizeof(s_chat[0]) - 1; i++) line[n++] = (uint8_t)text[i] < 32 || (uint8_t)text[i] > 126 ? ' ' : text[i];
    line[n] = 0;
    Log_Info("[racenet] chat: %s", line);
}

// (to everyone, or a player who comes in part of the way through a round)
static void SendStage(uint32_t to, uint32_t now) {
    uint8_t b[8], *p = b;
    const int left = s_stageMs - (int)(now - s_stageAt);
    *p++ = M_STAGE;
    *p++ = (uint8_t)s_stage;
    Put32(&p, left > 0 ? left : 0);
    Put16(&p, s_stageTrack);
    if (to) NetKit_Send(s_kit, to, b, (int)(p - b), 1);
    else NetKit_Broadcast(s_kit, b, (int)(p - b), 1);
}

// (a vote or a choice of cars begins: everyone's last one forgotten)
static void StageBegins(int stage) {
    if (stage == RACENET_STAGE_VOTE) { s_selfVote = 0; for (int i = 0; i < s_nbPeers; i++) s_peer[i].Vote = 0; }
    if (stage == RACENET_STAGE_CARS) { s_selfChosen = 0; for (int i = 0; i < s_nbPeers; i++) s_peer[i].Chosen = 0; }
}

// (the host) a player through the door: with a race on, it is sent it
static void Admit(T_RN_PEER *peer, uint32_t now) {
    if (peer->Admitted || !peer->Hello || peer->Pending) return;
    peer->Admitted = 1;
    if (s_stage != RACENET_STAGE_LOBBY) SendStage(peer->Id, now);
    if (s_racing) SendTrack(peer->Id, 0);
    else if (s_live) { const int late = (int)(now - s_wentAt); SendTrack(peer->Id, late > 0 ? late : 1); Log_Info("[racenet] %s joins the race under way, %.1f s in", peer->Name, late / 1000.0); }
}

static void Turn(T_RN_PEER *peer, int reason, const char *why) {
    snprintf(s_turned, sizeof(s_turned), "%s: %s", peer->Name, why);
    Log_Warn("[racenet] turned away %s", s_turned);
    NetKit_Kick(s_kit, peer->Id, reason);
}

// The members as netkit has them: a player gone is taken off, a new one put on
static void SyncMembers(void) {
    const uint32_t self = NetKit_LocalId(s_kit);
    int was[RACENET_MAX_OTHERS];
    memset(was, 0, sizeof(was));
    const int n = NetKit_Count(s_kit);
    for (int i = 0; i < n; i++) {
        const NetKitMember *m = NetKit_MemberAt(s_kit, i);
        if (!m || m->id == self) continue;
        T_RN_PEER *p = PeerOf(m->id);
        if (!p) {
            if (s_nbPeers >= RACENET_MAX_OTHERS) continue;
            p = &s_peer[s_nbPeers++];
            memset(p, 0, sizeof(*p));
            p->Id = m->id;
            snprintf(p->Name, sizeof(p->Name), "%s", m->name);
            Log_Info("[racenet] %s joined", p->Name);
            SendHello();
            if (s_hosting && s_password[0]) {
                uint8_t b[5], *q = b;
                p->Pending = 1;
                p->AskedAt = (uint32_t)SDL_GetTicks();
                p->Nonce = ((uint32_t)rand() << 16) ^ (uint32_t)rand() ^ p->AskedAt ^ p->Id;
                *q++ = M_ASK;
                Put32(&q, (int32_t)p->Nonce);
                NetKit_Send(s_kit, p->Id, b, 5, 1);
            }
        }
        was[p - s_peer] = 1;
    }
    for (int i = s_nbPeers - 1; i >= 0; i--)
        if (!was[i]) {
            Log_Info("[racenet] %s left", s_peer[i].Name);
            memmove(&s_peer[i], &s_peer[i + 1], sizeof(s_peer[0]) * (s_nbPeers - i - 1));
            memmove(&was[i], &was[i + 1], sizeof(was[0]) * (s_nbPeers - i - 1));
            s_nbPeers--;
        }
}

// The host on another version: each player and their version, a line each (RACEGAME.CPP SayPage)
static void WrongVersion(const T_RN_PEER *host, const char *version) {
    snprintf(s_hostVersion, sizeof(s_hostVersion), "%s", version);
    snprintf(s_error, sizeof(s_error), "%s\n%s: %s\n%s: %s\n%s", RaceTx("Your games don't match"), host && host->Name[0] ? host->Name : RaceTx("The host"),
             version[0] ? version : RaceTx("(older)"), s_name[0] ? s_name : RaceTx("You"), s_version, RaceTx("Update the older one"));
    Log_Warn("[racenet] the host is on version %s, this game on %s", version[0] ? version : "(older)", s_version);
}

static void Take(const NetKitMessage *m) {
    const uint8_t *p = (const uint8_t *)m->data, *const end = p + m->len;
    if (m->len < 1) return;
    const int type = *p++;
    T_RN_PEER *peer = PeerOf(m->from);
    switch (type) {
    case M_HELLO:
        if (peer && end - p >= 1) {
            const int protocol = *p++;
            char version[RACENET_VERSION] = "";
            uint32_t content = 0;
            if (protocol == RACENET_PROTOCOL && end - p >= 5) {
                content = (uint32_t)Get32(&p);
                int v = *p++;
                if (v > (int)(end - p)) v = (int)(end - p);
                if (v >= RACENET_VERSION) v = RACENET_VERSION - 1;
                memcpy(version, p, v);
                version[v] = 0;
                p += v;
                const int n = (int)(end - p) < RACENET_NAME ? (int)(end - p) : RACENET_NAME;
                if (n > 0) { memcpy(peer->Name, p, n); peer->Name[n] = 0; }
            }
            peer->Hello = 1;
            if (protocol == RACENET_PROTOCOL && content == s_content) break;
            // (the host says what it is, then shows them the door; a player whose host doesn't match goes by itself)
            if (s_hosting) {
                uint8_t b[1 + RACENET_VERSION];
                const int n = (int)strlen(s_version);
                b[0] = M_WRONG;
                memcpy(b + 1, s_version, n);
                NetKit_Send(s_kit, m->from, b, 1 + n, 1);
                char why[64];
                snprintf(why, sizeof(why), "version %s", version[0] ? version : "(older)");
                Turn(peer, NETKIT_REFUSE_VERSION, why);
            }
            else if (const NetKitMember *who = NetKit_MemberById(s_kit, peer->Id)) {
                if (!who->isHost || s_error[0]) break;
                WrongVersion(peer, version);
            }
        }
        break;
    case M_ASK:
        if (!s_hosting && end - p >= 4) { s_nonce = (uint32_t)Get32(&p); s_asked = 1; }
        break;
    case M_PASS:
        if (peer && s_hosting && peer->Pending && end - p >= 4) {
            if ((uint32_t)Get32(&p) == PasswordHash(peer->Nonce, s_password)) { peer->Pending = 0; Log_Info("[racenet] %s gave the password", peer->Name); }
            else Turn(peer, NETKIT_REFUSE_PASSWORD, "wrong password");
        }
        break;
    case M_WRONG:
        if (!s_hosting && !s_error[0]) {
            char version[RACENET_VERSION];
            const int n = (int)(end - p) < RACENET_VERSION - 1 ? (int)(end - p) : RACENET_VERSION - 1;
            memcpy(version, p, n);
            version[n] = 0;
            WrongVersion(peer, version);
        }
        break;
    case M_EVENT:
        if (peer && end - p >= 21) {
            T_RACENET_EVENT *e = &s_events[(s_evHead + s_evCount) % RACENET_EVENTS];
            if (s_evCount == RACENET_EVENTS) { s_evHead = (s_evHead + 1) % RACENET_EVENTS; s_evCount--; e = &s_events[(s_evHead + s_evCount) % RACENET_EVENTS]; }
            e->Type = *p++;
            e->A = Get16(&p); e->B = Get16(&p);
            e->X = Get32(&p); e->Y = Get32(&p); e->Z = Get32(&p);
            e->Target = (uint32_t)Get32(&p);
            snprintf(e->Name, sizeof(e->Name), "%s", peer->Name);
            s_evCount++;
        }
        break;
    case M_PING:
        if (end - p >= 4) {
            uint8_t b[5];
            memcpy(b + 1, p, 4);
            b[0] = M_PONG;
            NetKit_Send(s_kit, m->from, b, 5, 0);
        }
        break;
    case M_PONG:
        if (peer && end - p >= 4) {
            const int rtt = (int)((uint32_t)SDL_GetTicks() - (uint32_t)Get32(&p));
            if (rtt >= 0 && rtt < 5000) peer->Rtt = peer->Rtt ? (peer->Rtt * 3 + rtt) / 4 : rtt > 0 ? rtt : 1;
        }
        break;
    case M_TRACK:
        if (end - p >= 7 && !s_hosting) {
            s_trackLaps = *p++;
            s_qualifying = *p++;
            s_qualOver = 0;
            s_selfFinish = 0;
            const int late = Get32(&p);
            const int n = (int)(end - p) < RACENET_TRACK - 1 ? (int)(end - p) : RACENET_TRACK - 1;
            memcpy(s_track, p, n);
            s_track[n] = 0;
            s_trackPending = 1;
            s_selfReady = 0;
            s_goPending = late > 0;
            s_lateMs = late;
            s_lateAt = (uint32_t)SDL_GetTicks();
            s_evHead = s_evCount = 0;
            for (int i = 0; i < s_nbPeers; i++) { s_peer[i].Ready = s_peer[i].Finish = s_peer[i].Lap = s_peer[i].Progress = 0; s_peer[i].N = 0; }
            Log_Info("[racenet] the host starts %s, %d lap(s)", s_track, s_trackLaps);
        }
        break;
    case M_READY:
        if (peer) peer->Ready = 1;
        break;
    case M_GO:
        if (!s_hosting) s_goPending = 1;
        break;
    case M_CAR:
        if (peer && end - p >= 4 + 12 + 12 + 8 + 6) {
            T_RN_SAMPLE s;
            s.T = (uint32_t)Get32(&p);
            s.X = Get32(&p); s.Y = Get32(&p); s.Z = Get32(&p);
            s.Alpha = (int16_t)Get16(&p); s.Beta = (int16_t)Get16(&p); s.Gamma = (int16_t)Get16(&p);
            s.Body = (int16_t)Get16(&p); s.Anim = (int16_t)Get16(&p); s.Island = (int16_t)Get16(&p);
            peer->Lap = Get32(&p);
            peer->Progress = Get32(&p);
            s.Speed = Get32(&p);
            s.Flags = (int16_t)Get16(&p);
            // (out of order: an old sample isn't put after a newer one)
            if (peer->N && (int32_t)(s.T - peer->S[peer->Head].T) <= 0) break;
            const uint32_t now = (uint32_t)SDL_GetTicks();
            const int32_t offset = (int32_t)(now - s.T);
            // (the quickest trip seen, let drift up slowly: a clock isn't quite the other's)
            if (!peer->HasOffset || offset < peer->Offset) { peer->Offset = offset; peer->HasOffset = 1; }
            else if ((s.T & 31) == 0) peer->Offset++;
            peer->Head = peer->N ? (peer->Head + 1) % RACENET_SAMPLES : 0;
            peer->S[peer->Head] = s;
            if (peer->N < RACENET_SAMPLES) peer->N++;
            peer->HeardAt = now;
        }
        break;
    case M_FINISH:
        if (peer && end - p >= 4) peer->Finish = Get32(&p);
        break;
    case M_STAGE:
        if (!s_hosting && end - p >= 7) {
            const int stage = *p++;
            const int ms = Get32(&p);
            const int track = Get16(&p);
            if (stage != s_stage) StageBegins(stage);
            s_stage = stage; s_stageMs = ms; s_stageTrack = track;
            s_stageAt = (uint32_t)SDL_GetTicks();
        }
        break;
    case M_VOTE:
        // (the track in two bytes since the shared tracks, 2026-11-03 -- one from a game before them)
        if (peer && end - p >= 2) peer->Vote = (p[0] | p[1] << 8) + 1;
        else if (peer && end - p >= 1) peer->Vote = *p + 1;
        break;
    case M_CHOSEN:
        if (peer) peer->Chosen = 1;
        break;
    case M_INRACE:
        if (peer && end - p >= 1) peer->InRace = *p;
        break;
    case M_GRID:
        if (!s_hosting && end - p >= 1) {
            int n = *p++;
            s_gridN = 0;
            while (n-- > 0 && end - p >= 8 && s_gridN <= RACENET_MAX_OTHERS) {
                s_grid[s_gridN].Id = (uint32_t)Get32(&p);
                s_grid[s_gridN].Ms = Get32(&p);
                s_gridN++;
            }
        }
        break;
    case M_QDONE:
        if (!s_hosting) s_qualOver = 1;
        break;
    case M_CHAT:
        if (peer && end > p) ChatAdd(peer->Name, (const char *)p, (int)(end - p));
        break;
    case M_STORY:
        if (end - p >= 3) {
            const int kind = *p++;
            const int cube = Get16(&p);
            if (kind == RN_STORY_LOAD) {
                int n = (int)(end - p);
                if (n >= RACENET_STORY_PATH) n = RACENET_STORY_PATH - 1;
                memcpy(s_storyLoad, p, n);
                s_storyLoad[n] = 0;
                s_storyLoadCube = cube;
                s_storyLoadNew = 1;
            } else if (kind == RN_STORY_VARS && end - p >= 2 * RACENET_STORY_VARS + RACENET_STORY_CUBE_VARS) {
                for (int i = 0; i < RACENET_STORY_VARS; i++) s_storyVars[i] = (int16_t)Get16(&p);
                memcpy(s_storyCubeVars, p, RACENET_STORY_CUBE_VARS);
                s_storyVarsCube = cube;
                s_storyVarsNew = 1;
            }
        }
        break;
    default:
        break;
    }
}

// (the host: all of them at the start, or waited for long enough)
static void GoWhenReady(uint32_t now) {
    if (!s_hosting || !s_racing || s_goSent || !s_selfReady) return;
    int ready = 1;
    for (int i = 0; i < s_nbPeers; i++) if (!s_peer[i].Ready && !s_peer[i].Pending) ready = 0;
    if (!ready && now - s_announcedAt < RACENET_GO_WAIT_MS) return;
    const uint8_t b = M_GO;
    NetKit_Broadcast(s_kit, &b, 1, 1);
    s_goSent = s_goPending = 1;
    s_racing = 0;
    s_live = 1;
    s_wentAt = now;
    Log_Info("[racenet] go%s", ready ? "" : " (a player not ready given up on)");
}

// (the host, qualifying: everyone over the line, the others given a while after the first, or as long as it can go on)
static void QualifyingWatch(uint32_t now) {
    if (!s_hosting || !s_qualifying || s_qualOver || !s_goSent) return;
    int out = !s_selfFinish, over = s_selfFinish != 0;
    for (int i = 0; i < s_nbPeers; i++) {
        if (s_peer[i].Pending) continue;
        if (s_peer[i].Finish) over = 1;
        else out++;
    }
    if (over && !s_firstOverAt) s_firstOverAt = now;
    if (out && !(s_firstOverAt && now - s_firstOverAt >= RACENET_QUAL_AFTER_MS) && now - s_wentAt < RACENET_QUAL_MOST_MS) return;
    s_qualOver = 1;
    const uint8_t b = M_QDONE;
    NetKit_Broadcast(s_kit, &b, 1, 1);
    Log_Info("[racenet] qualifying over, %d still out", out);
}

static int SDLCALL Worker(void *unused) {
    (void)unused;
    static uint8_t buffer[NETKIT_MSG_MAX];
    while (!SDL_GetAtomicInt(&s_quit)) {
        SDL_LockMutex(s_lock);
        if (s_kit) {
            if (NetKit_Poll(s_kit) < 0 && !s_error[0]) snprintf(s_error, sizeof(s_error), "%s", NetKit_LastError(s_kit));
            NetKitEvent e;
            while (NetKit_NextEvent(s_kit, &e)) {
                // (the first word on it: a host gone is followed by netkit's join window running out, which says nothing)
                if (e.type != NETKIT_EVENT_REFUSED && e.type != NETKIT_EVENT_CLOSED) continue;
                if (!s_error[0]) {
                    if (e.type == NETKIT_EVENT_REFUSED) snprintf(s_error, sizeof(s_error), RaceTx("The host refused: %s"), RaceTx_Line(NetKit_RefuseText(e.reason)));
                    else snprintf(s_error, sizeof(s_error), "%s", s_hosting ? "The game closed" : "The host left");
                    Log_Warn("[racenet] %s", s_error);
                }
                if (!s_hosting) s_nbPeers = 0;
            }
            if (NetKit_Connected(s_kit) || s_hosting) SyncMembers();
            NetKitMessage m;
            while (NetKit_NextMessage(s_kit, &m, buffer, sizeof(buffer))) Take(&m);
            const uint32_t now = (uint32_t)SDL_GetTicks();
            if (s_hosting)
                for (int i = 0; i < s_nbPeers; i++) {
                    if (s_peer[i].Pending && now - s_peer[i].AskedAt > RACENET_ASK_MS) Turn(&s_peer[i], NETKIT_REFUSE_TIMEOUT, "no password given");
                    Admit(&s_peer[i], now);
                }
            if (now - s_pingAt >= RACENET_PING_MS) {
                uint8_t b[5], *p = b;
                s_pingAt = now;
                *p++ = M_PING;
                Put32(&p, (int32_t)now);
                for (int i = 0; i < s_nbPeers; i++) NetKit_Send(s_kit, s_peer[i].Id, b, 5, 0);
            }
            GoWhenReady(now);
            QualifyingWatch(now);
        }
        SDL_UnlockMutex(s_lock);
        SDL_Delay(RACENET_POLL_MS);
    }
    return 0;
}

static int Begin(void) {
    if (!s_lock) s_lock = SDL_CreateMutex();
    if (!s_lock) { snprintf(s_error, sizeof(s_error), "%s", "No lock to run the network with"); return 0; }
    s_nbPeers = 0; s_error[0] = 0;
    s_selfReady = s_goSent = s_goPending = s_racing = s_trackPending = s_live = s_lateMs = s_asked = s_evHead = s_evCount = 0;
    s_stage = RACENET_STAGE_LOBBY; s_stageMs = 0; s_stageTrack = -1;
    s_selfVote = s_selfChosen = s_selfFinish = s_qualifying = s_qualOver = s_gridN = 0;
    s_firstOverAt = 0;
    s_chatN = 0;
    s_turned[0] = s_hostVersion[0] = 0;
    memset(&s_own, 0, sizeof(s_own));
    SDL_SetAtomicInt(&s_quit, 0);
    s_thread = SDL_CreateThread(Worker, "racenet", NULL);
    return s_thread != NULL;
}

void RaceNet_SetGame(uint32_t content, const char *version) {
    s_content = content;
    snprintf(s_version, sizeof(s_version), "%s", version);
}

static unsigned short s_hostPort = RACENET_PORT;

int RaceNet_Port(void) { return s_hostPort; }

int RaceNet_Host(const char *name, const char *password, unsigned short port) {
    RaceNet_Stop();
    snprintf(s_password, sizeof(s_password), "%s", password);
    s_hostPort = port;
    struct NetKit *kit = NetKit_Host(port, name);
    if (!kit) { snprintf(s_error, sizeof(s_error), RaceTx("Port %d is in use on this PC"), (int)port); Log_Warn("[racenet] %s", s_error); return 0; }
    s_kit = kit; s_hosting = 1;
    snprintf(s_name, sizeof(s_name), "%s", name);
    if (!Begin()) { RaceNet_Stop(); return 0; }
    NetUpnp_Open(port);
    if (NetUpnp_Ipv6(s_ipv6, sizeof(s_ipv6))) Log_Info("[racenet] this PC's IPv6 address: %s", s_ipv6);
    Log_Info("[racenet] hosting as %s on UDP port %d", name, (int)port);
    return 1;
}

int RaceNet_HostLocal(const char *name, unsigned short port) {
    RaceNet_Stop();
    s_password[0] = 0;
    struct NetKit *kit = NetKit_Host(port, name);
    if (!kit) { snprintf(s_error, sizeof(s_error), RaceTx("Port %d is in use on this PC"), port); Log_Warn("[racenet] %s", s_error); return 0; }
    s_kit = kit; s_hosting = 1; s_local = 1;
    snprintf(s_name, sizeof(s_name), "%s", name);
    if (!Begin()) { RaceNet_Stop(); return 0; }
    Log_Info("[racenet] two players at this PC, on port %d", port);
    return 1;
}

int RaceNet_Local(void) { return s_kit != NULL && s_local; }

// (Story Mode with two players: player 2's game started as Zoe -- LBA2_STORY_ZOE, RACEGAME.CPP StoryZoePage)
static int s_spawnStory = 0;
void RaceNet_SpawnStory(int on) { s_spawnStory = on ? 1 : 0; }
int RaceNet_SpawnPlayer2(unsigned short port, const char *userDir, int x, int y, int w, int h, int resW, int resH, int pad, int titled) {
    char exe[1024], text[64], res[32];
#ifdef _WIN32
    if (!GetModuleFileNameA(NULL, exe, sizeof(exe))) return 0;
#else
    snprintf(exe, sizeof(exe), "/proc/self/exe");
#endif
    snprintf(res, sizeof(res), "%dx%d", resW, resH);
    // (the music once: the second game is silent. And a test's way to reach it: LBA2_P2_LISTEN)
    const char *listen = getenv("LBA2_P2_LISTEN");
    const char *args[14];
    int n = 0;
    args[n++] = exe; args[n++] = "--user-dir"; args[n++] = userDir; args[n++] = "--resolution"; args[n++] = res; args[n++] = "--no-audio"; args[n++] = "--ignore-focus";
    if (listen) { args[n++] = "--listen"; args[n++] = listen; }
    // (a test's: player 2's game headless too -- LBA2_P2_HEADLESS)
    if (getenv("LBA2_P2_HEADLESS")) args[n++] = "--headless";
    args[n] = NULL;
    SDL_Environment *env = SDL_CreateEnvironment(true);
    if (!env) return 0;
    snprintf(text, sizeof(text), "%d", port);
    SDL_SetEnvironmentVariable(env, "LBA2_PLAYER2", text, true);
    if (s_spawnStory) SDL_SetEnvironmentVariable(env, "LBA2_STORY_ZOE", "1", true);
    else SDL_UnsetEnvironmentVariable(env, "LBA2_STORY_ZOE");
    snprintf(text, sizeof(text), "%d,%d,%d,%d", x, y, w, h);
    SDL_SetEnvironmentVariable(env, "LBA2_WINDOW_RECT", text, true);
    if (titled) SDL_SetEnvironmentVariable(env, "LBA2_WINDOW_TITLED", "1", true);
    snprintf(text, sizeof(text), "%d", pad);
    SDL_SetEnvironmentVariable(env, "LBA2_PAD", text, true);
#ifdef _WIN32
    // (the keyboard is shared while this game, or the second's, is the one in front: RaceNet_SharedKeys)
    snprintf(text, sizeof(text), "%lu", (unsigned long)GetCurrentProcessId());
    SDL_SetEnvironmentVariable(env, "LBA2_P1_PID", text, true);
#endif
    // (its pad heard without the keyboard's focus, which stays with the first player)
    SDL_SetEnvironmentVariable(env, "SDL_JOYSTICK_ALLOW_BACKGROUND_EVENTS", "1", true);
    SDL_PropertiesID props = SDL_CreateProperties();
    SDL_SetPointerProperty(props, SDL_PROP_PROCESS_CREATE_ARGS_POINTER, (void *)args);
    SDL_SetPointerProperty(props, SDL_PROP_PROCESS_CREATE_ENVIRONMENT_POINTER, env);
    SDL_SetBooleanProperty(props, SDL_PROP_PROCESS_CREATE_BACKGROUND_BOOLEAN, true);
    SDL_Process *process = SDL_CreateProcessWithProperties(props);
    SDL_DestroyProperties(props);
    SDL_DestroyEnvironment(env);
    if (!process) { snprintf(s_error, sizeof(s_error), "Player 2's game wouldn't start"); Log_Warn("[racenet] %s: %s", s_error, SDL_GetError()); return 0; }
    // (it goes by itself when this game's session ends: the host gone)
    SDL_DestroyProcess(process);
    Log_Info("[racenet] player 2's game started, %s at %d,%d %dx%d, pad %d", res, x, y, w, h, pad);
    return 1;
}

int RaceNet_Join(const char *address, const char *name) {
    RaceNet_Stop();
    char host[128];
    int port = RACENET_PORT;
    snprintf(host, sizeof(host), "%s", address);
    // (an IPv6 address has colons of its own: [2001:db8::1]:21997, or bare with the usual port)
    if (host[0] == '[') {
        char *shut = strchr(host, ']');
        if (shut) {
            if (shut[1] == ':') port = atoi(shut + 2);
            *shut = 0;
            memmove(host, host + 1, strlen(host + 1) + 1);
        }
    } else {
        char *colon = strchr(host, ':');
        if (colon && colon == strrchr(host, ':')) { port = atoi(colon + 1); *colon = 0; }
    }
    if (!host[0] || port <= 0 || port > 65535) { snprintf(s_error, sizeof(s_error), "%s", "That address can't be right"); return 0; }
    struct NetKit *kit = NetKit_Join(host, (unsigned short)port, name);
    if (!kit) { snprintf(s_error, sizeof(s_error), RaceTx("%s isn't an address that can be reached"), host); Log_Warn("[racenet] %s", s_error); return 0; }
    s_kit = kit; s_hosting = 0;
    snprintf(s_name, sizeof(s_name), "%s", name);
    if (!Begin()) { RaceNet_Stop(); return 0; }
    Log_Info("[racenet] joining %s:%d as %s", host, port, name);
    return 1;
}

void RaceNet_Stop(void) {
    if (s_thread) {
        SDL_SetAtomicInt(&s_quit, 1);
        SDL_WaitThread(s_thread, NULL);
        s_thread = NULL;
    }
    if (s_kit) {
        const int hosted = s_hosting;
        NetKit_Stop(s_kit);
        s_kit = NULL;
        if (hosted) NetUpnp_Close();
        Log_Info("[racenet] stopped");
    }
    s_hosting = 0; s_local = 0; s_nbPeers = 0; s_ipv6[0] = 0;
}

int RaceNet_On(void) { return s_kit != NULL; }
int RaceNet_IsHost(void) { return s_kit != NULL && s_hosting; }

int RaceNet_Connected(void) {
    if (!s_kit) return 0;
    SDL_LockMutex(s_lock);
    const int on = s_hosting || NetKit_Connected(s_kit);
    SDL_UnlockMutex(s_lock);
    return on;
}

const char *RaceNet_Error(void) { return s_error; }

const char *RaceNet_Ipv6(void) { return s_hosting ? s_ipv6 : ""; }

int RaceNet_Router(int *ok, char *text, int textSize, char *outside, int outsideSize, char *inside, int insideSize) {
    return NetUpnp_Result(ok, text, textSize, outside, outsideSize, inside, insideSize);
}

int RaceNet_Others(void) {
    if (!s_kit) return 0;
    SDL_LockMutex(s_lock);
    const int n = s_nbPeers;
    SDL_UnlockMutex(s_lock);
    return n;
}

int RaceNet_Other(int i, T_RACENET_PLAYER *out) {
    if (!s_kit) return 0;
    SDL_LockMutex(s_lock);
    const int ok = i >= 0 && i < s_nbPeers;
    if (ok) {
        const T_RN_PEER *p = &s_peer[i];
        snprintf(out->Name, sizeof(out->Name), "%s", p->Name);
        out->Ready = p->Ready; out->Finish = p->Finish; out->Lap = p->Lap; out->Progress = p->Progress; out->Pending = p->Pending; out->Id = p->Id;
        out->Vote = p->Vote - 1; out->Chosen = p->Chosen; out->InRace = p->InRace;
    }
    SDL_UnlockMutex(s_lock);
    return ok;
}

void RaceNet_Announce(const char *track, int laps, int qualifying) {
    if (!s_kit || !s_hosting) return;
    SDL_LockMutex(s_lock);
    snprintf(s_track, sizeof(s_track), "%s", track);
    s_trackLaps = laps;
    s_qualifying = qualifying; s_qualOver = 0; s_selfFinish = 0; s_firstOverAt = 0;
    for (int i = 0; i < s_nbPeers; i++) { s_peer[i].Ready = s_peer[i].Finish = s_peer[i].Lap = s_peer[i].Progress = 0; s_peer[i].N = 0; }
    s_selfReady = s_goSent = s_goPending = s_live = s_evHead = s_evCount = 0;
    s_racing = 1;
    s_announcedAt = (uint32_t)SDL_GetTicks();
    SendTrack(0, 0);
    SDL_UnlockMutex(s_lock);
    Log_Info("[racenet] %s, %d lap(s), announced to %d player(s)", track, laps, s_nbPeers);
}

int RaceNet_Announced(char *track, int size, int *laps, int *qualifying) {
    if (!s_kit) return 0;
    SDL_LockMutex(s_lock);
    const int got = s_trackPending;
    if (got) { snprintf(track, size, "%s", s_track); *laps = s_trackLaps; *qualifying = s_qualifying; s_trackPending = 0; }
    SDL_UnlockMutex(s_lock);
    return got;
}

void RaceNet_Ready(void) {
    if (!s_kit) return;
    SDL_LockMutex(s_lock);
    if (!s_selfReady) {
        s_selfReady = 1;
        if (!s_hosting) { const uint8_t b = M_READY; NetKit_Broadcast(s_kit, &b, 1, 1); }
        Log_Info("[racenet] ready at the start");
    }
    SDL_UnlockMutex(s_lock);
}

int RaceNet_Go(void) {
    if (!s_kit) return 0;
    SDL_LockMutex(s_lock);
    const int go = s_goPending;
    s_goPending = 0;
    if (go) s_stallsAtGo = Timer_StallsDropped();
    // (joined late: its race began this long ago -- a time is from the race's go, every player's)
    if (go && s_lateMs) { s_lateMs += (int)((uint32_t)SDL_GetTicks() - s_lateAt); s_lateAt = (uint32_t)SDL_GetTicks(); }
    SDL_UnlockMutex(s_lock);
    return go;
}

int RaceNet_Late(void) { return s_kit != NULL && s_lateMs > 0; }

void RaceNet_RaceOver(void) {
    if (!s_kit) return;
    SDL_LockMutex(s_lock);
    s_live = 0;
    SDL_UnlockMutex(s_lock);
}

uint32_t RaceNet_SelfId(void) {
    if (!s_kit) return 0;
    SDL_LockMutex(s_lock);
    const uint32_t id = NetKit_LocalId(s_kit);
    SDL_UnlockMutex(s_lock);
    return id;
}

int RaceNet_Slot(void) {
    if (!s_kit) return 0;
    SDL_LockMutex(s_lock);
    const uint32_t self = NetKit_LocalId(s_kit);
    int slot = 0;
    for (int i = 0; i < s_nbPeers; i++) if (s_peer[i].Id < self) slot++;
    // (a grid dealt: its place on that, after those on it if it came too late for it. Qualifying, each on their own road: all from one place)
    if (s_gridN) {
        int place = -1;
        for (int i = 0; i < s_gridN; i++) if (s_grid[i].Id == self) place = i;
        slot = place >= 0 ? place : s_gridN + slot;
    }
    if (s_qualifying) slot = 0;
    SDL_UnlockMutex(s_lock);
    return slot;
}

void RaceNet_SetStage(int stage, int ms, int track) {
    if (!s_kit || !s_hosting) return;
    SDL_LockMutex(s_lock);
    if (stage != s_stage) StageBegins(stage);
    s_stage = stage; s_stageMs = ms; s_stageTrack = track;
    s_stageAt = (uint32_t)SDL_GetTicks();
    SendStage(0, s_stageAt);
    SDL_UnlockMutex(s_lock);
}

int RaceNet_Stage(int *msLeft, int *track) {
    if (!s_kit) return RACENET_STAGE_LOBBY;
    SDL_LockMutex(s_lock);
    const int left = s_stageMs - (int)((uint32_t)SDL_GetTicks() - s_stageAt), stage = s_stage;
    if (msLeft) *msLeft = left > 0 ? left : 0;
    if (track) *track = s_stageTrack;
    SDL_UnlockMutex(s_lock);
    return stage;
}

void RaceNet_Vote(int track) {
    if (!s_kit) return;
    uint8_t b[3];
    b[0] = M_VOTE; b[1] = (uint8_t)track; b[2] = (uint8_t)(track >> 8);
    SDL_LockMutex(s_lock);
    s_selfVote = track + 1;
    NetKit_Broadcast(s_kit, b, 3, 1);
    SDL_UnlockMutex(s_lock);
}

int RaceNet_Votes(int *counts, int size, int *players) {
    for (int i = 0; i < size; i++) counts[i] = 0;
    if (!s_kit) return 0;
    SDL_LockMutex(s_lock);
    int voted = 0, can = 1;
    if (s_selfVote > 0 && s_selfVote <= size) { counts[s_selfVote - 1]++; voted++; }
    for (int i = 0; i < s_nbPeers; i++) {
        const T_RN_PEER *p = &s_peer[i];
        if (p->Pending || p->InRace) continue;
        can++;
        if (p->Vote > 0 && p->Vote <= size) { counts[p->Vote - 1]++; voted++; }
    }
    SDL_UnlockMutex(s_lock);
    if (players) *players = can;
    return voted;
}

// ---- Story Mode with two players: player 1's game tells player 2's what to load, and the variables as they are
void RaceNet_StoryLoad(const char *path, int cube) {
    if (!s_kit) return;
    uint8_t b[4 + RACENET_STORY_PATH], *p = b;
    int n = (int)strlen(path);
    if (n >= RACENET_STORY_PATH) n = RACENET_STORY_PATH - 1;
    *p++ = M_STORY;
    *p++ = RN_STORY_LOAD;
    Put16(&p, cube);
    memcpy(p, path, n);
    p += n;
    SDL_LockMutex(s_lock);
    NetKit_Broadcast(s_kit, b, (int)(p - b), 1);
    SDL_UnlockMutex(s_lock);
}

void RaceNet_StoryVars(int cube, const int16_t *vars, const uint8_t *cubeVars) {
    if (!s_kit) return;
    uint8_t b[4 + 2 * RACENET_STORY_VARS + RACENET_STORY_CUBE_VARS], *p = b;
    *p++ = M_STORY;
    *p++ = RN_STORY_VARS;
    Put16(&p, cube);
    for (int i = 0; i < RACENET_STORY_VARS; i++) Put16(&p, vars[i]);
    memcpy(p, cubeVars, RACENET_STORY_CUBE_VARS);
    p += RACENET_STORY_CUBE_VARS;
    SDL_LockMutex(s_lock);
    NetKit_Broadcast(s_kit, b, (int)(p - b), 1);
    SDL_UnlockMutex(s_lock);
}

int RaceNet_TakeStoryLoad(char *path, int size, int *cube) {
    if (!s_kit) return 0;
    SDL_LockMutex(s_lock);
    const int got = s_storyLoadNew;
    if (got) { snprintf(path, size, "%s", s_storyLoad); *cube = s_storyLoadCube; s_storyLoadNew = 0; }
    SDL_UnlockMutex(s_lock);
    return got;
}

int RaceNet_TakeStoryVars(int *cube, int16_t *vars, uint8_t *cubeVars) {
    if (!s_kit) return 0;
    SDL_LockMutex(s_lock);
    const int got = s_storyVarsNew;
    if (got) {
        *cube = s_storyVarsCube;
        memcpy(vars, s_storyVars, sizeof(s_storyVars));
        memcpy(cubeVars, s_storyCubeVars, sizeof(s_storyCubeVars));
        s_storyVarsNew = 0;
    }
    SDL_UnlockMutex(s_lock);
    return got;
}

void RaceNet_Say(const char *text) {
    if (!s_kit || !text[0]) return;
    uint8_t b[1 + RACENET_CHAT];
    int n = (int)strlen(text);
    if (n > RACENET_CHAT) n = RACENET_CHAT;
    b[0] = M_CHAT;
    memcpy(b + 1, text, n);
    SDL_LockMutex(s_lock);
    ChatAdd(s_name, text, n);
    NetKit_Broadcast(s_kit, b, 1 + n, 1);
    SDL_UnlockMutex(s_lock);
}

int RaceNet_ChatLine(int i, char *out, int size) {
    if (!s_kit) return 0;
    SDL_LockMutex(s_lock);
    const int held = s_chatN < RACENET_CHAT_LINES ? s_chatN : RACENET_CHAT_LINES;
    const int ok = i >= 0 && i < held;
    if (ok) snprintf(out, size, "%s", s_chat[(s_chatN - held + i) % RACENET_CHAT_LINES]);
    SDL_UnlockMutex(s_lock);
    return ok;
}

void RaceNet_CarChosen(void) {
    if (!s_kit) return;
    const uint8_t b = M_CHOSEN;
    SDL_LockMutex(s_lock);
    s_selfChosen = 1;
    NetKit_Broadcast(s_kit, &b, 1, 1);
    SDL_UnlockMutex(s_lock);
}

int RaceNet_CarsChosen(void) {
    if (!s_kit) return 0;
    SDL_LockMutex(s_lock);
    int all = s_selfChosen;
    for (int i = 0; i < s_nbPeers; i++) if (!s_peer[i].Chosen && !s_peer[i].Pending && !s_peer[i].InRace) all = 0;
    SDL_UnlockMutex(s_lock);
    return all;
}

void RaceNet_InRace(int on) {
    if (!s_kit) return;
    uint8_t b[2];
    b[0] = M_INRACE; b[1] = (uint8_t)on;
    SDL_LockMutex(s_lock);
    NetKit_Broadcast(s_kit, b, 2, 1);
    SDL_UnlockMutex(s_lock);
}

int RaceNet_QualifyingOver(void) {
    if (!s_kit) return 0;
    SDL_LockMutex(s_lock);
    const int over = s_qualOver;
    SDL_UnlockMutex(s_lock);
    return over;
}

void RaceNet_DealGrid(int byTimes) {
    if (!s_kit || !s_hosting) return;
    uint8_t b[2 + (RACENET_MAX_OTHERS + 1) * 8], *p = b;
    SDL_LockMutex(s_lock);
    int n = 0;
    s_grid[n].Id = NetKit_LocalId(s_kit);
    s_grid[n++].Ms = byTimes ? s_selfFinish : 0;
    for (int i = 0; i < s_nbPeers && n <= RACENET_MAX_OTHERS; i++)
        if (!s_peer[i].Pending) { s_grid[n].Id = s_peer[i].Id; s_grid[n++].Ms = byTimes ? s_peer[i].Finish : 0; }
    // (dealt, then the fastest first: those with no time, and any tie, in the order dealt)
    uint32_t seed = (uint32_t)SDL_GetPerformanceCounter();
    for (int i = n - 1; i > 0; i--) {
        seed = seed * 1664525u + 1013904223u;
        const int k = (int)((seed >> 16) % (uint32_t)(i + 1));
        const T_RN_GRID t = s_grid[i]; s_grid[i] = s_grid[k]; s_grid[k] = t;
    }
    if (byTimes)
        for (int i = 1; i < n; i++) {
            const T_RN_GRID t = s_grid[i];
            int k = i;
            while (k > 0 && (t.Ms && (!s_grid[k - 1].Ms || t.Ms < s_grid[k - 1].Ms))) { s_grid[k] = s_grid[k - 1]; k--; }
            s_grid[k] = t;
        }
    s_gridN = n;
    *p++ = M_GRID;
    *p++ = (uint8_t)n;
    for (int i = 0; i < n; i++) { Put32(&p, (int32_t)s_grid[i].Id); Put32(&p, s_grid[i].Ms); }
    NetKit_Broadcast(s_kit, b, (int)(p - b), 1);
    SDL_UnlockMutex(s_lock);
    Log_Info("[racenet] the grid %s, %d player(s)", byTimes ? "from the qualifying times" : "dealt at random", n);
}

int RaceNet_GridOf(int i, char *name, int size, int *ms) {
    if (!s_kit) return 0;
    SDL_LockMutex(s_lock);
    const int ok = i >= 0 && i < s_gridN;
    if (ok) {
        const T_RN_PEER *p = PeerOf(s_grid[i].Id);
        snprintf(name, size, "%s", p ? p->Name : s_grid[i].Id == NetKit_LocalId(s_kit) ? s_name : "?");
        *ms = s_grid[i].Ms;
    }
    SDL_UnlockMutex(s_lock);
    return ok;
}

int RaceNet_PasswordAsked(void) {
    if (!s_kit) return 0;
    SDL_LockMutex(s_lock);
    const int asked = s_asked;
    s_asked = 0;
    SDL_UnlockMutex(s_lock);
    return asked;
}

void RaceNet_SendPassword(const char *password) {
    if (!s_kit) return;
    uint8_t b[5], *p = b;
    SDL_LockMutex(s_lock);
    *p++ = M_PASS;
    Put32(&p, (int32_t)PasswordHash(s_nonce, password));
    NetKit_Broadcast(s_kit, b, 5, 1);
    SDL_UnlockMutex(s_lock);
}

const char *RaceNet_Turned(void) { return s_turned; }

void RaceNet_SendEvent(const T_RACENET_EVENT *e) {
    if (!s_kit) return;
    uint8_t b[32], *p = b;
    *p++ = M_EVENT;
    *p++ = (uint8_t)e->Type;
    Put16(&p, e->A); Put16(&p, e->B);
    Put32(&p, e->X); Put32(&p, e->Y); Put32(&p, e->Z);
    Put32(&p, (int32_t)e->Target);
    SDL_LockMutex(s_lock);
    NetKit_Broadcast(s_kit, b, (int)(p - b), 1);
    SDL_UnlockMutex(s_lock);
}

int RaceNet_NextEvent(T_RACENET_EVENT *out) {
    if (!s_kit) return 0;
    SDL_LockMutex(s_lock);
    const int got = s_evCount > 0;
    if (got) { *out = s_events[s_evHead]; s_evHead = (s_evHead + 1) % RACENET_EVENTS; s_evCount--; }
    SDL_UnlockMutex(s_lock);
    return got;
}

// The second player's keys, by where they are on the keyboard whatever its letters: W A S D, Q the item, E the handbrake, R the view. The second game never
// has the keyboard's focus, so it asks Windows; only with one of the two games in front, or it would drive on what's typed elsewhere.
#ifdef _WIN32
// A key of the game's (an SDL scancode, as lba2.cfg keeps them) as Windows names it, for GetAsyncKeyState: 0 for one it has no name for
static int VirtualKeyOf(U32 sc) {
    if (sc >= 4 && sc <= 29) return 'A' + (int)(sc - 4);
    if (sc >= 30 && sc <= 38) return '1' + (int)(sc - 30);
    if (sc == 39) return '0';
    if (sc >= 58 && sc <= 69) return VK_F1 + (int)(sc - 58);
    if (sc >= 89 && sc <= 97) return VK_NUMPAD1 + (int)(sc - 89);
    switch (sc) {
    case 40: return VK_RETURN;
    case 41: return VK_ESCAPE;
    case 42: return VK_BACK;
    case 43: return VK_TAB;
    case 44: return VK_SPACE;
    case 45: return VK_OEM_MINUS;
    case 46: return VK_OEM_PLUS;
    case 47: return VK_OEM_4;
    case 48: return VK_OEM_6;
    case 49: return VK_OEM_5;
    case 51: return VK_OEM_1;
    case 52: return VK_OEM_7;
    case 53: return VK_OEM_3;
    case 54: return VK_OEM_COMMA;
    case 55: return VK_OEM_PERIOD;
    // (the key by right Shift, / on most keyboards: by where it is, whatever the layout calls it -- as before)
    case 56: return (int)MapVirtualKeyA(0x35, MAPVK_VSC_TO_VK);
    case 73: return VK_INSERT;
    case 74: return VK_HOME;
    case 75: return VK_PRIOR;
    case 76: return VK_DELETE;
    case 77: return VK_END;
    case 78: return VK_NEXT;
    case 79: return VK_RIGHT;
    case 80: return VK_LEFT;
    case 81: return VK_DOWN;
    case 82: return VK_UP;
    case 84: return VK_DIVIDE;
    case 85: return VK_MULTIPLY;
    case 86: return VK_SUBTRACT;
    case 87: return VK_ADD;
    case 88: return VK_RETURN;
    case 98: return VK_NUMPAD0;
    case 99: return VK_DECIMAL;
    case 224: return VK_LCONTROL;
    case 225: return VK_LSHIFT;
    case 226: return VK_LMENU;
    case 228: return VK_RCONTROL;
    case 229: return VK_RSHIFT;
    case 230: return VK_RMENU;
    }
    return 0;
}
#endif

int RaceNet_SharedKeys(void) {
#ifdef _WIN32
    static DWORD first = 0;
    if (!first) { const char *pid = getenv("LBA2_P1_PID"); first = pid ? (DWORD)strtoul(pid, NULL, 10) : 1; }
    DWORD front = 0;
    GetWindowThreadProcessId(GetForegroundWindow(), &front);
    if (front != first && front != GetCurrentProcessId()) return 0;
    // (the keyboard's right, for the player on the right: player 2's keys as set -- INPUT_BINDINGS.H TwoKeys rows 7-13, Options > Controls,
    // "Two players, one keyboard"; by default the arrows, right Ctrl, right Shift and the key by them, / on most keyboards)
    static const int bits[TWO_ROWS] = {RACENET_KEY_UP, RACENET_KEY_DOWN, RACENET_KEY_LEFT, RACENET_KEY_RIGHT, RACENET_KEY_ITEM, RACENET_KEY_HANDBRAKE,
                                       RACENET_KEY_VIEW};
    int down = 0;
    for (int i = 0; i < TWO_ROWS; i++) {
        const U32 keys[2] = {TwoKeys[TWO_ROWS + i].Key1, TwoKeys[TWO_ROWS + i].Key2};
        for (int k = 0; k < 2; k++) {
            const int vk = keys[k] ? VirtualKeyOf(keys[k]) : 0;
            if (vk && (GetAsyncKeyState(vk) & 0x8000)) down |= bits[i];
        }
    }
    return down;
#else
    return 0;
#endif
}

void RaceNet_SendCar(const T_RACENET_CAR *car) {
    if (!s_kit) return;
    uint8_t b[72], *p = b;
    *p++ = M_CAR;
    Put32(&p, (int32_t)(uint32_t)SDL_GetTicks());
    Put32(&p, car->X); Put32(&p, car->Y); Put32(&p, car->Z);
    Put16(&p, car->Alpha); Put16(&p, car->Beta); Put16(&p, car->Gamma);
    Put16(&p, car->Body); Put16(&p, car->Anim); Put16(&p, car->Island);
    Put32(&p, car->Lap); Put32(&p, car->Progress);
    Put32(&p, car->Speed); Put16(&p, car->Flags);
    SDL_LockMutex(s_lock);
    s_own = *car;
    NetKit_Broadcast(s_kit, b, (int)(p - b), 0);
    SDL_UnlockMutex(s_lock);
}

// (angles go round at 4096: the short way between two)
static int16_t Between(int a, int b, double t) {
    int d = (b - a) & 4095;
    if (d > 2048) d -= 4096;
    return (int16_t)(((int)(a + d * t)) & 4095);
}

int RaceNet_CarOf(int i, T_RACENET_CAR *out) {
    if (!s_kit) return 0;
    int ok = 0;
    SDL_LockMutex(s_lock);
    if (i >= 0 && i < s_nbPeers && s_peer[i].N) {
        T_RN_PEER *p = &s_peer[i];
        const uint32_t now = (uint32_t)SDL_GetTicks();
        if (now - p->HeardAt < RACENET_QUIET_MS) {
            const uint32_t at = now - (uint32_t)p->Offset + (uint32_t)(p->Rtt / 2) - RACENET_DELAY_MS;
            const T_RN_SAMPLE *newer = &p->S[p->Head], *older = newer;
            // (the two samples either side of the moment; at the newest, or before the oldest, that one)
            for (int k = 1; k < p->N; k++) {
                older = &p->S[(p->Head + RACENET_SAMPLES - k) % RACENET_SAMPLES];
                if ((int32_t)(older->T - at) <= 0) break;
                newer = older;
            }
            double t = 0;
            if (newer != older && newer->T != older->T && (int32_t)(at - older->T) > 0) {
                // (past the newest, on as it was going, so far)
                int32_t past = (int32_t)(at - older->T);
                const int32_t most = (int32_t)(newer->T - older->T) + RACENET_AHEAD_MS;
                if (past > most) past = most;
                t = (double)past / (double)(int32_t)(newer->T - older->T);
            }
            // (a rescue, a teleporter: put there, not slid there -- as a ghost's RACE_GHOST_JUMP)
            const int jumped = abs(newer->X - older->X) > 4096 || abs(newer->Z - older->Z) > 4096;
            if (jumped) t = t < 0.5 ? 0 : 1;
            double x = older->X + (newer->X - older->X) * t, y = older->Y + (newer->Y - older->Y) * t, z = older->Z + (newer->Z - older->Z) * t;
            // (eased from where it was shown: a sample that has it somewhere else than it was going is no jump on the screen)
            if (p->ShownAt && !jumped && fabs(p->ShownX - x) < RACENET_EASE_MOST && fabs(p->ShownZ - z) < RACENET_EASE_MOST) {
                const double keep = exp(-(double)(now - p->ShownAt) / RACENET_EASE_MS);
                const double since = now - p->ShownAt, span = newer->T != older->T ? (double)(int32_t)(newer->T - older->T) : 0;
                // (where it was shown, gone on as the car is going, against where it should be)
                const double sx = p->ShownX + (span > 0 ? (newer->X - older->X) / span * since : 0), sz = p->ShownZ + (span > 0 ? (newer->Z - older->Z) / span * since : 0);
                x += (sx - x) * keep; z += (sz - z) * keep; y += (p->ShownY - y) * keep;
            }
            p->ShownX = x; p->ShownY = y; p->ShownZ = z; p->ShownAt = now;
            out->X = (int32_t)x;
            out->Y = (int32_t)y;
            out->Z = (int32_t)z;
            out->Alpha = Between(older->Alpha, newer->Alpha, t);
            out->Beta = Between(older->Beta, newer->Beta, t);
            out->Gamma = Between(older->Gamma, newer->Gamma, t);
            out->Body = newer->Body; out->Anim = newer->Anim; out->Island = newer->Island;
            out->Lap = p->Lap; out->Progress = p->Progress;
            out->Speed = newer->Speed; out->Flags = newer->Flags;
            ok = 1;
        }
    }
    SDL_UnlockMutex(s_lock);
    return ok;
}

// (a test's look at the session: the console's netstatus)
int RaceNet_StatusLine(char *out, int size) {
    int ok = 0;
    char said[220] = "", outside[64] = "", inside[64] = "";
    const int answered = RaceNet_Router(&ok, said, sizeof(said), outside, sizeof(outside), inside, sizeof(inside));
    int used = snprintf(out, size, "net on=%d host=%d connected=%d others=%d error='%s' router=%s ok=%d outside=%s inside=%s said='%s'", RaceNet_On(), RaceNet_IsHost(), RaceNet_Connected(),
                        RaceNet_Others(), s_error, answered ? "answered" : "waiting", ok, outside, inside, said);
    return used;
}

// This game's own time in the race just run (ms; 0: still racing, or none run): kept, as the others' are, until the next race starts.
int RaceNet_SelfFinish(void) {
    if (!s_kit) return 0;
    SDL_LockMutex(s_lock);
    const int ms = s_selfFinish;
    SDL_UnlockMutex(s_lock);
    return ms;
}

void RaceNet_Finished(int ms) {
    if (!s_kit) return;
    ms += s_lateMs + (int)(Timer_StallsDropped() - s_stallsAtGo);       // (this machine stood still; the others' did not)
    uint8_t b[8], *p = b;
    *p++ = M_FINISH;
    Put32(&p, ms);
    SDL_LockMutex(s_lock);
    s_selfFinish = ms;
    NetKit_Broadcast(s_kit, b, (int)(p - b), 1);
    SDL_UnlockMutex(s_lock);
    Log_Info("[racenet] finished in %d ms", ms);
}
