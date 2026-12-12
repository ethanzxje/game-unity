namespace MyVrGame.Story
{
    /// <summary>Automatic docking: bow close to the jetty and the boat slow (02-gameplay.md §4: ≤ 1.5 m, ≤ 0.8 m/s).</summary>
    public sealed class DockingCheck
    {
        private readonly float maxDistance;
        private readonly float maxSpeed;

        public DockingCheck(float maxDistance, float maxSpeed)
        {
            this.maxDistance = maxDistance;
            this.maxSpeed = maxSpeed;
        }

        public bool Docked { get; private set; }

        /// <summary>
        /// Distance (horizontal) from <paramref name="bow"/> to the jetty's edge: the deck runs from <paramref name="tip"/>
        /// along <paramref name="along"/> for <paramref name="length"/> m and is <paramref name="halfWidth"/> m to each side.
        /// A boat laid alongside the deck docks as well as one nosing into its end. 0 when the bow is over the deck.
        /// </summary>
        public static float BowToJetty(UnityEngine.Vector3 bow, UnityEngine.Vector3 tip, UnityEngine.Vector3 along, float length, float halfWidth)
        {
            float ax = along.x;
            float az = along.z;
            float n = UnityEngine.Mathf.Sqrt(ax * ax + az * az);
            if (n < 1e-6f)
            {
                return UnityEngine.Mathf.Max(0f, UnityEngine.Mathf.Sqrt((bow.x - tip.x) * (bow.x - tip.x) + (bow.z - tip.z) * (bow.z - tip.z)) - halfWidth);
            }
            ax /= n;
            az /= n;
            float dx = bow.x - tip.x;
            float dz = bow.z - tip.z;
            float t = UnityEngine.Mathf.Clamp(dx * ax + dz * az, 0f, length);
            float px = dx - ax * t;
            float pz = dz - az * t;
            return UnityEngine.Mathf.Max(0f, UnityEngine.Mathf.Sqrt(px * px + pz * pz) - halfWidth);
        }

        /// <summary>True once, on the frame the boat docks.</summary>
        public bool Update(float bowToJetty, float speed)
        {
            if (Docked || bowToJetty > maxDistance || speed > maxSpeed)
            {
                return false;
            }
            Docked = true;
            return true;
        }
    }
}
