using System;
using UnityEngine;

namespace MyVrGame.Water
{
    /// <summary>
    /// Runtime anchor asset: the water in the loaded content scene registers its <see cref="WaterQuery"/> here; boat
    /// and paddle bodies read it (cross-scene / cross-prefab reference without Find or singletons). Until something
    /// registers, <see cref="Query"/> is null and bodies treat the water as missing (no buoyancy).
    /// </summary>
    [CreateAssetMenu(menuName = "MyVrGame/Anchors/Water Anchor", fileName = "WaterAnchor")]
    public sealed class WaterAnchor : ScriptableObject
    {
        [NonSerialized] private WaterQuery query;
        [NonSerialized] private object owner;

        /// <summary>Raised when the water is set or cleared.</summary>
        public event Action Changed;

        /// <summary>The current water, or null.</summary>
        public WaterQuery Query => query;

        /// <summary>Register <paramref name="value"/>, owned by <paramref name="by"/>.</summary>
        public void Set(WaterQuery value, object by)
        {
            query = value;
            owner = by;
            Changed?.Invoke();
        }

        /// <summary>Clear the water if <paramref name="by"/> still owns it.</summary>
        public void Clear(object by)
        {
            if (owner == by)
            {
                query = null;
                owner = null;
                Changed?.Invoke();
            }
        }
    }
}
