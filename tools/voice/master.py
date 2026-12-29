"""Puts the takes of the narrator into the game: same loudness, a little warmth and room, OGG Vorbis.
python Unity/Tools/soft.py python tools/voice/master.py"""
import glob, os
import numpy as np, scipy.signal as ss, soundfile as sf

SRC, DST, RATE = '.work/voice/corvin', 'Unity/Tides/Assets/Resources/assets/audio/corvin', 24000


def bell(x, f, q, db):
    a, w = 10 ** (db / 40), 2 * np.pi * f / RATE; s, c = np.sin(w) / (2 * q), np.cos(w)
    return ss.lfilter([1 + s * a, -2 * c, 1 - s * a], [1 + s / a, -2 * c, 1 - s / a], x)


def master(w):
    e = np.sqrt(np.convolve(w * w, np.ones(480) / 480, 'same')); on = np.where(e > .015 * e.max())[0]; w = w[max(0, on[0] - 960):on[-1] + 4800].astype(np.float64)
    # Pauses of more than 0.9 s become shorter, the player waits for the ship and not for Corvin.
    e = np.sqrt(np.convolve(w * w, np.ones(480) / 480, 'same')); still = e < .012 * e.max(); keep = np.ones(len(w), bool); k = 0
    while k < len(w):
        n = k
        while n < len(w) and still[n]: n += 1
        if n - k > .9 * RATE and n < len(w): keep[k + int(.45 * RATE):n - int(.45 * RATE)] = False
        k = max(n, k + 1)
    w = ss.sosfilt(ss.butter(2, 45, 'high', fs=RATE, output='sos'), w[keep]); w = bell(bell(w, 140, .8, 1.5), 3200, .8, 1.5)
    # A small wooden room: a few early echoes and a short dull tail.
    r = np.random.default_rng(4); n = int(.45 * RATE); tail = r.standard_normal(n) * np.exp(-np.arange(n) / (.075 * RATE)); tail = ss.sosfilt(ss.butter(2, [180, 3400], 'band', fs=RATE, output='sos'), tail); tail /= np.sqrt((tail ** 2).sum())
    w = np.concatenate([w, np.zeros(n)]); wet = ss.fftconvolve(w, tail)[:len(w)]; wet = np.concatenate([np.zeros(int(.012 * RATE)), wet])[:len(w)]; w = w + .085 * wet
    w *= .105 / np.sqrt(np.mean(w[np.abs(w) > .02 * np.abs(w).max()] ** 2)); a = np.abs(w); w = np.where(a > .6, np.sign(w) * (.6 + .36 * np.tanh((a - .6) / .36)), w)
    fade = int(.03 * RATE); w[-fade:] *= np.linspace(1, 0, fade); w[:120] *= np.linspace(0, 1, 120)
    return w.astype(np.float32)


if __name__ == '__main__':
    os.makedirs(DST, exist_ok=True); total = 0
    for p in sorted(glob.glob(SRC + '/*.wav')):
        w, r = sf.read(p, dtype='float32'); assert r == RATE; m = master(w); q = f'{DST}/{os.path.basename(p)[:-4]}.ogg'
        with sf.SoundFile(q, 'w', RATE, 1, format='OGG', subtype='VORBIS', compression_level=.35) as f:
            for i in range(0, len(m), RATE): f.write(m[i:i + RATE])
        total += os.path.getsize(q); print(os.path.basename(q), '%.1f s' % (len(m) / RATE), os.path.getsize(q) // 1024, 'KB')
    print(total // 1024, 'KB')
