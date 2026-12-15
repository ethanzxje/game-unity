using MyVrGame.Boat;
using MyVrGame.Controls;
using MyVrGame.Core.Events;
using MyVrGame.Core.Settings;
using UnityEngine;

namespace MyVrGame.Shore
{
    /// <summary>
    /// The player's body on foot (02-gameplay.md 4b, 07-comfort.md): a CharacterController moved by the left stick,
    /// head-relative (or the heading at the push, <see cref="WalkDirection"/>), one fixed speed reached in a few frames
    /// (<see cref="WalkMath"/>), slower on steep slopes so the vertical speed stays capped, never off a ledge
    /// (<see cref="LedgeGuard"/>), no turning.
    /// Lives in the persistent scene, inactive while seated; <see cref="RigFollower"/> copies it while on foot.
    /// Raises the motion share (speed / full speed) for the comfort vignette when it changes.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class WalkBody : MonoBehaviour
    {
        [SerializeField] private InputGatewayAnchor inputAnchor;
        [Tooltip("The tracked head (CenterEyeAnchor): the stick's forward is where it looks.")]
        [SerializeField] private Transform head;
        [Tooltip("Speed / full walk speed, 0..1, for the comfort vignette.")]
        [SerializeField] private FloatEventChannel motionChanged;
        [SerializeField] private WalkParams walk = WalkParams.Default;
        [Tooltip("Off (user 2026-12-12): the left stick never walks; the body only stands where the game puts it.")]
        [SerializeField] private bool stickWalking;
        [Tooltip("Heading the stick walks along (GameSettings.walkDirection, applied by WalkSettingsApplier).")]
        [SerializeField] private WalkDirection direction = WalkDirection.Look;
        [Tooltip("Largest drop the body steps down (m); a bigger drop is a ledge (02-gameplay.md 4b).")]
        [SerializeField] private float maxDrop = LedgeGuard.MaxDrop;
        [Tooltip("Layers that count as ground and walls.")]
        [SerializeField] private LayerMask groundMask = ~0;

        private const float Gravity = 9.81f;
        private const float GroundedPush = 2f; // m/s down while grounded: keeps contact walking down the ramp
        private const float MaxFallSpeed = 10f;
        private const float ProbeAhead = 0.1f; // m beyond the move, so the capsule does not hang over the edge
        private const float ProbeUp = 0.5f;
        private const float SlopeProbeAhead = 0.3f; // m: the capsule (radius 0.25) meets a ramp about this far ahead

        private CharacterController controller;
        private Vector3 velocity;
        private float verticalSpeed;
        private float lastShare = -1f;
        private bool active;
        private bool walking;
        private float heading;
        private Vector2 stickDirection;

        /// <summary>True while the player is on foot.</summary>
        public bool Active => active;

        /// <summary>
        /// While true the body stands still (no walking, no gravity): the lamp room is hidden during the memory overlay,
        /// so there would be no floor. Set by the shore controller from the chapter state.
        /// </summary>
        public bool Frozen { get; set; }

        /// <summary>Horizontal speed (m/s).</summary>
        public float Speed => new Vector2(velocity.x, velocity.z).magnitude;

        /// <summary>Highest horizontal speed since <see cref="ResetStatistics"/> (tests).</summary>
        public float MaxSpeedSeen { get; private set; }

        /// <summary>Highest horizontal acceleration since <see cref="ResetStatistics"/> (tests).</summary>
        public float MaxAccelerationSeen { get; private set; }

        /// <summary>Number of moves the ledge guard cut since <see cref="ResetStatistics"/> (tests).</summary>
        public int LedgeStops { get; private set; }

        /// <summary>Walking numbers.</summary>
        public WalkParams Params => walk;

        /// <summary>
        /// Whether the left stick walks (07-comfort.md: off, user 2026-12-12 "no walking anywhere"; the walking code stays
        /// for a later opt-in).
        /// </summary>
        public bool StickWalking
        {
            get => stickWalking;
            set => stickWalking = value;
        }

        /// <summary>True while the stick holds the body walking (threshold with hysteresis).</summary>
        public bool Walking => walking;

        /// <summary>Heading the stick walks along (settings).</summary>
        public WalkDirection Direction
        {
            get => direction;
            set => direction = value;
        }

        public void ResetStatistics()
        {
            MaxSpeedSeen = 0f;
            MaxAccelerationSeen = 0f;
            LedgeStops = 0;
        }

        /// <summary>Stand at <paramref name="feet"/> facing <paramref name="yaw"/> (degrees) and start walking. Behind a fade.</summary>
        public void Activate(Vector3 feet, float yaw)
        {
            EnsureController();
            controller.enabled = false; // a disabled controller lets the transform be placed directly
            // A resting controller hovers one skin width over the ground: start there, so the first frame does not
            // lift the view by it.
            transform.SetPositionAndRotation(feet + new Vector3(0f, controller.skinWidth, 0f), Quaternion.Euler(0f, yaw, 0f));
            controller.enabled = true;
            velocity = Vector3.zero;
            verticalSpeed = 0f;
            walking = false;
            heading = yaw;
            stickDirection = Vector2.zero;
            active = true;
            RaiseShare(0f);
        }

        /// <summary>Stop walking (back in the boat). Behind a fade.</summary>
        public void Deactivate()
        {
            EnsureController();
            active = false;
            walking = false;
            velocity = Vector3.zero;
            verticalSpeed = 0f;
            Frozen = false;
            controller.enabled = false;
            RaiseShare(0f);
        }

        /// <summary>
        /// One walking step with this stick and head yaw (the bridge reads them from the gateway; tests may call it
        /// directly with a fixed dt).
        /// </summary>
        public void Step(Vector2 stick, float headYaw, float dt)
        {
            if (!active || dt <= 0f)
            {
                return;
            }
            if (!controller.enabled)
            {
                // Something else holds the body (its controller switched off, e.g. while a view is posed for an XR
                // capture): Move on an inactive controller only logs an error, so the step is skipped (2026-12-14).
                return;
            }
            if (Frozen)
            {
                velocity = Vector3.zero;
                walking = false;
                RaiseShare(0f);
                return;
            }
            if (!stickWalking)
            {
                stick = Vector2.zero;
            }
            bool wasWalking = walking;
            walking = WalkMath.IsWalking(stick, wasWalking, walk);
            if (walking && !wasWalking)
            {
                heading = headYaw; // LookAtStart walks along the heading of the push
                stickDirection = Vector2.zero;
            }
            stickDirection = walking ? WalkMath.WalkStickDirection(stick, stickDirection, walk) : Vector2.zero;
            float yaw = direction == WalkDirection.LookAtStart ? heading : headYaw;
            Vector3 desired = WalkMath.DesiredVelocity(stickDirection, yaw, walking, walk);
            desired = CapOnSlope(desired);
            Vector3 next = WalkMath.StepVelocity(velocity, desired, walk.Acceleration, dt);
            MaxAccelerationSeen = Mathf.Max(MaxAccelerationSeen, (next - velocity).magnitude / dt);
            velocity = next;

            verticalSpeed = controller.isGrounded ? -GroundedPush : Mathf.Max(-MaxFallSpeed, verticalSpeed - Gravity * dt);
            Vector3 move = new Vector3(velocity.x * dt, verticalSpeed * dt, velocity.z * dt);
            if (move.x != 0f || move.z != 0f)
            {
                Vector3 feet = transform.position;
                bool full = HasGround(feet, new Vector3(move.x, 0f, move.z));
                if (!full)
                {
                    bool xOk = move.x != 0f && HasGround(feet, new Vector3(move.x, 0f, 0f));
                    bool zOk = move.z != 0f && HasGround(feet, new Vector3(0f, 0f, move.z));
                    move = LedgeGuard.Filter(move, false, xOk, zOk);
                    // The blocked part of the speed is dropped, so the body does not push on at the edge.
                    velocity = new Vector3(xOk ? velocity.x : 0f, 0f, zOk ? velocity.z : 0f);
                    LedgeStops++;
                }
            }
            controller.Move(move);
            MaxSpeedSeen = Mathf.Max(MaxSpeedSeen, Speed);
            // Full vignette whenever the stick holds the body walking (also slowed on a ramp or at a wall); after the
            // release it fades with the speed over the brief stop.
            float minWalk = walk.MinWalkSpeed;
            RaiseShare(walking ? 1f : (minWalk > 0f ? Mathf.Clamp01(Speed / minWalk) : 0f));
        }

        /// <summary>
        /// Slows the desired velocity on a ramp so the vertical speed stays ≤ <see cref="WalkParams.MaxVerticalSpeed"/>
        /// (07-comfort.md): the ground under the feet and just ahead, whichever is steeper along the way.
        /// </summary>
        private Vector3 CapOnSlope(Vector3 desired)
        {
            float speed = desired.magnitude;
            if (speed < 1e-4f)
            {
                return desired;
            }
            Vector3 dir = desired / speed;
            Vector3 feet = transform.position;
            float cap = Mathf.Min(SlopeCapAt(feet, dir), SlopeCapAt(feet + dir * SlopeProbeAhead, dir));
            return speed > cap ? dir * cap : desired;
        }

        private float SlopeCapAt(Vector3 point, Vector3 dir)
        {
            Vector3 origin = point + Vector3.up * ProbeUp;
            if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, ProbeUp + maxDrop + 0.05f, groundMask,
                    QueryTriggerInteraction.Ignore))
            {
                return float.PositiveInfinity;
            }
            return WalkMath.SlopeSpeedCap(hit.normal, dir, walk.MaxVerticalSpeed);
        }

        private bool HasGround(Vector3 feet, Vector3 horizontalMove)
        {
            Vector3 dir = horizontalMove.normalized;
            Vector3 probe = feet + horizontalMove + dir * ProbeAhead;
            Vector3 origin = probe + Vector3.up * ProbeUp;
            bool hit = Physics.Raycast(origin, Vector3.down, out RaycastHit info, ProbeUp + maxDrop + 0.05f, groundMask,
                QueryTriggerInteraction.Ignore);
            return LedgeGuard.IsGround(feet.y, hit, hit ? info.point.y : 0f, maxDrop);
        }

        private void Awake()
        {
            EnsureController();
            controller.enabled = false;
        }

        private void EnsureController()
        {
            if (controller == null)
            {
                controller = GetComponent<CharacterController>();
            }
        }

        private void Update()
        {
            if (!active)
            {
                return;
            }
            InputGateway gateway = inputAnchor != null ? inputAnchor.Gateway : null;
            Vector2 stick = gateway != null ? gateway.GetHand(Hand.Left).Stick : Vector2.zero;
            float yaw = head != null ? RigPoseMath.Yaw(head.rotation) : transform.eulerAngles.y;
            Step(stick, yaw, Time.deltaTime);
        }

        private void RaiseShare(float share)
        {
            // Small changes are skipped, but reaching rest (0) is always sent so the vignette switches off.
            if (share == lastShare || (share != 0f && Mathf.Abs(share - lastShare) < 0.005f))
            {
                return;
            }
            lastShare = share;
            if (motionChanged != null)
            {
                motionChanged.Raise(share);
            }
        }
    }
}
