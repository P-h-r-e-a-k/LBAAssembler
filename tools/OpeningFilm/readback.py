"""readback.py <Language>...: reads every clip back with Whisper beside its words; how alike they are (0-1), the length, the room before the next line."""
import os, sys, wave, difflib, re, unicodedata, numpy as np
from faster_whisper import WhisperModel
from lines import CUES, WORDS
ID = dict(English='en', French='fr', German='de', Italian='it', Spanish='es', Portuguese='pt')
m = WhisperModel('small', device='cpu', compute_type='int8', cpu_threads=3, download_root=os.environ.get('WHISPER_MODELS'))
norm = lambda s: re.sub(r'[^a-z ]', '', unicodedata.normalize('NFD', s.lower())).split()
sys.stdout.reconfigure(encoding='utf-8')
for L in sys.argv[1:]:
    for i, ((who, t), words) in enumerate(zip(CUES, WORDS[L]), 1):
        w = wave.open(f'talk/{L}/{who}/{i:03d}_{i:03d}.wav'); x = np.frombuffer(w.readframes(w.getnframes()), '<i2').astype(np.float32) / 32768; sr = w.getframerate(); n = int(len(x) * 16000 / sr)
        y = np.r_[np.zeros(4000), np.interp(np.arange(n) * sr / 16000, np.arange(len(x)), x), np.zeros(4000)].astype(np.float32)
        h = ' '.join(s.text.strip() for s in m.transcribe(y, language=ID[L])[0]); r = difflib.SequenceMatcher(None, ''.join(norm(words)), ''.join(norm(h))).ratio()
        room = (CUES[i][1] if i < len(CUES) else 90.0) - t - len(x) / sr
        print('%s %-10s %2d %.2f  %.1f s, room %+.1f  %s' % ('  ' if r > .9 and room > 0 else '!!', L, i, r, len(x) / sr, room, words if r > .98 else words + '  <-  ' + h))
