# The ferry's films

New films for the crossing between Citadel Island and the Desert Island: MPEG-1 in full colour, 1920x1080, 15 frames a second,
12 megabits a second, with 44,100 Hz stereo sound (MP2); the engine scales them to the whole screen (`SOURCES/FILM_FILE.CPP`,
`FILM_PICTURE.CPP`). Until 2026-12-26 they were the 1997 game's kind, Smacker at 320x200 in 256 colours, which the engine still
plays and `make_film.py --smk` still makes. The game's own crossing films are `BOAT1`, `BOAT3` and `BOAT4` in `VIDEO.HQR` (after `BOAT2`, the departure), chosen by the quays' and the sea's scripts (scenes 43, 197, 60, 200).

Film 1, "The Shark" (`film1.py`): Twinsen fishes off the stern; a shark's fin comes up the wake -- a fin on a wooden post, on
wheels (LBA1's "shark").

## How the game plays them

`FERRY1.MPG` ... `FERRY9.MPG` in the game's `VIDEO` folder (beside `VIDEO.HQR`, or where it would be). A film may come in two
cuts, one for each way across: `FERRY<n>D.MPG` toward the Desert, `FERRY<n>C.MPG` toward Citadel (a
`.SMK` of the same name is played where there is no `.MPG`: so everywhere below). The engine
(`RACEMOD.CPP RaceMod_FerryFilm`, called from `PLAYACF.CPP PlayAcf`) plays one in the place of `BOAT2`, the departure, on every
crossing, and leaves out the game's second film after it (`BOAT1`/`BOAT3`/`BOAT4`); never the same one
twice running while there is another. No list to edit: a second and a third film are `FERRY2*.MPG` and `FERRY3*.MPG`.

In the console, `playvideo BOAT2` goes the same way; `ui video FERRY1D <file.png>` writes a frame of one by name.

More places take a film by its file's name, and play as before without the file:

- `DREAMT.MPG` and `DREAMF.MPG`: the end of Polar Island's dream (`RACEMOD.CPP DreamFilm`), between the white the race fades to and
  Zoe waking him: Twinsen on the peak first, or FunFrock. The scene after it fades in from black, as after every film.
- `SPELL1.MPG` and `SPELL2.MPG`: the lighthouse spell of chapter 1, in the place of `SORT` (film 2, below): the story's script plays
  `SPELL1` when Twinsen has his racing overalls (item 4), `SPELL2` when he has climbed the lighthouse in his everyday clothes.
- `INTROLB.MPG`: the mod's opening film, in the place of the game's `INTRO` as a new story starts (`GAMEMENU.CPP Introduction`).
- `LIFTD.MPG` and `LIFTU.MPG`: the ride down the Elevator Platform's lift and the ride up, in the place of `ASCENSEU` and `ASRETOUR`;
  `LIFTDC.MPG` and `LIFTUC.MPG`: the same two with his car in the cab, when he rides in it (without them, the two on foot);
  `LIFTS.MPG`: super up, the hall's lift button once its secret is found: through the clouds to the place above them (`film10.py`; the
  story's script plays it as Twinsen comes into scene 406, `Terrain/RaceTrackStory.Heaven.cs`);
  `ENDLB.MPG`: after the credits, in the place of `BABY` (`film9.py`, `run9.py` the runs and the leap, `sound9.py`;
  `RACEMOD.CPP RaceMod_StoryFilm`).

A film in which people speak has a sound for each language beside it, `<NAME>_EN.MP2`, `_FR`, `_DE`, `_SP`, `_IT` and `_PO` (the names
`TEXT.HQR`'s voices have): music, effects and talk together, MP2 alone, stereo, from the film's first picture on. The voices' language is heard
(`PLAYACF.CPP FilmTalk`), else English. The sound in the `.MPG` itself is the film's with nobody speaking: it is heard when the player has no voices.

## Making film 1

Nothing here is kept in git but the sources; frames and films go to a work folder (below, `W`).

    # once: the renderer, the engine's Smacker reader (only to check an --smk film), the islands from the game's data
    gcc -O3 -march=native -ffast-math -fopenmp render/render.c -o W/work/render.exe -lm
    gcc -O2 -w -I<libsmacker> smk/smkdump.c <libsmacker>/smacker.c <libsmacker>/smk_bitstream.c <libsmacker>/smk_hufftree.c -o W/work/smkdump.exe
    dotnet build Export -c Release
    FerryFilmExport island <game folder> CITADEL.ILE W/assets/citadel.tri
    FerryFilmExport island <game folder> DESERT.ILE  W/assets/desert.tri
    FerryFilmExport body <game folder> BODY.HQR 14 CITADEL W/assets/buggy.tri       (Twinsen's car: `bodies <game folder> 12` lists them)

    # the frames, each way across; only the first and last shots differ (the environment they want: "At 1920x1080", below)
    python film1.py frames W/frames_d --to desert --size 1920x1080 --ss 3 --jobs 1 --work W
    python film1.py frames W/frames_c --to citadel --only 0-53 --size 1920x1080 --ss 3 --jobs 1 --work W
                                                                     (and 306-359; the rest copied from frames_d)

    # the films, a contact sheet, a video to look at
    python make_film.py W/frames_d W/out FERRY1D --sheet --mp4
    python make_film.py W/frames_c W/out FERRY1C

`libsmacker` is `native/lba2-classic-community/LIB386/libsmacker`. Python needs numpy and Pillow (and imageio-ffmpeg for
`--mp4`). `FERRYFILM_ASSETS` and `FERRYFILM_RENDER` name the islands' folder and the renderer if they are elsewhere.

## The lift's films

`film8.py` (the ride down `D`, the ride up `U`; its set `render/sets8.py`, the fish `render/models8.py`, the sound `sound8.py`): the gas under the
platform is marched in `film8.py` itself, one thread of numpy, so three frames at a time go quicker than three threads on one.

    set FILM_ADAPTIVE=0.04, OMP_NUM_THREADS=1
    python film8.py frames D W/final_D --size 1920x1080 --ss 3 --jobs 3          (and U)
    python make_film.py W/final_D W/out LIFTD --film film8d --sheet --mp4         (LIFTU: film8u; in his car: film8c.py's frames, film8dc and film8uc)
    python film10.py frames W/final_S --size 1920x1080 --ss 3 --jobs 3           (super up; FERRYFILM_SMOOTH_SUN=1)
    python make_film.py W/final_S W/out LIFTS --film film10s --sheet --mp4
    python film9.py frames W/final_E --size 1920x1080 --ss 3 --jobs 3            (the ending; FERRYFILM_SMOOTH_SUN=1)
    python make_film.py W/final_E W/out ENDLB --film film9 --sheet --mp4

## The parts

- `film1.py` -- the storyboard (`SHOTS`) and every frame's scene: cameras, Twinsen's acting, the fin's path, and the island in
  the background of the first and last shots -- each turned to show the side it is known by (`ISLANDS`: Citadel's lighthouse,
  dome and town are seen from the north; from the south it is a bare cliff).
- `render/models.py` -- the models: the car ferry (after the mod's own, `Terrain/Citadel/CitadelProps.Ferry.cs`), Twinsen
  (his head after the game's own films: the egg of a head, the big eyes and their lids, the pony tail swept back out of its
  ring, hands with fingers; dressed as the mod dresses him, in the green racing overalls, no medallion), his car on the deck (the game's buggy made round: `car_mesh` cuts every face into 36 that bulge as its corners' normals say, and builds tyres, hubs, axles and springs; `car` adds a windscreen, a steering wheel, a bumper, exhausts), the deck's and the ramps' planks (`ferry_wood`: pictures of their grain on sheets over the solids, at eight sizes, each frame taking the one that suits its view), his rod and float, the fin on its
  post and wheels. Film 1's Twinsen has the head of films 4 and 5 (`models4.head`).
- `render/scenelib.py`, `render/render.c` -- the scene file and the ray tracer that draws it: rounded solids blended into
  one skin, triangle files, the sea (waves, reflections, what stands under it, foam), sky, soft shadows.
- `Export/` -- writes the game's islands (and the mod's ferry, a body) as triangle files, with the editor's own readers. A
  body's face names the dark end of its colour's ramp (the engine adds the light): the files are written at a lit step of
  it, or an island's trees and houses come out near black.
- `sound1.py` -- the film's sound, synthesized: no recordings, none of the game's samples.
- `smk/smkenc.py` -- the Smacker encoder, for `--smk` (`voices=`: up to six voice tracks beside the music, for an `INTRO` film); `smk/selftest.py` checks it against the engine's decoder (`smk/smkdump.c`);
  `smk/sheet.py` makes a contact sheet of any dumped film.
- `make_film.py` -- frames to the `.MPG` (ffmpeg, two passes), the contact sheet and the `.mp4`; with `--smk` to palettes and a `.SMK`.

## Film 2, "The Spell" (SPELL1, SPELL2)

A film for the lighthouse in chapter 1, in the place of the game's own `SORT` (its spell ends in a sunrise and the Esmers
landing in town, which the mod's story has no room for). Night, wind and rain on the top of Citadel's lighthouse (the mod's
own: the balcony, the lamp room's door, the lantern by it, the telescope on the parapet; the town's lights below). The
Weather Wizard shows off his storm-in-a-pot, heaves at the cork -- pop -- and pours the little storm back up into the sky; it
reaches the clouds, lightning cracks over the town, they cringe, and at the thunder they all jump (Raph's ears, Twinsen's pony
tail, Zoe grabbing his arm, the Wizard hugging his pot). The rain eases, the clouds churn and thin, and over a gap in them three
small dark craft glide by, high and far off, rims of tiny lights chasing round them (a long lens on the gap, panning after
them): Zoe sees them, points up at them, tugs Twinsen's arm; by
the time he looks they are gone. He shrugs, she frowns, the Wizard pats his empty pot, Raph shakes the rain
out of his ears. No words: the game's own lines follow it (the Wizard's "By morning you'll see the sun", Raph off to the
track, Zoe asking about the lights).

    set FILM_ADAPTIVE=0.04, OMP_NUM_THREADS=4
    python film2.py frames W/frames --size 1920x1080 --ss 3 --jobs 1
    python make_film.py W/frames W/out SPELL1 --film film2 --sheet --mp4
    python film2.py frames W/frames2 --size 1920x1080 --ss 3 --jobs 1 --outfit everyday
    python make_film.py W/frames2 W/out SPELL2 --film film2 --sheet --mp4

`SPELL2` is the same film with Twinsen in his everyday clothes, as the game draws its body 0 (`models.twinsen`, a pose's
`outfit` `everyday`): a long-sleeved grey-mauve marl jumper, blue jeans, a tan belt with a brass buckle, the same shoes. The
overalls are his to fetch from the museum or to leave there in chapter 1, and the film shows what he stands there in. The
jumper is the body's one texture, which the repo's previews don't draw (as Raph's hoops): its flecks are some five thousand
small blobs of paint set on the cloth in the body's and each sleeve's own frame (`models._flecks`), so they stay on it as he
moves. Paint is passed over when the renderer asks for a distance alone, or they would cost half the frame's time again. The
91 frames he is not in (the bolt's shot, 227-252, the sky's two, 292-331 and 386-409, and the last, black) come out the same
pictures in both; the sound is the same.
    python film2.py still <frame> <out.png>          (one frame, to look at)

A frame with the four of them in it takes some 30 s on 4 threads (the sky's 6 s with its craft, the bolt's 10 s). What the
film draws over the picture goes by the picture's height (the rain's widths, the glow's blurs, the craft's size); a picture
`RAIN_FINE` high or more has all the drops, the far ones as hairlines, and the craft in detail (plates, rim lamps, a dome).
The heads are the later films' (`models3`: ears, lids, lips, whiskers), given to models2's figures through `head=`, with
this film's brows over them (`brow_dz`; `models2.BROW_K` 0, one smooth piece). The lanterns' lamps are `shadow=2` with
`clear=LAMP_CLEAR` (render.c: a penumbra searched out between the ray's steps, no rings at a large size, the lantern's own
glass not in its light's way). `round_shoulders` blends the top of each upper arm into the body.

`film2.py` -- the storyboard (`SHOTS`: ten shots, 485 frames, 32.3 s) and the marks the acting and the sound are timed to
(`POP`, `STRAIN`, `BOLT`, `CRINGE`, `JOLT`, `LIGHTS` ...), each character's pose as a function of the film's time, the cameras.
What moves of itself is added to each pose (`alive`): a breath, a little sway, a blink every few seconds, the head's turns
eased and settling, the body turning after the head; and what hangs on follows through, through springs over the pose's
last second and a half (`Hist`, `spring_w`): Raph's ears, Zoe's hair, Twinsen's pony tail, the Wizard's hat and beard, the
umbrella rocking in the gusts. Over the rendered picture (render.c writes the depth beside it) it draws the storm's smoke (soft
puffs, hidden behind what stands nearer), the craft (only on the sky), the lamps' glow and the rain (`RAIN_COUNT`,
`RAIN_TRAIL`; the drops fainter than `RAIN_FAINTEST`, far off, left out: at 320x200 they are flecks that cost a block each and
only speckle). `render/models2.py` -- the Wizard (entity 67: sky-blue robe and pointed hat, gold bands, a full blond
beard, grey brows that follow the eyes' curve and stay under his hat's line), Raph (entity 19, BODY.HQR 32, dressed as the game
draws it: a sailor's T-shirt, white with navy hoops -- the body's texture, which a preview that draws no textures shows as plain
grey -- its sleeves to the elbows, long blue-green shorts to below the knees and shoes of their colour, pinkish tan fur, dark
ears and hands, blue-green eyes; `models3.raph_bust`, the opening film's, wears the same), Zoe (BODY.HQR 175: the red dress, blonde hair in a knot, blue earrings), Twinsen standing
(models.py's, in his green overalls, with film 2's rounder head: `twinsen_head`), brows for every face, the umbrella, the pot,
the storm lanterns. `render/lighthouse.py` -- the lighthouse's top, measured from
the island's own faces and given textures of its own (the island's are too coarse this close). `sound2.py` -- the sound,
synthesized as film 1's. `SPELLFILM_ASSETS` / `SPELLFILM_RENDER` / `SPELLFILM_WORK` name the folders if they are elsewhere
(the island and bodies are exported as for film 1: `citadel.tri`, and `body 111 32 26 175 1`). The renderer reads film 2's
night (a storm's cloud deck with a gap that can open, stars, lights in the sky, lightning bolts and flashes, lamps with
shadows) from `SCN2` scenes; film 1's `SCN1` scenes render as they did.

For a film of the 1997 kind (`--smk`): `--pack-sound` packs the sound as the game's own films have it (Smacker's DPCM, a Huffman tree a byte a channel each frame:
`smkenc.pack_sound`, checked against the engine's decoder by `smk/selftest.py ... --packed`). `--block-hold n` keeps a 4x4
block's colours from the frame before where it changed by n or less on average (and no pixel by more than 2n,
`FERRYFILM_BLOCK_PEAK`, so a raindrop's streak always gets through and only the dither's and the clouds' flicker is held): the
rain and the dither's flicker cost the most bytes. 16 makes SPELL1 14.4 MB (0 makes it 20.6); where the film's rendered
frames changed, it leaves 1.4% as they were (0.8% with no hold), where 22 with a peak of 3n, as the second cut was made, left
21% (the rain stuck or missing in flecks of 4x4). `FFMPEG` names an ffmpeg for `--mp4` where imageio-ffmpeg is not installed.

## Films 3 to 5: the dream's endings and two more crossings

- `film3.py` -- the end of Polar Island's dream, two films on one set: `DREAMF` (FunFrock on the peak first: 225 frames, 15.0 s) and
  `DREAMT` (Twinsen: 216 frames, 14.4 s), each from the ramp's lip to Zoe's hand in the bedroom. `film3f.py` / `film3t.py` and
  `sound3f.py` / `sound3t.py` are the two for `make_film.py`; `render/polar.py` the island (its crystal peak, the ramp, the terraces).
- `film4.py` -- `FERRY2D`, "The Sandwich", toward the Desert (25.4 s): Twinsen, his lunch and the gulls.
- `film5.py` -- `FERRY3C`, "The Car Alarm", toward Citadel (26.0 s).
- `render/models3.py` -- the heads and hands films 3 to 6 share (FunFrock after LBA1's body 116 and LBA2's 313, Zoe after the game's
  own INTRO, Raph, Tim, Twinsen); `faces.py` draws their sheets. `render/models4.py` -- what the two crossings add.
- `sound3.py`, `sound4.py`, `sound5.py` -- the sound: synthesized, but for the car engines (racing-car-engine-sound-loops, domasx2)
  and the gulls (solo-seagull-sound-effects, Rango Mango), both CC0 1.0 from opengameart.org.

      python make_film.py W/hd_T W/out DREAMT --film film3t --sheet --mp4         (DREAMF: film3f)
      python make_film.py W/hd_FERRY2D W/out FERRY2D --film film4 --sheet --mp4    (FERRY3C: film5)

At 1920x1080 the dream's frames are drawn with `FILM_ADAPTIVE=0.04 python film3.py frames F W/hd_F --size 1920x1080 --ss 3 --jobs 1`
(and `T`). The peak's texture is made at six finenesses and each shot takes the one that suits its distance (`polar.build_assets` writes
them, about a minute, once, into `DREAMFILM_GEN`: the work folder's `gen`). The two cars are the game's bodies made round
(`polar.car_assets`, half a minute, once, into the same folder: 60 MB; made again only if its files are deleted).

`FERRYFILM_SMOOTH_SUN=1` (off by default: the films made before it stay as they are) searches the sun's shadow out between its steps: use it
for faces close to the camera in sunlight, where the plain one leaves teeth and stripes along the shadow's edge. About 3 % slower. All of a
shot's frames must be drawn the same way.

The ferry's films at 1920x1080 (a frame takes 9 to 20 seconds on four threads, the flock's 30; `FILM_ADAPTIVE` gives a pixel all of its
samples only where it differs from its neighbours; the car's and the wood's files are made in the work folder at the first frame):

      set FILM_ADAPTIVE=0.04, OMP_NUM_THREADS=4, FERRYFILM_WORK=W, FERRYFILM_RENDER=W/render.exe
      python film1.py frames W/hd_FERRY1D --to desert --size 1920x1080 --ss 3 --jobs 1 --work W
      python film1.py frames W/hd_FERRY1C --to citadel --only 0-53 --size 1920x1080 --ss 3 --jobs 1 --work W      (and 306-359)
      python film4.py frames W/hd_FERRY2D --size 1920x1080 --ss 3 --jobs 1
      python film5.py frames W/hd_FERRY3C --size 1920x1080 --ss 3 --jobs 1

`DREAMFILM_ASSETS` / `_RENDER` / `_WORK` / `_SOUND_SOURCE` and `FERRYFILM_ASSETS` / `_RENDER` / `_WORK` / `FERRYFILM_SOUNDS` name the
folders. The opening film (`tools/OpeningFilm`, `film6.py`) uses the same renderer and heads; it isn't finished, so no `INTROLB` ships.

## Shipping a cut

The game gets the films the repository's `films\` holds: the editor, `ScriptRoundTrip` and LBRA's installer carry them (the
resources `Films/...`), and a story build writes them into the game folder's `VIDEO\` (`Terrain/FerryFilms.cs`). For a new
cut, draw its frames and make it as above, then copy `out/<NAME>.MPG` (and its `.MP2`s) into `films\` (some 35 to 60 MB each). In the play harness, `ui video FERRY1D <file.png>` writes a frame of one and
`playvideo BOAT2` goes through `RaceMod_FerryFilm` as a crossing does.
