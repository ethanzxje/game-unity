using System;
using UnityEngine;

namespace MyVrGame.Water
{
    /// <summary>Serialized parameters of a <see cref="CurrentField"/> lane (set by the scene builder from the layout).</summary>
    [Serializable]
    public struct CurrentLaneSettings
    {
        public bool enabled;
        public float laneZ;
        public float coreHalfWidth;
        public float rampWidth;
        public float speed;
        public float xMin;
        public float xMax;

        public CurrentField Create()
        {
            return new CurrentField(laneZ, coreHalfWidth, rampWidth, speed, xMin, xMax);
        }
    }
}
