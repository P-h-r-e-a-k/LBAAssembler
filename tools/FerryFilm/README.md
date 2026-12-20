# The ferry's films

New films for the crossing between Citadel Island and the Desert Island, made the way the game's own are played: Smacker,
320x200, 256 colours, 15 frames a second, 22,050 Hz 16-bit stereo sound. The game's own crossing films are `BOAT1`, `BOAT3`
and `BOAT4` in `VIDEO.HQR` (after `BOAT2`, the departure), chosen by the quays' and the sea's scripts (scenes 43, 197, 60, 200).

Film 1, "The Shark" (`film1.py`): Twinsen fishes off the stern; a shark's fin comes up the wake -- a fin on a wooden post, on
wheels (LBA1's "shark").

## How the game plays them

`FERRY1.SMK` ... `FERRY9.SMK` in the game's `VIDEO` folder (beside `VIDEO.HQR`, or where it would be). A film may come in two
cuts, one for each way across: `FERRY<n>D.SMK` toward the Desert, `FERRY<n>C.SMK` toward Citadel. The engine
(`RACEMOD.CPP RaceMod_FerryFilm`, called from `PLAYACF.CPP PlayAcf`) plays one in the place of `BOAT1`/`BOAT3`/`BOAT4`: on the
first crossing since the game was started, and after that as often as its share of all the crossing films; never the same one
twice running while there is another. No list to edit: a second and a third film are `FERRY2*.SMK` and `FERRY3*.SMK`.

In the console, `playvideo BOAT1` goes the same way; `ui video FERRY1D <file.png>` writes a frame of one by name.

## Making film 1

Nothing here is kept in git but the sources; frames and films go to a work folder (below, `W`).

    # once: the renderer, the engine's Smacker reader for checks, the islands from the game's data
    gcc -O3 -march=native -ffast-math -fopenmp render/render.c -o W/work/render.exe -lm
    gcc -O2 -w -I<libsmacker> smk/smkdump.c <libsmacker>/smacker.c <libsmacker>/smk_bitstream.c <libsmacker>/smk_hufftree.c -o W/work/smkdump.exe
    dotnet build Export -c Release
    FerryFilmExport island <game folder> CITADEL.ILE W/assets/citadel.tri
    FerryFilmExport island <game folder> DESERT.ILE  W/assets/desert.tri
    FerryFilmExport body <game folder> BODY.HQR 14 CITADEL W/assets/buggy.tri       (Twinsen's car: `bodies <game folder> 12` lists them)

    # the frames (640x400, 3x3 samples a pixel), each way across; only the first and last shots differ
    python film1.py frames W/frames_d --to desert
    python film1.py frames W/frames_c --to citadel --only 0-53       (and 306-359; the rest copied from frames_d)

    # the films, a contact sheet, a video to look at
    python make_film.py W/frames_d W/out FERRY1D --sheet --mp4
    python make_film.py W/frames_c W/out FERRY1C

`libsmacker` is `native/lba2-classic-community/LIB386/libsmacker`. Python needs numpy and Pillow (and imageio-ffmpeg for
`--mp4`). `FERRYFILM_ASSETS` and `FERRYFILM_RENDER` name the islands' folder and the renderer if they are elsewhere.

## The parts

- `film1.py` -- the storyboard (`SHOTS`) and every frame's scene: cameras, Twinsen's acting, the fin's path, and the island in
  the background of the first and last shots -- each turned to show the side it is known by (`ISLANDS`: Citadel's lighthouse,
  dome and town are seen from the north; from the south it is a bare cliff).
- `render/models.py` -- the models: the car ferry (after the mod's own, `Terrain/Citadel/CitadelProps.Ferry.cs`), Twinsen
  (his head after the game's own films: the egg of a head, the big eyes and their lids, the pony tail swept back out of its
  ring, hands with fingers; dressed as the mod dresses him, in the green racing overalls, no medallion), his car on the deck (the game's buggy, its driver taken out), his rod and float, the fin on its
  post and wheels.
- `render/scenelib.py`, `render/render.c` -- the scene file and the ray tracer that draws it: rounded solids blended into
  one skin, triangle files, the sea (waves, reflections, what stands under it, foam), sky, soft shadows.
- `Export/` -- writes the game's islands (and the mod's ferry, a body) as triangle files, with the editor's own readers. A
  body's face names the dark end of its colour's ramp (the engine adds the light): the files are written at a lit step of
  it, or an island's trees and houses come out near black.
- `sound1.py` -- the film's sound, synthesized: no recordings, none of the game's samples.
- `smk/smkenc.py` -- the Smacker encoder; `smk/selftest.py` checks it against the engine's decoder (`smk/smkdump.c`);
  `smk/sheet.py` makes a contact sheet of any dumped film.
- `make_film.py` -- frames to palettes to the `.SMK`, the contact sheet and the `.mp4`.

## Shipping a cut

The game gets the films the repository's `films\` holds: the editor, `ScriptRoundTrip` and LBRA's installer carry them (the
resources `Films/...`), and a story build writes them into the game folder's `VIDEO\` (`Terrain/FerryFilms.cs`). For a new
cut, make it on the branch `ferry-film-1` (its work tree `E:/dump/TEMP/wt/ferryfilm`), then copy `out/FERRY<n>D.SMK` and
`out/FERRY<n>C.SMK` into `films\` on main. In the play harness, `ui video FERRY1D <file.png>` writes a frame of one and
`playvideo BOAT1` goes through `RaceMod_FerryFilm` as a crossing does.
