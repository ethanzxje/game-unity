using MyVrGame.Water;
using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Water.Tests
{
    // WaterAnchor contract: the WaterSource registers its query while enabled and clears it when disabled.
    public sealed class WaterSourceTests
    {
        private GameObject go;
        private WaterAnchor anchor;
        private WaveSet set;
        private WaterSource source;

        [SetUp]
        public void SetUp()
        {
            anchor = ScriptableObject.CreateInstance<WaterAnchor>();
            set = ScriptableObject.CreateInstance<WaveSet>();
            set.Configure(new[]
            {
                new WaveComponent(0f, 2f, 0.01f, 1f, 0f), new WaveComponent(60f, 1.4f, 0.01f, 1f, 0f),
                new WaveComponent(120f, 0.9f, 0.01f, 1f, 0f),
            });
            go = new GameObject("Water");
            source = go.AddComponent<WaterSource>();
            var so = new UnityEditor.SerializedObject(source);
            so.FindProperty("anchor").objectReferenceValue = anchor;
            so.FindProperty("waveSet").objectReferenceValue = set;
            so.FindProperty("levelY").floatValue = 0.25f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(anchor);
            Object.DestroyImmediate(set);
        }

        [Test]
        public void SailDrift_DoesNotJumpAtWaveClockWrap()
        {
            const double step = 1d / 72d;
            float before = ReferenceCoastFloat.DriftAt(WaterTime.WrapSeconds - step);
            float after = ReferenceCoastFloat.DriftAt(WaterTime.WrapSeconds);
            Assert.Less(Mathf.Abs(after - before) * 6.8f, .003f);
            Assert.Greater(Mathf.Abs(after), .4f);
        }

        [Test]
        public void OnEnable_RegistersTheQueryInTheAnchor()
        {
            Assert.IsNull(anchor.Query);
            source.Register();
            Assert.IsNotNull(anchor.Query);
            anchor.Query.Sample(0f, 0f, 1f, out WaterPoint p);
            Assert.AreEqual(0.25f, p.SurfaceY, 0.04f);
            Assert.IsInstanceOf<WaveSampler>(anchor.Query.Waves);
        }

        [Test]
        public void OnDisable_ClearsTheAnchor()
        {
            source.Register();
            source.Unregister();
            Assert.IsNull(anchor.Query);
        }
    }
}
