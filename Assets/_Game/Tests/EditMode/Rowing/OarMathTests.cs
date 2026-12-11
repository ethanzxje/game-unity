using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Rowing.Tests
{
    /// <summary>
    /// OarMath against 02-gameplay.md "Rowing" rule 3: the oar has two angles about its oarlock pin, the handle lives
    /// on a sphere around the pin, pushing the handle toward the bow moves the blade aft.
    /// </summary>
    public sealed class OarMathTests
    {
        private static OarGeometry Oar(float side = 1f)
        {
            return new OarGeometry
            {
                Pin = new Vector3(side * 0.66f, 0.5f, -0.45f), Side = side, Inboard = 0.4f, Outboard = 1.73f,
                BladeLength = 0.45f, BladeWidth = 0.155f, SweepMin = -60f * Mathf.Deg2Rad, SweepMax = 60f * Mathf.Deg2Rad,
                LiftMin = -32f * Mathf.Deg2Rad, LiftMax = 12f * Mathf.Deg2Rad,
            };
        }

        [Test]
        public void HandlePoint_Neutral_IsInboardOfThePinAtPinHeight()
        {
            Vector3 starboard = OarMath.HandlePoint(Oar(1f), 0f, 0f);
            Vector3 port = OarMath.HandlePoint(Oar(-1f), 0f, 0f);

            Assert.AreEqual(0.26f, starboard.x, 1e-5f);
            Assert.AreEqual(-0.26f, port.x, 1e-5f);
            Assert.AreEqual(0.5f, starboard.y, 1e-5f);
            Assert.AreEqual(-0.45f, starboard.z, 1e-5f);
        }

        [Test]
        public void HandlePoint_AnyAngles_StaysOnTheSphereAroundThePin()
        {
            OarGeometry g = Oar();
            for (float sweep = -1f; sweep <= 1f; sweep += 0.5f)
            {
                for (float lift = -0.5f; lift <= 0.2f; lift += 0.35f)
                {
                    Assert.AreEqual(g.Inboard, (OarMath.HandlePoint(g, sweep, lift) - g.Pin).magnitude, 1e-5f);
                }
            }
        }

        [Test]
        public void PositiveSweep_HandleTowardTheBow_BladeTowardTheStern()
        {
            OarGeometry g = Oar();

            Vector3 handle = OarMath.HandlePoint(g, 0.5f, 0f);
            Vector3 blade = OarMath.OutboardPoint(g, g.BladeCenter, 0.5f, 0f);
            Vector3 push = OarMath.BladePushDirection(g.Side, 0f);

            Assert.Greater(handle.z, g.Pin.z, "push = handle toward the bow (+Z)");
            Assert.Less(blade.z, g.Pin.z, "the blade goes aft: the water pushes the boat forward");
            Assert.AreEqual(-1f, push.z, 1e-5f);
        }

        [Test]
        public void NegativeLift_BladeDown_HandleUp()
        {
            OarGeometry g = Oar();

            Assert.Less(OarMath.OutboardPoint(g, g.Outboard, 0f, -0.3f).y, g.Pin.y);
            Assert.Greater(OarMath.HandlePoint(g, 0f, -0.3f).y, g.Pin.y);
        }

        [Test]
        public void AnglesTo_RoundTripsHandlePoint_BothSides()
        {
            foreach (float side in new[] { 1f, -1f })
            {
                OarGeometry g = Oar(side);
                float sweep = 0f, lift = 0f;

                bool ok = OarMath.AnglesTo(g, OarMath.HandlePoint(g, 0.4f, -0.25f), ref sweep, ref lift);

                Assert.IsTrue(ok);
                Assert.AreEqual(0.4f, sweep, 1e-4f);
                Assert.AreEqual(-0.25f, lift, 1e-4f);
            }
        }

        [Test]
        public void AnglesTo_PointOffTheSphere_UsesItsDirectionOnly()
        {
            OarGeometry g = Oar();
            Vector3 onSphere = OarMath.HandlePoint(g, 0.3f, 0.1f);
            float sweep = 0f, lift = 0f;

            OarMath.AnglesTo(g, g.Pin + (onSphere - g.Pin) * 2.5f, ref sweep, ref lift);

            Assert.AreEqual(0.3f, sweep, 1e-4f);
            Assert.AreEqual(0.1f, lift, 1e-4f);
        }

        [Test]
        public void AnglesTo_NaNOrOnThePin_ReturnsFalseAndKeepsTheAngles()
        {
            OarGeometry g = Oar();
            float sweep = 0.2f, lift = -0.1f;

            Assert.IsFalse(OarMath.AnglesTo(g, new Vector3(float.NaN, 0f, 0f), ref sweep, ref lift));
            Assert.IsFalse(OarMath.AnglesTo(g, new Vector3(0f, float.PositiveInfinity, 0f), ref sweep, ref lift));
            Assert.IsFalse(OarMath.AnglesTo(g, g.Pin, ref sweep, ref lift));
            Assert.AreEqual(0.2f, sweep);
            Assert.AreEqual(-0.1f, lift);
        }

        [Test]
        public void AnglesTo_HandOutboardOfThePin_DoesNotFlipTheSweep()
        {
            OarGeometry g = Oar();
            float sweep = 0f, lift = 0f;

            OarMath.AnglesTo(g, g.Pin + new Vector3(0.2f, 0f, 0.3f), ref sweep, ref lift);

            Assert.LessOrEqual(Mathf.Abs(sweep), 0.5f * Mathf.PI + 1e-4f, "never past straight ahead / astern");
        }

        [Test]
        public void HandleTarget_HandPastTheLimits_StopsInsideThemByTheMargin()
        {
            OarGeometry g = Oar();
            float sweep = 0f, lift = 0f;
            float margin = 1f * Mathf.Deg2Rad;

            Vector3 target = OarMath.HandleTarget(g, g.Pin + new Vector3(-0.05f, -1f, 1f), margin, ref sweep, ref lift);

            Assert.AreEqual(g.SweepMax - margin, sweep, 1e-5f);
            Assert.AreEqual(g.LiftMax - margin, lift, 1e-5f);
            Assert.AreEqual(g.Inboard, (target - g.Pin).magnitude, 1e-5f, "the handle never leaves its sphere");
        }

        [Test]
        public void HandleTarget_NaNHand_KeepsTheLastTarget_NoNaN()
        {
            OarGeometry g = Oar();
            float sweep = 0.3f, lift = -0.2f;

            Vector3 target = OarMath.HandleTarget(g, new Vector3(float.NaN, float.NaN, float.NaN), 0.01f, ref sweep, ref lift);

            Assert.AreEqual(0.3f, sweep);
            Assert.AreEqual(-0.2f, lift);
            Assert.IsTrue(OarMath.IsFinite(target));
        }

        [Test]
        public void MoveTowards_FarTarget_MovesByAtMostTheStep_NaNTargetIgnored()
        {
            float sweep = 0f, lift = 0f;

            OarMath.MoveTowards(ref sweep, ref lift, 1f, 0f, 0.1f);
            Assert.AreEqual(0.1f, sweep, 1e-4f);

            OarMath.MoveTowards(ref sweep, ref lift, float.NaN, 0f, 0.1f);
            Assert.AreEqual(0.1f, sweep, 1e-4f);
            Assert.AreEqual(0f, lift);

            OarMath.MoveTowards(ref sweep, ref lift, 0.15f, 0.02f, 0.1f);
            Assert.AreEqual(0.15f, sweep, 1e-5f);
            Assert.AreEqual(0.02f, lift, 1e-5f);
        }

        [Test]
        public void LiftForBladeDepth_PutsTheBladeCentreAtThatDepth_TipClearanceAboveWater()
        {
            OarGeometry g = Oar();

            float inLift = OarMath.LiftForBladeDepth(g, 0.5f, 0.2f);
            float outLift = OarMath.LiftForTipClearance(g, 0.5f, 0.15f);

            // The boat frame's origin is on the waterline (OarTuning.pin) and the fixture's pin is 0.5 m above it, so a
            // point's y IS its height above the water (same convention as RowingScriptTests' depth test).
            Assert.AreEqual(0.5f, g.Pin.y, "fixture: pin height above the water = the pinHeight passed in");
            Assert.AreEqual(-0.2f, OarMath.OutboardPoint(g, g.BladeCenter, 0f, inLift).y, 1e-4f);
            Assert.AreEqual(0.15f, OarMath.OutboardPoint(g, g.Outboard, 0f, outLift).y, 1e-4f);
        }

        [Test]
        public void Rotation_ShaftAlongTheHandleDirection_BladeNormalLevel()
        {
            OarGeometry g = Oar(-1f);
            Quaternion q = OarMath.Rotation(g.Side, 0.4f, -0.3f);

            Vector3 shaft = q * Vector3.up;
            Vector3 normal = q * Vector3.forward;

            Assert.AreEqual(0f, (shaft - OarMath.HandleDirection(g.Side, 0.4f, -0.3f)).magnitude, 1e-4f);
            Assert.AreEqual(0f, normal.y, 1e-4f, "blade vertical: no feathering in v1");
            Assert.Greater(normal.z, 0f, "blade faces the bow");
        }
    }
}
