using MyVrGame.Core.Events;
using UnityEngine;
using UnityEngine.XR;

namespace MyVrGame.Controls
{
    /// <summary>
    /// The only class that reads the controllers (lint CS070, INPUT_GATEWAY in the profile). Lives on the XR rig in the
    /// persistent scene. Gameplay reads <see cref="GetHand"/> (world pose from the OVRCameraRig controller anchors,
    /// analog grip/trigger, latched grip) and sends haptics through the <c>hapticRequested</c> channel. It turns Meta
    /// system events into channels: recenter (system long-press), menu button, input focus.
    /// Registers itself in an <see cref="InputGatewayAnchor"/> (the paddle grip in the content scene reads it there).
    /// Test seams: <see cref="SimulateHand"/> overrides one hand (scripted scenarios without a headset);
    /// <see cref="SimulateButtons"/> overrides one controller's thumbstick and primary button (A / X).
    /// Order: runs after OVRManager (-100, OVRInput.Update), OVRCameraRig (-50, anchor poses) and RigFollower (100,
    /// rig root) so the hand world pose is this frame's, not one frame of boat motion behind. Physics reads it in the
    /// next FixedUpdate; anything driven relative to the boat should use <see cref="HandState.RigLocalPosition"/>.
    /// While the app has no input focus the hands read untracked, the menu button and haptics are ignored.
    /// Without an active XR device (Play mode on a machine with no XR runtime) the controllers are not read at all:
    /// the OVR native plugin may be missing there, and hands read untracked (simulated hands still work).
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class InputGateway : MonoBehaviour
    {
        [Tooltip("OVRCameraRig LeftControllerAnchor (tracking-space child, world pose follows the rig).")]
        [SerializeField] private Transform leftAnchor;
        [Tooltip("OVRCameraRig RightControllerAnchor.")]
        [SerializeField] private Transform rightAnchor;
        [SerializeField] private HapticRequestEventChannel hapticRequested;
        [Tooltip("Raised when the Meta system recenter happened (long-press Meta button).")]
        [SerializeField] private VoidEventChannel recenterRequested;
        [Tooltip("Raised when the menu button is pressed.")]
        [SerializeField] private VoidEventChannel menuPressed;
        [Tooltip("Raised with true/false when the app gains/loses input focus (system menu, headset removed).")]
        [SerializeField] private BoolEventChannel inputFocusChanged;
        [Tooltip("Runtime anchor this gateway registers in, so gameplay in the content scene can read the hands.")]
        [SerializeField] private InputGatewayAnchor gatewayAnchor;
        [Tooltip("The tracked head (OVRCameraRig CenterEyeAnchor): gameplay reads the gaze (\"in view\" checks) here.")]
        [SerializeField] private Transform head;

        private readonly HandState[] hands = new HandState[2];

        private readonly Vector3[] attachPoint = new Vector3[2];

        private readonly bool[] attached = new bool[2];
        private readonly Quaternion?[] pinchRotation = new Quaternion?[2];
        private readonly Pose[] oarGrip = new Pose[2];
        private readonly bool[] hasOarGrip = new bool[2];
        private readonly bool[] visualHidden = new bool[2];
        private readonly HandState[] simulated = new HandState[2];
        private readonly bool[] isSimulated = new bool[2];
        private readonly Vector2[] simulatedStick = new Vector2[2];
        private readonly bool[] simulatedPrimary = new bool[2];
        private readonly bool[] isButtonSimulated = new bool[2];
        private readonly GripLatch[] latches = { new GripLatch(), new GripLatch() };
        private readonly HapticScheduler haptics = new HapticScheduler();
        private readonly float[] lastSentAmplitude = new float[2];
        private readonly float[] peakAmplitude = new float[2];
        private readonly InputFocusGate focus = new InputFocusGate();
        private OVRDisplay subscribedDisplay;
        private bool lastXr;

        private bool headSimulated;
        private Pose simulatedHead;

        /// <summary>World pose of the head (gaze = rotation * forward); identity when no head is wired.</summary>
        public Pose HeadPose
        {
            get
            {
                if (headSimulated)
                {
                    return simulatedHead;
                }
                return head != null ? new Pose(head.position, head.rotation) : new Pose(transform.position, transform.rotation);
            }
        }

        /// <summary>Test seam: pose the head (gaze) from a script until <see cref="StopSimulation"/>. Gameplay never calls this.</summary>
        public void SimulateHead(Vector3 position, Quaternion rotation)
        {
            headSimulated = true;
            simulatedHead = new Pose(position, rotation);
        }

        /// <summary>True while the app has input focus.</summary>
        public bool HasFocus => focus.HasFocus;

        /// <summary>The Intro owns this lock until its scene unloads. Head tracking and focus events stay live.</summary>
        public bool WatchOnly { get; set; }

        /// <summary>The active lamp-room grabber uses the player's articulated wrist models for both hands.</summary>
        public bool PuzzleHands { get; set; }

        /// <summary>Current state of one hand (by value; no allocation).</summary>
        public HandState GetHand(Hand hand)
        {
            return WatchOnly ? default : hands[(int)hand];
        }

        /// <summary>
        /// Pin <paramref name="hand"/>'s drawn hand to <paramref name="palmWorld"/> for a puzzle grab.
        /// Visual only; the regular tracked pose remains unchanged. The oar has a separate oriented socket. Set every frame by its owner; cleared with
        /// <see cref="ClearVisualAttach"/>.
        /// </summary>
        public void SetVisualAttach(Hand hand, Vector3 palmWorld, Quaternion? pinch = null)
        {
            pinchRotation[(int)hand] = pinch;
            attachPoint[(int)hand] = palmWorld;
            attached[(int)hand] = true;
        }

        public void ClearVisualAttach(Hand hand)
        {
            attached[(int)hand] = false;
            pinchRotation[(int)hand] = null;
        }

        public Quaternion? PinchRotation(Hand hand) => pinchRotation[(int)hand];

        /// <summary>True with the pinned palm position while <paramref name="hand"/>'s drawn hand is attached to something.</summary>
        public bool TryGetVisualAttach(Hand hand, out Vector3 palmWorld)
        {
            palmWorld = attachPoint[(int)hand];
            return attached[(int)hand];
        }

        /// <summary>Only the rowing renderer consumes this visual socket; gameplay keeps the tracked hand.</summary>
        public void SetOarGrip(Hand hand, Pose socket)
        {
            oarGrip[(int)hand] = socket;
            hasOarGrip[(int)hand] = true;
        }

        public void ClearOarGrip(Hand hand) => hasOarGrip[(int)hand] = false;

        public bool TryGetOarGrip(Hand hand, out Pose socket)
        {
            socket = oarGrip[(int)hand];
            return hasOarGrip[(int)hand];
        }

        /// <summary>
        /// Explicit generic hand visibility override, visual only. The rowing grip has its own socket and owner.
        /// </summary>
        public void SetVisualHidden(Hand hand, bool hidden)
        {
            visualHidden[(int)hand] = hidden;
        }

        /// <summary>True while <paramref name="hand"/>'s drawn hand is hidden by <see cref="SetVisualHidden"/>.</summary>
        public bool IsVisualHidden(Hand hand)
        {
            return WatchOnly || visualHidden[(int)hand];
        }

        /// <summary>Current haptic amplitude sent to <paramref name="hand"/> (tests, latency checks).</summary>
        public float HapticAmplitude(Hand hand)
        {
            return lastSentAmplitude[(int)hand];
        }

        /// <summary>Strongest amplitude sent to <paramref name="hand"/> since <see cref="ResetHapticPeak"/> (scripted checks).</summary>
        public float HapticPeak(Hand hand)
        {
            return peakAmplitude[(int)hand];
        }

        public void ResetHapticPeak()
        {
            peakAmplitude[0] = 0f;
            peakAmplitude[1] = 0f;
        }

        /// <summary>
        /// Test seam: drive <paramref name="hand"/> from a script instead of the controller (world pose, analog grip).
        /// Gameplay never calls this.
        /// </summary>
        public void SimulateHand(Hand hand, Vector3 position, Quaternion rotation, float grip)
        {
            SimulateHand(hand, position, rotation, grip, 0f, false);
        }

        /// <summary>
        /// Test seam: as above with the analog trigger and the primary button (A / X) as well. Gameplay never calls this.
        /// </summary>
        public void SimulateHand(Hand hand, Vector3 position, Quaternion rotation, float grip, float trigger, bool primaryButton)
        {
            int i = (int)hand;
            isSimulated[i] = true;
            simulated[i].Position = position;
            simulated[i].Rotation = rotation;
            simulated[i].Grip = grip;
            simulated[i].Trigger = trigger;
            simulated[i].Primary = primaryButton;
            simulated[i].Tracked = true;
            simulated[i].RigLocalPosition = transform.InverseTransformPoint(position);
            simulated[i].RigLocalRotation = Quaternion.Inverse(transform.rotation) * rotation;
            // Apply at once so physics in the same frame sees the scripted pose.
            hands[i] = simulated[i];
            hands[i].GripHeld = latches[i].Update(grip);
            ApplySimulatedButtons(i);
        }

        /// <summary>
        /// Test seam: drive the thumbstick and the primary button (A on the right, X on the left) of
        /// <paramref name="hand"/> from a script; applies at once. <see cref="StopSimulation"/> ends it. Gameplay never
        /// calls this.
        /// </summary>
        public void SimulateButtons(Hand hand, Vector2 stick, bool primary)
        {
            int i = (int)hand;
            isButtonSimulated[i] = true;
            simulatedStick[i] = stick;
            simulatedPrimary[i] = primary;
            ApplySimulatedButtons(i);
        }

        private void ApplySimulatedButtons(int i)
        {
            if (isButtonSimulated[i])
            {
                hands[i].Stick = simulatedStick[i];
                hands[i].Primary = simulatedPrimary[i];
            }
        }

        /// <summary>Hand control goes back to the real controllers.</summary>
        public void StopSimulation()
        {
            headSimulated = false;
            for (int i = 0; i < 2; i++)
            {
                if (isSimulated[i])
                {
                    // The scripted pose ends now: until the next read of the real controller (LateUpdate) the hand
                    // is untracked, so physics in the same frame does not keep following a pose nobody holds.
                    hands[i].Tracked = false;
                    hands[i].Grip = 0f; // readers of the analog values must not see the scripted press either
                    hands[i].Trigger = 0f;
                    hands[i].Primary = false;
                    hands[i].GripHeld = latches[i].Update(0f);
                }
                if (isButtonSimulated[i])
                {
                    hands[i].Stick = Vector2.zero;
                    hands[i].Primary = false;
                }
                isSimulated[i] = false;
                isButtonSimulated[i] = false;
            }
        }

        private void OnEnable()
        {
            if (gatewayAnchor != null)
            {
                gatewayAnchor.Set(this);
            }
            if (hapticRequested != null)
            {
                hapticRequested.Raised += OnHapticRequested;
            }
            OVRManager.InputFocusLost += OnInputFocusLost;
            OVRManager.InputFocusAcquired += OnInputFocusAcquired;
            // No event fires when the app starts without focus: seed the gate from the current state.
            focus.HasFocus = OVRManager.instance == null || !OVRManager.isHmdPresent || OVRManager.hasInputFocus;
        }

        private void OnDisable()
        {
            if (gatewayAnchor != null)
            {
                gatewayAnchor.Clear(this);
            }
            if (hapticRequested != null)
            {
                hapticRequested.Raised -= OnHapticRequested;
            }
            OVRManager.InputFocusLost -= OnInputFocusLost;
            OVRManager.InputFocusAcquired -= OnInputFocusAcquired;
            if (subscribedDisplay != null)
            {
                subscribedDisplay.RecenteredPose -= OnRecentered;
                subscribedDisplay = null;
            }
            haptics.Clear();
            SendHaptics(0f, 0f);
        }

        private void LateUpdate()
        {
            // OVRManager.display exists only once OVRManager has initialised (after its Awake).
            if (subscribedDisplay == null && OVRManager.display != null)
            {
                subscribedDisplay = OVRManager.display;
                subscribedDisplay.RecenteredPose += OnRecentered;
            }

            bool xr = XRSettings.isDeviceActive;
            ReadHand(Hand.Left, leftAnchor, OVRInput.Controller.LTouch, xr);
            ReadHand(Hand.Right, rightAnchor, OVRInput.Controller.RTouch, xr);

            if (!WatchOnly && xr && focus.AcceptsInput && OVRInput.GetDown(OVRInput.Button.Start) && menuPressed != null)
            {
                menuPressed.Raise();
            }

            if (!xr && lastXr)
            {
                // The device went away mid-pulse: forget the pulse (the next send after it returns starts from 0).
                haptics.Clear();
                lastSentAmplitude[0] = 0f;
                lastSentAmplitude[1] = 0f;
            }
            lastXr = xr;
            if (xr)
            {
                float now = Time.unscaledTime;
                SendHaptics(haptics.AmplitudeAt(Hand.Left, now), haptics.AmplitudeAt(Hand.Right, now));
            }
        }

        private void ReadHand(Hand hand, Transform anchor, OVRInput.Controller controller, bool xr)
        {
            int i = (int)hand;
            if (isSimulated[i])
            {
                hands[i] = simulated[i];
                hands[i].GripHeld = latches[i].Update(simulated[i].Grip);
                // The pose is scripted; the stick and button still come from the controller (focus-gated).
                bool read = xr && focus.AcceptsInput;
                hands[i].Stick = read ? OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick, controller) : Vector2.zero;
                // A scripted press (SimulateHand) holds the button; otherwise the controller's A / X.
                hands[i].Primary = simulated[i].Primary || (read && OVRInput.Get(OVRInput.Button.One, controller));
                hands[i].Secondary = read && OVRInput.Get(OVRInput.Button.Two, controller);
                ApplySimulatedButtons(i);
                return;
            }
            Transform rig = transform;
            HandState s;
            s.Tracked = xr && anchor != null && OVRInput.GetControllerPositionTracked(controller);
            s.Position = anchor != null ? anchor.position : Vector3.zero;
            s.Rotation = anchor != null ? anchor.rotation : Quaternion.identity;
            s.Grip = xr ? OVRInput.Get(OVRInput.Axis1D.PrimaryHandTrigger, controller) : 0f;
            s.Trigger = xr ? OVRInput.Get(OVRInput.Axis1D.PrimaryIndexTrigger, controller) : 0f;
            s.RigLocalPosition = rig.InverseTransformPoint(s.Position);
            s.RigLocalRotation = Quaternion.Inverse(rig.rotation) * s.Rotation;
            s.GripHeld = false;
            // Per-controller query: Button.One is A on the right Touch, X on the left.
            s.Stick = xr ? OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick, controller) : Vector2.zero;
            s.Primary = xr && OVRInput.Get(OVRInput.Button.One, controller);
            s.Secondary = xr && OVRInput.Get(OVRInput.Button.Two, controller);
            focus.Apply(ref s);
            s.GripHeld = latches[i].Update(s.Tracked ? s.Grip : 0f);
            hands[i] = s;
            ApplySimulatedButtons(i);
        }

        private void SendHaptics(float left, float right)
        {
            peakAmplitude[0] = Mathf.Max(peakAmplitude[0], left);
            peakAmplitude[1] = Mathf.Max(peakAmplitude[1], right);
            if (left != lastSentAmplitude[0])
            {
                OVRInput.SetControllerVibration(left > 0f ? 1f : 0f, left, OVRInput.Controller.LTouch);
                lastSentAmplitude[0] = left;
            }
            if (right != lastSentAmplitude[1])
            {
                OVRInput.SetControllerVibration(right > 0f ? 1f : 0f, right, OVRInput.Controller.RTouch);
                lastSentAmplitude[1] = right;
            }
        }

        private void OnHapticRequested(HapticRequest request)
        {
            if (!focus.AcceptsInput)
            {
                return;
            }
            haptics.Request(request.Hand, request.Amplitude, request.DurationSeconds, Time.unscaledTime);
        }

        private void OnRecentered()
        {
            if (recenterRequested != null)
            {
                recenterRequested.Raise();
            }
        }

        private void OnInputFocusLost()
        {
            focus.HasFocus = false;
            haptics.Clear();
            SendHaptics(0f, 0f);
            if (inputFocusChanged != null)
            {
                inputFocusChanged.Raise(false);
            }
        }

        private void OnInputFocusAcquired()
        {
            focus.HasFocus = true;
            if (inputFocusChanged != null)
            {
                inputFocusChanged.Raise(true);
            }
        }
    }
}
