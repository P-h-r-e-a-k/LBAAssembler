"""LIFTS, super up: its sound for make_film.py (`--film film10s`): sound10's, at 44,100 Hz and the films' level."""
import sound10

RATE = sound10.OUT_RATE


def soundtrack():
    return sound10.final()
