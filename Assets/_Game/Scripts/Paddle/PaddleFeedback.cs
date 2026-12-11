using MyVrGame.Controls;
using MyVrGame.Water;
using Unity.Profiling;
using UnityEngine;

namespace MyVrGame.Paddle
{
    /// <summary>
    /// Paddle–water feedback (02-gameplay.md "Feedback matrix"): ring ripples + splash + plunk + haptic bite at entry,
    /// drag haptic + swirl ripples + water rush while pulling, drips (particles + sound) + a light tick at exit.
    /// Runs in FixedUpdate right after <see cref="PaddleBody"/> (order 50 &gt; 0) and starts everything in the physics
    /// step that saw the crossing: haptics go out in this frame's InputGateway LateUpdate, the sound in this frame's
    /// audio update and the ripple in this frame's render — ≤ 2 frames (28 ms). Logic: <see cref="PaddleFeedbackLogic"/>.
    /// Haptics only to the hands that hold the paddle. No allocation per frame.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public sealed class PaddleFeedback : MonoBehaviour
    {
        private static readonly ProfilerMarker Marker = new ProfilerMarker("Paddle.Feedback");

        [SerializeField] private PaddleBody paddle;
        [SerializeField] private PaddleGrip grip;
        [SerializeField] private RippleAnchor rippleAnchor;
        [SerializeField] private HapticRequestEventChannel hapticRequested;
        [Tooltip("Splash at entry and drips at exit (world-space particles, ≤ 200 live in the tier budget).")]
        [SerializeField] private ParticleSystem splash;
        [SerializeField] private ParticleSystem drips;
        [SerializeField] private AudioSource oneShots;
        [SerializeField] private AudioSource rush;
        [SerializeField] private AudioClip[] plunks = new AudioClip[0];
        [SerializeField] private AudioClip drip;
        [SerializeField] private PaddleFeedbackSettings settings = new PaddleFeedbackSettings();
        [Tooltip("Ring ripple: start radius (m), growth (m/s), life (s; 04-art-direction.md: fades in 1.5 s).")]
        [SerializeField] private float rippleRadius = 0.15f;
        [SerializeField] private float rippleGrowth = 0.45f;
        [SerializeField] private float rippleLife = 1.5f;
        [Tooltip("Seconds for the rush loop volume to follow the blade force (no clicks).")]
        [SerializeField] private float rushSmoothing = 0.08f;

        private PaddleFeedbackLogic logic;
        private float rushTarget;

        /// <summary>Frame of the last blade entry seen / last feedback started for it (latency evidence).</summary>
        public int LastEntryFrame { get; private set; } = -1;
        public int LastEntryHapticFrame { get; private set; } = -1;
        public int LastEntrySoundFrame { get; private set; } = -1;
        public int LastEntryRippleFrame { get; private set; } = -1;
        public int EntryCount { get; private set; }

        public PaddleFeedbackSettings Settings => settings;

        private void Awake()
        {
            logic = new PaddleFeedbackLogic(settings);
        }

        private void OnDisable()
        {
            if (logic != null)
            {
                logic.Reset();
            }
            rushTarget = 0f;
            if (rush != null)
            {
                rush.volume = 0f;
            }
        }

        private void FixedUpdate()
        {
            if (paddle == null || paddle.Body == null)
            {
                return;
            }
            Rigidbody body = paddle.Body;
            Vector3 center = body.position + body.rotation * paddle.BladeCenterLocal;
            Vector3 velocity = body.GetPointVelocity(center);
            WaterQuery water = paddle.Water;
            if (water != null)
            {
                water.Sample(center.x, center.z, WaterTime.Wrap(Time.fixedTimeAsDouble), out WaterPoint w);
                velocity -= w.Velocity;
            }
            var blade = new BladeFrame
            {
                InWater = paddle.InWater,
                RelativeSpeed = velocity.magnitude,
                Force = paddle.BladeForce.magnitude,
            };
            Apply(blade, Time.fixedDeltaTime, center, body.position);
        }

        /// <summary>
        /// One feedback step for <paramref name="blade"/> (FixedUpdate; public as a test seam). <paramref name="center"/>
        /// is the blade centre, <paramref name="tip"/> its lower end (drips fall from there).
        /// </summary>
        /// The tip is <c>PaddleBody.Body.position</c>: the blade runs from local y = 0 (its free end) up to the shaft.
        public void Apply(in BladeFrame blade, float dt, Vector3 center, Vector3 tip)
        {
            if (logic == null)
            {
                logic = new PaddleFeedbackLogic(settings);
            }
            using (Marker.Auto())
            {
                logic.Step(blade, dt, out FeedbackFrame f);
                int frame = Time.frameCount;
                if (f.Entered)
                {
                    LastEntryFrame = frame;
                    EntryCount++;
                }
                if (f.HapticAmplitude > 0f && hapticRequested != null)
                {
                    SendHaptic(Hand.Left, f);
                    SendHaptic(Hand.Right, f);
                    if (f.Entered)
                    {
                        LastEntryHapticFrame = frame;
                    }
                }
                if (f.Ripples > 0 && rippleAnchor != null)
                {
                    bool spawned = false;
                    for (int i = 0; i < f.Ripples; i++)
                    {
                        // The second entry ring starts smaller and slower: a double ring reads as a splash.
                        float k = i == 0 ? 1f : 0.55f;
                        spawned |= rippleAnchor.TrySpawn(center, rippleRadius * k, rippleGrowth * k, rippleLife, f.RippleStrength);
                    }
                    if (f.Entered && spawned)
                    {
                        LastEntryRippleFrame = frame;
                    }
                }
                if (f.SplashParticles > 0 && splash != null)
                {
                    Emit(splash, center, f.SplashParticles);
                }
                if (f.DripParticles > 0 && drips != null)
                {
                    Emit(drips, tip, f.DripParticles);
                }
                if (oneShots != null)
                {
                    if (f.PlunkVariant >= 0 && f.PlunkVariant < plunks.Length && plunks[f.PlunkVariant] != null)
                    {
                        oneShots.transform.position = center;
                        oneShots.PlayOneShot(plunks[f.PlunkVariant], f.PlunkVolume);
                        LastEntrySoundFrame = frame;
                    }
                    if (f.DripSound && drip != null)
                    {
                        oneShots.PlayOneShot(drip, 0.35f);
                    }
                }
                rushTarget = f.RushVolume;
            }
        }

        private void Update()
        {
            if (rush == null)
            {
                return;
            }
            float k = rushSmoothing > 0f ? 1f - Mathf.Exp(-Time.deltaTime / rushSmoothing) : 1f;
            rush.volume = Mathf.Lerp(rush.volume, rushTarget, k);
            if (paddle != null && paddle.Body != null)
            {
                rush.transform.position = paddle.Body.position + paddle.Body.rotation * paddle.BladeCenterLocal;
            }
        }

        private void SendHaptic(Hand hand, in FeedbackFrame f)
        {
            if (grip != null && !grip.IsHeld(hand))
            {
                return;
            }
            hapticRequested.Raise(new HapticRequest(hand, f.HapticAmplitude, f.HapticSeconds));
        }

        private static void Emit(ParticleSystem system, Vector3 position, int count)
        {
            var p = new ParticleSystem.EmitParams { position = position, applyShapeToPosition = true };
            system.Emit(p, count);
        }
    }
}
