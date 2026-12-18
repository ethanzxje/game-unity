using MyVrGame.Core.Settings;

namespace MyVrGame.UI
{
    /// <summary>
    /// Plain C# state of the pause menu (06-ui-ux.md): open/closed, the right-pane page, the confirm question, and
    /// what each press means. Settings edits go straight into the given <see cref="GameSettings"/>; the caller applies
    /// and saves them when the result is <see cref="MenuAction.SettingsChanged"/>.
    /// </summary>
    public sealed class MenuModel
    {
        /// <summary>Volume slider step (06-ui-ux.md: 5 % steps).</summary>
        public const float VolumeStep = 0.05f;

        public bool IsOpen { get; private set; }

        /// <summary>Open as the start screen (Start / Settings / Graphics / Quit): no Continue, no going back to a game.</summary>
        public bool IsStartScreen { get; private set; }

        /// <summary>False on a Quest 3S: the High tier is hidden there (09-performance.md "Quality tiers").</summary>
        public bool HighTierAllowed { get; set; } = true;
        public MenuPage Page { get; private set; } = MenuPage.Settings;
        public MenuConfirm Confirm { get; private set; }

        /// <summary>Open on the Settings page with no question.</summary>
        public void Open()
        {
            IsOpen = true;
            IsStartScreen = false;
            Page = MenuPage.Settings;
            Confirm = MenuConfirm.None;
        }

        /// <summary>Open as the start screen, on the Settings page.</summary>
        public void OpenStartScreen()
        {
            Open();
            IsStartScreen = true;
        }

        public void Close()
        {
            IsOpen = false;
            IsStartScreen = false;
            Confirm = MenuConfirm.None;
        }

        /// <summary>B: cancels an open question, otherwise resumes the game.</summary>
        public MenuAction Back()
        {
            if (!IsOpen)
            {
                return MenuAction.None;
            }
            if (Confirm != MenuConfirm.None)
            {
                Confirm = MenuConfirm.None;
                return MenuAction.None;
            }
            // The start screen has no game behind it to go back to.
            return IsStartScreen ? MenuAction.None : MenuAction.Resume;
        }

        /// <summary>True when <paramref name="id"/> is visible and can be pressed in the current state.</summary>
        public bool IsAvailable(MenuControlId id)
        {
            if (!IsOpen || id == MenuControlId.None)
            {
                return false;
            }
            if (IsNavigation(id))
            {
                return IsVisible(id);
            }
            if (id == MenuControlId.ConfirmYes || id == MenuControlId.ConfirmNo)
            {
                return Confirm != MenuConfirm.None;
            }
            if (!IsVisible(id))
            {
                return false; // hidden controls are never pressed or slid
            }
            if (IsQuality(id))
            {
                return Confirm == MenuConfirm.None && Page == MenuPage.Graphics && (id != MenuControlId.QualityHigh || HighTierAllowed);
            }
            return Confirm == MenuConfirm.None && Page == MenuPage.Settings;
        }

        /// <summary>
        /// Whether a navigation row is shown: the start screen has Start / Settings / Graphics / Quit, the pause menu
        /// also offers Continue, Controls, Restart Checkpoint and New Journey.
        /// </summary>
        public bool IsVisible(MenuControlId id)
        {
            switch (id)
            {
                case MenuControlId.Start:
                    return IsStartScreen;
                case MenuControlId.Continue:
                case MenuControlId.RestartCheckpoint:
                case MenuControlId.NewJourney:
                case MenuControlId.Controls:
                    return !IsStartScreen;
                case MenuControlId.QualityHigh:
                    return HighTierAllowed;
                case MenuControlId.MusicVolume:
                case MenuControlId.EffectsVolume:
                case MenuControlId.VoiceVolume:
                    // Hidden until they drive the GameMix groups (review 2026-12-14: they changed nothing; exposed
                    // group volumes would take the groups away from the voice-duck snapshot, 11-open-questions.md).
                    return false;
                default:
                    return true;
            }
        }

        /// <summary>A trigger press on <paramref name="id"/> (sliders: see <see cref="SetSlider"/>).</summary>
        public MenuAction Press(MenuControlId id, GameSettings settings)
        {
            if (!IsAvailable(id))
            {
                return MenuAction.None;
            }
            switch (id)
            {
                case MenuControlId.Continue:
                    return MenuAction.Resume;
                case MenuControlId.Start:
                    return MenuAction.StartGame;
                case MenuControlId.Graphics:
                    Page = MenuPage.Graphics;
                    Confirm = MenuConfirm.None;
                    return MenuAction.None;
                case MenuControlId.NewJourney:
                    Confirm = MenuConfirm.NewJourney;
                    return MenuAction.None;
                case MenuControlId.RestartCheckpoint:
                    Confirm = MenuConfirm.RestartCheckpoint;
                    return MenuAction.None;
                case MenuControlId.Quit:
                    Confirm = MenuConfirm.Quit;
                    return MenuAction.None;
                case MenuControlId.Controls:
                    Page = MenuPage.Controls;
                    Confirm = MenuConfirm.None;
                    return MenuAction.None;
                case MenuControlId.Settings:
                    Page = MenuPage.Settings;
                    Confirm = MenuConfirm.None;
                    return MenuAction.None;
                case MenuControlId.ConfirmNo:
                    Confirm = MenuConfirm.None;
                    return MenuAction.None;
                case MenuControlId.ConfirmYes:
                    MenuConfirm asked = Confirm;
                    Confirm = MenuConfirm.None;
                    return asked switch
                    {
                        MenuConfirm.RestartCheckpoint => MenuAction.RestartCheckpoint,
                        MenuConfirm.NewJourney => MenuAction.NewJourney,
                        MenuConfirm.Quit => MenuAction.Quit,
                        _ => MenuAction.None,
                    };
                case MenuControlId.Calibrate:
                    return MenuAction.Recenter;
            }
            return SettingsEdits.Apply(id, settings) ? MenuAction.SettingsChanged : MenuAction.None;
        }

        /// <summary>Drag of a volume slider to <paramref name="value01"/> (snapped to <see cref="VolumeStep"/>).</summary>
        public MenuAction SetSlider(MenuControlId id, float value01, GameSettings settings)
        {
            if (!IsAvailable(id) || !SettingsEdits.IsSlider(id))
            {
                return MenuAction.None;
            }
            return SettingsEdits.SetVolume(id, settings, value01, VolumeStep) ? MenuAction.SettingsChanged : MenuAction.None;
        }

        public static bool IsNavigation(MenuControlId id)
        {
            return id == MenuControlId.Continue || id == MenuControlId.NewJourney || id == MenuControlId.Controls
                || id == MenuControlId.Settings || id == MenuControlId.Quit || id == MenuControlId.Start
                || id == MenuControlId.Graphics || id == MenuControlId.RestartCheckpoint;
        }

        /// <summary>Quality tier controls on the Graphics page.</summary>
        public static bool IsQuality(MenuControlId id)
        {
            return id == MenuControlId.QualityLow || id == MenuControlId.QualityMedium || id == MenuControlId.QualityHigh;
        }
    }
}
