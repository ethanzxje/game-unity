using System.Collections;
using MyVrGame.Core.Events;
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
    /// Without a boat seat, a <see cref="PlayerSpawnPoint"/> registered in <c>spawnAnchor</c> (e.g. the lamp room) holds
    /// the rig at the spot's eye point, yaw only; a new spot is taken over only while the view is black (a scene fade,
    /// or a fade started here) and comes with a recenter, so the player is never moved in view.
    /// Hierarchy: rig root (this) → <c>recenterOffset</c> → OVRCameraRig → TrackingSpace → CenterEyeAnchor (head).
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class RigFollower : MonoBehaviour
    {
        [SerializeField] private BoatSeatAnchor seatAnchor;
        [Tooltip("Optional: standing spot of a scene without a boat (lamp room). The boat seat has priority.")]
        [SerializeField] private PlayerSpawnAnchor spawnAnchor;
        [Tooltip("Child of the rig root, parent of the OVRCameraRig: holds the recenter offset.")]
        [SerializeField] private Transform recenterOffset;
        [Tooltip("The tracked head (OVRCameraRig CenterEyeAnchor).")]
        [SerializeField] private Transform head;
        [SerializeField] private ScreenFader fader;
        [Tooltip("Explicit recenter: Meta system recenter (InputGateway) or the menu item.")]
        [SerializeField] private VoidEventChannel recenterRequested;
        [Tooltip("From PauseController: false = resumed → recenter behind a fade.")]
        [SerializeField] private BoolEventChannel pauseChanged;
        [SerializeField] private BoatMotionInView boatMotion = BoatMotionInView.None;
        [Tooltip("Rig height used while no boat seat is registered (standing test eye point), world Y.")]
        [SerializeField] private float noSeatEyeY = 0.9f;

        /// <summary>Time constant (s) of the boat's mean height that heave is measured from ("Subtle" only).</summary>
        private const float HeaveMeanSeconds = 2f;

        private bool initialRecenterDone;
        private bool recentering;
        private bool pendingRecenter;
        private bool fadeStartedHere;
        private float fadeRestoreAlpha;
        private Vector3 seatLocalOffset;
        private float boatMeanY;
        private Vector2 cameraPitchRoll;
        private PlayerSpawnPoint placedSpawn;

        /// <summary>Pitch (x) and roll (y) passed from the boat to the view, degrees. 0 with setting None.</summary>
        public Vector2 CameraPitchRoll => cameraPitchRoll;

        /// <summary>True while a recenter fade is running.</summary>
        public bool IsRecentering => recentering;

        /// <summary>Number of recenters applied since enable (tests: recenter only on the listed occasions).</summary>
        public int RecenterCount { get; private set; }

        /// <summary>The spawn point the rig currently stands at (null = none / following the boat).</summary>
        public PlayerSpawnPoint PlacedSpawn => placedSpawn;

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
            initialRecenterDone = false;
            recentering = false;
            pendingRecenter = false;
            fadeStartedHere = false;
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
            if (spawnAnchor != null)
            {
                spawnAnchor.Changed += OnSpawnChanged;
            }
            OnSeatChanged();
            OnSpawnChanged();
        }

        private void OnDisable()
        {
            // A recenter fade stopped half-way would leave the view black with nothing to clear it.
            if (fadeStartedHere && fader != null)
            {
                StopAllCoroutines();
                fader.SetAlpha(fadeRestoreAlpha);
            }
            fadeStartedHere = false;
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
            if (spawnAnchor != null)
            {
                spawnAnchor.Changed -= OnSpawnChanged;
            }
        }

        private void OnSeatChanged()
        {
            BoatSeat seat = seatAnchor != null ? seatAnchor.Seat : null;
            if (seat != null && seat.Boat != null)
            {
                seatLocalOffset = seat.SeatLocalOffset;
                boatMeanY = seat.Boat.position.y;
            }
        }

        private PlayerSpawnPoint RegisteredSpawn()
        {
            return spawnAnchor != null ? spawnAnchor.Spawn : null;
        }

        /// <summary>
        /// A spawn point was registered or cleared (scene change). Under the black (scene fade) or before the first
        /// recenter: take it over at once, with a recenter so the head lands on the spot's eye point. In view: move
        /// only behind a fade (the recenter fade takes the spot over while black).
        /// </summary>
        private void OnSpawnChanged()
        {
            PlayerSpawnPoint spawn = RegisteredSpawn();
            if (spawn == placedSpawn)
            {
                return;
            }
            if (!initialRecenterDone || fader == null || fader.Alpha >= 0.5f)
            {
                placedSpawn = spawn;
                if (initialRecenterDone)
                {
                    if (recentering)
                    {
                        pendingRecenter = true;
                    }
                    else
                    {
                        ApplyRecenter();
                    }
                }
                return;
            }
            RequestRecenter();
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
                if (fader == null || fader.Alpha >= 0.5f)
                {
                    ApplyRecenter();
                }
                else
                {
                    StartCoroutine(RecenterBehindFade());
                }
            }
        }

        private void Follow()
        {
            BoatSeat seat = seatAnchor != null ? seatAnchor.Seat : null;
            if (seat == null || seat.Boat == null)
            {
                cameraPitchRoll = Vector2.zero;
                if (placedSpawn != null)
                {
                    RigPoseMath.SpawnPose(placedSpawn.transform.position, placedSpawn.Facing, placedSpawn.EyeHeight,
                        out Vector3 spawnPosition, out Quaternion spawnRotation);
                    transform.SetPositionAndRotation(spawnPosition, spawnRotation);
                    return;
                }
                Vector3 p = transform.position;
                p.y = noSeatEyeY;
                transform.SetPositionAndRotation(p, transform.rotation);
                return;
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
                // Heave passes 100 % up to ±3 cm (07-comfort.md "Camera heave ≤ 0.03 m"); tilt is the 25 % share.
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
                // Already (mostly) black — a scene fade owns the fader: recenter under it, do not fight it.
                if (fader == null || fader.Alpha >= 0.5f)
                {
                    ApplyRecenter();
                }
                else
                {
                    fadeStartedHere = true;
                    fadeRestoreAlpha = fader.Alpha;
                    yield return fader.FadeTo(1f);
                    ApplyRecenter();
                    yield return fader.FadeTo(fadeRestoreAlpha);
                    fadeStartedHere = false;
                }
            }
            while (pendingRecenter);
            recentering = false;
        }

        private void ApplyRecenter()
        {
            // Every recenter happens while the view is black: the moment to take over a new spawn point.
            PlayerSpawnPoint spawn = RegisteredSpawn();
            if (spawn != placedSpawn)
            {
                placedSpawn = spawn;
                Follow();
            }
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
        }
    }
}
