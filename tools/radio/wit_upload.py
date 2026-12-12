#!/usr/bin/env python3
"""Load the radio's 22 intents and training utterances into the team's Wit.ai app.

Reads docs/game/radio/wit-utterances.en.json (list of {text, intent, entities, traits}), creates every intent the
app does not have yet (POST /intents), then trains the utterances (POST /utterances) in batches that respect Wit's
limit of 200 utterances per minute. Safe to run again: existing intents are skipped and Wit merges repeated
utterances.

The Server Access Token (wit.ai -> app -> Management -> Settings) is read from WIT_SERVER_TOKEN or asked for with a
hidden prompt. It is never printed, logged or written to disk.

    python3 -I tools/radio/wit_upload.py --dry-run     # check the file, no network
    python3 -I tools/radio/wit_upload.py               # asks for the token
"""
import argparse
import getpass
import json
import os
import sys
import time
import urllib.error
import urllib.request

API = "https://api.wit.ai"
VERSION = "20240304"
BATCH = 100            # utterances per request
BATCH_PAUSE_S = 65     # Wit: 200 utterances per minute
TIMEOUT_S = 30

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
DEFAULT_FILE = os.path.join(ROOT, "docs", "game", "radio", "wit-utterances.en.json")


def call(token, method, path, body=None):
    data = None if body is None else json.dumps(body).encode("utf-8")
    req = urllib.request.Request(f"{API}{path}?v={VERSION}", data=data, method=method)
    req.add_header("Authorization", f"Bearer {token}")
    req.add_header("Content-Type", "application/json")
    try:
        with urllib.request.urlopen(req, timeout=TIMEOUT_S) as resp:
            return json.loads(resp.read().decode("utf-8") or "null")
    except urllib.error.HTTPError as e:
        detail = e.read().decode("utf-8", "replace")[:300]
        raise SystemExit(f"Wit {method} {path} -> HTTP {e.code}: {detail}")
    except urllib.error.URLError as e:
        raise SystemExit(f"Wit {method} {path} -> network error: {e.reason}")


def load(path):
    with open(path, encoding="utf-8") as f:
        rows = json.load(f)
    if not isinstance(rows, list) or not rows:
        raise SystemExit(f"{path}: expected a non-empty JSON array")
    for i, r in enumerate(rows):
        if not isinstance(r, dict) or not str(r.get("text", "")).strip() or not r.get("intent"):
            raise SystemExit(f"{path}: row {i} needs non-empty 'text' and 'intent'")
        r.setdefault("entities", [])
        r.setdefault("traits", [])
    return rows


def main():
    ap = argparse.ArgumentParser(description=__doc__.split("\n\n")[0])
    ap.add_argument("--file", default=DEFAULT_FILE)
    ap.add_argument("--dry-run", action="store_true", help="validate the file only, no network")
    args = ap.parse_args()

    rows = load(args.file)
    intents = sorted({r["intent"] for r in rows})
    print(f"{len(rows)} utterances, {len(intents)} intents in {os.path.relpath(args.file, ROOT)}")
    for name in intents:
        print(f"  {name:16} {sum(1 for r in rows if r['intent'] == name)}")
    if args.dry_run:
        print("dry run: nothing sent")
        return

    token = os.environ.get("WIT_SERVER_TOKEN") or getpass.getpass("Wit Server Access Token (hidden): ")
    token = token.strip()
    if not token:
        raise SystemExit("no token")

    existing = {i["name"] for i in (call(token, "GET", "/intents") or [])}
    created = 0
    for name in intents:
        if name in existing:
            continue
        call(token, "POST", "/intents", {"name": name})
        created += 1
    print(f"intents: {created} created, {len(intents) - created} already there")

    sent = 0
    for start in range(0, len(rows), BATCH):
        if start:
            print(f"  waiting {BATCH_PAUSE_S} s (Wit limit 200 utterances/min)...")
            time.sleep(BATCH_PAUSE_S)
        batch = rows[start:start + BATCH]
        res = call(token, "POST", "/utterances", batch) or {}
        sent += int(res.get("n", 0))
        print(f"  utterances {start + 1}-{start + len(batch)}: sent={res.get('sent')} n={res.get('n')}")
    print(f"done: {sent}/{len(rows)} utterances queued for training. "
          "Wait until the app finishes training (wit.ai -> Understanding), then test a few phrases there.")


if __name__ == "__main__":
    try:
        main()
    except KeyboardInterrupt:
        sys.exit(130)
