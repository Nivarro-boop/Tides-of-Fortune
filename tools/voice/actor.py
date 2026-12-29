"""Speaks text with an invented voice: Qwen3-TTS 1.7B VoiceDesign (Alibaba Qwen, Apache-2.0) as an 8 bit ONNX pack, on the processor only.
Model folder: .work/voice/qwen, from huggingface.co/iNdioNicarao/Qwen3-TTS-12Hz-1.7B-VoiceDesign-ONNX (Apache-2.0).
The order of the steps follows run_onnx.py of that pack. New here: a take can go on from an earlier one (ref), so the voice stays the same person."""
import gc, json, os, sys
import numpy as np, onnxruntime as ort
from tokenizers import Tokenizer

RATE, HOP = 24000, 1920
F = lambda x: ort.OrtValue.ortvalue_from_numpy(np.ascontiguousarray(x, dtype=np.float32))
N = lambda x: ort.OrtValue.ortvalue_from_numpy(np.array(x, dtype=np.int64))
wide = lambda a: (np.asarray(a, np.uint16).astype(np.uint32) << 16).view(np.float32)


def pick(logits, rng, heat, top_k, top_p, used=(), penalty=1.0, banned=None):
    s = logits.astype(np.float32, copy=True)
    for t in set(used): s[t] = s[t] * penalty if s[t] < 0 else s[t] / penalty
    if banned is not None: s[banned] = -np.inf
    s /= heat
    order = np.argsort(s)[::-1][:top_k]; p = np.exp(s[order] - s[order[0]]); p[~np.isfinite(p)] = 0; p /= p.sum()
    p[(np.cumsum(p) - p) >= top_p] = 0; p = p.astype(np.float64)
    return int(rng.choice(order, p=p / p.sum()))


class Actor:
    def __init__(self, folder='.work/voice/qwen', threads=4, mouth_only=False):
        at = lambda *n: os.path.join(folder, *n)
        c = self.c = json.load(open(at('config.json'), encoding='utf-8')); t = self.t = c['talker_config']
        self.groups, self.eos, self.pad = t['num_code_groups'], t['codec_eos_token_id'], t['codec_pad_id']
        self.banned = np.zeros(t['vocab_size'], bool); self.banned[-1024:] = True; self.banned[self.eos] = False
        self.words = Tokenizer.from_file(at('tokenizer.json')); self.text = np.load(at('text_embed_bf16.npy'), mmap_mode='r')
        z = np.load(at('text_projection.npz')); self.fc = [z['fc1_w'].T.astype('f4'), z['fc1_b'].astype('f4'), z['fc2_w'].T.astype('f4'), z['fc2_b'].astype('f4')]
        self.first = np.load(at('talker_codec_embed.npy')); self.rest = np.load(at('cp_codec_embeds.npy'), mmap_mode='r')

        def load(name, n):
            o = ort.SessionOptions(); o.intra_op_num_threads = n; o.inter_op_num_threads = 1
            # No busy waiting between the steps, no memory kept for later: the other programs of the computer need both.
            o.add_session_config_entry('session.intra_op.allow_spinning', '0'); o.enable_cpu_mem_arena = False; o.enable_mem_pattern = False
            return ort.InferenceSession(at(*name.split('/')), o, providers=['CPUExecutionProvider'])
        self.load, self.threads = load, threads
        if mouth_only: return
        self.big, self.small = load('lean/talker.onnx' if os.path.exists(at('lean', 'talker.onnx')) else 'talker_q8.onnx', threads), load('cp_backbone_q8.onnx', min(3, threads))
        self.heads = [load(f'cp_heads/head_{k}_q8.onnx', 1) for k in range(self.groups - 1)]
        self.names = {s: ([i.name for i in s.get_inputs()], [o.name for o in s.get_outputs()]) for s in (self.big, self.small)}
        none = np.zeros((1, t.get('num_key_value_heads', 8), 0, t.get('head_dim', 128)), np.float32)
        self.empty = {self.big: [F(none)] * (2 * t['num_hidden_layers']), self.small: [F(none)] * (2 * t['code_predictor_config']['num_hidden_layers'])}

    def run(self, s, x, *more): i, o = self.names[s]; return s.run_with_ort_values(o, dict(zip(i, [F(x), *more])))
    def ids(self, s): return np.array([self.words.encode(s, add_special_tokens=False).ids], np.int64)
    def project(self, ids):
        a, b, c, d = self.fc; x = wide(self.text[ids]) @ a + b
        return (x / (1 + np.exp(-np.clip(x, -60, 60)))) @ c + d

    def follow(self, k, code):
        e = self.rest[k, code]; e = wide(e) if e.dtype == np.uint16 else np.asarray(e, np.float32)
        return e.reshape(1, 1, -1)

    def frame(self, codes): return self.first[codes[0]].reshape(1, 1, -1) + sum(self.follow(k, c) for k, c in enumerate(codes[1:]))

    def start(self, text, who, language):
        t, c = self.t, self.c; e = lambda *i: self.first[np.array([i])]
        bos, eos, pad = np.split(self.project(np.array([[c['tts_bos_token_id'], c['tts_eos_token_id'], c['tts_pad_token_id']]])), 3, axis=1)
        codec = e(t['codec_think_id'], t['codec_think_bos_id'], t['codec_language_id'][language], t['codec_think_eos_id'], self.pad)
        lead = np.concatenate([np.repeat(pad, codec.shape[1] - 1, 1), bos], 1) + codec
        role = self.project(self.ids('<|im_start|>assistant\n')); body = np.concatenate([self.project(self.ids(text)), eos], 1) + e(self.pad)
        return np.concatenate([self.project(self.ids(f'<|im_start|>user\n{who}<|im_end|>\n')), role, lead, body, pad + e(t['codec_bos_id'])], 1), pad

    def quiet(self):
        """Lets go of everything but the decoder."""
        self.big = self.small = self.heads = self.empty = self.names = None; gc.collect()

    def think(self, text, who, seed=1, ref=None, language='german', heat=.9, top_k=50, top_p=1.0, penalty=1.05, longest=420):
        """Returns codes. ref = (text, codes) of an earlier take: the new text goes on where that one ended."""
        rng = np.random.default_rng(seed); x, pad = self.start(text if ref is None else ref[0] + ' ' + text, who, language)
        if ref is not None: x = np.concatenate([x] + [self.frame(f) + pad for f in ref[1]], 1)
        n = x.shape[1]; r = self.run(self.big, x, N(np.ones((1, n))), N(np.arange(n)[None]), *self.empty[self.big]); used, new = [], []
        for step in range(longest):
            ban = self.banned
            if step < 2: ban = ban.copy(); ban[self.eos] = True
            c = pick(r[0].numpy()[0, 0], rng, heat, top_k, top_p, used, penalty, ban)
            if c == self.eos: break
            used.append(c); codes = [c]; y = np.concatenate([r[1].numpy(), self.first[c].reshape(1, 1, -1)], 1); kv, at = self.empty[self.small], [[0, 1]]
            for k in range(self.groups - 1):
                q = self.run(self.small, y, N(at), *kv); kv = q[1:]
                codes.append(pick(self.heads[k].run_with_ort_values(['logits'], {'last_hidden': q[0]})[0].numpy()[0, 0], rng, heat, top_k, top_p))
                y = self.follow(k, codes[-1]); at = [[k + 2]]
            new.append(codes); r = self.run(self.big, self.frame(codes) + pad, N(np.ones((1, n + 1))), N([[n]]), *r[2:]); n += 1
        return np.array(new, np.int64)

    def sound(self, codes, ref=None):
        """Codes to sound. The end of the earlier take goes through the decoder too, so the sound starts without a click."""
        if not hasattr(self, 'out'): self.out = self.load('decoder_12hz_fp32.onnx', self.threads)
        before = [] if ref is None else [list(f) for f in ref[1][-25:]]
        w = self.out.run(['wav'], {'audio_codes': np.array(before + [list(f) for f in codes], np.int64).T[None]})[0][0, 0]
        return w[len(before) * HOP:].astype(np.float32)


if __name__ == '__main__':
    # python tools/voice/actor.py lean <model folder>: keeps the weights in a file of their own. Windows then reads them from the disk when needed and they fill no memory.
    folder = sys.argv[2]; os.makedirs(f'{folder}/lean', exist_ok=True); o = ort.SessionOptions(); o.graph_optimization_level = ort.GraphOptimizationLevel.ORT_ENABLE_BASIC
    o.optimized_model_filepath = f'{folder}/lean/talker.onnx'; o.add_session_config_entry('session.optimized_model_external_initializers_file_name', 'talker.weights')
    o.add_session_config_entry('session.optimized_model_external_initializers_min_size_in_bytes', '4096'); o.add_session_config_entry('session.disable_prepacking', '1'); o.enable_cpu_mem_arena = False
    ort.InferenceSession(f'{folder}/talker_q8.onnx', o, providers=['CPUExecutionProvider']); print('lean', os.listdir(f'{folder}/lean'))
