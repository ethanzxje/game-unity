using MyVrGame.Boat;

namespace MyVrGame.Rowing
{
    /// <summary>Payload of <see cref="BladeEnteredWaterEventChannel"/>: the blade crossed the water surface going in.</summary>
    public readonly struct BladeEnteredWater
    {
        /// <summary>Side of the boat the blade is on.</summary>
        public readonly BoatSide Side;

        /// <summary>Speed of the blade tip through the water at entry, m/s.</summary>
        public readonly float Speed;

        /// <summary>
        /// <c>Time.frameCount</c> of the physics step that saw the crossing: feedback measures its latency against
        /// this (02-gameplay.md: ripple, haptic and sound start ≤ 2 frames later).
        /// </summary>
        public readonly int Frame;

        public BladeEnteredWater(BoatSide side, float speed, int frame)
        {
            Side = side;
            Speed = speed;
            Frame = frame;
        }
    }
}
