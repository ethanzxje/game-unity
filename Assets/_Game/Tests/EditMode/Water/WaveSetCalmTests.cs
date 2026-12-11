using MyVrGame.Water;
using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Water.Tests
{
    /// <summary>
    /// Decision log 2026-12-11 "Calmer long waves": components ≥ 1.5 m long stay ≤ 5 mm (the boat at rest follows them
    /// and the yaw reaches the camera). The 14 mm 3 m component gave 4.2 °/s yaw at rest; this would have caught it.
    /// </summary>
    public sealed class WaveSetCalmTests
    {
        private static WaveSet Make(params WaveComponent[] c)
        {
            var w = ScriptableObject.CreateInstance<WaveSet>();
            w.Configure(c);
            return w;
        }

        [Test]
        public void LongComponentAbove5mm_IsRejected()
        {
            WaveSet w = Make(new WaveComponent(20f, 3.0f, 0.014f, 1f, 0f), new WaveComponent(-35f, 1.9f, 0.004f, 1f, 0.3f),
                new WaveComponent(75f, 1.1f, 0.008f, 1f, 0.6f));
            StringAssert.Contains(">= 1.5 m long", w.Validate());
            Object.DestroyImmediate(w);
        }

        [Test]
        public void ShortComponentsMayBeLarger_CalmSetIsValid()
        {
            WaveSet w = Make(new WaveComponent(20f, 3.0f, 0.005f, 1f, 0f), new WaveComponent(-35f, 1.9f, 0.004f, 1f, 0.31f),
                new WaveComponent(75f, 1.1f, 0.008f, 1f, 0.62f), new WaveComponent(130f, 0.7f, 0.005f, 1f, 0.17f));
            Assert.AreEqual("", w.Validate());
            Object.DestroyImmediate(w);
        }

        [Test]
        public void ShippedRowingPoolWaves_AreCalm()
        {
#if UNITY_EDITOR
            var w = UnityEditor.AssetDatabase.LoadAssetAtPath<WaveSet>("Assets/_Game/Data/Water/RowingPoolWaves.asset");
            Assert.IsNotNull(w, "run the scene builder");
            Assert.AreEqual("", w.Validate());
#endif
        }
    }
}
