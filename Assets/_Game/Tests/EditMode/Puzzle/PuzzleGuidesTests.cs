using System.Collections.Generic;
using NUnit.Framework;

namespace MyVrGame.Puzzle.Tests
{
    /// <summary>Lamp-room guide cards G02–G09: team sheet tab "guide" section B (shown when / hidden when), 06-ui-ux.md.</summary>
    public sealed class PuzzleGuidesTests
    {
        private PuzzleGuides guides;
        private List<string> shown;
        private List<string> done;
        private PuzzleGuideInput s;

        [SetUp]
        public void SetUp()
        {
            guides = new PuzzleGuides();
            shown = new List<string>();
            done = new List<string>();
            guides.Requested += id => shown.Add(id);
            guides.Done += id => done.Add(id);
            s = new PuzzleGuideInput();
        }

        private void Tick(float dt = 0.1f)
        {
            guides.Tick(s, dt);
        }

        [Test]
        public void PickUp_HandNearBeforeOpeningLine_NotShown()
        {
            s.HandNearGrabbable = true;
            Tick();
            CollectionAssert.IsEmpty(shown);
        }

        [Test]
        public void PickUp_AfterOpeningLineWhenHandNear_ShownOnceThenDoneOnGrab()
        {
            s.OpeningLineSaid = true;
            s.RadioSpeaking = true;
            s.HandNearGrabbable = true;
            Tick();
            CollectionAssert.IsEmpty(shown, "waits until the father has finished the opening line");
            s.RadioSpeaking = false;
            Tick();
            Tick();
            CollectionAssert.AreEqual(new[] { PuzzleGuides.PickUp }, shown);
            s.AnyHeld = true;
            Tick();
            CollectionAssert.AreEqual(new[] { PuzzleGuides.PickUp }, done);
        }

        [Test]
        public void PickUp_GrabbedBeforeItShowed_NeverShown()
        {
            s.AnyHeld = true;
            Tick();
            s.AnyHeld = false;
            s.OpeningLineSaid = true;
            s.HandNearGrabbable = true;
            Tick();
            CollectionAssert.DoesNotContain(shown, PuzzleGuides.PickUp);
            CollectionAssert.IsEmpty(done, "no done for a card that never showed");
        }

        [Test]
        public void OpenMatchbox_HeldOneSecond_ShownDoneWhenMatchTaken()
        {
            s.MatchboxHeld = true;
            Tick(0.5f);
            CollectionAssert.DoesNotContain(shown, PuzzleGuides.OpenMatchbox);
            Tick(0.5f);
            CollectionAssert.Contains(shown, PuzzleGuides.OpenMatchbox);
            s.MatchTaken = true;
            Tick();
            CollectionAssert.Contains(done, PuzzleGuides.OpenMatchbox);
        }

        [Test]
        public void OpenMatchbox_LetGoBeforeOneSecond_TimerRestarts()
        {
            s.MatchboxHeld = true;
            Tick(0.6f);
            s.MatchboxHeld = false;
            Tick(0.1f);
            s.MatchboxHeld = true;
            Tick(0.6f);
            CollectionAssert.DoesNotContain(shown, PuzzleGuides.OpenMatchbox);
        }

        [Test]
        public void StrikeMatch_MatchTaken_ShownDoneOnFirstStrike()
        {
            s.MatchTaken = true;
            Tick();
            CollectionAssert.Contains(shown, PuzzleGuides.StrikeMatch);
            s.Struck = true;
            Tick();
            CollectionAssert.Contains(done, PuzzleGuides.StrikeMatch);
        }

        [Test]
        public void Mirror_FirstGrab_ShownDoneOnRelease()
        {
            s.MirrorHeld = true;
            Tick();
            CollectionAssert.Contains(shown, PuzzleGuides.AngleMirror);
            CollectionAssert.DoesNotContain(done, PuzzleGuides.AngleMirror);
            s.MirrorHeld = false;
            Tick();
            CollectionAssert.Contains(done, PuzzleGuides.AngleMirror);
            s.MirrorHeld = true;
            Tick();
            Assert.AreEqual(1, shown.FindAll(id => id == PuzzleGuides.AngleMirror).Count, "once per run");
        }

        [Test]
        public void Mirror_WickLitWhileHeld_Done()
        {
            s.MirrorHeld = true;
            Tick();
            s.WickLit = true;
            Tick();
            CollectionAssert.Contains(done, PuzzleGuides.AngleMirror);
        }

        [Test]
        public void Ring_FirstGrab_ShownDoneWhenFirstRingLocks()
        {
            s.RingHeld = true;
            Tick();
            CollectionAssert.Contains(shown, PuzzleGuides.FitRing);
            s.RingLocked = true;
            Tick();
            CollectionAssert.Contains(done, PuzzleGuides.FitRing);
        }

        [Test]
        public void Lens_FirstGrab_ShownDoneOnReleaseOrLight()
        {
            s.LensHeld = true;
            Tick();
            CollectionAssert.Contains(shown, PuzzleGuides.TurnLens);
            s.Lit = true;
            Tick();
            CollectionAssert.Contains(done, PuzzleGuides.TurnLens);
        }

        [Test]
        public void Logbook_FirstGrab_ShownDoneWhenAPageTurns()
        {
            s.LogbookHeld = true;
            Tick();
            CollectionAssert.Contains(shown, PuzzleGuides.ReadLogbook);
            Tick();
            CollectionAssert.DoesNotContain(done, PuzzleGuides.ReadLogbook);
            s.LogbookPage = 1;
            Tick();
            CollectionAssert.Contains(done, PuzzleGuides.ReadLogbook);
        }

        [Test]
        public void MusicBox_KeyInReachBeforeWindLine_WaitsForTheLineAndSilence()
        {
            s.KeyInReach = true;
            Tick();
            CollectionAssert.DoesNotContain(shown, PuzzleGuides.WindMusicBox);
            s.WindLineSaid = true;
            s.RadioSpeaking = true;
            Tick();
            CollectionAssert.DoesNotContain(shown, PuzzleGuides.WindMusicBox);
            s.RadioSpeaking = false;
            Tick();
            CollectionAssert.Contains(shown, PuzzleGuides.WindMusicBox);
            s.KeepsakeOpened = true;
            Tick();
            CollectionAssert.Contains(done, PuzzleGuides.WindMusicBox);
        }

        [Test]
        public void Reset_NewRun_CardsShowAgain()
        {
            s.MatchTaken = true;
            Tick();
            guides.Reset();
            shown.Clear();
            Tick();
            CollectionAssert.Contains(shown, PuzzleGuides.StrikeMatch);
        }
    }
}
