using UnityEngine;

namespace MyVrGame.Puzzle
{
    /// <summary>Where the sunlight reflected by the mirror lands relative to the wick (02-gameplay.md §5 step 3).</summary>
    public static class MirrorAim
    {
        /// <summary>
        /// Distance (m) from <paramref name="wick"/> to the reflected ray from the mirror centre; +∞ when the sun hits
        /// the mirror's back or the wick lies behind the mirror. <paramref name="sunTravel"/> = direction the light travels.
        /// </summary>
        public static float SpotDistance(Vector3 mirror, Vector3 normal, Vector3 sunTravel, Vector3 wick)
        {
            if (Vector3.Dot(sunTravel, normal) >= 0f)
            {
                return float.PositiveInfinity;
            }
            Vector3 reflected = Vector3.Reflect(sunTravel.normalized, normal.normalized);
            Vector3 toWick = wick - mirror;
            float along = Vector3.Dot(toWick, reflected);
            if (along <= 0f)
            {
                return float.PositiveInfinity;
            }
            return (toWick - reflected * along).magnitude;
        }

        public static float Strength(float missMetres) => Mathf.Lerp(0.22f, 0.035f, missMetres / 0.5f);

        /// <summary>Direction of the reflected sunlight (unit vector).</summary>
        public static Vector3 Reflected(Vector3 normal, Vector3 sunTravel)
        {
            return Vector3.Reflect(sunTravel.normalized, normal.normalized);
        }
    }
}
