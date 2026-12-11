namespace MyVrGame.Water
{
    /// <summary>One still level everywhere (Foundation: every basin at the same level).</summary>
    public sealed class ConstantWaterLevel : IWaterLevel
    {
        public ConstantWaterLevel(float levelY)
        {
            Level = levelY;
        }

        /// <summary>World Y of the still water, m.</summary>
        public float Level { get; set; }

        public float LevelAt(float x, float z)
        {
            return Level;
        }
    }
}
