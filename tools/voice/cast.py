"""The invented people of the game. Two steps:
python Unity/Tools/soft.py python tools/voice/cast.py act [number=seed ...]   plays each of them once (Qwen3-TTS VoiceDesign) into .work/voice/cast
python Unity/Tools/soft.py python tools/voice/cast.py pack                    turns these sounds into the files the game speaks with (Pocket TTS, Kyutai, CC-BY-4.0)
Pocket model: .work/voice/pocket/onnx/german from huggingface.co/KevinAHM/pocket-tts-onnx. No voice belongs to a real person."""
import os, shutil, struct, sys, time
import numpy as np, soundfile as sf

HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
OUT, POCKET, GAME = '.work/voice/cast', '.work/voice/pocket/onnx/german', 'Unity/Tides/Assets/StreamingAssets/res/assets/voice'
N = 'Native German speaker, natural and alive, like an actor in a pirate movie, clean studio recording. '
CAST = [
    ('A grown man, sailor, about thirty years old, friendly warm baritone in a normal male pitch, relaxed, grinning, casual, close to the microphone.', 'Moin, Kapitän. Die Segel sind geflickt, das Deck ist geschrubbt, und der Wind steht genau richtig. Worauf warten wir noch?'),
    ('A weathered old sailor, about sixty-five, hoarse gravelly deep voice, slow, dry humour, a low chuckle.', 'Vierzig Jahre auf See, mein Freund. Ich habe Stürme gesehen, da würde dir der Hut wegfliegen. Und der Kopf gleich mit.'),
    ('A big heavy tavern keeper, man, about fifty-five, deep warm resonant bass voice, calm, cosy, smiling, speaks low and slowly, does not shout.', 'Willkommen, mein Guter. Setz dich ans Feuer, der Rum ist warm, und der Eintopf ist fast frisch. Was darf es denn sein?'),
    ('A sly smuggler and trader, about forty, smooth cunning voice, half whispering, charming and dangerous.', 'Psst, komm näher. Ich habe da etwas für dich, ganz frisch vom Schiff. Woher? Ach, das willst du gar nicht wissen.'),
    ('A grim soldier in his forties, extremely deep bass voice with a gravelly rough edge, slow, menacing and quiet, close to the microphone.', 'Halt. Wer da? Hier kommt keiner vorbei, der nicht bezahlt hat. Also, Name und Schiff. Und zwar ein bisschen plötzlich.'),
    ('A tough female pirate captain, about forty, husky smoky alto, confident, mocking, a rough edge.', 'Du willst mit mir segeln? Dann hör gut zu, Süßwassermatrose. Auf meinem Schiff wird gekämpft, nicht gejammert. Verstanden?'),
    ('A lively young market woman, about twenty-five, bright warm voice, cheerful, laughing while she talks.', 'Frische Mangos, frische Fische! Ach, du bist es! Na, hast du wieder einen Schatz gefunden, oder nur nasse Füße bekommen?'),
    ('An old woman, grandmother, about seventy-five, thin high trembling female voice, warm and kind, telling a secret with a smile.', 'Ach, mein Kind, setz dich her zu mir. Früher, da war das hier alles noch Strand. Und nachts, da haben die Wale gesungen.'),
    ('A mysterious fortune teller, about thirty-five, low breathy velvet female voice, slow and intense.', 'Ich sehe Wasser, viel Wasser. Und ein Licht, tief unten, das auf dich wartet. Gib acht, Kapitän. Es wartet schon sehr lange.'),
    ('A loud resolute woman, about fifty, innkeeper and shipwright, strong energetic voice, impatient but warm-hearted.', 'So, jetzt mal alle herhören! Wer hier arbeitet, der isst auch. Und wer nicht arbeitet, der spült. Du da, ja, genau du!'),
    ('A cheeky ten year old boy, high clear child voice, excited, talking fast.', 'Boah, ist das dein Schiff? Das ist ja riesig! Darf ich mal ans Steuer? Bitte, bitte! Ich mache auch nichts kaputt, versprochen!'),
    ('A curious nine year old girl, high clear child voice, giggling, telling a secret.', 'Weißt du was? Hinter den Felsen wohnt eine Seeschlange. Ich habe sie gesehen! Sie hat mir sogar zugezwinkert. Wirklich wahr!'),
]


def level(w, loud=.09):
    e = np.sqrt(np.convolve(w * w, np.ones(480) / 480, 'same')); on = np.where(e > .02 * e.max())[0]; w = w[max(0, on[0] - 1200):on[-1] + 3600]
    return np.clip(w * loud / np.sqrt(np.mean(w[np.abs(w) > .01 * np.abs(w).max()] ** 2)), -.97, .97)


def sample(w, most=10, quiet=.35):
    """At most ten seconds, cut in a pause and not in a word, with a little silence behind: a new sentence then starts cleanly."""
    w = level(w); e = np.sqrt(np.convolve(w * w, np.ones(1920) / 1920, 'same')); low = e < .12 * np.sqrt(np.mean(w * w)); k = min(len(w), most * 24000)
    while k < len(w) and k > 5 * 24000 and not low[k]: k -= 1
    while k > 1 and low[k - 1]: k -= 1
    w = np.concatenate([w[:k], np.zeros(int(quiet * 24000), np.float32)]); return w[:len(w) // 1920 * 1920].astype(np.float32)


def act(want):
    from actor import Actor, RATE
    os.makedirs(OUT, exist_ok=True); a = None
    for i, (who, text) in enumerate(CAST):
        p = f'{OUT}/{i:02}'
        if (str(i) not in want) if want else os.path.exists(p + '.npy'): continue
        a = a or Actor(threads=3); t = time.time(); c = a.think(text, N + who, seed=int(want.get(str(i), 1))); np.save(p + '.npy', c)
        if os.path.exists(p + '.wav'): os.remove(p + '.wav')
        print(f'{i:2} {len(c) / 12.5:5.1f} s sound in {time.time() - t:4.0f} s  {who[:50]}', flush=True)
    a = a or Actor(threads=3, mouth_only=True); a.quiet()
    for i in range(len(CAST)):
        p = f'{OUT}/{i:02}'
        if os.path.exists(p + '.npy') and not os.path.exists(p + '.wav'): sf.write(p + '.wav', a.sound(np.load(p + '.npy')), RATE, subtype='FLOAT')


def pack():
    import onnxruntime as ort
    from sentencepiece import sentencepiece_model_pb2 as pb
    os.makedirs(GAME, exist_ok=True); o = ort.SessionOptions(); o.intra_op_num_threads = 4
    enc = ort.InferenceSession(f'{POCKET}/mimi_encoder.onnx', o, providers=['CPUExecutionProvider']); bos = np.load(f'{POCKET}/bos_before_voice.npy').reshape(1, 1024)
    # The narrator of the story sits in the tavern too: speaker 12 is made from the take that all chapters go on from.
    files = [f'{OUT}/{i:02}.wav' for i in range(len(CAST))] + [f'{OUT}/corvin.wav']
    with open(f'{GAME}/speakers.bin', 'wb') as f:
        f.write(struct.pack('<i', len(files)))
        for p in files:
            w, r = sf.read(p, dtype='float32'); assert r == 24000; w = sample(w)
            e = enc.run(None, {'audio': w.reshape(1, 1, -1)})[0].reshape(-1, 1024); e = np.concatenate([bos, e]).astype('<f4'); f.write(struct.pack('<i', len(e))); f.write(e.tobytes()); print(p, e.shape)
    m = pb.ModelProto(); m.ParseFromString(open(f'{POCKET}/tokenizer.model', 'rb').read())
    with open(f'{GAME}/letters.bin', 'wb') as f:
        f.write(struct.pack('<i', len(m.pieces)))
        for x in m.pieces: b = x.piece.encode('utf-8'); f.write(struct.pack('<fBB', x.score, x.type, len(b)) + b)
    for a, b in (('text_conditioner.onnx', 'words.onnx'), ('flow_lm_main_int8.onnx', 'thought.onnx'), ('flow_lm_flow_int8.onnx', 'flow.onnx'), ('mimi_decoder_int8.onnx', 'throat.onnx')): shutil.copyfile(f'{POCKET}/{a}', f'{GAME}/{b}')
    print('packed', sum(os.path.getsize(f'{GAME}/{n}') for n in os.listdir(GAME)) // 1000000, 'MB')


if __name__ == '__main__':
    if sys.argv[1] == 'act': act(dict(a.split('=') for a in sys.argv[2:]))
    else: pack()
