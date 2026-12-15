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
        /// <summary>Bow points toward the lighthouse again below this angle, degrees (open question: 30°); the hint context goes back to the step.</summary>
        public float FacingBackAngle;
        /// <summary>Distance rowed that ends the tutorial scene, m (§ demo flow: ~10 m).</summary>
        public float TutorialDistance;
        /// <summary>Off course = angle above this, degrees (open question: 30°).</summary>
        public float OffCourseAngle;
        /// <summary>Off course this long plays "follow the bell", s (open question: 20 s).</summary>
        public float OffCourseSeconds;
        /// <summary>Still off course: "follow the bell" again after this long, s (§3: 30 s).</summary>
        public float FollowBellRepeatSeconds;
        /// <summary>"Follow the bell" at most this many times per stretch off course (§3: 3, a different wording each time).</summary>
        public int FollowBellMaxTimes;
        /// <summary>Near the reef cluster below this distance, m (open question: 8 m).</summary>
        public float ReefDistance;
        /// <summary>Halfway line when the distance to the lighthouse is this share of the distance when the crossing began (§3: 0.5).</summary>
        public float HalfwayFraction;
        /// <summary>"Almost there" at this share of the crossing's starting distance (§3: 0.25 ≈ the old 25 m of 106 m).</summary>
        public float AlmostThereFraction;
        /// <summary>"Almost there" never later than this distance to the lighthouse, m: the jetty tip is 20 m short of it (§3).</summary>
        public float AlmostThereMinDistance;
        /// <summary>Crossing: at most one automatic line per this many seconds; answers to the player are not limited (§3: 15 s).</summary>
        public float CrossingBeatCooldown;
        /// <summary>A stroke that moved the boat at least this far since the previous stroke counts as progress (idle check-ins wait), m.</summary>
        public float ProgressStrokeGain;
        /// <summary>"Rowing but not moving": this many strokes … (§2: 4).</summary>
        public int StuckStrokes;
        /// <summary>… within this many seconds … (§2: 8 s).</summary>
        public float StuckWindowSeconds;
        /// <summary>… that moved the boat less than this, m (§2: 1 m).</summary>
        public float StuckMaxGain;
        /// <summary>… while the bow turned less than this in total (left and right added up), degrees: steering on the spot is not being stuck (recommended 45°).</summary>
        public float StuckMaxTurn;
        /// <summary>Spinning: one-way heading change of at least this much … (§2: 270°).</summary>
        public float CircleDegrees;
        /// <summary>… within this many seconds, with side strokes only (§2: 10 s).</summary>
        public float CircleWindowSeconds;
        /// <summary>"Stuck" and "circle" lines are said again only after the boat moved this far from where they were said, m (§2: 5 m).</summary>
        public float RearmDistance;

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
            FollowBellRepeatSeconds = 30f,
            FollowBellMaxTimes = 3,
            ReefDistance = 8f,
            HalfwayFraction = 0.5f,
            AlmostThereFraction = 0.25f,
            AlmostThereMinDistance = 23f,
            CrossingBeatCooldown = 15f,
            ProgressStrokeGain = 0.25f,
            StuckStrokes = 4,
            StuckWindowSeconds = 8f,
            StuckMaxGain = 1f,
            StuckMaxTurn = 45f,
            CircleDegrees = 270f,
            CircleWindowSeconds = 10f,
            RearmDistance = 5f,
        };
    }
}
