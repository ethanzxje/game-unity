using UnityEngine;

namespace MyVrGame.Core
{
    /// <summary>Shared, scene-local launch gate for decorative animals. Checks the tracked camera only at event selection.</summary>
    public sealed class CoastalWildlifeWindow : MonoBehaviour
    {
        [SerializeField] private Transform boat;
        [SerializeField] private Vector3 routeStart;
        [SerializeField] private Vector3 routeForward;
        private Camera eye;
        private float reservedUntil;

        public float Progress => Vector3.Dot(boat.position - routeStart, routeForward);
        public Vector3 BoatPosition => boat.position;
        public bool Available => Time.time >= reservedUntil;

        public void Configure(Transform observer, Vector3 start, Vector3 forward)
        {
            boat = observer;
            routeStart = start;
            routeForward = forward;
        }

        public void Reserve(float duration)
        {
            reservedUntil = Mathf.Max(reservedUntil, Time.time + duration);
        }

        public bool TryView(out CoastalView view)
        {
            if (eye == null || !eye.isActiveAndEnabled) eye = Camera.main;
            view = new CoastalView(eye, boat.position, boat.forward);
            return eye != null && view.HasForward;
        }
    }

    public readonly struct CoastalView
    {
        private readonly Camera eye;
        public readonly Vector3 Boat, Forward, Right;

        public CoastalView(Camera camera, Vector3 boat, Vector3 bow)
        {
            eye = camera;
            Boat = boat;
            Forward = Vector3.ProjectOnPlane(bow, Vector3.up).normalized;
            Right = Vector3.Cross(Vector3.up, Forward);
        }

        public bool HasForward => Forward.sqrMagnitude > .9f;
        public Vector3 LeftRightPoint(float front, float offset, float absoluteHeight)
            => Boat + Forward * front + Right * offset + Vector3.up * (absoluteHeight - Boat.y);

        public static bool InForwardBand(Vector3 from, Vector3 forward, Vector3 at, float minimum, float maximum)
        {
            var d = at - from;
            d.y = 0;
            float sqr = d.sqrMagnitude;
            return sqr >= minimum*minimum && sqr <= maximum*maximum &&
                Vector3.Dot(d, forward) >= .42f * Mathf.Sqrt(sqr);
        }

        // Conservative central binocular view for an event; no animal is forced onto screen.
        public bool Visible(Vector3 p, float margin = .11f)
        {
            if (eye == null) return false;
            Vector3 screen = eye.WorldToViewportPoint(p);
            return screen.z > 0f && screen.x >= margin && screen.x <= 1f-margin &&
                screen.y >= margin && screen.y <= 1f-margin;
        }

        // Used only for prospective events, not each animated frame. Trim the near end at the hull and
        // the far end at the rock/perch so an otherwise clear sightline is not rejected by its own substrate.
        public bool ClearSight(Vector3 p)
        {
            if(eye==null)return false;
            Vector3 delta=p-eye.transform.position;
            float distance=delta.magnitude;
            if(distance<6f)return false;
            Vector3 dir=delta/distance;
            return !Physics.Raycast(eye.transform.position+dir*2.1f,dir,distance-3.45f,~0,QueryTriggerInteraction.Ignore);
        }

        public bool InFrontAndVisible(Vector3 p, float min, float max, float margin = .11f)
            => InForwardBand(Boat,Forward,p,min,max) && Visible(p,margin);
    }
}
