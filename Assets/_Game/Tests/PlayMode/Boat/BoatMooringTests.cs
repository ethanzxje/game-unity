using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using MyVrGame.Controls;
using MyVrGame.Rowing;
using MyVrGame.Water;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MyVrGame.Boat.Tests
{
    /// <summary>
    /// Mooring (02-gameplay.md 4b "On foot"): while the player is ashore the boat holds its pose
    /// (<see cref="BoatBody.SetMoored"/>), the oars stay quiet on their oarlocks, and casting off gives no kick.
    /// On the shipped <c>BoatRig</c> prefab: scripted stepping in its own physics scene (<see cref="RowingScenarioRig"/>,
    /// 1/72 s) and the real <c>FixedUpdate</c> path in the main scene. Any warning or error logged while mooring or
    /// casting off fails the test.
    /// </summary>
    public sealed class BoatMooringTests
    {
        private const string PrefabPath = "Assets/_Game/Prefabs/BoatRig.prefab";
        private const float Dt = RowingScenarios.Dt;

        // Acceptance bands.
        private const float MaxDriftMeters = 0.01f;
        private const float MaxYawDriftDegrees = 0.1f;
        private const float MaxReleaseSpeed = 0.05f;
        private const float FloatTolerance = 0.02f; // the rest-draft band of the hull scenarios (± 0.02 m)

        private static int sceneCount;

        private readonly List<string> problems = new List<string>();
        private bool capturing;
        private Scene scene;
        private GameObject mainInstance;

        /// <summary>Uniform current along +X, m/s.</summary>
        private sealed class Stream : ICurrentField
        {
            private readonly float speed;

            public Stream(float speed)
            {
                this.speed = speed;
            }

            public Vector2 VelocityAt(float x, float z)
            {
                return new Vector2(speed, 0f);
            }
        }

        [SetUp]
        public void SetUp()
        {
            problems.Clear();
            capturing = false;
            Application.logMessageReceived += OnLog;
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= OnLog;
            if (mainInstance != null)
            {
                Object.DestroyImmediate(mainInstance);
            }
            if (scene.IsValid() && scene.isLoaded)
            {
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    Object.DestroyImmediate(root);
                }
                SceneManager.UnloadSceneAsync(scene);
            }
        }

        private void OnLog(string condition, string stackTrace, LogType type)
        {
            if (capturing && type != LogType.Log)
            {
                problems.Add(type + ": " + condition);
            }
        }

        private void AssertNoProblems()
        {
            Assert.That(problems, Is.Empty, "warnings / errors logged while mooring or casting off:\n" + string.Join("\n", problems));
        }

        private static WaterQuery Current(float speed)
        {
            return new WaterQuery(null, new ConstantWaterLevel(0f), new Stream(speed));
        }

        private static string F(float value)
        {
            return value.ToString("F4", CultureInfo.InvariantCulture);
        }

        private static GameObject LoadPrefab()
        {
#if UNITY_EDITOR
            GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(prefab, PrefabPath + " is missing: run the scene builder.");
            return prefab;
#else
            Assert.Ignore("Needs the Editor (loads the prefab through the AssetDatabase).");
            return null;
#endif
        }

        private RowingScenarioRig MakeRig()
        {
            GameObject prefab = LoadPrefab();
            scene = SceneManager.CreateScene("BoatMooring" + sceneCount++, new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            GameObject instance = Object.Instantiate(prefab);
            SceneManager.MoveGameObjectToScene(instance, scene);
            return RowingScenarioRig.Create(instance, scene.GetPhysicsScene(), 0f);
        }

        private static float OarSpin(RowingScenarioRig rig)
        {
            return Mathf.Max(rig.Left.Body.angularVelocity.magnitude, rig.Right.Body.angularVelocity.magnitude);
        }

        private static void AssertFinite(Rigidbody body, string what)
        {
            Vector3 p = body.position;
            Assert.That(float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsNaN(p.z) || float.IsInfinity(p.sqrMagnitude), Is.False,
                what + " position is not finite");
        }

        /// <summary>
        /// Runs the moored rig for 10 s and checks the hold: pose drift, yaw drift, oars on their pins and quiet.
        /// </summary>
        private void HoldTenSeconds(RowingScenarioRig rig, string name, Vector3 heldPosition, float heldHeading,
            float sweepLeft, float sweepRight)
        {
            Rigidbody body = rig.Boat.Body;
            rig.Oars.ResetStatistics();
            float maxDrift = 0f;
            float maxYaw = 0f;
            float maxSwing = 0f;
            int n = Mathf.RoundToInt(10f / Dt);
            for (int i = 0; i < n; i++)
            {
                rig.Step(Dt);
                maxDrift = Mathf.Max(maxDrift, (body.position - heldPosition).magnitude);
                maxYaw = Mathf.Max(maxYaw, Mathf.Abs(Mathf.DeltaAngle(heldHeading, rig.Boat.Heading)));
                rig.Oars.Angles(Hand.Left, out float sl, out _);
                rig.Oars.Angles(Hand.Right, out float sr, out _);
                maxSwing = Mathf.Max(maxSwing, Mathf.Max(Mathf.Abs(sl - sweepLeft), Mathf.Abs(sr - sweepRight)));
            }
            float pin = rig.Oars.MaxPinDrift;
            float spin = OarSpin(rig);
            Debug.Log("MOORING " + name + " drift=" + F(maxDrift) + " m (<= " + F(MaxDriftMeters) + ") yaw=" + F(maxYaw)
                + " deg (<= " + F(MaxYawDriftDegrees) + ") oar_pin_drift=" + F(pin * 1000f) + " mm (<= 5) oar_swing="
                + F(maxSwing) + " rad (<= 0.05) oar_spin_end=" + F(spin) + " rad/s (<= 0.1)");

            Assert.IsTrue(rig.Boat.Moored);
            Assert.IsTrue(body.isKinematic, "a moored boat is kinematic");
            Assert.LessOrEqual(maxDrift, MaxDriftMeters, "moored boat position drift over 10 s, m");
            Assert.LessOrEqual(maxYaw, MaxYawDriftDegrees, "moored boat yaw drift over 10 s, deg");
            Assert.AreEqual(0f, rig.Boat.Speed, 1e-6f, "a moored boat reports no speed");
            Assert.AreEqual(0f, rig.Boat.LastHull.Draft, 1e-6f, "no hull pass while moored");
            Assert.IsFalse(rig.Bumper != null && rig.Bumper.Engaged, "the bumper stays idle on a moored boat");
            AssertFinite(rig.Left.Body, "left oar");
            AssertFinite(rig.Right.Body, "right oar");
            Assert.LessOrEqual(pin, RowingScenarios.MaxPinDrift, "oars stay on their oarlocks against the kinematic boat, m");
            Assert.LessOrEqual(maxSwing, 0.05f, "the oars do not swing when the boat is moored, rad");
            Assert.LessOrEqual(spin, 0.1f, "the oars are quiet at the end (no jitter), rad/s");
            Assert.AreEqual(0, rig.Boat.LimitClampCount, "the comfort limiter stayed idle");
        }

        [Test]
        public void Moored_InCurrent06_HoldsPose10s_OarsQuiet()
        {
            RowingScenarioRig rig = MakeRig();
            RowingScenarios.Settle(rig, 4f);
            rig.Water = Current(0.6f);
            rig.Run(1f, Dt); // the current has taken hold of the boat
            Assert.Greater(rig.Boat.Speed, 0.05f, "control: the free boat drifts with the current");

            Rigidbody body = rig.Boat.Body;
            rig.Oars.Angles(Hand.Left, out float sweepLeft, out _);
            rig.Oars.Angles(Hand.Right, out float sweepRight, out _);
            capturing = true;
            rig.Boat.SetMoored(true);
            Vector3 held = body.position;
            float heading = rig.Boat.Heading;

            HoldTenSeconds(rig, "current_0.6", held, heading, sweepLeft, sweepRight);
            AssertNoProblems();
        }

        [Test]
        public void Moored_At1MetrePerSecond_StopsAtOnce_HoldsPose10s_OarsDoNotSwing()
        {
            RowingScenarioRig rig = MakeRig();
            RowingScenarios.Settle(rig, 4f);
            Rigidbody body = rig.Boat.Body;
            // The whole rig moves at 1 m/s (as the collision scenario launches it).
            Vector3 velocity = body.rotation * Vector3.forward;
            body.linearVelocity = velocity;
            rig.Left.Body.linearVelocity = velocity;
            rig.Right.Body.linearVelocity = velocity;
            rig.Oars.Angles(Hand.Left, out float sweepLeft, out _);
            rig.Oars.Angles(Hand.Right, out float sweepRight, out _);

            capturing = true;
            rig.Boat.SetMoored(true);
            rig.Boat.SetMoored(true); // idempotent
            Vector3 held = body.position;
            float heading = rig.Boat.Heading;

            HoldTenSeconds(rig, "initial_1.0", held, heading, sweepLeft, sweepRight);
            AssertNoProblems();
        }

        [Test]
        public void Release_OnStillWater_NoKick_FloatsAtRestHeightWithin3s_ThenFeelsTheWaterAgain()
        {
            RowingScenarioRig rig = MakeRig();
            RowingScenarios.Settle(rig, 4f);
            rig.Run(2f, Dt);
            Rigidbody body = rig.Boat.Body;
            float restY = body.position.y;
            float restDraft = rig.Boat.LastHull.Draft;
            float mass = body.mass;
            Vector3 inertia = body.inertiaTensor;
            Vector3 centerOfMass = body.centerOfMass;

            capturing = true;
            rig.Boat.SetMoored(true);
            rig.Run(5f, Dt);
            rig.Boat.SetMoored(false);
            rig.Boat.SetMoored(false); // idempotent

            Assert.IsFalse(rig.Boat.Moored);
            Assert.IsFalse(body.isKinematic, "a released boat is dynamic");
            Assert.AreEqual(0f, body.linearVelocity.magnitude, 1e-6f, "released from rest");
            Assert.AreEqual(0f, body.angularVelocity.magnitude, 1e-6f, "released without spin");
            Assert.AreEqual(mass, body.mass, 1e-4f, "mass unchanged by mooring");
            Assert.Less((body.inertiaTensor - inertia).magnitude, 1e-3f, "inertia unchanged by mooring");
            Assert.Less((body.centerOfMass - centerOfMass).magnitude, 1e-5f, "centre of mass unchanged by mooring");

            rig.ResetStatistics();
            float kick = 0f;
            float kickYaw = 0f;
            int first = Mathf.RoundToInt(0.5f / Dt);
            int all = Mathf.RoundToInt(3f / Dt);
            for (int i = 0; i < all; i++)
            {
                rig.Step(Dt);
                if (i < first)
                {
                    kick = Mathf.Max(kick, body.linearVelocity.magnitude);
                    kickYaw = Mathf.Max(kickYaw, Mathf.Abs(rig.Boat.YawRate));
                }
            }
            float draft = rig.Boat.LastHull.Draft;
            float y = body.position.y;
            Debug.Log("MOORING release kick_speed=" + F(kick) + " m/s (<= " + F(MaxReleaseSpeed) + ") kick_yaw=" + F(kickYaw)
                + " deg/s (<= 0.5) draft_3s=" + F(draft) + " m (rest " + F(restDraft) + " +- " + F(FloatTolerance) + ") y_3s="
                + F(y) + " m (rest " + F(restY) + " +- " + F(FloatTolerance) + ") max_speed_3s=" + F(rig.MaxSpeed) + " m/s");

            Assert.LessOrEqual(kick, MaxReleaseSpeed, "speed (3D) in the first 0.5 s after the release, m/s");
            Assert.LessOrEqual(kickYaw, 0.5f, "yaw rate in the first 0.5 s after the release, deg/s");
            Assert.That(draft, Is.InRange(RowingScenarios.RestDraftMeters - FloatTolerance, RowingScenarios.RestDraftMeters + FloatTolerance),
                "draft 3 s after the release is in the rest band, m");
            Assert.LessOrEqual(Mathf.Abs(y - restY), FloatTolerance, "float height 3 s after the release vs before mooring, m");
            Assert.AreEqual(0, rig.Boat.LimitClampCount, "the comfort limiter stayed idle");
            AssertNoProblems();

            // The hull forces are back: a current carries the released boat again.
            rig.Water = Current(0.6f);
            rig.Run(5f, Dt);
            Assert.Greater(rig.Boat.Speed, 0.05f, "the released boat drifts with the current again");
            AssertNoProblems();
        }

        [Test]
        public void SetMooredBeforeInitialize_IsAppliedWhenTheBodyIsSetUp()
        {
            GameObject prefab = LoadPrefab();
            scene = SceneManager.CreateScene("BoatMooring" + sceneCount++, new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            GameObject instance = Object.Instantiate(prefab);
            SceneManager.MoveGameObjectToScene(instance, scene);
            BoatBody boat = instance.GetComponentInChildren<BoatBody>();

            capturing = true;
            boat.SetMoored(true);

            Assert.IsTrue(boat.Moored);
            Assert.IsNotNull(boat.Body);
            Assert.IsTrue(boat.Body.isKinematic);
            boat.ManualStepping = true;
            boat.Water = WaterQuery.Flat(0f);
            Assert.DoesNotThrow(() => boat.Step(Dt, 0f));
            AssertNoProblems();
        }

        /// <summary>
        /// The game's own path: everything steps in <c>FixedUpdate</c>, the physics simulates by itself and the boat's
        /// transform is interpolated. Mooring a drifting boat must not pop the rendered pose.
        /// </summary>
        [UnityTest]
        public IEnumerator FixedUpdateStepping_MoorAndRelease_HoldsPose_NoPop_NoKick()
        {
            GameObject prefab = LoadPrefab();
            mainInstance = Object.Instantiate(prefab, new Vector3(-80f, 0f, 80f), Quaternion.identity);
            BoatBody boat = mainInstance.GetComponentInChildren<BoatBody>();
            OarRig oars = mainInstance.GetComponentInChildren<OarRig>();
            boat.Initialize();
            oars.Initialize();
            Assert.IsFalse(boat.ManualStepping);
            WaterQuery stream = Current(0.6f);
            boat.Water = stream;
            oars.Oar(Hand.Left).Water = stream;
            oars.Oar(Hand.Right).Water = stream;
            Rigidbody body = boat.Body;
            Transform view = body.transform;
            var wait = new WaitForFixedUpdate();

            for (int i = 0; i < 288; i++) // 4 s: afloat and carried by the current
            {
                yield return wait;
            }
            float speedBefore = boat.Speed;
            Assert.Greater(speedBefore, 0.05f, "control: the free boat drifts with the current");

            capturing = true;
            Vector3 viewBefore = view.position;
            boat.SetMoored(true);
            Vector3 held = body.position;
            float heading = boat.Heading;
            // The rendered pose may still close the last interpolation gap, never more than one step of travel.
            float gap = boat.Tuning.MaxSpeed * Time.fixedDeltaTime + 0.002f;
            Assert.LessOrEqual((viewBefore - held).magnitude, gap, "rendered pose vs held pose at the moment of mooring, m");

            float maxViewStep = 0f;
            float maxDrift = 0f;
            float maxYaw = 0f;
            Vector3 lastView = viewBefore;
            for (int frame = 0; frame < 90; frame++) // every rendered frame
            {
                yield return null;
                maxViewStep = Mathf.Max(maxViewStep, (view.position - lastView).magnitude);
                lastView = view.position;
                maxDrift = Mathf.Max(maxDrift, (body.position - held).magnitude);
                Assert.LessOrEqual((view.position - held).magnitude, gap, "rendered pose stays at the held pose, m");
            }
            for (int i = 0; i < 144; i++) // 2 s more in the current
            {
                yield return wait;
                maxDrift = Mathf.Max(maxDrift, (body.position - held).magnitude);
                maxYaw = Mathf.Max(maxYaw, Mathf.Abs(Mathf.DeltaAngle(heading, boat.Heading)));
            }
            yield return null;
            float viewError = (view.position - held).magnitude;
            Debug.Log("MOORING fixed_update speed_before=" + F(speedBefore) + " m/s drift=" + F(maxDrift) + " m (<= "
                + F(MaxDriftMeters) + ") yaw=" + F(maxYaw) + " deg view_step_max=" + F(maxViewStep) + " m (<= " + F(gap)
                + ") view_error_end=" + F(viewError) + " m (<= 0.001)");
            Assert.IsTrue(body.isKinematic);
            Assert.LessOrEqual(maxDrift, MaxDriftMeters, "moored boat position drift (FixedUpdate path), m");
            Assert.LessOrEqual(maxYaw, MaxYawDriftDegrees, "moored boat yaw drift (FixedUpdate path), deg");
            Assert.LessOrEqual(maxViewStep, gap, "largest move of the rendered boat in one frame after mooring (pop), m");
            Assert.LessOrEqual(viewError, 0.001f, "rendered pose = held pose once interpolation has caught up, m");
            Assert.LessOrEqual(oars.PinDrift(Hand.Left), RowingScenarios.MaxPinDrift, "left oar on its oarlock, m");
            Assert.LessOrEqual(oars.PinDrift(Hand.Right), RowingScenarios.MaxPinDrift, "right oar on its oarlock, m");

            // Cast off on still water: no kick.
            WaterQuery still = WaterQuery.Flat(0f);
            boat.Water = still;
            oars.Oar(Hand.Left).Water = still;
            oars.Oar(Hand.Right).Water = still;
            boat.SetMoored(false);
            Assert.IsFalse(body.isKinematic);
            float kick = 0f;
            for (int i = 0; i < 36; i++) // 0.5 s
            {
                yield return wait;
                kick = Mathf.Max(kick, body.linearVelocity.magnitude);
            }
            for (int i = 0; i < 180; i++) // up to 3 s after the release
            {
                yield return wait;
            }
            float draft = boat.LastHull.Draft;
            Debug.Log("MOORING fixed_update release kick_speed=" + F(kick) + " m/s (<= " + F(MaxReleaseSpeed) + ") draft_3s="
                + F(draft) + " m");
            Assert.LessOrEqual(kick, MaxReleaseSpeed, "speed (3D) in the first 0.5 s after the release, m/s");
            Assert.That(draft, Is.InRange(RowingScenarios.RestDraftMeters - FloatTolerance, RowingScenarios.RestDraftMeters + FloatTolerance),
                "draft 3 s after the release is in the rest band, m");
            AssertNoProblems();
        }
    }
}
