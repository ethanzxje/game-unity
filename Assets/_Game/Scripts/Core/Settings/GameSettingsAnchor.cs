using System;
using UnityEngine;

namespace MyVrGame.Core.Settings
{
    /// <summary>
    /// Runtime anchor asset for the live <see cref="GameSettings"/>: the <see cref="SettingsService"/> in the
    /// persistent scene registers the loaded settings here and raises <see cref="Changed"/> after every edit; appliers
    /// in any scene read <see cref="Current"/> when they enable and listen to <see cref="Changed"/> (cross-scene
    /// without Find or singletons). Raising passes the same instance: no allocation.
    /// </summary>
    [CreateAssetMenu(menuName = "MyVrGame/Anchors/Game Settings Anchor", fileName = "GameSettingsAnchor")]
    public sealed class GameSettingsAnchor : ScriptableObject
    {
        [NonSerialized] private GameSettings current;

        /// <summary>Raised with the current settings after they changed (and once when they are registered).</summary>
        public event Action<GameSettings> Changed;

        /// <summary>The live settings, or null before the service loaded them.</summary>
        public GameSettings Current => current;

        /// <summary>Register <paramref name="settings"/> as the live settings and notify listeners.</summary>
        public void Set(GameSettings settings)
        {
            current = settings;
            Raise();
        }

        /// <summary>Notify listeners that <see cref="Current"/> changed.</summary>
        public void Raise()
        {
            if (current != null)
            {
                Changed?.Invoke(current);
            }
        }

        /// <summary>Forget <paramref name="settings"/> if they are still the registered ones.</summary>
        public void Clear(GameSettings settings)
        {
            if (current == settings)
            {
                current = null;
            }
        }
    }
}
