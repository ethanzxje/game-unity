using UnityEngine;

namespace MyVrGame.Water
{
    /// <summary>Plain simulation used by the ripple/physics query and mirrored by Sea1Swell.hlsl in the surface mesh.</summary>
    public sealed class Sea1SwellField
    {
        private readonly WaveTerm[] terms;
        private Vector2 boat;
        private Vector2 velocity;
        private Vector2 view;

        public Sea1SwellField(WaveTerm[] terms) => this.terms = terms;

        public void SetBoat(Vector2 centre, Vector2 speed)
        {
            boat = centre;
            velocity = speed;
        }

        public void SetView(Vector2 centre) => view = centre;

        public void Sample(Vector2 p, float t, out float height, out Vector2 gradient, out float verticalSpeed)
        {
            height = verticalSpeed = 0f;
            gradient = Vector2.zero;
            float guard = Smooth(p - boat, Sea1SwellProfile.ProtectFrom, Sea1SwellProfile.ProtectThrough, out Vector2 guardGrad);
            if (guard <= 0f)
            {
                // Exact by construction throughout the blade/hull comfort zone; no added orbit or forces.
                return;
            }
            float y = 0f;
            float dy = 0f;
            Vector2 slope = Vector2.zero;
            Vector2 fromView = p - view;
            for (int i = 0; i < Sea1SwellProfile.Count; i++)
            {
                WaveTerm w = terms[i];
                float fade = 1f - Smooth(fromView, i < 2 ? 60f : i < 4 ? 35f : 20f,
                    i < 2 ? 86f : i < 4 ? 55f : 39f, out Vector2 fadeGrad);
                float cycles = (p.x * w.DirX + p.y * w.DirZ) * w.InvLambda - t * w.Freq + w.Phase;
                float a = WaveTerm.TwoPi * (cycles - Mathf.Floor(cycles));
                float s = Mathf.Sin(a);
                float c = Mathf.Cos(a);
                float h = w.Amp * (s + Sea1SwellProfile.CrestFactor * (2f * s * s - 1f));
                float derivative = w.Amp * c * (1f + 4f * Sea1SwellProfile.CrestFactor * s);
                y += h * fade;
                slope += derivative * w.K * fade * new Vector2(w.DirX, w.DirZ) - h * fadeGrad;
                dy -= derivative * w.Omega * fade;
            }
            height = y * guard;
            gradient = slope * guard + y * guardGrad;
            verticalSpeed = guard * dy - y * Vector2.Dot(velocity, guardGrad);
        }

        private static float Smooth(Vector2 offset, float lo, float hi, out Vector2 gradient)
        {
            float r2 = offset.sqrMagnitude;
            gradient = Vector2.zero;
            if (r2 <= lo * lo) return 0f;
            if (r2 >= hi * hi) return 1f;
            float r = Mathf.Sqrt(r2);
            float inv = 1f / (hi - lo);
            float t = (r - lo) * inv;
            float q = t * (1f - t);
            // The shading normal depends on the envelope gradient. Zero second derivative at both
            // ends keeps that normal's motion continuous when the hull or camera crosses a ring.
            gradient = offset * (30f * q * q * inv / r);
            return t * t * t * (t * (6f * t - 15f) + 10f);
        }
    }

    internal sealed class Sea1CombinedWaves : IWaveField
    {
        private readonly IWaveField shortWaves;
        private readonly Sea1SwellField swells;
        private readonly System.Func<float, float, float> amplitudeAt;

        public Sea1CombinedWaves(IWaveField shortWaves, Sea1SwellField swells, System.Func<float, float, float> amplitudeAt)
        {
            this.shortWaves = shortWaves;
            this.swells = swells;
            this.amplitudeAt = amplitudeAt;
        }

        public void Sample(float x, float z, float t, out WaveSample sample)
        {
            float amplitude = amplitudeAt(x, z);
            if (amplitude <= 0f)
            {
                sample = WaveSample.Calm;
                return;
            }
            if (shortWaves != null) shortWaves.Sample(x, z, t, out sample);
            else sample = WaveSample.Calm;
            swells.Sample(new Vector2(x, z), t, out float y, out Vector2 gradient, out float speed);
            if (y != 0f || gradient.sqrMagnitude > 0f)
            {
                sample.Height += y;
                float invY = 1f / Mathf.Max(.01f, sample.Normal.y);
                sample.Normal = new Vector3(sample.Normal.x * invY - gradient.x, 1f,
                    sample.Normal.z * invY - gradient.y).normalized;
                sample.OrbitalVelocity.y += speed;
            }
            if (amplitude < 1f)
            {
                sample.Height *= amplitude;
                sample.OrbitalVelocity *= amplitude;
                sample.Normal = new Vector3(sample.Normal.x * amplitude, sample.Normal.y, sample.Normal.z * amplitude).normalized;
            }
        }
    }
}
