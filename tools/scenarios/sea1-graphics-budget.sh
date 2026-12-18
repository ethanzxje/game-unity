#!/usr/bin/env bash
# Sum triangles once per renderer inside either eye, after an editor estimate of the active LOD.
# This is not pixel occlusion, the submitted/pass counter, or a Quest performance measurement.
# Run from the project with a clean open Editor; output is a reproducible TSV.
# --showcase <pass> captures the fixed Mobile XR route in docs/captures/sea1-showcase/<pass>.
set -eo pipefail
KIT="${UNITY_VR_KIT:-$(cd "$(dirname "$0")/../../../unity-vr-kit" && pwd)}"
# shellcheck disable=SC1091
. "$KIT/tools/playmode/lib.sh"
# Don't query the CLI bridge during domain reload. XrCaptureTool acknowledges EnteredPlayMode.
# The shared xr_play_start also verifies the first 60 frames and the Meta XR runtime.
play_start() {
    local marker="$PROJECT/Temp/Sea1WaitingForPlay" start=$SECONDS
    ucmd editor set_auto_tick --enabled true --persist false >/dev/null || return 1
    : > "$marker"
    ucmd editor.playmode start >/dev/null || return 1
    while [[ -f "$marker" ]]; do
        if (( SECONDS - start > 300 )); then echo "FAIL waiting for EnteredPlayMode" >&2; exit 1; fi
        sleep 1
    done
}
SCENE="Assets/_Game/Scenes/Sea1.unity"
out=""
quality=""
mobile_aa=""
if [[ "${1:-}" == --showcase ]]; then
    [[ $# == 2 && "$2" =~ ^[a-zA-Z0-9_-]+$ ]] || { echo "Expected one pass name" >&2; exit 2; }
    out="$CAPTURES_DIR/sea1-showcase/$2"
    set -- S1_Start S2_Jetty S3_Midway S4_Rocks S6_Back S7_PovDown S12_DockShelfDown S13_HorizonLow S32_Seated S33_Island
    mkdir -p "$CAPTURES_DIR/sea1-showcase"
    mkdir "$out" || { echo "Use a fresh capture pass to preserve existing evidence" >&2; exit 2; }
    EVAL_TIMEOUT=120
fi
busy="$(eval_cs 'return UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode ? "yes" : "no";')"
if [[ "$busy" != no ]]; then
    echo "SKIP: Editor playing or unavailable ($busy)" >&2
    exit 2
fi
result="$(eval_cs "return $XRT.OpenForPlay(\"$SCENE\");")"
[[ "$result" == ok ]] || { echo "FAIL open: $result" >&2; exit 1; }
# URP writes its sample count back into the legacy Mobile tier on activation.
mobile_setting='var i=System.Array.IndexOf(UnityEngine.QualitySettings.names,"Mobile");
if(i<0)return "missing Mobile";
var so=new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
var aa=so.FindProperty("m_QualitySettings").GetArrayElementAtIndex(i).FindPropertyRelative("antiAliasing");'
restore_session() {
    local restored
    eval_cs "return $XRT.End();" >/dev/null
    play_stop
    wait_for '!UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode' 60 || exit 1
    if [[ -n "$quality" ]]; then
        restored="$(eval_cs "UnityEngine.QualitySettings.SetQualityLevel($quality,true);
            return UnityEngine.QualitySettings.GetQualityLevel().ToString();")"
        [[ "$restored" == "$quality" ]] || { echo "FAIL restore quality $quality: $restored" >&2; exit 1; }
        if [[ "$mobile_aa" =~ ^[0-9]+$ ]]; then
            restored="$(eval_cs "$mobile_setting
                if (aa.intValue != $mobile_aa) { aa.intValue=$mobile_aa; so.ApplyModifiedPropertiesWithoutUndo(); }
                return aa.intValue.ToString();")"
            [[ "$restored" == "$mobile_aa" ]] || { echo "FAIL restore Mobile MSAA: $restored" >&2; exit 1; }
        fi
    fi
}
trap restore_session EXIT
if [[ -n "$out" ]]; then
    mobile_aa="$(eval_cs "$mobile_setting return aa.intValue.ToString();")"
    [[ "$mobile_aa" =~ ^[0-9]+$ ]] || { echo "$mobile_aa" >&2; exit 1; }
    quality="$(eval_cs 'return UnityEngine.QualitySettings.GetQualityLevel().ToString();')"
    [[ "$quality" =~ ^[0-9]+$ ]] || { echo "$quality" >&2; quality=""; exit 1; }
    result="$(eval_cs 'var i=System.Array.IndexOf(UnityEngine.QualitySettings.names,"Mobile");
        if(i<0)return "missing Mobile";UnityEngine.QualitySettings.SetQualityLevel(i,true);return "ok";')"
    [[ "$result" == ok ]] || { echo "$result" >&2; exit 1; }
fi
xr_play_start >&2 || exit 1
sleep 4
result="$(eval_cs "return $XRT.Begin(\"$RIG_WRITERS\");")"
[[ "$result" == ok* ]] || { echo "FAIL begin: $result" >&2; exit 1; }
setup="$(eval_cs "return $XRT.RuntimeName() + \" | \" + $XRT.RenderInfo();")"
if [[ -n "$out" ]]; then
    [[ "$setup" == *quality=Mobile* ]] || { echo "$setup" >&2; exit 1; }
    result="$(eval_cs 'var scene=UnityEngine.SceneManagement.SceneManager.GetSceneByPath(MyVrGame.EditorTools.Builders.Sea1Builder.ScenePath);
        MyVrGame.EditorTools.Builders.Sea1Builder.InstallShowcaseViews(UnityEngine.GameObject.Find("CaptureViews"));
        MyVrGame.EditorTools.Builders.Sea1Builder.InScene<MyVrGame.Water.WaterSurfaceApplier>(scene).SetTimeOverride(12f);
        MyVrGame.EditorTools.Builders.Sea1Builder.InScene<MyVrGame.Environment.Sea1Wildlife>(scene).StartSequence(172);
        UnityEngine.Time.timeScale=0f;
        var hull=MyVrGame.EditorTools.Builders.Sea1Builder.InScene<MyVrGame.Boat.BoatBody>(scene).transform;
        return "time="+UnityEngine.Time.time+" fixed="+UnityEngine.Time.fixedTime+" hull="+hull.position.ToString("F4")+" "+hull.eulerAngles.ToString("F3");')"
    [[ "$result" == time=* ]] || { echo "$result" >&2; exit 1; }
    printf '# %s | water=12s | %s\nview\tdrawCalls\tbatches\tsubmittedTris\trenderers\tfrustumTris\tposition\teuler\n' "$setup" "$result" > "$out/frames.tsv"
    exec > >(tee "$out/geometry.tsv")
fi
printf '# %s\n' "$setup"
printf '# Stereo frustum union + predicted active LOD; no occlusion; particle quads estimated; Canvas excluded.\n'
printf 'view\tmeshRenderers\tcoast\tworld\tboat\twater\trest\tparticles\tuniqueEstimate\tremainingTo750k\n'
if [[ $# == 0 ]]; then
    set -- S1_Start S2_Jetty S3_Midway S4_Rocks S5_Sun S6_Back S7_PovDown S8_PovLeaning
fi
for view in "$@"; do
    [[ "$view" =~ ^[A-Za-z0-9_-]+$ ]] || { echo "FAIL invalid view" >&2; exit 1; }
    result="$(eval_cs "return $XRT.Pose(\"$view\");")"
    [[ "$result" == ok ]] || { echo "FAIL $view: $result" >&2; exit 1; }
    # An idle Simulator controller can sit at the edge of just one eye. Preserve the original route by default.
    if [[ -n "$out" && "${SEA1_REST_HANDS:-0}" == 1 ]]; then
        result="$(eval_cs 'var input=UnityEngine.Object.FindFirstObjectByType<MyVrGame.Controls.InputGateway>();
            var eye=UnityEngine.GameObject.Find("CenterEyeAnchor").transform;
            var flat=UnityEngine.Quaternion.LookRotation(UnityEngine.Vector3.ProjectOnPlane(eye.forward,UnityEngine.Vector3.up));
            foreach (var hand in new[]{MyVrGame.Controls.Hand.Left,MyVrGame.Controls.Hand.Right}) {
                float side=hand==MyVrGame.Controls.Hand.Left ? -1f : 1f;
                input.ClearOarGrip(hand);
                input.SimulateHand(hand,eye.position+flat*new UnityEngine.Vector3(side*.182f,-.31f,.323f),
                    flat*UnityEngine.Quaternion.Euler(14f,-side*17f,side*8f),0f);
            }
            return "ok";')"
        [[ "$result" == ok ]] || { echo "FAIL rest hands $view: $result" >&2; exit 1; }
    fi
    sleep 1
    if [[ -n "$out" ]]; then
        result="$(eval_cs "var eye=UnityEngine.GameObject.Find(\"CenterEyeAnchor\").transform;
            var stats=$XRT.Stats(\"$view\")+\"\t\"+eye.position.ToString(\"F4\")+\"\t\"+eye.eulerAngles.ToString(\"F3\");
            var saved=$XRT.SaveStereoPair(\"$out/$view\");
            return saved==\"ok\"?stats:saved;")"
        if [[ "$result" != "$view"* || ! -s "$out/$view.left.png" || ! -s "$out/$view.right.png" ]] ||
           cmp -s "$out/$view.left.png" "$out/$view.right.png"; then
            echo "FAIL stereo $view: $result" >&2
            exit 1
        fi
        echo "$result" >> "$out/frames.tsv"
    fi
    result="$(eval_cs "return $XRT.MeshBudget(\"$view\");")"
    [[ "$result" == "$view"* ]] || { echo "$result" >&2; exit 1; }
    echo "$result"
    # An instanced draw submitted too late once rendered nothing in XR, despite valid geometry counts.
    if [[ -n "$out" && "$view" == S12_DockShelfDown && "${SEA1_GRASS_PROOF:-0}" == 1 ]]; then
        mkdir "$out/proof"
        grass='var grass=UnityEngine.Object.FindFirstObjectByType<MyVrGame.Environment.Sea1Grass>();'
        [[ "$(eval_cs "$grass grass.enabled=false; return \"off\";")" == off ]] || exit 1
        sleep 1
        result="$(eval_cs "$grass grass.enabled=true; return $XRT.SaveStereoPair(\"$out/proof/no-grass\");")"
        [[ "$result" == ok ]] || { echo "FAIL grass control: $result" >&2; exit 1; }
        for eye in left right; do
            if [[ ! -s "$out/proof/no-grass.$eye.png" ]] || cmp -s "$out/$view.$eye.png" "$out/proof/no-grass.$eye.png"; then
                echo "FAIL no visible instanced grass in $eye eye" >&2
                exit 1
            fi
        done
    fi
done
if [[ -n "$out" ]]; then
    errors="$(console_errors)"
    echo "# Console errors $errors"
    [[ "$errors" == 0 ]] || exit 1
fi
