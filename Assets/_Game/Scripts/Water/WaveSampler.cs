using UnityEngine;

namespace MyVrGame.Water
{
    /// <summary>
    /// CPU twin of the water shader's wave function (<c>WaterWaves.hlsl</c>): same terms, same formula, so the boat and
    /// the paddle feel the surface the eye sees (parity ≤ 5 mm, proven by <c>WaveParityTests</c>). The shader displaces
    /// a rest position p to X = p + D(p); physics asks for the surface above a world (x, z), so p is recovered with two
    /// fixed-point iterations p ← (x, z) − D(p). No allocation. Valid near the water mesh centre (the shader fades the
    /// waves out beyond ~20 m from the camera, where nothing floats).
    /// </summary>
    public sealed class WaveSampler : IWaveField
    {
        private readonly WaveTerm[] terms = new WaveTerm[WaveSet.MaxComponents];
        private readonly int count;

        public WaveSampler(WaveSet set)
        {
            count = set.Resolve(terms);
        }

        public WaveSampler(WaveTerm[] source, int termCount)
        {
            count = Mathf.Min(termCount, WaveSet.MaxComponents);
            for (int i = 0; i < count; i++)
            {
                terms[i] = source[i];
            }
        }

        public int Count => count;

        /// <summary>Horizontal displacement D(p) of rest position (px, pz) at time t, m.</summary>
        public void Displacement(float px, float pz, float t, out float dx, out float dz)
        {
            dx = 0f;
            dz = 0f;
            for (int i = 0; i < count; i++)
            {
                ref readonly WaveTerm w = ref terms[i];
                float cycles = w.InvLambda * (w.DirX * px + w.DirZ * pz) - w.Freq * t + w.Phase;
                float c = Mathf.Cos(WaveTerm.TwoPi * (cycles - Mathf.Floor(cycles)));
                dx += w.HorizAmp * w.DirX * c;
                dz += w.HorizAmp * w.DirZ * c;
            }
        }

        /// <summary>Height, normal and orbital velocity of the surface point whose REST position is (px, pz).</summary>
        public void SampleRest(float px, float pz, float t, out WaveSample sample)
        {
            float height = 0f;
            float vx = 0f;
            float vy = 0f;
            float vz = 0f;
            // dP/dx = (1, 0, 0) + ..., dP/dz = (0, 0, 1) + ... (partials of the displaced surface point).
            float ax = 1f, ay = 0f, az = 0f;
            float bx = 0f, by = 0f, bz = 1f;
            for (int i = 0; i < count; i++)
            {
                ref readonly WaveTerm w = ref terms[i];
                float cycles = w.InvLambda * (w.DirX * px + w.DirZ * pz) - w.Freq * t + w.Phase;
                float theta = WaveTerm.TwoPi * (cycles - Mathf.Floor(cycles));
                float s = Mathf.Sin(theta);
                float c = Mathf.Cos(theta);
                float k = WaveTerm.TwoPi * w.InvLambda;
                float om = WaveTerm.TwoPi * w.Freq;
                height += w.Amp * s;
                float wa = w.Amp * k * c;
                float ws = w.HorizAmp * k * s;
                ax -= ws * w.DirX * w.DirX;
                ay += wa * w.DirX;
                az -= ws * w.DirX * w.DirZ;
                bx -= ws * w.DirX * w.DirZ;
                by += wa * w.DirZ;
                bz -= ws * w.DirZ * w.DirZ;
                vx += w.HorizAmp * om * w.DirX * s;
                vz += w.HorizAmp * om * w.DirZ * s;
                vy -= w.Amp * om * c;
            }
            // normal = dP/dz × dP/dx (up for a flat surface)
            float nx = by * az - bz * ay;
            float ny = bz * ax - bx * az;
            float nz = bx * ay - by * ax;
            float inv = 1f / Mathf.Sqrt(nx * nx + ny * ny + nz * nz);
            sample.Height = height;
            sample.Normal = new Vector3(nx * inv, ny * inv, nz * inv);
            sample.OrbitalVelocity = new Vector3(vx, vy, vz);
        }

        public void Sample(float x, float z, float t, out WaveSample sample)
        {
            float px = x;
            float pz = z;
            for (int i = 0; i < 2; i++)
            {
                Displacement(px, pz, t, out float dx, out float dz);
                px = x - dx;
                pz = z - dz;
            }
            SampleRest(px, pz, t, out sample);
        }
    }
}
