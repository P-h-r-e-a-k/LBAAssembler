"""Plays the CC0 orchestra samples (VSCO 2 Community Edition): reads the .wav files, measures each one's pitch, plays notes from the nearest."""
import os, re, json, numpy as np
SR = 44100
NAMES = {'C':0,'D':2,'E':4,'F':5,'G':7,'A':9,'B':11}
def midi(n):
    m = re.fullmatch(r'([A-G])([#b]?)(-?\d)', n); return NAMES[m[1]] + {'#':1,'b':-1,'':0}[m[2]] + 12 * (int(m[3]) + 1)
def hz(m): return 440.0 * 2 ** ((m - 69) / 12)
def read(path):
    b = open(path, 'rb').read(); p = 12; fmt = None
    while p + 8 <= len(b):
        i, n = b[p:p+4], int.from_bytes(b[p+4:p+8], 'little'); d = b[p+8:p+8+n]
        if i == b'fmt ': fmt = np.frombuffer(d[:16], np.dtype('<u2,<u2,<u4,<u4,<u2,<u2'))[0]
        if i == b'data':
            ch, sr, bits, tag = int(fmt[1]), int(fmt[2]), int(fmt[5]), int(fmt[0])
            if bits == 16: x = np.frombuffer(d[:len(d)//2*2], '<i2') / 32768
            elif bits == 24:
                a = np.frombuffer(d[:len(d)//3*3], np.uint8).reshape(-1, 3).astype(np.int32)
                x = ((a[:,0] << 8 | a[:,1] << 16 | a[:,2] << 24) >> 8) / 8388608
            elif bits == 32 and tag != 1: x = np.frombuffer(d[:len(d)//4*4], '<f4').astype(float)
            else: x = np.frombuffer(d[:len(d)//4*4], '<i4') / 2147483648
            return x[:len(x)//ch*ch].reshape(-1, ch), sr
        p += 8 + n + (n & 1)
def trim(x, sr):
    e = np.abs(x).max(1); t = np.argmax(e > 0.02 * e.max()); return x[max(0, t - int(0.004 * sr)):]
def pitch(x, sr, guess):
    """The fundamental near the label's note, any octave: autocorrelation over the note's early body."""
    m = x.mean(1); a = int(0.12 * sr); s = m[a:a + int(0.6 * sr)]
    if len(s) < 4096: s = m[:4096]
    s = (s - s.mean()) * np.hanning(len(s)); n = 1 << (len(s) * 2 - 1).bit_length()
    r = np.fft.irfft(np.abs(np.fft.rfft(s, n)) ** 2)[:len(s) // 2]
    r /= (1 - np.arange(len(r)) / (len(s))) ; best = None
    for o in (-24, -12, 0, 12, 24):
        f = hz(guess + o)
        if not 25 < f < 4500: continue
        lo, hi = sr / f * 0.94, sr / f * 1.06
        i0, i1 = max(2, int(lo)), min(len(r) - 2, int(hi) + 2)
        if i1 <= i0: continue
        k = i0 + int(np.argmax(r[i0:i1])); y0, y1, y2 = r[k-1], r[k], r[k+1]
        d = (y0 - y2) / (2 * (y0 - 2*y1 + y2) + 1e-12); lag = k + np.clip(d, -1, 1)
        if best is None or y1 > best[0] * 1.06: best = (y1, sr / lag, o)   # (a longer lag -- a lower octave -- must earn it: listed low first)
    return best
