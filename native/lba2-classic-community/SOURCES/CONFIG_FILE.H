#ifndef CONFIG_FILE_H
#define CONFIG_FILE_H

#include <SYSTEM/ADELINE_TYPES.H>

#include "SETTINGS.H"

/* lba2.cfg: reading the player's settings at boot and writing them back.
 *
 * Unlike a subsystem module, this file owns almost none of what it touches: its
 * job is to serialise other people's state, so nearly every value it assigns is
 * declared in someone else's header. The three statics it does own are the
 * per-run override bookkeeping, which exists only for WriteConfigFile's benefit.
 *
 * Not to be confused with CONFIG.CPP, which is the in-game key-binding menu. */

/* Boot: parse the cfg and apply every key to its live global. */
extern void ReadConfigFile(void);

/* Persist the current settings. Also called mid-run by the options menu and by
 * a resolution switch, so it rewrites rather than appends. Values a per-run
 * override is currently forcing are written back at their stored preference. */
extern void WriteConfigFile(void);
/* The config read again after the config directory has moved (a player
   switch); a folder without one gets a copy of `seed`'s lba2.cfg first. TRUE
   when its resolution or renderer made the picture again: the caller repaints
   what it shows. */
extern S32 ReloadConfigFile(const char *seed);

/* Full screen <-> a window: the setting (DisplayFullScreen) flipped, applied and saved -- F11 / Alt+Enter, and the race game's Options. */
extern void ToggleDisplayFullscreen(void);

/* The dialogue text's setting as the player set it, kept apart from the live FlagDisplayText, which a game with no speech holds on. */
extern S32 StoredDisplayText;

/* Persist one key without rewriting the rest. */
extern S32 WriteConfigValue(const char *ident, S32 value);

/* autoexec.cfg's settings, and those of `runonly` lines, last for the run only
 * (CONFIG_OVERLAY.H). Installs the DefFile write filter and the hook around the
 * commands those scripts run; once at start, from Console_RegisterAll. */
extern void ConfigFile_InstallScriptOverlay(void);

/* The same around work such a command put off to a later frame (`renderer`,
 * `resolution`), so its writes are held back too. Begin and End in pairs. */
extern void ConfigFile_RunOnlyBegin(const char *label);
extern void ConfigFile_RunOnlyEnd(void);

/* The language the cfg resolved to, recorded by boot after InitLanguage and
 * before --language may replace it for this run. WriteConfigFile needs it to put
 * the player's own language back rather than persisting the override. */
extern void ConfigFile_NoteBootLanguage(S32 language);

/* The console cvars these settings own, registered from Console_RegisterAll.
 * Their ranges and rules travel with them, so the console cannot set a value the
 * config file would reject. */
extern void ConfigFile_RegisterCvars(void);

/* The declaration for a boot key, by its lba2.cfg name, or NULL for a key this
 * file does not own. For anything that has to state a setting's range or default
 * outside the table: ask, rather than writing the numbers down in a second place
 * the table cannot keep in step. */
extern const T_SETTING *ConfigFile_Setting(const char *key);

/* Tell the settings table that this run set one of these, for the writers that
   assign the global themselves rather than going through the cvar path: the
   console's `vsync`, `fixedtimestep` and `renderer` commands, which take words
   rather than numbers, and the Display menu's Vsync row.
   
   Only matters when the run also carried the matching flag and the value landed
   back on what the flag forced; for the renderer, on the one the boot settled on.
   Without the mark that reads as untouched, and the player's stored value is
   written back over their own change. */
extern void ConfigFile_MarkVSyncSetThisRun(void);
extern void ConfigFile_MarkFixedTimestepSetThisRun(void);
extern void ConfigFile_MarkRendererSetThisRun(void);

#endif /* CONFIG_FILE_H */
