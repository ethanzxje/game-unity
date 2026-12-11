using MyVrGame.Boat;

namespace MyVrGame.Paddle
{
    /// <summary>Payload of <see cref="StrokeCompletedEventChannel"/>: the blade left the water after a stroke.</summary>
    public readonly struct StrokeCompleted
    {
        /// <summary>Side of the boat the blade was on.</summary>
        public readonly BoatSide Side;

        /// <summary>Impulse the water gave the blade while it was in, N·s.</summary>
        public readonly float Impulse;

        /// <summary><c>Time.frameCount</c> of the physics step that saw the blade leave.</summary>
        public readonly int Frame;

        public StrokeCompleted(BoatSide side, float impulse, int frame)
        {
            Side = side;
            Impulse = impulse;
            Frame = frame;
        }
    }
}
