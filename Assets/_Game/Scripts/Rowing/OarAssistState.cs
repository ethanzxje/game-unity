namespace MyVrGame.Rowing
{
    /// <summary>What <see cref="OarAssist"/> remembers about one oar between steps.</summary>
    public struct OarAssistState
    {
        /// <summary>True while the assist holds the blade in the water.</summary>
        public bool BladeIn;

        /// <summary>Smoothed sweep rate of the hand, rad/s (positive = toward the bow, a push).</summary>
        public float Rate;

        /// <summary>Hand sweep of the last step, rad; valid when <see cref="HasLast"/>.</summary>
        public float LastSweep;
        public bool HasLast;

        /// <summary>True while the reverse hold (Trigger) is held: reverse mode (pull = blade in, push = blade out).</summary>
        public bool Reverse;

        /// <summary>
        /// Forward mode only: the hand has stopped pushing since the mode began, so the next push may dip the blade.
        /// Keeps a release of the button in the middle of a forward hand motion from catching the water.
        /// </summary>
        public bool Armed;
    }
}
