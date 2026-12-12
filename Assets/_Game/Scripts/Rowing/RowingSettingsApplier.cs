using MyVrGame.Core.Settings;
using UnityEngine;

namespace MyVrGame.Rowing
{
    /// <summary>
    /// Applies the "Rowing" setting (GameSettings.rowing: Easy / Realistic, 02-gameplay.md "Rowing") to the
    /// <see cref="OarRig"/> of this boat: at enable from the live settings and after every change in the pause menu.
    /// Scripted scenarios set <see cref="OarRig.Style"/> themselves after this ran.
    /// </summary>
    public sealed class RowingSettingsApplier : MonoBehaviour
    {
        [SerializeField] private GameSettingsAnchor settings;
        [SerializeField] private OarRig oars;

        private void OnEnable()
        {
            if (settings == null)
            {
                return;
            }
            settings.Changed += Apply;
            if (settings.Current != null)
            {
                Apply(settings.Current);
            }
        }

        private void OnDisable()
        {
            if (settings != null)
            {
                settings.Changed -= Apply;
            }
        }

        private void Apply(GameSettings s)
        {
            if (oars != null)
            {
                oars.Style = s.rowing;
            }
        }
    }
}
