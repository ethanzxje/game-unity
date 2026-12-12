namespace MyVrGame.Story
{
    /// <summary>
    /// Numbers of the tutorial and the crossing. From 02-gameplay.md §2–4 and 03-content.md §2 where given; the others
    /// are open questions with these recommended values (11-open-questions.md).
    /// </summary>
    public struct SeaRules
    {
        /// <summary>~3 straight strokes before the turn line (§2).</summary>
        public int StraightStrokes;
        /// <summary>Bow heading change that completes the turn step, degrees (§2: ≥ 30°).</summary>
        public float TurnDegrees;
        /// <summary>Strokes before the praise line (§2: ~6).</summary>
        public int PraiseStrokes;
        /// <summary>Angle to the lighthouse that counts as facing away, degrees (open question: 90°).</summary>
        public float FacingAwayAngle;
        /// <summary>Facing away this long plays the turn-around line, s (§2: ~10 s).</summary>
        public float FacingAwaySeconds;
        /// <summary>Bow points toward the lighthouse again below this angle, degrees (open question: 30°).</summary>
        public float FacingBackAngle;
        /// <summary>Distance rowed that ends the tutorial scene, m (§ demo flow: ~10 m).</summary>
        public float TutorialDistance;
        /// <summary>Off course = angle above this, degrees (open question: 30°).</summary>
        public float OffCourseAngle;
        /// <summary>Off course this long plays "follow the bell", s (open question: 20 s).</summary>
        public float OffCourseSeconds;
        /// <summary>Near the reef cluster below this distance, m (open question: 8 m).</summary>
        public float ReefDistance;
        /// <summary>Halfway line at this distance to the lighthouse, m (110 m / 2).</summary>
        public float HalfwayDistance;
        /// <summary>"Almost there" at this distance to the lighthouse, m (open question: 25 m).</summary>
        public float AlmostThereDistance;

        public static SeaRules Default => new SeaRules
        {
            StraightStrokes = 3,
            TurnDegrees = 30f,
            PraiseStrokes = 6,
            FacingAwayAngle = 90f,
            FacingAwaySeconds = 10f,
            FacingBackAngle = 30f,
            TutorialDistance = 10f,
            OffCourseAngle = 30f,
            OffCourseSeconds = 20f,
            ReefDistance = 8f,
            HalfwayDistance = 55f,
            AlmostThereDistance = 25f,
        };
    }
}
