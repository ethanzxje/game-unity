using NUnit.Framework;

namespace MyVrGame.Puzzle.Tests
{
    /// <summary>
    /// Where the lens' hole faces at load (02-gameplay.md §5, user 2026-12-12: the ring to fit is at a random position;
    /// lens turned to the sea in step 7). Yaw 0 = the door (+Z), the start beam (lens frame forward −X) is at 270°
    /// while the hole is at 0°, so the beam yaw is the hole yaw + 270°; the sea is at 180° (−Z).
    /// </summary>
    public sealed class LensHoleYawTests
    {
        private const float BeamMinusHole = 270f;
        private const float SeaYaw = 180f;
        private const float MinAway = 45f;

        [Test]
        public void Pick_NotRandom_TheHoleFacesTheDoor()
        {
            Assert.AreEqual(0f, LensHoleYaw.Pick(false, 123, BeamMinusHole, SeaYaw, MinAway), 1e-4f);
        }

        [Test]
        public void Pick_SameSeed_SameYaw()
        {
            float a = LensHoleYaw.Pick(true, 42, BeamMinusHole, SeaYaw, MinAway);
            float b = LensHoleYaw.Pick(true, 42, BeamMinusHole, SeaYaw, MinAway);
            Assert.AreEqual(a, b, 1e-4f);
        }

        [Test]
        public void Pick_ManySeeds_CoverTheWholeRoomNotOneSpot()
        {
            // Hole yaws land in all four quadrants of the circle and not all at the door.
            var quadrants = new bool[4];
            for (int seed = 1; seed <= 200; seed++)
            {
                float yaw = LensHoleYaw.Pick(true, seed, BeamMinusHole, SeaYaw, MinAway);
                Assert.That(yaw, Is.InRange(0f, 360f));
                quadrants[(int)(yaw / 90f) % 4] = true;
            }
            CollectionAssert.AreEqual(new[] { true, true, true, true }, quadrants);
        }

        [Test]
        public void Pick_ManySeeds_TheBeamNeverStartsNearTheSea()
        {
            // Step 7 must not be done already: the beam is always at least MinAway (> the 10° tolerance) from the sea.
            for (int seed = 1; seed <= 500; seed++)
            {
                float hole = LensHoleYaw.Pick(true, seed, BeamMinusHole, SeaYaw, MinAway);
                float beamToSea = LensHoleYaw.AngularDistance(hole + BeamMinusHole, SeaYaw);
                Assert.GreaterOrEqual(beamToSea, MinAway, $"seed {seed}: hole {hole}");
            }
        }

        [Test]
        public void Pick_NotRandom_TheBeamStartsNinetyDegreesFromTheSea()
        {
            float hole = LensHoleYaw.Pick(false, 1, BeamMinusHole, SeaYaw, MinAway);
            Assert.AreEqual(90f, LensHoleYaw.AngularDistance(hole + BeamMinusHole, SeaYaw), 1e-3f, "the vendor start: step 7 needs a 90° turn");
        }

        [Test]
        public void Pick_ImpossibleExclusion_FallsBackToTheBeamAwayFromTheSea()
        {
            float hole = LensHoleYaw.Pick(true, 5, BeamMinusHole, SeaYaw, 179f);
            Assert.GreaterOrEqual(LensHoleYaw.AngularDistance(hole + BeamMinusHole, SeaYaw), 179f);
        }

        [Test]
        public void BeamAwayFromSea_AngleWrapsAroundTheCircle()
        {
            // Hole at 80°: beam at 350°, the sea at 180° is 170° away; hole at 270°: beam at 180° = the sea.
            Assert.IsTrue(LensHoleYaw.BeamAwayFromSea(80f, BeamMinusHole, SeaYaw, MinAway));
            Assert.IsFalse(LensHoleYaw.BeamAwayFromSea(270f, BeamMinusHole, SeaYaw, MinAway));
            Assert.IsFalse(LensHoleYaw.BeamAwayFromSea(-85f, BeamMinusHole, SeaYaw, MinAway), "negative yaws wrap: -85° = 275°");
        }

        [TestCase(-90f, 270f)]
        [TestCase(360f, 0f)]
        [TestCase(725f, 5f)]
        public void Normalize_WrapsIntoZeroTo360(float input, float expected)
        {
            Assert.AreEqual(expected, LensHoleYaw.Normalize(input), 1e-3f);
        }

        [TestCase(10f, 350f, 20f)]
        [TestCase(0f, 180f, 180f)]
        [TestCase(90f, -90f, 180f)]
        public void AngularDistance_IsTheShortWayRound(float a, float b, float expected)
        {
            Assert.AreEqual(expected, LensHoleYaw.AngularDistance(a, b), 1e-3f);
        }
    }
}
