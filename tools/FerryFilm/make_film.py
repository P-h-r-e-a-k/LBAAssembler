"""Ferry film 1, from rendered frames to the game's film file and the previews.

    make_film.py <frames folder> <out folder> <name> [--sheet] [--mp4] [--shots film1]

    <frames folder>   f0000.png ... (film1.py frames), 640x400
    <out folder>\\<name>.SMK          the film as the engine plays it: 320x200, 256 colours, 15 frames a second, 22,050 Hz sound
    <out folder>\\<name>_sheet.png    a contact sheet (--sheet)
    <out folder>\\<name>.mp4          the rendered frames with the sound, to look at outside the game (--mp4: needs the
                                      imageio-ffmpeg package's ffmpeg)

Each shot gets its own 255 colours (index 0 stays black: the engine paints the bands round a film with it), at the levels a
Smacker palette can hold; the frames are fitted to them with a light fixed dither, so nothing crawls between frames, and a
pixel that has hardly moved keeps the colour it had.
"""
import os
import subprocess
import sys
import wave
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, 'smk'))
sys.path.insert(0, HERE)
import smkenc      # noqa: E402
import film1       # noqa: E402
import sound1      # noqa: E402

HOLD = int(os.environ.get('FERRYFILM_HOLD', '9'))      # (the sum of the three channels' moves, of 255 each)
BAYER = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]], float) / 16 - 0.47


def small(im):
    return np.asarray(im.convert('RGB').resize((320, 200), Image.BOX))


def shot_palette(frames):
    """255 colours for a shot's frames (a sample of them) and black: a 256 x 3 palette at Smacker's levels."""
    pick = frames[::max(1, len(frames) // 12)]
    strip = Image.fromarray(np.concatenate(pick, 0))
    q = strip.quantize(255, method=Image.Quantize.MEDIANCUT, kmeans=4, dither=Image.Dither.NONE)
    pal = np.array(q.getpalette()[:255 * 3], np.uint8).reshape(255, 3)
    pal = np.concatenate([np.zeros((1, 3), np.uint8), pal])
    _, shown = smkenc.snap_palette(pal)
    return shown


def lut_for(pal):
    """The nearest palette entry for every 6-bit-a-channel colour (index 0 kept for true black only)."""
    g = np.arange(64) * 4 + 2
    grid = np.stack(np.meshgrid(g, g, g, indexing='ij'), -1).reshape(-1, 3).astype(np.float32)
    p = pal[1:].astype(np.float32)
    w = np.array([0.30, 0.59, 0.11], np.float32) ** 0.5
    out = np.empty(len(grid), np.uint8)
    for a in range(0, len(grid), 16384):
        d = ((grid[a:a + 16384, None, :] - p[None, :, :]) * w) ** 2
        out[a:a + 16384] = d.sum(2).argmin(1) + 1
    return out.reshape(64, 64, 64)


def fit(rgb, lut):
    h, w, _ = rgb.shape
    d = np.tile(BAYER, (h // 4, w // 4))[:, :, None] * 5.0
    v = np.clip(rgb.astype(float) + d, 0, 255).astype(np.uint8) >> 2
    idx = lut[v[:, :, 0], v[:, :, 1], v[:, :, 2]]
    idx[(rgb.max(2) < 3)] = 0
    return idx


def main(argv):
    src, out, name = argv[0], argv[1], argv[2]
    os.makedirs(out, exist_ok=True)
    total = film1.TOTAL
    big = [Image.open(os.path.join(src, 'f%04d.png' % i)) for i in range(total)]
    frames = [small(im) for im in big]
    pix, pals = [], []
    at = 0
    for shot, n in film1.SHOTS:
        pal = shot_palette(frames[at:at + n])
        lut = lut_for(pal)
        held = shown = None
        for i in range(at, at + n):
            rgb = frames[i].astype(np.int16)
            idx = fit(frames[i], lut)
            if held is not None:
                # a pixel keeps the colour it was given until what it shows has moved by more than HOLD: less for the
                # film to carry (a block that has not changed costs next to nothing), and still water does not shimmer
                keep = np.abs(rgb - held).sum(2) <= HOLD
                idx[keep] = shown[keep]
                held = np.where(keep[:, :, None], held, rgb)
            else:
                held = rgb
            shown = idx
            pix.append(idx); pals.append(pal)
        at += n
        print('shot', shot, n, 'frames: palette fitted')
    pcm = sound1.soundtrack()
    smk = os.path.join(out, name + '.SMK')
    size = smkenc.encode(smk, pix, pals, pcm)
    print('wrote', smk, os.path.getsize(smk), 'bytes')
    if '--sheet' in argv:
        cols, rows = 5, 5
        idx = [round(i * (total - 1) / (cols * rows - 1)) for i in range(cols * rows)]
        sheet = Image.new('RGB', (cols * 324 + 4, rows * 204 + 4), (24, 24, 24))
        for k, i in enumerate(idx):
            sheet.paste(Image.fromarray(pals[i][pix[i]]), (4 + (k % cols) * 324, 4 + (k // cols) * 204))
        sheet.save(os.path.join(out, name + '_sheet.png'))
        print('wrote', os.path.join(out, name + '_sheet.png'), '(the film\'s own 320x200, 256-colour frames)')
    if '--mp4' in argv:
        import imageio_ffmpeg
        wav = os.path.join(out, name + '.wav')
        with wave.open(wav, 'wb') as w:
            w.setnchannels(2); w.setsampwidth(2); w.setframerate(sound1.RATE); w.writeframes(pcm.tobytes())
        mp4 = os.path.join(out, name + '.mp4')
        cmd = [imageio_ffmpeg.get_ffmpeg_exe(), '-y', '-loglevel', 'error', '-framerate', str(film1.FPS), '-i', os.path.join(src, 'f%04d.png'),
               '-i', wav, '-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-crf', '16', '-vf', 'scale=1280:800:flags=lanczos', '-c:a', 'aac', '-b:a', '160k', '-shortest', mp4]
        subprocess.run(cmd, check=True)
        print('wrote', mp4)


if __name__ == '__main__':
    main(sys.argv[1:])
