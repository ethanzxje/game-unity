using System;
using UnityEngine;

namespace MyVrGame.Shore
{
    /// <summary>
    /// Runtime set asset: landing spots in the loaded content scene register here, the shore controller in the
    /// persistent scene reads them (cross-scene, no Find). Fixed capacity: no allocation after load.
    /// </summary>
    [CreateAssetMenu(menuName = "MyVrGame/Anchors/Landing Spot Set", fileName = "LandingSpotSet")]
    public sealed class LandingSpotSet : ScriptableObject
    {
        /// <summary>Most spots one content scene can register.</summary>
        public const int Capacity = 16;

        [NonSerialized] private readonly LandingSpot[] spots = new LandingSpot[Capacity];
        [NonSerialized] private int count;

        /// <summary>Number of registered spots.</summary>
        public int Count => count;

        /// <summary>Spot <paramref name="index"/> (0..Count-1).</summary>
        public LandingSpot Get(int index) => spots[index];

        /// <summary>Register <paramref name="spot"/> (ignored when already in or full).</summary>
        public void Add(LandingSpot spot)
        {
            for (int i = 0; i < count; i++)
            {
                if (spots[i] == spot)
                {
                    return;
                }
            }
            if (count >= Capacity)
            {
                Debug.LogWarning($"LandingSpotSet: more than {Capacity} landing spots; '{spot.name}' ignored.");
                return;
            }
            spots[count++] = spot;
        }

        /// <summary>Unregister <paramref name="spot"/>.</summary>
        public void Remove(LandingSpot spot)
        {
            for (int i = 0; i < count; i++)
            {
                if (spots[i] == spot)
                {
                    spots[i] = spots[--count];
                    spots[count] = null;
                    return;
                }
            }
        }
    }
}
