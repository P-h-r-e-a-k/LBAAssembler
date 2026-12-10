#pragma once
// The game's words in the language it runs in (RACETX.CPP): one table for every screen LBRA adds -- the race's display, the race
// game's menus, the story's games, the arcade.
#ifdef __cplusplus
extern "C" {
#endif
// The table's column for the game's text language (Language: 0 English, French, German, Spanish, Italian, Portuguese).
int RaceTx_Language(void);
// A line in the game's language by its English (UTF-8, as the table has it); the English itself where the table has no row, which
// is logged once ("[tx] no row: ..."): every line the code names has one (tools/RaceTx/racetx.py check).
const char *RaceTx(const char *english);
// The same in the font's code page (850), for what draws without the menus' Label.
const char *RaceTxCp(const char *english);
// For the places every drawn line passes (the menus' Label, the race's Message): a whole line that has a row in the game's language,
// else as it is -- a line built from parts, a name, a time. Logged only with the watch on.
const char *RaceTx_Line(const char *utf8);
const char *RaceTxCp_Line(const char *cp850);
// txwatch <0|1> (the console): every line drawn through RaceTx_Line with letters and no row is logged once, "[tx] drawn: ...", to
// find English left on a screen.
void RaceTx_Watch(int on);
#ifdef __cplusplus
}
#endif
