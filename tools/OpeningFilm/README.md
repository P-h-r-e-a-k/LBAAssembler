# The opening film

The mod's own opening film, to play in the place of the game's `INTRO` when a new story starts. So far: its music.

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
