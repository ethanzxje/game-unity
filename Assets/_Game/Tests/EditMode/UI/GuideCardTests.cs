using NUnit.Framework;

namespace MyVrGame.UI.Tests
{
    // Requirements: team sheet tab "guide" section A (team-sheet/04-puzzle-controls-guide.md), docs/game/06-ui-ux.md
    // "Guide cards": one at a time, 0.3 s fades, ≥ 3 s on screen, once per run, re-show on demand, timeouts.
    public class GuideCardTests
    {
        private const float Dt = 1f / 72f;

        private static void Run(GuideCardQueue q, float seconds)
        {
            for (float t = 0f; t < seconds; t += Dt)
            {
                q.Tick(Dt);
            }
        }

        [Test]
        public void Request_ShowsCardWithFadeIn()
        {
            var q = new GuideCardQueue(new[] { 10f, 0f });
            Assert.IsTrue(q.Request(0, false));
            q.Tick(Dt);
            Assert.AreEqual(0, q.Current);
            Assert.AreEqual(GuidePhase.FadingIn, q.Phase);
            Run(q, GuideCardQueue.FadeSeconds + 0.05f);
            Assert.AreEqual(GuidePhase.Visible, q.Phase);
            Assert.AreEqual(1f, q.Alpha, 1e-5f);
        }

        [Test]
        public void Done_Immediately_StaysAtLeastThreeSeconds()
        {
            var q = new GuideCardQueue(new[] { 0f });
            q.Request(0, false);
            q.Tick(Dt);
            q.Done(0);
            Run(q, 2.9f);
            Assert.AreNotEqual(GuidePhase.FadingOut, q.Phase);
            Assert.AreEqual(0, q.Current);
            Run(q, 0.2f);
            Assert.AreEqual(GuidePhase.FadingOut, q.Phase);
        }

        [Test]
        public void Timeout_HidesCard()
        {
            var q = new GuideCardQueue(new[] { 10f });
            q.Request(0, false);
            q.Tick(Dt);
            Run(q, 9.9f);
            Assert.AreEqual(GuidePhase.Visible, q.Phase);
            Run(q, 0.2f + GuideCardQueue.FadeSeconds + 0.05f);
            Assert.AreEqual(-1, q.Current);
        }

        [Test]
        public void SecondRequest_WaitsUntilFirstFadedOut()
        {
            var q = new GuideCardQueue(new[] { 0f, 0f });
            q.Request(0, false);
            q.Tick(Dt);
            q.Request(1, false);
            q.Done(0);
            Run(q, 3.1f);
            Assert.AreEqual(0, q.Current, "card 0 is fading out, card 1 waits");
            Run(q, GuideCardQueue.FadeSeconds + 0.05f);
            Assert.AreEqual(1, q.Current);
        }

        [Test]
        public void SeenCard_NotShownAgain_UnlessForced()
        {
            var q = new GuideCardQueue(new[] { 0f });
            q.Request(0, false);
            q.Tick(Dt);
            q.Done(0);
            Run(q, 4f);
            Assert.AreEqual(-1, q.Current);
            Assert.IsFalse(q.Request(0, false));
            Assert.IsTrue(q.Request(0, true));
            q.Tick(Dt);
            Assert.AreEqual(0, q.Current);
            Assert.AreEqual(1, q.SeenCount, "seen list holds each card once");
        }

        [Test]
        public void DoneWhileQueued_DropsCard()
        {
            var q = new GuideCardQueue(new[] { 0f, 0f });
            q.Request(0, false);
            q.Request(1, false);
            q.Done(1);
            Assert.AreEqual(1, q.QueuedCount);
            q.Tick(Dt);
            Assert.AreEqual(0, q.Current);
            Assert.AreEqual(0, q.QueuedCount);
        }

        [Test]
        public void SeenOrder_FollowsShowOrder()
        {
            var q = new GuideCardQueue(new[] { 5f, 5f, 5f });
            q.Request(2, false);
            q.Tick(Dt);
            q.Request(0, false);
            Run(q, 6f);
            Assert.AreEqual(2, q.SeenCount);
            Assert.AreEqual(2, q.SeenAt(0));
            Assert.AreEqual(0, q.SeenAt(1));
        }

        [Test]
        public void ResetRun_ClearsSeenAndCurrent()
        {
            var q = new GuideCardQueue(new[] { 0f });
            q.Request(0, false);
            q.Tick(Dt);
            q.ResetRun();
            Assert.AreEqual(-1, q.Current);
            Assert.AreEqual(0, q.SeenCount);
            Assert.IsTrue(q.Request(0, false));
        }

        [Test]
        public void Request_UnknownOrDuplicate_Ignored()
        {
            var q = new GuideCardQueue(new[] { 0f });
            Assert.IsFalse(q.Request(5, false));
            Assert.IsTrue(q.Request(0, false));
            Assert.IsFalse(q.Request(0, true), "already queued");
        }

        [Test]
        public void HoldRelease_FiresOnlyAfterOneSecondHold()
        {
            var h = new HoldReleaseDetector(1f);
            for (int i = 0; i < 36; i++)
            {
                h.Update(true, Dt); // 0.5 s
            }
            Assert.IsFalse(h.Update(false, Dt), "released after 0.5 s");
            for (int i = 0; i < 80; i++)
            {
                h.Update(true, Dt); // 1.1 s
            }
            Assert.IsTrue(h.Update(false, Dt));
            Assert.IsFalse(h.Update(false, Dt), "fires once");
        }

        [Test]
        public void CardFollow_ShortLookAway_CardStays()
        {
            var f = new CardFollow();
            float yaw = 0f;
            for (int i = 0; i < 60; i++)
            {
                yaw = f.Update(yaw, 90f, Dt); // 0.83 s away
            }
            Assert.AreEqual(0f, yaw, 1e-5f);
            yaw = f.Update(yaw, 10f, Dt);
            Assert.AreEqual(0f, yaw, 1e-5f, "small head turns never move the card");
        }

        [Test]
        public void CardFollow_LongLookAway_SlidesAtLimitedSpeed()
        {
            var f = new CardFollow();
            float yaw = 0f;
            for (int i = 0; i < 80; i++)
            {
                yaw = f.Update(yaw, 90f, Dt); // 1.1 s away
            }
            Assert.IsTrue(f.Sliding);
            float before = yaw;
            yaw = f.Update(yaw, 90f, Dt);
            Assert.AreEqual(CardFollow.SlideDegreesPerSecond * Dt, yaw - before, 1e-4f);
            for (int i = 0; i < 200; i++)
            {
                yaw = f.Update(yaw, 90f, Dt);
            }
            Assert.AreEqual(90f, yaw, 1e-3f);
            Assert.IsFalse(f.Sliding);
        }
    }
}
