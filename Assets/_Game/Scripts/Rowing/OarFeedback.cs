using MyVrGame.Controls;
using MyVrGame.Core.Audio;
using MyVrGame.Water;
using Unity.Profiling;
using UnityEngine;

namespace MyVrGame.Rowing
{
    /// <summary>
    /// Oar–water feedback of ONE blade (02-gameplay.md "Feedback matrix"): ring ripples + splash + plunk + haptic bite at entry,
    /// drag haptic + swirl ripples + water rush while pulling, drips (particles + sound) + a light tick at exit.
    /// Runs in FixedUpdate right after <see cref="OarBody"/> (order 50 &gt; 0) and starts everything in the physics
    /// step that saw the crossing: haptics go out in this frame's InputGateway LateUpdate, the sound in this frame's
    /// audio update and the ripple in this frame's render — ≤ 2 frames (28 ms). Logic: <see cref="BladeFeedbackLogic"/>.
    /// One component per oar; the haptic goes to the hand of that oar only, while it holds it. No allocation per frame.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public sealed class OarFeedback : MonoBehaviour
    {
        private static readonly ProfilerMarker Marker = new ProfilerMarker("Oar.Feedback");

        [SerializeField] private OarBody oar;
        [SerializeField] private OarRig rig;
        [SerializeField] private RippleAnchor rippleAnchor;
        [SerializeField] private HapticRequestEventChannel hapticRequested;
        [Tooltip("Splash at entry and drips at exit (world-space particles, ≤ 200 live in the tier budget).")]
        [SerializeField] private ParticleSystem splash;
        [SerializeField] private ParticleSystem drips;
        [SerializeField] private AudioSource oneShots;
        [SerializeField] private AudioSource rush;
        [SerializeField] private AudioClip[] plunks = new AudioClip[0];
        [SerializeField] private AudioClip drip;
        /// <summary>The real oar strokes are ~1.2 s long: a new one waits this long after the last, so quick or
        /// flailing strokes do not stack into a wash (user 2026-12-12: fewer sounds). Haptic and ripple are not gated.</summary>
        [SerializeField] private float plunkGap = 0.35f;
        /// <summary>Scale on the entry sound: the recorded strokes are louder and longer than the old generated plunks.</summary>
        [SerializeField, Range(0f, 1f)] private float plunkGain = 0.65f;
        [SerializeField] private BladeFeedbackSettings settings = new BladeFeedbackSettings();
        [Tooltip("Ring ripple: start radius (m), growth (m/s), life (s; 04-art-direction.md: fades in 1.5 s).")]
        [SerializeField] private float rippleRadius = 0.15f;
        [SerializeField] private float rippleGrowth = 0.45f;
        [SerializeField] private float rippleLife = 1.5f;
        [Tooltip("Seconds for the rush loop volume to follow the blade force (no clicks).")]
        [SerializeField] private float rushSmoothing = 0.08f;

        private BladeFeedbackLogic logic;
        private OneShotSpacer plunkSpacer;
        private float rushTarget;

        /// <summary>Frame of the last blade entry seen / last feedback started for it (latency evidence).</summary>
        public int LastEntryFrame { get; private set; } = -1;
        public int LastEntryHapticFrame { get; private set; } = -1;
        public int LastEntrySoundFrame { get; private set; } = -1;
        public int LastEntryRippleFrame { get; private set; } = -1;
        public int EntryCount { get; private set; }

        public BladeFeedbackSettings Settings => settings;

        private void Awake()
        {
            logic = new BladeFeedbackLogic(settings);
            plunkSpacer = new OneShotSpacer(plunkGap, 1);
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
            if (oar == null || oar.Body == null)
            {
                return;
            }
            Rigidbody body = oar.Body;
            Vector3 center = body.position + body.rotation * oar.BladeCenterLocal;
            Vector3 velocity = body.GetPointVelocity(center);
            WaterQuery water = oar.Water;
            if (water != null)
            {
                water.Sample(center.x, center.z, WaterTime.Wrap(Time.fixedTimeAsDouble), out WaterPoint w);
                velocity -= w.Velocity;
            }
            var blade = new BladeFrame
            {
                InWater = oar.InWater,
                RelativeSpeed = velocity.magnitude,
                Force = oar.BladeForce.magnitude,
            };
            Apply(blade, Time.fixedDeltaTime, center, body.position + body.rotation * oar.BladeTipLocal);
        }

        /// <summary>
        /// One feedback step for <paramref name="blade"/> (FixedUpdate; public as a test seam). <paramref name="center"/>
        /// is the blade centre, <paramref name="tip"/> its lower end (drips fall from there).
        /// </summary>
        public void Apply(in BladeFrame blade, float dt, Vector3 center, Vector3 tip)
        {
            if (logic == null)
            {
                logic = new BladeFeedbackLogic(settings);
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
                    bool sent = SendHaptic(f);
                    if (f.Entered && sent)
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
                    if (f.PlunkVariant >= 0 && f.PlunkVariant < plunks.Length && plunks[f.PlunkVariant] != null
                        && (plunkSpacer == null || plunkSpacer.Request(Time.time) >= 0))
                    {
                        oneShots.transform.position = center;
                        oneShots.PlayOneShot(plunks[f.PlunkVariant], f.PlunkVolume * plunkGain);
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
            if (oar != null && oar.Body != null)
            {
                Transform t = oar.transform; // interpolated pose
                rush.transform.position = t.position + t.rotation * oar.BladeCenterLocal;
            }
        }

        /// <summary>The hand of this oar: left oar = left hand, right oar = right hand.</summary>
        public Hand Hand => oar != null && oar.Side == MyVrGame.Boat.BoatSide.Left ? Hand.Left : Hand.Right;

        private bool SendHaptic(in FeedbackFrame f)
        {
            Hand hand = Hand;
            if (rig != null && !rig.IsHeld(hand))
            {
                return false;
            }
            hapticRequested.Raise(new HapticRequest(hand, f.HapticAmplitude, f.HapticSeconds));
            return true;
        }

        private static void Emit(ParticleSystem system, Vector3 position, int count)
        {
            var p = new ParticleSystem.EmitParams { position = position, applyShapeToPosition = true };
            system.Emit(p, count);
        }
    }
}
