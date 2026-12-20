#pragma once

#include <SYSTEM/ADELINE_TYPES.H>
#include <smacker.h>

smk Video_OpenSource(const char *archive, S32 index);
/* A film in a file of its own (a .smk beside the movie bank), not an entry of the bank. */
smk Video_OpenFile(const char *path);
