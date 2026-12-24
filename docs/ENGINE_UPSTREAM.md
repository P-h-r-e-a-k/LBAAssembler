# The engine and its upstream

`native/lba2-classic-community` is a copy of [LBALab/lba2-classic-community](https://github.com/LBALab/lba2-classic-community).
It is not a submodule or subtree, and it has been changed heavily for the editor and the race game: RACEMOD, RACEGAME, FOLLOWCAM, the menus, audio, the renderer API.

The original source release, [2point21/lba2-classic](https://github.com/2point21/lba2-classic), has had no code changes since 2021. Its last commit (2021-12-22) only changed the website link, and the community fork already contains all of it. Checked 2026-10-30: nothing to take from there.

## Baseline

- **Taken from upstream commit `c22c86ba`** (2026-09-14, after PR #683). It was added to this repo in fb20c9c on 2026-09-15.
- At that commit, 1,412 of our 1,421 files were identical to upstream.

## Merged from upstream (2026-10-30)

Upstream was reviewed up to `2fa1c7a6` (2026-10-23): 311 non-merge commits since the baseline.

Each fix below was applied by patch to the source files only; upstream's docs and tests are not kept here.

| Upstream | Fix |
|---|---|
| 75c1139e | save: read and write the save buffer without casting the pointer |
| 6c034d0a | display: show the selected resolution indoors |
| 2519c683 | svga: clip CopyMask at the top edge instead of moving the mask down |
| 0d7421b2 | render: re-mask and draw left-edge bricks at widths off the 24-px grid |
| 75275ebc | render: room for two diagonals of bricks in column 0 |
| 95e2ad01 | config: reach the second column of the gamepad screen from the keyboard |
| 8e0799fe | inventory: a direction held through the found-item popup no longer sticks |
| 13eb9fd7 | saves: restore the clover snapshot in the layout it was written in |
| ac75a7b6 | menus: keep the name editor's cursor inside its box |
| 0cdad16c | svga: copy nothing for an inverted SaveBlock / RestoreBlock rectangle |
| ca3337b1 | display: wipe the pointer sprite on the frame that drew it |
| c1f10bbf | render: restore the 1997 scale of INV64 (sky, sea and lava texels) |
| 8df3bf85 | render: keep scenery at the same depth in list order |
| fb5bf4dd | flow: draw a throw's random spread in the 1997 order |
| 7d49cf76 | render: draw the scene before a screen opens on a loop's first frame |
| 5a9c8996 | collision: slide along slanted ground edges again (taken later on 2026-10-30, at the user's request) |
| 3dd5e5dd | saves: portable (ASCII) save file names, and "Save failed" when a save can't be written (taken later on 2026-10-30, at the user's request) |

`3dd5e5dd` calls upstream's `ade_strcasecmp` (from its refactor `1392f941`); here it is SDL's `SDL_strcasecmp`.

Checks for the last two:
- **`5a9c8996`:** 7 tracks raced for a minute each with the overtaking test (Otringal, the Francos, the Emerald Moon, Island CX Mk2, Citadel 2, Volcano Island, the Elevator Platform). No new stuck spots: Volcano Island's one stuck spot happens at the same place before it. No warnings.
- **`3dd5e5dd`:** a save made and loaded headless, and Story Mode's `story.lba` kept and continued.

## Second round (2026-10-30, the outstanding ones)

Done by three-way merge rather than plain patches. Our engine was committed onto a branch from `c22c86ba` in a clone of upstream, and each change was cherry-picked onto it.

**Merged as they are:**

| Upstream | Fix |
|---|---|
| c6e57701 | svga: clip SaveBlock and RestoreBlock to the screen |
| 1a167f16 | saves: initialise SaveGame's compression pointers |
| 74368c49 | music: drop an older park when a pause finds nothing to park |
| 6a90417e | saves: typing over an automatic name replaces it |

**Merged with their conflicts resolved:**

| Upstream | Fix | How |
|---|---|---|
| 0d1fb19b | rain: keep the storm on Citadel, let script rain fall anywhere | RAIN_FALLS also needs `!RaceMod_FineWeather()`, as TEMPETE_ACTIVE does here (Citadel 2's fine weather) |
| 51b2ecfb | saves: name an overwritten automatic save afresh | upstream's MakeAutoSaveName in place of our inline copy |
| 567df6b2 | menu: repaint the full backdrop when opening Options | the console's `ui` usage string kept as ours |
| 9b01232f | render: sort the scenery with the 1997 game's qsort | QSORT.CPP added to LIB386/SYSTEM's list beside our ZIPREAD.CPP |
| da4e5271 | system: keep RetailQsort's pivot copy aligned | (on top of 9b01232f) |

**Ported by hand:**

| Upstream | Fix | Port |
|---|---|---|
| 093aaab6 | audio: join CD track paths with a separator | a separator in CD.CPP's BuildCDTrackPath where the folder has none at its end |
| 0510cebd, feb92518 | audio: close SDL audio before the process exits | `atexit(ClearAIL)` once audio is up (COMMON.CPP) |
| 1cdbe361 (part) | render: preserve backgrounds during holomap and save zooms | `Phys` allocated zeroed (calloc) in SVGA/SDL.CPP; the rest is upstream's platform layer |

**Already fixed here in our own way:**
- `15e84452` / `2c41154f` (a parked track resumed from the right frame): our STREAM.CPP counts the position from where the stream began, wrapped round a looping track.
- `7884083d` / `4d96049d` (the rounding mode after a triangle): our POLY.CPP saves and restores it.

**Checks:**
- lba2cc and lba2_renderer built.
- Raced: Citadel 1 (the storm rains), Citadel 2 (fine weather, no rain), Island CX Mk2 and Desert Island. No warnings.
- Story Mode new and continue; a save made and loaded headless.
- The race game's Options page opens with its whole backdrop, and the editor starts and draws Desert Island.

## Third round (2026-10-30): the input rework

Merged at the user's request ("Do the upstream large rewrite to port more fixes"), with the fixes that build on it:

| Upstream | Change | How |
|---|---|---|
| 5b1b7055 | input: separate UI navigation from gameplay bindings (MENU_INPUT.CPP/H; menus, inventory, memo, behaviour, holomap and resolution dialog read four UI directions) | Three-way merge with 3 conflicts. CONFIG.CPP keeps our Tab alias on the gamepad screen. GAMEMENU.CPP's save list takes upstream's `MenuInput_Get`. Menu() keeps our race game's window-fit relayout and redraw hook, but loses our pad-to-arrow translation, which the UI directions now do. |
| af624c82 | input: fixed controls for shared UI navigation | clean on top |
| d3df2dc7 | inventory: pause gameplay during the UI direction release | clean on top |
| 0bb3b871 | input: release the resolution dialog's navigation before gameplay | clean on top |

**Checks:**
- Every race game page driven from the keyboard:
  - the main menu (one row a press, from the first press);
  - Track select's code and its list (13 rows down);
  - Story Mode's code and its new/continue;
  - the car grid with 7777;
  - Options > Controls > keyboard.
- A race driven with the arrow keys accelerated and stopped, and the Auto pilot races ran.
- lba2.cfg is unchanged, so key remaps are kept.
- **Not tested:** a gamepad (none on this machine).
- A key pressed in the first seconds after the game starts can go unseen while the menu waits for every key to be up (upstream's release latch). The tests now wait 14 s, not 9.

## Fourth round (2026-10-30): the platform layer, audio and mouse

At the user's request ("Let's do the audio streaming and mouse fixes next"). It needed upstream's platform layer first: an SDK-free host contract (LIB386/H/PLATFORM, LIB386/PLATFORM/SDL3, SDL2 and NULL), with every engine call to SDL routed through `g_platform`.

**Merged in upstream order:**
- **Platform layer:** f500eca2, 676b768d, 9d5f2ed0, 1392f941, f7459f8f, 03cac739, 53629dc2, 5bef878e, 19884bdb, 3e0fb132 (the SDL2 backend and the shared audio device, AUDIO_DEVICE/SDK.H).
- **Present filter and scaled displays:** 5ec1e23b, 650e9fc2, e69b116e. Plus 4520596b, 68dc9ab6 and de946406 (SDL2).
- **Audio:** 241541ce, 7db97fe1, feb92518 / 0510cebd (now in upstream's own form), 093aaab6 (likewise), f93b6a9c, c8acd312 and 5c55353a (SDL2's bounded conversion).
- **Mouse:** ef01813b (taps on a touch screen), c383bcb5 (the cursor kept in the window, relative mode ended with the camera), cb1fed1b (relative mode kept across frames with no game step).

**Ours, kept and moved onto the platform layer:**
- **Window, in LIB386/PLATFORM/SDL3/WINDOW.CPP (the SDL3 backend; Window_* in LIB386/SYSTEM/WINDOW.CPP forward there):**
  - `LBA2_WINDOW_POS` (the editor's embedded window);
  - the race game's window title;
  - the settled resize, the windowed size and its restore (RES_SWITCH.CPP's window fit);
  - Window_SetVisible (RENDERER_API.CPP);
  - Window_IsRendererTextureLocked, now true while SDL3_Present has the texture locked and its overlays run.
- **SVGA/SDL.CPP:** the pre-frame callback (SetPreFrameCallback: the console's pending resolution switch) and the zeroed Phys.
- **KEYBOARD.CPP:** F11 / Alt+Enter, now read from the platform's event as SDL scancodes and modifiers.
- **Build:** CMake's winmm for MIDI, and SDL3 for the console.
- **STREAM.CPP:** our music on upstream's audio wrappers (AILAudio_*, AIL_Atomic*). That covers the position counted from where the stream began and wrapped round a looping track, our track looping (PumpStreamLoop, loopPcm) and the miss cache. Parking always has audio left, since our music loops.
- **CONFIG_FILE.CPP:** c383bcb5's `MouseConfine` is read and written as our file's other mouse settings are. Upstream keeps it in settings tables made for its recorder, which we don't have.
- **GAMEMENU.CPP:** back to upstream's `ade_strcasecmp`.

**Not taken, by choice:**
- The bounded WAV producer: bed475f9, 3cf55f5e, 1c14ec24, 887bf037, 8962debd, 873dccd5. It plays WAV music through its own producer, past our looping (race music such as the Temple's would stop looping).
- c87fd56a (CD and OGG streamed, not held whole). It replaces our OGG cache, miss cache and looping.

Both save memory, which a Windows build doesn't need.

**Checks:**
- Raced Island CX Mk2 and Desert Island, the frames drawn through the new present path, HUD and overlays included.
- Story Mode new and continue; the car grid and 7777.
- With audio on (master volume 0, music 1): the Desert's race music streamed and queued again behind itself as it should.
- The game's own window resized through Windows: the race game fitted its picture to it. F11 posted to it: full screen and back.
- The editor started, drew Desert Island, and played a scene inside its viewport.
- **Mouse**, driven for real later on 2026-10-30 (the user lent it). Three monitors, the game on the middle one:
  - The main menu's row lights under the pointer, and a click opens it (Track select's code page).
  - MouseConfine 1, the default: the cursor is free in a window. In full screen it stops at the game screen's edge (clip 0,0-1920,1080), and is freed again back in a window.
  - MouseConfine 2: windowed, it stops at the window's edge (clip = the client rectangle), and is freed when the game closes.
  - A race's right-drag orbit: relative mode while the button is held (the cursor clipped to a point), the camera's AddBetaCam turning (orbit 1); on release the cursor is free again. It ends up where the drag's motion left it, as with the engine before this round.
- Still not tested: a gamepad (none here).

## Fifth round (2026-10-30): the Auto camera

At the user's request ("then move on to the camera fixes"). Merged in upstream order:
- **Scripted shots:** 850caede, e701a120, e98cbb7c, 7a169760 (the camera given back after a shot); 17cb1f63, 7c84ef7e (blended into and out of one); c9aea5f7 (the camera the frame was drawn with handed back).
- **Scenes and zones:** 72513137, 598c75f9 (the camera carried into a new outdoor scene); 6551a795 (latching zones left unfired while the player steers).
- **Obstruction:** d6973b5a, 7811cb1b, ec2fade9, 476bad38, 48e6790d (eased clearance, and the hidden hero).
- **Defaults:** 8277fb02 (those settings shipped on).
- **Pacing:** 520c5f1f (the turn and the look-at point paced by the clock).
- **World anchor:** 0ecf09d7, 5998fe88 (off by default).
- **Rain:** bb0e8dd1, 58542424 (rain splashes kept through a blend, cleared on a cut).

**Ours, kept:**
- The race-track mode's hooks: FollowCamEyeHook, the own-eye ease, FollowCamDropOwnEye, FollowCamReapplyLift after FollowCamSetView, the arm percent, the eye turn and cut.
- Our camtrace line, with upstream's new fields added at its end (inshot, loan, obs, hid, dt, tlag, vx..sz).
- The dirty check with our FollowCamEyeCut.
- INTEXT.CPP: the classic obstruction search still off for the race-track mode's follow camera.

**The race camera kept as it was:**
- 520c5f1f's look-at point trailing the hero (cam_target_ms, 300 ms) put a race car's camera a third further back: Citadel 2's lap went from 11,574 from the car to 15,041.
- In the race-track mode the look-at point stays on the car (FollowCamEaseLookAt). Everything else is kept, including the clock-paced yaw ease (cam_ease_ms).
- **Measured** with camtrace over 40 s of autodrive, against the engine before this round (eye from the car, mean; the eye's largest step in a frame):

  | Track | Distance before | Distance after | Largest step before | Largest step after |
  |---|---|---|---|---|
  | Emerald Moon | 11,026 | 11,007 | 3,250 | 1,075 |
  | Citadel 2 | 11,574 | 11,577 | 8,467 | 1,565 |
  | Island CX Mk2 | — | — | 8,383 | 960 |

- Island CX Mk2's halls: the tunnel camera on every frame down there, as before.

**Not taken:** f00a446e and 477352a5 (the console's camera cvars bounded by, and started from, upstream's settings tables, which we don't have).

**Also checked:** Story Mode new (the dream) and continued, and the editor playing a scene in its viewport.

## Sixth round (2026-10-30): the integer 3D maths

At the user's request ("analyse the integer maths ... if there's none or minor differences it may be worth doing"). Merged in upstream order:
- **Distance:** 0063f18e (Distance2D/3D square in 64 bits, as DISTANCE.ASM did).
- **The integer path:** 374cf91b (the 1997 integer matrix, rotation and projection), e068589f (the exterior terrain, sea and sky drawn through it), ea3ec40e (projrec), 833b34ae (the integer inverse rotation), 15375c53 (a point at or behind the camera clipped).
- **The float path's width:** ddff2b9b, 2ea5c5dd, d62b4b11, 5c689ee5, 1370cccf (X87_REAL: long double on x86, as before; double elsewhere).
- **bf6379db** came without upstream's retail-fix settings (RETAILFIX.CPP): the integer terrain is always on, and `LBA2_TERRAIN_FLOAT=1` puts the float one back for comparing (TerrainSeamsFixed in TERRAIN.CPP).

**What it changes, measured** (headless 1280x720 frames of 13 race tracks, against the engine before this round):
- **With LBA2_TERRAIN_FLOAT=1:** the same picture. Only animated actors, rain and the Wannies lift film's letterbox differ, and the old engine alone differs on those from run to run.
- **The integer terrain:** 0.6-7 % of pixels move, all on the terrain, sea and sky: the dither lands on a neighbouring texel, which is invisible at 5x zoom. It does close the hairline seams between terrain cubes: Desert's dunes had dotted sky-blue lines along cube edges, now gone. No new seams were found.
- **Distance:** before this round, a distance past 46,340 (2D) or about 26,754 a side (3D) overflowed to nonsense, usually near 0. It feeds 46 calls: ambience falloff, life-script distance tests, extras' hits, and the race mod's opponent item sounds (a far opponent's item was heard at full volume).
- **Speed:** the same, about 4 ms a frame headless (Desert, Polar; three runs each).
- **Races:** `eng\run_all.ps1` on all 16 tracks: recorded, raced against and played back, with the same lap times and scene changes as the 2026-10-28 run.
- **Not covered:** Island CX Mk2. The test sandbox predates it, so neither engine can load it there.

## Seventh round (2026-10-30): cinematics streamed from the HQR

At the user's request ("What is cinematics from HQR? This sounds like something we should implement"). It was left by choice earlier the same day, before the films could come from the CD. The CD changed the case for it: each film used to be read whole before its first frame (the largest in VIDEO.HQR is 73 MB, 36 MB the next; 34 films, 223 MB), and from a real drive that is many seconds of black screen.
- **Merged:** `23677fb4`. VIDEO_SOURCE.CPP reads the film from its HQR entry as it plays (64 KB read-ahead, both HQR compressions), through the engine's file API, so disc images and the CD's path work as before. libsmacker reads through callbacks and no longer keeps its own copy of the frames.
- **Ours, kept:** a film on the CD that can't be opened is skipped, not the game ended. Upstream's new read error part way through a film ends that film (upstream). On the CD it also forgets the drive, so the next film looks for the CD again.
- **Not taken:** SYSTEM/LE.H, part of upstream's big-endian work. VIDEO_SOURCE.CPP has its own two little-endian readers.
- **Tested** with Story Mode's intro (film 16) in `review\lbra_story` (`eng\run_video.ps1`, now with `-EjectDuring <s>` and the peak memory):
  - From the installed disc image: the same frame at the same moment as before. Peak memory went from 207 MB to 62 MB.
  - From the LBA2 CD (the ISO mounted), the disc image set aside: plays, 62 MB.
  - The CD taken out 3 s into the film: "unable to read frame 104". The film ended and the dream began, with its dialogue.
  - No CD and no disc image: the film skipped, as before.

## Eighth round (2026-11-25): the interior follow camera

At the user's request ("Apparently upstream has added a new camera mode can we look into this please"). Upstream main was at `36076270` (2026-11-11); its camera work since the last review, in upstream order, branch `cam2` in the clone:
- **Interior follow** (PR #847, designed by SIN): 3b8a78d5, 97ad2b3d, 74339ef4, dcf486f7, 26872f10, 0bc2de39, 34585187. `cam_interior` (cfg `FollowCameraInterior`), off by default: indoors the view keeps Twinsen in the middle and the room slides under him, a whole pixel at a time; it glides into, out of and between the designers' camera zones; the labyrinth (cubes 26, 202) keeps the classic camera.
- **Its fix** (PR #860): 5aa858e5, the pan moves only with the bricks (a dialogue opened mid-glide drew the actors off their room).
- **The Camera page** (PR #849): 321e7772. Advanced options' camera row opens a page: **Outdoors** (ours, three ways: Auto / Classic / Auto in a car) and **Indoors: Follow / Classic**. The page's menu ids are 2120/2121 (ours hold 2117-2119); upstream's `ui menu-camera` capture is in, without its `presented_matches_rendered` check (we don't have it).
- **A scripted shot's eye off the ground** (PR #868): 3429dbb8, 4aee2a92, 833f7855, dcfb5d9d. `cam_zone_height`, on: the Auto camera only, in the frame only.
- **The Auto camera's log line** for following another object: 064a9ac4.

**Ours, kept:** the camtrace line (our head: tick, eye, look, hero, cube, own, who; upstream's new fields at its end: iso, tx/ty/tz, hx/hz, pan, camt, ibl, fobj, auto, hxh/hzh); the RACEMOD include; the settings rows in our table's columns (no `SETTING_RECORDED` / `SETTING_BEFORE`).

**Not taken:**
- ba2d57ae (PR #869's new defaults: world anchor on, hold angle off, 900 ms shot blend) and 29625bc7 (moving an older lba2.cfg to them). They change how the Auto camera feels, and LBRA's default is the Auto camera in a car. The user, 2026-11-25: "As long as the camera options are there then I'm happy with the current defaults" -- our defaults stay (anchor off, hold on, 600 ms, the interior follow off); the three are still the console's `cam_world_anchor`, `cam_hold_angle`, `cam_shot_blend_ms` and lba2.cfg keys.
- 8db2cb67 / 204149d1 (upstream's Graphics submenu): our Display page has its own renderer, filter and quality rows.

**Checked:**
- Six of our interiors walked with `cam_interior` 0 and 1 (play steps `nov25icam`): the hotel lobby follows Twinsen; rooms held by a designer's shot (the bedroom, the sewer, the museum) are unchanged.
- The race camera: the Long Table raced by the autodrive for 40 s with camtrace, this morning's engine against this one (camstats.py): eye from the car mean 8,084 / 8,193, min 3,013 / 4,035, 99% step 398 / 328, every frame the race's own rail camera. Run-to-run differences only.
- The real menu in the sandbox: Options, Advanced options, Camera; both rows toggle. The choice is written with the other camera settings when the game quits.

## Ninth round (2026-12-23): every fix still missing

At the user's request ("Tomorrow let's make all those changes, any fix upstream has, and every other fix you mentioned"). Upstream main was at `9248e817` (2026-12-22). Ported by hand, one commit a fix, each naming its upstream hash; the commit says what was checked.

**The game:**
- **Films:** 85c29850, a film plays at the effects volume scaled by the master volume (it was always at full).
- **Lightning:** 89338ac0 and 6b4dc316, the flash flickers at most once per step of the simulation (it ran at the frame rate).
- **Script slips:** f816dcb0, 14816c61 and 94092f9c, the Meca-Penguins of scenes 10, 134 and 181 add up, and two clover boxes keep flags of their own. Fixed in SCENE.HQR by the mod's build (Lba2ScriptFixes), not in the engine.
- **Pictures behind a dialogue:** e35310ed, 74b56991, 8473c5da and 466eb948, scaled to fit the screen. Advanced options has a row for the original size.
- **Interior follow camera:** 03c72158, a room entered through a door opens settled.
- **Voices:** 7ca5cbef, "None" as a voice language, merged into our six. Ours besides: the player's own dialogue-text setting comes back with the voice.
- **Holomap:** 1cdbe361, the zoom onto an island grows over the globe. Done another way: the holomap alone keeps what it shows (KeepShownFrame), as our HUD and bars draw into Log.
- **Smaller:** 441de707, 4712b06c, f00a446e, a1939120, 86684e8b, d39930a0, 78fd0578 (in part, the rest was ours already), 3fb9eceb.

**The GPU renderers:**
- **SDL3 GPU:** 158bf014, 9e750cc0, aa0f9d1d (by reading only), bdd01862, c9045eef.
- **Both:** 9a745600 with e98e8eb9's function, 7f1fa013, dce23f02 and 89c65b85, e16eb20d, 0e9fd06d and ef66fa23, bd7827fb with 7a37cd1d and 2225bbd9, db8de84a and part of 3e6037f2.
- **Half a row down:** of 2be3446d, only the lines, which no longer move with a body's polygons. Our shifts stay (0.5 - 1/256 on OpenGL, 0.5 on SDL3 GPU: 82.88% of the pixels as software's over 14 scenes, 82.47% with upstream's 0.5 + 1/256), and spheres go on moving (52% of the changed pixels as software's, 45% left alone).
- **Ours, met on the way:** the clear's palette index on SDL3 GPU (the sky of retail scenes 55, 97 and 206), and the dithered types' light, saturated as the software saturates it (near-white dots on dark faces).

**The console** (docs/CONSOLE.md and docs/CONTROL.md in the engine):
- **Scripts:** 2f3e4b1e, 287a1be2, 2825485a, 877926de, c6c21b63, 63f06765, 19cfb5ae, b42b8e5e and c6bc95ef: `exec <file>`, `wait`, `waitfor` (a menu page, the row under the cursor, a dialogue) and keys, so a script goes through the menus and the talk as a player does.
- **Reading a setting:** cb6cca21 and 1b0d00f6, `get <cvar>` changes nothing.
- **Pictures of a stopped scene:** 5bc70bbe, c735350d and 428a2855 with 0e63d558. `freeze` takes `on` and `off` here: `freeze <seconds>` was already our hang watch's test.
- **Mouse wheel and lightning:** ccca237f with 06203d22, and b2e49999.
- **Not taken:** a2e6d3e6, which only serves the new menu.

**Scenes that stay as you left them** (#538, our own PR #927 there): c4c88a97 with 42304816, then 07de6df3, 6aa0f39f, f92dbd64, dd17a71c and 9937a134. `SceneKeep` (0 to 4 scenes) and `SceneKeepIndoors`, both off by default, and a row in Advanced options. Different here:
- All 1024 game variables are watched as the scripts run, object by object, the wide ones too.
- A variable a scene sets as it starts is put back as the scene is resumed (42's 165, the sewer plate).
- The Desert's travelling merchant alone starts afresh: with him, his scenes never resumed.
- Nothing is kept or resumed in a race, a chase, a ghost's race, with two players, in a car on an island with a track, on a lift, in tow, or in a cut-scene, nor in the scenes whose people the engine runs (ferries, velodrome, bowling, darts, ring, ballroom, barley, skatepark, beacon).

**The view of the 1997 game at any resolution:** 5f3f939e with b5ff7c4e and c4d84aee outdoors, c4bfe35f with 67cec171 and 3cb7f93e indoors, and of 02a42fdc only the setting. `ExteriorFov` and `InteriorView` in lba2.cfg, `gfx_fov` and `gfx_iso_view` in the console, and one row for both on the Camera page. Different here:
- Both are off by default; upstream turns them on (02a42fdc, b6a473ec).
- `cam_hd` stays, so b5ff7c4e's warning about the setting it retires isn't there.
- Never in the race-track mod's car, indoors or out: the race keeps its own camera.
- Upstream's flags for a change still to be made are a check before each frame here.
- The rows of its recorder and of its new menu are not taken.

**Direct3D 12 for SDL3 GPU:** c001bc93 and cc4caf7f. Windows builds embed DXIL and SPIR-V, ask for Direct3D 12 first and fall back to Vulkan. The build needs `spirv-cross` and `dxc` (ours are in E:/dump/tools; docs/TOOLING.md in the engine says how the configure is told). Ours besides: the fallback also when the device can't have the window, and `SDL_GPU_DRIVER` obeyed.

**Ours, met while a script went through the menus:** the coloured dots along the top after F4 on a page that saves its rows, VSync off lost when going back to software, pages cut at the cinema bars after a change of renderer or resolution, and the options' backdrop undimmed after one of their pages.

**Ours, met by the view's port:** the editor's `lba2_renderer` didn't link since the console's port (`SceneFreeze_NewScene`), and indoors the magic ball and what is dropped were drawn at 0.84 of their size since October (the turned extras' flag taken off a scale of -1).

**Offered back:** PR #955 (the dithered rows, mirrored on SDL3 GPU), PR #956 (half a row down) and PR #957 (the dithered types' light); #926 brought up to date. #955 and #957 change neighbouring lines of docs/RENDERER.md: main goes into whichever lands second.

**Not taken:** the Vita, Switch, Android, Xbox and macOS ports, big-endian support, the session recorder, the WAV music producer (it plays past our loop points), CD and OGG music streamed (our own cache loops them), and the new menu system.

**Checked after the renderers' merge:** scenes 0, 1, 5, 42, 46, 48 and 65, the engine with the game's fixes alone against the one with both. Software is the same to the pixel in all seven. OpenGL and SDL3 GPU are the same in 0, 1 and 5, and in the other four 0.1 to 2.3% of the pixels differ, each scene nearer to software's than before.

## Tenth round (2026-12-24): saves, zooms, films and the ground

Upstream main was at `d8b6275c`. Ported by hand from what it gained since the ninth round, with what the port turned up in our own engine.

**Saves** (7af1f2e3):
- **Damaged ones refused:** d09a9c7a and e80a8151. Reading stops at what the file holds, the unpacking is bounded, and the whole file is walked before the running game is let go. Different here: our wide variables' own save format, Story Mode's Continue and the race game's lists, and no recorder.
- **Failed ones cost nothing:** 05276f0d, 1664f808 and 743c712c. A save is written beside the old one (`saving.tmp`) and takes its place only once it is whole (`SaveReplace`). Not taken: the rename for systems that can't replace a file (Switch).

**The zoom out of a loaded save's picture** on OpenGL and SDL3 GPU (354cc2a8): the ZoomSavedGame part of cca029ea. It grew over the scene as software had last drawn it.

**Fix retail exploits** (ab605571): PR #926, ours (bb085df1 and dbf552ae, merged as 1274f2a5). `fix_exploits`, `ExploitFixes`. Different here:
- One row in Advanced options, as there are no retail-fix settings nor their page here. The race game hasn't it.
- Off, the magic ball's own correction (ours, FICHE.CPP) goes off with it.
- The setting is in EXTRA.CPP and BootSettings, not a module of its own.

**Ours, offered or not upstream's yet:**
- **A film follows a change of resolution** (8899848d). A scene's film crashed on the next frame when `resolution` was changed under it, on every renderer. Upstream crashed the same way: PR #971, merged 2026-12-24 (51e200b1) with a fix of noctonca's on top, taken here too: the picture is laid out again for another `Log`, not only for another size (`T_FILM_RECT.log`, PLAYACF.CPP).
- **Land an island's file hasn't** (36d14ed5): a scene on a missing piece of an island is open sea, and no crash.
- **A place kept after it was refused** (c694281d, not offered yet): `CheckValidObjPos` keeps the wall of the last place it tried (`NumDecorsCol`), so a refused place can pass for the next one, and the last place tried is used when every one is refused.
- **No last valid place after a load** (c694281d, not offered yet): a save made on a valid place doesn't hold one, and the engine only takes one as he next moves. Drowned before that, the clover puts back whatever was in the buffer.
- **The ground's texture smoothing** (bee7d303, upstream issue #960; PR #970, merged 2026-12-24 as 14a54cad): kept inside each triangle's own piece of the texture, not in tiles of 16 texels. A vertex carries which half of its box the polygon fills (`GpuVertex.Half`).

**The host tests** build and pass again, all 82 (3d9c6628): seventeen hadn't linked since the platform layer's port, so nobody had run them.

**Checked:** 100 real saves old and new engine alike, but for two old race saves that crashed both and load now; 200 cut or scrambled saves, none loaded with leftovers and no crash; the zoom frame by frame beside software's; films at five sizes on three renderers; the ground's rule against exact geometry over every ground definition of eleven islands.

## Left for later

- **Not taken:**
  - Upstream's retail-fix settings (RETAILFIX.CPP and the settings tables): the one fix we wanted from it, the terrain seams, is on by itself here.
  - Not relevant here: Vita, Switch, Android and macOS ports, big-endian support, the recorder, CI, packaging and tools.

## How to check the next merge

1. Clone upstream and confirm the baseline: compare `git ls-tree -r` blob hashes with fb20c9c's `native/lba2-classic-community`.
2. Commit our current engine onto a branch from that base in the clone.
3. Cherry-pick each candidate onto it, in upstream order (`-X ignore-space-at-eol`; leave core.autocrlf as it is, or the working tree looks modified and every pick is refused).
4. Resolve what conflicts, then carry the source part over with `git diff ours HEAD -- . ':(exclude)docs' ':(exclude)tests'` and `git apply --directory=native/lba2-classic-community`.
5. Build `lba2cc` and `lba2_renderer`.
6. Race-test, save and load, and start the editor.
