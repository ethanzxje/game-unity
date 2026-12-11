#!/usr/bin/env bash
# Fast scenario (any machine, no XR runtime needed): RowingPool opened as GameFlow has it (Persistent + content),
# Play mode for ~5 s: the boat floats at rest (draft band 02-gameplay.md, no drift, no spin, no NaN), the water source
# is live, 0 console errors. Prints PASS/FAIL lines and SCENARIO OK / SCENARIO FAILED.
KIT="${UNITY_VR_KIT:-$(cd "$(dirname "$0")/../../../unity-vr-kit" 2>/dev/null && pwd)}"
# shellcheck disable=SC1091
. "$KIT/tools/playmode/lib.sh"
XRT="$EDITOR_NAMESPACE.Capture.XrCaptureTool"
SCENE="Assets/_Game/Scenes/RowingPool.unity"
echo "== rowingpool-runtime"
# Right after a PlayMode test run the Editor may still be leaving Play mode: give it up to 60 s on its own.
for _ in $(seq 1 30); do
  [[ "$(eval_cs 'return UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode ? "yes" : "no";')" == yes ]] || break
  sleep 2
done
unity status --until-ready --project-path "$PROJECT" --no-banner >/dev/null 2>&1
if [[ "$(eval_cs 'return UnityEditor.EditorApplication.isPlaying ? "yes" : "no";')" == yes ]]; then
  echo "SKIP: the Editor is in Play mode (if the user started it, ask them to stop it)"; exit 2
fi
if [[ "$(uname -s)" == Linux ]]; then
  # Linux Editor: Meta XR Core has no OVRPlugin native library here, so the persistent scene's XR rig (OVRManager)
  # cannot start. Run the content scene alone: boat, water, props and scripts — no rig, no XR. Stated, not hidden.
  echo "  INFO Linux: content scene alone (no Persistent scene / XR rig); rig + XR are checked on Mac, Windows or Quest"
  O="$(eval_cs "if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty) return \"error: unsaved scene\"; UnityEditor.SceneManagement.EditorSceneManager.OpenScene(\"$SCENE\", UnityEditor.SceneManagement.OpenSceneMode.Single); return \"ok\";")"
else
  O="$(eval_cs "return $XRT.OpenForPlay(\"$SCENE\");")"
fi
[[ "$O" == ok ]] || { echo "  FAIL open: $O"; echo "SCENARIO FAILED"; exit 1; }
trap play_stop EXIT
ucmd console clear >/dev/null
play_start
wait_for 'UnityEditor.EditorApplication.isPlaying && UnityEngine.Time.time > 5' 120 || { echo "  FAIL Play mode did not run 5 s"; echo "SCENARIO FAILED"; exit 1; }
B='var b = UnityEngine.Object.FindFirstObjectByType<MyVrGame.Boat.BoatBody>();'
check "boat present" 'v=="yes"' "$(eval_cs "$B return b != null ? \"yes\" : \"no\";")"
check "water source live" 'v=="yes"' "$(eval_cs 'var w = UnityEngine.Object.FindFirstObjectByType<MyVrGame.Water.WaterSource>(); return w != null && w.Query != null ? "yes" : "no";')"
# 02-gameplay.md "At rest on the lagoon waves" (decision log 2026-12-11): over a 10 s window, peak speed <= 0.05 m/s,
# peak |yaw rate| <= 2 deg/s, net drift <= 0.02 m/s. Sampled every ~0.25 s of game time.
IC='System.Globalization.CultureInfo.InvariantCulture'
S="$(eval_cs "$B var p = b.Pose.position; return p.x.ToString(\"F4\", $IC) + \" \" + p.z.ToString(\"F4\", $IC) + \" \" + UnityEngine.Time.time.ToString(\"F3\", $IC);")"
PEAK_V=0; PEAK_Y=0
for _ in $(seq 1 400); do
  R="$(eval_cs "$B return b.Speed.ToString(\"F4\", $IC) + \" \" + b.YawRate.ToString(\"F4\", $IC) + \" \" + UnityEngine.Time.time.ToString(\"F3\", $IC);")"
  read -r V Y T <<<"$R"
  PEAK_V="$(python3 -I -c "print(max($PEAK_V, abs($V)))")"; PEAK_Y="$(python3 -I -c "print(max($PEAK_Y, abs($Y)))")"
  python3 -I -c "import sys; sys.exit(0 if $T - $(cut -d' ' -f3 <<<"$S") >= 10 else 1)" && break
  sleep 0.25
done
E="$(eval_cs "$B var p = b.Pose.position; return p.x.ToString(\"F4\", $IC) + \" \" + p.z.ToString(\"F4\", $IC) + \" \" + UnityEngine.Time.time.ToString(\"F3\", $IC);")"
DRIFT="$(python3 -I -c "a='$S'.split(); b='$E'.split(); import math; print(round(math.hypot(float(b[0])-float(a[0]), float(b[1])-float(a[1])) / max(float(b[2])-float(a[2]), 1e-3), 4))")"
WIN="$(python3 -I -c "print(round(float('$E'.split()[2]) - float('$S'.split()[2]), 2))")"
echo "  INFO window ${WIN} s of game time"
check "window >= 5 s of game time" 'float(v)>=5' "$WIN"
check "at rest on waves: peak speed <= 0.05 m/s" 'float(v)<=0.05' "$PEAK_V"
check "at rest on waves: peak |yaw rate| <= 2 deg/s" 'float(v)<=2' "$PEAK_Y"
check "at rest on waves: net drift <= 0.02 m/s" 'float(v)<=0.02' "$DRIFT"
check "boat roll at rest <= 2 deg" 'abs(float(v))<=2' "$(eval_cs "$B return b.Roll.ToString(\"F3\", System.Globalization.CultureInfo.InvariantCulture);")"
check "boat pose finite" 'v=="yes"' "$(eval_cs "$B var p = b.Pose.position; return float.IsFinite(p.x) && float.IsFinite(p.y) && float.IsFinite(p.z) ? \"yes\" : \"no\";")"
check "console errors" 'v=="0"' "$(console_errors)"
finish
