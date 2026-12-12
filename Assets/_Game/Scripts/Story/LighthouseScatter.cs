using UnityEngine;

namespace MyVrGame.Story
{
    /// <summary>
    /// Places the intro's dark lighthouses (its children, nearest first) with <see cref="LighthouseLayout"/> once when
    /// the scene loads, from a new random seed each time (user decision 2026-12-12: random places, one nearest to the
    /// house). The builder lays them out with <see cref="LighthouseLayout"/> seed 0 so the scene reads in the Editor too.
    /// Each lighthouse faces the viewpoint. <c>origin</c> / <c>forward</c> and the placements are in this object's own
    /// frame. The beacons must not be batching-static: a move in Awake would not reach statically batched meshes.
    /// </summary>
    public sealed class LighthouseScatter : MonoBehaviour
    {
        [Tooltip("Where the layout is measured from and faces (the porch viewpoint), in this object's frame; Y = the water level.")]
        [SerializeField] private Vector3 origin;
        [SerializeField] private Vector3 forward = Vector3.forward;
        [Tooltip("Off: keep the builder's layout (captures, tests).")]
        [SerializeField] private bool randomizeOnAwake = true;

        private readonly float[] bearings = new float[LighthouseLayout.Count];
        private readonly Vector3[] positions = new Vector3[LighthouseLayout.Count];

        /// <summary>Lay the children out for <paramref name="seed"/> (also the test seam).</summary>
        public void Apply(int seed)
        {
            LighthouseLayout.Generate(seed, origin, forward, bearings, positions);
            int n = Mathf.Min(transform.childCount, LighthouseLayout.Count);
            Vector3 flatForward = new Vector3(forward.x, 0f, forward.z);
            float baseYaw = flatForward.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(flatForward).eulerAngles.y : 0f;
            for (int i = 0; i < n; i++)
            {
                transform.GetChild(i).SetLocalPositionAndRotation(positions[i], Quaternion.Euler(0f, baseYaw + bearings[i] + 180f, 0f));
            }
        }

        private void Awake()
        {
            if (randomizeOnAwake)
            {
                // Unity's generator is seeded per session by the engine: a new layout every time the scene loads.
                Apply(Random.Range(int.MinValue, int.MaxValue));
            }
        }
    }
}
