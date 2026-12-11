#if UNITY_EDITOR_LINUX
using UnityEditor;
using UnityEditor.XR.Management;

namespace MyVrGame.EditorTools.Machine
{
    /// <summary>
    /// Linux Editor only. The OpenXR plugin ships no native library for the Linux Editor and the Meta XR Simulator does
    /// not run on Linux, so starting XR in Play mode only logs <c>DllNotFoundException: UnityOpenXR</c> (a console error
    /// that fails verify). This turns "Initialize XR on Startup" of the Standalone settings off in memory for the length
    /// of one Play mode session and turns it back on once Play mode has started (XR init has run by then) — the asset is
    /// never marked dirty, so the shared setting the Mac (Simulator) and Windows (Link) use is not changed. Play mode
    /// on Linux runs without an XR runtime (mono camera); XR evidence comes from the other machines or the Quest.
    /// </summary>
    [InitializeOnLoad]
    internal static class LinuxEditorXrGuard
    {
        private const string Key = "MyVrGame.LinuxEditorXrGuard.Restore";

        static LinuxEditorXrGuard()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            // A domain reload after play started (or a crash mid-session) must not leave the setting off.
            if (!EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Restore();
            }
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode)
            {
                var settings = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Standalone);
                if (settings != null && settings.InitManagerOnStart)
                {
                    settings.InitManagerOnStart = false;
                    SessionState.SetBool(Key, true);
                }
            }
            else if (state == PlayModeStateChange.EnteredPlayMode || state == PlayModeStateChange.EnteredEditMode)
            {
                Restore();
            }
        }

        private static void Restore()
        {
            if (!SessionState.GetBool(Key, false))
            {
                return;
            }
            var settings = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Standalone);
            if (settings != null)
            {
                settings.InitManagerOnStart = true;
            }
            SessionState.EraseBool(Key);
        }
    }
}
#endif
