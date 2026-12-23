#ifndef VIDEO_AUDIO_RESAMPLE_H
#define VIDEO_AUDIO_RESAMPLE_H

#include <SYSTEM/ADELINE_TYPES.H>

#ifdef __cplusplus
extern "C" {
#endif

/* Resample chunk to exactly mixSamples (one frame at stream rate) and add into mix.
 * Uses fractional indexing so pitch/duration stay correct. */
void ResampleAndAddToMix(unsigned long srcRate, unsigned long targetRate,
                         const void *srcPtr, unsigned long srcBytes,
                         void *mixPtr, unsigned long mixSamples, int is16);

/* The voice tracks (1 to 6) are mono at 22050 Hz and the mix is the music's, stereo at 22050 Hz: a chunk of theirs holds half as many
 * samples as the mix takes in the same time, as one at 11025 Hz would. Return that rate for resampling. */
unsigned long GetEffectiveTrackRate(int t, const unsigned long *a_r,
                                    const U8 *a_c, unsigned long targetRate);

#ifdef __cplusplus
}
#endif

#endif /* VIDEO_AUDIO_RESAMPLE_H */
