using NUnit.Framework;

namespace MyVrGame.Puzzle.Tests
{
    /// <summary>
    /// Which lens panels go missing (02-gameplay.md §5, user 2026-12-12: random 3 of N each load): only panels whose
    /// centre is 0.8–1.7 m above the floor (standing reach), at least 60° apart around the lens, same seed = same picks.
    /// </summary>
    public sealed class LensPanelPickerTests
    {
        private const float MinH = 0.8f;
        private const float MaxH = 1.7f;
        private const float Spread = 60f;

        /// <summary>The built lens: 12 bands 0.15 m apart from 1.07 m, 12 panels of 30° each, plus bands out of reach.</summary>
        private static LensPanelCandidate[] Lens()
        {
            var list = new System.Collections.Generic.List<LensPanelCandidate>();
            for (int band = 0; band < 8; band++)
            {
                for (int seg = 0; seg < 12; seg++)
                {
                    list.Add(new LensPanelCandidate { AzimuthDegrees = (seg + 0.5f) * 30f, HeightAboveFloor = 1.075f + band * 0.15f });
                }
            }
            return list.ToArray();
        }

        [Test]
        public void Pick_Lens_ReturnsThreeDistinctPanels()
        {
            int[] picks = LensPanelPicker.Pick(Lens(), 3, 7, MinH, MaxH, Spread);
            Assert.AreEqual(3, picks.Length);
            CollectionAssert.AllItemsAreUnique(picks);
        }

        [Test]
        public void Pick_SameSeed_SamePicks()
        {
            CollectionAssert.AreEqual(LensPanelPicker.Pick(Lens(), 3, 42, MinH, MaxH, Spread),
                LensPanelPicker.Pick(Lens(), 3, 42, MinH, MaxH, Spread));
        }

        [Test]
        public void Pick_ManySeeds_AlwaysWithinStandingReach()
        {
            LensPanelCandidate[] lens = Lens();
            for (int seed = 1; seed <= 300; seed++)
            {
                foreach (int i in LensPanelPicker.Pick(lens, 3, seed, MinH, MaxH, Spread))
                {
                    Assert.GreaterOrEqual(lens[i].HeightAboveFloor, MinH, $"seed {seed}");
                    Assert.LessOrEqual(lens[i].HeightAboveFloor, MaxH, $"seed {seed}");
                }
            }
        }

        [Test]
        public void Pick_ManySeeds_PicksAreSixtyDegreesApart()
        {
            LensPanelCandidate[] lens = Lens();
            for (int seed = 1; seed <= 300; seed++)
            {
                int[] p = LensPanelPicker.Pick(lens, 3, seed, MinH, MaxH, Spread);
                for (int a = 0; a < p.Length; a++)
                {
                    for (int b = a + 1; b < p.Length; b++)
                    {
                        float d = LensPanelPicker.AngularDistance(lens[p[a]].AzimuthDegrees, lens[p[b]].AzimuthDegrees);
                        Assert.GreaterOrEqual(d, Spread, $"seed {seed}: panels {p[a]} and {p[b]}");
                    }
                }
            }
        }

        [Test]
        public void Pick_DifferentSeeds_GiveDifferentPicks()
        {
            var seen = new System.Collections.Generic.HashSet<string>();
            for (int seed = 1; seed <= 20; seed++)
            {
                seen.Add(string.Join(",", LensPanelPicker.Pick(Lens(), 3, seed, MinH, MaxH, Spread)));
            }
            Assert.Greater(seen.Count, 10, "20 seeds should give mostly different picks");
        }

        [Test]
        public void Pick_NothingInReach_ReturnsNone()
        {
            var tooHigh = new[] { new LensPanelCandidate { AzimuthDegrees = 0f, HeightAboveFloor = 2.5f } };
            Assert.AreEqual(0, LensPanelPicker.Pick(tooHigh, 3, 1, MinH, MaxH, Spread).Length);
        }

        [Test]
        public void Pick_AllPanelsAtOneAzimuth_StillReturnsThreeByRelaxingTheSpread()
        {
            var column = new LensPanelCandidate[5];
            for (int i = 0; i < column.Length; i++)
            {
                column[i] = new LensPanelCandidate { AzimuthDegrees = 90f, HeightAboveFloor = 1f + i * 0.1f };
            }
            int[] picks = LensPanelPicker.Pick(column, 3, 5, MinH, MaxH, Spread);
            Assert.AreEqual(3, picks.Length);
            CollectionAssert.AllItemsAreUnique(picks);
        }

        [Test]
        public void AngularDistance_AcrossTheSeam_TakesTheShortWay()
        {
            Assert.AreEqual(20f, LensPanelPicker.AngularDistance(350f, 10f), 1e-3f);
            Assert.AreEqual(180f, LensPanelPicker.AngularDistance(0f, 180f), 1e-3f);
            Assert.AreEqual(30f, LensPanelPicker.AngularDistance(-170f, 160f), 1e-3f);
        }
    }
}
