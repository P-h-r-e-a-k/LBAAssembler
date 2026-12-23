"""The opening film's frames as the game's film file, whole or a shot at a time (what each shot costs):

    smk6.py cost <frames folder> [--shots title,glide,...] [--block-hold n]    each shot packed alone, its size (no sound)
    smk6.py look <frames folder> <out.png> --frames a,b,c [--cols n]            frames as the film shows them: 320x200, 256 colours
    smk6.py film <frames folder> <out.SMK> [--sound mix.wav] [--block-hold n] [--only a-b]

The packing is the ferry films' (FerryFilm/make_film.py: a palette of 255 colours and black for each shot, a light fixed
dither, a pixel -- and with --block-hold a 4x4 block -- keeping its colour while what it shows has hardly moved), on this
film's storyboard (film6.SHOTS). 320x200, 15 frames a second. The film's sound tracks (the music, the six languages' talk) are
for the final packing and are not here yet: --sound takes one wav (22,050 Hz, 16 bit, stereo) as track 0.
"""
import os
import sys
import wave

import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '..', 'FerryFilm'))
sys.path.insert(0, os.path.join(HERE, '..', 'FerryFilm', 'smk'))
sys.path.insert(0, HERE)
import make_film as MF     # noqa: E402
import smkenc              # noqa: E402
import film6               # noqa: E402


def shots_in(a, b):
    """[(name, first, last)] of the storyboard's shots within frames a .. b."""
    out = []
    for name, f0, f1, *_ in film6.table():
        lo, hi = max(a, f0), min(b, f1)
        if lo <= hi:
            out.append((name, lo, hi))
    return out


PIXEL_HOLD_ONLY = ('shop',)        # a dark picture under a slow camera: blocks that keep their colour show as steps in its dark


def pack(folder, a, b, block_hold):
    """Frames a .. b fitted to their shots' palettes: the pictures (palette indices) and a palette for each."""
    pix, pals = [], []
    for name, lo, hi in shots_in(a, b):
        frames = [MF.small(Image.open(os.path.join(folder, 'f%04d.png' % i))) for i in range(lo, hi + 1)]
        pal = MF.shot_palette(frames)
        lut = MF.lut_for(pal)
        held = shown = None
        for fr in frames:
            rgb = fr.astype(np.int16)
            idx = MF.fit(fr, lut)
            if held is not None:
                diff = np.abs(rgb - held).sum(2)
                keep = diff <= MF.HOLD
                if block_hold > 0 and name not in PIXEL_HOLD_ONLY:
                    bd = diff.reshape(50, 4, 80, 4)
                    bm = (bd.mean((1, 3)) <= block_hold) & (bd.max((1, 3)) <= block_hold * MF.BLOCK_PEAK)
                    keep |= np.repeat(np.repeat(bm, 4, 0), 4, 1)
                # (black is black: a pixel that turns true black, or stops being it, never keeps what it showed -- or a dark
                # figure crossing a wall a few levels above black leaves the wall's colour speckled over itself)
                keep &= ~((idx == 0) ^ (shown == 0))
                idx[keep] = shown[keep]
                held = np.where(keep[:, :, None], held, rgb)
            else:
                held = rgb
            shown = idx
            pix.append(idx); pals.append(pal)
    return pix, pals


def main(argv):
    def opt(name, default):
        return argv[argv.index(name) + 1] if name in argv else default
    block_hold = float(opt('--block-hold', '16'))
    folder = argv[1]
    if argv[0] == 'cost':
        names = opt('--shots', ','.join(n for n, *_ in film6.SHOTS)).split(',')
        total = frames = 0
        tmp = os.path.join(film6.WORK, 'cost_%d.smk' % os.getpid())
        for name, f0, f1, *_ in film6.table():
            if name not in names:
                continue
            pix, pals = pack(folder, f0, f1, block_hold)
            smkenc.encode(tmp, pix, pals, None)
            size = os.path.getsize(tmp); os.remove(tmp)
            n = f1 - f0 + 1
            print('%-8s %4d frames  %8d bytes  %6.1f KB a second' % (name, n, size, size / 1024 / (n / film6.FPS)), flush=True)
            total += size; frames += n
        print('%-8s %4d frames  %8d bytes  %6.1f KB a second; at that rate the whole film\'s pictures (%d frames): %.1f MB'
              % ('all', frames, total, total / 1024 / (frames / film6.FPS), film6.TOTAL, total / frames * film6.TOTAL / 1e6))
    elif argv[0] == 'look':
        # the frames as the film will show them: each fitted with its whole shot (its palette, what its pixels held), twice the size
        want = [int(v) for v in opt('--frames', '').split(',')]
        cols = int(opt('--cols', '3'))
        packed = {}
        ims = []
        for i in want:
            name, f0, f1 = shots_in(i, i)[0][0], *[(r[1], r[2]) for r in film6.table() if r[1] <= i <= r[2]][0]
            if name not in packed:
                packed[name] = pack(folder, f0, f1, block_hold)
            pix, pals = packed[name]
            ims.append((i, name, Image.fromarray(pals[i - f0][pix[i - f0]].astype(np.uint8))))
        from PIL import ImageDraw
        S = Image.new('RGB', (cols * 640, ((len(ims) + cols - 1) // cols) * 400))
        d = ImageDraw.Draw(S)
        for k, (i, name, im) in enumerate(ims):
            x, y = (k % cols) * 640, (k // cols) * 400
            S.paste(im.resize((640, 400), Image.NEAREST), (x, y))
            d.text((x + 5, y + 4), '%s  frame %d  (320x200, 256 colours, x2)' % (name, i), fill=(255, 255, 0))
        S.save(argv[2])
        print('wrote', argv[2])
    elif argv[0] == 'film':
        a, b = (int(v) for v in opt('--only', '0-%d' % (film6.TOTAL - 1)).split('-'))
        pix, pals = pack(folder, a, b, block_hold)
        pcm = None
        if '--sound' in argv:
            w = wave.open(opt('--sound', ''))
            assert w.getframerate() == 22050 and w.getnchannels() == 2 and w.getsampwidth() == 2, 'the sound: 22,050 Hz, 16 bit, stereo'
            x = np.frombuffer(w.readframes(w.getnframes()), '<i2').reshape(-1, 2)
            pcm = x[int(a / film6.FPS * 22050):int((b + 1) / film6.FPS * 22050)].reshape(-1).copy()
        smkenc.encode(argv[2], pix, pals, pcm, packed_sound=True)
        print('wrote', argv[2], os.path.getsize(argv[2]), 'bytes')
    else:
        print(__doc__)


if __name__ == '__main__':
    main(sys.argv[1:])
