namespace MyVrGame.Water
{
    /// <summary>
    /// Still water level (world Y, m) per basin. Constant in Foundation; sluices drive it in Gameplay
    /// (08-architecture.md, Water). Contract: no allocation; the value changes only between physics steps.
    /// </summary>
    public interface IWaterLevel
    {
        /// <summary>Still water level at world (x, z), m.</summary>
        float LevelAt(float x, float z);
    }
}
