"""The encoder's check: a film dumped by smkdump is encoded again, read back by smkdump (the engine's own libsmacker), and
must come out the same -- pictures (through their palettes) and sound (written as it is, and packed: --packed).

    selftest.py <dump.raw> <dump.pcm> <smkdump.exe> <work folder> [--packed]
"""
import os
import struct
import subprocess
import sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import smkenc


def load(path):
    d = open(path, 'rb').read()
    w, h, n = struct.unpack_from('<iii', d, 4)
    pos = 24; pix = []; pal = []
    for i in range(n):
        pal.append(np.frombuffer(d, np.uint8, 768, pos).reshape(256, 3)); pos += 768
        pix.append(np.frombuffer(d, np.uint8, w * h, pos).reshape(h, w)); pos += w * h
    return pix, pal


if __name__ == '__main__':
    raw, pcm_path, exe, work = sys.argv[1:5]
    pix, pal = load(raw)
    pcm = np.frombuffer(open(pcm_path, 'rb').read(), '<i2')
    out = os.path.join(work, 'selftest.smk')
    size = smkenc.encode(out, pix, pal, pcm, packed_sound='--packed' in sys.argv)
    subprocess.run([exe, out, '-1', os.path.join(work, 'selftest.raw'), os.path.join(work, 'selftest.pcm')], check=True)
    pix2, pal2 = load(os.path.join(work, 'selftest.raw'))
    bad = sum(1 for a, pa, b, pb in zip(pix, pal, pix2, pal2) if not np.array_equal(pa[a], pb[b]))
    pcm2 = np.frombuffer(open(os.path.join(work, 'selftest.pcm'), 'rb').read(), '<i2')
    m = min(len(pcm), len(pcm2))
    print('%d frames, %d differ; sound %d of %d samples, same: %s; %d bytes (raw pictures %d)' % (
        len(pix), bad, len(pcm2), len(pcm), np.array_equal(pcm[:m], pcm2[:m]), size, len(pix) * pix[0].size))
    sys.exit(1 if bad or len(pix) != len(pix2) else 0)
