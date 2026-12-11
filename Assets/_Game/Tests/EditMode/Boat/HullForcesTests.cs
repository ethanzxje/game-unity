using MyVrGame.Water;
using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Boat.Tests
{
    /// <summary>HullForces against 02-gameplay.md "Paddling" (draft at rest 0.10–0.14 m, 115 kg) and kit boat-physics step 3.</summary>
    public sealed class HullForcesTests
    {
        private const float Rho = 1000f;
        private const float G = 9.81f;
        private const float Mass = 115f; // 02-gameplay.md: hull 40 kg + player 75 kg

        private static HullDrag Drag(Vector3 linear)
        {
            return new HullDrag { Density = Rho, Gravity = G, Linear = linear, ReferenceWettedArea = 1.77f };
        }

        [Test]
        public void Canoe_Mesh_IsClosedOutwardAndUnder200Triangles()
        {
            HullMesh mesh = HullMesh.Canoe(CanoeShape.Default);

            Assert.LessOrEqual(mesh.TriangleCount, 200, "11-open-questions.md: hull proxy ≤ 200 triangles");
            Assert.Greater(mesh.Volume(), 0.3f, "outward winding gives a positive enclosed volume");
        }

        [Test]
        public void Compute_BoxSunk20cm_BuoyancyIsRhoGVWithin2Percent()
        {
            var hull = new HullForces(HullMesh.Box(new Vector3(1f, 0.5f, 2f)));
            // Box bottom at y = -0.2: centre at +0.05.
            hull.Compute(new Vector3(0f, 0.05f, 0f), Quaternion.identity, new Vector3(0f, 0.05f, 0f), Vector3.zero,
                Vector3.zero, WaterQuery.Flat(0f), 0f, Drag(Vector3.zero), out HullResult r);

            float expected = Rho * G * (1f * 2f * 0.2f);
            Assert.AreEqual(expected, r.Buoyancy.y, expected * 0.02f);
            Assert.AreEqual(0.4f, r.SubmergedVolume, 0.4f * 0.02f);
            Assert.AreEqual(0f, r.Force.x, 1e-2f);
            Assert.AreEqual(0f, r.Force.z, 1e-2f);
            Assert.AreEqual(0f, r.Torque.magnitude, 1e-1f, "upright box: no torque");
            Assert.AreEqual(0.2f, r.Draft, 1e-4f);
        }

        [Test]
        public void Compute_TiltedBoxFullySubmerged_BuoyancyIsRhoGVAndNoTorque()
        {
            var hull = new HullForces(HullMesh.Box(new Vector3(1f, 0.5f, 2f)));
            Quaternion tilt = Quaternion.Euler(20f, 0f, 35f);
            Vector3 centre = new Vector3(3f, -5f, 1f);

            hull.Compute(centre, tilt, centre, Vector3.zero, Vector3.zero, WaterQuery.Flat(0f), 0f, Drag(Vector3.zero),
                out HullResult r);

            float expected = Rho * G * 1f;
            Assert.AreEqual(expected, r.Buoyancy.y, expected * 0.02f);
            Assert.AreEqual(0f, r.Buoyancy.x, expected * 0.001f);
            Assert.AreEqual(0f, r.Torque.magnitude, expected * 0.001f, "uniform body: buoyancy acts through the centre");
        }

        [Test]
        public void Compute_NoWater_GivesZero()
        {
            var hull = new HullForces(HullMesh.Box(Vector3.one));

            hull.Compute(Vector3.zero, Quaternion.identity, Vector3.zero, Vector3.one, Vector3.one, null, 0f,
                Drag(Vector3.one), out HullResult r);

            Assert.AreEqual(Vector3.zero, r.Force);
            Assert.AreEqual(Vector3.zero, r.Torque);
        }

        private static float SettleCanoe(HullForces hull, Vector3 com, out HullResult r)
        {
            // Vertical dynamics only, semi-implicit Euler at the game's fixed step.
            const float dt = 1f / 72f;
            float y = 0f, vy = 0f;
            r = default;
            HullDrag drag = Drag(new Vector3(70f, 500f, 15f));
            WaterQuery water = WaterQuery.Flat(0f);
            for (int i = 0; i < 72 * 8; i++)
            {
                Vector3 p = new Vector3(0f, y, 0f);
                hull.Compute(p, Quaternion.identity, p + com, new Vector3(0f, vy, 0f), Vector3.zero, water, 0f, drag, out r);
                vy += (r.Force.y / Mass - G) * dt;
                y += vy * dt;
            }
            return y;
        }

        [Test]
        public void Compute_Canoe115Kg_RestsAtDraft010To014()
        {
            var hull = new HullForces(HullMesh.Canoe(CanoeShape.Default));

            SettleCanoe(hull, new Vector3(0f, 0.05f, 0f), out HullResult r);

            Assert.AreEqual(Mass * G, r.Buoyancy.y, Mass * G * 0.005f, "settled: buoyancy carries the weight");
            Assert.GreaterOrEqual(r.Draft, 0.10f, "02-gameplay.md: draft at rest 0.10–0.14 m");
            Assert.LessOrEqual(r.Draft, 0.14f, "02-gameplay.md: draft at rest 0.10–0.14 m");
        }

        [Test]
        public void Compute_CanoeAtRest_NoDriftNoSpin()
        {
            var hull = new HullForces(HullMesh.Canoe(CanoeShape.Default));
            Vector3 com = new Vector3(0f, 0.05f, 0f);

            SettleCanoe(hull, com, out HullResult r);

            Assert.AreEqual(0f, r.Force.x, 0.05f, "no sideways force at rest");
            Assert.AreEqual(0f, r.Force.z, 0.05f, "no fore-aft force at rest");
            Assert.AreEqual(0f, r.Torque.magnitude, 0.1f, "no torque at rest (symmetric hull, exact pressure moment)");
        }

        [Test]
        public void Compute_CanoeRolled_TorqueRightsIt()
        {
            var hull = new HullForces(HullMesh.Canoe(CanoeShape.Default));
            Vector3 com = new Vector3(0f, 0.05f, 0f);
            float y = SettleCanoe(hull, com, out _);
            Quaternion roll = Quaternion.Euler(0f, 0f, 5f);
            Vector3 p = new Vector3(0f, y, 0f);

            hull.Compute(p, roll, p + roll * com, Vector3.zero, Vector3.zero, WaterQuery.Flat(0f), 0f, Drag(Vector3.zero),
                out HullResult r);

            // Gravity adds nothing about the centre of mass; the water torque must oppose the +5° roll about +Z.
            Assert.Less(r.Torque.z, -5f, "stability: no capsize (02-gameplay.md)");
        }

        private sealed class UniformCurrent : ICurrentField
        {
            public Vector2 Velocity;

            public Vector2 VelocityAt(float x, float z)
            {
                return Velocity;
            }
        }

        [Test]
        public void Compute_Drag_OpposesMotionAndVanishesMovingWithTheCurrent()
        {
            var hull = new HullForces(HullMesh.Box(new Vector3(1f, 0.5f, 2f)));
            HullDrag drag = Drag(new Vector3(70f, 500f, 15f));
            Vector3 p = new Vector3(0f, 0.05f, 0f);
            var current = new UniformCurrent { Velocity = new Vector2(0.6f, 0f) };
            var flowing = new WaterQuery(null, new ConstantWaterLevel(0f), current);

            hull.Compute(p, Quaternion.identity, p, new Vector3(0f, 0f, 1f), Vector3.zero, WaterQuery.Flat(0f), 0f, drag, out HullResult still);
            hull.Compute(p, Quaternion.identity, p, new Vector3(0.6f, 0f, 0f), Vector3.zero, flowing, 0f, drag, out HullResult carried);
            hull.Compute(p, Quaternion.identity, p, Vector3.zero, Vector3.zero, flowing, 0f, drag, out HullResult pushed);

            Assert.Less(still.Force.z, -1f, "drag opposes forward motion");
            Assert.AreEqual(0f, carried.Force.x, 1e-2f, "02-gameplay.md rule 2: drag from velocity relative to the water");
            Assert.Greater(pushed.Force.x, 1f, "a current pushes a boat at rest downstream");
        }
    }
}
