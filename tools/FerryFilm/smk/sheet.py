"""Contact sheet of a film dumped by smkdump: sheet.py <dump.raw> <out.png> [columns] [frames wanted] [scale]"""
import sys, struct
import numpy as np
from PIL import Image

def load(path):
    d = open(path, 'rb').read()
    w, h, n = struct.unpack_from('<iii', d, 4)
    usf = struct.unpack_from('<d', d, 16)[0]
    frames, pos = [], 24
    for i in range(n):
        pal = np.frombuffer(d, np.uint8, 768, pos).reshape(256, 3); pos += 768
        pix = np.frombuffer(d, np.uint8, w * h, pos).reshape(h, w); pos += w * h
        frames.append(pal[pix])
    return frames, usf

if __name__ == '__main__':
    frames, usf = load(sys.argv[1])
    cols = int(sys.argv[3]) if len(sys.argv) > 3 else 4
    want = int(sys.argv[4]) if len(sys.argv) > 4 else 16
    scale = int(sys.argv[5]) if len(sys.argv) > 5 else 1
    idx = [round(i * (len(frames) - 1) / max(1, want - 1)) for i in range(want)]
    h, w, _ = frames[0].shape
    rows = (want + cols - 1) // cols
    sheet = Image.new('RGB', (cols * (w * scale + 4) + 4, rows * (h * scale + 4) + 4), (30, 30, 30))
    for k, i in enumerate(idx):
        im = Image.fromarray(frames[i]).resize((w * scale, h * scale), Image.NEAREST)
        sheet.paste(im, (4 + (k % cols) * (w * scale + 4), 4 + (k // cols) * (h * scale + 4)))
    sheet.save(sys.argv[2])
    print(len(frames), 'frames', usf)
