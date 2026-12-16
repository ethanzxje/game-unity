using System;
using UnityEngine;

namespace MyVrGame.Rowing
{
    /// <summary>What the blade did in one physics step (input of <see cref="BladeFeedbackLogic"/>).</summary>
    public struct BladeFrame
    {
        /// <summary>Any blade sample is under the surface.</summary>
        public bool InWater;
        /// <summary>Blade speed relative to the water at the deepest sample, m/s.</summary>
        public float RelativeSpeed;
        /// <summary>Magnitude of the total blade force, N.</summary>
        public float Force;
    }

    /// <summary>What feedback to start in this step (output of <see cref="BladeFeedbackLogic"/>).</summary>
    public struct FeedbackFrame
    {
        public bool Entered;
        public bool Exited;
        /// <summary>Haptic pulse for the hand of this oar this step: amplitude 0..1 (0 = none) and duration, s.</summary>
        public float HapticAmplitude;
        public float HapticSeconds;
        /// <summary>Ripples to spawn at the blade this step (entry: 2, pull: 1 per interval).</summary>
        public int Ripples;
        /// <summary>Strength 0..1 of those ripples.</summary>
        public float RippleStrength;
        /// <summary>Splash particles (entry) and drip particles to emit this step.</summary>
        public int SplashParticles;
        public int DripParticles;
        /// <summary>Play the entry "plunk": variation index (-1 = none) and volume 0..1.</summary>
        public int PlunkVariant;
        public float PlunkVolume;
        /// <summary>Play one drip sound this step.</summary>
        public bool DripSound;
        /// <summary>Volume 0..1 of the looping water rush while the blade pulls.</summary>
        public float RushVolume;
    }

    /// <summary>Blade geometry and local water contact for VFX only, never used to calculate rowing forces.</summary>
    public struct BladeVisualContact
    {
        public Vector3 Point;
        public Vector3 Drain;
        public Vector3 Normal;

        public static BladeVisualContact FromBlade(Vector3 tip, Vector3 heel, Vector3 width, Vector3 probe, float waterY, Vector3 normal)
        {
            var surface = new Vector3(probe.x, waterY, probe.z);
            float edgeSide = Vector3.Dot(width, normal) > 0f ? -1f : 1f;
            Vector3 a = tip + width * edgeSide;
            Vector3 b = heel + width * edgeSide;
            float da = Vector3.Dot(a - surface, normal);
            float db = Vector3.Dot(b - surface, normal);
            float t = 0.5f;
            if ((da < 0f) != (db < 0f))
            {
                t = da / (da - db);
            }
            else if (da >= 0f && db >= 0f)
            {
                t = da <= db ? 0f : 1f;
            }
            Vector3 p = Vector3.Lerp(a, b, t);
            p.y -= Vector3.Dot(p - surface, normal) / Mathf.Max(0.1f, normal.y);
            return new BladeVisualContact { Point = p, Drain = da <= db ? a : b, Normal = normal };
        }

        /// <summary>Seconds for a ballistic drop to return to the local water plane, before a particle collision.</summary>
        public static float FallTime(float height, float verticalVelocity, float gravity)
        {
            float g = Mathf.Max(0.01f, gravity);
            float v = verticalVelocity;
            return (v + Mathf.Sqrt(v * v + 2f * g * Mathf.Max(0f, height))) / g;
        }
    }

    /// <summary>
    /// Numbers of the blade–water feedback (02-gameplay.md "Feedback matrix", 09-performance.md ripple budget). Kept
    /// in <see cref="OarFeedback"/>'s inspector; the Tuning table records the tuned values.
    /// </summary>
    [Serializable]
    public sealed class BladeFeedbackSettings
    {
        [Tooltip("Entry speed (m/s) mapped to the weakest / strongest entry feedback.")]
        public float entrySpeedLow = 0.3f;
        public float entrySpeedHigh = 2.0f;
        [Tooltip("Entry haptic amplitude range (02-gameplay.md: 0.6–1.0) and duration (60 ms).")]
        public float entryHapticLow = 0.6f;
        public float entryHapticHigh = 1.0f;
        public float entryHapticSeconds = 0.06f;
        [Tooltip("Pull haptic: a pulsed texture, amplitude 0.25–0.7 proportional to blade force up to forceRef (N); none below forceMin.")]
        public float pullHapticLow = 0.25f;
        public float pullHapticHigh = 0.7f;
        public float forceMin = 5f;
        public float forceRef = 120f;
        [Tooltip("Pull haptic request length, s: one physics step, so the gaps of the pulse stay silent.")]
        public float pullHapticSeconds = 0.014f;
        [Tooltip("Pull haptic pulse: on/off cycles per second and the share of each cycle that is on.")]
        public float pullPulseHz = 13f;
        public float pullPulseDuty = 0.5f;
        [Tooltip("Exit haptic (02-gameplay.md: 0.15 amp, 20 ms).")]
        public float exitHapticAmplitude = 0.15f;
        public float exitHapticSeconds = 0.02f;
        [Tooltip("Ripples: 2 per entry, 1 per pullRippleInterval s of pull (09-performance.md spawn budget).")]
        public int entryRipples = 2;
        public float pullRippleInterval = 0.5f;
        [Tooltip("Splash particles at entry, weakest / strongest.")]
        public int splashLow = 4;
        public int splashHigh = 12;
        [Tooltip("Drips after the blade leaves the water: for dripSeconds at dripRate particles/s, a drip sound every dripSoundInterval s.")]
        public float dripSeconds = 1f;
        public float dripRate = 12f;
        public float dripSoundInterval = 0.25f;
        [Tooltip("Number of plunk sound variations (02-gameplay.md: 3).")]
        public int plunkVariants = 3;
    }

    /// <summary>
    /// Plain C# core of the blade–water feedback: turns the blade state of each physics step into the feedback to
    /// start in that same step (entry plunk + ring ripples + splash + haptic bite, pull drag haptic + swirl ripples +
    /// rush volume, exit drips + tick). Starting everything in the step that saw the crossing keeps the latency at
    /// 0 frames of logic (02-gameplay.md: ≤ 2 frames / 28 ms). No allocation.
    /// </summary>
    public sealed class BladeFeedbackLogic
    {
        private readonly BladeFeedbackSettings s;
        private bool wasIn;
        private float pullTimer;
        private float pulsePhase;
        private float dripTimer;
        private float dripAccumulator;
        private float dripSoundTimer;
        private int nextPlunk;

        public BladeFeedbackLogic(BladeFeedbackSettings settings)
        {
            s = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public bool InWater => wasIn;

        public void Reset()
        {
            wasIn = false;
            pullTimer = 0f;
            dripTimer = 0f;
            dripAccumulator = 0f;
            dripSoundTimer = 0f;
        }

        public void Step(in BladeFrame blade, float dt, out FeedbackFrame f)
        {
            f = default;
            f.PlunkVariant = -1;
            if (blade.InWater && !wasIn)
            {
                float t = Mathf.InverseLerp(s.entrySpeedLow, s.entrySpeedHigh, blade.RelativeSpeed);
                f.Entered = true;
                f.HapticAmplitude = Mathf.Lerp(s.entryHapticLow, s.entryHapticHigh, t);
                f.HapticSeconds = s.entryHapticSeconds;
                f.Ripples = s.entryRipples;
                f.RippleStrength = Mathf.Lerp(0.5f, 1f, t);
                f.SplashParticles = Mathf.RoundToInt(Mathf.Lerp(s.splashLow, s.splashHigh, t));
                f.PlunkVariant = s.plunkVariants > 0 ? nextPlunk : -1;
                f.PlunkVolume = Mathf.Lerp(0.5f, 1f, t);
                nextPlunk = s.plunkVariants > 0 ? (nextPlunk + 1) % s.plunkVariants : 0;
                pullTimer = 0f;
                dripTimer = 0f;
                pulsePhase = 0f;
            }
            else if (blade.InWater)
            {
                float force01 = Mathf.Clamp01(blade.Force / s.forceRef);
                f.RushVolume = force01;
                if (blade.Force >= s.forceMin)
                {
                    // Pulsed "rr" of the water on the blade: on for the duty share of every cycle, silent between.
                    pulsePhase += dt * s.pullPulseHz;
                    pulsePhase -= Mathf.Floor(pulsePhase);
                    if (s.pullPulseHz <= 0f || pulsePhase < s.pullPulseDuty)
                    {
                        f.HapticAmplitude = Mathf.Lerp(s.pullHapticLow, s.pullHapticHigh, force01);
                        f.HapticSeconds = s.pullHapticSeconds;
                    }
                    pullTimer += dt;
                    if (pullTimer >= s.pullRippleInterval)
                    {
                        pullTimer -= s.pullRippleInterval;
                        f.Ripples = 1;
                        f.RippleStrength = Mathf.Lerp(0.3f, 0.7f, force01);
                    }
                }
            }
            else if (wasIn)
            {
                f.Exited = true;
                f.HapticAmplitude = s.exitHapticAmplitude;
                f.HapticSeconds = s.exitHapticSeconds;
                dripTimer = s.dripSeconds;
                dripAccumulator = 0f;
                dripSoundTimer = 0f;
            }

            if (!blade.InWater && dripTimer > 0f)
            {
                dripTimer -= dt;
                dripAccumulator += s.dripRate * dt;
                int n = (int)dripAccumulator;
                dripAccumulator -= n;
                f.DripParticles = n;
                dripSoundTimer -= dt;
                if (dripSoundTimer <= 0f)
                {
                    f.DripSound = true;
                    dripSoundTimer += s.dripSoundInterval;
                }
            }
            wasIn = blade.InWater;
        }
    }
}
