"""LIFTUC, the ride up in his car: its sound for make_film.py (`--film film8uc`): sound8's with the car, at 44,100 Hz and the films' level."""
import sound8

RATE = sound8.OUT_RATE


def soundtrack():
    return sound8.final('U', car=True)
