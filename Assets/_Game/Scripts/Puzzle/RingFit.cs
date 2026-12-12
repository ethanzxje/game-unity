using UnityEngine;

namespace MyVrGame.Puzzle
{
    /// <summary>
    /// Ring vs groove alignment (02-gameplay.md §5: 1.5 cm / 10°). The ring's local frame matches the slot's when the
    /// notches line up: the angle error is the full rotation between the two (notch turn and tilt out of the groove).
    /// </summary>
    public static class RingFit
    {
        public static RingFitResult Evaluate(Pose ring, Pose slot, float maxPosition, float maxAngleDegrees)
        {
            float position = Vector3.Distance(ring.position, slot.position);
            float angle = Quaternion.Angle(ring.rotation, slot.rotation);
            return new RingFitResult(position, angle, position <= maxPosition && angle <= maxAngleDegrees);
        }
    }
}
