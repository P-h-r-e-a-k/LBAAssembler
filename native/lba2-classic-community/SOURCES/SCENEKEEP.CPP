#include "C_EXTERN.H"

#include "RACEMOD.H"
#include "SAVEGAME.H"
#include "SAVEGAME_LOAD_BOUNDS.H"
#include "SCENEKEEP.H"

#include <SYSTEM/LOG.H>

#include <stdlib.h>
#include <string.h>

/* See SCENEKEEP.H. */

S32 SceneKeep = 0;
S32 SceneKeepIndoors = 0;

/* What Twinsen takes with him out of a scene, as on any change of scene: his
   magic ball and its trail, darts, the Protective spell and lightning. */
#define SCENE_KEEP_HERO_EXTRAS                                                                     \
    (EXTRA_MASK_WEAPON | EXTRA_TRAINEE | EXTRA_PROTECT | EXTRA_FOUDRE_STEP1 | EXTRA_FOUDRE_STEP2 | \
     EXTRA_FOUDRE_STEP3)

#define SCENE_KEEP_ISLAND_NAME 32

#define WATCH_SEVERAL 255 /* T_WATCH Reader: more than one object */
#define WATCH_ASKED 256   /* a scene's first passes seldom ask 50 */
#define WATCH_SET 64      /* nor set 10 */
#define SCENE_KEEP_CLOCKS 2

/* What a scene's scripts did with the game's variables */
typedef struct {
    U8 Whole;                    /* watched since the scene started */
    U8 Reader[MAX_VARS_GAME];    /* read, before anything of the scene's set it: 1 + the object */
    U8 Clock[MAX_VARS_GAME / 8]; /* that object's track, written by it as it goes (StillHolds) */

    /* What the first pass of each object's life asked of the variables, and
       what it set, after which of its questions (From to To in Asked) and
       whether of something else than a variable first (Doubtful) */
    S16 NbAsked;
    S16 NbSet;
    struct {
        S16 Var;
        S16 Found;
    } Asked[WATCH_ASKED];
    struct {
        S16 Var;
        S16 From;
        S16 To;
        S16 Doubtful;
    } Set[WATCH_SET];
} T_WATCH;

typedef struct {
    S32 Cube; /* -1: free */
    S32 Island;
    U32 Checksum;
    U32 Left; /* when it was left, counted in scenes kept */
    U8 Door;  /* left or entered through a door: kept by scene_keep_indoors */

    U8 *Buf; /* SaveContexteScene's bytes */
    S32 Size;

    /* What the scene keeps that the save keeps elsewhere */
    U8 VarCube[MAX_VARS_CUBE];
    U8 LittleKeys;
    U8 AnimateTexture;
    U8 Marks[MAX_OBJETS]; /* the race mod's actors past the cube's edges */

    /* What its objects started from, to know whether it still holds: the game
       variables its scripts read, those they set as they started, all their
       values, and the rest */
    T_WATCH Watch;
    S16 VarGame[MAX_VARS_GAME];
    U8 ItemUsed[MAX_INVENTORY];
    U8 MagicLevel;
    U8 NumBuggy;
    U8 Driving;
    S32 BuggyPlace[MAX_BUGGYS][5];
    char IslandFile[SCENE_KEEP_ISLAND_NAME];
    U32 RaceStamp;
} T_KEPT_SCENE;

extern S32 MemoMove; /* OBJECT.CPP: how Twinsen moves as he leaves */

static T_KEPT_SCENE Kept[SCENE_KEEP_MAX];
static T_KEPT_SCENE Entering; /* the one ChangeCube is entering, out of Kept */
static S32 EnteringKept = FALSE;
/* The one ChangeCube is leaving, written before the scene is cleared and given
   a slot by SceneKeep_Arrive, once the scene entered says whether the crossing
   was a door. */
static T_KEPT_SCENE Leaving;
static S32 LeavingKept = FALSE;
static S32 Resuming = FALSE;
static U32 KeptCount = 0;
static S32 ZoneCube = -1; /* the scene a zone is taking Twinsen into */

void SceneKeep_Zone(S32 cube) {
    ZoneCube = cube;
}

static void Forget(T_KEPT_SCENE *k) {
    free(k->Buf);
    k->Buf = NULL;
    k->Cube = -1;
}

static void ForgetAll(void) {
    S32 i;

    for (i = 0; i < SCENE_KEEP_MAX; i++) {
        if (Kept[i].Buf != NULL)
            Forget(&Kept[i]);
    }
    if (EnteringKept)
        Forget(&Entering);
    EnteringKept = FALSE;
    if (LeavingKept)
        Forget(&Leaving);
    LeavingKept = FALSE;
    Resuming = FALSE;
}

/* Twinsen crosses at its wheel: the scene's own buggy is hidden, or it is not */
static U8 Driving(void) {
    return (U8)(MemoMove == MOVE_BUGGY OR MemoMove == MOVE_BUGGY_MANUAL);
}

static void BuggyPlace(S32 place[MAX_BUGGYS][5]) {
    S32 i;

    for (i = 0; i < MAX_BUGGYS; i++) {
        place[i][0] = ListBuggy[i].X;
        place[i][1] = ListBuggy[i].Y;
        place[i][2] = ListBuggy[i].Z;
        place[i][3] = ListBuggy[i].Cube;
        place[i][4] = ListBuggy[i].Beta;
    }
}

/* The scene Twinsen is in, as its scripts run */
static T_WATCH Watch;
static U8 Begun[MAX_OBJETS]; /* the object's life has made a pass */
static S32 Living = 0;       /* the object whose life runs */
static S32 FirstPass = FALSE;
static S32 PassAsked = 0;      /* Watch.NbAsked as it began */
static S32 Doubt = FALSE;      /* it has asked something else than a variable */
static S32 SceneDoubt = FALSE; /* so has an object's before it */

static void Mark(U8 *vars, S32 var) {
    if (var >= 0 AND var < MAX_VARS_GAME)
        vars[var >> 3] |= (U8)(1 << (var & 7));
}

static S32 Marked(const U8 *vars, S32 var) {
    return (vars[var >> 3] & (1 << (var & 7))) != 0;
}

void SceneKeep_Life(U8 numobj) {
    if (SceneKeep <= 0) {
        Watch.Whole = FALSE; /* turned on later, it has not seen the start */
        return;
    }
    Living = numobj;
    FirstPass = !Begun[numobj];
    Begun[numobj] = TRUE;
    PassAsked = Watch.NbAsked;
    Doubt = FALSE;
}

/* The scene set it itself in a first pass: the index in Set, or -1 */
static S32 SetFirst(const T_WATCH *w, S32 var) {
    S32 i;

    for (i = 0; i < w->NbSet; i++) {
        if (w->Set[i].Var == var)
            return i;
    }
    return -1;
}

void SceneKeep_Reads(S32 var) {
    if (SceneKeep <= 0 OR var < 0 OR var >= MAX_VARS_GAME)
        return;
    if (FirstPass) {
        if (Watch.NbAsked < WATCH_ASKED) {
            Watch.Asked[Watch.NbAsked].Var = (S16)var;
            Watch.Asked[Watch.NbAsked].Found = ListVarGame[var];
            Watch.NbAsked++;
        } else {
            Doubt = TRUE;
        }
    }
    /* One the scene has set itself is the scene's: what it was before does not
       matter to it. */
    if (Watch.Reader[var] == Living + 1 OR Watch.Reader[var] == WATCH_SEVERAL OR SetFirst(&Watch, var) >= 0)
        return;
    Watch.Reader[var] = (U8)(Watch.Reader[var] == 0 ? Living + 1 : WATCH_SEVERAL);
}

void SceneKeep_Asks(S32 func) {
    if (!FirstPass OR func == LF_VAR_GAME OR func == LF_VAR_GAME_W OR func == LF_CHAPTER OR func == LF_USE_INVENTORY)
        return;
    /* The scene's own variables are at 0 as it starts, and then as the objects
       before this one left them. */
    if (func == LF_VAR_CUBE AND !SceneDoubt)
        return;
    /* Where Twinsen comes in, the dice, his behaviour: not the same again */
    Doubt = TRUE;
    SceneDoubt = TRUE;
}

void SceneKeep_Writes(S32 var) {
    if (SceneKeep <= 0 OR !FirstPass OR SetFirst(&Watch, var) >= 0)
        return;
    if (Watch.NbSet >= WATCH_SET) {
        Watch.Whole = FALSE; /* as if not watched: WatchScripts marks what may be set */
        return;
    }
    Watch.Set[Watch.NbSet].Var = (S16)var;
    Watch.Set[Watch.NbSet].From = (S16)PassAsked;
    Watch.Set[Watch.NbSet].To = Watch.NbAsked;
    Watch.Set[Watch.NbSet].Doubtful = (S16)Doubt;
    Watch.NbSet++;
}

void SceneKeep_WritesTrack(S32 var) {
    if (SceneKeep <= 0 OR var < 0 OR var >= MAX_VARS_GAME)
        return;
    if (Watch.Reader[var] == Living + 1)
        Mark(Watch.Clock, var);
    else if (Watch.Reader[var] != 0)
        Watch.Reader[var] = WATCH_SEVERAL;
    SceneKeep_Writes(var);
}

/* A scene starts: nothing of it seen yet. One loaded from a save started before
   it was, unseen. */
static void WatchStart(void) {
    memset(&Watch, 0, sizeof(Watch));
    memset(Begun, 0, sizeof(Begun));
    FirstPass = FALSE;
    Doubt = FALSE;
    SceneDoubt = FALSE;
    Watch.Whole = (U8)(SceneKeep > 0 AND !FlagLoadGame);
}

/* LoadScene reads each script after its S16 size (DISKFUNC.CPP). */
static S32 ScriptSize(const U8 *life) {
    return (S16)(life[-2] | (life[-1] << 8));
}

/* For a scene not watched since it started, all that its life scripts can read
   or set. A script names a variable as the byte after the function or the macro
   that uses it, or as the two bytes after the wide ones, or uses one function's
   own (LF_CHAPTER, and the holomap's flag at LM_SET_HOLO_POS); so marking every
   such run of bytes in the scripts finds them all, with some that are only
   operands besides, which can only make a scene start afresh more often. FALSE
   if a script is not the scene's own, and so has no size to go by. */
static S32 WatchScripts(T_WATCH *w) {
    S32 n, i, size, next, wide;
    U8 *life;

    memset(w, 0, sizeof(*w));
    for (n = 0; n < NbObjets; n++) {
        life = ListObjet[n].PtrLife;
        if (life == NULL)
            continue;
        if (life < PtrScene + 2 OR life > PtrScene + PtrSceneMem)
            return FALSE;
        size = ScriptSize(life);
        if (size < 0 OR size > PtrScene + PtrSceneMem - life)
            return FALSE;
        for (i = 0; i < size; i++) {
            next = i + 1 < size ? life[i + 1] : -1;
            wide = i + 2 < size ? (life[i + 1] | (life[i + 2] << 8)) : -1;
            switch (life[i]) {
            case LF_VAR_GAME:
            case LF_USE_INVENTORY:
            case LM_VAR_GAME_TO_TRACK:
            case LM_SET_VAR_GAME:
            case LM_TRACK_TO_VAR_GAME:
                break;
            case LF_VAR_GAME_W:
            case LM_SET_VAR_GAME_W:
                next = wide;
                break;
            case LF_CHAPTER:
                next = FLAG_CHAPTER;
                break;
            case LM_SET_HOLO_POS:
                next = FLAG_HOLOMAP;
                break;
            default:
                next = -1;
                break;
            }
            if (next >= 0 AND next < MAX_VARS_GAME)
                w->Reader[next] = WATCH_SEVERAL;
        }
    }
    return TRUE;
}

/* Whether a variable the scene set as it started would be set again, starting
   now: what the object's pass asked before setting it was nothing but
   variables, and they are as it found them. */
static S32 SetAgain(const T_WATCH *w, S32 set) {
    S32 i;

    if (w->Set[set].Doubtful)
        return FALSE;
    for (i = w->Set[set].From; i < w->Set[set].To; i++) {
        if (w->Asked[i].Found != ListVarGame[w->Asked[i].Var])
            return FALSE;
    }
    return TRUE;
}

/* A clock of the original's: the travelling merchant's round goes on from scene
   to scene as the label his track is at, which the one object who stands for
   him in each writes in a game variable as it goes, and starts from. Moved on
   while the scene was away, it is no other object's concern: he alone starts
   afresh, where it says, and the rest resume. */
static S32 ClockMoved(const T_KEPT_SCENE *k, S32 var) {
    return Marked(k->Watch.Clock, var) AND k->Watch.Reader[var] != WATCH_SEVERAL AND k->VarGame[var] != ListVarGame[var];
}

/* Whether the world a kept scene's objects started from is still the one they
   would start from now. Says what changed if not, with cubetrace on. */
static S32 StillHolds(const T_KEPT_SCENE *k) {
    S32 place[MAX_BUGGYS][5];
    const char *what = NULL;
    S32 clocks = 0;
    S32 v;

    for (v = 0; v < MAX_VARS_GAME; v++) {
        S32 read = k->Watch.Reader[v];
        S32 set = SetFirst(&k->Watch, v);

        if (k->VarGame[v] == ListVarGame[v])
            continue;
        if (ClockMoved(k, v) AND ++clocks <= SCENE_KEEP_CLOCKS)
            continue;
        if (read OR(set >= 0 AND !SetAgain(&k->Watch, set))) {
            if (DbgCubeTrace)
                Log_Info("[cube] scene %d starts afresh: game variable %d, which its scripts %s, changed since "
                         "it was left (%d, now %d)",
                         (int)NumCube, (int)v, read ? "read" : "set", (int)k->VarGame[v], (int)ListVarGame[v]);
            return FALSE;
        }
    }
    for (v = 0; v < MAX_INVENTORY; v++) {
        if (k->Watch.Reader[v] AND k->ItemUsed[v] != (U8)((TabInv[v].FlagInv & FLAG_INV_USED) != 0))
            what = "an item its scripts ask for was taken out or put away";
    }
    BuggyPlace(place);
    /* (which of its objects is the buggy is the scene's own number) */
    if ((k->NumBuggy != 0) != (NumBuggy != 0) OR k->Driving != Driving() OR memcmp(k->BuggyPlace, place, sizeof(place)))
        what = "the buggy moved";
    if (k->MagicLevel != MagicLevel)
        what = "the magic level changed";
    if (strncmp(k->IslandFile, IslandName, SCENE_KEEP_ISLAND_NAME - 1))
        what = "the island's weather changed";
    if (k->RaceStamp != RaceMod_SceneKeepStamp())
        what = "the island's race moved on";

    if (what != NULL AND DbgCubeTrace)
        Log_Info("[cube] scene %d starts afresh: %s since it was left", (int)NumCube, what);
    return what == NULL;
}

static T_KEPT_SCENE *FreeSlot(void) {
    S32 i;
    S32 used = 0;
    T_KEPT_SCENE *oldest = NULL;

    for (i = 0; i < SCENE_KEEP_MAX; i++) {
        if (Kept[i].Buf != NULL AND i < SceneKeep AND(SceneKeepIndoors OR !Kept[i].Door)) {
            used++;
            if (oldest == NULL OR Kept[i].Left < oldest->Left)
                oldest = &Kept[i];
        } else if (Kept[i].Buf != NULL) {
            Forget(&Kept[i]); /* scene_keep was lowered, or scene_keep_indoors turned off */
        }
    }
    if (used >= SceneKeep AND oldest != NULL)
        Forget(oldest);
    for (i = 0; i < SceneKeep AND i < SCENE_KEEP_MAX; i++) {
        if (Kept[i].Buf == NULL)
            return &Kept[i];
    }
    return NULL;
}

void SceneKeep_Leave(S32 oldcube) {
    T_KEPT_SCENE *k = &Leaving;
    T_EXTRA *ptre;
    U8 *memo;
    S32 zone = FlagChgCube == 1 AND ZoneCube == NumCube;
    const char *not_now;
    S32 room;
    S32 i;

    ZoneCube = -1;

    if (SceneKeep <= 0 OR FlagLoadGame OR oldcube < 0) {
        ForgetAll();
        return;
    }
    not_now = CinemaMode ? "a cut-scene" : RaceMod_SceneKeepNot(oldcube);
    if (not_now != NULL) {
        if (DbgCubeTrace)
            Log_Info("[cube] scene %d not kept, and none that was: %s", (int)oldcube, not_now);
        ForgetAll();
        return;
    }

    if (EnteringKept) /* an entry that never reached SceneKeep_Arrive */
        Forget(&Entering);
    EnteringKept = FALSE;
    if (LeavingKept) /* likewise */
        Forget(&Leaving);
    LeavingKept = FALSE;
    Resuming = FALSE;

    /* The scene being entered is live from here on, so its kept copy goes
       whichever way it is entered. It resumes only through a zone. */
    for (i = 0; i < SCENE_KEEP_MAX; i++) {
        if (Kept[i].Buf == NULL OR Kept[i].Cube != NumCube)
            continue;
        if (zone AND !EnteringKept) {
            Entering = Kept[i];
            EnteringKept = TRUE;
            Kept[i].Buf = NULL;
            Kept[i].Cube = -1;
        } else {
            Forget(&Kept[i]);
        }
    }

    /* Only a scene left through a zone is kept: one left by a script may be in
       the middle of what the script was doing. */
    if (!zone OR oldcube == NumCube)
        return;

    /* An interior only with scene_keep_indoors: CubeMode is still the scene
       left's here, LoadScene has not read the next. */
    if (!SceneKeepIndoors AND CubeMode != CUBE_EXTERIEUR)
        return;

    k->Watch = Watch;
    if (!Watch.Whole AND !WatchScripts(&k->Watch)) {
        if (DbgCubeTrace)
            Log_Info("[cube] scene %d not kept: a script of its is not in its scene", (int)oldcube);
        return;
    }

    /* What is Twinsen's leaves with him, as it does when the scene is cleared. */
    ForgetMecaPingouinCounter();
    ptre = ListExtra;
    for (i = 0; i < MAX_EXTRAS; i++, ptre++) {
        if (ptre->Sprite != -1 AND(ptre->Owner == NUM_PERSO OR(ptre->Flags & SCENE_KEEP_HERO_EXTRAS)))
            ptre->Sprite = -1;
    }

    room = SaveContexteSceneRoom();
    k->Buf = (U8 *)malloc((size_t)room);
    if (k->Buf == NULL)
        return;

    memo = PtrSave;
    PtrSave = k->Buf;
    SaveContexteScene();
    k->Size = (S32)(PtrSave - k->Buf);
    PtrSave = memo;

    if (k->Size > room) { /* the room is the most it can take */
        Log_Error("scene_keep: scene %d wrote %d bytes in %d", (int)oldcube, (int)k->Size, (int)room);
        k->Buf = NULL; /* its heap is not to be trusted: not freed */
        return;
    }
    {
        U8 *fit = (U8 *)realloc(k->Buf, (size_t)k->Size);
        if (fit != NULL)
            k->Buf = fit;
    }

    LeavingKept = TRUE;
    k->Cube = oldcube;
    k->Island = Island;
    k->Checksum = Checksum;
    memcpy(k->VarCube, ListVarCube, sizeof(k->VarCube));
    k->LittleKeys = NbLittleKeys;
    k->AnimateTexture = AnimateTexture;
    RaceMod_SceneKeepMarks(k->Marks);
    memcpy(k->VarGame, ListVarGame, sizeof(k->VarGame));
    for (i = 0; i < MAX_INVENTORY; i++)
        k->ItemUsed[i] = (U8)((TabInv[i].FlagInv & FLAG_INV_USED) != 0);
    k->MagicLevel = MagicLevel;
    k->NumBuggy = NumBuggy;
    k->Driving = Driving();
    BuggyPlace(k->BuggyPlace);
    strncpy(k->IslandFile, IslandName, SCENE_KEEP_ISLAND_NAME - 1);
    k->IslandFile[SCENE_KEEP_ISLAND_NAME - 1] = '\0';
    k->RaceStamp = RaceMod_SceneKeepStamp();

    if (DbgCubeTrace)
        Log_Info("[cube] scene %d written as it is left: %d objects, %d bytes and %d besides", (int)oldcube,
                 (int)NbObjets, (int)k->Size, (int)sizeof(T_KEPT_SCENE));
}

S32 SceneKeep_Arrive(void) {
    /* A door: an interior on either side. LastCubeMode is the scene left's,
       CubeMode the one LoadScene has just read. */
    S32 doorway = LastCubeMode != CUBE_EXTERIEUR OR CubeMode != CUBE_EXTERIEUR;
    /* Without scene_keep_indoors, a door on either side starts it afresh: an
       outdoor scene kept from its edge and entered again from a house. */
    S32 door = !SceneKeepIndoors AND doorway;

    WatchStart();

    if (!LeavingKept AND !EnteringKept)
        return FALSE;

    /* The scene left takes a slot only if it can resume the way it was left:
       an outdoor scene left by a door would push out one that can. */
    if (LeavingKept) {
        T_KEPT_SCENE *k = door ? NULL : FreeSlot();

        if (k != NULL) {
            *k = Leaving;
            k->Door = (U8)doorway;
            k->Left = ++KeptCount;
        } else {
            Forget(&Leaving);
        }
        Leaving.Buf = NULL;
        LeavingKept = FALSE;
    }

    Resuming = FALSE;
    if (!EnteringKept)
        return FALSE;

    /* Scene numbers are the game's, so another island's is another scene. What
       it started from is looked at here and not as the other scene is left: the
       island just read, and its race, may hold a variable of the scene's. */
    if (Entering.Island != Island OR Entering.Checksum != Checksum OR door OR RaceMod_SceneKeepNot(NumCube) != NULL
            OR !StillHolds(&Entering)) {
        Forget(&Entering);
        EnteringKept = FALSE;
        return FALSE;
    }
    Resuming = TRUE;
    return TRUE;
}

void SceneKeep_Resume(void) {
    static S16 box[MAX_OBJETS][6];
    static T_OBJET merchant[SCENE_KEEP_CLOCKS];
    S32 merchants[SCENE_KEEP_CLOCKS];
    S32 clocks = 0;
    T_OBJET hero;
    S32 protect;
    U8 version;
    U8 *memo;
    S32 r;
    S32 i;

    if (!Resuming OR !EnteringKept)
        return;
    Resuming = FALSE;

    /* LoadContexteScene reads the hero's record with the others', and the
       extras' read works out the Protective spell from what it finds: both are
       Twinsen's, who is not part of a kept scene. */
    memcpy(&hero, &ListObjet[NUM_PERSO], sizeof(hero));
    protect = ProtectActif;

    /* As LoadScene has just read them (ClockMoved) */
    for (i = 0; i < MAX_VARS_GAME; i++) {
        if (!ClockMoved(&Entering, i) OR clocks >= SCENE_KEEP_CLOCKS)
            continue;
        merchants[clocks] = Entering.Watch.Reader[i] - 1;
        memcpy(&merchant[clocks], &ListObjet[merchants[clocks]], sizeof(T_OBJET));
        clocks++;
        Entering.VarGame[i] = ListVarGame[i];
    }

    memo = PtrSave;
    version = NumVersion; /* the last save loaded may be an old one's */
    NumVersion = NUM_VERSION;
    PtrSave = Entering.Buf;
    SaveLoadSetReadLimit(Entering.Buf + Entering.Size);
    SaveLoadSetAbi(SAVELOAD_ABI_WIRE32); /* SaveContexteScene writes wire on every host */
    r = LoadContexteScene();
    SaveLoadSetAbi(SAVELOAD_ABI_AUTO);
    SaveLoadClearReadLimit();
    NumVersion = version;
    PtrSave = memo;

    memcpy(&ListObjet[NUM_PERSO], &hero, sizeof(hero));
    ProtectActif = protect;

    if (r == SAVELOAD_CTX_ERR) {
        Log_Error("scene_keep: scene %d could not be read back; it starts afresh", (int)NumCube);
        StartInitAllObjs();
    } else {
        /* The loops the scene's objects had were stopped as it was left, and
           their voices are others' by now: the sample alone, as of a loop too
           far off to be heard, which AffScene starts again. */
        for (i = 1; i < NbObjets; i++) {
            if (ListObjet[i].SampleAlways == 0xFFFFFFFF)
                ListObjet[i].SampleAlways = 0;
            ListObjet[i].SampleAlways &= 0x00FFFF00;
        }

        /* Its scripts go on from where they were, so what they would set again
           as they started is put back here (StillHolds has let nothing else
           differ). */
        for (i = 0; i < Entering.Watch.NbSet; i++) {
            S32 v = Entering.Watch.Set[i].Var;

            if (ListVarGame[v] != Entering.VarGame[v]) {
                if (DbgCubeTrace)
                    Log_Info("[cube] scene %d: game variable %d, which it sets as it starts, back to %d", (int)NumCube, (int)v,
                             (int)Entering.VarGame[v]);
                ListVarGame[v] = Entering.VarGame[v];
            }
        }
        Watch = Entering.Watch;
        memset(Begun, TRUE, sizeof(Begun));

        memcpy(ListVarCube, Entering.VarCube, sizeof(Entering.VarCube));
        NbLittleKeys = Entering.LittleKeys;
        AnimateTexture = Entering.AnimateTexture;
        if (Entering.NumBuggy & BUGGY_PRESENT)
            NumBuggy = Entering.NumBuggy;

        /* A box an animation gave its object as it passed a frame (F_ZV) is
           kept too: a load goes back to the body's. */
        for (i = 1; i < NbObjets; i++) {
            const T_OBJET *ptrobj = &ListObjet[i];
            box[i][0] = ptrobj->XMin;
            box[i][1] = ptrobj->XMax;
            box[i][2] = ptrobj->YMin;
            box[i][3] = ptrobj->YMax;
            box[i][4] = ptrobj->ZMin;
            box[i][5] = ptrobj->ZMax;
        }
        InitLoadedObjs();
        for (i = 1; i < NbObjets; i++) {
            T_OBJET *ptrobj = &ListObjet[i];
            ptrobj->XMin = box[i][0];
            ptrobj->XMax = box[i][1];
            ptrobj->YMin = box[i][2];
            ptrobj->YMax = box[i][3];
            ptrobj->ZMin = box[i][4];
            ptrobj->ZMax = box[i][5];
        }
        for (i = 0; i < clocks; i++) {
            memcpy(&ListObjet[merchants[i]], &merchant[i], sizeof(T_OBJET));
            StartInitObj((U8)merchants[i]);
            if (DbgCubeTrace)
                Log_Info("[cube] scene %d: object %d alone starts afresh, its round has gone on", (int)NumCube, (int)merchants[i]);
        }
        RestartMecaPingouin();
        if (FlagRain) /* as a load does (LoadContexte) */
            InitRain();
        RaceMod_SceneResumed(Entering.Marks);

        if (DbgCubeTrace)
            Log_Info("[cube] scene %d resumed as it was left", (int)NumCube);
    }

    Forget(&Entering);
    EnteringKept = FALSE;
}
