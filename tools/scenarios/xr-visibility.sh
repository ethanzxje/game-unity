#!/usr/bin/env bash
# Fast scenario: the RowingPool scene renders through the XR path (Meta XR Simulator) at every CaptureView_*, both
# eyes, 0 console errors. Wraps the kit's capture-xr.sh; prints PASS/FAIL lines and SCENARIO OK / SCENARIO FAILED.
# Linux: the Meta XR Simulator and the OpenXR Editor plugin do not run there, so this machine cannot check the XR
# path; it says so and runs the mono runtime scenario instead (XR evidence comes from the Mac, Windows or the Quest).
KIT="${UNITY_VR_KIT:-$(cd "$(dirname "$0")/../../../unity-vr-kit" 2>/dev/null && pwd)}"
if [[ "$(uname -s)" == Linux ]]; then
  echo "  INFO XR path NOT checked on Linux (no Meta XR Simulator / OpenXR Editor plugin); mono runtime check only"
  exec "$(dirname "$0")/rowingpool-runtime.sh"
fi
exec "$KIT/tools/playmode/capture-xr.sh" --out scenario-xr-visibility Assets/_Game/Scenes/RowingPool.unity "$@"
