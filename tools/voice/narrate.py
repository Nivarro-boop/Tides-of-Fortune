"""Lets Corvin tell the chapters of the story. Reads the texts from SimTale.cs and writes one sound per chapter.
python Unity/Tools/soft.py python tools/voice/narrate.py            missing takes only
python Unity/Tools/soft.py python tools/voice/narrate.py wreck=5    this chapter again with seed 5
corvin.npy holds the codes of the first take. Every other take goes on from it, so it is always the same voice."""
import os, re, sys, time
import numpy as np, soundfile as sf
sys.path.insert(0, os.path.dirname(__file__))
from actor import Actor, RATE

THREADS = 3
HERE, OUT = os.path.dirname(os.path.abspath(__file__)), '.work/voice/corvin'
WHO = ('A dark cinematic narrator in his fifties, native German speaker. Extremely deep velvety bass with a rough edge, mysterious and intimate, '
       'close to the microphone, tense dramatic pauses like in a pirate movie trailer.')
FIRST = 'In der Sichelbucht steht eine Truhe, die seit Jahren keiner holt. Angeblich spukt es dort. Unsinn! Es sind nur Möwen. Hol sie und bring sie heim.'


def texts():
    s = open('Unity/Tides/Assets/Game/Code/SimTale.cs', encoding='utf-8').read()
    t = dict(re.findall(r'_c\("(\w+)",\d,"[^"]*","([^"]*)"', s)); t['end'] = re.search(r'EPILOGUE="([^"]*)"', s)[1]
    return t


if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True); want = dict(a.split('=') for a in sys.argv[1:]); T = texts(); ref = (FIRST, np.load(os.path.join(HERE, 'corvin.npy'))); actor = None
    todo = [k for k in T if (k in want if want else not any(os.path.exists(f'{OUT}/{k}{e}') for e in ('.npy', '.wav')))]
    for k in todo:
        actor = actor or Actor(threads=THREADS); t = time.time(); c = actor.think(T[k], WHO, seed=int(want.get(k, 1)), ref=ref); np.save(f'{OUT}/{k}.npy', c)
        if os.path.exists(f'{OUT}/{k}.wav'): os.remove(f'{OUT}/{k}.wav')
        print(f'{k:10} {len(c) / 12.5:5.1f} s sound in {time.time() - t:4.0f} s', flush=True)
    # Second pass: only the decoder is in memory.
    actor = actor or Actor(threads=THREADS, mouth_only=True); actor.quiet()
    for k in T:
        if os.path.exists(f'{OUT}/{k}.npy') and not os.path.exists(f'{OUT}/{k}.wav'): sf.write(f'{OUT}/{k}.wav', actor.sound(np.load(f'{OUT}/{k}.npy'), ref), RATE, subtype='FLOAT')
    print('done', len(T), 'texts')
