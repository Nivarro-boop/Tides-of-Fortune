"""The guests of the taproom as one crowd, mixed from the invented voices of the game (Pocket TTS, Kyutai, CC-BY-4.0).
python Unity/Tools/soft.py python tools/voice/crowd.py
Writes tavern.ogg (music, fire, mugs and the talk of the guests), toast.ogg, hooray.ogg and groan.ogg for the game.
Single takes stay in .work/voice/crowd, so a second run only mixes. Needs onnxruntime, sentencepiece, scipy and soundfile."""
import os, struct, sys, time
import numpy as np
import scipy.signal as ss
import soundfile as sf
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [HERE, os.path.dirname(HERE)]
import tavern
G, OUT, TAKES = 'Unity/Tides/Assets/StreamingAssets/res/assets/voice/', 'Unity/Tides/Assets/Resources/assets/audio/', '.work/voice/crowd/'
HZ = tavern.HZ
TALK = ['Und dann stand der Käpt\'n bis zum Hals im Wasser und hat immer noch Befehle gebrüllt.', 'Nein, nein, die Fässer kommen erst am Donnerstag, das habe ich dir doch gesagt.',
        'Drei Tage Flaute, und der Koch hatte nur noch Zwieback. Das vergesse ich nie.', 'Hast du das neue Schiff im Hafen gesehen? Zwölf Kanonen, sage ich dir.',
        'Ach, komm, einer geht noch. Der Wind dreht sowieso erst morgen früh.', 'Sie hat ihm den Hut vom Kopf geschossen, und er hat sich auch noch bedankt.',
        'Meine Schwester sagt, auf der Insel im Norden spukt es. Ich glaube ihr kein Wort.', 'Gib mir mal das Brot rüber, und den Käse gleich mit.',
        'So einen Sturm hatten wir seit Jahren nicht mehr. Das ganze Segel war hin.', 'Zwanzig Gold für ein Seil? Der Mann ist doch verrückt geworden.',
        'Und was hat sie dann gesagt? Erzähl schon, ich will alles wissen.', 'Morgen laufen wir aus, ganz bestimmt. Das Wetter hält sich, du wirst sehen.']
WHO = [0, 1, 4, 5, 3, 6, 7, 2, 0, 9, 6, 1]
# Single words make the voices babble, so everybody calls a short sentence.
SHORT = {'toast': [(0, 'Prost, ihr alten Seebären!'), (1, 'Zum Wohl, alle miteinander!'), (2, 'Hoch die Krüge, liebe Leute!'), (3, 'Auf dein Wohl, mein Freund!'), (4, 'Prost, auf den Kapitän!'),
                   (5, 'Hoch die Krüge, Freunde!'), (6, 'Zum Wohl, und danke schön!'), (9, 'Na dann, zum Wohl!')],
         'hooray': [(0, 'Jawoll, gut gemacht!'), (1, 'Bravo, so macht man das!'), (2, 'Hurra, das war stark!'), (3, 'Ja, weiter so, mein Freund!'), (4, 'Bravo, ein echter Seemann!'),
                    (5, 'Jawoll, zeig es ihnen!'), (6, 'Hurra, das war großartig!'), (9, 'Bravo, bravo, bravo!')],
         'groan': [(0, 'Oh nein, das war knapp!'), (1, 'Ach, schade, mein Freund.'), (5, 'Oh nein, schon wieder!'), (6, 'Ach, wie schade!'), (9, 'Na, das war wohl nichts!')]}


class Mouth:
    """Same steps as Speech.cs in the game."""

    def __init__(self):
        import onnxruntime as ort
        import sentencepiece as spm
        o = ort.SessionOptions(); o.intra_op_num_threads = 3; o.inter_op_num_threads = 1; o.add_session_config_entry('session.intra_op.allow_spinning', '0')
        self.W, self.T, self.F, self.M = [ort.InferenceSession(G + n + '.onnx', o, providers=['CPUExecutionProvider']) for n in ('words', 'thought', 'flow', 'throat')]
        self.sp = spm.SentencePieceProcessor(); self.sp.Load('.work/voice/pocket/onnx/german/tokenizer.model')
        b = open(G + 'speakers.bin', 'rb').read(); at = 4; self.V = []
        for _ in range(struct.unpack_from('<i', b)[0]):
            k = struct.unpack_from('<i', b, at)[0]; self.V.append(np.frombuffer(b, '<f4', k * 1024, at + 4).reshape(1, k, 1024)); at += 4 + k * 4096

    @staticmethod
    def blank(s, fill):
        r = {}
        for i in s.get_inputs():
            if i.name.startswith('state_'):
                d = [x if isinstance(x, int) else 0 for x in i.shape]
                r[i.name] = np.ones(d, bool) if 'bool' in i.type else np.zeros(d, np.int64) if 'int64' in i.type else np.full(d, fill, np.float32)
        return r

    @staticmethod
    def step(s, state, **k):
        names = [x.name for x in s.get_outputs()]; r = s.run(names, {**k, **state})
        return [x for x, m in zip(r, names) if not m.startswith('out_state_')], {m[4:]: x for x, m in zip(r, names) if m.startswith('out_state_')}

    def say(self, text, v, seed):
        E = lambda *d: np.zeros(d, np.float32); r = np.random.default_rng(seed)
        _, st = self.step(self.T, self.blank(self.T, np.nan), sequence=E(1, 0, 32), text_embeddings=self.V[v]); ids = np.array([self.sp.Encode(text)], np.int64)
        _, st = self.step(self.T, st, sequence=E(1, 0, 32), text_embeddings=self.W.run(None, {'token_ids': ids})[0].reshape(1, -1, 1024))
        x, out, end = np.full((1, 32), np.nan, np.float32), [], 9999
        for k in range(int(np.ceil((ids.shape[1] / 3 + 2) * 12.5))):
            (c, e), st = self.step(self.T, st, sequence=x[None], text_embeddings=E(1, 0, 1024))
            if e[0, 0] > -4 and end == 9999: end = k + 4
            if k >= end: break
            x = r.normal(0, .84, (1, 32)).astype('f4'); x = x + self.F.run(None, {'c': c, 's': E(1, 1), 't': E(1, 1) + 1, 'x': x})[0]; out.append(x)
        st = self.blank(self.M, 0); w = []
        for k in range(0, len(out), 12): (a,), st = self.step(self.M, st, latent=np.concatenate(out[k:k + 12])[None]); w.append(a.ravel())
        return np.concatenate(w)


mouth = None


def take(name, text, v, seed=1):
    global mouth
    p = f'{TAKES}{name}.wav'
    if not os.path.exists(p):
        mouth = mouth or Mouth(); t = time.time(); w = mouth.say('... ' + text, v, seed); sf.write(p, w, 24000, subtype='FLOAT')
        print(f'{name:10} {len(w) / 24000:4.1f} s sound in {time.time() - t:4.1f} s', flush=True)
    w = ss.resample_poly(sf.read(p)[0], HZ // 8000, 3); on = np.where(np.abs(w) > .06 * np.abs(w).max())[0]
    w = w[max(0, on[0] - 300):on[-1] + 2000]
    return w / np.sqrt(np.mean(w * w)) * .1


def best(name, text, v):
    """Several attempts at one call; the one a speech recogniser understands best stays."""
    note = f'{TAKES}{name}.txt'
    if os.path.exists(note): return take(name + 'abcd'[int(open(note).read())], text, v)
    global ear
    from difflib import SequenceMatcher
    if ear is None:
        from faster_whisper import WhisperModel
        ear = WhisperModel('small', device='cpu', compute_type='int8', cpu_threads=3)
    norm = lambda t: ''.join(c for c in t.lower() if c.isalnum()); score = []
    for k in range(4):
        take(name + 'abcd'[k], text, v, 5 + k); w, r = sf.read(f'{TAKES}{name}{"abcd"[k]}.wav', dtype='float32')
        heard = ' '.join(q.text for q in ear.transcribe(ss.resample_poly(w, 2, 3).astype('f4'), language='de', beam_size=1, temperature=0)[0]); score.append(SequenceMatcher(None, norm(text), norm(heard)).ratio())
        if score[-1] > .93: break
    k = int(np.argmax(score)); open(note, 'w').write(str(k)); print(f'{name:10} {score[k]:.2f}  {text}', flush=True)
    return take(name + 'abcd'[k], text, v) if score[k] > .6 else None


ear = None


def room(x, tail=.5, wet=.5, seed=4):
    """Short wooden echo of a full room."""
    r = np.random.default_rng(seed); n = int(tail * HZ); h = r.normal(size=n) * np.exp(-np.arange(n) / HZ * 9) * (np.random.default_rng(seed + 1).random(n) < .12)
    h = ss.sosfilt(ss.butter(1, [200, 2600], fs=HZ, btype='bandpass', output='sos'), h); h /= np.sqrt((h * h).sum())
    y = ss.fftconvolve(np.concatenate([x, np.zeros(n)]), h)[:len(x) + n]
    return np.concatenate([x, np.zeros(n)]) + wet * y


def talk():
    """A loop of overlapping talk: near enough to be alive, too much at once to follow."""
    bed = np.zeros(tavern.LENGTH); r = np.random.default_rng(12)
    w = [take(f'talk{i:02}', t, v) for i, (t, v) in enumerate(zip(TALK, WHO))]
    for lane in range(5):
        at = r.uniform(0, 3); order = list(r.permutation(len(w)))
        while at < tavern.LENGTH / HZ - 1:
            x = w[order[0]]; order = order[1:] + order[:1]; far = [.95, .75, .6, .5, .42][lane]
            x = ss.resample(x, int(len(x) * r.uniform(.94, 1.07))); x = ss.sosfilt(ss.butter(1, [160, 1100 + 1500 * far], fs=HZ, btype='bandpass', output='sos'), x)
            tavern.add(bed, at, x, far); at += len(x) / HZ + r.uniform(.3, 2.2)
    wide = room(np.concatenate([bed, bed]), wet=.9)[tavern.LENGTH:2 * tavern.LENGTH]
    return wide / np.max(np.abs(wide))


def clap(seconds, start, n=13):
    r = np.random.default_rng(3); out = np.zeros(int((seconds + start) * HZ))
    for _ in range(n):
        beat, at, f = r.uniform(.17, .26), start + r.uniform(0, .5), r.uniform(900, 1900)
        while at < start + seconds - .1:
            t = np.arange(int(.03 * HZ)) / HZ; x = r.normal(size=len(t)) * np.exp(-t * 210); x = ss.sosfilt(ss.butter(1, [f * .6, f * 1.7], fs=HZ, btype='bandpass', output='sos'), x)
            k = int(at * HZ); fade = min(1, (start + seconds - at) / 1.1); out[k:k + len(x)] += x[:len(out) - k] * fade * r.uniform(.4, 1); at += beat * r.uniform(.93, 1.07)
    return out


def shout(name, spread, loud=.8):
    r = np.random.default_rng(8); parts = [(r.uniform(0, spread), x) for x in (best(f'{name}{i}', t, v) for i, (v, t) in enumerate(SHORT[name])) if x is not None]
    if name != 'groan': parts += [(r.uniform(.15, spread + .45), ss.resample(x, int(len(x) * r.uniform(.92, 1.08)))) for _, x in parts[:6]]
    out = np.zeros(int((max(a + len(x) / HZ for a, x in parts) + .2) * HZ))
    for a, x in parts: k = int(a * HZ); out[k:k + len(x)] += x * r.uniform(.6, 1)
    out /= np.abs(out).max()
    if name == 'hooray': c = clap(2.6, .35); n = max(len(c), len(out)); out = np.pad(out, (0, n - len(out))) + .5 * np.pad(c, (0, n - len(c))) / np.abs(c).max()
    if name == 'toast':
        for k in range(9):
            t = np.arange(int(.3 * HZ)) / HZ; f = r.uniform(900, 2000); x = sum(np.sin(tavern.T * f * q * t) * np.exp(-t * d) for q, d in [(1, 20), (2.71, 34), (5.2, 60)]); a = int(r.uniform(.25, 1.) * HZ); m = min(len(x), len(out) - a)
            if m > 0: out[a:a + m] += x[:m] * .12
    out = room(out, .6, .5); out *= np.clip((len(out) - np.arange(len(out))) / (.25 * HZ), 0, 1); tavern.store(name, out, loud)


if __name__ == '__main__':
    from pathlib import Path
    os.makedirs(TAKES, exist_ok=True); tavern.OUT = Path(OUT)
    people = talk(); bed = tavern.music() * .62 + people * .34 + tavern.fire() * .30 + tavern.clinks() * .5
    tavern.store('tavern', bed, .8)
    shout('toast', .35); shout('hooray', .5); shout('groan', .4, .6)
