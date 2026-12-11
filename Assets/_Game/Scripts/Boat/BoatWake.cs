using MyVrGame.Water;
using UnityEngine;

namespace MyVrGame.Boat
{
    /// <summary>
    /// Small V wake: above 1 m/s spawns ripple pairs at the two stern quarters (<see cref="BoatWakeLogic"/>); as the
    /// boat moves on, the trailing rings open into a V. Uses the shared ripple budget (oldest ripple replaced when full).
    /// </summary>
    public sealed class BoatWake : MonoBehaviour
    {
        [SerializeField] private BoatBody boat;
        [SerializeField] private RippleAnchor rippleAnchor;
        [Tooltip("Stern quarter points in boat space (x = half beam, z = toward the stern).")]
        [SerializeField] private Vector3 sternQuarter = new Vector3(0.35f, 0f, -1.35f);
        [SerializeField] private float ringRadius = 0.25f;
        [SerializeField] private float ringGrowth = 0.6f;
        [SerializeField] private float ringLife = 1.5f;

        private readonly BoatWakeLogic logic = new BoatWakeLogic();

        private void FixedUpdate()
        {
            if (boat == null || rippleAnchor == null || boat.Body == null)
            {
                return;
            }
            if (!logic.Step(boat.ForwardSpeed, Time.fixedDeltaTime, out float strength))
            {
                return;
            }
            Pose pose = boat.Pose;
            Vector3 left = pose.position + pose.rotation * new Vector3(-sternQuarter.x, sternQuarter.y, sternQuarter.z);
            Vector3 right = pose.position + pose.rotation * sternQuarter;
            rippleAnchor.TrySpawn(left, ringRadius, ringGrowth, ringLife, strength);
            rippleAnchor.TrySpawn(right, ringRadius, ringGrowth, ringLife, strength);
        }
    }
}
