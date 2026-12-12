using UnityEngine;

namespace MyVrGame.Puzzle
{
    /// <summary>Beam direction vs the sea direction on the horizontal plane (02-gameplay.md §5 step 7).</summary>
    public static class LensAim
    {
        /// <summary>Horizontal angle (degrees, 0–180) between the beam and the sea direction.</summary>
        public static float AngleToSea(Vector3 beam, Vector3 sea)
        {
            beam.y = 0f;
            sea.y = 0f;
            if (beam.sqrMagnitude < 1e-8f || sea.sqrMagnitude < 1e-8f)
            {
                return 180f;
            }
            return Vector3.Angle(beam, sea);
        }
    }
}
