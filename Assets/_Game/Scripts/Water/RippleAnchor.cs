using System;
using UnityEngine;

namespace MyVrGame.Water
{
    /// <summary>
    /// Runtime anchor asset: the scene's <see cref="WaterRipples"/> registers its <see cref="RippleField"/> here; the
    /// paddle, the boat wake and floating props spawn ripples through it (cross-prefab reference, no Find / singleton).
    /// Spawns are dropped while no water is registered.
    /// </summary>
    [CreateAssetMenu(menuName = "MyVrGame/Anchors/Ripple Anchor", fileName = "RippleAnchor")]
    public sealed class RippleAnchor : ScriptableObject
    {
        [NonSerialized] private RippleField field;
        [NonSerialized] private object owner;

        public RippleField Field => field;

        public void Set(RippleField value, object by)
        {
            field = value;
            owner = by;
        }

        public void Clear(object by)
        {
            if (owner == by)
            {
                field = null;
                owner = null;
            }
        }

        /// <summary>Spawn a ripple if a field is registered (see <see cref="RippleField.Spawn"/>).</summary>
        public bool TrySpawn(Vector3 position, float radius, float speed, float lifeSeconds, float amount)
        {
            if (field == null)
            {
                return false;
            }
            field.Spawn(position.x, position.z, Time.time, radius, speed, lifeSeconds, amount, Time.frameCount);
            return true;
        }

        public bool TrySpawnTrace(Vector3 position, float radius, float speed, float lifeSeconds, float amount,
            Vector2 axis, float stretch, RippleField.TraceKind shape, Vector2 drift)
        {
            if (field == null)
            {
                return false;
            }
            field.SpawnTrace(position.x,position.z,Time.time,radius,speed,lifeSeconds,amount,Time.frameCount,
                axis,stretch,shape,drift);
            return true;
        }

        /// <summary>Spawn an oriented blade disturbance in the same bounded mesh and pool as ordinary rings.</summary>
        public bool TrySpawnBlade(Vector3 position, float radius, float speed, float lifeSeconds, float amount,
            Vector2 axis, float stretch, float breakup)
        {
            if (field == null)
            {
                return false;
            }
            field.SpawnBlade(position.x, position.z, Time.time, radius, speed, lifeSeconds, amount, Time.frameCount,
                axis, stretch, breakup);
            return true;
        }
    }
}
