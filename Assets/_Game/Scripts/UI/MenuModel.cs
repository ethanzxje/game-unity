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
        public MenuPage Page { get; private set; } = MenuPage.Settings;
        public MenuConfirm Confirm { get; private set; }

        /// <summary>Open on the Settings page with no question.</summary>
        public void Open()
        {
            IsOpen = true;
            Page = MenuPage.Settings;
            Confirm = MenuConfirm.None;
        }

        public void Close()
        {
            IsOpen = false;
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
            return MenuAction.Resume;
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
                return true;
            }
            if (id == MenuControlId.ConfirmYes || id == MenuControlId.ConfirmNo)
            {
                return Confirm != MenuConfirm.None;
            }
            return Confirm == MenuConfirm.None && Page == MenuPage.Settings;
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
                case MenuControlId.NewJourney:
                    Confirm = MenuConfirm.NewJourney;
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
                    return asked == MenuConfirm.Quit ? MenuAction.Quit : MenuAction.NewJourney;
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
                || id == MenuControlId.Settings || id == MenuControlId.Quit;
        }
    }
}
