using MyVrGame.Core.Settings;
using UnityEngine;

namespace MyVrGame.Boat
{
    /// <summary>
    /// Applies the "Boat motion" setting (GameSettings.boatMotion, 07-comfort.md) to the <see cref="RigFollower"/> on the
    /// same rig: at enable from the live settings, and after every change made in the pause menu.
    /// </summary>
    public sealed class BoatSettingsApplier : MonoBehaviour
    {
        [SerializeField] private GameSettingsAnchor settings;
        [SerializeField] private RigFollower rigFollower;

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
            if (rigFollower != null)
            {
                rigFollower.BoatVignette = s.vignette;
                rigFollower.BoatMotion = s.boatMotion == BoatMotionLevel.Subtle ? BoatMotionInView.Subtle : BoatMotionInView.None;
            }
        }
    }
}
