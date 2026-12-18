using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Environment.Tests
{
    // 04-art-direction.md "Sea1 Showcase", vegetation: ground cover in patches, budgeted against the 1.40 ms row.
    public class GroundCoverScatterTests
    {
        private static List<(Vector3, Vector3)> Flat(float y, float size, float step, Vector3 normal)
        {
            var list = new List<(Vector3, Vector3)>();
            for (float x = 0f; x < size; x += step)
            for (float z = 0f; z < size; z += step)
                list.Add((new Vector3(x, y, z), normal));
            return list;
        }

        [Test]
        public void Place_MossFollowsTheSlopeWhileStemsLeanUpright()
        {
            Vector3 slope = Quaternion.Euler(0, 0, 28) * Vector3.up;
            var tufts = GroundCoverScatter.Place(Flat(3f, 10f, .12f, slope), 7);
            Assert.IsNotEmpty(tufts);
            foreach (var t in tufts)
            {
                Assert.Less((slope - t.Normal).sqrMagnitude, 1e-8f);
                Assert.AreEqual(14f, Vector3.Angle(Vector3.up, t.Up), .001f);
            }
        }

        [Test]
        public void Place_SameSeed_SameTufts()
        {
            var samples = Flat(3f, 20f, .2f, Vector3.up);
            var a = GroundCoverScatter.Place(samples, 7);
            var b = GroundCoverScatter.Place(samples, 7);
            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++) Assert.AreEqual(a[i].Position, b[i].Position);
            var c = GroundCoverScatter.Place(samples, 8);
            int same = 0;
            var seen = new HashSet<Vector3>();
            foreach (var t in a) seen.Add(t.Position);
            foreach (var t in c) if (seen.Contains(t.Position)) same++;
            Assert.That(same, Is.LessThan(Mathf.Max(a.Count, c.Count) * .8f), "another seed gives another layout");
        }

        [Test]
        public void Place_AtMostOneTuftPerCellOfArea()
        {
            // The grid is shifted by the seed, so count cells of area: a 20 m square holds at most (20 / cell + 1)^2.
            var tufts = GroundCoverScatter.Place(Flat(3f, 20f, .1f, Vector3.up), 1);
            int cells = Mathf.CeilToInt(20f / GroundCoverScatter.CellSize) + 1;
            Assert.That(tufts.Count, Is.InRange(1, cells * cells));
        }

        [Test]
        public void Place_KeepsTuftsAtLeastMinSpacingApart()
        {
            var tufts = GroundCoverScatter.Place(Flat(3f, 12f, .05f, Vector3.up), 2);
            Assert.That(tufts.Count, Is.GreaterThan(50));
            for (int i = 0; i < tufts.Count; i++)
            for (int j = i + 1; j < tufts.Count; j++)
            {
                Vector3 d = tufts[i].Position - tufts[j].Position;
                Assert.That(new Vector2(d.x, d.z).magnitude, Is.GreaterThanOrEqualTo(GroundCoverScatter.MinSpacing - 1e-4f));
            }
        }

        [Test]
        public void Place_SkipsSteepGroundAndTheSprayZone()
        {
            Assert.IsNotEmpty(GroundCoverScatter.Place(Flat(GroundCoverScatter.MinHeightAboveSea, 4f, .2f, Vector3.up), 1));
            Vector3 steep = Quaternion.Euler(45f, 0f, 0f) * Vector3.up;
            Assert.AreEqual(0, GroundCoverScatter.Place(Flat(3f, 10f, .2f, steep), 1).Count);
            Assert.AreEqual(0, GroundCoverScatter.Place(Flat(GroundCoverScatter.MinHeightAboveSea - .1f, 10f, .2f, Vector3.up), 1).Count);
        }

        [Test]
        public void Place_OverBudget_StopsAtTheCapAndThinsEvenly()
        {
            var tufts = GroundCoverScatter.Place(Flat(3f, 100f, .25f, Vector3.up), 3);
            Assert.AreEqual(GroundCoverScatter.MaxTufts, tufts.Count);
            // Thinned by hash, not by sample order: the last rows of samples still get tufts.
            int farHalf = 0;
            foreach (var t in tufts) if (t.Position.x > 50f) farHalf++;
            Assert.That(farHalf, Is.InRange(GroundCoverScatter.MaxTufts * .35f, GroundCoverScatter.MaxTufts * .65f));
        }

        [Test]
        public void CullDistance_ChunkOfEightMetres_VanishesBeyondTwentyMetres()
        {
            // Quest 3 vertical FOV ~96 deg; 8 m chunk + sway margin, culled below 0.12 screen height.
            float d = GroundCoverScatter.CullDistance(8.4f, 96f, 0.12f);
            Assert.That(d, Is.InRange(20f, 40f));
        }

        [Test]
        public void Place_LeavesBareGaps()
        {
            // Patches, not a carpet: a large flat area is far from fully covered.
            // Dense samples, so every cell has candidates; coverage is measured against the number of cells.
            float cells = (30f / GroundCoverScatter.CellSize) * (30f / GroundCoverScatter.CellSize);
            int count = GroundCoverScatter.Place(Flat(3f, 30f, .1f, Vector3.up), 5).Count;
            Assert.That(count, Is.LessThan(cells * .75f));
            Assert.That(count, Is.GreaterThan(cells * .2f));
        }

        [Test]
        public void Place_TuftsAreFullerInsideDriftsThanAtTheirEdge()
        {
            var samples = Flat(2f, 88f, .15f, Vector3.up);
            float inner = 0f, edge = 0f;
            int nInner = 0, nEdge = 0;
            foreach (var t in GroundCoverScatter.Place(samples, 7))
            {
                float p = GroundCoverScatter.Patchiness(t.Position);
                if (p > 1.4f) { inner += t.Scale; nInner++; }
                else if (p < 0.6f) { edge += t.Scale; nEdge++; }
            }
            Assert.That(nInner, Is.GreaterThan(20));
            Assert.That(nEdge, Is.GreaterThan(5));
            Assert.That(inner / nInner, Is.GreaterThan(edge / nEdge * 1.15f));
        }
    }
}
