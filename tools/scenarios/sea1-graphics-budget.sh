#!/usr/bin/env bash
# Sum triangles once per renderer inside either eye, after an editor estimate of the active LOD.
# This is not pixel occlusion, the submitted/pass counter, or a Quest performance measurement.
# Run from the project with a clean open Editor; output is a reproducible TSV.
set -eo pipefail
KIT="${UNITY_VR_KIT:-$(cd "$(dirname "$0")/../../../unity-vr-kit" && pwd)}"
# shellcheck disable=SC1091
. "$KIT/tools/playmode/lib.sh"
SCENE="Assets/_Game/Scenes/Sea1.unity"
if [[ "$(eval_cs 'return UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode ? "yes" : "no";')" == yes ]]; then
    echo "SKIP: Editor is already playing" >&2
    exit 2
fi
result="$(eval_cs "return $XRT.OpenForPlay(\"$SCENE\");")"
[[ "$result" == ok ]] || { echo "FAIL open: $result" >&2; exit 1; }
trap 'eval_cs "return $XRT.End();" >/dev/null; play_stop' EXIT
xr_play_start >/dev/null || exit 1
sleep 4
result="$(eval_cs "return $XRT.Begin(\"$RIG_WRITERS\");")"
[[ "$result" == ok* ]] || { echo "FAIL begin: $result" >&2; exit 1; }
printf '# %s\n' "$(eval_cs "return $XRT.RuntimeName() + \" | \" + $XRT.RenderInfo();")"
printf '# Stereo frustum union + predicted active LOD; no occlusion; particle quads estimated; Canvas excluded.\n'
printf 'view\tmeshRenderers\tcoast\tworld\tboat\twater\trest\tparticles\tuniqueEstimate\tremainingTo750k\n'
if [[ $# == 0 ]]; then
    set -- S1_Start S2_Jetty S3_Midway S4_Rocks S5_Sun S6_Back S7_PovDown S8_PovLeaning
fi
for view in "$@"; do
    [[ "$view" =~ ^[A-Za-z0-9_-]+$ ]] || { echo "FAIL invalid view" >&2; exit 1; }
    result="$(eval_cs "return $XRT.Pose(\"$view\");")"
    [[ "$result" == ok ]] || { echo "FAIL $view: $result" >&2; exit 1; }
    sleep 1
    eval_cs "return $XRT.MeshBudget(\"$view\");"
done
