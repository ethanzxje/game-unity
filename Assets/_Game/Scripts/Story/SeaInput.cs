namespace MyVrGame.Story
{
    /// <summary>What the sea director measures each frame for <see cref="RowingTutorial"/>.</summary>
    public struct SeaInput
    {
        public bool BothOarsHeld;
        /// <summary>Boat heading, degrees (any range; differences are wrapped).</summary>
        public float HeadingDegrees;
        /// <summary>Horizontal angle between the bow and the direction to lighthouse 1, degrees (0–180).</summary>
        public float AngleToLighthouse;
        /// <summary>Straight-line distance from the boat start, m.</summary>
        public float DistanceRowed;
        public float DistanceToLighthouse;
        public float DistanceToReef;
        /// <summary>Boat position on the water plane (world x and z), m: how far strokes really move the boat.</summary>
        public float PositionX;
        public float PositionZ;
    }
}
