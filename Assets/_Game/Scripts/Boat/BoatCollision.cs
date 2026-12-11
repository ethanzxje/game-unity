using UnityEngine;

namespace MyVrGame.Boat
{
    /// <summary>Payload of <see cref="BoatCollidedEventChannel"/>: the boat met an obstacle (soft bumper or hard contact).</summary>
    public readonly struct BoatCollision
    {
        /// <summary>Impulse of the contact, N·s (reduced mass × closing speed for the soft bumper).</summary>
        public readonly float Impulse;

        /// <summary>World point of the contact.</summary>
        public readonly Vector3 Point;

        /// <summary><c>Time.frameCount</c> of the physics step that detected it.</summary>
        public readonly int Frame;

        public BoatCollision(float impulse, Vector3 point, int frame)
        {
            Impulse = impulse;
            Point = point;
            Frame = frame;
        }
    }
}
