#!/usr/bin/env python3
"""Record the father's radio lines with VieNeu-TTS (local Vietnamese text-to-speech, docs/game/05-audio.md "Voice production").

Reads Assets/_Game/Data/Radio/father_lines.tsv (text_vi: the father speaks Vietnamese, user 2026-12-17; variants
separated by " | ") and writes one WAV per
recording (24 kHz mono) to Assets/_Game/Audio/Voice/Father/VO_Father_<id>_<variant>.wav ('.' in the id becomes
'_'; variants count from 1). ChapterAssetsBuilder gives each line its recording, or the placeholder tone when the
file is missing. Also records the cut-scene lines VO_Intro_01-03 and VO_Memory_01 (same folder; the text of intro.1-3
and memory.narration). Safe to run again: a recording whose text and settings did not change is skipped (manifest
tools/audio/father_voice.manifest.json).

Voice: VieNeu-TTS v3 Turbo preset "Phạm Tuyên" (Apache-2.0, commercial use allowed), slowed to 0.9 with ffmpeg atempo
(pitch kept), 24 kHz mono 16-bit. Each recording has a fixed seed, so the same text and settings give the same file.
VieNeu runs in its own venv outside the repo (path in VIENEU_PYTHON, default ~/.venvs/seven-lights-vieneu); make it with
    uv venv --managed-python --python 3.12 ~/.venvs/seven-lights-vieneu
    uv pip install --python ~/.venvs/seven-lights-vieneu/bin/python "vieneu==3.8.7" "tokenizers<1"
The model downloads once from Hugging Face on first use; after that nothing leaves the machine. Needs ffmpeg.

    python3 -I tools/audio/make_father_voice.py --dry-run      # list what would be recorded
    python3 -I tools/audio/make_father_voice.py                # record what is missing or changed
    python3 -I tools/audio/make_father_voice.py --only intro.1 # one line
"""
import argparse
import hashlib
import json
import os
import shutil
import subprocess
import sys
import tempfile
import time
import wave

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
TSV = os.path.join(ROOT, "Assets", "_Game", "Data", "Radio", "father_lines.tsv")
OUT_DIR = os.path.join(ROOT, "Assets", "_Game", "Audio", "Voice", "Father")
MANIFEST = os.path.join(ROOT, "tools", "audio", "father_voice.manifest.json")
WORKER = os.path.join(ROOT, "tools", "audio", "vieneu_worker.py")
VENV_PYTHON = os.environ.get("VIENEU_PYTHON") or os.path.expanduser("~/.venvs/seven-lights-vieneu/bin/python")
SEPARATOR = " | "
TEXT_COLUMN = 7  # text_vi

# 05-audio.md, Voice production: candidate 4 of the 2026-12-17 Vietnamese voice test, the user's choice.
SETTINGS = {"engine": "vieneu-v3-turbo", "vieneu": "3.8.7", "voice": "Phạm Tuyên", "temperature": 0.8,
            "tempo": 0.9, "rate": 24000, "language": "vi"}

# Re-takes: file name -> take number (another seed) for recordings whose first take misread a word (Whisper check
# 2026-12-17, 05-audio.md Voice production). Take 0 = the default seed.
TAKES = {
    "VO_Father_encourage_2": 1, "VO_Father_hint_puzzle_0_2_1": 2, "VO_Father_hint_puzzle_3_3_2": 2,
    "VO_Father_hint_puzzle_6_3_1": 1, "VO_Father_intent_I17_1": 2, "VO_Father_intent_I22_1": 1,
    "VO_Father_keepsake_remember_1": 1,
}


def file_name(line_id, variant):
    """Same rule as FatherVoiceFiles.Name in the game code."""
    return "VO_Father_%s_%d" % (line_id.replace(".", "_"), variant)


def load_lines():
    takes = []
    names = {}
    with open(TSV, encoding="utf-8") as f:
        rows = f.read().split("\n")
    for n, row in enumerate(rows[1:], start=2):
        if not row.strip():
            continue
        c = row.split("\t")
        if len(c) != 9:
            raise SystemExit("%s:%d: expected 9 columns, found %d" % (TSV, n, len(c)))
        wordings = c[TEXT_COLUMN].split(SEPARATOR)
        if len(wordings) != max(1, int(c[3])):
            raise SystemExit("%s:%d: '%s' has %s variants but %d wordings" % (TSV, n, c[0], c[3], len(wordings)))
        for v, text in enumerate(wordings, start=1):
            if not text.strip():
                raise SystemExit("%s:%d: '%s' variant %d has an empty wording" % (TSV, n, c[0], v))
            name = file_name(c[0], v)
            if name in names:
                raise SystemExit("%s:%d: '%s' and '%s' give the same file name %s" % (TSV, n, c[0], names[name], name))
            names[name] = c[0]
            takes.append({"id": c[0], "variant": v, "name": name, "text": text.strip()})
    return takes


# Cut-scene lines (05-audio.md Voice; user 2026-12-13: same voice as the radio): file name -> line id whose first
# text_vi wording is spoken. Played by the intro timeline and the memory video, not by the radio.
CUTSCENE = [("VO_Intro_01", "intro.1"), ("VO_Intro_02", "intro.2"), ("VO_Intro_03", "intro.3"),
            ("VO_Memory_01", "memory.narration")]


def cutscene_takes(takes):
    by_id = {}
    for t in takes:
        if t["variant"] == 1:
            by_id[t["id"]] = t["text"]
    missing = [i for _, i in CUTSCENE if i not in by_id]
    if missing:
        raise SystemExit("cut-scene line(s) missing in %s: %s" % (TSV, ", ".join(missing)))
    return [{"id": line_id, "variant": 1, "name": name, "text": by_id[line_id]} for name, line_id in CUTSCENE]


def fingerprint(text, name=""):
    key = [text, SETTINGS] + ([TAKES[name]] if TAKES.get(name) else [])
    return hashlib.sha256(json.dumps(key, ensure_ascii=False, sort_keys=True).encode("utf-8")).hexdigest()[:16]


def seed(name):
    """Fixed per recording, so a line can be recorded again and give the same file."""
    key = name + ("#%d" % TAKES[name] if TAKES.get(name) else "")
    return int(hashlib.sha256(key.encode("utf-8")).hexdigest()[:8], 16)


def record(todo, on_done):
    """Runs the VieNeu worker on every take, then slows and resamples each result into its final file."""
    if not os.path.exists(VENV_PYTHON):
        raise SystemExit("VieNeu venv not found at %s (set VIENEU_PYTHON; setup in this file's docstring)." % VENV_PYTHON)
    if not shutil.which("ffmpeg"):
        raise SystemExit("ffmpeg not found on PATH.")
    with tempfile.TemporaryDirectory(prefix="father_voice_") as tmp:
        jobs = [{"text": t["text"], "seed": seed(t["name"]), "out": os.path.join(tmp, t["name"] + ".wav")} for t in todo]
        by_out = {j["out"]: t for j, t in zip(jobs, todo)}
        spec = os.path.join(tmp, "jobs.json")
        with open(spec, "w", encoding="utf-8") as f:
            json.dump({"voice": SETTINGS["voice"], "temperature": SETTINGS["temperature"], "jobs": jobs}, f, ensure_ascii=False)
        err_path = os.path.join(tmp, "worker.log")
        with open(err_path, "w", encoding="utf-8") as err:
            proc = subprocess.Popen([VENV_PYTHON, "-I", WORKER, spec], stdout=subprocess.PIPE, stderr=err,
                                    text=True, encoding="utf-8")
            try:
                for line in proc.stdout:
                    try:
                        r = json.loads(line) if line.lstrip().startswith("{") else None
                        t = by_out[r["out"]] if r else None
                    except (ValueError, KeyError, TypeError):
                        t = None
                    if t is None:
                        continue
                    if not r.get("ok"):
                        on_done(t, r.get("error", "failed"))
                        continue
                    final = os.path.join(OUT_DIR, t["name"] + ".wav")
                    staged = os.path.join(tmp, t["name"] + ".final.wav")  # outside Assets/: Unity never sees a half file
                    cmd = ["ffmpeg", "-v", "error", "-y", "-i", r["out"], "-af", "atempo=%g" % SETTINGS["tempo"],
                           "-ar", str(SETTINGS["rate"]), "-ac", "1", "-sample_fmt", "s16", staged]
                    if subprocess.run(cmd).returncode != 0:
                        on_done(t, "ffmpeg failed")
                        continue
                    shutil.move(staged, final)
                    on_done(t, None)
                code = proc.wait()
            finally:
                if proc.poll() is None:
                    proc.terminate()
                    proc.wait()
        if code != 0:
            with open(err_path, encoding="utf-8", errors="replace") as f:
                tail = f.read()[-2000:]
            raise SystemExit("VieNeu worker exited with %d:\n%s" % (code, tail))


def wav_seconds(path):
    with wave.open(path, "rb") as w:
        return w.getnframes() / float(w.getframerate()), w.getframerate(), w.getnchannels()


def main():
    ap = argparse.ArgumentParser(description=__doc__.split("\n\n")[0])
    ap.add_argument("--dry-run", action="store_true", help="list the recordings, no synthesis")
    ap.add_argument("--only", action="append", default=[], help="line id to record (repeatable)")
    ap.add_argument("--force", action="store_true", help="record again even when nothing changed")
    args = ap.parse_args()

    takes = load_lines()
    takes += cutscene_takes(takes)
    if args.only:
        unknown = [i for i in args.only if i not in {t["id"] for t in takes}]
        if unknown:
            raise SystemExit("unknown line id: %s" % ", ".join(unknown))
        takes = [t for t in takes if t["id"] in args.only]
    manifest = {}
    if os.path.exists(MANIFEST):
        with open(MANIFEST, encoding="utf-8") as f:
            manifest = json.load(f)

    todo = []
    for t in takes:
        path = os.path.join(OUT_DIR, t["name"] + ".wav")
        done = manifest.get(t["name"], {}).get("fingerprint") == fingerprint(t["text"], t["name"]) and os.path.exists(path)
        if args.force or not done:
            todo.append(t)
    print("%d recordings in the table, %d to record" % (len(takes), len(todo)))
    if args.dry_run:
        for t in todo:
            print("  %s: %s" % (t["name"], t["text"]))
        return
    if not todo:
        return

    os.makedirs(OUT_DIR, exist_ok=True)
    start = time.time()
    count = {"n": 0, "failed": 0}

    def done(t, error):
        count["n"] += 1
        if error:
            count["failed"] += 1
            print("  FAIL %s: %s" % (t["name"], error), flush=True)
            return
        path = os.path.join(OUT_DIR, t["name"] + ".wav")
        seconds, rate, channels = wav_seconds(path)
        manifest[t["name"]] = {"id": t["id"], "variant": t["variant"], "text": t["text"],
                               "fingerprint": fingerprint(t["text"], t["name"]), "seconds": round(seconds, 2),
                               "rate": rate, "channels": channels}
        with open(MANIFEST + ".tmp", "w", encoding="utf-8") as f:
            json.dump(manifest, f, ensure_ascii=False, indent=1, sort_keys=True)
            f.write("\n")
        os.replace(MANIFEST + ".tmp", MANIFEST)
        print("  %3d/%d %s %.1f s (%.0f s elapsed)" % (count["n"], len(todo), t["name"], seconds, time.time() - start),
              flush=True)

    record(todo, done)
    failed = count["failed"]
    print("done: %d recorded, %d failed, %.0f s" % (len(todo) - failed, failed, time.time() - start))
    if failed:
        sys.exit(1)


if __name__ == "__main__":
    try:
        main()
    except KeyboardInterrupt:
        sys.exit(130)
