using UnityEngine;

namespace MyVrGame.Water
{
    /// <summary>
    /// Fixed-capacity pool of expanding ring ripples on the water (paddle entries and pulls, boat wake, floating props).
    /// Plain C#, no allocation after construction. When full, a new ripple replaces the oldest one, so the live count
    /// never exceeds the tier budget (09-performance.md "Ripple decals · particles (max live)": 24 / 64 / 96).
    /// </summary>
    public sealed class RippleField
    {
        private readonly Vector2[] centers;
        private readonly float[] born;
        private readonly float[] life;
        private readonly float[] startRadius;
        private readonly float[] growSpeed;
        private readonly float[] strength;
        private readonly bool[] alive;
        private readonly Vector2[] axes;
        private readonly Vector2[] profiles;
        private readonly Vector2[] advection;

        // Values 0..1 remain the original ring breakup. These share that same bounded pool and draw.
        public enum TraceKind { Impact = 2, Pull = 3, Lift = 4 }
        private int liveCount;

        public RippleField(int capacity)
        {
            capacity = Mathf.Max(1, capacity);
            centers = new Vector2[capacity];
            born = new float[capacity];
            life = new float[capacity];
            startRadius = new float[capacity];
            growSpeed = new float[capacity];
            strength = new float[capacity];
            alive = new bool[capacity];
            axes = new Vector2[capacity];
            profiles = new Vector2[capacity];
            advection = new Vector2[capacity];
        }

        public int Capacity => alive.Length;

        /// <summary>Ripples alive after the last <see cref="Tick"/> / <see cref="Spawn"/>.</summary>
        public int LiveCount => liveCount;

        /// <summary>Total spawns since construction (tests, telemetry).</summary>
        public int SpawnCount { get; private set; }

        /// <summary>Frame index (<c>Time.frameCount</c>) of the last spawn, -1 before any.</summary>
        public int LastSpawnFrame { get; private set; } = -1;

        /// <summary>
        /// Add a ripple at world <paramref name="x"/>, <paramref name="z"/> born at <paramref name="now"/> (s); it grows
        /// from <paramref name="radius"/> at <paramref name="speed"/> m/s and fades over <paramref name="lifeSeconds"/>.
        /// Returns the slot used.
        /// </summary>
        public int Spawn(float x, float z, float now, float radius, float speed, float lifeSeconds, float amount, int frame)
        {
            return SpawnBlade(x, z, now, radius, speed, lifeSeconds, amount, frame, Vector2.right, 1f, 0f);
        }

        public int SpawnBlade(float x, float z, float now, float radius, float speed, float lifeSeconds, float amount,
            int frame, Vector2 axis, float stretch, float breakup)
        {
            return SpawnProfile(x,z,now,radius,speed,lifeSeconds,amount,frame,axis,stretch,Mathf.Clamp01(breakup),Vector2.zero);
        }

        public int SpawnTrace(float x, float z, float now, float radius, float speed, float lifeSeconds, float amount,
            int frame, Vector2 axis, float stretch, TraceKind shape, Vector2 drift)
        {
            return SpawnProfile(x,z,now,radius,speed,lifeSeconds,amount,frame,axis,stretch,(float)shape,
                Vector2.ClampMagnitude(drift,.85f));
        }

        private int SpawnProfile(float x, float z, float now, float radius, float speed, float lifeSeconds, float amount,
            int frame, Vector2 axis, float stretch, float shape, Vector2 drift)
        {
            int slot = -1;
            float oldest = float.MaxValue;
            for (int i = 0; i < alive.Length; i++)
            {
                if (!alive[i])
                {
                    slot = i;
                    break;
                }
                if (born[i] < oldest)
                {
                    oldest = born[i];
                    slot = i;
                }
            }
            if (!alive[slot])
            {
                liveCount++;
            }
            alive[slot] = true;
            centers[slot] = new Vector2(x, z);
            born[slot] = now;
            life[slot] = Mathf.Max(0.01f, lifeSeconds);
            startRadius[slot] = Mathf.Max(0f, radius);
            growSpeed[slot] = Mathf.Max(0f, speed);
            strength[slot] = Mathf.Clamp01(amount);
            axes[slot] = axis.sqrMagnitude > 1e-4f ? axis.normalized : Vector2.right;
            profiles[slot] = new Vector2(Mathf.Clamp(stretch,1f,2.2f),shape);
            advection[slot] = drift;
            SpawnCount++;
            LastSpawnFrame = frame;
            return slot;
        }

        /// <summary>Retire ripples older than their life at time <paramref name="now"/>.</summary>
        public void Tick(float now)
        {
            int count = 0;
            for (int i = 0; i < alive.Length; i++)
            {
                if (alive[i] && now - born[i] >= life[i])
                {
                    alive[i] = false;
                }
                if (alive[i])
                {
                    count++;
                }
            }
            liveCount = count;
        }

        public bool IsAlive(int i) => alive[i];

        public Vector2 Center(int i) => centers[i];

        /// <summary>Surface parcel moves initially with the blade/water, then loses energy to nearby water.</summary>
        public Vector2 CenterAt(int i, float now)
        {
            float elapsed = Mathf.Clamp(now - born[i],0f,life[i]);
            return centers[i]+advection[i]*(elapsed/(1f+1.7f*elapsed));
        }

        /// <summary>0 at birth .. 1 at the end of its life.</summary>
        public float Age01(int i, float now) => Mathf.Clamp01((now - born[i]) / life[i]);

        public float Radius(int i, float now) => startRadius[i] + growSpeed[i] * Mathf.Max(0f, now - born[i]);

        public float Strength(int i) => strength[i];

        public Vector2 Axis(int i) => axes[i];

        /// <summary>X: travel-direction stretch; Y: original breakup or the Sea1 trace kind.</summary>
        public Vector2 Profile(int i) => profiles[i];

        public void Clear()
        {
            for (int i = 0; i < alive.Length; i++)
            {
                alive[i] = false;
            }
            liveCount = 0;
        }
    }
}
