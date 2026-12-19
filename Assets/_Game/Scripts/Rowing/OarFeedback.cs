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

        private const float DripWindow = 0.38f;
        private const float MinWetting = 0.12f;
        private float wetting;
        private float visualDripTime;
        private uint visualRandom = 0xB5297A4Du;
        private BladeFeedbackLogic logic;
        private OneShotSpacer plunkSpacer;
        private float rushTarget;
        private Sea1BladeContact sea1Contact;

        public int VisualEntryCount { get; private set; }
        public int VisualPullCount { get; private set; }
        public int VisualLiftCount { get; private set; }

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
            if (Hand == Hand.Left)
            {
                visualRandom ^= 0x3B17D965u;
            }
            PrepareDroplets(splash);
            PrepareDroplets(drips);
            // These short clips otherwise load synchronously on first contact.
            foreach (AudioClip clip in plunks)
            {
                if (clip != null) clip.LoadAudioData();
            }
            if (drip != null) drip.LoadAudioData();
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private System.Collections.IEnumerator Start()
        {
            // Let the rig settle, then draw the real particle material invisibly during the fade.
            yield return null;
            Camera eye = Camera.main;
            if (eye == null) yield break;
            Vector3 point = eye.transform.position + eye.transform.forward;
            if (splash != null) EmitDroplet(splash, point, Vector3.zero, 0.01f, 0.1f, 0f);
            if (drips != null) EmitDroplet(drips, point, Vector3.zero, 0.01f, 0.1f, 0f);
        }
#endif

        private void OnDisable()
        {
            if (logic != null)
            {
                logic.Reset();
            }
            rushTarget = 0f;
            wetting = visualDripTime = 0f;
            sea1Contact = default;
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
            float now = WaterTime.Wrap(Time.fixedTimeAsDouble);
            WaterPoint surface = default;
            if (water != null)
            {
                water.Sample(center.x, center.z, now, out surface);
                velocity -= surface.Velocity;
            }
            var blade = new BladeFrame
            {
                InWater = oar.InWater,
                RelativeSpeed = velocity.magnitude,
                Force = oar.BladeForce.magnitude,
            };
            Vector3 tip = body.position + body.rotation * oar.BladeTipLocal;
            var contact = new BladeVisualContact { Point = center, Drain = tip, Normal = Vector3.up };
            if (water != null && oar.Tuning != null)
            {
                Vector3 width = body.rotation * Vector3.right * (oar.Tuning.BladeWidth * 0.5f);
                contact = BladeVisualContact.FromBlade(tip, 2f * center - tip, width, center, surface.SurfaceY, surface.Normal);
            }
            Apply(blade, Time.fixedDeltaTime, center, contact, body, water, now, oar.Submerged);
        }

        /// <summary>
        /// One feedback step for <paramref name="blade"/> (FixedUpdate; public as a test seam). <paramref name="center"/>
        /// is the blade centre, <paramref name="tip"/> its lower end (drips fall from there).
        /// </summary>
        public void Apply(in BladeFrame blade, float dt, Vector3 center, Vector3 tip)
        {
            var contact = new BladeVisualContact { Point = center, Drain = tip, Normal = Vector3.up };
            Apply(blade, dt, center, contact, null, null, 0f, blade.InWater ? 1f : 0f);
        }

        private void Apply(in BladeFrame blade, float dt, Vector3 center, BladeVisualContact contact, Rigidbody body,
            WaterQuery water, float now, float submerged)
        {
            if (logic == null)
            {
                logic = new BladeFeedbackLogic(settings);
            }
            using (Marker.Auto())
            {
                logic.Step(blade, dt, out FeedbackFrame f);
                if (blade.InWater)
                {
                    wetting = Mathf.Max(wetting, submerged);
                    visualDripTime = 0f;
                }
                else if (f.Exited)
                {
                    visualDripTime = wetting >= MinWetting ? DripWindow : 0f;
                    wetting = 0f;
                }

                bool natural = water != null && water.HasSea1Surface;
                Vector3 relative = Vector3.zero;
                if (!natural && water != null && (f.Ripples > 0 || f.SplashParticles > 0))
                {
                    water.Sample(contact.Point.x,contact.Point.z,now,out WaterPoint surface);
                    contact.Point.y = surface.SurfaceY;
                    contact.Normal = surface.Normal;
                    relative = body.GetPointVelocity(contact.Point)-surface.Velocity;
                }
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
                if (natural)
                {
                    ApplySea1Contact(blade,dt,contact,body,water,now,submerged);
                }
                if (!natural && f.Ripples > 0 && rippleAnchor != null)
                {
                    bool spawned = false;
                    Vector2 axis = new Vector2(relative.x, relative.z);
                    Vector3 point = contact.Point;
                    if (f.Entered)
                    {
                        float impact = body == null ? f.RippleStrength : Impact(relative, contact.Normal);
                        for (int i = 0; i < f.Ripples; i++)
                        {
                            float k = i == 0 ? 1f : 0.64f;
                            spawned |= rippleAnchor.TrySpawnBlade(point, rippleRadius * k, rippleGrowth * k, rippleLife * k,
                                Mathf.Lerp(0.22f, 0.8f, impact) * k, axis, 1.18f, 0.4f);
                        }
                    }
                    else
                    {
                        // Follow the loaded blade rather than stamping a circle around the shaft.
                        Vector2 ahead = axis.sqrMagnitude > 0.01f ? axis.normalized : Vector2.right;
                        point -= new Vector3(ahead.x, 0f, ahead.y) * 0.10f;
                        float stretch = Mathf.Lerp(1.3f, 2.2f, Mathf.InverseLerp(0.2f, 1.8f, axis.magnitude));
                        spawned = rippleAnchor.TrySpawnBlade(point, rippleRadius, rippleGrowth * 0.72f, 0.95f,
                            f.RippleStrength * 0.75f, ahead, stretch, 1f);
                    }
                    if (f.Entered && spawned)
                    {
                        LastEntryRippleFrame = frame;
                    }
                }
                if (!natural && f.SplashParticles > 0 && splash != null)
                {
                    float impact = body == null ? 0.5f : Impact(relative, contact.Normal);
                    EmitSplash(contact.Point, contact.Normal, relative, impact, f.SplashParticles);
                }
                if (visualDripTime > 0f)
                {
                    if (f.DripParticles > 0 && drips != null)
                    {
                        Vector3 drain = contact.Drain;
                        float level = center.y;
                        if (water != null)
                        {
                            water.Sample(drain.x, drain.z, now, out WaterPoint w);
                            level = w.SurfaceY;
                        }
                        if (drain.y > level + 0.003f && drain.y - level < 0.65f)
                        {
                            Vector3 motion = body != null ? Vector3.ClampMagnitude(body.GetPointVelocity(drain), 2f) : Vector3.zero;
                            EmitDrip(drain, level, motion, f.DripParticles);
                        }
                    }
                    visualDripTime = Mathf.Max(0f, visualDripTime - dt);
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

        private void ApplySea1Contact(in BladeFrame blade, float dt, BladeVisualContact contact, Rigidbody body,
            WaterQuery water, float now, float submerged)
        {
            water.Sample(contact.Point.x,contact.Point.z,now,out WaterPoint at);
            water.Sample(contact.Drain.x,contact.Drain.z,now,out WaterPoint belowDrain);
            var point = new Vector3(contact.Point.x,at.SurfaceY,contact.Point.z);
            Vector3 bladeV = body.GetPointVelocity(point);
            Vector3 relative = bladeV-at.Velocity;
            Vector3 hullV = rig != null ? rig.HullVelocityAt(point) : Vector3.zero;
            Vector3 relativeHull = Vector3.ProjectOnPlane(bladeV-hullV,at.Normal);
            Vector3 tangent = Vector3.ProjectOnPlane(relative,at.Normal);
            float tangential = tangent.magnitude;
            var marks = sea1Contact.Step(blade.InWater,contact.Drain.y-belowDrain.SurfaceY,submerged,
                relativeHull.magnitude,tangential,blade.Force,dt);
            var axis = new Vector2(tangent.x,tangent.z);
            if (axis.sqrMagnitude < .0081f)
            {
                Vector3 direction = body.rotation*Vector3.forward;
                axis = new Vector2(direction.x,direction.z);
            }
            axis = axis.sqrMagnitude > 1e-4f ? axis.normalized : Vector2.right;
            var freshFlow = new Vector2(at.Velocity.x,at.Velocity.z);

            if ((marks & Sea1BladeContact.Marks.Entry) != 0)
            {
                VisualEntryCount++;
                float down = Mathf.Max(0f,-Vector3.Dot(relative,at.Normal));
                float impact = Impact(relative,at.Normal);
                float energy = Mathf.Clamp01(.8f*impact+.24f*Mathf.InverseLerp(.22f,1.5f,tangential));
                if (rippleAnchor != null && rippleAnchor.TrySpawnTrace(point,.10f+.045f*energy,.45f+.23f*energy,
                    .41f+.18f*energy,.45f+.49f*energy,axis,1.37f,RippleField.TraceKind.Impact,
                    freshFlow+axis*(.10f+.27f*energy)))
                {
                    LastEntryRippleFrame = Time.frameCount;
                }
                // Carry a few fine drops along the applied pressure. A slow wet dip makes a low crease, not a burst.
                if (splash != null && down > .14f)
                {
                    EmitSplash(point,at.Normal,relative,impact,Mathf.RoundToInt(Mathf.Lerp(2f,10f,energy)),true);
                }
            }
            else if ((marks & Sea1BladeContact.Marks.Pull) != 0)
            {
                VisualPullCount++;
                float energy = Mathf.Clamp01(blade.Force/74f);
                Vector3 tail = point-new Vector3(axis.x,0f,axis.y)*.09f;
                rippleAnchor?.TrySpawnTrace(tail,.15f+.055f*energy,.28f+.09f*energy,.53f+.19f*energy,
                    .42f+.46f*energy,axis,1.52f+.42f*energy,RippleField.TraceKind.Pull,
                    freshFlow+axis*(.17f+.23f*energy));
            }
            else if ((marks & Sea1BladeContact.Marks.Lift) != 0)
            {
                VisualLiftCount++;
                Vector3 drain = new Vector3(contact.Drain.x,belowDrain.SurfaceY,contact.Drain.z);
                rippleAnchor?.TrySpawnTrace(drain,.071f,.27f,.28f,.39f,axis,1.28f,
                    RippleField.TraceKind.Lift,freshFlow+axis*.17f);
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

        private static float Impact(Vector3 relative, Vector3 normal) =>
            Mathf.InverseLerp(0.08f, 1.4f, -Vector3.Dot(relative, normal));

        private static void PrepareDroplets(ParticleSystem system)
        {
            if (system == null)
            {
                return;
            }
            var main = system.main;
            main.gravityModifier = 1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var shape = system.shape;
            shape.enabled = false;
        }

        private void EmitSplash(Vector3 point, Vector3 normal, Vector3 relative, float impact, int budget,
            bool fine = false)
        {
            int count = Mathf.Min(budget, Mathf.RoundToInt(Mathf.Lerp(2f, 10f, impact)));
            Vector3 forward = Vector3.ProjectOnPlane(relative, normal);
            float travel = Mathf.Min(forward.magnitude, 2f);
            forward = travel > 0.05f ? forward.normalized : Vector3.ProjectOnPlane(Vector3.forward, normal).normalized;
            Vector3 across = Vector3.Cross(normal, forward);
            for (int i = 0; i < count; i++)
            {
                float spread = NextVisual01() * 2f - 1f;
                float k = NextVisual01();
                Vector3 p = point + normal * 0.008f + across * (spread * 0.055f);
                Vector3 v = normal * Mathf.Lerp(0.28f, Mathf.Lerp(0.55f, 1.30f, impact),k)
                    + across * (spread * Mathf.Lerp(0.23f,0.65f,impact)) + forward * (travel * 0.36f);
                if (fine)
                {
                    p += forward*(.020f+.043f*k);
                    v = normal*Mathf.Lerp(.22f,Mathf.Lerp(.48f,1.02f,impact),k)
                        + across*(spread*Mathf.Lerp(.12f,.48f,impact)) + forward*(.19f+.35f*travel);
                }
                float life = Mathf.Min(fine ? .23f : .33f,BladeVisualContact.FallTime(p.y-point.y,v.y,-Physics.gravity.y));
                EmitDroplet(splash,p,v,Mathf.Lerp(fine ? .005f : .010f,fine ? .015f : .024f,NextVisual01()),life,
                    Mathf.Lerp(.43f,.71f,impact));
            }
        }

        private void EmitDrip(Vector3 point, float surfaceY, Vector3 motion, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var v = new Vector3(motion.x * 0.36f, Mathf.Clamp(motion.y * 0.12f - 0.22f, -0.45f, 0.12f), motion.z * 0.36f);
                float life = Mathf.Min(0.37f, BladeVisualContact.FallTime(point.y - surfaceY, v.y, -Physics.gravity.y));
                EmitDroplet(drips, point, v, Mathf.Lerp(0.006f, 0.012f, NextVisual01()), life, 0.70f);
            }
        }

        private static void EmitDroplet(ParticleSystem system, Vector3 position, Vector3 velocity, float size, float life, float alpha)
        {
            var p = new ParticleSystem.EmitParams
            {
                position = position,
                velocity = velocity,
                startSize = size,
                startLifetime = life,
                startColor = new Color(0.84f, 0.94f, 0.97f, alpha),
            };
            system.Emit(p, 1);
        }

        // Keep visual random choices separate from the game's random stream.
        private float NextVisual01()
        {
            visualRandom ^= visualRandom << 13;
            visualRandom ^= visualRandom >> 17;
            visualRandom ^= visualRandom << 5;
            return (visualRandom & 0xffffu) / 65535f;
        }
    }
}
