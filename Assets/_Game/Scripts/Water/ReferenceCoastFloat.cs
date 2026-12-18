using UnityEngine;

namespace MyVrGame.Water
{
    /// <summary>Scenic floating props use the same water surface as the oars. Sea1 collision proxies follow this pose.</summary>
    public sealed class ReferenceCoastFloat : MonoBehaviour
    {
        [SerializeField] private WaterSource source;
        [SerializeField] private float height, rollGain;
        [SerializeField] private Vector3 drift;
        private Pose rest;

        public void Configure(WaterSource water,float above,float tilt,Vector3 travel)
        { source=water;height=above;rollGain=tilt;drift=travel; }

        private Rigidbody body;
        private bool placed;

        private void Awake()
        {
            rest = new Pose(transform.position, transform.rotation);
            body = GetComponent<Rigidbody>();
            if (body != null) body.interpolation = RigidbodyInterpolation.Interpolate;
        }

        // The drift period does not divide the 600 s wave clock. Wrapping both teleports the sailboat.
        public static float DriftAt(double seconds) => (float)System.Math.Sin(seconds * .027);

        private Pose Sample(double seconds)
        {
            Vector3 p = rest.position + drift * DriftAt(seconds);
            source.Query.Sample(p.x, p.z, WaterTime.Wrap(seconds), out WaterPoint w);
            p.y = w.SurfaceY + height;
            var up = Vector3.Slerp(Vector3.up, w.Normal, rollGain);
            var forward = Vector3.ProjectOnPlane(rest.rotation * Vector3.forward, up);
            return new Pose(p, Quaternion.LookRotation(forward, up));
        }

        private void FixedUpdate()
        {
            if (body == null || source == null || source.Query == null) return;
            Pose pose = Sample(Time.fixedTimeAsDouble);
            if (!placed)
            {
                // The first sample may be metres from the authored pose when Sea1 loads.
                body.position = pose.position;
                body.rotation = pose.rotation;
                placed = true;
                return;
            }
            body.MovePosition(pose.position);
            body.MoveRotation(pose.rotation);
        }

        private void LateUpdate()
        {
            // The lamp-room backdrop has visuals only.
            if (body != null || source == null || source.Query == null) return;
            Pose pose = Sample(Time.timeAsDouble);
            transform.SetPositionAndRotation(pose.position, pose.rotation);
        }
    }
}
