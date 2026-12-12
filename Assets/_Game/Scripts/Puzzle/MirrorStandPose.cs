using UnityEngine;

namespace MyVrGame.Puzzle
{
    /// <summary>
    /// Splits a wanted mirror normal into the two joints of a swivel stand: a turn about world up (yoke) and a tilt about
    /// the yoke's horizontal axis (mirror head). The puzzle turns a free "Mirror" transform (any rotation); the stand
    /// model can only yaw and pitch, and a round mirror's roll does not change its normal, so the visual shows the same
    /// normal the puzzle uses.
    /// </summary>
    public static class MirrorStandPose
    {
        /// <summary>
        /// Yaw (about up) that turns the rest normal's horizontal part onto the wanted normal's horizontal part, and the
        /// tilt applied after it that lifts the turned rest normal onto the wanted normal. Both identity when the wanted
        /// normal is (almost) vertical in its horizontal part, which keeps the last yaw instead of spinning.
        /// </summary>
        public static void Solve(Vector3 restNormal, Vector3 wantedNormal, Quaternion previousYaw, out Quaternion yaw, out Quaternion tilt)
        {
            Vector3 restFlat = Vector3.ProjectOnPlane(restNormal, Vector3.up);
            Vector3 wantFlat = Vector3.ProjectOnPlane(wantedNormal, Vector3.up);
            if (restFlat.sqrMagnitude < 1e-8f || wantFlat.sqrMagnitude < 1e-6f)
            {
                yaw = previousYaw;
            }
            else
            {
                // SignedAngle about up (not FromToRotation, which may pick any axis for vectors 180° apart).
                float angle = Vector3.SignedAngle(restFlat, wantFlat, Vector3.up);
                yaw = Quaternion.AngleAxis(angle, Vector3.up);
            }
            Vector3 turned = yaw * restNormal;
            tilt = Quaternion.FromToRotation(turned.normalized, wantedNormal.normalized);
        }
    }
}
