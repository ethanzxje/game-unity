#!/usr/bin/env bash
# Fast scenario: in the Meta XR Simulator, RowingPool opened as GameFlow has it (Persistent + content), the two oars
# rest in their oarlocks until the player holds Grip (02-gameplay.md "Rowing" / "Controls and interactions": left hand
# = left oar, right hand = right oar, each held while its Grip is held; decision log 2026-12-12): the InputGateway is registered in its
# anchor, both controllers are tracked, each hand holds its oar, the oars sit on their oarlock pins (drift <= 5 mm), the
# handles are where the hands want them on their sphere (<= 30 mm), and a scripted normal stroke through
# OarRig.DriveHands moves the boat forward. 0 console errors.
# Regression for "cannot paddle with the controllers in the Simulator" (the grip never reached the gateway).
# Linux: no Simulator / OpenXR Editor plugin there; the wiring is covered by OarInputWiringTests and the oars by
# AlwaysHeldOarsTests (PlayMode). Prints PASS/FAIL lines and SCENARIO OK / SCENARIO FAILED.
KIT="${UNITY_VR_KIT:-$(cd "$(dirname "$0")/../../../unity-vr-kit" 2>/dev/null && pwd)}"
# shellcheck disable=SC1091
. "$KIT/tools/playmode/lib.sh"
SCENE="Assets/_Game/Scenes/RowingPool.unity"
echo "== oars-in-hands"
if [[ "$(uname -s)" == Linux ]]; then
  echo "  INFO Linux: no Meta XR Simulator; oars-in-hands is checked on Mac, Windows or Quest"
  echo "SCENARIO OK"; exit 0
fi
for _ in $(seq 1 30); do
  [[ "$(eval_cs 'return UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode ? "yes" : "no";')" == yes ]] || break
  sleep 2
done
if [[ "$(eval_cs 'return UnityEditor.EditorApplication.isPlaying ? "yes" : "no";')" == yes ]]; then
  echo "SKIP: the Editor is in Play mode (if the user started it, ask them to stop it)"; exit 2
fi
O="$(eval_cs "return $XRT.OpenForPlay(\"$SCENE\");")"
[[ "$O" == ok ]] || { echo "  FAIL open: $O"; echo "SCENARIO FAILED"; exit 1; }
trap play_stop EXIT
ucmd console clear >/dev/null
xr_play_start || { echo "SCENARIO FAILED"; exit 1; }
wait_for 'UnityEngine.Time.time > 4' 60 || { echo "  FAIL Play mode did not run 4 s"; echo "SCENARIO FAILED"; exit 1; }
G='var g = UnityEngine.Object.FindFirstObjectByType<MyVrGame.Rowing.OarRig>();'
I='var i = UnityEngine.Object.FindFirstObjectByType<MyVrGame.Controls.InputGateway>();'
B='var b = UnityEngine.Object.FindFirstObjectByType<MyVrGame.Boat.BoatBody>();'
N='UnityEngine.Object.FindFirstObjectByType<MyVrGame.Rowing.RowingScenarioRunner>()'
L='MyVrGame.Controls.Hand.Left'; R='MyVrGame.Controls.Hand.Right'
F='"F4", System.Globalization.CultureInfo.InvariantCulture'
check "input gateway present" 'v=="yes"' "$(eval_cs "$I return i != null ? \"yes\" : \"no\";")"
check "controllers tracked (left right)" 'v=="True True"' "$(eval_cs "$I return i.GetHand($L).Tracked + \" \" + i.GetHand($R).Tracked;")"
# Grip-to-hold (user decision 2026-12-12): the Simulator's controllers are tracked with the Grip up, so no oar is held.
check "no Grip, no oar held (left right)" 'v=="False False"' "$(eval_cs "$G return g.IsHeld($L) + \" \" + g.IsHeld($R);")"
check "left hand holds the port oar, right the starboard oar" 'v=="Left Right"' "$(eval_cs "$G return g.Oar($L).Side + \" \" + g.Oar($R).Side;")"
check "pin drift from the oarlocks <= 0.005 m" 'float(v)<=0.005' "$(eval_cs "$G return System.Math.Max(g.PinDrift($L), g.PinDrift($R)).ToString($F);")"
# Handle to where the hand wants it on the handle sphere: ghost limit 30 mm (07-comfort.md).
check "handle at the hand target <= 0.03 m" 'float(v)<=0.03' "$(eval_cs "$G return System.Math.Max(g.Separation($L), g.Separation($R)).ToString($F);")"
check "visual oars on the physics oars <= 0.002 m" 'float(v)<=0.002' "$(eval_cs "$G var m = 0f; foreach (var t in UnityEngine.Object.FindObjectsByType<UnityEngine.LODGroup>(UnityEngine.FindObjectsSortMode.None)) { if (t.name == \"Oar_L\") m = System.Math.Max(m, (t.transform.position - g.Oar($L).transform.position).magnitude); if (t.name == \"Oar_R\") m = System.Math.Max(m, (t.transform.position - g.Oar($R).transform.position).magnitude); } return m.ToString($F);")"
# One scripted normal stroke (push both handles toward the bow, blades in) moves the boat forward.
eval_cs "$I i.ResetHapticPeak(); return \"ok\";" >/dev/null
eval_cs "$N.Play(MyVrGame.Rowing.RowingStrokeKind.Normal, MyVrGame.Boat.BoatSide.Right); return \"ok\";" >/dev/null
wait_for "$N.Script != null && $N.Script.StrokeIndex >= 1" 30 || echo "  INFO the scripted stroke did not finish in 30 s"
check "boat forward speed after one scripted push stroke >= 0.2 m/s" 'float(v)>=0.2' "$(eval_cs "$B return b.ForwardSpeed.ToString($F);")"
# Haptics reach the gateway: the catch bite (0.6-1.0) on both hands during the stroke.
check "haptic peak sent to both hands during the stroke >= 0.6 (left right)" 'min(float(x) for x in v.split())>=0.6' "$(eval_cs "$I return i.HapticPeak($L).ToString($F) + \" \" + i.HapticPeak($R).ToString($F);")"
check "pin drift after the stroke <= 0.005 m" 'float(v)<=0.005' "$(eval_cs "$G return g.MaxPinDrift.ToString($F);")"
eval_cs "$N.Stop(); return \"ok\";" >/dev/null
check "console errors" 'v=="0"' "$(console_errors)"
finish
