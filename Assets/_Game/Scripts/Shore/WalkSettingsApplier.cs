using MyVrGame.Core.Settings;
using UnityEngine;

namespace MyVrGame.Shore
{
    /// <summary>
    /// Applies the "Walk direction" setting (GameSettings.walkDirection, 07-comfort.md) to the <see cref="WalkBody"/>:
    /// at enable from the live settings, and after every change made in the pause menu.
    /// </summary>
    public sealed class WalkSettingsApplier : MonoBehaviour
    {
        [SerializeField] private GameSettingsAnchor settings;
        [SerializeField] private WalkBody walkBody;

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
            if (walkBody != null)
            {
                walkBody.Direction = s.walkDirection;
            }
        }
    }
}
