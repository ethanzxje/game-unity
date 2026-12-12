using System;
using UnityEngine;

namespace MyVrGame.Story
{
    /// <summary>
    /// Scenes 2–3 as plain state: the father's tutorial steps (grip → straight → turn → praise), the turn-around
    /// line when the bow faces away, the end of the tutorial scene after ~10 m and the crossing beats
    /// (02-gameplay.md §2–3, 03-content.md §2). Each scripted line plays once; turn-around and "follow the bell"
    /// re-arm when the bow points back at the lighthouse.
    /// </summary>
    public sealed class RowingTutorial
    {
        private readonly SeaRules rules;
        private TutorialStep step;
        private int straightStrokes;
        private int strokes;
        private float lastHeading;
        private float turnStartHeading;
        private float awayTimer;
        private bool awaySaid;
        private float offTimer;
        private bool offSaid;
        private bool finished;
        private bool reefSaid;
        private bool halfwaySaid;
        private bool almostSaid;

        public event Action<SeaBeat> Beat;
        public event Action<TutorialStep> StepChanged;
        public event Action TutorialFinished;

        public RowingTutorial(SeaRules rules)
        {
            this.rules = rules;
        }

        public TutorialStep Step => step;
        public bool IsFinished => finished;
        public int Strokes => strokes;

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
        }

        /// <summary>One oar completed a stroke on its own (a turning stroke).</summary>
        public void SideStroke()
        {
            strokes++;
        }

        public void Tick(SeaInput input, float deltaTime)
        {
            if (step == TutorialStep.NotStarted)
            {
                return;
            }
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

            // Turn-around line: part of the teaching, scenes 2 and 3.
            if (input.AngleToLighthouse > rules.FacingAwayAngle)
            {
                awayTimer += deltaTime;
                if (!awaySaid && awayTimer >= rules.FacingAwaySeconds)
                {
                    awaySaid = true;
                    Beat?.Invoke(SeaBeat.TurnAround);
                }
            }
            else
            {
                awayTimer = 0f;
                if (input.AngleToLighthouse <= rules.FacingBackAngle)
                {
                    awaySaid = false;
                }
            }

            if (!finished && input.DistanceRowed >= rules.TutorialDistance)
            {
                finished = true;
                Beat?.Invoke(SeaBeat.ListenToBell);
                TutorialFinished?.Invoke();
            }
            if (finished)
            {
                Crossing(input, deltaTime);
            }
        }

        private void Crossing(SeaInput input, float deltaTime)
        {
            if (input.AngleToLighthouse > rules.OffCourseAngle)
            {
                offTimer += deltaTime;
                if (!offSaid && offTimer >= rules.OffCourseSeconds)
                {
                    offSaid = true;
                    Beat?.Invoke(SeaBeat.FollowTheBell);
                }
            }
            else
            {
                offTimer = 0f;
                offSaid = false;
            }
            if (!reefSaid && input.DistanceToReef <= rules.ReefDistance)
            {
                reefSaid = true;
                Beat?.Invoke(SeaBeat.NearReef);
            }
            if (!halfwaySaid && input.DistanceToLighthouse <= rules.HalfwayDistance)
            {
                halfwaySaid = true;
                Beat?.Invoke(SeaBeat.Halfway);
            }
            if (!almostSaid && input.DistanceToLighthouse <= rules.AlmostThereDistance)
            {
                almostSaid = true;
                Beat?.Invoke(SeaBeat.AlmostThere);
            }
        }

        private void SetStep(TutorialStep value)
        {
            step = value;
            StepChanged?.Invoke(value);
        }
    }
}
