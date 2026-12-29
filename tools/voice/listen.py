"""Checks the spoken sentences of the test voicebox: is every word understood, how deep and how rough is the voice.
python tools/voice/listen.py [folder]   checks the thirteen voices of the game
python tools/voice/listen.py corvin     checks the chapters told by Corvin   (needs faster-whisper, numpy, scipy, soundfile)"""
import difflib, re, sys, glob, numpy as np, soundfile as sf, scipy.signal as ss
from faster_whisper import WhisperModel
sys.path.insert(0, 'tools/voice')
if 'corvin' in sys.argv:
    import narrate
    WORK = [(f'Unity/Tides/Assets/Resources/assets/audio/corvin/{k}.ogg', t) for k, t in narrate.texts().items()]
else:
    F = sys.argv[1] if len(sys.argv) > 1 else '.work/abnahme/runs/voicebox'
    L = re.findall(r'^\t\t"([^"]{25,}[.!?])"', open('Unity/Tides/Assets/Game/Tests/TestVoicebox.cs', encoding='utf-8').read(), re.M); WORK = [(f'{F}/voice_{i}.wav', t) for i, t in enumerate(L)]
W = WhisperModel('small', device='cpu', compute_type='int8', cpu_threads=3); bad = 0
norm = lambda s: ''.join(c for c in s.lower().replace('80', 'achtzig').replace('100', 'hundert').replace('10', 'zehn') if c.isalnum() or c == ' ').split()
for p, line in WORK:
    w, r = sf.read(p, dtype='float32'); x = ss.resample_poly(w, 160, r // 100); t = ' '.join(s.text.strip() for s in W.transcribe(x.astype('f4'), language='de')[0]); f = []
    for k in range(0, len(x) - 1600, 640):
        a = x[k:k + 1600]
        if np.sqrt((a * a).mean()) < .04: continue
        c = np.correlate(a, a, 'full')[1599:]; c /= c[0] + 1e-9; q = 40 + np.argmax(c[40:290])
        if c[q] > .45: f.append(16000 / q)
    # Compared letter by letter: a recogniser that writes a rare name differently is not a mistake of the voice.
    same = difflib.SequenceMatcher(None, ''.join(norm(line)), ''.join(norm(t)), autojunk=False).ratio(); bad += same < .9
    print(p.rsplit('/', 1)[-1], '%.1f s' % (len(w) / r), 'same %.2f' % same, 'period %.0f Hz' % np.median(f) if f else '-', '' if same >= .95 else '<<< ' + t, flush=True)
print(bad, 'unclear')
