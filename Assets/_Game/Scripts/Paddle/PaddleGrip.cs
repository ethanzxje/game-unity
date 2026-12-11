using MyVrGame.Boat;
using MyVrGame.Controls;
using UnityEngine;

namespace MyVrGame.Paddle
{
    /// <summary>
    /// The two hands on the paddle (skill vr-hands, 08-architecture.md). Each gripping hand is a spring-damper joint
    /// between the paddle and the BOAT, anchored on the boat at the hand's tracked pose relative to the seat: the
    /// force a hand puts on the paddle is, by the joint, the opposite force on the boat (closed system — hands
    /// pushing on air cannot move the boat). The paddle's turn about its shaft follows the hands through a clamped PD
    /// torque whose reaction also goes to the boat. Above the ghost separation the ghost hand is due; above the
    /// release separation the hand lets go (07-comfort.md).
    /// Test seam: <see cref="DriveHands"/> (scripted strokes without a headset).
    /// </summary>
    [DefaultExecutionOrder(-10)]
    public sealed class PaddleGrip : MonoBehaviour
    {
        private const float MaxRollAcceleration = 3000f;
        private const float OneHandFrequency = 15f;

        [SerializeField] private PaddleTuning tuning;
        [SerializeField] private PaddleBody paddle;
        [SerializeField] private BoatBody boat;
        [SerializeField] private BoatSeat seat;
        [Tooltip("Where the paddle rests when no hand holds it (child of the boat).")]
        [SerializeField] private Transform holder;

        private readonly ConfigurableJoint[] joints = new ConfigurableJoint[2];
        private readonly bool[] held = new bool[2];
        private readonly bool[] wantHeld = new bool[2];
        private readonly Vector3[] targetLocalPosition = new Vector3[2];
        private readonly Quaternion[] targetLocalRotation = { Quaternion.identity, Quaternion.identity };
        private readonly Vector3[] anchorLocal = new Vector3[2];
        private readonly Quaternion[] gripRotation = { Quaternion.identity, Quaternion.identity };
        private readonly float[] separation = new float[2];
        private InputGateway input;
        private Rigidbody paddleBody;
        private Rigidbody boatBody;
        private Vector3 seatOffset;
        private float rigY;
        private Vector3 holderLocalPosition;
        private Quaternion holderLocalRotation = Quaternion.identity;
        private bool scripted;
        private bool inHolder;
        private readonly bool[] justGrabbed = new bool[2];
        [System.NonSerialized] private bool initialized;

        /// <summary>See <see cref="BoatBody.ManualStepping"/>.</summary>
        public bool ManualStepping { get; set; }

        /// <summary>Hands that let go because the separation passed the release limit (02-gameplay.md: 0 on the hard route).</summary>
        public int InvoluntaryReleases { get; private set; }

        /// <summary>Largest hand separation seen since the last <see cref="ResetStatistics"/>, m.</summary>
        public float MaxSeparation { get; private set; }

        /// <summary>Angle between the paddle's turn about its shaft and what the hands ask for, rad (last step).</summary>
        public float LastRollError { get; private set; }

        public bool IsHeld(Hand hand) => held[(int)hand];

        /// <summary>Distance between the tracked hand and its grip point on the paddle, m.</summary>
        public float Separation(Hand hand) => separation[(int)hand];

        /// <summary>True when the ghost hand should be shown for <paramref name="hand"/> (separation over 30 mm).</summary>
        public bool GhostVisible(Hand hand)
        {
            int i = (int)hand;
            return held[i] && separation[i] > tuning.GhostSeparation;
        }

        /// <summary>Force the hand joint carried in the last simulated step, N (haptics: bite and drag).</summary>
        public float HandForce(Hand hand)
        {
            int i = (int)hand;
            return held[i] && joints[i] != null ? joints[i].currentForce.magnitude : 0f;
        }

        public void ResetStatistics()
        {
            InvoluntaryReleases = 0;
            MaxSeparation = 0f;
        }

        /// <summary>The controllers to read while no script drives the hands (the gateway lives in the persistent scene).</summary>
        public void BindInput(InputGateway gateway)
        {
            input = gateway;
        }

        /// <summary>
        /// Test seam: both hands grip the shaft and are driven to these WORLD poses (a hand's rotation = the paddle
        /// rotation it asks for). Call every fixed step; <see cref="StopDriving"/> gives the hands back to the
        /// controllers. Gameplay never calls this.
        /// </summary>
        public void DriveHands(Pose leftPose, Pose rightPose)
        {
            if (!initialized)
            {
                return;
            }
            RigFrame(out Vector3 rigPosition, out Quaternion rigRotation);
            Quaternion inverse = Quaternion.Inverse(rigRotation);
            SetTarget(0, inverse * (leftPose.position - rigPosition), inverse * leftPose.rotation, true);
            SetTarget(1, inverse * (rightPose.position - rigPosition), inverse * rightPose.rotation, true);
            scripted = true;
        }

        /// <summary>End scripted driving: both hands let go; the controllers take over.</summary>
        public void StopDriving()
        {
            scripted = false;
            wantHeld[0] = false;
            wantHeld[1] = false;
        }

        /// <summary>
        /// Put the paddle (at rest relative to the boat) where two scripted hands would hold it, so a scenario starts
        /// without a snap: the upper hand on the top grip.
        /// </summary>
        public void SnapPaddleToHands(Pose leftPose, Pose rightPose)
        {
            if (!initialized)
            {
                return;
            }
            Quaternion rotation = leftPose.rotation;
            Vector3 up = rotation * Vector3.up;
            Vector3 top = Vector3.Dot(leftPose.position - rightPose.position, up) >= 0f ? leftPose.position : rightPose.position;
            ReleaseAll();
            paddleBody.position = top - up * TopGripY;
            paddleBody.rotation = rotation;
            paddleBody.linearVelocity = boatBody.linearVelocity;
            paddleBody.angularVelocity = Vector3.zero;
        }

        /// <summary>Shaft coordinate of the top grip, m from the blade tip.</summary>
        public float TopGripY => tuning.Length - 0.03f;

        /// <summary>Create the hand joints and read the seat. Idempotent; called by <c>Awake</c> and by harnesses.</summary>
        public void Initialize()
        {
            if (initialized || tuning == null || paddle == null || boat == null)
            {
                return;
            }
            paddle.Initialize();
            boat.Initialize();
            paddleBody = paddle.Body;
            boatBody = boat.Body;
            if (paddleBody == null || boatBody == null)
            {
                return;
            }
            // From the transform, not the body: the body's pose lags a transform moved since the last physics step.
            Vector3 boatPosition = boatBody.transform.position;
            Quaternion boatInverse = Quaternion.Inverse(boatBody.transform.rotation);
            if (seat != null)
            {
                seatOffset = boatInverse * (seat.transform.position - boatPosition);
                seatOffset.y = 0f;
                rigY = seat.RestEyeY;
            }
            else
            {
                rigY = boatPosition.y;
            }
            if (holder != null)
            {
                holderLocalPosition = boatInverse * (holder.position - boatPosition);
                holderLocalRotation = boatInverse * holder.rotation;
            }
            int found = 0;
            foreach (ConfigurableJoint existing in paddle.GetComponents<ConfigurableJoint>())
            {
                if (existing.connectedBody == boatBody && found < 2)
                {
                    joints[found++] = existing;
                }
            }
            inHolder = false;
            paddle.Stowed = false;
            for (int i = 0; i < 2; i++)
            {
                held[i] = false;
                if (joints[i] == null)
                {
                    ConfigurableJoint j = paddle.gameObject.AddComponent<ConfigurableJoint>();
                    j.connectedBody = boatBody;
                    j.autoConfigureConnectedAnchor = false;
                    j.enableCollision = false;
                    joints[i] = j;
                }
                SetJointDrive(joints[i], false);
            }
            initialized = true;
        }

        /// <summary>One physics step: move the hand anchors on the boat, check separation, drive the shaft roll.</summary>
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
            RigFrame(out Vector3 rigPosition, out Quaternion rigRotation);
            Vector3 boatPosition = boatBody.position;
            Quaternion boatRotation = boatBody.rotation;
            Quaternion boatInverse = Quaternion.Inverse(boatRotation);
            Vector3 paddlePosition = paddleBody.position;
            Quaternion paddleRotation = paddleBody.rotation;
            Quaternion paddleInverse = Quaternion.Inverse(paddleRotation);

            int heldCount = 0;
            Vector3 desiredNormal = Vector3.zero;
            Quaternion desiredRotation = paddleRotation;
            for (int i = 0; i < 2; i++)
            {
                Vector3 handPosition = rigPosition + rigRotation * targetLocalPosition[i];
                Quaternion handRotation = rigRotation * targetLocalRotation[i];
                if (wantHeld[i] && !held[i])
                {
                    Vector3 local = paddleInverse * (handPosition - paddlePosition);
                    float y = PaddleGripMath.ShaftCoordinate(local, tuning.GripMinY, TopGripY);
                    Vector3 onShaft = paddlePosition + paddleRotation * new Vector3(0f, y, 0f);
                    if (scripted || (onShaft - handPosition).magnitude <= tuning.GrabRadius)
                    {
                        if (inHolder)
                        {
                            // Leave the holder: its two clamps let go, the hand's joint takes over.
                            inHolder = false;
                            paddle.Stowed = false;
                            SetJointDrive(joints[0], false);
                            SetJointDrive(joints[1], false);
                        }
                        held[i] = true;
                        justGrabbed[i] = true;
                        anchorLocal[i] = new Vector3(0f, y, 0f);
                        gripRotation[i] = Quaternion.Inverse(handRotation) * paddleRotation;
                        joints[i].anchor = anchorLocal[i];
                        SetJointDrive(joints[i], true);
                    }
                }
                else if (!wantHeld[i] && held[i])
                {
                    Release(i);
                }

                if (!held[i])
                {
                    separation[i] = 0f;
                    continue;
                }
                // Against the target the last physics step aimed at: what that step left unsolved (what the player
                // sees between hand and paddle), not the distance the hand has moved since.
                Vector3 grip = paddlePosition + paddleRotation * anchorLocal[i];
                Vector3 solvedTarget = justGrabbed[i] ? handPosition : boatPosition + boatRotation * joints[i].connectedAnchor;
                justGrabbed[i] = false;
                separation[i] = (grip - solvedTarget).magnitude;
                if (separation[i] > MaxSeparation)
                {
                    MaxSeparation = separation[i];
                }
                if (PaddleGripMath.Evaluate(separation[i], tuning.GhostSeparation, tuning.ReleaseSeparation) == GripSeparation.Release)
                {
                    Release(i);
                    InvoluntaryReleases++;
                    continue;
                }
                joints[i].connectedAnchor = boatInverse * (handPosition - boatPosition);
                desiredRotation = handRotation * gripRotation[i];
                desiredNormal += desiredRotation * Vector3.forward;
                heldCount++;
            }

            if (heldCount == 0)
            {
                // Nobody holds it: the paddle rests in its holder on the boat. The two joints act as the holder's
                // clamps (the paddle stays a dynamic body; a kinematic one would drop its blade joints to the world).
                Quaternion holderRotation = boatRotation * holderLocalRotation;
                for (int i = 0; i < 2; i++)
                {
                    Vector3 onShaft = new Vector3(0f, i == 0 ? TopGripY - 0.1f : tuning.GripMinY + 0.1f, 0f);
                    if (!inHolder)
                    {
                        joints[i].anchor = onShaft;
                        joints[i].connectedAnchor = holderLocalPosition + holderLocalRotation * onShaft;
                        SetJointDrive(joints[i], true);
                    }
                }
                if (!inHolder)
                {
                    // Straight into the holder (no flight back): the clamps then only keep it there.
                    Vector3 holderPosition = boatPosition + boatRotation * holderLocalPosition;
                    paddleBody.position = holderPosition;
                    paddleBody.rotation = holderRotation;
                    paddleBody.linearVelocity = boatBody.GetPointVelocity(holderPosition);
                    paddleBody.angularVelocity = boatBody.angularVelocity;
                }
                inHolder = true;
                paddle.Stowed = true;
                desiredNormal = holderRotation * Vector3.forward;
                heldCount = 2;
            }

            Vector3 relativeSpin = paddleBody.angularVelocity - boatBody.angularVelocity;
            Vector3 torque;
            if (heldCount == 2)
            {
                // Two grip points fix everything but the turn about the shaft: the hands' rotation sets that.
                Vector3 axis = paddleRotation * Vector3.up;
                float error = PaddleGripMath.SignedAngleAbout(axis, paddleRotation * Vector3.forward, desiredNormal);
                LastRollError = error;
                torque = axis * PaddleGripMath.ImplicitPdTorque(error, Vector3.Dot(relativeSpin, axis), tuning.Inertia.y,
                    tuning.RollFrequency, tuning.RollDampingRatio, dt, tuning.RollMaxTorque);
            }
            else
            {
                // One hand: hold the whole orientation softly.
                Vector3 error = PaddleGripMath.RotationError(paddleRotation, desiredRotation);
                Vector3 acceleration = error * (OneHandFrequency * OneHandFrequency) - relativeSpin * (2f * OneHandFrequency);
                torque = Vector3.ClampMagnitude(acceleration, MaxRollAcceleration) * tuning.Inertia.x;
            }
            paddleBody.AddTorque(torque);
            boatBody.AddTorque(-torque);
        }

        private void ReadInput()
        {
            if (input == null)
            {
                wantHeld[0] = false;
                wantHeld[1] = false;
                return;
            }
            HandState left = input.GetHand(Hand.Left);
            HandState right = input.GetHand(Hand.Right);
            SetTarget(0, left.RigLocalPosition, left.RigLocalRotation, left.GripHeld && left.Tracked);
            SetTarget(1, right.RigLocalPosition, right.RigLocalRotation, right.GripHeld && right.Tracked);
        }

        private void SetTarget(int i, Vector3 localPosition, Quaternion localRotation, bool grip)
        {
            targetLocalPosition[i] = localPosition;
            targetLocalRotation[i] = localRotation;
            wantHeld[i] = grip;
        }

        /// <summary>The rig root's frame as the physics sees it: seat position, rest eye height, boat yaw (RigPoseMath.FollowPose).</summary>
        private void RigFrame(out Vector3 position, out Quaternion rotation)
        {
            RigPoseMath.FollowPose(boatBody.position, boatBody.rotation, seatOffset, rigY, out position, out rotation);
        }

        private void Release(int i)
        {
            held[i] = false;
            separation[i] = 0f;
            SetJointDrive(joints[i], false);
        }

        private void ReleaseAll()
        {
            Release(0);
            Release(1);
        }

        private void SetJointDrive(ConfigurableJoint joint, bool on)
        {
            JointDrive d = default;
            if (on)
            {
                d.positionSpring = tuning.HandSpring;
                d.positionDamper = tuning.HandDamper;
                d.maximumForce = tuning.HandMaxForce;
            }
            joint.xDrive = d;
            joint.yDrive = d;
            joint.zDrive = d;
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
    }
}
