using MyVrGame.Rowing;
using MyVrGame.Water;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MyVrGame.Boat.Tests
{
    /// <summary>
    /// Geometry of the built player boat (02-gameplay.md "Rowing", Phase 1 build Numbers; decision log 2026-12-12:
    /// boat = RowBoatEdit1): the physics oars sit on the model's oarlocks, the hull proxy is the visual hull and
    /// floats at the waterline the pins are measured from, the seat is where the design puts it.
    /// </summary>
    public sealed class BoatRigGeometryTests
    {
        private const string BoatRigPath = "Assets/_Game/Prefabs/BoatRig.prefab";
        private const string HullProxyPath = "Assets/_Game/Art/Models/BoatPlaceholder/BoatHullProxy.asset";
        private const string OarTuningPath = "Assets/_Game/Data/Tuning/OarTuning.asset";
        private const string BoatTuningPath = "Assets/_Game/Data/Tuning/BoatTuning.asset";

        // RowBoatEdit1 (README: oarlocks ±0.665 m; hull 3.42 × 1.4 m) in the boat frame (origin on the waterline at rest).
        private const float OarlockX = 0.665f;
        private const float DesignDraft = 0.106f;
        private const float SeatAftOfPins = 0.35f;

        private GameObject rig;

        [SetUp]
        public void Load()
        {
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>(BoatRigPath), BoatRigPath + " missing");
            rig = PrefabUtility.LoadPrefabContents(BoatRigPath);
        }

        [TearDown]
        public void Unload()
        {
            if (rig != null)
            {
                PrefabUtility.UnloadPrefabContents(rig);
            }
        }

        [Test]
        public void HullShaftAndBladeShareSlidingContacts()
        {
            var parts = rig.GetComponentsInChildren<Collider>(true);
            Assert.AreEqual(5, parts.Length);
            var material = parts[0].sharedMaterial;
            Assert.IsNotNull(material);
            foreach (var part in parts) Assert.AreSame(material, part.sharedMaterial, part.name);
            Assert.AreEqual(PhysicsMaterialCombine.Minimum, material.frictionCombine);
            Assert.AreEqual(PhysicsMaterialCombine.Minimum, material.bounceCombine);
            Assert.AreEqual(0f, material.bounciness);
            Assert.AreEqual(.08f, material.dynamicFriction);
            Assert.AreEqual(material.dynamicFriction, material.staticFriction);
        }

        private Transform Find(string name)
        {
            foreach (Transform t in rig.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == name)
                {
                    return t;
                }
            }
            Assert.Fail($"'{name}' missing in {BoatRigPath}");
            return null;
        }

        [Test]
        public void Oars_SitOnTheModelOarlocks()
        {
            var tuning = AssetDatabase.LoadAssetAtPath<OarTuning>(OarTuningPath);
            Assert.IsNotNull(tuning, OarTuningPath);
            Transform boat = rig.GetComponentInChildren<BoatBody>().transform;

            Vector3 left = boat.InverseTransformPoint(Find("Oar_Left").position);
            Vector3 right = boat.InverseTransformPoint(Find("Oar_Right").position);
            Vector3 modelLeft = boat.InverseTransformPoint(Find("RB2_Oar_L").position);
            Vector3 modelRight = boat.InverseTransformPoint(Find("RB2_Oar_R").position);

            Assert.AreEqual(-OarlockX, left.x, 0.002f, "port oarlock");
            Assert.AreEqual(OarlockX, right.x, 0.002f, "starboard oarlock");
            Assert.AreEqual(0f, (right - tuning.Geometry(1f).Pin).magnitude, 1e-3f, "physics oar on the OarTuning pin");
            Assert.AreEqual(0f, (left - modelLeft).magnitude, 1e-3f, "the model's port oar is on the physics oar");
            Assert.AreEqual(0f, (right - modelRight).magnitude, 1e-3f, "the model's starboard oar is on the physics oar");
        }

        [Test]
        public void Seat_IsOnTheCentreLineAftOfThePins()
        {
            var tuning = AssetDatabase.LoadAssetAtPath<OarTuning>(OarTuningPath);
            BoatSeat seat = rig.GetComponentInChildren<BoatSeat>();
            Assert.IsNotNull(seat, "BoatSeat missing");

            Vector3 offset = seat.Boat.InverseTransformPoint(seat.transform.position);

            Assert.AreEqual(0f, offset.x, 1e-3f);
            Assert.AreEqual(tuning.Geometry(1f).Pin.z - SeatAftOfPins, offset.z, 1e-3f, "02-gameplay.md Numbers: 0.35 m aft of the pins");
        }

        [Test]
        public void HullProxy_IsTheVisualHull_ClosedAndWithinBudget()
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(HullProxyPath);
            Assert.IsNotNull(mesh, HullProxyPath);

            HullMesh proxy = HullMesh.FromArrays(mesh.vertices, mesh.triangles);

            Assert.LessOrEqual(proxy.TriangleCount, 200, "proxy budget (11-open-questions.md)");
            Assert.Greater(proxy.Volume(), 1.5f, "closed and outward");
            Assert.AreEqual(1.40f, mesh.bounds.size.x, 0.02f, "beam");
            Assert.That(mesh.bounds.size.z, Is.InRange(3.30f, 3.42f), "length between the end sections");
            Assert.AreEqual(1.82f, mesh.bounds.max.z, 0.03f, "stem tip = RowingScenarios.BowAhead");
            Assert.AreEqual(RowingScenarios.BowAhead, mesh.bounds.max.z, 0.03f);
            Assert.AreEqual(-DesignDraft, mesh.bounds.min.y, 0.003f, "keel at the design draft under the origin");
        }

        [Test]
        public void HullProxy_AtTheDesignWaterline_CarriesBoatPlayerAndOars()
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(HullProxyPath);
            var boat = AssetDatabase.LoadAssetAtPath<BoatTuning>(BoatTuningPath);
            var oars = AssetDatabase.LoadAssetAtPath<OarTuning>(OarTuningPath);
            Assert.IsNotNull(mesh, HullProxyPath);
            Assert.IsNotNull(boat, BoatTuningPath);
            Assert.IsNotNull(oars, OarTuningPath);
            var forces = new HullForces(HullMesh.FromArrays(mesh.vertices, mesh.triangles));

            // Boat frame origin = waterline at rest: the pin height of OarTuning is measured from it.
            forces.Compute(Vector3.zero, Quaternion.identity, boat.CenterOfMass, Vector3.zero, Vector3.zero,
                WaterQuery.Flat(0f), 0f, boat.ToHullDrag(), out HullResult rest);

            float afloat = boat.Mass + 2f * oars.Mass;
            Assert.AreEqual(afloat, rest.SubmergedVolume * 1000f, 0.05f * afloat, "displacement at the design waterline, kg");
            // Level trim: the pitching moment left over would tilt the hull by about 0.2° at most (hydrostatic stiffness
            // of this hull in pitch is about 11 kN·m/rad).
            Assert.Less(Mathf.Abs(rest.Torque.x), 40f, "buoyancy centre under the centre of mass, N·m");
        }
    }
}
