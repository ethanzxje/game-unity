using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Boat.Tests
{
    /// <summary>
    /// The water-mask lid of the placeholder canoe (bug: the water surface showed inside the open hull and over the
    /// paddle in its holder). The lid must close the whole open top at the gunwale, above the design waterline.
    /// </summary>
    public sealed class HullMeshTests
    {
        private const float Tolerance = 1e-5f;

        [Test]
        public void CanoeDeckArrays_Default_EveryHullPointLiesUnderTheLidOfItsStation()
        {
            CanoeShape shape = CanoeShape.Default;
            HullMesh.CanoeArrays(shape, out Vector3[] hull, out _);
            HullMesh.CanoeDeckArrays(shape, out Vector3[] lid, out _);
            const int m = HullMesh.CanoeSectionPoints;
            int stations = hull.Length / m;

            Assert.AreEqual(stations * 2, lid.Length, "two gunwale points per station");
            for (int i = 0; i < stations; i++)
            {
                Vector3 port = lid[i * 2];
                Vector3 starboard = lid[i * 2 + 1];
                Assert.AreEqual(port.z, starboard.z, Tolerance);
                Assert.AreEqual(port.y, starboard.y, Tolerance, "lid level across the beam");
                for (int k = 0; k < m; k++)
                {
                    Vector3 p = hull[i * m + k];
                    Assert.AreEqual(port.z, p.z, Tolerance, $"station {i}");
                    Assert.LessOrEqual(p.y, port.y + Tolerance, $"station {i} point {k} above the lid");
                    Assert.GreaterOrEqual(p.x, port.x - Tolerance, $"station {i} point {k} outside the lid (port)");
                    Assert.LessOrEqual(p.x, starboard.x + Tolerance, $"station {i} point {k} outside the lid (starboard)");
                }
            }
        }

        [Test]
        public void CanoeDeckArrays_Default_LidIsAboveTheWaterlineWithFreeboard()
        {
            // CanoeShape: origin = design waterline; 02-gameplay.md draft at rest 0.10–0.14 m, keel 0.12 m.
            HullMesh.CanoeDeckArrays(CanoeShape.Default, out Vector3[] lid, out int[] triangles);

            foreach (Vector3 v in lid)
            {
                Assert.GreaterOrEqual(v.y, 0.2f, "lid must stay over the water at rest (draft ≤ 0.14 m) and on waves");
            }
            Assert.AreEqual((lid.Length / 2 - 1) * 6, triangles.Length);
        }

        [Test]
        public void CanoeDeckArrays_Default_TrianglesFaceUp()
        {
            HullMesh.CanoeDeckArrays(CanoeShape.Default, out Vector3[] lid, out int[] triangles);

            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector3 a = lid[triangles[i]], b = lid[triangles[i + 1]], c = lid[triangles[i + 2]];
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude < 1e-10f)
                {
                    continue; // degenerate at the pointed ends (zero beam)
                }
                Assert.Greater(n.normalized.y, 0.9f, $"triangle {i / 3}");
            }
        }
    }
}
