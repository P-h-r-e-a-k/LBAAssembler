# The opening film

The mod's own opening film, to play in the place of the game's `INTRO` when a new story starts. So far: its music, and Twinsen and Zoe
talking over it.

## The theme

An original tune, a waltz in D whose first phrase leaps up to an E, composed and played by `theme.py`: every note is written in the
script, played from the nearest sample of a real instrument, with a little room added. No other music is quoted.

The film's scenes and where the music has them (seconds):

| Start | Scene | Music |
|---|---|---|
| 0.0 | The headlamps light the title | Low cello, timpani, harp; the horn hints at the tune |
| 9.0 | The glide through the carport and the house | Clarinet over plucked strings |
| 21.7 | The town at dusk | Oboe and bassoon, then the violins |
| 38.6 | Twinsen and Zoe on the harbour wall | Slower: harp, oboe, violins |
| 54.7 | The first raindrop | The tune doesn't get home: B flat, glockenspiel |
| 57.4 | Above the clouds | Tremolo strings, horn |
| 65.6 | The dark workshop | The tune gone crooked, bassoon |
| 74.0 | Days of rain, home, bed | Harp raindrops, clarinet |
| 84.0 | The light goes out | The tune's first three notes, left hanging |
| 90.4 | An engine: the dream | A low rumble |

`theme.py` prints these as it runs, with each scene's level and the tune's level against its accompaniment. A scene's length is its
beat (`beat = ...`) times its bars.

## Making it

The samples are the VSCO 2 Community Edition's (Versilian Studios, https://github.com/sgossner/VSCO-2-CE), released under CC0 1.0:
free to use, no credit needed. They aren't kept in git (234 files, 365 MB). In a work folder:

    curl --create-dirs --parallel -K <here>/samples.cfg      (fills vsco/)
    python <here>/theme.py opening_theme.wav                 (numpy only)

- `samples.cfg`: the files used, a folder for each instrument.
- `tuning.json`: `[instrument, file, sounding MIDI note, cents off]` for each. The files' own names run an octave low (all but the
  harp's), so the note is taken from here, never from the name.
- `sampler.py`: the .wav reader, note names, and the pitch measure `tuning.json` was made with.

## The talk

Twinsen and Zoe are heard over the pictures, never seen speaking. `lines.py` has the fourteen lines, when each starts, and their words
in the six languages (the same names and turns of phrase as the story's own texts). Nobody speaks over the title, above the clouds or
in the workshop.

    python <here>/lines.py <the story's NewLines folder>     talk/<Language>/<who>/<n>_<n>.txt, with each voice's sample
    batch_lines.py --root <work folder>/talk                 the voices (Chatterbox, as the story's own lines are made)
    python <here>/readback.py French German                  each clip read back by Whisper beside its words, and the room it has
    python <here>/talkmix.py French opening_theme.wav opening_talk_French.wav

The clips are not in git. Whisper trips over the names (Zoe, Twinsen, Raph, Tim); any other word it misses is worth another take: the
same text under another file name gives another one.

`talkmix.py` puts the music 5 dB down all through and 11 more under a voice, and no voice less than 5 dB over the music. In the film
the two go on tracks of their own: the engine (`PLAYACF.CPP`) plays an `INTRO` film's track 0, the music, with the language's voice
track (1 French, 2 German, 3 English, 4 Spanish, 5 Italian, 6 Portuguese; a film without the language's own track speaks the recorded
one behind it). Where both tracks have sound the engine plays their average, half of each: make the two tracks 6 dB louder than they are
in the mix, or as near to it as they go without clipping.
