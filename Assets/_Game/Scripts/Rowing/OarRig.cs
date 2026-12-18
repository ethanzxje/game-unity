using MyVrGame.Boat;
using MyVrGame.Controls;
using MyVrGame.Core.Settings;
using UnityEngine;

namespace MyVrGame.Rowing
{
    /// <summary>
    /// The two oars on their oarlocks and the hands that row them (02-gameplay.md "Rowing" rule 3, skill vr-hands).
    /// Oarlock = one joint per oar on the boat: position locked at the pin, roll about the shaft locked, sweep about
    /// the pin and lift about the blade normal free inside the limits — the oar can never leave its oarlock, and the
    /// blade force reaches the hull through this joint. While a hand holds its oar (Grip held, <c>gripToHold</c>) that
    /// hand is not drawn at all: no hand on the handle and no ghost (user 2026-12-12 "no virtual hand while rowing",
    /// replaces the hand pinned on the handle; <see cref="InputGateway.SetVisualHidden"/>).
    /// Hand = a capped spring-damper joint between the oar's handle and the BOAT, anchored on the boat where the hand
    /// wants the handle: the tracked hand projected on the handle's sphere around the pin, inside the limits. The force
    /// a hand puts on its oar is, by the joint, the opposite force on the boat (closed system — hands pushing with the
    /// blades in the air move nothing). Left hand = left oar, right hand = right oar, each held only while that hand's
    /// Grip is held (user decision 2026-12-12, replaces "always held, no button"): release the Grip, or lose tracking,
    /// and that oar rests with the blade out of the water and rows nothing. In easy rowing the Trigger is the reverse /
    /// brake hold (it was Grip or Trigger while the oars were always held).
    /// The controllers come from the <see cref="InputGateway"/> registered in <c>inputAnchor</c> (persistent scene).
    /// Test seam: <see cref="DriveHands"/> (scripted strokes without a headset).
    /// </summary>
    [DefaultExecutionOrder(-10)]
    public sealed class OarRig : MonoBehaviour
    {
        [SerializeField] private OarTuning tuning;
        [SerializeField] private BoatBody boat;
        [SerializeField] private BoatSeat seat;
        [SerializeField] private OarBody leftOar;
        [SerializeField] private OarBody rightOar;
        [Tooltip("Where the InputGateway (persistent scene) registers; read while no script drives the hands.")]
        [SerializeField] private InputGatewayAnchor inputAnchor;
        [Tooltip("On (user 2026-12-12): a hand holds its oar only while its Grip is held. Off: a tracked hand always holds it.")]
        [SerializeField] private bool gripToHold = true;
        [Tooltip("Easy (default): blades dip themselves on the push, course held. Realistic: the hands lift the blades.")]
        [SerializeField] private RowingStyle style = RowingStyle.Easy;

        // Indexed by (int)Hand: 0 = left hand and port oar, 1 = right hand and starboard oar.
        private readonly OarBody[] oars = new OarBody[2];
        private readonly bool[] visualGrip = new bool[2];
        private readonly Rigidbody[] oarBodies = new Rigidbody[2];
        private readonly OarGeometry[] geometry = new OarGeometry[2];
        private readonly ConfigurableJoint[] pinJoints = new ConfigurableJoint[2];
        private readonly ConfigurableJoint[] handJoints = new ConfigurableJoint[2];
        private readonly Vector3[] handLocal = new Vector3[2];
        private readonly Vector3[] wantedLocal = new Vector3[2];
        private readonly bool[] tracked = new bool[2];
        private readonly bool[] yielding = new bool[2];
        private readonly float[] targetSweep = new float[2];
        private readonly float[] targetLift = new float[2];
        private readonly float[] separation = new float[2];
        private readonly float[] handDistance = new float[2];
        private readonly float[] pinDrift = new float[2];
        private readonly bool[] hold = new bool[2];
        private readonly OarAssistState[] assist = new OarAssistState[2];
        private OarAssistParams assistParams;
        private InputGateway input;
        private Rigidbody boatBody;
        private Vector3 seatOffset;
        private float rigY;
        private bool scripted;
        private bool reportedMissing;
        [System.NonSerialized] private bool initialized;

        /// <summary>See <see cref="BoatBody.ManualStepping"/>.</summary>
        public bool ManualStepping { get; set; }

        public OarTuning Tuning => tuning;

        // Audio/visual contact uses the existing hull reference to tell a sweep from a parked blade.
        internal Vector3 HullVelocityAt(Vector3 point) => boatBody != null ? boatBody.GetPointVelocity(point) : Vector3.zero;

        /// <summary>
        /// Easy or Realistic rowing (GameSettings.rowing; 02-gameplay.md "Rowing"). The settings menu sets it; the
        /// scripted scenarios row Realistic so the stroke table's hand paths are followed as written.
        /// </summary>
        public RowingStyle Style
        {
            get => style;
            set
            {
                if (style != value)
                {
                    style = value;
                    OarAssist.Reset(ref assist[0]);
                    OarAssist.Reset(ref assist[1]);
                }
            }
        }

        /// <summary>True while easy rowing holds the blade of <paramref name="hand"/> in the water.</summary>
        public bool AssistBladeIn(Hand hand) => style == RowingStyle.Easy && assist[(int)hand].BladeIn;

        /// <summary>How much the course is held right now, 0..1 (easy rowing, both oars pushing together).</summary>
        public float StraightAssist { get; private set; }

        /// <summary>Test seam: reverse hold (Trigger) of each hand while <see cref="DriveHands"/> drives (easy rowing: keeps the blade in).</summary>
        public void DriveHold(bool left, bool right)
        {
            hold[0] = left;
            hold[1] = right;
        }

        /// <summary>Largest handle-to-hand-target separation seen since the last <see cref="ResetStatistics"/>, m.</summary>
        public float MaxSeparation { get; private set; }

        /// <summary>Largest distance of an oar's pivot from its oarlock pin seen since the last <see cref="ResetStatistics"/>, m.</summary>
        public float MaxPinDrift { get; private set; }

        /// <summary>The oar of <paramref name="hand"/>.</summary>
        public OarBody Oar(Hand hand) => oars[(int)hand];

        /// <summary>The oar of <paramref name="hand"/> as plain geometry (boat frame).</summary>
        public OarGeometry Geometry(Hand hand) => geometry[(int)hand];

        /// <summary>Whether a hand needs its Grip held to hold its oar (off: tracked = held).</summary>
        public bool GripToHold
        {
            get => gripToHold;
            set => gripToHold = value;
        }

        /// <summary>True while <paramref name="hand"/> drives its oar (tracked controller in the boat, or script).</summary>
        public bool IsHeld(Hand hand) => tracked[(int)hand];

        /// <summary>
        /// Distance between the handle and where the hand wants it on the handle's sphere, m, as the last physics step
        /// left it (02-gameplay.md: ≤ 30 mm normal rowing, ≤ 60 mm hard).
        /// </summary>
        public float Separation(Hand hand) => separation[(int)hand];

        /// <summary>Distance between the tracked hand itself and the handle, m (a hand off the sphere or past a limit).</summary>
        public float HandDistance(Hand hand) => handDistance[(int)hand];

        /// <summary>Distance of the oar's pivot from its oarlock pin after the last physics step, m.</summary>
        public float PinDrift(Hand hand) => pinDrift[(int)hand];

        /// <summary>Diagnostic only: the controller is more than 30 mm from its handle, not a second rendered hand.</summary>
        public bool GhostVisible(Hand hand)
        {
            int i = (int)hand;
            return tracked[i] && handDistance[i] > tuning.GhostSeparation;
        }

        /// <summary>Force the hand drive carried in the last simulated step, N.</summary>
        public float HandForce(Hand hand)
        {
            int i = (int)hand;
            return handJoints[i] != null ? handJoints[i].currentForce.magnitude : 0f;
        }

        /// <summary>Sweep and lift the hand drive aims at, rad (<see cref="OarGeometry"/> conventions).</summary>
        public float TargetSweep(Hand hand) => targetSweep[(int)hand];
        public float TargetLift(Hand hand) => targetLift[(int)hand];

        /// <summary>Sweep and lift of the oar itself, from its pose relative to the boat, rad.</summary>
        public void Angles(Hand hand, out float sweep, out float lift)
        {
            int i = (int)hand;
            sweep = 0f;
            lift = 0f;
            Vector3 handle = oarBodies[i].position + oarBodies[i].rotation * new Vector3(0f, geometry[i].Inboard, 0f);
            OarMath.AnglesTo(geometry[i], Quaternion.Inverse(boatBody.rotation) * (handle - boatBody.position), ref sweep, ref lift);
        }

        public void ResetStatistics()
        {
            MaxSeparation = 0f;
            MaxPinDrift = 0f;
        }

        /// <summary>The controllers to read while no script drives the hands (the gateway lives in the persistent scene).</summary>
        public void BindInput(InputGateway gateway)
        {
            input = gateway;
        }

        /// <summary>
        /// Test seam: both hands are at these WORLD positions (left hand → left oar, right hand → right oar). Call
        /// every fixed step; <see cref="StopDriving"/> gives the hands back to the controllers. Gameplay never calls this.
        /// </summary>
        public void DriveHands(Vector3 left, Vector3 right)
        {
            if (!initialized)
            {
                return;
            }
            Quaternion inverse = Quaternion.Inverse(boatBody.rotation);
            handLocal[0] = inverse * (left - boatBody.position);
            handLocal[1] = inverse * (right - boatBody.position);
            tracked[0] = OarMath.IsFinite(handLocal[0]);
            tracked[1] = OarMath.IsFinite(handLocal[1]);
            scripted = true;
        }

        /// <summary>End scripted driving: the controllers take over.</summary>
        public void StopDriving()
        {
            scripted = false;
            tracked[0] = false;
            tracked[1] = false;
            hold[0] = false;
            hold[1] = false;
        }

        /// <summary>
        /// Put both oars (moving with the boat) at these angles and aim the hand drives there, so a scripted scenario
        /// starts without a swing.
        /// </summary>
        public void SnapOars(float leftSweep, float leftLift, float rightSweep, float rightLift)
        {
            if (!initialized)
            {
                return;
            }
            Place(0, leftSweep, leftLift);
            Place(1, rightSweep, rightLift);
        }

        /// <summary>Create the oarlock and hand joints and read the seat. Idempotent; called by <c>Awake</c> and by harnesses.</summary>
        public void Initialize()
        {
            if (initialized)
            {
                return;
            }
            if (tuning == null || boat == null || leftOar == null || rightOar == null)
            {
                if (!reportedMissing)
                {
                    reportedMissing = true;
                    Debug.LogError("OarRig needs its OarTuning, BoatBody and both OarBody references: the oars are not held.", this);
                }
                return;
            }
            boat.Initialize();
            boatBody = boat.Body;
            oars[0] = leftOar;
            oars[1] = rightOar;
            if (boatBody == null)
            {
                return;
            }
            // From the transform, not the body: the body's pose lags a transform moved since the last physics step.
            Transform boatTransform = boatBody.transform;
            Vector3 boatPosition = boatTransform.position;
            Quaternion boatRotation = boatTransform.rotation;
            if (seat != null)
            {
                seatOffset = Quaternion.Inverse(boatRotation) * (seat.transform.position - boatPosition);
                seatOffset.y = 0f;
                rigY = seat.RestEyeY;
            }
            else
            {
                rigY = boatPosition.y;
            }
            for (int i = 0; i < 2; i++)
            {
                // One tuning for the rig and its oars: geometry and joints cannot diverge.
                if (oars[i].Tuning != tuning)
                {
                    oars[i].SetTuning(tuning);
                }
                oars[i].Initialize();
                oarBodies[i] = oars[i].Body;
                if (oarBodies[i] == null)
                {
                    return;
                }
                OarGeometry g = tuning.Geometry(i == 0 ? -1f : 1f);
                geometry[i] = g;

                // The joint takes the pose it is made in as its zero: make it with the oar level and athwartships.
                Vector3 pinWorld = boatPosition + boatRotation * g.Pin;
                Quaternion neutral = boatRotation * OarMath.Rotation(g.Side, 0f, 0f);
                oarBodies[i].transform.SetPositionAndRotation(pinWorld, neutral);
                oarBodies[i].position = pinWorld;
                oarBodies[i].rotation = neutral;

                pinJoints[i] = null;
                foreach (ConfigurableJoint existing in boatBody.GetComponents<ConfigurableJoint>())
                {
                    if (existing.connectedBody == oarBodies[i])
                    {
                        pinJoints[i] = existing;
                    }
                }
                if (pinJoints[i] == null)
                {
                    ConfigurableJoint pin = boatBody.gameObject.AddComponent<ConfigurableJoint>();
                    pin.connectedBody = oarBodies[i];
                    pin.autoConfigureConnectedAnchor = false;
                    pin.anchor = g.Pin;
                    pin.connectedAnchor = Vector3.zero;
                    // Joint x (twist, separate low / high limits) = the lift axis; joint y (swing) = the pin (measured:
                    // with this layout PhysX gives the universal joint of an oarlock, the lift axis riding on the oar).
                    pin.axis = g.Side > 0f ? Vector3.forward : Vector3.back;
                    pin.secondaryAxis = Vector3.up;
                    pin.xMotion = ConfigurableJointMotion.Locked;
                    pin.yMotion = ConfigurableJointMotion.Locked;
                    pin.zMotion = ConfigurableJointMotion.Locked;
                    pin.angularXMotion = ConfigurableJointMotion.Limited;
                    pin.angularYMotion = ConfigurableJointMotion.Limited;
                    pin.angularZMotion = ConfigurableJointMotion.Locked;
                    pin.enableCollision = false;
                    pinJoints[i] = pin;
                }
                SoftJointLimit low = default;
                low.limit = tuning.LiftMinDegrees;
                SoftJointLimit high = default;
                high.limit = tuning.LiftMaxDegrees;
                SoftJointLimit swing = default;
                swing.limit = tuning.SweepLimitDegrees;
                pinJoints[i].lowAngularXLimit = low;
                pinJoints[i].highAngularXLimit = high;
                pinJoints[i].angularYLimit = swing;

                handJoints[i] = null;
                foreach (ConfigurableJoint existing in oarBodies[i].GetComponents<ConfigurableJoint>())
                {
                    if (existing.connectedBody == boatBody)
                    {
                        handJoints[i] = existing;
                    }
                }
                if (handJoints[i] == null)
                {
                    ConfigurableJoint hand = oarBodies[i].gameObject.AddComponent<ConfigurableJoint>();
                    hand.connectedBody = boatBody;
                    hand.autoConfigureConnectedAnchor = false;
                    hand.enableCollision = false;
                    handJoints[i] = hand;
                }
                handJoints[i].anchor = new Vector3(0f, g.Inboard, 0f);
                SetHandDrive(i, false);
                tracked[i] = false;
            }
            assistParams = tuning.ToAssistParams();
            initialized = true;
            Place(0, tuning.RestSweep, tuning.RestLift);
            Place(1, tuning.RestSweep, tuning.RestLift);
        }

        // Keep the obstructed blade movable under load. The other hand can still row out of a tight berth.
        private const float BlockedForceScale = .1f;

        private void SetHandDrive(int i, bool blocked)
        {
            yielding[i] = blocked;
            JointDrive drive = default;
            drive.positionSpring = tuning.HandSpring;
            drive.positionDamper = tuning.HandDamper;
            drive.maximumForce = blocked ? tuning.HandMaxForce * BlockedForceScale : tuning.HandMaxForce;
            handJoints[i].xDrive = drive;
            handJoints[i].yDrive = drive;
            handJoints[i].zDrive = drive;
        }

        /// <summary>One physics step: read the hands, measure, move the hand drives' anchors on the boat.</summary>
        public void Step(float dt)
        {
            if (!initialized)
            {
                Initialize();
                if (!initialized)
                {
                    return;
                }
            }
            if (!scripted)
            {
                ReadInput();
            }
            Vector3 boatPosition = boatBody.position;
            Quaternion boatRotation = boatBody.rotation;
            float margin = tuning.LimitMargin;
            bool pairedPush = style == RowingStyle.Realistic;
            for (int i = 0; i < 2; i++)
            {
                Rigidbody oar = oarBodies[i];
                Vector3 oarPosition = oar.position;
                Vector3 handle = oarPosition + oar.rotation * new Vector3(0f, geometry[i].Inboard, 0f);

                // Against what the last physics step aimed at: what that step left unsolved, not how far the hand
                // has moved since.
                pinDrift[i] = (oarPosition - (boatPosition + boatRotation * geometry[i].Pin)).magnitude;
                separation[i] = (handle - (boatPosition + boatRotation * wantedLocal[i])).magnitude;
                if (pinDrift[i] > MaxPinDrift)
                {
                    MaxPinDrift = pinDrift[i];
                }
                if (separation[i] > MaxSeparation)
                {
                    MaxSeparation = separation[i];
                }

                float sweep = targetSweep[i];
                float lift = targetLift[i];
                if (tracked[i] && style == RowingStyle.Easy)
                {
                    // The hand gives the sweep only; the lift follows the way the hand moves (OarAssist).
                    sweep = OarAssist.SweepForHand(geometry[i], handLocal[i], sweep);
                    lift = OarAssist.Step(ref assist[i], geometry[i], geometry[i].Pin.y, sweep, hold[i], dt, assistParams);
                    sweep = Mathf.Clamp(sweep, geometry[i].SweepMin + margin, geometry[i].SweepMax - margin);
                    lift = Mathf.Clamp(lift, geometry[i].LiftMin + margin, geometry[i].LiftMax - margin);
                    wantedLocal[i] = OarMath.HandlePoint(geometry[i], sweep, lift);
                    // The handle follows the hand fore and aft only: that distance says how far the hand is off.
                    handDistance[i] = Mathf.Abs((Quaternion.Inverse(boatRotation) * (handle - boatPosition)).z - handLocal[i].z);
                }
                else if (tracked[i])
                {
                    wantedLocal[i] = OarMath.HandleTarget(geometry[i], handLocal[i], margin, ref sweep, ref lift);
                    handDistance[i] = (boatPosition + boatRotation * handLocal[i] - handle).magnitude;
                }
                else
                {
                    OarAssist.Reset(ref assist[i]);
                    sweep = tuning.RestSweep;
                    lift = tuning.RestLift;
                    wantedLocal[i] = OarMath.HandlePoint(geometry[i], sweep, lift);
                    handDistance[i] = 0f;
                }
                // Keep the drive soft until the handle catches up. A stronger spring here flings the hull on release.
                bool blocked = oars[i].Blocked || (yielding[i] && separation[i] > tuning.GhostSeparation);
                if (blocked != yielding[i]) SetHandDrive(i, blocked);
                pairedPush = pairedPush && tracked[i] && !blocked && oars[i].InWater
                    && sweep - targetSweep[i] > assistParams.DipRate * dt;
                OarMath.MoveTowards(ref targetSweep[i], ref targetLift[i], sweep, lift,
                    tuning.MaxHandleSpeed * dt / geometry[i].Inboard);
                handJoints[i].connectedAnchor = OarMath.HandlePoint(geometry[i], targetSweep[i], targetLift[i]);
            }
            // The same damping resists yaw from a trapped blade without applying thrust.
            StraightAssist = style == RowingStyle.Easy ? OarAssist.StraightFactor(assist[0], assist[1], assistParams) : 0f;
            boat.AssistYawDamping = tuning.StraightAssistDamping * (yielding[0] || yielding[1] ? 1f : StraightAssist);
            bool easy = style == RowingStyle.Easy;
            // Resting the oars after a catch must preserve the same glide as a held recovery.
            bool braking = (oars[0].InWater && assist[0].Rate <= 0f) || (oars[1].InWater && assist[1].Rate <= 0f);
            Vector3 boatVelocity = boatBody.linearVelocity;
            float forward = Vector3.Dot(boatVelocity, boatRotation * Vector3.forward);
            // Restore full hull drag over the last 0.3 m/s of Easy assistance, even between rapid strokes.
            boat.SurgeDragScale = easy && !braking
                ? Mathf.Lerp(tuning.AssistGlideDrag, 1f, Mathf.InverseLerp(tuning.AssistTopSpeed - 0.3f, tuning.AssistTopSpeed, forward))
                : 1f;
            // Realistic keeps manual depth, catch, steering and braking. Help only between launch and fast cruise.
            float pairedGrip = pairedPush
                ? Mathf.InverseLerp(0.45f, 0.85f, forward) * OarAssist.GripAtSpeed(tuning.RealisticWaterGrip, forward, 1.8f, 0.6f)
                : 0f;
            for (int i = 0; i < 2; i++)
            {
                float grip = pairedGrip;
                float scale = 1f;
                if (easy && tracked[i])
                {
                    if (!assist[i].Reverse && assist[i].Rate > 0f)
                    {
                        scale = tuning.AssistBladeScale;
                        grip = forward > 0f ? OarAssist.GripAtSpeed(tuning.AssistWaterGrip, forward, tuning.AssistTopSpeed, tuning.AssistTopSpeedFade) : 0f;
                    }
                    else if (assist[i].Reverse && forward > 0f)
                    {
                        // Brake: the held blade bites harder, so the boat stops soon instead of creeping on.
                        scale = tuning.AssistBrakeScale;
                    }
                    else if (assist[i].Reverse && assist[i].Rate < 0f && forward < 0f)
                    {
                        grip = tuning.AssistReverseGrip;
                        scale = tuning.AssistBladeScale * OarAssist.ReverseLimit(-forward, tuning.AssistReverseSpeed, ReverseFade);
                    }
                }
                oars[i].SetAssist(grip, boatVelocity, scale);
            }
        }

        /// <summary>
        /// Test seam for recorded hands (<see cref="HandRecording"/>): both hands in the RIG frame, as the
        /// <see cref="InputGateway"/> reports them, with their tracked flag and grip / trigger hold. Call every fixed
        /// step; <see cref="StopDriving"/> ends it.
        /// </summary>
        public void DriveHandsRigLocal(Vector3 left, bool leftTracked, bool leftHold, Vector3 right, bool rightTracked, bool rightHold)
        {
            if (!initialized)
            {
                return;
            }
            RigPoseMath.FollowPose(boatBody.position, boatBody.rotation, seatOffset, rigY, out Vector3 rigPosition,
                out Quaternion rigRotation);
            Quaternion inverse = Quaternion.Inverse(boatBody.rotation);
            SetRigLocal(0, left, leftTracked, leftHold, rigPosition, rigRotation, inverse);
            SetRigLocal(1, right, rightTracked, rightHold, rigPosition, rigRotation, inverse);
            scripted = true;
        }

        private void SetRigLocal(int i, Vector3 rigLocal, bool isTracked, bool isHeld, Vector3 rigPosition, Quaternion rigRotation, Quaternion inverse)
        {
            // A pose that is not a finite number (tracking glitch) counts as not tracked: the oar goes to rest.
            tracked[i] = isTracked && OarMath.IsFinite(rigLocal);
            hold[i] = isHeld;
            if (tracked[i])
            {
                handLocal[i] = inverse * (rigPosition + rigRotation * rigLocal - boatBody.position);
            }
        }

        /// <summary>Speed band under the reverse cap over which the reverse pull fades out, m/s.</summary>
        private const float ReverseFade = 0.1f;

        private void ReadInput()
        {
            InputGateway gateway = input;
            if (gateway == null && inputAnchor != null)
            {
                gateway = inputAnchor.Gateway;
            }
            // Player ashore (02-gameplay.md 4b): the hands are not on the oars, which rest blade out of the water.
            if (gateway == null || (seat != null && !seat.Occupied))
            {
                tracked[0] = false;
                tracked[1] = false;
                hold[0] = false;
                hold[1] = false;
                return;
            }
            // The rig root's frame as the physics sees it: seat position, rest eye height, boat yaw.
            RigPoseMath.FollowPose(boatBody.position, boatBody.rotation, seatOffset, rigY, out Vector3 rigPosition,
                out Quaternion rigRotation);
            Quaternion inverse = Quaternion.Inverse(boatBody.rotation);
            for (int i = 0; i < 2; i++)
            {
                HandState state = gateway.GetHand((Hand)i);
                // A tracked hand holds its oar (with gripToHold only while its Grip is held, GripLatch hysteresis); the
                // Trigger is the easy-rowing reverse / brake hold.
                bool holds = state.Tracked && (!gripToHold || state.GripHeld);
                SetRigLocal(i, state.RigLocalPosition, holds, state.Trigger > 0.5f, rigPosition, rigRotation, inverse);
            }
        }

        private void Place(int i, float sweep, float lift)
        {
            OarGeometry g = geometry[i];
            OarMath.Clamp(g, ref sweep, ref lift);
            Transform boatTransform = boatBody.transform;
            Vector3 pinWorld = boatTransform.position + boatTransform.rotation * g.Pin;
            Quaternion rotation = boatTransform.rotation * OarMath.Rotation(g.Side, sweep, lift);
            Rigidbody oar = oarBodies[i];
            oar.transform.SetPositionAndRotation(pinWorld, rotation);
            oar.position = pinWorld;
            oar.rotation = rotation;
            oar.linearVelocity = boatBody.GetPointVelocity(pinWorld);
            oar.angularVelocity = boatBody.angularVelocity;
            targetSweep[i] = sweep;
            targetLift[i] = lift;
            wantedLocal[i] = OarMath.HandlePoint(g, sweep, lift);
            handJoints[i].connectedAnchor = wantedLocal[i];
            separation[i] = 0f;
            pinDrift[i] = 0f;
        }

        private void Awake()
        {
            Initialize();
        }

        private void FixedUpdate()
        {
            if (!ManualStepping)
            {
                Step(Time.fixedDeltaTime);
            }
        }

        private void LateUpdate()
        {
            ApplyHandVisuals();
        }

        /// <summary>
        /// Bind each held wrist to its own interpolated physical oar. Contents of the hand state,
        /// hand drive, collision joints, and surface feedback are unchanged.
        /// </summary>
        public void ApplyHandVisuals()
        {
            InputGateway gateway = input != null ? input : (inputAnchor != null ? inputAnchor.Gateway : null);
            if (gateway == null)
            {
                return;
            }
            for (int i = 0; i < 2; i++)
            {
                OarBody oar = oars[i];
                bool holds = tracked[i] && oar != null && boatBody != null && (seat == null || seat.Occupied);
                Hand hand = (Hand)i;
                if (holds)
                {
                    Transform t = oar.transform; // the visible interpolated oar, not a stale rigidbody pose
                    Vector3 hullForward = boatBody.transform.forward;
                    HandState state = gateway.GetHand(hand);
                    Vector3 hint = !scripted && state.Tracked ? state.Rotation * Vector3.forward : hullForward;
                    Quaternion orientation = GripRotation(hand,t.up,hullForward,hint);
                    gateway.SetOarGrip(hand,new Pose(t.TransformPoint(0f,geometry[i].Inboard,0f),orientation));
                    visualGrip[i] = true;
                }
                else if (visualGrip[i])
                {
                    gateway.ClearOarGrip(hand);
                    visualGrip[i] = false;
                }
            }
        }

        /// <summary>Make the local finger span X parallel to the cylinder so each palm actually closes around it.</summary>
        public static Quaternion GripRotation(Hand hand, Vector3 towardsGrip, Vector3 hullForward, Vector3 userForward)
        {
            Vector3 across = (hand == Hand.Right ? -towardsGrip : towardsGrip).normalized;
            Vector3 forward = Vector3.ProjectOnPlane(hullForward,across);
            if (forward.sqrMagnitude < .01f)
            {
                forward = Vector3.Cross(across,Vector3.up);
            }
            forward.Normalize();
            Vector3 intent = Vector3.ProjectOnPlane(userForward,across);
            if (intent.sqrMagnitude > .13f)
            {
                float wristRoll = Mathf.Clamp(Vector3.SignedAngle(forward,intent,across),-19f,19f);
                forward = Quaternion.AngleAxis(wristRoll,across)*forward;
            }
            return Quaternion.LookRotation(forward,Vector3.Cross(forward,across));
        }

        private void OnDisable()
        {
            InputGateway gateway = input != null ? input : (inputAnchor != null ? inputAnchor.Gateway : null);
            for (int i = 0; i < 2; i++)
            {
                if (gateway != null && visualGrip[i])
                {
                    gateway.ClearOarGrip((Hand)i);
                }
                visualGrip[i] = false;
            }
        }
    }
}
