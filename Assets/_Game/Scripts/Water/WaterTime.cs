namespace MyVrGame.Water
{
    /// <summary>
    /// The one shared water clock (vr-environment: never <c>Time.time</c> in one place and shader <c>_Time</c> in
    /// another). Wrapped at <see cref="WrapSeconds"/> so float precision holds; every wave period divides it
    /// (04-art-direction.md, Water: "shared time wrapped at 600 s"). The water applier pushes the wrapped value to the
    /// shader global <see cref="ShaderGlobal"/> each frame; physics uses the same function on its own time.
    /// </summary>
    public static class WaterTime
    {
        /// <summary>Wrap period of the water time, s. Every wave period must divide it exactly.</summary>
        public const float WrapSeconds = 600f;

        /// <summary>Shader global float with the wrapped water time.</summary>
        public const string ShaderGlobal = "_WaterTime";

        /// <summary>
        /// Wrapped water time for an engine time in seconds (double keeps precision before the wrap). Pass
        /// <c>Time.timeAsDouble</c> (render) or <c>Time.fixedTimeAsDouble</c> (physics), never float <c>Time.time</c>.
        /// </summary>
        public static float Wrap(double seconds)
        {
            double w = seconds % WrapSeconds;
            if (w < 0d)
            {
                w += WrapSeconds;
            }
            return (float)w;
        }
    }
}
