namespace MyVrGame.UI
{
    /// <summary>What the menu view must do after a press (the model itself changes no game state).</summary>
    public enum MenuAction
    {
        None,
        Resume,
        NewJourney,
        Quit,
        Recenter,
        SettingsChanged,
    }
}
