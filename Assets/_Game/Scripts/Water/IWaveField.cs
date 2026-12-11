namespace MyVrGame.Water
{
    /// <summary>
    /// Wave motion of the water surface relative to the still level. The one implementation used in game is
    /// <c>WaveSampler</c>, built from the same <c>WaveSet</c> the water shader renders (parity ≤ 5 mm,
    /// 04-art-direction.md "Water"). Contract: no allocation, deterministic for (x, z, t), t is the shared water time
    /// (<see cref="WaterTime"/>), (x, z) is a world position — implementations invert the Gerstner horizontal
    /// displacement (2 fixed-point iterations) so the sample is the surface point above (x, z).
    /// </summary>
    public interface IWaveField
    {
        /// <summary>Sample the waves at world (x, z) and water time <paramref name="t"/> (s).</summary>
        void Sample(float x, float z, float t, out WaveSample sample);
    }
}
