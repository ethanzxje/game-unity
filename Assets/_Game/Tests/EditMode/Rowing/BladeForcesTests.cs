using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Rowing.Tests
{
    /// <summary>BladeForces against 02-gameplay.md "Paddling" rule 2 and kit boat-physics step 4.</summary>
    public sealed class BladeForcesTests
    {
        private static BladeParams Params(float cap = 0f)
        {
            return new BladeParams { Density = 1000f, NormalCoefficient = 2f, TangentCoefficient = 0.08f, SampleArea = 0.027f, PressureCap = cap };
        }

        [Test]
        public void Compute_OutOfWater_ZeroForce()
        {
            BladeForces.Compute(Vector3.forward, new Vector3(0f, 0f, 3f), Vector3.zero, 0f, Params(), out BladeSample s);

            Assert.AreEqual(Vector3.zero, s.Force);
            Assert.AreEqual(0f, s.NormalDamping);
        }

        [Test]
        public void Compute_FaceOn_ForceIsHalfRhoCAVSquaredAgainstTheMotion()
        {
            BladeForces.Compute(Vector3.forward, new Vector3(0f, 0f, -1.2f), Vector3.zero, 1f, Params(), out BladeSample s);

            float expected = 0.5f * 1000f * 2f * 0.027f * 1.2f * 1.2f;
            Assert.AreEqual(expected, s.Force.z, expected * 1e-4f, "blade moving −z is pushed +z");
            Assert.AreEqual(0f, s.Force.x, 1e-5f);
            Assert.AreEqual(0f, s.Force.y, 1e-5f);
        }

        [Test]
        public void Compute_DoubleSpeed_FourTimesTheForce()
        {
            BladeForces.Compute(Vector3.forward, new Vector3(0f, 0f, 0.5f), Vector3.zero, 1f, Params(), out BladeSample slow);
            BladeForces.Compute(Vector3.forward, new Vector3(0f, 0f, 1.0f), Vector3.zero, 1f, Params(), out BladeSample fast);

            Assert.AreEqual(4f, fast.Force.magnitude / slow.Force.magnitude, 1e-3f);
        }

        [Test]
        public void Compute_HalfSubmerged_HalfTheForce()
        {
            BladeForces.Compute(Vector3.forward, new Vector3(0f, 0f, 1f), Vector3.zero, 1f, Params(), out BladeSample full);
            BladeForces.Compute(Vector3.forward, new Vector3(0f, 0f, 1f), Vector3.zero, 0.5f, Params(), out BladeSample half);

            Assert.AreEqual(0.5f, half.Force.magnitude / full.Force.magnitude, 1e-4f);
        }

        [Test]
        public void Compute_UsesVelocityRelativeToTheWater()
        {
            Vector3 current = new Vector3(0.6f, 0f, 0f);

            BladeForces.Compute(Vector3.right, current, current, 1f, Params(), out BladeSample carried);
            BladeForces.Compute(Vector3.right, Vector3.zero, current, 1f, Params(), out BladeSample held);

            Assert.AreEqual(0f, carried.Force.magnitude, 1e-6f, "moving with the current: no force");
            Assert.Greater(held.Force.x, 1f, "a blade held still in a current is pushed downstream");
        }

        [Test]
        public void Compute_AngleOfAttack_LiftAndDragMatchTheFlatPlateLaw()
        {
            // Flow at 30° to the blade plane: v = U·(cos α along the blade, sin α along the normal).
            const float u = 1.5f;
            float alpha = 30f * Mathf.Deg2Rad;
            BladeParams p = Params();
            p.TangentCoefficient = 0f;
            Vector3 v = new Vector3(u * Mathf.Cos(alpha), 0f, u * Mathf.Sin(alpha));

            BladeForces.Compute(Vector3.forward, v, Vector3.zero, 1f, p, out BladeSample s);

            float q = 0.5f * 1000f * 0.027f * u * u;
            Vector3 along = v.normalized;
            float drag = -Vector3.Dot(s.Force, along);
            Vector3 lift = s.Force + along * drag;
            Assert.AreEqual(q * 2f * Mathf.Sin(alpha) * Mathf.Sin(alpha), drag, q * 1e-3f, "C_d = C_n·sin²α");
            Assert.AreEqual(q * 2f * Mathf.Sin(alpha) * Mathf.Cos(alpha), lift.magnitude, q * 1e-3f, "C_l = C_n·sin α·cos α");
            Assert.Less(Vector3.Dot(lift, Vector3.forward), 0f, "lift points away from the side the water hits");
            Assert.AreEqual(0f, Vector3.Dot(lift, along), q * 1e-4f, "lift is normal to the flow");
        }

        [Test]
        public void Compute_Edgewise_OnlySmallFriction()
        {
            BladeForces.Compute(Vector3.forward, new Vector3(0f, -2f, 0f), Vector3.zero, 1f, Params(), out BladeSample s);

            float expected = 0.5f * 1000f * 0.08f * 0.027f * 4f;
            Assert.AreEqual(expected, s.Force.y, expected * 1e-3f, "slicing down: friction only, opposing the motion");
            Assert.AreEqual(0f, s.Force.z, 1e-5f);
        }

        [Test]
        public void Compute_ZeroVelocity_NoNaN()
        {
            BladeForces.Compute(Vector3.forward, Vector3.zero, Vector3.zero, 1f, Params(1850f), out BladeSample s);

            Assert.AreEqual(Vector3.zero, s.Force);
            Assert.IsFalse(float.IsNaN(s.NormalDamping) || float.IsNaN(s.TangentDamping));
        }

        [Test]
        public void Compute_PressureCap_FollowsVSquaredBelowAndSaturatesAbove()
        {
            BladeParams p = Params(1850f); // cap = 1850 N/m² × 0.027 m² ≈ 50 N per sample
            float cap = 1850f * 0.027f;
            float half = Mathf.Sqrt(0.5f * cap / (0.5f * 1000f * 2f * 0.027f)); // speed at half the cap

            BladeForces.Compute(Vector3.forward, new Vector3(0f, 0f, half), Vector3.zero, 1f, p, out BladeSample low);
            BladeForces.Compute(Vector3.forward, new Vector3(0f, 0f, 6f), Vector3.zero, 1f, p, out BladeSample high);

            Assert.AreEqual(0.5f * cap, low.Force.magnitude, 0.5f * cap * 0.02f, "within 2 % of the v² law at half the cap");
            Assert.LessOrEqual(high.Force.magnitude, cap * 1.0001f, "07-comfort.md: the hardest stroke stays under the force cap");
            Assert.Greater(high.Force.magnitude, cap * 0.95f);
            Assert.AreEqual(high.Force.magnitude, high.NormalDamping * 6f, 1e-2f, "the damper form gives the same force");
        }

        [Test]
        public void SubmergedFraction_UprightSegment_IsTheWetShareOfItsHeight()
        {
            Assert.AreEqual(0f, BladeForces.SubmergedFraction(0f, 0.1f, 0.25f), 1e-6f);
            Assert.AreEqual(1f, BladeForces.SubmergedFraction(0f, -0.3f, -0.15f), 1e-6f);
            Assert.AreEqual(1f / 3f, BladeForces.SubmergedFraction(0f, -0.05f, 0.10f), 1e-5f);
            Assert.AreEqual(0.5f, BladeForces.SubmergedFraction(0f, 0f, 0f), 1e-5f, "a level segment switches over 2 cm, not in one step");
        }
    }
}
