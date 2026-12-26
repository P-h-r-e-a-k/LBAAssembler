# pl_mpeg

MPEG-1 video, MP2 sound and MPEG program streams, by Dominic Szablewski: https://github.com/phoboslab/pl_mpeg, commit
`c871f2be022ece7ef4f64230b4fb8e1fb9eb6023` (2025-12-30). MIT licence, in the file's head.

It decodes the films in files of their own (`VIDEO/<NAME>.MPG`, `SOURCES/FILM_FILE.CPP`): Smacker, the 1997 game's format, has 256 colours a
picture and grows to hundreds of megabytes at 1920x1080.

One change: picture rate codes 9 to 13 are 15, 5, 10, 12 and 15 pictures a second, as FFmpeg writes them with `-strict unofficial`.
