#!/usr/bin/env bash
# Fast scenario: the RowingPool scene renders through the XR path (Meta XR Simulator) at every CaptureView_*, both
# eyes, 0 console errors. Wraps the kit's capture-xr.sh; prints PASS/FAIL lines and SCENARIO OK / SCENARIO FAILED.
KIT="${KIT:-/Users/ethan/develop/unity-vr-kit}"
exec "$KIT/tools/playmode/capture-xr.sh" --out scenario-xr-visibility Assets/_Game/Scenes/RowingPool.unity "$@"
