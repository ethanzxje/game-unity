#!/usr/bin/env python3
"""VieNeu-TTS worker for make_father_voice.py. Runs inside the VieNeu venv (not the system Python).

    <venv>/bin/python -I tools/audio/vieneu_worker.py JOBS.json

JOBS.json = {"voice": "...", "temperature": 0.8, "jobs": [{"text": "...", "seed": 123, "out": "/abs/path.wav"}, ...]}.
Each job: numpy's RNG is seeded with `seed` (VieNeu samples with np.random), `[pause 600ms]` in the text becomes that
much silence between the parts, and the result is written as a WAV at the model's rate. Prints one JSON line per job:
{"out": ..., "ok": true} or {"out": ..., "ok": false, "error": ...}.
"""
import json
import re
import sys

import numpy as np
from vieneu import Vieneu

PAUSE = re.compile(r"\[pause\s+(\d+)\s*ms\]", re.IGNORECASE)


def parts(text):
    """[(text, pause_ms_after)] split on [pause Nms] tags."""
    out, pos = [], 0
    for m in PAUSE.finditer(text):
        out.append((text[pos:m.start()].strip(), int(m.group(1))))
        pos = m.end()
    out.append((text[pos:].strip(), 0))
    return [(t, ms) for t, ms in out if t or ms]


def main():
    spec = json.load(open(sys.argv[1], encoding="utf-8"))
    tts = Vieneu()
    rate = int(getattr(tts, "sample_rate", 48000))
    for job in spec["jobs"]:
        try:
            np.random.seed(int(job["seed"]) % (2 ** 32))
            chunks = []
            for text, pause_ms in parts(job["text"]):
                if text:
                    chunks.append(np.asarray(tts.infer(text, voice=spec["voice"], temperature=spec["temperature"]),
                                             dtype=np.float32).reshape(-1))
                if pause_ms:
                    chunks.append(np.zeros(int(rate * pause_ms / 1000), dtype=np.float32))
            audio = np.concatenate(chunks) if chunks else np.zeros(1, dtype=np.float32)
            tts.save(audio, job["out"])
            print(json.dumps({"out": job["out"], "ok": True}), flush=True)
        except Exception as e:  # report and go on with the next line
            print(json.dumps({"out": job["out"], "ok": False, "error": str(e)[:300]}), flush=True)


if __name__ == "__main__":
    main()
