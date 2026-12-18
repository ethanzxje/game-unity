namespace MyVrGame.UI
{
    /// <summary>Every interactive element of the pause menu (06-ui-ux.md "Screens and panels").</summary>
    public enum MenuControlId
    {
        None,
        Continue,
        NewJourney,
        Controls,
        Settings,
        Quit,
        MasterVolume,
        MusicVolume,
        EffectsVolume,
        VoiceVolume,
        RowingEasy,
        RowingRealistic,
        BoatMotionNone,
        BoatMotionSubtle,
        VignettePrevious,
        VignetteNext,
        Calibrate,
        ConfirmYes,
        ConfirmNo,
        // Appended (serialized as ints in the menu prefab): keep the values above unchanged.
        WalkDirectionLook,
        WalkDirectionLookAtStart,
        /// <summary>Start screen: begin the chapter.</summary>
        Start,
        /// <summary>Navigation: the Graphics page (quality tier).</summary>
        Graphics,
        QualityLow,
        QualityMedium,
        QualityHigh,
        RestartCheckpoint,
        BoatVignettePrevious,
        BoatVignetteNext,
    }
}
