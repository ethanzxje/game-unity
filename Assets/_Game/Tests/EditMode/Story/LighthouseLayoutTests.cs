using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Story.Tests
{
    /// <summary>
    /// User decision 2026-12-12 (intro): three lighthouses at random places, no regular rows; the first is the nearest
    /// to the house, the other two far from it at random distances; all inside the porch shot and the fog.
    /// </summary>
    public sealed class LighthouseLayoutTests
    {
        private static readonly Vector3 Origin = new Vector3(1.65f, 0f, 2.9f);
        private readonly float[] bearings = new float[LighthouseLayout.Count];
        private readonly Vector3[] positions = new Vector3[LighthouseLayout.Count];

        private static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        [Test]
        public void ManySeeds_FirstIsNearest_OthersFarFromIt_AllInShotAndFog()
        {
            for (int seed = 0; seed < 500; seed++)
            {
                LighthouseLayout.Generate(seed, Origin, Vector3.forward, bearings, positions);
                float near = Flat(positions[0], Origin);
                Assert.That(near, Is.InRange(LighthouseLayout.NearMin - 0.01f, LighthouseLayout.NearMax + 0.01f), "seed " + seed);
                for (int i = 1; i < LighthouseLayout.Count; i++)
                {
                    float d = Flat(positions[i], Origin);
                    Assert.Greater(d, near, "seed {0}: lighthouse 1 is the nearest to the house", seed);
                    Assert.LessOrEqual(d, 320f, "seed {0}: inside the Sunset fog end", seed);
                    Assert.GreaterOrEqual(Flat(positions[i], positions[0]), LighthouseLayout.MinGapToNear - 0.01f, "seed {0}: far from lighthouse 1", seed);
                    Assert.LessOrEqual(Mathf.Abs(bearings[i]), LighthouseLayout.MaxBearing + 0.01f, "seed {0}: in the porch shot", seed);
                    Assert.AreEqual(Origin.y, positions[i].y, 1e-4f);
                }
                Assert.GreaterOrEqual(Flat(positions[1], positions[2]), LighthouseLayout.MinGapFar - 0.01f, "seed {0}: far ones apart", seed);
            }
        }

        [Test]
        public void SameSeed_SameLayout_OtherSeeds_Differ()
        {
            var again = new Vector3[LighthouseLayout.Count];
            var other = new Vector3[LighthouseLayout.Count];
            LighthouseLayout.Generate(7, Origin, Vector3.forward, bearings, positions);
            LighthouseLayout.Generate(7, Origin, Vector3.forward, new float[3], again);
            LighthouseLayout.Generate(8, Origin, Vector3.forward, new float[3], other);
            for (int i = 0; i < LighthouseLayout.Count; i++)
            {
                Assert.AreEqual(positions[i], again[i]);
            }
            Assert.Greater(Mathf.Max(Flat(positions[0], other[0]), Flat(positions[1], other[1]), Flat(positions[2], other[2])), 5f,
                "random: another seed puts at least one lighthouse elsewhere");
        }

        [Test]
        public void FarDistances_AreNotAllEqual_NoRegularPattern()
        {
            int unequal = 0;
            for (int seed = 0; seed < 50; seed++)
            {
                LighthouseLayout.Generate(seed, Origin, Vector3.forward, bearings, positions);
                float a = Flat(positions[1], positions[0]);
                float b = Flat(positions[2], positions[0]);
                if (Mathf.Abs(a - b) > 5f)
                {
                    unequal++;
                }
            }
            // Distances are drawn independently in a 100 m band (FarMin..FarMax): equal within 5 m only by chance.
            Assert.Greater(unequal, 35, "the two far lighthouses stand at random, mostly different distances from lighthouse 1");
        }

        [Test]
        public void Scatter_Apply_PutsChildrenAtTheLayout_FacingTheViewpoint()
        {
            var root = new GameObject("Lighthouses");
            try
            {
                for (int i = 0; i < LighthouseLayout.Count; i++)
                {
                    new GameObject("L" + i).transform.SetParent(root.transform, false);
                }
                LighthouseScatter scatter = root.AddComponent<LighthouseScatter>();
                var so = new UnityEditor.SerializedObject(scatter);
                so.FindProperty("origin").vector3Value = Origin;
                so.FindProperty("forward").vector3Value = Vector3.forward;
                so.ApplyModifiedPropertiesWithoutUndo();
                root.transform.position = new Vector3(10f, 0f, -5f); // a moved parent moves the whole layout with it

                scatter.Apply(3);

                LighthouseLayout.Generate(3, Origin, Vector3.forward, bearings, positions);
                for (int i = 0; i < LighthouseLayout.Count; i++)
                {
                    Transform t = root.transform.GetChild(i);
                    Assert.Less((t.localPosition - positions[i]).magnitude, 1e-3f);
                    Vector3 toView = Origin - t.localPosition;
                    toView.y = 0f;
                    Assert.Greater(Vector3.Dot(t.localRotation * Vector3.forward, toView.normalized), 0.999f, "faces the porch");
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
