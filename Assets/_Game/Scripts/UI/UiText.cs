using UnityEngine;

namespace MyVrGame.UI
{
    /// <summary>
    /// Player-facing strings the menu changes at run time (value names, questions, the empty Controls page). Static
    /// labels are written into the prefab by <c>MenuBuilder</c>. Stand-in for Unity Localization string tables until
    /// that package is installed (06-ui-ux.md Localization; English only).
    /// </summary>
    [CreateAssetMenu(menuName = "MyVrGame/UI/UI Text", fileName = "UiText")]
    public sealed class UiText : ScriptableObject
    {
        [SerializeField] private string vignetteOff = "Off";
        [SerializeField] private string vignetteLow = "Low";
        [SerializeField] private string vignetteHigh = "High";
        [SerializeField] private string confirmNewJourney = "Start a new journey? This run's progress is lost.";
        [SerializeField] private string confirmRestartCheckpoint = "Restart from the last checkpoint? Progress since then will be lost.";
        [SerializeField] private string confirmQuit = "Quit the game?";
        [SerializeField] private string controlsEmpty = "Nothing learned yet. Cards you have seen appear here.";
        [SerializeField] private string settingsHeader = "Settings";
        [SerializeField] private string controlsHeader = "Controls";
        [SerializeField] private string graphicsHeader = "Graphics";
        [SerializeField] private string saveFailed = "Settings could not be saved on this headset.";
        [SerializeField] private string settingsReset = "Your settings file could not be read; defaults are in use.";

        public string VignetteName(MyVrGame.Core.Settings.VignetteLevel level)
        {
            switch (level)
            {
                case MyVrGame.Core.Settings.VignetteLevel.Off: return vignetteOff;
                case MyVrGame.Core.Settings.VignetteLevel.High: return vignetteHigh;
                default: return vignetteLow;
            }
        }

        public string ConfirmNewJourney => confirmNewJourney;
        public string ConfirmRestartCheckpoint => confirmRestartCheckpoint;
        public string ConfirmQuit => confirmQuit;
        public string ControlsEmpty => controlsEmpty;
        public string SettingsHeader => settingsHeader;
        public string ControlsHeader => controlsHeader;
        public string GraphicsHeader => graphicsHeader;
        public string SaveFailed => saveFailed;
        public string SettingsReset => settingsReset;
    }
}
