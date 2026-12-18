#!/usr/bin/env bash
set -euo pipefail

case "${1:-}" in
    ""|--build-only)
        if [ "$#" -gt 1 ]; then
            echo "Usage: $0 [--build-only]" >&2
            exit 2
        fi
        ;;
    *) echo "Usage: $0 [--build-only]" >&2; exit 2 ;;
esac

project="$(cd "$(dirname "$0")/../.." && pwd)"
version="$(awk '/^m_EditorVersion:/ {print $2}' "$project/ProjectSettings/ProjectVersion.txt")"
unity="${UNITY_EDITOR:-/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity}"
if [ ! -x "$unity" ]; then
    echo "Unity $version not found. Set UNITY_EDITOR to the Unity executable." >&2
    exit 1
fi

if command -v lsof >/dev/null && lsof -t "$project/Temp/UnityLockfile" >/dev/null 2>&1; then
    echo "Unity already has this project open. Save your work, close the project in Unity, then rerun this script." >&2
    exit 1
fi

serial=""
if [ "${1:-}" != "--build-only" ]; then
    if ! command -v adb >/dev/null; then
        echo "Install Android SDK Platform-Tools and add adb to PATH." >&2
        exit 1
    fi
    if ! serial="$(adb get-serialno)" || [ -z "$serial" ] || [ "$serial" = "unknown" ] ||
        [ "$(adb -s "$serial" get-state)" != "device" ]; then
        echo "Connect one Quest, enable Developer Mode, and accept USB debugging. Set ANDROID_SERIAL if multiple devices are connected." >&2
        exit 1
    fi
fi

mkdir -p "$project/Builds/android"
QUEST_BUILD_DIR="$(mktemp -d "$project/Builds/android/quest.XXXXXXXX")"
export QUEST_BUILD_DIR
log="$QUEST_BUILD_DIR/unity.log"
echo "Building Quest APK. Log: $log"
if ! "$unity" -batchmode -quit -projectPath "$project" -buildTarget Android \
    -executeMethod MyVrGame.EditorTools.Build.BuildScript.BuildQuestFromCommandLine -logFile "$log"; then
    if grep -Fq 'Multiple Unity instances cannot open the same project' "$log" 2>/dev/null; then
        echo "Unity already has this project open. Save your work, close the project in Unity, then rerun this script." >&2
    fi
    echo "Unity build failed. See $log" >&2
    exit 1
fi

apks=("$QUEST_BUILD_DIR"/*.apk)
if [ "${#apks[@]}" -ne 1 ] || [ ! -s "${apks[0]}" ]; then
    echo "Expected one APK in $QUEST_BUILD_DIR. See $log" >&2
    exit 1
fi
echo "APK: ${apks[0]}"
if [ -n "$serial" ]; then
    adb -s "$serial" install -r "${apks[0]}"
fi
