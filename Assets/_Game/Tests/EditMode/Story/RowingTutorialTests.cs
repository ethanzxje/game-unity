using System.Collections.Generic;
using MyVrGame.Radio;
using MyVrGame.Story;
using NUnit.Framework;

namespace MyVrGame.Story.Tests
{
    /// <summary>Rowing tutorial (02-gameplay.md §2) and the crossing beats (03-content.md §2).</summary>
    public sealed class RowingTutorialTests
    {
        private RowingTutorial tutorial;
        private readonly List<SeaBeat> beats = new List<SeaBeat>();
        private int finished;
        private int progressed;
        private readonly List<string> contexts = new List<string>();

        [SetUp]
        public void SetUp()
        {
            tutorial = new RowingTutorial(SeaRules.Default);
            beats.Clear();
            finished = 0;
            tutorial.Beat += b => beats.Add(b);
            tutorial.TutorialFinished += () => finished++;
            progressed = 0;
            contexts.Clear();
            tutorial.Progressed += () => progressed++;
            tutorial.ContextChanged += c => contexts.Add(c);
        }

        /// <summary>One frame with the boat at (x, z) on the water; distance rowed = distance from the start at the origin.</summary>
        private void TickAt(float x, float z, float heading, float toLighthouse, float lighthouseDistance, float dt)
        {
            tutorial.Tick(new SeaInput
            {
                BothOarsHeld = true,
                HeadingDegrees = heading,
                AngleToLighthouse = toLighthouse,
                DistanceRowed = UnityEngine.Mathf.Sqrt(x * x + z * z),
                DistanceToLighthouse = lighthouseDistance,
                DistanceToReef = 100f,
                PositionX = x,
                PositionZ = z,
            }, dt);
        }

        private int Count(SeaBeat beat) => beats.FindAll(b => b == beat).Count;

        /// <summary>Tutorial done (10 m rowed) and the bell line's 15 s cooldown over: the crossing is quiet.</summary>
        private void StartCrossing()
        {
            tutorial.Start();
            TickAt(0f, 10f, 0f, 0f, 100f, 0.1f);
            TickAt(0f, 10f, 0f, 0f, 100f, 15f);
            beats.Clear();
            contexts.Clear();
        }

        private void Tick(bool held, float heading, float toLighthouse, float distance, float lighthouseDistance, float dt)
        {
            tutorial.Tick(new SeaInput
            {
                BothOarsHeld = held,
                HeadingDegrees = heading,
                AngleToLighthouse = toLighthouse,
                DistanceRowed = distance,
                DistanceToLighthouse = lighthouseDistance,
                DistanceToReef = 100f,
            }, dt);
        }

        [Test]
        public void Start_TakeBothOarsLineOnce()
        {
            tutorial.Start();
            Tick(false, 0f, 0f, 0f, 110f, 0.1f);
            CollectionAssert.AreEqual(new[] { SeaBeat.TakeOars }, beats);
            Assert.AreEqual(TutorialStep.Grip, tutorial.Step);
        }

        [Test]
        public void BothOarsHeld_StraightLine()
        {
            tutorial.Start();
            Tick(true, 0f, 0f, 0f, 110f, 0.1f);
            Assert.AreEqual(SeaBeat.GoStraight, beats[beats.Count - 1]);
            Assert.AreEqual(TutorialStep.Straight, tutorial.Step);
        }

        [Test]
        public void ThreeStraightStrokes_TurnLine()
        {
            tutorial.Start();
            Tick(true, 0f, 0f, 0f, 110f, 0.1f);
            tutorial.DoubleStroke();
            tutorial.DoubleStroke();
            Assert.AreEqual(TutorialStep.Straight, tutorial.Step);
            tutorial.DoubleStroke();
            Assert.AreEqual(TutorialStep.Turn, tutorial.Step);
            Assert.AreEqual(SeaBeat.TurnHowTo, beats[beats.Count - 1]);
        }

        [Test]
        public void Turn_HeadingChangedThirtyDegrees_DoneThenPraiseAfterSixStrokes()
        {
            tutorial.Start();
            Tick(true, 0f, 0f, 0f, 110f, 0.1f);
            for (int i = 0; i < 3; i++) tutorial.DoubleStroke();
            Tick(true, 29f, 0f, 3f, 107f, 0.1f);
            Assert.AreEqual(TutorialStep.Turn, tutorial.Step);
            Tick(true, -1f + 31f, 0f, 3f, 107f, 0.1f);
            Assert.AreEqual(TutorialStep.Praise, tutorial.Step);
            for (int i = 0; i < 3; i++) tutorial.SideStroke();
            Tick(true, 30f, 0f, 4f, 106f, 0.1f);
            Assert.AreEqual(1, beats.FindAll(b => b == SeaBeat.Praise).Count);
            Assert.AreEqual(TutorialStep.Done, tutorial.Step);
        }

        [Test]
        public void Turn_HeadingWrapsAround_StillMeasured()
        {
            tutorial.Start();
            Tick(true, 350f, 0f, 0f, 110f, 0.1f);
            for (int i = 0; i < 3; i++) tutorial.DoubleStroke();
            Tick(true, 350f, 0f, 3f, 107f, 0.1f);
            Tick(true, 21f, 0f, 3f, 107f, 0.1f);
            Assert.AreEqual(TutorialStep.Praise, tutorial.Step);
        }

        [Test]
        public void FacingAwayTenSeconds_TurnAroundLine_ThenRearmsAfterFacingBack()
        {
            tutorial.Start();
            Tick(true, 0f, 0f, 0f, 110f, 0.1f);
            Tick(true, 0f, 120f, 1f, 109f, 9.9f);
            CollectionAssert.DoesNotContain(beats, SeaBeat.TurnAround);
            Tick(true, 0f, 120f, 1f, 109f, 0.2f);
            Assert.AreEqual(1, beats.FindAll(b => b == SeaBeat.TurnAround).Count);
            Tick(true, 0f, 120f, 1f, 109f, 20f);
            Assert.AreEqual(1, beats.FindAll(b => b == SeaBeat.TurnAround).Count, "once per time facing away");
            Tick(true, 0f, 10f, 1f, 109f, 0.1f);
            Tick(true, 0f, 120f, 1f, 109f, 10.1f);
            Assert.AreEqual(2, beats.FindAll(b => b == SeaBeat.TurnAround).Count);
        }

        [Test]
        public void TenMetresRowed_TutorialFinishedOnceAndBellLine()
        {
            tutorial.Start();
            Tick(true, 0f, 0f, 9.9f, 100f, 0.1f);
            Assert.AreEqual(0, finished);
            Tick(true, 0f, 0f, 10f, 100f, 0.1f);
            Tick(true, 0f, 0f, 11f, 99f, 0.1f);
            Assert.AreEqual(1, finished);
            Assert.AreEqual(1, beats.FindAll(b => b == SeaBeat.ListenToBell).Count);
        }

        // 02-gameplay.md §3 (goal A5): halfway and "almost there" come from the distance when the crossing starts
        // (lighthouse 1 is 105–140 m away), not from a fixed 55 m.
        [Test]
        public void Crossing_HalfwayAndAlmostThere_Once()
        {
            tutorial.Start();
            Tick(true, 0f, 0f, 10f, 100f, 0.1f);
            Tick(true, 0f, 0f, 49f, 51f, 15f);
            CollectionAssert.DoesNotContain(beats, SeaBeat.Halfway);
            Tick(true, 0f, 0f, 50f, 50f, 0.1f);
            Tick(true, 0f, 0f, 51f, 49f, 0.1f);
            Tick(true, 0f, 0f, 74f, 26f, 15f);
            CollectionAssert.DoesNotContain(beats, SeaBeat.AlmostThere);
            Tick(true, 0f, 0f, 75f, 25f, 0.1f);
            Tick(true, 0f, 0f, 76f, 24f, 0.1f);
            Assert.AreEqual(1, beats.FindAll(b => b == SeaBeat.Halfway).Count);
            Assert.AreEqual(1, beats.FindAll(b => b == SeaBeat.AlmostThere).Count);
        }

        [Test]
        public void Crossing_FarLighthouse_HalfwayAtHalfTheStartingDistance()
        {
            tutorial.Start();
            Tick(true, 0f, 0f, 10f, 130f, 0.1f);
            Tick(true, 0f, 0f, 64f, 66f, 15f);
            CollectionAssert.DoesNotContain(beats, SeaBeat.Halfway, "a fixed 55 m would be far past the middle");
            Tick(true, 0f, 0f, 65f, 65f, 0.1f);
            Assert.Contains(SeaBeat.Halfway, beats);
            Tick(true, 0f, 0f, 97f, 33f, 15f);
            CollectionAssert.DoesNotContain(beats, SeaBeat.AlmostThere);
            Tick(true, 0f, 0f, 97.5f, 32.5f, 0.1f);
            Assert.Contains(SeaBeat.AlmostThere, beats);
        }

        [Test]
        public void Crossing_NearLighthouse_AlmostThereNotAfterTheJetty()
        {
            tutorial.Start();
            Tick(true, 0f, 0f, 10f, 85f, 0.1f);
            Tick(true, 0f, 0f, 50f, 42.5f, 15f);
            Tick(true, 0f, 0f, 60f, 23.5f, 15f);
            CollectionAssert.DoesNotContain(beats, SeaBeat.AlmostThere);
            Tick(true, 0f, 0f, 61f, 23f, 0.1f);
            Assert.Contains(SeaBeat.AlmostThere, beats, "never later than 23 m: the jetty tip is 20 m short of the lighthouse");
        }

        [Test]
        public void Crossing_OffCourseLong_FollowTheBell()
        {
            tutorial.Start();
            Tick(true, 0f, 0f, 10f, 100f, 0.1f);
            Tick(true, 0f, 45f, 12f, 98f, SeaRules.Default.OffCourseSeconds + 0.1f);
            Assert.Contains(SeaBeat.FollowTheBell, beats);
        }

        [Test]
        public void Crossing_NearReef_RowSlowlyOnce()
        {
            tutorial.Start();
            Tick(true, 0f, 0f, 10f, 100f, 0.1f);
            // The bell line just played: the reef line waits out the 15 s beat cooldown (goal C9).
            tutorial.Tick(new SeaInput { BothOarsHeld = true, DistanceRowed = 50f, DistanceToLighthouse = 60f, DistanceToReef = 7f }, 15f);
            tutorial.Tick(new SeaInput { BothOarsHeld = true, DistanceRowed = 51f, DistanceToLighthouse = 59f, DistanceToReef = 6f }, 0.1f);
            Assert.AreEqual(1, beats.FindAll(b => b == SeaBeat.NearReef).Count);
        }

        [Test]
        public void Docking_CloseAndSlow_DocksOnce()
        {
            var dock = new DockingCheck(1.5f, 0.8f);
            Assert.IsFalse(dock.Update(1.6f, 0.5f));
            Assert.IsFalse(dock.Update(1.4f, 0.9f));
            Assert.IsTrue(dock.Update(1.5f, 0.8f));
            Assert.IsFalse(dock.Update(1.0f, 0.1f));
            Assert.IsTrue(dock.Docked);
        }

        // 02-gameplay.md §4: auto-dock when the bow is within 1.5 m of the jetty — its end or its side.
        [Test]
        public void BowToJetty_BowAlongsideDeck_MeasuredToTheSideNotTheTip()
        {
            float d = DockingCheck.BowToJetty(new UnityEngine.Vector3(2.2f, 0f, 5f), UnityEngine.Vector3.zero, UnityEngine.Vector3.forward, 10f, 1f);
            Assert.AreEqual(1.2f, d, 1e-4f);
        }

        [Test]
        public void BowToJetty_BowOffTheTip_MeasuredToTheTipEdge()
        {
            float d = DockingCheck.BowToJetty(new UnityEngine.Vector3(0f, 0f, -3f), UnityEngine.Vector3.zero, UnityEngine.Vector3.forward, 10f, 1f);
            Assert.AreEqual(2f, d, 1e-4f);
        }

        [Test]
        public void BowToJetty_BowPastTheIslandEnd_MeasuredToTheEnd()
        {
            float d = DockingCheck.BowToJetty(new UnityEngine.Vector3(0f, 0f, 14f), UnityEngine.Vector3.zero, UnityEngine.Vector3.forward, 10f, 1f);
            Assert.AreEqual(3f, d, 1e-4f);
        }

        // ---- Goal A1: the turn-around hint context ends when the bow points back (02-gameplay.md §2 step 5, §10).

        [Test]
        public void TurnAround_BowBackDuringCrossing_ContextBackToCrossing()
        {
            StartCrossing();
            TickAt(0f, 12f, 0f, 120f, 98f, 10.1f);
            Assert.AreEqual(1, Count(SeaBeat.TurnAround));
            Assert.AreEqual(SeaLineIds.TurnAroundContext, tutorial.HintContext);
            TickAt(0f, 12f, 0f, 25f, 98f, 0.1f);
            Assert.AreEqual(SeaLineIds.CrossingContext, tutorial.HintContext);
            CollectionAssert.AreEqual(new[] { SeaLineIds.TurnAroundContext, SeaLineIds.CrossingContext }, contexts);
        }

        [Test]
        public void TurnAround_BowBackDuringTutorial_ContextBackToTheStep()
        {
            tutorial.Start();
            TickAt(0f, 0f, 0f, 0f, 110f, 0.1f);
            Assert.AreEqual(SeaLineIds.Step(TutorialStep.Straight), tutorial.HintContext);
            TickAt(0f, 1f, 0f, 120f, 109f, 10.1f);
            Assert.AreEqual(SeaLineIds.TurnAroundContext, tutorial.HintContext);
            TickAt(0f, 1f, 0f, 20f, 109f, 0.1f);
            Assert.AreEqual(SeaLineIds.Step(TutorialStep.Straight), tutorial.HintContext);
        }

        [Test]
        public void TurnAround_StillBetweenBackAndAwayAngles_KeepsTurnAroundContext()
        {
            StartCrossing();
            TickAt(0f, 12f, 0f, 120f, 98f, 10.1f);
            TickAt(0f, 12f, 0f, 60f, 98f, 0.1f);
            Assert.AreEqual(SeaLineIds.TurnAroundContext, tutorial.HintContext, "not pointing back yet (> 30°)");
        }

        [Test]
        public void WhatNext_OnCourseAfterTurningBack_NoTurnAroundHint()
        {
            var hints = new HintSystem(HintRules.Default);
            tutorial.ContextChanged += c => hints.SetStep(c, false);
            StartCrossing();
            hints.SetStep(tutorial.HintContext, false);
            TickAt(0f, 12f, 0f, 120f, 98f, 10.1f);
            TickAt(0f, 12f, 0f, 5f, 98f, 0.1f);
            RadioReply reply = hints.Ask(Intent.I02WhatNext);
            Assert.AreEqual(ReplyKind.Hint, reply.Kind);
            Assert.AreEqual(SeaLineIds.CrossingContext, reply.Step);
        }

        // ---- Goal A2: strokes that move the boat are progress (02-gameplay.md §10: idle check-ins wait while rowing).

        [Test]
        public void Stroke_MovedTheBoat_RaisesProgress()
        {
            tutorial.Start();
            TickAt(0f, 0f, 0f, 0f, 110f, 0.1f);
            tutorial.DoubleStroke();
            TickAt(0f, 1.5f, 0f, 0f, 109f, 2f);
            tutorial.DoubleStroke();
            TickAt(0f, 3f, 0f, 0f, 108f, 2f);
            tutorial.SideStroke();
            Assert.AreEqual(2, progressed, "the 2nd and 3rd strokes each moved the boat 1.5 m");
        }

        [Test]
        public void Stroke_BoatDidNotMove_NoProgress()
        {
            tutorial.Start();
            TickAt(0f, 0f, 0f, 0f, 110f, 0.1f);
            tutorial.DoubleStroke();
            TickAt(0f, 0.1f, 0f, 0f, 110f, 2f);
            tutorial.DoubleStroke();
            Assert.AreEqual(0, progressed);
        }

        [Test]
        public void RowingEveryTwoSeconds_HintSystemNeverChecksIn()
        {
            var hints = new HintSystem(HintRules.Default);
            hints.SetStep(SeaLineIds.Step(TutorialStep.Straight), false);
            tutorial.Progressed += hints.Progress;
            tutorial.Start();
            int checkIns = 0;
            for (int i = 0; i < 30; i++)
            {
                TickAt(0f, i * 0.3f, 0f, 0f, 110f, 2f);
                if (hints.Tick(2f))
                {
                    checkIns++;
                }
                tutorial.DoubleStroke();
            }
            Assert.AreEqual(0, checkIns, "60 s of rowing");
        }

        // ---- Goal A3: rowing but not moving, and spinning (02-gameplay.md §2).

        [Test]
        public void FourStrokesInEightSeconds_LessThanOneMetre_StuckLineOnce()
        {
            tutorial.Start();
            TickAt(0f, 0f, 0f, 0f, 110f, 0.1f);
            for (int i = 0; i < 4; i++)
            {
                TickAt(0f, i * 0.2f, 0f, 0f, 110f, 2f);
                tutorial.DoubleStroke();
            }
            Assert.AreEqual(1, Count(SeaBeat.RowStuck));
            for (int i = 0; i < 8; i++)
            {
                TickAt(0.1f, 0.7f, 0f, 0f, 110f, 2f);
                tutorial.DoubleStroke();
            }
            Assert.AreEqual(1, Count(SeaBeat.RowStuck), "once, until the boat has moved 5 m");
        }

        [Test]
        public void Stuck_AfterFiveMetres_SaidAgain()
        {
            tutorial.Start();
            TickAt(0f, 0f, 0f, 0f, 110f, 0.1f);
            for (int i = 0; i < 4; i++)
            {
                TickAt(0f, 0f, 0f, 0f, 110f, 2f);
                tutorial.DoubleStroke();
            }
            TickAt(0f, 4.9f, 0f, 0f, 105f, 2f);
            for (int i = 0; i < 4; i++)
            {
                TickAt(0f, 4.9f, 0f, 0f, 105f, 2f);
                tutorial.DoubleStroke();
            }
            Assert.AreEqual(1, Count(SeaBeat.RowStuck), "4.9 m is not enough to re-arm");
            TickAt(0f, 5.1f, 0f, 0f, 105f, 2f);
            for (int i = 0; i < 4; i++)
            {
                TickAt(0f, 5.1f, 0f, 0f, 105f, 2f);
                tutorial.DoubleStroke();
            }
            Assert.AreEqual(2, Count(SeaBeat.RowStuck));
        }

        [Test]
        public void FourStrokes_MovingOneMetreOrMore_NotStuck()
        {
            tutorial.Start();
            TickAt(0f, 0f, 0f, 0f, 110f, 0.1f);
            for (int i = 0; i < 4; i++)
            {
                TickAt(0f, i * 0.4f, 0f, 0f, 110f, 2f);
                tutorial.DoubleStroke();
            }
            CollectionAssert.DoesNotContain(beats, SeaBeat.RowStuck);
        }

        [Test]
        public void PivotingLeftAndRightOnTheSpot_NotStuck()
        {
            tutorial.Start();
            TickAt(0f, 0f, 0f, 0f, 110f, 0.1f);
            for (int i = 0; i < 8; i++)
            {
                TickAt(0f, 0f, i % 2 == 0 ? 30f : -30f, 0f, 110f, 2f);
                tutorial.DoubleStroke();
            }
            CollectionAssert.DoesNotContain(beats, SeaBeat.RowStuck, "steering on the spot (e.g. at the jetty) is not being stuck");
        }

        [Test]
        public void FourSlowStrokes_OverEightSeconds_NotStuck()
        {
            tutorial.Start();
            TickAt(0f, 0f, 0f, 0f, 110f, 0.1f);
            for (int i = 0; i < 4; i++)
            {
                TickAt(0f, 0f, 0f, 0f, 110f, 3f);
                tutorial.DoubleStroke();
            }
            CollectionAssert.DoesNotContain(beats, SeaBeat.RowStuck);
        }

        [Test]
        public void OneSide_TurningThreeHundredDegreesInTenSeconds_CircleLineOnce()
        {
            tutorial.Start();
            TickAt(0f, 0f, 0f, 0f, 110f, 0.1f);
            float heading = 0f;
            for (int i = 0; i < 40; i++)
            {
                heading += 15f;
                TickAt(0f, 0.5f, heading, 0f, 110f, 0.5f);
                if (i % 4 == 0)
                {
                    tutorial.SideStroke();
                }
            }
            Assert.AreEqual(1, Count(SeaBeat.RowCircle));
            CollectionAssert.DoesNotContain(beats, SeaBeat.RowStuck);
        }

        [Test]
        public void TurningBack_AndForth_NoCircle()
        {
            tutorial.Start();
            TickAt(0f, 0f, 0f, 0f, 110f, 0.1f);
            for (int i = 0; i < 40; i++)
            {
                float heading = (i % 8 < 4 ? i % 8 : 8 - i % 8) * 40f;
                TickAt(0f, 0.5f, heading, 0f, 110f, 0.5f);
                if (i % 4 == 0)
                {
                    tutorial.SideStroke();
                }
            }
            CollectionAssert.DoesNotContain(beats, SeaBeat.RowCircle);
        }

        [Test]
        public void SlowTurn_TwoHundredSeventyDegreesOverTwentySeconds_NoCircle()
        {
            tutorial.Start();
            TickAt(0f, 0f, 0f, 0f, 110f, 0.1f);
            for (int i = 0; i < 40; i++)
            {
                TickAt(0f, 0.5f, (i + 1) * 7f, 0f, 110f, 0.5f);
                if (i % 4 == 0)
                {
                    tutorial.SideStroke();
                }
            }
            CollectionAssert.DoesNotContain(beats, SeaBeat.RowCircle);
        }

        [Test]
        public void Circle_AfterFiveMetres_SaidAgain()
        {
            tutorial.Start();
            TickAt(0f, 0f, 0f, 0f, 110f, 0.1f);
            float heading = 0f;
            for (int i = 0; i < 24; i++)
            {
                heading += 15f;
                TickAt(0f, 0f, heading, 0f, 110f, 0.5f);
                if (i % 4 == 0) tutorial.SideStroke();
            }
            Assert.AreEqual(1, Count(SeaBeat.RowCircle));
            TickAt(0f, 6f, heading, 0f, 104f, 0.5f);
            for (int i = 0; i < 24; i++)
            {
                heading += 15f;
                TickAt(0f, 6f, heading, 0f, 104f, 0.5f);
                if (i % 4 == 0) tutorial.SideStroke();
            }
            Assert.AreEqual(2, Count(SeaBeat.RowCircle));
        }

        // ---- Goal A4: "follow the bell" repeats while still off course (02-gameplay.md §3).

        [Test]
        public void OffCourse_StillOff_FollowTheBellEveryThirtySeconds_AtMostThreeTimes()
        {
            StartCrossing();
            TickAt(0f, 12f, 0f, 45f, 98f, 20.1f);
            Assert.AreEqual(1, Count(SeaBeat.FollowTheBell));
            TickAt(0f, 12f, 0f, 45f, 98f, 29.8f);
            Assert.AreEqual(1, Count(SeaBeat.FollowTheBell));
            TickAt(0f, 12f, 0f, 45f, 98f, 0.3f);
            Assert.AreEqual(2, Count(SeaBeat.FollowTheBell));
            TickAt(0f, 12f, 0f, 45f, 98f, 30.1f);
            Assert.AreEqual(3, Count(SeaBeat.FollowTheBell));
            TickAt(0f, 12f, 0f, 45f, 98f, 30.1f);
            TickAt(0f, 12f, 0f, 45f, 98f, 30.1f);
            Assert.AreEqual(3, Count(SeaBeat.FollowTheBell), "at most 3 times");
        }

        [Test]
        public void OffCourse_BackOnCourse_RepeatsStop_NextStretchStartsAgain()
        {
            StartCrossing();
            TickAt(0f, 12f, 0f, 45f, 98f, 20.1f);
            TickAt(0f, 12f, 0f, 10f, 98f, 0.1f);
            TickAt(0f, 12f, 0f, 10f, 98f, 40f);
            Assert.AreEqual(1, Count(SeaBeat.FollowTheBell), "on course: no repeat");
            TickAt(0f, 12f, 0f, 45f, 98f, 20.1f);
            Assert.AreEqual(2, Count(SeaBeat.FollowTheBell));
        }

        // ---- Goal C9: at most one automatic line per 15 s in the crossing.

        [Test]
        public void Crossing_TwoBeatsDueTogether_SecondWaitsFifteenSeconds()
        {
            StartCrossing();
            tutorial.Tick(new SeaInput { BothOarsHeld = true, DistanceRowed = 50f, DistanceToLighthouse = 50f, DistanceToReef = 7f, PositionZ = 50f }, 0.1f);
            Assert.AreEqual(1, beats.Count, "reef and halfway due at once: one line");
            tutorial.Tick(new SeaInput { BothOarsHeld = true, DistanceRowed = 50f, DistanceToLighthouse = 50f, DistanceToReef = 7f, PositionZ = 50f }, 14.8f);
            Assert.AreEqual(1, beats.Count);
            tutorial.Tick(new SeaInput { BothOarsHeld = true, DistanceRowed = 50f, DistanceToLighthouse = 50f, DistanceToReef = 7f, PositionZ = 50f }, 0.3f);
            Assert.AreEqual(2, beats.Count);
            CollectionAssert.AreEquivalent(new[] { SeaBeat.NearReef, SeaBeat.Halfway }, beats);
        }

        [Test]
        public void Crossing_HalfwayStillWaiting_WhenAlmostThereIsDue_HalfwaySkipped()
        {
            StartCrossing();
            TickAt(0f, 60f, 0f, 45f, 50f, 20.1f);
            Assert.AreEqual(1, Count(SeaBeat.FollowTheBell));
            TickAt(0f, 80f, 0f, 0f, 24f, 1f);
            TickAt(0f, 80f, 0f, 0f, 24f, 15f);
            CollectionAssert.DoesNotContain(beats, SeaBeat.Halfway, "out of date once almost there");
            Assert.AreEqual(1, Count(SeaBeat.AlmostThere));
        }
    }
}
