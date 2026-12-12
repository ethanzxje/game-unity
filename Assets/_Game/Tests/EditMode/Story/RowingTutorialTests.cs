using System.Collections.Generic;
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

        [SetUp]
        public void SetUp()
        {
            tutorial = new RowingTutorial(SeaRules.Default);
            beats.Clear();
            finished = 0;
            tutorial.Beat += b => beats.Add(b);
            tutorial.TutorialFinished += () => finished++;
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

        [Test]
        public void Crossing_HalfwayAndAlmostThere_Once()
        {
            tutorial.Start();
            Tick(true, 0f, 0f, 10f, 100f, 0.1f);
            Tick(true, 0f, 0f, 55f, 55f, 0.1f);
            Tick(true, 0f, 0f, 56f, 54f, 0.1f);
            Tick(true, 0f, 0f, 90f, 25f, 0.1f);
            Tick(true, 0f, 0f, 91f, 24f, 0.1f);
            Assert.AreEqual(1, beats.FindAll(b => b == SeaBeat.Halfway).Count);
            Assert.AreEqual(1, beats.FindAll(b => b == SeaBeat.AlmostThere).Count);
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
            tutorial.Tick(new SeaInput { BothOarsHeld = true, DistanceRowed = 50f, DistanceToLighthouse = 60f, DistanceToReef = 7f }, 0.1f);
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
    }
}
