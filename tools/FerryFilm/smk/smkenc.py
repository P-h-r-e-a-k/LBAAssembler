"""A Smacker (SMK2) encoder for the game's films: 8-bit pictures with a palette (changed on any frame), raw 16-bit PCM sound.

The format, as the engine's libsmacker reads it (native/lba2-classic-community/LIB386/libsmacker):
  header (104 bytes), the frames' sizes, the frames' types, the four big Huffman trees (MMAP, MCLR, FULL, TYPE), the frames.
  A frame: [palette record] [sound of each track] the picture's bit stream -- 4x4 blocks, left to right and down, in runs of
  one kind: mono (two colours and a 16-bit map), full (16 pixels as eight 16-bit pairs), void (as the frame before) or solid.
  Every code is a 16-bit value looked up in a big tree: a Huffman tree whose leaves are spelt with two small byte trees.

This encoder uses no "last values" escapes (the big trees' three cache slots are given values no leaf has). The sound is
written as it is, or (packed_sound) packed as Smacker packs it, as the game's own films have it: each frame's samples as their
steps from the one before (the first as it is), each step's two bytes spelt with a small Huffman tree of their own for each
channel and byte, the four trees at the front of the frame's sound. Films it writes are read back by smkdump (the engine's own
decoder) in selftest().
"""
import heapq
import struct
import numpy as np

SIZETABLE = list(range(1, 60)) + [128, 256, 512, 1024, 2048]
PALMAP = [0x00, 0x04, 0x08, 0x0C, 0x10, 0x14, 0x18, 0x1C, 0x20, 0x24, 0x28, 0x2C, 0x30, 0x34, 0x38, 0x3C,
          0x41, 0x45, 0x49, 0x4D, 0x51, 0x55, 0x59, 0x5D, 0x61, 0x65, 0x69, 0x6D, 0x71, 0x75, 0x79, 0x7D,
          0x82, 0x86, 0x8A, 0x8E, 0x92, 0x96, 0x9A, 0x9E, 0xA2, 0xA6, 0xAA, 0xAE, 0xB2, 0xB6, 0xBA, 0xBE,
          0xC3, 0xC7, 0xCB, 0xCF, 0xD3, 0xD7, 0xDB, 0xDF, 0xE3, 0xE7, 0xEB, 0xEF, 0xF3, 0xF7, 0xFB, 0xFF]
MMAP, MCLR, FULL, TYPE = range(4)


class BitWriter:
    """Bits, least significant first within each byte (as libsmacker's reader takes them)."""

    def __init__(self):
        self.out = bytearray(); self.acc = 0; self.n = 0

    def put(self, value, bits):
        self.acc |= value << self.n; self.n += bits
        if self.n >= 4096:
            whole = self.n // 8
            self.out += (self.acc & ((1 << (whole * 8)) - 1)).to_bytes(whole, 'little')
            self.acc >>= whole * 8; self.n -= whole * 8

    def bytes(self):
        whole = (self.n + 7) // 8
        return bytes(self.out) + self.acc.to_bytes(whole, 'little')


def huffman(freq):
    """A Huffman tree over {symbol: count}: nested (left, right) tuples with symbols at the leaves; one symbol: itself."""
    heap = [(c, i, s) for i, (s, c) in enumerate(sorted(freq.items()))]
    heapq.heapify(heap)
    n = len(heap)
    while len(heap) > 1:
        a = heapq.heappop(heap); b = heapq.heappop(heap)
        heapq.heappush(heap, (a[0] + b[0], n, (a[2], b[2]))); n += 1
    return heap[0][2]


def codes(tree):
    """{symbol: (code, bits)}: the path to each leaf, its first step in the code's lowest bit (0 left, 1 right)."""
    out = {}
    stack = [(tree, 0, 0)]
    while stack:
        node, code, bits = stack.pop()
        if isinstance(node, tuple):
            stack.append((node[0], code, bits + 1))
            stack.append((node[1], code | (1 << bits), bits + 1))
        else:
            out[node] = (code, bits)
    return out


def write_small_tree(bw, tree):
    bw.put(1, 1)
    stack = [tree]
    while stack:
        node = stack.pop()
        if isinstance(node, tuple):
            bw.put(1, 1); stack.append(node[1]); stack.append(node[0])
        else:
            bw.put(0, 1); bw.put(node, 8)
    bw.put(0, 1)


def write_big_tree(bw, freq):
    """A big tree for {16-bit value: count} into bw; returns its codes and its leaf count."""
    if not freq:
        freq = {0: 1}
    tree = huffman(freq)
    lo = huffman(_count(v & 255 for v in freq)); hi = huffman(_count(v >> 8 for v in freq))
    lo_codes, hi_codes = codes(lo), codes(hi)
    bw.put(1, 1)
    write_small_tree(bw, lo); write_small_tree(bw, hi)
    # the three cache slots' marks: values no leaf has, so no leaf is ever an escape
    spare = [v for v in range(65535, 65535 - len(freq) - 4, -1) if v not in freq][:3]
    for v in spare:
        bw.put(v & 255, 8); bw.put(v >> 8, 8)
    stack = [tree]
    while stack:
        node = stack.pop()
        if isinstance(node, tuple):
            bw.put(1, 1); stack.append(node[1]); stack.append(node[0])
        else:
            bw.put(0, 1)
            c, b = lo_codes[node & 255]; bw.put(c, b)
            c, b = hi_codes[node >> 8]; bw.put(c, b)
    bw.put(0, 1)
    return codes(tree), len(freq)


def _count(values):
    out = {}
    for v in values:
        out[v] = out.get(v, 0) + 1
    return out


def snap_palette(pal):
    """A palette (256 x 3, 0..255) at the levels a Smacker palette can hold; returns (six-bit values, the colours shown)."""
    levels = np.array(PALMAP)
    six = np.abs(np.asarray(pal, int)[:, :, None] - levels[None, None, :]).argmin(2)
    return six.astype(np.uint8), levels[six].astype(np.uint8)


def _frame_symbols(pix, prev):
    """The picture's symbols in stream order: a list of (tree, value) -- and, per tree, numpy arrays for the statistics."""
    h, w = pix.shape
    bh, bw_ = h // 4, w // 4
    blocks = pix.reshape(bh, 4, bw_, 4).transpose(0, 2, 1, 3).reshape(bh * bw_, 16)
    mn = blocks.min(1); mx = blocks.max(1)
    solid = mn == mx
    if prev is not None:
        pb = prev.reshape(bh, 4, bw_, 4).transpose(0, 2, 1, 3).reshape(bh * bw_, 16)
        void = (blocks == pb).all(1)
    else:
        void = np.zeros(len(blocks), bool)
    # two colours: every pixel the block's lowest or highest
    mono = ((blocks == mn[:, None]) | (blocks == mx[:, None])).all(1) & ~solid
    kind = np.where(void, 2, np.where(solid, 3, np.where(mono, 0, 1)))
    key = kind.astype(np.int32) | np.where(kind == 3, mn.astype(np.int32) << 8, 0)
    syms = []
    n = len(blocks)
    # mono: the higher colour where the map's bit is set
    bits = (blocks == mx[:, None]).astype(np.uint32)
    maps = (bits << np.arange(16, dtype=np.uint32)[None, :]).sum(1)
    clr = (mx.astype(np.int32) << 8) | mn
    # full: per row, pixels 2,3 then 0,1 (each pair low byte first)
    b = blocks.reshape(n, 4, 4).astype(np.int32)
    full = np.stack([b[:, :, 2] | (b[:, :, 3] << 8), b[:, :, 0] | (b[:, :, 1] << 8)], 2).reshape(n, 8)
    i = 0
    while i < n:
        j = i + 1
        k = key[i]
        while j < n and key[j] == k:
            j += 1
        run = j - i
        while run:
            idx = max(t for t in range(64) if SIZETABLE[t] <= run)
            cnt = SIZETABLE[idx]
            syms.append((TYPE, int(k & 3) | (idx << 2) | (int(k) & 0xFF00)))
            if (k & 3) == 0:
                for q in range(i, i + cnt):
                    syms.append((MCLR, int(clr[q]))); syms.append((MMAP, int(maps[q])))
            elif (k & 3) == 1:
                for q in range(i, i + cnt):
                    for v in full[q]:
                        syms.append((FULL, int(v)))
            i += cnt; run -= cnt
    return syms


def pack_sound(a, channels=2):
    """A frame's 16-bit samples (interleaved) packed as Smacker's DPCM: the unpacked size, then the bits (libsmacker's
    smk_render_audio reads them)."""
    a = np.asarray(a, np.int16).reshape(-1, channels).astype(np.int32)
    d = (np.diff(a, axis=0) & 0xFFFF)
    lo, hi = d & 255, d >> 8
    streams = []
    for c in range(channels):
        streams += [lo[:, c], hi[:, c]]
    bw = BitWriter()
    bw.put(1, 1); bw.put(1 if channels == 2 else 0, 1); bw.put(1, 1)
    tabs = []
    for st in streams:
        u, cnt = np.unique(st, return_counts=True)
        tree = huffman({int(k): int(v) for k, v in zip(u, cnt)}) if len(u) else 0
        write_small_tree(bw, tree)
        tabs.append(codes(tree) if isinstance(tree, tuple) else {tree: (0, 0)})
    first = a[0] & 0xFFFF
    for c in reversed(range(channels)):              # (the right channel's first, then the left's: each high byte first)
        bw.put(int(first[c]) >> 8, 8); bw.put(int(first[c]) & 255, 8)
    order = [(c * 2 + k) for c in range(channels) for k in range(2)]
    for i in range(len(d)):
        for j in order:
            c, b = tabs[j][int(streams[j][i])]
            if b:
                bw.put(c, b)
    return struct.pack('<I', a.size * 2) + bw.bytes()


def _frame_sound(pcm, i, spf, channels, packed):
    """One track's record in frame i: its size, then its samples (silence past the end of them)."""
    a = pcm[i * spf * channels:(i + 1) * spf * channels]
    if len(a) < spf * channels:
        a = np.concatenate([a, np.zeros(spf * channels - len(a), np.int16)])
    raw = pack_sound(a, channels) if packed else a.astype('<i2').tobytes()
    return struct.pack('<I', len(raw) + 4) + raw


def encode(path, frames, palettes, pcm=None, rate=22050, channels=2, usf=66660, progress=None, packed_sound=False, voices=()):
    """frames: 8-bit pictures (h x w arrays, sides multiples of 4). palettes: one 256 x 3 palette (0..255) per frame (the
    same object again where it doesn't change). pcm: int16 samples, interleaved, for the whole film, or None. packed_sound:
    the sound packed (as the game's films have theirs) rather than as it is. voices: up to six more tracks, 1 to 6 (int16,
    mono, or None for a track the film hasn't): an INTRO film's voices, in the engine's order -- French, German, English,
    Spanish, Italian, Portuguese (PLAYACF.CPP). Each is in every frame, silent ones too: the engine halves the music only
    while a voice's track is there, and it would swell in the pauses."""
    tracks = [(pcm, channels)] + [(v, 1) for v in voices]           # (samples, channels) of each track, or None
    assert len(tracks) <= 7
    n = len(frames)
    h, w = frames[0].shape
    all_syms = []
    freqs = [{}, {}, {}, {}]
    prev = None; prev_pal = None
    pal_recs = []
    for i, (pix, pal) in enumerate(zip(frames, palettes)):
        six, shown = snap_palette(pal)
        changed = prev_pal is None or not np.array_equal(six, prev_pal)
        pal_recs.append(six if changed else None)
        syms = _frame_symbols(pix, None if changed else prev)
        for t, v in syms:
            freqs[t][v] = freqs[t].get(v, 0) + 1
        all_syms.append(syms)
        prev = pix; prev_pal = six
        if progress and i % 25 == 0:
            progress('symbols %d/%d' % (i, n))
    tb = BitWriter()
    tables = []; leaves = []
    for t in range(4):
        c, nl = write_big_tree(tb, freqs[t]); tables.append(c); leaves.append(nl)
    trees = tb.bytes()
    trees += b'\0' * (-len(trees) % 4)
    spf = int(round(rate * usf / 1e6))              # samples a frame
    chunks = []
    for i in range(n):
        out = bytearray()
        if pal_recs[i] is not None:
            rec = bytes([193]) + pal_recs[i].tobytes()
            out += rec + b'\0' * (193 * 4 - len(rec))
        for a, ch in tracks:
            if a is not None:
                out += _frame_sound(a, i, spf, ch, packed_sound)
        bw = BitWriter()
        for t, v in all_syms[i]:
            c, b = tables[t][v]
            if b:
                bw.put(c, b)
        vid = bw.bytes()
        out += vid + b'\0' * 4          # (room past the last code: the reader looks a few bits ahead)
        out += b'\0' * (-len(out) % 4)
        chunks.append(bytes(out))
        if progress and i % 25 == 0:
            progress('frames %d/%d' % (i, n))
    with open(path, 'wb') as f:
        f.write(b'SMK2')
        f.write(struct.pack('<IIIiI', w, h, n, -(usf // 10), 0))
        seven = tracks + [(None, 1)] * (7 - len(tracks))
        f.write(struct.pack('<7I', *[spf * ch * 2 if a is not None else 0 for a, ch in seven]))
        f.write(struct.pack('<I', len(trees)))
        f.write(struct.pack('<4I', *[(2 * leaves[t] + 8) * 4 for t in range(4)]))
        f.write(struct.pack('<7I', *[((0x80000000 if packed_sound else 0) | 0x40000000 | 0x20000000 | (0x10000000 if ch == 2 else 0) | rate)
                                     if a is not None else 0 for a, ch in seven]))
        f.write(struct.pack('<I', 0))
        for i, c in enumerate(chunks):
            f.write(struct.pack('<I', len(c) | (1 if pal_recs[i] is not None else 0)))
        for i in range(n):
            f.write(bytes([(1 if pal_recs[i] is not None else 0) | sum(2 << t for t, (a, ch) in enumerate(tracks) if a is not None)]))
        f.write(trees)
        for c in chunks:
            f.write(c)
    return sum(len(c) for c in chunks) + len(trees)
