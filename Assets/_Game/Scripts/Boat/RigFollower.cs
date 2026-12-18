using System.Collections;
using MyVrGame.Core.Comfort;
using MyVrGame.Core.Events;
using MyVrGame.Core.Settings;
using MyVrGame.Core.Flow;
using UnityEngine;

namespace MyVrGame.Boat
{
    /// <summary>
    /// The only writer of the camera rig transform (RIG_WRITERS, lint CS040). Lives on the XR rig root in the
    /// persistent scene. Every <c>LateUpdate</c> it copies the boat's interpolated position and yaw rigidly (no
    /// smoothing, no lag); boat pitch, roll and heave reach the view only through the "Boat motion" setting (default
    /// None). The head recenter / height offset is applied only at start, on an explicit recenter and on resume from
    /// pause, each behind the 0.2 s fade (07-comfort.md, "Recenter and height").
    /// On foot (02-gameplay.md 4b) it instead copies the walking body: feet position + standing eye height, the body's
    /// fixed yaw (no stick turning), rigidly in the horizontal; the height glides at ≤ 0.6 m/s
    /// (<see cref="RigPoseMath.FollowHeight"/>); the shore controller switches modes behind its fade.
    /// Hierarchy: rig root (this) → <c>recenterOffset</c> → OVRCameraRig → TrackingSpace → CenterEyeAnchor (head).
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class RigFollower : MonoBehaviour
    {
        [SerializeField] private BoatSeatAnchor seatAnchor;
        [Tooltip("Child of the rig root, parent of the OVRCameraRig: holds the recenter offset.")]
        [SerializeField] private Transform recenterOffset;
        [Tooltip("The tracked head (OVRCameraRig CenterEyeAnchor).")]
        [SerializeField] private Transform head;
        [SerializeField] private ScreenFader fader;
        [Tooltip("Explicit recenter: Meta system recenter (InputGateway) or the menu item.")]
        [SerializeField] private VoidEventChannel recenterRequested;
        [Tooltip("From PauseController: false = resumed → recenter behind a fade.")]
        [SerializeField] private BoolEventChannel pauseChanged;
        [Tooltip("Raised right after a recenter was applied (open panels re-place themselves, 06-ui-ux.md).")]
        [SerializeField] private VoidEventChannel recenterApplied;
        [SerializeField] private BoatMotionInView boatMotion = BoatMotionInView.None;
        [Tooltip("Rig height used while no boat seat is registered (standing test eye point), world Y.")]
        [SerializeField] private float noSeatEyeY = 0.9f;

        /// <summary>Time constant (s) of the boat's mean height that heave is measured from ("Subtle" only).</summary>
        private const float HeaveMeanSeconds = 2f;

        private bool initialRecenterDone;
        private bool recentering;
        private bool pendingRecenter;
        private Vector3 seatLocalOffset;
        private float boatMeanY;
        private BoatBody hull;
        private ComfortVignette vignette;
        private float vignetteShare;

        public VignetteLevel BoatVignette { get; set; }
        private Vector2 cameraPitchRoll;
        private Transform walkBody;
        private float walkEyeHeight;
        private float footY;
        private bool footYValid;

        /// <summary>Pitch (x) and roll (y) passed from the boat to the view, degrees. 0 with setting None.</summary>
        public Vector2 CameraPitchRoll => cameraPitchRoll;

        /// <summary>True while a recenter fade is running.</summary>
        public bool IsRecentering => recentering;

        /// <summary>Number of recenters applied since enable (tests: recenter only on the listed occasions).</summary>
        public int RecenterCount { get; private set; }

        /// <summary>True while the rig follows a walking body instead of the boat seat.</summary>
        public bool OnFoot => walkBody != null;

        /// <summary>
        /// Follow <paramref name="body"/> (feet at its position, yaw = its yaw) with the eye <paramref name="eyeHeight"/>
        /// above the feet. Call behind a fade (the view jumps).
        /// </summary>
        public void FollowBody(Transform body, float eyeHeight)
        {
            ClearBoatVignette();
            walkBody = body;
            walkEyeHeight = eyeHeight;
            footYValid = false; // behind the fade: the first frame snaps to the body's height
        }

        /// <summary>Back to the boat seat. Call behind a fade.</summary>
        public void FollowSeat()
        {
            walkBody = null;
            OnSeatChanged(); // the boat may have moved since: restart the heave mean from its current height
        }

        /// <summary>The "Boat motion in view" setting.</summary>
        public BoatMotionInView BoatMotion
        {
            get => boatMotion;
            set => boatMotion = value;
        }

        /// <summary>
        /// Recenter behind a fade (menu item, system recenter, resume, tests). A request during a running recenter is
        /// queued and runs once when it ends (the tracking origin may just have moved). Requests before the initial
        /// recenter are covered by it (OVR may report a recenter right after boot).
        /// </summary>
        public void RequestRecenter()
        {
            if (!isActiveAndEnabled || !initialRecenterDone)
            {
                return;
            }
            if (recentering)
            {
                pendingRecenter = true;
                return;
            }
            StartCoroutine(RecenterBehindFade());
        }

        private void OnEnable()
        {
            vignette = GetComponentInChildren<ComfortVignette>(true);
            initialRecenterDone = false;
            recentering = false;
            pendingRecenter = false;
            if (seatAnchor != null)
            {
                seatAnchor.Changed += OnSeatChanged;
            }
            if (recenterRequested != null)
            {
                recenterRequested.Raised += RequestRecenter;
            }
            if (pauseChanged != null)
            {
                pauseChanged.Raised += OnPauseChanged;
            }
            OnSeatChanged();
        }

        private void OnDisable()
        {
            ClearBoatVignette();
            // A recenter fade stopped half-way would leave the view black with nothing to clear it.
            if (recentering && fader != null)
            {
                StopAllCoroutines();
                fader.SetAlpha(0f, ScreenFader.Layer.Recenter);
            }
            recentering = false;
            if (seatAnchor != null)
            {
                seatAnchor.Changed -= OnSeatChanged;
            }
            if (recenterRequested != null)
            {
                recenterRequested.Raised -= RequestRecenter;
            }
            if (pauseChanged != null)
            {
                pauseChanged.Raised -= OnPauseChanged;
            }
        }

        private void OnSeatChanged()
        {
            ClearBoatVignette();
            hull = null;
            BoatSeat seat = seatAnchor != null ? seatAnchor.Seat : null;
            if (seat != null && seat.Boat != null)
            {
                hull = seat.Boat.GetComponent<BoatBody>();
                seatLocalOffset = seat.SeatLocalOffset;
                boatMeanY = seat.Boat.position.y;
            }
        }

        private void ClearBoatVignette()
        {
            if (vignette != null) vignette.SetBoatMotion(0f, VignetteLevel.Off);
            vignetteShare = 0f;
        }

        private void OnPauseChanged(bool paused)
        {
            if (!paused)
            {
                RequestRecenter();
            }
        }

        private void LateUpdate()
        {
            Follow();
            // Start: the fader is still (almost) opaque while the first scene fades in; head tracking is valid once
            // the head anchor has moved off the origin (OVRCameraRig updated it).
            if (!initialRecenterDone && head != null && head.localPosition.sqrMagnitude > 1e-6f)
            {
                initialRecenterDone = true;
                RequestRecenter();
            }
        }

        private void Follow()
        {
            if (walkBody != null)
            {
                cameraPitchRoll = Vector2.zero;
                Quaternion yaw = Quaternion.Euler(0f, RigPoseMath.Yaw(walkBody.rotation), 0f);
                Vector3 feet = walkBody.position;
                // Height changes (ramps, a step, a sill) glide at ≤ 0.6 m/s instead of popping (07-comfort.md); the eye
                // may trail the ground by ≤ 0.35 m meanwhile (hands stay tracked in rig space, which moves with it).
                footY = footYValid
                    ? RigPoseMath.FollowHeight(footY, feet.y, RigPoseMath.FootEyeMaxVerticalSpeed, RigPoseMath.FootEyeMaxLag, Time.deltaTime)
                    : feet.y;
                footYValid = true;
                transform.SetPositionAndRotation(new Vector3(feet.x, footY + walkEyeHeight, feet.z), yaw);
                return;
            }
            BoatSeat seat = seatAnchor != null ? seatAnchor.Seat : null;
            if (seat == null || seat.Boat == null)
            {
                cameraPitchRoll = Vector2.zero;
                Vector3 p = transform.position;
                p.y = noSeatEyeY;
                transform.SetPositionAndRotation(p, Quaternion.Euler(0f, RigPoseMath.Yaw(transform.rotation), 0f));
                return;
            }
            if (BoatVignette != VignetteLevel.Off && vignette != null && hull != null && hull.Body != null &&
                Time.timeScale > 0f && seat.Occupied)
            {
                vignetteShare = RigPoseMath.BoatVignetteShare(vignetteShare, hull.Speed, hull.YawRate, Time.deltaTime);
                vignette.SetBoatMotion(vignetteShare, BoatVignette);
            }
            else if (vignetteShare > 0f)
            {
                ClearBoatVignette();
            }
            Transform boat = seat.Boat;
            Quaternion boatRotation = boat.rotation;
            RigPoseMath.FollowPose(boat.position, boatRotation, seatLocalOffset, seat.RestEyeY,
                out Vector3 rigPosition, out Quaternion rigRotation);

            // Heave is measured from the boat's slow mean height, not a mid-bob sample (no constant bias).
            float k = Mathf.Clamp01(Time.deltaTime / HeaveMeanSeconds);
            boatMeanY += (boat.position.y - boatMeanY) * k;
            bool subtle = boatMotion == BoatMotionInView.Subtle;
            if (subtle)
            {
                Vector3 local = (Quaternion.Inverse(rigRotation) * boatRotation).eulerAngles;
                float pitch = RigPoseMath.PassedTilt(Mathf.DeltaAngle(0f, local.x), true);
                float roll = RigPoseMath.PassedTilt(Mathf.DeltaAngle(0f, local.z), true);
                cameraPitchRoll = new Vector2(pitch, roll);
                rigRotation *= Quaternion.Euler(pitch, 0f, roll);
                rigPosition.y += RigPoseMath.PassedHeave(boat.position.y - boatMeanY, true);
            }
            else
            {
                cameraPitchRoll = Vector2.zero;
            }
            transform.SetPositionAndRotation(rigPosition, rigRotation);
        }

        private IEnumerator RecenterBehindFade()
        {
            recentering = true;
            do
            {
                pendingRecenter = false;
                // A partial scene fade can finish while recentering. Never restore its earlier opacity.
                if (fader == null || fader.Alpha >= 1f)
                {
                    ApplyRecenter();
                }
                else
                {
                    yield return fader.FadeTo(1f, layer: ScreenFader.Layer.Recenter);
                    ApplyRecenter();
                    // Render the new pose fully occluded before starting the fade back in.
                    yield return null;
                    yield return fader.FadeTo(0f, layer: ScreenFader.Layer.Recenter);
                }
            }
            while (pendingRecenter);
            recentering = false;
        }

        private void ApplyRecenter()
        {
            if (recenterOffset == null || head == null)
            {
                return;
            }
            // Head pose in the offset's local frame = pose in the OVRCameraRig frame, independent of the current offset.
            Vector3 headLocal = recenterOffset.InverseTransformPoint(head.position);
            Quaternion headRotation = Quaternion.Inverse(recenterOffset.rotation) * head.rotation;
            RigPoseMath.RecenterOffset(headLocal, headRotation, out Vector3 offsetPos, out Quaternion offsetRot);
            recenterOffset.SetLocalPositionAndRotation(offsetPos, offsetRot);
            RecenterCount++;
            if (recenterApplied != null)
            {
                recenterApplied.Raise();
            }
        }
    }
}
