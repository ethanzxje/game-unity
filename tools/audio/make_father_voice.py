#!/usr/bin/env python3
"""Record the father's radio lines with VoiceStudio (local text-to-speech, docs/game/05-audio.md "Voice production").

Reads Assets/_Game/Data/Radio/father_lines.tsv (text_en: the father speaks English; variants separated by " | ") and writes one WAV per
recording (24 kHz mono) to Assets/_Game/Audio/Voice/Father/VO_Father_<id>_<variant>.wav ('.' in the id becomes
'_'; variants count from 1). ChapterAssetsBuilder gives each line its recording, or the placeholder tone when the
file is missing. Also records the cut-scene lines VO_Intro_01-03 and VO_Memory_01 (same folder; the text of intro.1-3
and memory.narration). Safe to run again: a recording whose text and settings did not change is skipped (manifest
tools/audio/father_voice.manifest.json).

VoiceStudio must be running (MCP server http://127.0.0.1:3900/mcp/); nothing leaves the machine.

    python3 -I tools/audio/make_father_voice.py --dry-run      # list what would be recorded
    python3 -I tools/audio/make_father_voice.py                # record what is missing or changed
    python3 -I tools/audio/make_father_voice.py --only intro.1 # one line
"""
import argparse
import base64
import hashlib
import json
import os
import sys
import time
import urllib.error
import urllib.request
import wave

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
TSV = os.path.join(ROOT, "Assets", "_Game", "Data", "Radio", "father_lines.tsv")
OUT_DIR = os.path.join(ROOT, "Assets", "_Game", "Audio", "Voice", "Father")
MANIFEST = os.path.join(ROOT, "tools", "audio", "father_voice.manifest.json")
URL = "http://127.0.0.1:3900/mcp/"
SEPARATOR = " | "

# 05-audio.md, Voice production: profile C ("Cha (thử C)": male, elderly, very low pitch), user's choice 2026-12-12.
SETTINGS = {"profile_id": "ffbff815", "language": "en", "speed": 0.85, "steps": 32, "format": "wav"}
TIMEOUT_S = 600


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
        wordings = c[8].split(SEPARATOR)
        if len(wordings) != max(1, int(c[3])):
            raise SystemExit("%s:%d: '%s' has %s variants but %d wordings" % (TSV, n, c[0], c[3], len(wordings)))
        for v, text in enumerate(wordings, start=1):
            name = file_name(c[0], v)
            if name in names:
                raise SystemExit("%s:%d: '%s' and '%s' give the same file name %s" % (TSV, n, c[0], names[name], name))
            names[name] = c[0]
            takes.append({"id": c[0], "variant": v, "name": name, "text": text.strip()})
    return takes


# Cut-scene lines (05-audio.md Voice; user 2026-12-13: record them with profile C): file name -> line id whose first
# text_en wording is spoken. Played by the intro timeline and the memory video, not by the radio.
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


def fingerprint(text):
    return hashlib.sha256(json.dumps([text, SETTINGS], ensure_ascii=False, sort_keys=True).encode("utf-8")).hexdigest()[:16]


class VoiceStudio:
    """Minimal MCP client (streamable HTTP) for the local VoiceStudio server."""

    def __init__(self):
        self.session = None
        self.next_id = 0
        self.rpc("initialize", {"protocolVersion": "2025-03-26", "capabilities": {},
                                "clientInfo": {"name": "make_father_voice", "version": "1"}})
        self.rpc("notifications/initialized", None, notify=True)

    def rpc(self, method, params, notify=False):
        body = {"jsonrpc": "2.0", "method": method}
        if params is not None:
            body["params"] = params
        if not notify:
            self.next_id += 1
            body["id"] = self.next_id
        req = urllib.request.Request(URL, data=json.dumps(body).encode("utf-8"), method="POST")
        req.add_header("Content-Type", "application/json")
        req.add_header("Accept", "application/json, text/event-stream")
        req.add_header("X-OmniVoice-Client-Id", "claude")
        if self.session:
            req.add_header("Mcp-Session-Id", self.session)
        with urllib.request.urlopen(req, timeout=TIMEOUT_S) as resp:
            self.session = resp.headers.get("Mcp-Session-Id") or self.session
            raw = resp.read().decode("utf-8")
        if notify or not raw.strip():
            return None
        if raw.lstrip().startswith("{"):
            return json.loads(raw)
        answer = None
        for line in raw.splitlines():
            if line.startswith("data:"):
                data = json.loads(line[5:].strip())
                if data.get("id") == body.get("id"):
                    answer = data
        return answer

    def speak(self, text):
        args = dict(SETTINGS)
        args["text"] = text
        answer = self.rpc("tools/call", {"name": "generate_speech", "arguments": args}) or {}
        result = answer.get("result") or {}
        if "error" in answer or result.get("isError"):
            raise RuntimeError(json.dumps(answer.get("error") or result, ensure_ascii=False)[:300])
        for block in result.get("content", []):
            if block.get("type") == "text":
                data = json.loads(block["text"])
                if data.get("wav_base64"):
                    return base64.b64decode(data["wav_base64"])
        raise RuntimeError("no audio in the answer")


def wav_seconds(path):
    with wave.open(path, "rb") as w:
        return w.getnframes() / float(w.getframerate()), w.getframerate(), w.getnchannels()


def main():
    ap = argparse.ArgumentParser(description=__doc__.split("\n\n")[0])
    ap.add_argument("--dry-run", action="store_true", help="list the recordings, no VoiceStudio call")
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
        done = manifest.get(t["name"], {}).get("fingerprint") == fingerprint(t["text"]) and os.path.exists(path)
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
    try:
        studio = VoiceStudio()
    except (urllib.error.URLError, OSError) as e:
        raise SystemExit("VoiceStudio is not reachable at %s (%s): open the app first." % (URL, e))
    start = time.time()
    failed = 0
    for n, t in enumerate(todo, start=1):
        path = os.path.join(OUT_DIR, t["name"] + ".wav")
        try:
            audio = studio.speak(t["text"])
        except (RuntimeError, urllib.error.URLError, OSError, ValueError) as e:
            failed += 1
            print("  FAIL %s: %s" % (t["name"], e), flush=True)
            continue
        with open(path + ".tmp", "wb") as f:
            f.write(audio)
        os.replace(path + ".tmp", path)
        seconds, rate, channels = wav_seconds(path)
        manifest[t["name"]] = {"id": t["id"], "variant": t["variant"], "text": t["text"],
                               "fingerprint": fingerprint(t["text"]), "seconds": round(seconds, 2),
                               "rate": rate, "channels": channels}
        with open(MANIFEST + ".tmp", "w", encoding="utf-8") as f:
            json.dump(manifest, f, ensure_ascii=False, indent=1, sort_keys=True)
            f.write("\n")
        os.replace(MANIFEST + ".tmp", MANIFEST)
        print("  %3d/%d %s %.1f s (%.0f s elapsed)" % (n, len(todo), t["name"], seconds, time.time() - start), flush=True)
    print("done: %d recorded, %d failed, %.0f s" % (len(todo) - failed, failed, time.time() - start))
    if failed:
        sys.exit(1)


if __name__ == "__main__":
    try:
        main()
    except KeyboardInterrupt:
        sys.exit(130)
