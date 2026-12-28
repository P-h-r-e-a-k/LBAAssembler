# Configuration file (lba2.cfg)

lba2.cfg stores user preferences and last-save info. Read at startup, written at exit. Options changed in the menu (see [MENU.md](MENU.md)) are persisted here. This doc distinguishes original keys from community additions so future changes can be tracked.

## Path and discovery

- Filename: `lba2.cfg` ([SOURCES/COMMON.H](../SOURCES/COMMON.H) line 83: `CFG_NAME`)
- User config path: `GetCfgPath(PathConfigFile, ..., CFG_NAME)` → `directoriesCfgDir` + filename ([SOURCES/DIRECTORIES.CPP](../SOURCES/DIRECTORIES.CPP))
- Default (assets): `GetDefaultCfgPath()` → `directoriesResDir` + filename (same folder as `LBA2.HQR`, i.e. the game assets directory)
- If user config missing: copy from assets to config dir ([SOURCES/INITADEL.C](../SOURCES/INITADEL.C)). If the assets folder has no `lba2.cfg`, the engine writes an embedded copy (generated at build time from [SOURCES/LBA2.CFG](../SOURCES/LBA2.CFG) via [cmake/embed_lba2_cfg.cmake](../cmake/embed_lba2_cfg.cmake)) into the user config path instead of exiting.
- **Default config source**: Prefer the file in the asset directory (`directoriesResDir`). The repo has `SOURCES/LBA2.CFG` and `SOURCES/CONFIG/LBA2.CFG` as reference/templates. See [GAME_DATA.md](GAME_DATA.md) for where assets live.

## File format

- DefFile format: `Key: value` or `Key= value`, `;` comments ([LIB386/SYSTEM/DEFFILE.CPP](../LIB386/SYSTEM/DEFFILE.CPP))
- API: `DefFileBufferInit(file, buffer, size)`, `DefFileBufferReadString`/`ReadValue`/`ReadValueDefault`, `DefFileBufferWriteString`/`WriteValue`

## Lifecycle

- **Read**: `ReadConfigFile()` in [SOURCES/CONFIG_FILE.CPP](../SOURCES/CONFIG_FILE.CPP), invoked from `InitProgram()`
- **Write**: `WriteConfigFile()` in the same file, called from `TheEndInfo()`
- **Read again**: `ReloadConfigFile()` in the same file, after the config directory has moved (`Directories_SwitchUserDir`: the race game's player switch). A folder without its own `lba2.cfg` gets a copy of the seed folder's first; the owned file is stacked over the game data's and applied as at boot. That includes what boot reads outside `ReadConfigFile`: the resolution (`Res_ReloadDimensions`), the renderer and its quality, and the language and voices (`InitLanguage`, the loaded text bank read again). Left as the previous folder had them, they would be written into the new folder's config at its next write, over its own.
- Not to be confused with [SOURCES/CONFIG.CPP](../SOURCES/CONFIG.CPP), which is the in-game key-binding menu
- **Written as Options closes**: `OptionsMenu` (in the game or from the main menu) calls `WriteConfigFile()` as it closes, after
  `RestoreScreen` (the config is opened into `ScreenAux`, the menu's screen backup). A game closed any other way than a clean
  exit -- killed, crashed, the machine switched off -- keeps what was set. Some rows also write at once: the Display submenu's
  resolution, renderer, Bilinear, Quality and Distance, F11 / Alt+Enter, the key and gamepad remap pages as they close, the race
  game's own settings (`RACEGAME_SETTINGS.TXT`).
- **What the game switches on its own is not the player's choice.** `FollowCamera` is turned on for a while by the game (a car
  on a raised road or a loop, a race's view, "Auto in a car" as Twinsen gets in or out): the row keeps `FollowCameraChoice`
  ([SOURCES/FOLLOWCAM.CPP](../SOURCES/FOLLOWCAM.CPP)), set by the Camera page and `cam_follow`, and writes that. `FlagDisplayText`
  is forced on whenever there is no speech (`InitLanguage`: no voices, no sound device, `--no-audio`), when the menu cannot turn
  it off; the value written is the one last set while there was speech, or the one read.
- **A setting forced for one run is not written back.** The write serialises globals, so without this a
  flag whose own help says "this run only" would leave its value in the player's config for every later
  launch. `--fixed-timestep`, `--language`, `--vsync` and `LBA2_TEXFILTER` go through
  `Settings_ValueToPersist` in [SOURCES/SETTINGS.H](../SOURCES/SETTINGS.H), which puts the stored preference back
  while the live value is still the one that was forced. Host test: [`tests/settings/`](../tests/settings/).
  `--resolution` reaches the same end differently: `Res_ResolutionShouldPersist` is false for it, so
  `WriteConfigFile` leaves `ResolutionX/Y` as it found them. Only two things make a resolution a
  preference to keep, the config's own value and a resolution picked during the run (Display submenu,
  `resolution` console verb); an auto-detected one is left out of the file entirely so it re-derives
  from the display each launch.
- Which flags may write is declared in `CLI_ARGS.CPP`'s `writes` column, printed under `--help-all` as
  "[keeps this in your settings]", and held to by
  [`tests/automation/test_cli_flag_contract.sh`](../tests/automation/test_cli_flag_contract.sh). Only
  six may: `--profile`, `--pick-game-dir` and `--bind-game-dir`, whose job is to record a choice;
  `--load`, because restoring a save makes its player the current one and the config records that in
  `LastSave` exactly as loading from the menu does; and `--exec` / `--exec-at`, which carry console
  commands and so carry whatever those commands persist. Everything else must leave the settings
  byte-identical.

## Keys: what each does

### Accepted values

| Key | Type | Accepted values | Default | Clamping / notes |
|-----|------|-----------------|---------|------------------|
| LastSave | string | Player name, max 100 chars | (empty) | Used for quick load |
| Shadow | int | 1–3 | 3 | Overwritten by DetailLevel when leaving Options. 1=none on extras, 2=no impact shadows, 3=full |
| AllCameras | int | 0, 1 | 1 | 0=OFF, 1=ON |
| FollowCamera | int | 0, 1 | 0 | Auto camera (user-facing name; Enhanced Edition–style third-person follow in exterior). Config key stays `FollowCamera` for stability. 0=classic (default), 1=auto. Also reads legacy key `AutoCameraCenter` |
| ReverseStereo | int | 0, 1 | 0 | 0=OFF, 1=ON |
| DetailLevel | int | 0–3 | 3 | 0=min (no rain, no sea, no horizon), 1=486, 2=base Pentium, 3=max. Drives Shadow, RainEnable, MaxPolySea, FlagDrawHorizon |
| FullScreen | int | 0, 1 | 1 | Movie size: 0=original size (videos 2x, centred), 1=fit to screen. Invalid values → 1. The pictures shown with dialogue have their own, `PictureSize` |
| PictureSize | int | 0, 1 | 1 | Size of the pictures shown with dialogue: 0=original size (640x480, centred), 1=fit to screen. Invalid values → 1 |
| DisplayFullScreen | int | 0, 1 | 1 | 0=windowed display, 1=fullscreen display. Invalid values → 0 |
| Renderer | int | 0–2 | 0 | Render backend: 0=software, 1=OpenGL/ES, 2=SDL3 GPU. Invalid values → 0. Set by the Display submenu's Renderer entry and honoured at boot (the window is created to match the choice); `LBA2_GPU_RENDERER=opengl\|sdl3gpu` overrides for one run without persisting. A runtime switch that cannot start falls back to software, the same as a boot-time failure. See [RENDERER.md](RENDERER.md) |
| GpuTexFilter | int | 0, 1 | 1 | Bilinear CLUT/overlay sampling on the GPU renderers: 0=nearest, 1=bilinear. Set by the Display submenu's Bilinear entry; the software rasterizer's smoothing is the separate `TextureFilter` key below (the Bilinear entry drives whichever renderer is live) |
| RenderQuality | int | 1–4 | 1 | GPU render scale (SSAA): 1=native, 2=2×, 4=4×; a 3, stored or typed, is the 4× tier wherever it is applied, and the `quality` cvar stores it as 4. Set by the Display submenu's Quality entry (cycle 1×→2×→4×), which only exists while a GPU backend is live. Read before `InitGraphics` by `Renderer_LoadBootQuality` and again by the settings pass; a runtime change reaches the backend immediately. See [RENDERER.md](RENDERER.md) |
| GpuFarDetail | int | 0, 1 | 0 | The distant ground on the GPU renderers: 0=the same as software, 1=level of detail (far blocks of mixed ground joined where a block is a few pixels wide; ~15% of a frame at 1280×800). Set by the Display submenu's Distance entry, shown while a GPU backend is live; console `terrain_far`. The software renderer always draws the ground the 0 way |
| FlagDisplayText | string | ON, OFF | ON | Case-insensitive. Any other value → ON |
| WaveVolume | int | 0–127 | 97 | Sample/SFX volume, and the movies' sound (as the 1997 game set it: a movie's track mixes music, effects and speech) |
| VoiceVolume | int | 0–127 | 112 | Voice volume |
| MusicVolume | int | 0–127 | 127 | Music/jingle volume (stored as JingleVolume in code) |
| CDVolume | int | 0–127 | 66 | CD audio volume (no-op when no CD); still supported in config but no longer shown in the in-game volume submenu |
| MasterVolume | int | 0–127 | 127 | Master volume, scales samples, music and the movies' sound |
| Input0_1..Input35_2 | int | Key scancodes | DefKeysDefault95 | 36 inputs × 2 keys each (`MAX_INPUT_SLOTS` in INPUT_BINDINGS.H). Only read when WinMode=1 |
| WinMode | int | 0, 1 | 0 | 0=ignore Input* keys, use defaults; 1=read Input* keys. WriteInputConfig always writes WinMode=1 |
| CompressSave | int | 0, 1 | 1 | 0=uncompressed saves, 1=compressed |
| Version | int | 0–5, distributor ID | 0 (UNKNOWN_VERSION) | Which publisher's edition this is (`DistribVersion`): Activision, EA, Virgin, regional variants. Installer-written; set via the `distrib` console command. See [VERSIONS.md](VERSIONS.md) |
| Version_US | int | any | -1 when absent | Read into `Version_US` and never used anywhere. Unrelated to `Version`. See [VERSIONS.md](VERSIONS.md#version_us) |
| ShowDistribLogo | int | 0, 1 | 1 when `Version` is declared, 0 when it is not | Whether the publisher splash is drawn. Set via the `distrib logo` console command. The default is derived rather than stored, because a release that declares nothing ships no publisher branding either and a value read off the data is not grounds for showing one. Read only, never written back. See [VERSIONS.md](VERSIONS.md) |
| Language | string | English, Français, Deutsch, Español, Italiano, Portugues | English | Must match `TabLanguage[]` exactly (case-insensitive) |
| LanguageCD | string | English, Français, Deutsch, or None | English | Voice CD language (the VOX banks and film tracks); only used with CDROM build. None or empty: no voices. One this copy has no banks of (the US and Brazilian CDs have English alone), or a name not recognised, speaks one it has |
| VoiceLanguage | string | Same as Language, or None | (none) | The voices' language, any of the six, whatever `Language`, or None for no voices: the race mod's own clips (`VOICES\`), then LanguageCD's recording; Spanish, Italian and Portuguese set LanguageCD to Français (to English in a copy with no French banks). Absent: the voices follow `Language` where LBA2 has no voices in it, else LanguageCD |
| FlagKeepVoice | string | ON, OFF | ON | Keep voice files on HD |
| MenuMouse | int | 0, 1 | 1 | 1 = menu cursor, hover/left-click confirm, wheel for sliders and save list; 0 = keyboard/joystick only (classic) |
| TextureFilter | int | 0–2 | 0 | Filtered texture sampling in the software fillers. 0=off (unchanged output), 1=horizontal 2-tap, 2=bilinear 4-tap. `LBA2_TEXFILTER` overrides for one run without persisting. See [GFX_OPTIONS.md](GFX_OPTIONS.md) |
| FixedTimestep | int | 0–100 (ms) | 16 | Sim throttle, so movement is frame-rate independent above 60 fps; 0 restores the historical per-frame simulation. Set by the `fixedtimestep` console verb; `--fixed-timestep` overrides for one run without persisting. See [MOVEMENT_FRAMERATE.md](MOVEMENT_FRAMERATE.md) |
| VSync | int | 0, 1 | 1 | Cap the frame rate to the display refresh. Invalid values → 1. Set by the Display submenu's toggle and the `vsync` console verb; `--vsync <on\|off>` overrides for one run without persisting. The Display submenu prints it, so a UI capture has to pin it; see [CONTROL.md](CONTROL.md#environmental-hygiene) |
| DitherShading | int | 0, 1 | 0 | Ordered dither on Gouraud shade rows, softening the 16-step ramp banding. See [GFX_OPTIONS.md](GFX_OPTIONS.md) |
| PauseOnFocusLoss | int | 0, 1 | 1 | The game while its window is in the background: 1 pauses, as the original did (the clock, the sound, a film, the arcade and the terminal stop; the time away is dropped), 0 keeps playing (and a controller keeps reaching the game). Invalid values → 1. Set by the race game's "Window and updates" page, the Display submenu outside the race game, and the `pause_on_focus_loss` cvar. A run that ignores focus (`--ignore-focus`, `--listen`, a batch run, two players at one PC while both windows are up) keeps its clock, its films and its arcade and terminal running either way; the sound still pauses with the focus. See [`FocusPause_Apply`](../SOURCES/FOCUS_PAUSE.CPP) and [TIMING.md](TIMING.md#lock-vs-save--they-are-not-the-same) |
| Cutaway | int | 0, 1 | 1 | Outside, when the scenery between the camera and Twinsen hides him (the race track's raised road and gantries, mostly), a circle round him cuts it away; nothing changes while he is in view, nor ever in a house. Invalid values → 1. Set by the Camera page's row (Enter) and the `cutaway` cvar; `cutaway_size` (percent, 100) sizes the circle, `cutaway_test 1` holds it open for tests. See [CUTAWAY.H](../SOURCES/CUTAWAY.H) |
| CutawayShare | int | 5-100 | 75 | How much of Twinsen, percent, the scenery must hide before that circle opens; it closes once 20 percent less of him is hidden for a moment. Out of range is brought to the nearer end. Set by the Camera page's row (left and right, five at a time) and the `cutaway_share` cvar. See [CUTAWAY.H](../SOURCES/CUTAWAY.H) |
| SceneKeep | int | 0-4 | 0 | How many outdoor scenes left across an outdoor scene's edge are kept, to resume as they were left on the way back in the same way (cvar `scene_keep`): 0 starts every scene afresh, the original; 1 keeps the scene just left. A kept scene starts afresh after all if a game variable its scripts read, or the buggy's place, changed while it was away. None is kept in a race, a chase, a cut-scene or in a car on an island with a track. Out of range is treated as 0. Not saved: after a load every scene starts afresh once. Options, Advanced options goes between 0 and 4. See [SCENEKEEP.H](../SOURCES/SCENEKEEP.H) (#538) |
| SceneKeepIndoors | bool | 0/1 | 0 | With `SceneKeep` above 0, scenes left or entered through a door (an interior on either side) are kept and resumed too (cvar `scene_keep_indoors`). Off, a door works as in the original: the room, or the street outside, starts afresh. See [SCENEKEEP.H](../SOURCES/SCENEKEEP.H) (#538) |
| ExploitFixes | bool | 0/1 | 1 | The bugs of the 1997 game that speedruns use: 1 fixed, 0 as in the original, every other fix still on (cvar `fix_exploits`). It covers the magic overflow: the Protective spell's drain wrapped the magic points round to near 255 instead of ending the spell at 0, and a magic ball thrown with points over the level's throws nothing. Options, Advanced options; the race game hasn't the row. See [SPEEDRUN_MECHANICS.md](SPEEDRUN_MECHANICS.md#7-the-magic-points-wrap-round-when-the-protective-spell-overdraws-them) |
| ExteriorFov | int | 0, 1 | 0 | The exterior view at the current resolution: 0 the fixed focal, so a taller frame shows more world; 1 the 1997 vertical view at any height, the focal following it, so detail grows with the resolution and only the width of the view with the aspect ratio. The race-track mode's car keeps the fixed focal. The `gfx_fov` cvar. See [GFX_OPTIONS.md](GFX_OPTIONS.md) |
| InteriorView | int | 0, 1, 2 | 0 | The interior view at the current resolution: 0 the 1997 pixel scale, so a taller frame shows more room; 1 the room scaled by the height over 480, so the frame shows the 1997 height of room; 2 the same in whole steps (2 at 1080). Not while `GpuScene` draws the room, nor in the race-track mode's car. The `gfx_iso_view` cvar. See [GFX_OPTIONS.md](GFX_OPTIONS.md) |

### Original keys (Adeline)

| Key | Purpose | Source | Menu |
|-----|---------|--------|------|
| LastSave | Player name for quick load | ReadConfigFile / WriteConfigFile | (implicit) |
| Shadow | Shadow quality (1–3) | ReadConfigFile / WriteConfigFile | Options → Detail |
| AllCameras | Scenario cameras ON/OFF | ReadConfigFile / WriteConfigFile | Options |
| ReverseStereo | Stereo invert | ReadVolumeSettings / WriteVolumeSettings | Options, cvar `snd_reverse_stereo` |
| DetailLevel | Graphics detail (0–3) | ReadConfigFile / WriteConfigFile | Options |
| FullScreen | Video playback size | ReadConfigFile / WriteConfigFile | Options → Advanced options |
| PictureSize | Size of the pictures shown with dialogue and the slideshow's (#429): 0 original size, 640x480 and centred; 1 (default) fit to screen, scaled as large as fits without distortion. The text keeps inside the picture. The same at 640x480. Console cvar `gfx_picture_size`. See [GFX_OPTIONS.md](GFX_OPTIONS.md) | ReadConfigFile / WriteConfigFile | Options → Advanced options |
| DisplayFullScreen | Window/display fullscreen toggle | ReadConfigFile / WriteConfigFile | Options → Advanced options |
| FlagDisplayText | Show subtitles during voice | ReadConfigFile / WriteConfigFile | Options → Advanced options |
| WaveVolume, VoiceVolume, MusicVolume, MasterVolume | Volume sliders | ReadVolumeSettings / WriteVolumeSettings | Options → Sound volume, cvars `snd_wave` `snd_voice` `snd_music` `snd_master` |
| CDVolume | CD audio volume | ReadVolumeSettings / WriteVolumeSettings | config only, cvar `snd_cd` |
| Input0_1..Input35_2, WinMode | Keyboard mappings | ReadInputConfig / WriteInputConfig | Options → Keyboard |
| CompressSave | Save compression format | ReadConfigFile | (installer) |
| Version | Distributor edition (`DistribVersion`) | ReadConfigFile / `distrib` console | (installer; `distrib` console) |
| Version_US | None; read but never used | ReadConfigFile | (never written) |
| ShowDistribLogo | Publisher splash on or off | ReadConfigFile / `distrib logo` console | (`distrib logo` console) |
| LanguageInstall, Demo, PathInstall | None; installer bookkeeping, never read | (installer only) | (installer) |
| Language, LanguageCD, VoiceLanguage, FlagKeepVoice | Language / voice CD | MESSAGE.CPP, ReadConfigFile / WriteConfigFile | Options → Choose language |

**Note:** `FlagKeepVoice` remains installer / CONFIG-tool managed. `Language`, `LanguageCD` and `VoiceLanguage` are now also written by the in-game Options menu.

### Community / modernized additions

| Key | Purpose | Source | Menu |
|-----|---------|--------|------|
| MenuMouse | Optional mouse UX in game menus (`FlagMenuMouse` in code). Default 1 (on). Set 0 to match classic keyboard/joystick-only menus. See [MENU.md](MENU.md) | ReadConfigFile / WriteConfigFile | Options → Advanced options |
| FollowCamera | Auto camera for exterior scenes (0=classic, 1=auto). Community addition, not in original game; menu label is "Auto camera" / "Classic camera" | ReadConfigFile / WriteConfigFile | Options → Advanced options |
| TextureFilter, DitherShading | Software-rasterizer smoothing, both off by default. Console cvars `gfx_texfilter` / `gfx_dither` | ReadConfigFile / WriteConfigFile | console only |

## How a key is declared

A key is one row in a table, in the module that owns the setting. The cfg reader, the cfg writer and
the console's cvar table all read that table rather than naming the setting, so adding a key is a
single row and its rule, not merely its range, reaches every surface that can write it: the console hands a typed value to the setting's owner rather than deciding for itself, so a key answers the console and the config file the same way. The row type is `T_SETTING` in
[SOURCES/SETTINGS.H](../SOURCES/SETTINGS.H).

Three tables exist today: `BootSettings` in [SOURCES/CONFIG_FILE.CPP](../SOURCES/CONFIG_FILE.CPP) for the boot and
display keys, `FollowCamSettings` in [SOURCES/FOLLOWCAM.CPP](../SOURCES/FOLLOWCAM.CPP) for the Auto camera's, and
`AudioSettings` in [SOURCES/AMBIANCE.CPP](../SOURCES/AMBIANCE.CPP) for the volumes and the stereo swap.
**Row order is the file's key order**, which players see: the config is rewritten in table order, so
moving a row reorders every existing `lba2.cfg` on the next save.

**A row states what happens to a value outside its range**, because the engine does not do one thing
here, it does four. This is the vocabulary behind the "Clamping / notes" column above:

| Rule | Meaning | Example key |
|------|---------|-------------|
| `SETTING_CLAMP` | move it to the nearer bound | DetailLevel |
| `SETTING_OR_DEFAULT` | out of range counts as unset, so the default stands | FullScreen, TextureFilter |
| `SETTING_TRUTHY` | any non-zero is on | FollowCamHDRecompose |
| `SETTING_RAW` | no range at all; whatever the file said stands | AllCameras, Shadow |

Picking the wrong one is invisible to a normal config: a file the engine wrote holds only in-range
values, so the rules can only differ on a value the engine did not write. They are covered by a host
test in [`tests/settings/`](../tests/settings/) rather than by any read-write comparison.

Two further columns, both optional:

- **`legacy`** names an older spelling to read when the current key is absent, so a renamed key keeps
  working and moves to its new name on the next write. `FollowCamera` reads `AutoCameraCenter` this way.
- **`stored` / `forced`** mark a key some flag can force for one run. The reader keeps what the file
  held, and the writer puts that back rather than the forced value, which is what stops
  `--fixed-timestep` or `--vsync` leaving a one-run choice behind. See the lifecycle note above.

Not everything is a row. Keys that are not a single integer stay hand-written: `LastSave` and
`Language` are strings, the key bindings and volumes have their own blocks
(`ReadInputConfig` / `ReadVolumeSettings`), and `ResolutionX/Y` follow the separate rule described
above. Side effects of a setting, applying fullscreen or swapping stereo, run after the table has
loaded the values rather than inside it.

## Code reference


| Concept            | File                      | Function/Symbol                                            |
| ------------------ | ------------------------- | ---------------------------------------------------------- |
| Config read/write  | [CONFIG_FILE.CPP](../SOURCES/CONFIG_FILE.CPP) | `ReadConfigFile`, `WriteConfigFile`, `BootSettings` |
| Setting declaration | [SETTINGS.H](../SOURCES/SETTINGS.H) | `T_SETTING`, `Settings_Coerce`, `Settings_ValueToPersist` |
| Per-module tables | [FOLLOWCAM.CPP](../SOURCES/FOLLOWCAM.CPP) | `FollowCamSettings`, `FollowCam_ReadConfig`, `FollowCam_WriteConfig` |
| Volume persistence | AMBIANCE.CPP              | ReadVolumeSettings, WriteVolumeSettings                    |
| Input persistence  | INPUT.CPP                 | ReadInputConfig, WriteInputConfig                          |
| Config path        | DIRECTORIES.CPP           | GetCfgPath, GetDefaultCfgPath                              |
| DefFile API        | LIB386/SYSTEM/DEFFILE.CPP | DefFileBufferInit, DefFileBufferRead*, DefFileBufferWrite* |


## Cross-references

- [MENU.md](MENU.md) for options menu flow
- [SAVEGAME.md](SAVEGAME.md) for LastSave and CompressSave usage
- [AUDIO.md](AUDIO.md) for volume/master volume behavior
- [GFX_OPTIONS.md](GFX_OPTIONS.md) for DetailLevel / Shadow effects
- [CAMERA.md](CAMERA.md) for camera system and Auto camera (`FollowCamera` key)

