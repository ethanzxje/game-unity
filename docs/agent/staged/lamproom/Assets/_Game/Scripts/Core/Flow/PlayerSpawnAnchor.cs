using System;
using UnityEngine;

namespace MyVrGame.Core.Flow
{
    /// <summary>
    /// Runtime anchor asset: a content scene without a boat (e.g. the lamp room) registers its
    /// <see cref="PlayerSpawnPoint"/> here; the rig in the persistent scene (RigFollower, the only rig writer) reads it
    /// and places the player there behind a fade. Same pattern as the boat seat anchor. <see cref="Changed"/> fires
    /// on set/clear.
    /// </summary>
    [CreateAssetMenu(menuName = "MyVrGame/Anchors/Player Spawn Anchor", fileName = "PlayerSpawnAnchor")]
    public sealed class PlayerSpawnAnchor : ScriptableObject
    {
        [NonSerialized] private PlayerSpawnPoint spawn;

        /// <summary>Raised when the spawn point is set or cleared.</summary>
        public event Action Changed;

        /// <summary>The current spawn point, or null.</summary>
        public PlayerSpawnPoint Spawn => spawn;

        /// <summary>Register <paramref name="value"/> as the current spawn point.</summary>
        public void Set(PlayerSpawnPoint value)
        {
            if (spawn == value)
            {
                return;
            }
            spawn = value;
            Changed?.Invoke();
        }

        /// <summary>Clear the spawn point if it is still <paramref name="value"/>.</summary>
        public void Clear(PlayerSpawnPoint value)
        {
            if (spawn == value && value != null)
            {
                spawn = null;
                Changed?.Invoke();
            }
        }
    }
}
