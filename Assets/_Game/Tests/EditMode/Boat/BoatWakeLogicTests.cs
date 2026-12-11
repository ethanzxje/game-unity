using MyVrGame.Boat;
using NUnit.Framework;

namespace MyVrGame.Boat.Tests
{
    public sealed class BoatWakeLogicTests
    {
        [Test]
        public void NoWakeAtOrBelow1ms()
        {
            var w = new BoatWakeLogic();
            for (int i = 0; i < 500; i++)
            {
                Assert.IsFalse(w.Step(1f, 1f / 72f, out _));
            }
        }

        [Test]
        public void Above1ms_PairEveryInterval_StrongerWhenFaster()
        {
            var w = new BoatWakeLogic(1f, 2.5f, 0.35f);
            int pairs = 0;
            float slow = 0f;
            for (int i = 0; i < 72; i++)
            {
                if (w.Step(1.2f, 1f / 72f, out float s))
                {
                    pairs++;
                    slow = s;
                }
            }
            Assert.That(pairs, Is.InRange(2, 3), "≈ 1 s / 0.35 s");
            var fast = new BoatWakeLogic(1f, 2.5f, 0.35f);
            float strong = 0f;
            for (int i = 0; i < 72; i++)
            {
                if (fast.Step(2.4f, 1f / 72f, out float s))
                {
                    strong = s;
                }
            }
            Assert.Greater(strong, slow);
        }
    }
}
