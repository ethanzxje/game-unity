#!/usr/bin/env bash
# Records a video of the whole chapter being played by the scripted player, without a headset: runs the
# full-chapter PlayMode scenario (Chapter1ScenarioTests) in the open Unity Editor while
# MyVrGame.EditorTools.Capture.PlayVideoRecorder renders every frame from the player's head into ffmpeg and the
# game's sound into a PCM file, then muxes both into one MP4.
#
#   tools/video/record-chapter.sh [--fps 30] [--size 1920x1080] [--fov 80] [--out <dir>] [--filter <test>] [--scene <name>] [--seconds <n>] [--keep]
#
# --seconds <n> records only n seconds of video and then stops the run (a quick look).
# --scene <name> starts the video when that scene is loaded (Intro, Sea1, LampRoom, Memory360): the run still plays
# the chapter up to there, unrecorded. E.g. the lamp puzzle: --scene LampRoom --seconds 170.
# The frame step is fixed while recording (game time advances 1/fps per frame), so the video is smooth however slow
# the Editor renders; the run takes at least as long as the chapter. Keep 30 fps unless there is a reason: the
# fades are capped at 1/30 s per frame and would run fast in a video with slower-than-real-time frames at 60 fps. The image is the Editor's (Mac GPU), not the Quest's.
# Needs: the Editor open and ready on this project, not in Play mode, and ffmpeg. Only one agent drives the Editor.
# Ends with "VIDEO OK <file>" or "VIDEO FAILED".
KIT="${UNITY_VR_KIT:-$(cd "$(dirname "$0")/../../../unity-vr-kit" 2>/dev/null && pwd)}"
# shellcheck disable=SC1091
. "${KIT:?unity-vr-kit not found: set UNITY_VR_KIT}/tools/playmode/lib.sh"
: "${BUILDS_DIR:=Builds}"

FPS=30; SIZE=1920x1080; FOV=80; OUT=""; KEEP=0; SECONDS_MAX=0; SCENE=""
FILTER="Chapter1_OneRun_StatesInOrderAndDurationsInBands"
TIMEOUT_S="${VIDEO_TIMEOUT:-3600}"
while [[ $# -gt 0 ]]; do
  case "$1" in
    --fps) FPS="$2"; shift ;;
    --size) SIZE="$2"; shift ;;
    --fov) FOV="$2"; shift ;;
    --out) OUT="$2"; shift ;;
    --filter) FILTER="$2"; shift ;;
    --scene) SCENE="$2"; shift ;;
    --seconds) SECONDS_MAX="$2"; shift ;;
    --keep) KEEP=1 ;;
    *) echo "unknown argument: $1"; exit 2 ;;
  esac
  shift
done
[[ "$SIZE" =~ ^([0-9]+)x([0-9]+)$ ]] || { echo "FAIL --size must be <width>x<height>"; exit 2; }
WIDTH="${BASH_REMATCH[1]}"; HEIGHT="${BASH_REMATCH[2]}"
FFMPEG="$(command -v ffmpeg)" || { echo "FAIL ffmpeg not found (brew install ffmpeg)"; exit 2; }
[[ -n "$OUT" ]] || OUT="$PROJECT/$BUILDS_DIR/video/chapter1-$(date +%Y%m%d-%H%M%S)"
mkdir -p "$OUT"; OUT="$(cd "$OUT" && pwd)"
REC="$EDITOR_NAMESPACE.Capture.PlayVideoRecorder"
REQUEST="$PROJECT/Temp/play-video.request"

unity status --project-path "$PROJECT" --no-banner 2>/dev/null | grep -q ready || { echo "FAIL no open/ready Unity Editor for $PROJECT"; exit 2; }
[[ "$(eval_cs 'return UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode ? "playing" : "stopped";')" == stopped ]] \
  || { echo "FAIL the Editor is in Play mode (another run?): stop it first"; exit 2; }
# Compile pending script changes first: a test run started on stale assemblies records with the old recorder.
u() { unity command "$@" --project-path "$PROJECT" --result-only --no-banner 2>/dev/null; }
u script recompile >/dev/null
for _ in $(seq 1 90); do
  ST="$(u script recompile_status)"
  S="$(echo "$ST" | python3 -I -c 'import json,sys; print(json.load(sys.stdin).get("status",""))' 2>/dev/null)"
  [[ "$S" == "completed" || "$S" == "up_to_date" || "$S" == "idle" ]] && break
  sleep 2
done
if echo "$ST" | python3 -I -c 'import json,sys; d=json.load(sys.stdin); sys.exit(0 if d.get("compilationFailed") or d.get("failed") else 1)' 2>/dev/null; then
  echo "FAIL compile errors: run verify.sh"; exit 2
fi
# The assemblies reload after a compile: wait until the Editor answers again.
unity status --until-ready --project-path "$PROJECT" --no-banner >/dev/null 2>&1
for _ in $(seq 1 30); do [[ "$(eval_cs "return $REC.Status();")" == idle ]] && break; sleep 2; done
[[ "$(eval_cs "return $REC.Status();")" == idle ]] || { echo "FAIL $REC is missing or busy (recompile the project)"; exit 2; }

cleanup() { rm -f "$REQUEST"; }
trap cleanup EXIT
printf 'out=%s\nffmpeg=%s\nfps=%s\nwidth=%s\nheight=%s\nfov=%s\nseconds=%s\n' "$OUT" "$FFMPEG" "$FPS" "$WIDTH" "$HEIGHT" "$FOV" "$SECONDS_MAX" > "$REQUEST"
[[ -z "$SCENE" ]] || printf 'scene=%s\n' "$SCENE" >> "$REQUEST"

echo "== Recording $FILTER at ${WIDTH}x${HEIGHT}, $FPS fps, fov $FOV → $OUT"
u test run --mode playmode --filter "$FILTER" --async-tests true >/dev/null
START=$(date +%s); RESULT=""; LAST=0; SHORT=0
while :; do
  RESULT="$(u test status)"
  echo "$RESULT" | python3 -I -c 'import json,sys; s=json.dumps(json.load(sys.stdin)).lower(); sys.exit(0 if ("running" in s or "in_progress" in s) else 1)' || break
  NOW=$(( $(date +%s) - START ))
  # --seconds: the recorder ends by itself (capture.info appears); the rest of the run is not needed.
  if [[ "$SECONDS_MAX" != 0 && -s "$OUT/capture.info" ]]; then echo "  ${SECONDS_MAX}s recorded: stopping the run"; play_stop; SHORT=1; break; fi
  if (( NOW > TIMEOUT_S )); then echo "FAIL the run did not end in ${TIMEOUT_S}s"; play_stop; CHECK_FAIL=1; break; fi
  if (( NOW - LAST >= 30 )); then LAST=$NOW; echo "  … ${NOW}s: $(eval_cs "return $REC.Status();")"; fi
  sleep 2
done
# Stopping Play mode under the test runner logs its own "tests were aborted" errors: remove them, or the next
# verify fails on the console check.
(( SHORT )) && { wait_for '!UnityEditor.EditorApplication.isPlaying' 60; sleep 3; ucmd console clear >/dev/null; }
(( SHORT )) || echo "$RESULT" | python3 -I "$KIT/skills/unity-verify/scripts/summarize_tests.py" playmode \
  || { echo "  NOTE the scenario did not pass: the video shows the run up to the failure"; CHECK_FAIL=1; }
cleanup

# The recorder closes its files when Play mode ends.
INFO="$OUT/capture.info"
for _ in $(seq 1 90); do [[ -s "$INFO" ]] && break; sleep 2; done
[[ -s "$INFO" && -s "$OUT/video.mp4" ]] || { echo "FAIL nothing was recorded (no $INFO): see the Editor console for 'VIDEO' / PlayVideoRecorder lines"; echo "VIDEO FAILED"; exit 1; }
info() { sed -n "s/^$1=//p" "$INFO"; }
FRAMES="$(info frames)"; RATE="$(info audio_rate)"; CHANNELS="$(info audio_channels)"
FINAL="$OUT/chapter1.mp4"
if [[ -s "$OUT/audio.f32" ]]; then
  "$FFMPEG" -y -loglevel error -i "$OUT/video.mp4" -f f32le -ar "$RATE" -ac "$CHANNELS" -i "$OUT/audio.f32" \
    -c:v copy -c:a aac -b:a 192k -ac 2 -shortest -movflags +faststart "$FINAL" || CHECK_FAIL=1
else
  echo "  NOTE no audio was captured: video only"
  "$FFMPEG" -y -loglevel error -i "$OUT/video.mp4" -c copy -movflags +faststart "$FINAL" || CHECK_FAIL=1
fi
[[ -s "$FINAL" ]] || { echo "FAIL mux failed"; echo "VIDEO FAILED"; exit 1; }
(( KEEP )) || rm -f "$OUT/video.mp4" "$OUT/audio.f32"
echo "  sound: peak $(info audio_peak) (0 = silent), up to $(info max_playing_sources) AudioSource(s) playing at once"
echo "  frames $FRAMES at $FPS fps = $(python3 -I -c "print(f'{$FRAMES/$FPS:.1f}')") s, $(du -h "$FINAL" | cut -f1)"
if [[ $CHECK_FAIL == 0 ]]; then echo "VIDEO OK $FINAL"; else echo "VIDEO FAILED (file written: $FINAL)"; fi
exit $CHECK_FAIL
