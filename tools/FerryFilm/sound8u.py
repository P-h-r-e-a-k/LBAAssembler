"""LIFTU's sound for make_film.py (`--film film8u`): sound8's, at 44,100 Hz and the films' level."""
import sound8

RATE = sound8.OUT_RATE


def soundtrack():
    return sound8.final('U')
