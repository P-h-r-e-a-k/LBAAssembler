"""A film (the ferry's, film1; the lighthouse spell's, film2), from rendered frames to the game's film file and the previews.

    make_film.py <frames folder> <out folder> <name> [--film film1|film2] [--rate mbit] [--sheet] [--mp4]
    make_film.py <frames folder> <out folder> <name> --smk [--film ...] [--pack-sound] [--block-hold n] [--sheet] [--mp4]

    <frames folder>   f0000.png ... (the film's frames: film1.py's or film2.py's), 1920x1080 (for --smk any 16:10 size)
    --film            whose storyboard and sound (film1: the ferry, sound1.py; film2: the spell, sound2.py); film1 if not given
    <out folder>\\<name>.MPG          the film as the engine plays it (SOURCES/FILM_FILE.CPP): the frames' own size, true colour, MPEG-1,
                                      15 frames a second, MP2 sound at 44,100 Hz
    --rate            its pictures' megabits a second on the whole (RATE, 12, if not given): two passes, so a still shot leaves
                      its share to the sea
    --smk             the 1997 game's kind instead, as the films were until 2026-12-26:
    --pack-sound      the sound packed as the game's own films have it (Smacker's DPCM) rather than as it is
    --block-hold n    a 4x4 block keeps its colours while its pixels have moved by less than n on the whole (the sum of the
                      three channels, of 255 each: a pixel's own hold is HOLD, 9); 0 (as film 1 is made) if not given
    <out folder>\\<name>.SMK          the film as the engine plays it: 320x200, 256 colours, 15 frames a second, 22,050 Hz sound
    <out folder>\\<name>_sheet.png    a contact sheet (--sheet)
    <out folder>\\<name>.mp4          the rendered frames with the sound, to look at outside the game (--mp4: needs the
                                      imageio-ffmpeg package's ffmpeg, or the one FFMPEG names)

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
import importlib   # noqa: E402

RATE = 12.0                                            # (megabits a second: --rate)
HOLD = int(os.environ.get('FERRYFILM_HOLD', '9'))      # (the sum of the three channels' moves, of 255 each)
BLOCK_PEAK = float(os.environ.get('FERRYFILM_BLOCK_PEAK', '2'))   # (... and none of its pixels by more than this times it: a
                                                                  # raindrop's streak changes a few by more, and gets through)
DITHER = float(os.environ.get('FERRYFILM_DITHER', '5'))         # (the fixed dither's strength, of 255)
BLOCK_HOLD = float(os.environ.get('FERRYFILM_BLOCK_HOLD', '0'))   # (--block-hold: the same for a 4x4 block, its pixels' mean)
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
    d = np.tile(BAYER, (h // 4, w // 4))[:, :, None] * DITHER
    v = np.clip(rgb.astype(float) + d, 0, 255).astype(np.uint8) >> 2
    idx = lut[v[:, :, 0], v[:, :, 1], v[:, :, 2]]
    idx[(rgb.max(2) < 3)] = 0
    return idx


def ffmpeg_path():
    if os.environ.get('FFMPEG'):
        return os.environ['FFMPEG']
    import imageio_ffmpeg
    return imageio_ffmpeg.get_ffmpeg_exe()


def write_wav(path, pcm, rate):
    with wave.open(path, 'wb') as w:
        w.setnchannels(2); w.setsampwidth(2); w.setframerate(rate); w.writeframes(pcm.tobytes())


def make_mpeg(argv, film, sound, src, out, name):
    """The film as MPEG-1: FFmpeg's encoder, its slow choices, two passes. 15 frames a second is not one of MPEG-1's own rates; the
    engine's decoder knows FFmpeg's number for it (LIB386/plmpeg/README.md)."""
    rate = float(argv[argv.index('--rate') + 1]) if '--rate' in argv else RATE
    ff, wav, mpg, log = ffmpeg_path(), os.path.join(out, name + '.wav'), os.path.join(out, name + '.MPG'), os.path.join(out, name + '_pass')
    write_wav(wav, sound.soundtrack(), sound.RATE)
    pictures = ['-framerate', str(film.FPS), '-i', os.path.join(src, 'f%04d.png')]
    # (the colours: BT.601 at video levels, what a player takes MPEG-1 for -- and the decoder's)
    video = ['-frames:v', str(film.TOTAL), '-vf', 'scale=out_color_matrix=bt601:out_range=tv:flags=accurate_rnd+full_chroma_int,format=yuv420p',
             '-c:v', 'mpeg1video', '-r', str(film.FPS), '-strict', 'unofficial', '-b:v', '%dk' % (rate * 1000), '-maxrate', '%dk' % (rate * 2500),
             '-bufsize', '8M', '-g', '15', '-bf', '2', '-mbd', 'rd', '-trellis', '2', '-cmp', 'satd', '-subcmp', 'satd', '-dia_size', '2', '-passlogfile', log]
    subprocess.run([ff, '-y', '-loglevel', 'error'] + pictures + video + ['-pass', '1', '-an', '-f', 'null', os.devnull], check=True)
    subprocess.run([ff, '-y', '-loglevel', 'error'] + pictures + ['-i', wav] + video
                   + ['-pass', '2', '-c:a', 'mp2', '-b:a', '256k', '-ar', '44100', '-ac', '2', '-shortest', '-f', 'mpeg', mpg], check=True)
    for f in os.listdir(out):
        if f.startswith(name + '_pass'):
            os.remove(os.path.join(out, f))
    print('wrote', mpg, os.path.getsize(mpg), 'bytes')
    if '--sheet' in argv:
        cols, rows = 5, 5
        sheet = Image.new('RGB', (cols * 484 + 4, rows * 274 + 4), (24, 24, 24))
        for k in range(cols * rows):
            i = round(k * (film.TOTAL - 1) / (cols * rows - 1))
            im = Image.open(os.path.join(src, 'f%04d.png' % i)).convert('RGB').resize((480, 270), Image.LANCZOS)
            sheet.paste(im, (4 + (k % cols) * 484, 4 + (k // cols) * 274))
        sheet.save(os.path.join(out, name + '_sheet.png'))
    if '--mp4' in argv:
        mp4 = os.path.join(out, name + '.mp4')
        subprocess.run([ff, '-y', '-loglevel', 'error'] + pictures + ['-i', wav, '-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-crf', '17', '-c:a', 'aac',
                        '-b:a', '192k', '-shortest', '-movflags', '+faststart', mp4], check=True)
        print('wrote', mp4)


def main(argv):
    src, out, name = argv[0], argv[1], argv[2]
    which = argv[argv.index('--film') + 1] if '--film' in argv else 'film1'
    film = importlib.import_module(which)
    sound = importlib.import_module('sound' + which[len('film'):])
    os.makedirs(out, exist_ok=True)
    if '--smk' not in argv:
        return make_mpeg(argv, film, sound, src, out, name)
    total = film.TOTAL
    big = [Image.open(os.path.join(src, 'f%04d.png' % i)) for i in range(total)]
    frames = [small(im) for im in big]
    pix, pals = [], []
    at = 0
    block_hold = float(argv[argv.index('--block-hold') + 1]) if '--block-hold' in argv else BLOCK_HOLD
    for shot, n in film.SHOTS:
        pal = shot_palette(frames[at:at + n])
        lut = lut_for(pal)
        held = shown = None
        for i in range(at, at + n):
            rgb = frames[i].astype(np.int16)
            idx = fit(frames[i], lut)
            if held is not None:
                # a pixel keeps the colour it was given until what it shows has moved by more than HOLD: less for the
                # film to carry (a block that has not changed costs next to nothing), and still water does not shimmer
                diff = np.abs(rgb - held).sum(2)
                keep = diff <= HOLD
                if block_hold > 0:
                    # (and a whole 4x4 block keeps what it showed while its pixels have moved by less than block_hold on
                    # the whole: a fleck of faint rain, a cloud's slow drift, cost a block each, a frame each)
                    bd = diff.reshape(50, 4, 80, 4)
                    bm = (bd.mean((1, 3)) <= block_hold) & (bd.max((1, 3)) <= block_hold * BLOCK_PEAK)
                    keep |= np.repeat(np.repeat(bm, 4, 0), 4, 1)
                idx[keep] = shown[keep]
                held = np.where(keep[:, :, None], held, rgb)
            else:
                held = rgb
            shown = idx
            pix.append(idx); pals.append(pal)
        at += n
        print('shot', shot, n, 'frames: palette fitted')
    pcm = sound.soundtrack()
    smk = os.path.join(out, name + '.SMK')
    size = smkenc.encode(smk, pix, pals, pcm, packed_sound='--pack-sound' in argv)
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
        ffmpeg = os.environ.get('FFMPEG')
        if not ffmpeg:
            import imageio_ffmpeg
            ffmpeg = imageio_ffmpeg.get_ffmpeg_exe()
        wav = os.path.join(out, name + '.wav')
        with wave.open(wav, 'wb') as w:
            w.setnchannels(2); w.setsampwidth(2); w.setframerate(sound.RATE); w.writeframes(pcm.tobytes())
        mp4 = os.path.join(out, name + '.mp4')
        cmd = [ffmpeg, '-y', '-loglevel', 'error', '-framerate', str(film.FPS), '-i', os.path.join(src, 'f%04d.png'),
               '-i', wav, '-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-crf', '16', '-vf', 'scale=1280:800:flags=lanczos', '-c:a', 'aac', '-b:a', '160k', '-shortest', mp4]
        subprocess.run(cmd, check=True)
        print('wrote', mp4)


if __name__ == '__main__':
    main(sys.argv[1:])
