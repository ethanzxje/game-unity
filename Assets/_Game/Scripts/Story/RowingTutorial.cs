using System;
using UnityEngine;

namespace MyVrGame.Story
{
    /// <summary>
    /// Scenes 2–3 as plain state: the father's tutorial steps (grip → straight → turn → praise), the turn-around
    /// line when the bow faces away, the end of the tutorial scene after ~10 m and the crossing beats
    /// (02-gameplay.md §2–3, 03-content.md §2). Each scripted line plays once; turn-around and "follow the bell"
    /// re-arm when the bow points back at the lighthouse ("follow the bell" repeats every 30 s while still off course,
    /// at most 3 times). "Rowing but not moving" and "rowing in circles" are said once and re-arm after 5 m. In the
    /// crossing at most one automatic line per 15 s; halfway / almost there are measured from the distance to the
    /// lighthouse when the crossing began. Also tells which hint context applies (<see cref="HintContext"/>) and when a
    /// stroke really moved the boat (<see cref="Progressed"/>: the radio's idle check-in waits). Time comes in through
    /// <see cref="Tick"/>; no allocation after construction.
    /// </summary>
    public sealed class RowingTutorial
    {
        /// <summary>Spacing of the heading samples for the circle check, s (window 10 s → ~22 samples).</summary>
        private const float HeadingSampleSeconds = 0.45f;

        private readonly SeaRules rules;
        private TutorialStep step;
        private int straightStrokes;
        private int strokes;
        private float lastHeading;
        private float turnStartHeading;
        private float awayTimer;
        private bool awaySaid;
        private bool turnAroundContext;
        private float offTimer;
        private int followBellTimes;
        private float followBellRepeat;
        private bool finished;
        private bool reefSaid;
        private bool halfwaySaid;
        private bool almostSaid;
        private float crossingStartDistance;
        private float cooldown;
        private string context = "";

        // Time, position and unwrapped heading: strokes happen between ticks, at the last tick's values.
        private float clock;
        private bool hasPose;
        private float x;
        private float z;
        private float unwrapped;
        /// <summary>
        /// Sum of the heading changes between heading samples (every 0.45 s), either way, degrees: steering left and right
        /// does not cancel out, and frame-to-frame wobble from the waves is not summed.
        /// </summary>
        private float turned;
        private float turnedSampleHeading;
        private bool hasStroke;
        private float lastStrokeX;
        private float lastStrokeZ;

        // Last strokes (ring) for "rowing but not moving".
        private readonly float[] strokeTime;
        private readonly float[] strokeX;
        private readonly float[] strokeZ;
        private readonly float[] strokeTurned;
        private int strokeHead;
        private int strokeCount;
        private bool stuckArmed = true;
        private float stuckX;
        private float stuckZ;

        // Heading samples (ring) for "rowing in circles".
        private readonly float[] sampleTime;
        private readonly float[] sampleHeading;
        private int sampleHead;
        private int sampleCount;
        private float lastSampleTime = float.NegativeInfinity;
        private float lastSideStroke = float.NegativeInfinity;
        private float lastDoubleStroke = float.NegativeInfinity;
        private float lastStroke;
        private bool circleArmed = true;
        private float circleX;
        private float circleZ;

        public event Action<SeaBeat> Beat;
        public event Action<TutorialStep> StepChanged;
        public event Action TutorialFinished;

        /// <summary>A stroke moved the boat at least <see cref="SeaRules.ProgressStrokeGain"/> since the previous one.</summary>
        public event Action Progressed;

        /// <summary>The hint context changed (<see cref="HintContext"/>).</summary>
        public event Action<string> ContextChanged;

        public RowingTutorial(SeaRules rules)
        {
            this.rules = rules;
            int n = Mathf.Max(1, rules.StuckStrokes);
            strokeTime = new float[n];
            strokeX = new float[n];
            strokeZ = new float[n];
            strokeTurned = new float[n];
            int samples = Mathf.CeilToInt(Mathf.Max(1f, rules.CircleWindowSeconds) / HeadingSampleSeconds) + 2;
            sampleTime = new float[samples];
            sampleHeading = new float[samples];
        }

        public TutorialStep Step => step;
        public bool IsFinished => finished;
        public int Strokes => strokes;

        /// <summary>Time since the last stroke of either kind, s (scenario checks: no check-in while rowing).</summary>
        public float SecondsSinceStroke => strokes > 0 ? clock - lastStroke : float.PositiveInfinity;

        /// <summary>
        /// Line ids of the hints that apply now (02-gameplay.md §2, §10): the turn-around hints while the bow has not
        /// come back within <see cref="SeaRules.FacingBackAngle"/> after the turn-around line, else the crossing's after
        /// the tutorial, else the tutorial step's.
        /// </summary>
        public string HintContext => context;

        /// <summary>The player is seated in the boat: "take both oars".</summary>
        public void Start()
        {
            if (step != TutorialStep.NotStarted)
            {
                return;
            }
            SetStep(TutorialStep.Grip);
            Beat?.Invoke(SeaBeat.TakeOars);
        }

        /// <summary>Both oars completed a stroke together (a straight stroke).</summary>
        public void DoubleStroke()
        {
            strokes++;
            lastDoubleStroke = clock;
            if (step == TutorialStep.Straight)
            {
                straightStrokes++;
                if (straightStrokes >= rules.StraightStrokes)
                {
                    turnStartHeading = lastHeading;
                    SetStep(TutorialStep.Turn);
                    Beat?.Invoke(SeaBeat.TurnHowTo);
                }
            }
            Stroked();
        }

        /// <summary>One oar completed a stroke on its own (a turning stroke).</summary>
        public void SideStroke()
        {
            strokes++;
            lastSideStroke = clock;
            Stroked();
        }

        public void Tick(SeaInput input, float deltaTime)
        {
            if (step == TutorialStep.NotStarted)
            {
                return;
            }
            float dt = deltaTime > 0f ? deltaTime : 0f;
            clock += dt;
            if (cooldown > 0f)
            {
                cooldown -= dt;
            }
            UpdatePose(input);
            lastHeading = input.HeadingDegrees;
            switch (step)
            {
                case TutorialStep.Grip when input.BothOarsHeld:
                    SetStep(TutorialStep.Straight);
                    Beat?.Invoke(SeaBeat.GoStraight);
                    break;
                case TutorialStep.Turn when Mathf.Abs(Mathf.DeltaAngle(turnStartHeading, input.HeadingDegrees)) >= rules.TurnDegrees:
                    SetStep(TutorialStep.Praise);
                    break;
            }
            if (step == TutorialStep.Praise && strokes >= rules.PraiseStrokes)
            {
                SetStep(TutorialStep.Done);
                Beat?.Invoke(SeaBeat.Praise);
            }

            if (!finished && input.DistanceRowed >= rules.TutorialDistance)
            {
                finished = true;
                crossingStartDistance = input.DistanceToLighthouse;
                Beat?.Invoke(SeaBeat.ListenToBell);
                cooldown = rules.CrossingBeatCooldown;
                UpdateContext();
                TutorialFinished?.Invoke();
            }

            // Corrective lines first, then the story beats; in the crossing one line per cooldown.
            TurnAround(input, dt);
            Rearm();
            Circle();
            if (finished)
            {
                Crossing(input, dt);
            }
        }

        private void UpdatePose(SeaInput input)
        {
            if (hasPose)
            {
                unwrapped += Mathf.DeltaAngle(lastHeading, input.HeadingDegrees);
            }
            else
            {
                stuckX = circleX = input.PositionX;
                stuckZ = circleZ = input.PositionZ;
            }
            hasPose = true;
            x = input.PositionX;
            z = input.PositionZ;
            if (clock - lastSampleTime >= HeadingSampleSeconds - 1e-4f)
            {
                lastSampleTime = clock;
                turned += Mathf.Abs(unwrapped - turnedSampleHeading);
                turnedSampleHeading = unwrapped;
                sampleTime[sampleHead] = clock;
                sampleHeading[sampleHead] = unwrapped;
                sampleHead = (sampleHead + 1) % sampleTime.Length;
                if (sampleCount < sampleTime.Length)
                {
                    sampleCount++;
                }
            }
        }

        // Turn-around line: part of the teaching, scenes 2 and 3.
        private void TurnAround(SeaInput input, float dt)
        {
            if (input.AngleToLighthouse > rules.FacingAwayAngle)
            {
                awayTimer += dt;
                if (!awaySaid && awayTimer >= rules.FacingAwaySeconds && Say(SeaBeat.TurnAround))
                {
                    awaySaid = true;
                    turnAroundContext = true;
                    UpdateContext();
                }
                return;
            }
            awayTimer = 0f;
            if (input.AngleToLighthouse <= rules.FacingBackAngle)
            {
                awaySaid = false;
                if (turnAroundContext)
                {
                    turnAroundContext = false;
                    UpdateContext();
                }
            }
        }

        private void Stroked()
        {
            lastStroke = clock;
            if (!hasPose)
            {
                return;
            }
            if (hasStroke && Distance(x, z, lastStrokeX, lastStrokeZ) >= rules.ProgressStrokeGain)
            {
                Progressed?.Invoke();
            }
            hasStroke = true;
            lastStrokeX = x;
            lastStrokeZ = z;

            int n = strokeTime.Length;
            strokeTime[strokeHead] = clock;
            strokeX[strokeHead] = x;
            strokeZ[strokeHead] = z;
            strokeTurned[strokeHead] = turned;
            strokeHead = (strokeHead + 1) % n;
            if (strokeCount < n)
            {
                strokeCount++;
            }
            if (!stuckArmed || strokeCount < n)
            {
                return;
            }
            // strokeHead now points at the oldest of the last n strokes.
            int oldest = strokeHead;
            if (clock - strokeTime[oldest] <= rules.StuckWindowSeconds &&
                Distance(x, z, strokeX[oldest], strokeZ[oldest]) < rules.StuckMaxGain &&
                turned - strokeTurned[oldest] < rules.StuckMaxTurn &&
                Say(SeaBeat.RowStuck))
            {
                stuckArmed = false;
                stuckX = x;
                stuckZ = z;
            }
        }

        private void Rearm()
        {
            if (!stuckArmed && Distance(x, z, stuckX, stuckZ) >= rules.RearmDistance)
            {
                stuckArmed = true;
            }
            if (!circleArmed && Distance(x, z, circleX, circleZ) >= rules.RearmDistance)
            {
                circleArmed = true;
            }
        }

        // Spinning: one-way heading change ≥ 270° within 10 s, rowing on one side (no straight stroke in the window).
        private void Circle()
        {
            float since = clock - rules.CircleWindowSeconds;
            if (!circleArmed || lastSideStroke < since || lastDoubleStroke >= since)
            {
                return;
            }
            for (int i = 0; i < sampleCount; i++)
            {
                if (sampleTime[i] >= since - 1e-4f && Mathf.Abs(unwrapped - sampleHeading[i]) >= rules.CircleDegrees)
                {
                    if (Say(SeaBeat.RowCircle))
                    {
                        circleArmed = false;
                        circleX = x;
                        circleZ = z;
                    }
                    return;
                }
            }
        }

        private void Crossing(SeaInput input, float dt)
        {
            if (input.AngleToLighthouse > rules.OffCourseAngle)
            {
                offTimer += dt;
                if (followBellTimes == 0)
                {
                    if (offTimer >= rules.OffCourseSeconds && Say(SeaBeat.FollowTheBell))
                    {
                        followBellTimes = 1;
                        followBellRepeat = 0f;
                    }
                }
                else if (followBellTimes < rules.FollowBellMaxTimes)
                {
                    followBellRepeat += dt;
                    if (followBellRepeat >= rules.FollowBellRepeatSeconds && Say(SeaBeat.FollowTheBell))
                    {
                        followBellTimes++;
                        followBellRepeat = 0f;
                    }
                }
            }
            else
            {
                offTimer = 0f;
                followBellTimes = 0;
                followBellRepeat = 0f;
            }
            if (!reefSaid && input.DistanceToReef <= rules.ReefDistance && Say(SeaBeat.NearReef))
            {
                reefSaid = true;
            }
            float almostAt = Mathf.Max(crossingStartDistance * rules.AlmostThereFraction, rules.AlmostThereMinDistance);
            bool almostDue = input.DistanceToLighthouse <= almostAt;
            if (!halfwaySaid && almostDue)
            {
                // Still waiting for the cooldown when "almost there" is due: the halfway memory is out of date.
                halfwaySaid = true;
            }
            if (!halfwaySaid && input.DistanceToLighthouse <= crossingStartDistance * rules.HalfwayFraction &&
                Say(SeaBeat.Halfway))
            {
                halfwaySaid = true;
            }
            if (!almostSaid && almostDue && Say(SeaBeat.AlmostThere))
            {
                almostSaid = true;
            }
        }

        /// <summary>Plays <paramref name="beat"/> unless a crossing line played less than the cooldown ago.</summary>
        private bool Say(SeaBeat beat)
        {
            if (finished)
            {
                if (cooldown > 0f)
                {
                    return false;
                }
                cooldown = rules.CrossingBeatCooldown;
            }
            Beat?.Invoke(beat);
            return true;
        }

        private void SetStep(TutorialStep value)
        {
            step = value;
            StepChanged?.Invoke(value);
            UpdateContext();
        }

        private void UpdateContext()
        {
            string value = turnAroundContext ? SeaLineIds.TurnAroundContext
                : finished ? SeaLineIds.CrossingContext
                : SeaLineIds.Step(step);
            if (value != context)
            {
                context = value;
                ContextChanged?.Invoke(value);
            }
        }

        private static float Distance(float ax, float az, float bx, float bz)
        {
            float dx = ax - bx;
            float dz = az - bz;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}
