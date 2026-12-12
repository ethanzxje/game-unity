namespace MyVrGame.Puzzle
{
    /// <summary>Matchbox tray: slides out along one axis up to its travel; open at a fraction of it (open question: 6 cm, 95 %).</summary>
    public sealed class TraySlide
    {
        private readonly float travel;
        private readonly float openFraction;

        public TraySlide(float travel, float openFraction)
        {
            this.travel = travel;
            this.openFraction = openFraction;
        }

        public float Offset { get; private set; }
        public bool IsOpen => Offset >= travel * openFraction;

        /// <summary>Set the pulled distance (m), clamped to 0..travel.</summary>
        public void SetOffset(float value)
        {
            Offset = value < 0f ? 0f : value > travel ? travel : value;
        }
    }
}
