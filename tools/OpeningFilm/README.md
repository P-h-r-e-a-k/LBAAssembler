# The opening film

The mod's own opening film, INTROLB, which plays in the place of the game's `INTRO` when a new story starts (GAMEMENU.CPP
`Introduction`): 1364 pictures at 15 a second, 91 seconds, 1920x1080. One day, the storm that begins that evening, and the night the
dream comes: what the last year was like for Twinsen and Zoe, and what is on its way.

## The film

`film7.py` is the storyboard, every picture's scene (`film7.py table` prints its shots); it draws with the renderer, the figures and the
places of `tools/FerryFilm`, its own things in `render/sets7.py` and `render/models7.py`, and takes its cloud and workshop shots from the first
version, `film6.py`.

    python <here>/film7.py still 790 x.png --size 1920x1080 --ss 3     one finished picture
    python <here>/film7.py frames <folder> --size 1920x1080 --ss 2    the finished pictures, f0000.png on (hours of drawing)
    python <here>/sound7.py theme.wav <the clips' folder> sound [plain] the music, the effects, the talk in six languages, the mouths
    python <here>/make7.py <folder> sound <out>                         INTROLB.MPG, INTROLB_EN.MP2 .. _PO.MP2, a small .mp4 to look at

The .MPG's own sound is the music and the effects with nobody speaking, for who plays without voices. Each language's whole sound stands
beside it in an .MP2 (PLAYACF.CPP `FilmTalk`). One set of pictures serves all six: a mouth opens by the six recordings' loudness averaged.
The files go into `films/`; the program carries them and the story's build writes them into the game folder's VIDEO.

## The theme

An original tune, a waltz in D whose first phrase leaps up to an E, composed and played by `theme.py`: every note is written in the
script, played from the nearest sample of a real instrument, with a little room added. No other music is quoted.

The scenes the music was written for, and where it has them (seconds); the film keeps its clock, with a day of the two of them at home, in the
town and on the harbour wall between the title and the first raindrop:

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

Twinsen and Zoe speak, on the screen or over the pictures. `lines.py` has the fourteen lines, when each starts, and their words
in the six languages (the same names and turns of phrase as the story's own texts). Nobody speaks over the title, above the clouds or
in the workshop.

    python <here>/lines.py <the story's NewLines folder>     talk/<Language>/<who>/<n>_<n>.txt, with each voice's sample
    batch_lines.py --root <work folder>/talk                 the voices (Chatterbox, as the story's own lines are made)
    python <here>/readback.py French German                  each clip read back by Whisper beside its words, and the room it has
    python <here>/talkmix.py French opening_theme.wav opening_talk_French.wav

The clips are not in git. Whisper trips over the names (Zoe, Twinsen, Raph, Tim); any other word it misses is worth another take: the
same text under another file name gives another one.

`talkmix.py` puts the music 5 dB down all through and 11 more under a voice, and no voice less than 5 dB over the music: a mix to judge the
talk by. The film's own six are `sound7.py`'s, the effects with them, brought to one loudness by `make7.py` (-19 LUFS).
