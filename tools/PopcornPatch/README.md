# Popcorn on the tower terminal (patch for the original LBA2)

Little Big Adventure 2 was meant to hide a game: **Popcorn**, the brick-breaker its authors wrote before Adeline,
playable on the computer terminal in the control tower in Otringal. The call is still in the game's
scripts, but it was switched off before release. This patch switches it back on in the original 1997 DOS game, the one
GOG sells (and Steam, see below), which runs in DOSBox.

With the patch, when Twinsen uses the terminal (stand in front of it and press Action), the game fades out, Popcorn
starts, and when you leave Popcorn (Esc at its title screen) you are back in the tower where you were, with the game
clock stopped while you played.

## Installing

1. Unzip the download anywhere. Keep `popcornpatch` and the `POPCORN` folder together.
2. Windows: drag the game's folder (the one with `LBA2.EXE` and `LBA2.DOS` in it) onto `popcornpatch.exe`. The window
   says what it did; press Enter to close it.
   Or from a command prompt: `popcornpatch "C:\GOG Games\Little Big Adventure 2"`. Or copy `popcornpatch.exe` and the
   `POPCORN` folder into the game's folder and double-click `popcornpatch.exe` there.
3. Linux and macOS (the game in DOSBox, or the GOG release under Wine): build the patcher from `source/`
   (`cc -Os -o popcornpatch popcornpatch.c`), put it beside the `POPCORN` folder, and run
   `./popcornpatch "/path/to/the/game"`.

It:

- checks that the game's `LBA2.DOS` is the original one this patch was made for (945,979 bytes, SHA-1
  `98158bbecd9aaa01be25d4c97b94e6025b13dfb3`), and changes nothing if it isn't;
- keeps the original as `LBA2.DOS.ORIGINAL` (an existing backup is never overwritten);
- writes the patched `LBA2.DOS` and checks the result;
- copies Popcorn (`POPCORN.EXE`, `POPCORN.HSC`, `POPCORN.TXT`) into a `POPCORN` folder in the game's folder. If you already
  have a `POPCORN.HSC` there (your high scores), it is kept.

Nothing needs unpacking from the CD: Popcorn comes with the patch.

## Undoing it

Windows: drag the game's folder onto `Restore original LBA2.bat`. Or run `popcornpatch --restore "<game folder>"`.
Either puts `LBA2.DOS.ORIGINAL` back as `LBA2.DOS`; you can delete the `POPCORN` folder afterwards. If the `POPCORN`
folder is missing, the patched game simply does nothing at the terminal, as the original did.

## GOG and Steam

- **GOG**: made for GOG's release (its `LBA2.DOS` is the same file as the 1997 CD's `\LBA2\LBA2.DOS`).
- **Steam**: not checked. If Steam's `LBA2.DOS` is different, the patcher says so and changes nothing.

Only the DOS game is patched (`LBA2.DOS`, run by DOSBox through `LBA2.EXE`); the Windows build inside `LBA2.EXE` is not
touched. Saved games are unaffected.

## Popcorn

Popcorn (c) 1988, 1997 Christophe Lacaze and Frédérick Raynal (LACRAL software). This is the 1997 version, released by
its authors as public domain for non-commercial use, and distributed here unchanged. Keys are in `POPCORN.TXT`. It is a
CGA game with PC-speaker sound.

## For developers

- `popcave.asm`: the code the patch adds (nasm). It sits in the unused end of the game's code object, and is reached
  from the life-script interpreter's jump table entry for `LM_POPCORN` (opcode 144). It calls the game's own routines
  (SaveTimer, FadeToBlackAndSamples, FadeOutVolumeMusic, the C library's getcwd/chdir/spawnl, FadeInVolumeMusic,
  RestoreTimer), sets the game's video mode again, clears the keyboard state, and asks for a full redraw with a fade-in,
  as the game does after a film. The comments list every address it uses.
- `gen_patch.py <retail LBA2.DOS> [nasm]`: assembles it and regenerates the patch data in `popcornpatch.c` (the bytes,
  the original bytes the patcher checks at each place, and the patched file's SHA-1).
- `build.sh` / `build.bat`: regenerate and compile. The patcher is one C file with no dependencies:
  `gcc -static -Os -o popcornpatch.exe popcornpatch.c` (Windows), `cc -Os -o popcornpatch popcornpatch.c` (Linux, macOS).

## Checked

In GOG's DOSBox 0.74-2, on a copy of the game made from the CD image, with the patched `LBA2.DOS` (SHA-1
`f1194b551e21c02cd154bd1008ccd6a8e903c458`):

- Twinsen at the terminal in Otringal's control tower, Action: after the guards' lines, the scene's own script starts
  Popcorn. The unpatched game does the same up to there, then nothing.
- In Popcorn: its keys, key definition, two rounds in keyboard mode, pause and abandon; Esc at its menu returns to the
  tower in the game's screen mode and palette, Twinsen walks and turns, and a game saved afterwards loads.
- Run twice in a row; and with no `POPCORN` folder, nothing happens and the game carries on.
- Sound, from DOSBox's own recording: none of the game's sound during Popcorn, Popcorn's PC-speaker sound, then the game's
  ambient sounds, samples and music back at their volume after it.
- The game clock: it stands still across Popcorn (back to its value from before) and runs at the same rate after.
- The mouse: the game never installs a mouse handler, so Popcorn resetting the driver changes nothing for it.

Not checked: Steam's `LBA2.DOS`, a real GOG install rather than a copy, and playing Popcorn with a real mouse.
