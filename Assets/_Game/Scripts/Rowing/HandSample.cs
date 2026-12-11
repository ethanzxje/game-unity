using UnityEngine;

namespace MyVrGame.Rowing
{
    /// <summary>
    /// One fixed step of a <see cref="HandRecording"/>: both hands in the rig frame as the InputGateway reports them,
    /// and what the boat did (for reading the recording; a replay computes the boat itself).
    /// </summary>
    public struct HandSample
    {
        /// <summary>Seconds since the recording started.</summary>
        public float Time;

        public Vector3 LeftPosition;
        public Quaternion LeftRotation;
        public float LeftGrip;
        public float LeftTrigger;
        public bool LeftTracked;

        public Vector3 RightPosition;
        public Quaternion RightRotation;
        public float RightGrip;
        public float RightTrigger;
        public bool RightTracked;

        /// <summary>Boat forward speed (m/s), yaw rate (°/s) and heading (°) at this step.</summary>
        public float BoatSpeed;
        public float BoatYawRate;
        public float BoatHeading;
    }
}
