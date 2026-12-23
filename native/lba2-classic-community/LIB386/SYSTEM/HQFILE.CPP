/*──────────────────────────────────────────────────────────────────────────*/
#include <SYSTEM/ADELINE.H>
#include <SYSTEM/FILES.H>
#include <SYSTEM/LZ.H>
#include <SYSTEM/HQR.H>
#include <SYSTEM/HQFILE.H>
#include <SYSTEM/LOG.H>

#include <stdio.h>
#include <string.h>

/*──────────────────────────────────────────────────────────────────────────*/
S32 HQF_File;
static COMPRESSED_HEADER HQF_header;

// An entry served from elsewhere (HQFILE.H HQF_Hook: LBA Assembler's maps in the MAPS folder -- SCENE.HQR's entries for their scenes,
// SOURCES/MAPPACK.CPP), between HQF_Init and HQF_LoadClose.
U8 *(*HQF_Hook)(const char *name, S32 index, U32 *size) = NULL;
static U8 *HQF_HookData = NULL;

/* TRUE when all n bytes arrived; a short read or an error is FALSE. */
static S32 HQF_ReadAll(S32 handle, void *buffer, U32 n) {
    S32 got = Read(handle, buffer, n);
    return got >= 0 && (U32)got == n;
}

/*──────────────────────────────────────────────────────────────────────────*/
U32 HQF_Init(const char *name, S32 index) {
    S32 nbbloc;
    S32 offset;

    /* A failed Init leaves no header behind, so HQF_LoadClose never unpacks with the
       sizes of the previous load. */
    memset(&HQF_header, 0, sizeof(HQF_header));

    HQF_HookData = NULL;
    if (HQF_Hook) {
        U32 size = 0;
        U8 *data = HQF_Hook(name, index, &size);
        if (data && size) {
            HQF_HookData = data;
            HQF_header.SizeFile = size;
            HQF_header.CompressedSizeFile = size;
            HQF_header.CompressMethod = 0;
            return size;
        }
    }

    HQF_File = OpenRead(name);
    if (!HQF_File) {
        printf("Error loading file %s\n", name);
        return 0;
    }

    if (index < 0 || !HQF_ReadAll(HQF_File, &nbbloc, 4)) {
        goto error;
    }

    if (index >= nbbloc / 4) {
        goto error;
    }

    Seek(HQF_File, index * 4, SEEK_FROM_START);
    if (!HQF_ReadAll(HQF_File, &offset, 4) || offset <= 0) {
        goto error;
    }

    // (no record there: a slot pointing at or past the file's end, or a header whose method or sizes don't fit in the file -- read as
    // one, its sizes were garbage and ExpandLZ read out of bounds. LBA Assembler's partial builds (some islands only) leave such slots
    // in SCENE.HQR; the race mod's scan of every scene's head (RACEMOD.CPP CubeScene) crashed on one, 2026-11-06)
    {
        const U32 length = FileSize(name);
        if (length && (U32)offset + sizeof(HQF_header) > length) {
            goto error;
        }
        Seek(HQF_File, offset, SEEK_FROM_START);
        if (!HQF_ReadAll(HQF_File, &HQF_header, sizeof(HQF_header))) {
            goto error;
        }
        const U32 stored = HQF_header.CompressMethod ? HQF_header.CompressedSizeFile : HQF_header.SizeFile;
        if (HQF_header.CompressMethod < 0 || HQF_header.CompressMethod > 2
                || (length && (U64)offset + sizeof(HQF_header) + stored > length)) {
            goto error;
        }
    }

    /* HQF_LoadClose reads a compressed entry so that it ends RECOVER_AREA past SizeFile:
       a larger compressed size would start before the caller's buffer. */
    if (HQF_header.CompressMethod != 0 && (U64)HQF_header.CompressedSizeFile > (U64)HQF_header.SizeFile + RECOVER_AREA) {
        Log_Warn("HQR %s: entry %d is damaged (compressed %u, size %u)", name, (int)index,
                 (unsigned)HQF_header.CompressedSizeFile, (unsigned)HQF_header.SizeFile);
        goto error;
    }

    return HQF_header.SizeFile;

error:
    memset(&HQF_header, 0, sizeof(HQF_header));
    HQF_Close();
    return 0;
}

/*──────────────────────────────────────────────────────────────────────────*/
void HQF_Close() {
    HQF_HookData = NULL;
    if (HQF_File) {
        Close(HQF_File);
        HQF_File = 0;
    }
}

/*──────────────────────────────────────────────────────────────────────────*/
U32 HQF_LoadClose(void *ptr) {
    if (HQF_HookData) {
        memcpy(ptr, HQF_HookData, HQF_header.SizeFile);
        HQF_HookData = NULL;
        return HQF_header.SizeFile;
    }
    if (!HQF_File) {
        return 0;
    }

    if (HQF_header.CompressMethod == 0) {
        /* Stored */
        if (!HQF_ReadAll(HQF_File, ptr, HQF_header.SizeFile)) {
            HQF_header.SizeFile = 0;
        }
    } else if (HQF_header.CompressMethod <= 2) {
        void *ptrdecomp;

        ptrdecomp = (void *)((U8 *)ptr + HQF_header.SizeFile - HQF_header.CompressedSizeFile + RECOVER_AREA);

        if (!HQF_ReadAll(HQF_File, ptrdecomp, HQF_header.CompressedSizeFile)) {
            HQF_header.SizeFile = 0;
        } else {
            /* LZSS/LZMIT */
            ExpandLZ(ptr, ptrdecomp, HQF_header.SizeFile, HQF_header.CompressMethod + 1);
        }
    } else {
        HQF_header.SizeFile = 0;
    }

    HQF_Close();
    return HQF_header.SizeFile;
}

/*──────────────────────────────────────────────────────────────────────────*/
S32 HQF_ResSize(const char *name, S32 index) {
    U32 size;

    size = HQF_Init(name, index);
    HQF_Close();

    return size;
}

/*──────────────────────────────────────────────────────────────────────────*/
// retourne le nombre de bloc d'un HQR ( 0 si HQR non trouvé )
S32 HQF_NbRes(char *name) {
    S32 handle;
    S32 nbbloc;

    handle = OpenRead(name);
    if (!handle) {
        return 0;
    }

    Read(handle, &nbbloc, 4);
    Close(handle);

    return (nbbloc / 4 - 1);
}

/*──────────────────────────────────────────────────────────────────────────*/
