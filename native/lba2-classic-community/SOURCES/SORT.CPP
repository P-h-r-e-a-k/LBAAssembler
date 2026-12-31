#include "C_EXTERN.H"

#include <GPU/GPURENDERER.H>
#include <SVGA/SCREEN.H>
#include <SYSTEM/LOG.H> // sortlog

S32 NbTriObj = 0;
// (the console's sortlog: the next frames' draw order logged -- each thing drawn, its box, and each loop the sort breaks; 2026-12-20, the
// Imperial Suite's four-poster drawn over Twinsen and his duvet)
S32 SortLogFrames = 0;

/*══════════════════════════════════════════════════════════════════════════*

	 █    ██▄ █ ▀▀█▀▀	   ██▀▀▀ █▀▀▀█ █▀▀▀█ ▀▀█▀▀
	 ██   ██▀██   ██	   ▀▀▀▀█ ██  █ ██▀█▀   ██
	 ▀▀   ▀▀  ▀   ▀▀	   ▀▀▀▀▀ ▀▀▀▀▀ ▀▀  ▀   ▀▀

			Tri Intérieur

 *══════════════════════════════════════════════════════════════════════════*/
/*──────────────────────────────────────────────────────────────────────────*/

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
#define BitAfter(n) (1 << (n & 31))
#define IndexAfter(n) (n / 32)

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
#define MAX_INDEX ((MAX_TRI + 31) / 32)

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
typedef struct {
    U32 after[MAX_INDEX];
    S32 x0;
    S32 y0;
    S32 x1;
    S32 y1;
    S32 present;
} Elem;

typedef struct {
    Elem aElem[MAX_TRI];
    S32 cElem;
} tDatabase;

tDatabase Base;

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
U32 Checked[MAX_INDEX];

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
static inline S32 BaseDistance(S32 after, S32 before) {
    T_SORT *pt1, *pt2;
    S32 dxa, dya, dza;
    S32 dxb, dyb, dzb;
    S32 va;

    pt1 = &ListTri[after];
    pt2 = &ListTri[before];

    dxb = pt1->XMin - pt2->XMax;
    dyb = pt1->YMin - pt2->YMax;
    dzb = pt1->ZMin - pt2->ZMax;
    dxa = pt2->XMin - pt1->XMax;
    dya = pt2->YMin - pt1->YMax;
    dza = pt2->ZMin - pt1->ZMax;

    va = ade_max(Max3(dxa, dya, dza), Max3(dxb, dyb, dzb));

    if (va < 0)
        va = 0;

    return va;
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
static inline S32 BaseFindFirst(S32 after) {
    S32 i;
    S32 best;
    S32 index;
    S32 bafter;
    S32 bi;
    U32 bit;

restartall:

    memset(Checked, 0, MAX_INDEX * sizeof(U32));

    best = -1;

restart:

    bit = BitAfter(after);
    index = IndexAfter(after);

    if (Checked[index] & bit) // check Loop
    {
        if (SortLogFrames > 0)
            Log_Info("[sort] a loop broken: %d (obj %d) no longer drawn after %d (obj %d)", (int)bafter, (int)(ListTri[bafter].NumObj & 1023), (int)bi,
                     (int)(ListTri[bi].NumObj & 1023));
        Base.aElem[bi].after[IndexAfter(bafter)] &= ~BitAfter(bafter);
        after = bi;
        goto restartall;
    }

    Checked[index] |= bit;

    for (i = 0; i < Base.cElem; i++) {
        if (Base.aElem[i].after[index] & bit) {
            S32 temp;

            temp = BaseDistance(after, i);

            if (temp > best) {
                best = temp;
                bafter = after;
                bi = i;
            }

            after = i;

            goto restart;
        }
    }

    return after;
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
static inline S32 BaseDisplayFirst(void) {
    S32 i;

    for (i = 0; i < Base.cElem; i++) {
        if (Base.aElem[i].present)
            break;
    }

    i = BaseFindFirst(i);

    memset(&(Base.aElem[i]), 0, sizeof(Elem));

    if (SortLogFrames > 0) {
        const T_SORT *t = &ListTri[i];
        Log_Info("[sort] draw %d: type 0x%X obj %d box x %d..%d y %d..%d z %d..%d", (int)i, (unsigned)(t->NumObj & ~1023), (int)(t->NumObj & 1023),
                 (int)t->XMin, (int)t->XMax, (int)t->YMin, (int)t->YMax, (int)t->ZMin, (int)t->ZMax);
    }

    return (AffOneObject(&ListTri[i]));
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
S32 BaseSort(void) {
    S32 i;

    if (SortLogFrames > 0)
        Log_Info("[sort] a frame: %d things", (int)Base.cElem);
    for (i = 0; i < Base.cElem; i++) {
        if (BaseDisplayFirst()) {
            if (SortLogFrames > 0) SortLogFrames--;
            return TRUE;
        }
    }
    if (SortLogFrames > 0) SortLogFrames--;

    return FALSE;
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
void BaseReset(void) {
    Base.cElem = 0;
}

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
#define BaseAddRelation(a, b) \
    Base.aElem[b].after[IndexAfter(a)] |= BitAfter(a)

//▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀▀
// A floor prop, outside: an actor a race-track mod marks to be walked over (RACEMOD.CPP RaceMod_WalkOver -- the race story's oil over the
// road, painted footprints, an oche) lies flat on the ground, so it is drawn before every other actor, extra and shadow. By their boxes
// alone the Dean's oil -- a strip 14,000 long -- came after the car on it and was drawn over it (the user, 2026-11-18, "It also draws over
// the top of the car").
extern S32 RaceMod_WalkOver(S32 numobj);
// Indoors too (2026-11-23), but only a flat one: the Imperial Hotel's rugs, whose box is a point at their middle (so the bricks in front of
// them are redrawn over them as over a floor), came after the furniture standing on them and were drawn over it -- a wardrobe, a sofa's
// feet. A walked-over thing that stands up (the sea cave's hovercraft, carrying Twinsen) is sorted by its box as anything else is.
// A pair a race-track mod orders itself, whatever their boxes say (RACEMOD.CPP RaceMod_DrawnAfter): Twinsen on a car ferry's deck after the
// ferry -- its box a speck at the waterline, so that it never stops the car, the car on its deck sorted before it as often as not and the
// deck drawn over him (the user, 2026-12-11: "Twinsen appears to have fallen through the deck we should fix this")
extern S32 RaceMod_DrawnAfter(S32 a, S32 b);
// (and an actor after a sprite actor: RaceMod_DrawnAfterSprite -- a bed's cover and the door in the wall behind the bed)
extern S32 RaceMod_DrawnAfterSprite(S32 a, S32 sprite);
// (but not a cover's prop on a bed that is an actor: RaceMod_CoverOnBed)
extern S32 RaceMod_CoverOnBed(S32 numobj);
static S32 SortSprite(S16 numtype) {
    return (numtype & ~(SORT_NO_PRECLIP | 1023)) == TYPE_OBJ_SPRITE ? (numtype & 1023) : -1;
}
static S32 SortActor(S16 numtype) {
    return (numtype & ~(SORT_NO_PRECLIP | 1023)) == TYPE_OBJ_3D ? (numtype & 1023) : -1;
}

// A walked-over actor that stands up, outside -- drawn by each pixel's depth (OBJ_ZBUFFER): Celebration Island's temple ladder and its
// top. Drawn before every other actor as a floor prop is, the lava's block and slabs were drawn over it wherever they stood behind it
// (the user, 2026-12-19: "from this angle the pillars are drawing over the top of the ladder instead of behind it"). Sorted by its box
// as anything else is -- its own box, the ladder's whole height: walked over, it stops no one -- but still before Twinsen and his car,
// who are only ever in front of it, against its wall: by their boxes alone, the ladder's middle 2,000 over Twinsen at its foot came
// after him.
static S32 SortStanding(S16 numtype) {
    if ((numtype & ~(SORT_NO_PRECLIP | 1023)) != TYPE_OBJ_3D || CubeMode != CUBE_EXTERIEUR)
        return FALSE;
    const S32 n = numtype & 1023;
    return RaceMod_WalkOver(n) && (ListObjet[n].Flags & OBJ_ZBUFFER);
}

static S32 SortFloorFirst(S16 numtype, S32 ymin, S32 ymax) {
    if ((numtype & ~(SORT_NO_PRECLIP | 1023)) != TYPE_OBJ_3D || !RaceMod_WalkOver(numtype & 1023) || SortStanding(numtype) || RaceMod_CoverOnBed(numtype & 1023))
        return FALSE;
    return CubeMode == CUBE_EXTERIEUR || (CubeMode == CUBE_INTERIEUR && ymax - ymin <= 64);
}

// A thing painted into the room (OBJ_BACKGROUND), on the frame that paints it: AffScene draws it on the frames that redraw the room only, and
// copies its whole rectangle of the picture into the room's (OBJECT.CPP, CopyBlock) -- with whoever had been drawn there before it. Someone
// standing behind it as the view was centred stayed in the room as a second one of him, there until the next such frame (the user,
// 2026-12-31, in the farm's ant byre: "it appears to be leaving a copy of his body that doesn't get over written when he moves"). Drawn
// before everything that is not painted in, and so as it is on every other frame: under it. Outdoors the sort is by the camera's angle and
// the view moves on most frames: left as it was. With the room in the GPU's picture nothing is painted in (GpuRenderer_IsSceneInterior).
static S32 SortPainted(S16 numtype) {
    if (CubeMode != CUBE_INTERIEUR || GpuRenderer_IsSceneInterior())
        return FALSE;
    const S32 type = numtype & ~(SORT_NO_PRECLIP | 1023);
    if (type != TYPE_OBJ_3D && type != TYPE_OBJ_SPRITE && type != TYPE_OBJ_ANIM_3DS)
        return FALSE;
    return (ListObjet[numtype & 1023].Flags & OBJ_BACKGROUND) != 0;
}

S32 TreeInsert(S16 numtype, S32 posx, S32 posy, S32 posz,
               S32 txmin, S32 tymin, S32 tzmin,
               S32 txmax, S32 tymax, S32 tzmax) {
    S32 x0, y0, x1, y1;
    S32 i;
    T_SORT *pt;
    Elem *elem;
    S32 zrot = 0;

    if (CubeMode == CUBE_INTERIEUR) {
        // Serge: a optimiser
        LongProjectPoint(txmin, tymin, tzmax);
        x0 = Xp;
        LongProjectPoint(txmax, tymin, tzmax);
        y1 = Yp;
        LongProjectPoint(txmax, tymin, tzmin);
        x1 = Xp;
        LongProjectPoint(txmin, tymax, tzmin);
        y0 = Yp;
    } else {
        S32 d;
        S32 mx, my, mz;

        mx = (txmin + txmax) >> 1;
        my = (tymin + tymax) >> 1;
        mz = (tzmin + tzmax) >> 1;

        d = Distance3D(mx, my, mz, txmax, tymax, tzmax);

        LongWorldRotatePoint(mx, my, mz);

        if (!LongProjectPoint(X0 + d, Y0, Z0)) {
            return FALSE;
        }

        d = Xp;

        if (!LongProjectPoint(X0, Y0, Z0)) {
            return FALSE;
        }

        d -= Xp;

        x0 = Xp - d;
        y0 = Yp - d;
        x1 = Xp + d;
        y1 = Yp + d;

        LongWorldRotatePoint(posx, posy, posz);
        zrot = CameraZrClip - Z0; // l'ecran
    }

    // PreClipping
    if ((x1 < 0) OR(x0 >= (S32)ModeDesiredX)
            OR(y1 < 0) OR(y0 >= (S32)ModeDesiredY)) {
        if (!(numtype & SORT_NO_PRECLIP)) {
            return FALSE;
        }
    }

    pt = &ListTri[NbTriObj]; //	Create New Entry/List

    pt->Z = zrot; // l'ecran
    pt->NumObj = numtype & ~(SORT_NO_PRECLIP);
    pt->Xw = posx;
    pt->Yw = posy;
    pt->Zw = posz;
    pt->XMin = txmin;
    pt->YMin = tymin;
    pt->ZMin = tzmin;
    pt->XMax = txmax;
    pt->YMax = tymax;
    pt->ZMax = tzmax;

    NbTriObj++;

    Base.aElem[Base.cElem].present = TRUE;

    memset(Base.aElem[Base.cElem].after, 0, sizeof(U32) * MAX_INDEX);
    Base.aElem[Base.cElem].x0 = x0;
    Base.aElem[Base.cElem].y0 = y0;
    Base.aElem[Base.cElem].x1 = x1;
    Base.aElem[Base.cElem].y1 = y1;

    pt = ListTri;
    elem = Base.aElem;

    const S32 paintedNew = SortPainted(numtype);
    const S32 floorNew = SortFloorFirst(numtype, tymin, tymax);
    const S32 actorNew = SortActor(numtype);
    const S32 standNew = SortStanding(numtype);
    for (i = 0; i < Base.cElem; i++, pt++, elem++) {
        // (a thing painted into the room before every one that is not -- SortPainted)
        if (paintedNew != SortPainted(pt->NumObj)) {
            if (paintedNew)
                BaseAddRelation(i, Base.cElem);
            else
                BaseAddRelation(Base.cElem, i);
            continue;
        }
        // (a pair ordered by the race-track mod -- RaceMod_DrawnAfter)
        if (actorNew >= 0) {
            const S32 actorOld = SortActor(pt->NumObj);
            if (actorOld >= 0 && RaceMod_DrawnAfter(actorNew, actorOld)) {
                BaseAddRelation(Base.cElem, i);
                continue;
            }
            if (actorOld >= 0 && RaceMod_DrawnAfter(actorOld, actorNew)) {
                BaseAddRelation(i, Base.cElem);
                continue;
            }
        }
        if (actorNew >= 0 && SortSprite(pt->NumObj) >= 0 && RaceMod_DrawnAfterSprite(actorNew, SortSprite(pt->NumObj))) {
            BaseAddRelation(Base.cElem, i);
            continue;
        }
        if (SortSprite(numtype) >= 0 && SortActor(pt->NumObj) >= 0 && RaceMod_DrawnAfterSprite(SortActor(pt->NumObj), SortSprite(numtype))) {
            BaseAddRelation(i, Base.cElem);
            continue;
        }
        // (a standing walked-over prop before Twinsen and his car -- SortStanding)
        if (standNew && (SortActor(pt->NumObj) == NUM_PERSO || SortActor(pt->NumObj) == NUM_BUGGY)) {
            BaseAddRelation(i, Base.cElem);
            continue;
        }
        if ((actorNew == NUM_PERSO || actorNew == NUM_BUGGY) && SortStanding(pt->NumObj)) {
            BaseAddRelation(Base.cElem, i);
            continue;
        }
        // (a floor prop before every other thing, whatever their boxes say -- SortFloorFirst)
        if (floorNew != SortFloorFirst(pt->NumObj, pt->YMin, pt->YMax)) {
            if (floorNew)
                BaseAddRelation(i, Base.cElem);
            else
                BaseAddRelation(Base.cElem, i);
            continue;
        }
        // test d'overlap
        //		if((x0<=elem->x1)&&(x1>=elem->x0)&&(y0<=elem->y1)&&(y1>=elem->y0))
        {
            S32 dxa, dya, dza;
            S32 dxb, dyb, dzb;
            S32 vb;

            dxa = txmin - pt->XMax;
            dya = tymin - pt->YMax;
            dza = tzmin - pt->ZMax;
            dxb = pt->XMin - txmax;
            dyb = pt->YMin - tymax;
            dzb = pt->ZMin - tzmax;

            if (CubeMode == CUBE_INTERIEUR) {
                vb = Max3(dxb, dyb, dzb) - Max3(dxa, dya, dza);
            } else {
                dxb -= dxa;
                dzb -= dza;
                dyb -= dya;

                // new method
                dxb = ((-dxb * SinTab[CameraBeta]) >> 14) * CosTab[CameraAlpha] >> 14;
                dzb = ((dzb * CosTab[CameraBeta]) >> 14) * CosTab[CameraAlpha] >> 14;
                dyb = (dyb * SinTab[CameraAlpha]) >> 14;
                /*
				// old method
				if(CameraBeta<2048)
				{
					dxb = - dxb ;
				}

				if(CameraAlpha>2048)
				{
					dyb = - dyb ;
				}

				if((CameraBeta>1024)&&(CameraBeta<3072))
				{
					dzb = - dzb ;
				}
*/
                if (abs(dxb) > abs(dyb)) {
                    vb = dxb;
                } else {
                    vb = dyb;
                }

                if (abs(dzb) > abs(vb)) {
                    vb = dzb;
                }

                //				vb = Max3( dxb, dyb, dzb ) - Max3( dxa, dya, dza ) ;
            }

            if (vb) {
                if (vb > 0) // 	Before
                {
                    BaseAddRelation(i, Base.cElem);
                } else {
                    BaseAddRelation(Base.cElem, i);
                }
            }
        }
    }

    Base.cElem++;

    return TRUE;
}
