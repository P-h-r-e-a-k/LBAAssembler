"""The opening film's files from its finished frames and sound7.py's sounds.

    python make7.py <frames folder> <sound folder> <out folder> [--no-mpg]

Writes INTROLB.MPG (make_film.make_mpeg: MPEG-1, 1920x1080, 15 a second, 12 megabits; its own sound the music and effects with
nobody speaking and nothing dipped), INTROLB_EN.MP2 ... _PO.MP2 (each language's whole mix, MP2 256k, 44,100 Hz stereo, the
film's length), intro_final.mp4 (1280x720, English, to look at) and a report: every sound's loudness, true peak and length,
measured on the written files.
"""
import os
import subprocess
import sys
import wave

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '..', 'FerryFilm'))
import make_film                                                                        # noqa: E402

FPS, TOTAL = 15, 1364
SR = 44100
CODES = (('English', 'EN'), ('French', 'FR'), ('German', 'DE'), ('Spanish', 'SP'), ('Italian', 'IT'), ('Portuguese', 'PO'))
LOUD = -19.0             # LUFS, every mix
PEAK = -3.4              # dB true peak at most, before the MP2 coder (which adds a few tenths)


def rd(p):
    with wave.open(p) as w:
        assert w.getframerate() == SR and w.getnchannels() == 2 and w.getsampwidth() == 2, p
        return np.frombuffer(w.readframes(w.getnframes()), '<i2').astype(np.float64).reshape(-1, 2) / 32768.0


def measure(ff, path):
    """(LUFS, true peak dB, seconds) of a sound file, by FFmpeg's ebur128."""
    r = subprocess.run([ff, '-hide_banner', '-nostats', '-i', path, '-af', 'ebur128=peak=true', '-f', 'null', '-'], capture_output=True, text=True).stderr
    tail = r[r.rindex('Summary:'):]
    lufs = float(tail.split('I:')[1].split('LUFS')[0])
    peak = float(tail.split('Peak:')[1].split('dBFS')[0])
    dur = [x for x in r.splitlines() if 'time=' in x]
    return lufs, peak, dur


def levelled(ff, src, tmp):
    """A sound at LOUD (less where its peak would pass PEAK), the film's length exactly: int16 stereo."""
    x = rd(src)
    n = TOTAL * SR // FPS
    x = x[:n] if len(x) >= n else np.vstack([x, np.zeros((n - len(x), 2))])
    lufs, peak, _ = measure(ff, src)
    gain = min(LOUD - lufs, PEAK - peak)
    y = np.clip(x * 10 ** (gain / 20), -1, 1)
    pcm = np.round(y * 32767).astype('<i2')
    make_film.write_wav(tmp, pcm, SR)
    return pcm, gain


def main(argv):
    frames, snd, out = argv[0], argv[1], argv[2]
    os.makedirs(out, exist_ok=True)
    ff = make_film.ffmpeg_path()
    missing = [i for i in range(TOTAL) if not os.path.exists(os.path.join(frames, 'f%04d.png' % i))]
    if missing:
        raise SystemExit('frames missing: %d (first %d)' % (len(missing), missing[0]))
    rep = []
    # the six languages
    for lang, code in CODES:
        tmp = os.path.join(out, 'mix_%s.wav' % code)
        _, gain = levelled(ff, os.path.join(snd, 'intro_mix_%s.wav' % lang), tmp)
        mp2 = os.path.join(out, 'INTROLB_%s.MP2' % code)
        subprocess.run([ff, '-y', '-loglevel', 'error', '-i', tmp, '-c:a', 'mp2', '-b:a', '256k', '-ar', str(SR), '-ac', '2', '-f', 'mp2', mp2], check=True)
        lufs, peak, _ = measure(ff, mp2)
        rep.append('%-16s gain %+.1f dB   %.1f LUFS   true peak %.1f dB   %d bytes' % (os.path.basename(mp2), gain, lufs, peak, os.path.getsize(mp2)))
    # the film, its own sound the plain bed
    bed_tmp = os.path.join(out, 'bed.wav')
    bed, gain = levelled(ff, os.path.join(snd, 'intro_music_fx_plain.wav'), bed_tmp)
    rep.append('%-16s gain %+.1f dB (the .MPG\'s own sound)' % ('music + effects', gain))

    class film:
        pass
    film.FPS, film.TOTAL = FPS, TOTAL

    class sound:
        RATE = SR

        @staticmethod
        def soundtrack():
            return bed
    if '--no-mpg' not in argv:
        make_film.make_mpeg([], film, sound, frames, out, 'INTROLB')
    # the film to look at: 1280x720, English
    mp4 = os.path.join(out, 'intro_final.mp4')
    subprocess.run([ff, '-y', '-loglevel', 'error', '-framerate', str(FPS), '-i', os.path.join(frames, 'f%04d.png'), '-i', os.path.join(out, 'mix_EN.wav'),
                    '-frames:v', str(TOTAL), '-vf', 'scale=1280:720:flags=lanczos', '-r', str(FPS), '-c:v', 'libx264', '-preset', 'slow', '-pix_fmt', 'yuv420p',
                    '-crf', argv[argv.index('--crf') + 1] if '--crf' in argv else '21', '-c:a', 'aac', '-b:a', '160k', '-movflags', '+faststart', mp4], check=True)
    rep.append('%-16s %d bytes' % ('intro_final.mp4', os.path.getsize(mp4)))
    with open(os.path.join(out, 'report.txt'), 'w') as f:
        f.write('\n'.join(rep) + '\n')
    print('\n'.join(rep))


if __name__ == '__main__':
    main(sys.argv[1:])
