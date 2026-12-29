"""Zuhörer: genaue Spracherkennung mit faster-whisper, falls auf dem PC vorhanden.

Lädt nie etwas herunter, sondern nutzt nur bereits vorhandene Modelle. Eine Zeile je Auftrag, Felder durch
Tabulator getrennt, Texte als Base64 (UTF-8):
  HEAR <Nummer> <WAV-Datei, 16 kHz mono> <Namen und Orte>  ->  HEARD <Nummer> <Text>
Endet, sobald das Spiel die Leitung schließt.
"""
import base64
import os
import sys
import wave

os.environ["HF_HUB_OFFLINE"] = "1"
sys.stdin.reconfigure(encoding="utf-8")
sys.stdout.reconfigure(encoding="utf-8", newline="\n")
# Whisper erfindet bei Rauschen gern Abspanntexte.
PHANTOMS = ("untertitel", "amara.org", "copyright", "vielen dank fürs zuschauen", "www.", "swr 20", "zdf 20")


def answer(*fields):
    sys.stdout.write("\t".join(str(f) for f in fields) + "\n")
    sys.stdout.flush()


def pack(text):
    return base64.b64encode(text.encode("utf-8")).decode("ascii")


def load():
    from faster_whisper import WhisperModel
    problem = "kein Modell"
    for name in ("small", "base", "medium"):
        try:
            threads = max(2, min(6, (os.cpu_count() or 4) // 2))
            return name, WhisperModel(name, device="cpu", compute_type="int8", cpu_threads=threads, local_files_only=True)
        except Exception as error:
            problem = error
    raise RuntimeError(problem)


def main():
    try:
        import numpy as np
        name, model = load()
    except Exception as error:
        answer("MISSING", pack(str(error)))
        return
    answer("READY", name)
    for line in sys.stdin:
        part = line.rstrip("\r\n").split("\t")
        if part[0] != "HEAR" or len(part) < 3:
            continue
        try:
            with wave.open(part[2], "rb") as file:
                sound = np.frombuffer(file.readframes(file.getnframes()), np.int16).astype(np.float32) / 32768.0
            peak = float(np.abs(sound).max()) if sound.size else 0.0
            if 0.0 < peak < 0.5:
                sound = sound * min(0.5 / peak, 8.0)
            hint = base64.b64decode(part[3]).decode("utf-8") if len(part) > 3 else None
            # Ein Versuch genügt. Mit den üblichen Wiederholungen dauert Rauschen über 20 Sekunden und endet in erfundenen Sätzen.
            segments, _ = model.transcribe(sound, language="de", beam_size=2, condition_on_previous_text=False, initial_prompt=hint,
                                           temperature=0.0, without_timestamps=True, max_new_tokens=160)
            text = " ".join(s.text.strip() for s in segments if s.no_speech_prob < 0.75).strip()
            if any(p in text.lower() for p in PHANTOMS):
                text = ""
            answer("HEARD", part[1], pack(text))
        except Exception as error:
            answer("ERROR", part[1], pack(str(error)))


if __name__ == "__main__":
    main()
