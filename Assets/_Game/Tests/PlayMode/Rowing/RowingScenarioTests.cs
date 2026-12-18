using System.Text;
using MyVrGame.Boat;
using MyVrGame.Controls;
using MyVrGame.Core.Settings;
using MyVrGame.Water;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVrGame.Rowing.Tests
{
    /// <summary>
    /// Acceptance of the core action: the scripted rowing scenarios of 02-gameplay.md "Rowing" (scenario table,
    /// numbers table) and the limits of 07-comfort.md, on the shipped <c>BoatRig</c> prefab with its tuning assets.
    /// Every scenario is driven only through <c>OarRig.DriveHands</c> fed by <c>RowingScript</c>
    /// (<see cref="RowingScenarioRig"/>), in its own physics scene stepped at 1/72 s. Each prints
    /// <c>SCENARIO &lt;name&gt; value=… band=… PASS|FAIL</c> lines.
    /// </summary>
    public sealed class RowingScenarioTests
    {
        private const string PrefabPath = "Assets/_Game/Prefabs/BoatRig.prefab";

        private const string LagoonWavesPath = "Assets/_Game/Data/Water/RowingPoolWaves.asset";

        private Scene scene;
        private int sceneCount;

        /// <summary>Test double of a current lane: flows along +X, 0.6 m/s core for |z| ≤ 3 m, 6 m linear ramp = 0.1 (m/s)/m.</summary>
        private sealed class LaneDouble : ICurrentField
        {
            public Vector2 VelocityAt(float x, float z)
            {
                return new Vector2(0.6f * Mathf.Clamp01((9f - Mathf.Abs(z)) / 6f), 0f);
            }
        }

        private RowingScenarioRig MakeRig()
        {
#if UNITY_EDITOR
            GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(prefab, PrefabPath + " is missing: run the scene builder.");
            Dispose();
            scene = SceneManager.CreateScene("RowingScenario" + sceneCount++, new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            GameObject instance = Object.Instantiate(prefab);
            SceneManager.MoveGameObjectToScene(instance, scene);
            return RowingScenarioRig.Create(instance, scene.GetPhysicsScene(), 0f);
#else
            Assert.Ignore("Needs the Editor (loads the prefab through the AssetDatabase).");
            return null;
#endif
        }

        private void Dispose()
        {
            if (scene.IsValid() && scene.isLoaded)
            {
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    Object.DestroyImmediate(root);
                }
                SceneManager.UnloadSceneAsync(scene);
            }
        }

        [TearDown]
        public void TearDown()
        {
            Dispose();
        }

        private static void Report(StringBuilder log, bool pass)
        {
            Debug.Log(log.ToString());
            Assert.IsTrue(pass, log.ToString());
        }

        [TestCase(0f, 2.5f)]
        [TestCase(180f, 1.5f)]
        [TestCase(180f, 2.5f)]
        [TestCase(-35f, 2.5f)]
        [TestCase(-135f, 2.5f)]
        [TestCase(90f, .8f)]
        [TestCase(-90f, .8f)]
        [TestCase(90f, 2.5f)]
        [TestCase(-90f, 2.5f)]
        [TestCase(35f, 2.5f)]
        [TestCase(135f, 2.5f)]
        [TestCase(90f, 1.5f, 2f)]
        [TestCase(-90f, 1.5f, 2f)]
        public void ThinMeshWall_HullStopsAndCanBackAway(float degrees, float speed, float glide = 0f)
        {
            var rig = MakeRig();
            RowingScenarios.Settle(rig);
            var body = rig.Boat.Body;
            var normal = Quaternion.Euler(0f, degrees, 0f) * Vector3.forward;
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            SceneManager.MoveGameObjectToScene(wall, scene);
            Object.DestroyImmediate(wall.GetComponent<BoxCollider>());
            wall.AddComponent<MeshCollider>().sharedMesh = wall.GetComponent<MeshFilter>().sharedMesh;
            wall.transform.SetPositionAndRotation(body.position + normal * 4.1f, Quaternion.LookRotation(normal));
            wall.transform.localScale = new Vector3(40f, 4f, .02f);
            Physics.SyncTransforms();
            void Launch(Vector3 velocity)
            {
                body.linearVelocity = rig.Left.Body.linearVelocity = rig.Right.Body.linearVelocity = velocity;
            }
            Vector3 start = body.position;
            Launch(normal * speed + Vector3.forward * glide);
            float nearest = float.MaxValue;
            for (int i = 0; i < 72 * 7; i++)
            {
                rig.Step(RowingScenarios.Dt);
                nearest = Mathf.Min(nearest, Vector3.Dot(wall.transform.position - body.position, normal));
            }
            Debug.Log($"WALL angle={degrees} speed={speed} glide={glide} forward={body.position.z-start.z:F3} nearest={nearest:F3} decel={rig.MaxDeceleration:F3} yaw={rig.MaxAbsYawRate:F2}");
            Assert.Greater(nearest, degrees == 0f ? 1.79f : degrees == 180f ? 1.54f : .64f);
            Assert.LessOrEqual(rig.MaxDeceleration, 3f);
            if (glide > 0f)
            {
                Assert.Greater(body.position.z - start.z, 4f, "a glancing hit should slide along the wall");
                Assert.Less(Mathf.Abs(Vector3.Dot(body.linearVelocity, normal)), .15f);
            }
            else Assert.Less(rig.Boat.Speed, .15f);
            Assert.LessOrEqual(rig.MaxAbsYawRate, RowingScenarios.MaxYawRate);
            Launch(-normal * .5f);
            rig.Run(1f, RowingScenarios.Dt);
            Assert.Greater(Vector3.Dot(wall.transform.position - body.position, normal), nearest + .2f);
        }

        [Test]
        public void MovingObstacle_ApproachingAtSailSpeed_BrakesBeforeContact()
        {
            var rig = MakeRig();
            RowingScenarios.Settle(rig);
            var body = rig.Boat.Body;
            var obstacle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            SceneManager.MoveGameObjectToScene(obstacle, scene);
            obstacle.transform.position = body.position + Vector3.forward * 4.1f;
            obstacle.transform.localScale = new Vector3(4f, 2f, .1f);
            var other = obstacle.AddComponent<Rigidbody>();
            other.isKinematic = true;
            Physics.SyncTransforms();
            body.linearVelocity = rig.Left.Body.linearVelocity = rig.Right.Body.linearVelocity = Vector3.forward * 2.5f;
            float nearest = float.MaxValue;
            for (int i = 0; i < 72 * 4; i++)
            {
                other.MovePosition(other.position - Vector3.forward * (.18f * RowingScenarios.Dt));
                rig.Step(RowingScenarios.Dt);
                nearest = Mathf.Min(nearest, other.position.z - body.position.z);
            }
            Debug.Log($"MOVING nearest={nearest:F3} decel={rig.MaxDeceleration:F3} yaw={rig.MaxAbsYawRate:F2}");
            Assert.Greater(nearest, 1.84f);
            Assert.LessOrEqual(rig.MaxDeceleration, 3f);
            Assert.LessOrEqual(rig.MaxAbsYawRate, RowingScenarios.MaxYawRate);
        }

        [TestCase(1f)]
        [TestCase(-1f)]
        public void PierCorner_CanReverseOutWithoutSpinning(float side)
        {
            var rig = MakeRig();
            RowingScenarios.Settle(rig);
            var body = rig.Boat.Body;
            var start = body.position;
            foreach (Vector3 axis in new[] { Vector3.right * side, Vector3.forward })
            {
                var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                SceneManager.MoveGameObjectToScene(wall, scene);
                wall.transform.SetPositionAndRotation(start + axis * (axis.x != 0f ? 4.3f : 3.9f), Quaternion.LookRotation(axis));
                wall.transform.localScale = new Vector3(12f, 2f, .02f);
            }
            Physics.SyncTransforms();
            Vector3 diagonal = (Vector3.right * side + Vector3.forward).normalized;
            body.linearVelocity = rig.Left.Body.linearVelocity = rig.Right.Body.linearVelocity = diagonal * 2.5f;
            rig.Run(5f, RowingScenarios.Dt);
            Vector3 stopped = body.position - start;
            Debug.Log($"CORNER delta={stopped:F3} decel={rig.MaxDeceleration:F3} yaw={rig.MaxAbsYawRate:F2}");
            Assert.Less(stopped.z, 2.13f);
            Assert.Less(stopped.x * side, 2.1f);
            Assert.LessOrEqual(rig.MaxDeceleration, 3f);
            Assert.LessOrEqual(rig.MaxAbsYawRate, RowingScenarios.MaxYawRate);
            body.linearVelocity = rig.Left.Body.linearVelocity = rig.Right.Body.linearVelocity = -diagonal * .5f;
            rig.Run(1f, RowingScenarios.Dt);
            Assert.Less(Vector3.Dot(body.position - start - stopped, diagonal), -.25f);
        }

        [Test]
        public void Rest_DraftInBand_NoDriftNoSpin()
        {
            var log = new StringBuilder();
            Report(log, RowingScenarios.RestDraft(MakeRig(), log));
        }

        [Test]
        public void OneNormalDoubleStrokeFromRest_Adds05To07()
        {
            var log = new StringBuilder();
            Report(log, RowingScenarios.OneStroke(MakeRig(), log));
        }

        // Fixed hand travel, independent of boat speed. Include fast, deep catches from rest.
        [TestCase(RowingStyle.Realistic, .40f, 25, 1f, .20f, 1.10f)]
        [TestCase(RowingStyle.Easy, .40f, 25, 1f, .20f, 1.60f)]
        [TestCase(RowingStyle.Realistic, .55f, 50, .45f, .25f, 1.20f)]
        [TestCase(RowingStyle.Easy, .55f, 50, .45f, .25f, 1.60f)]
        [TestCase(RowingStyle.Realistic, .40f, 60, .30f, .20f, .60f)]
        [TestCase(RowingStyle.Easy, .40f, 60, .30f, .20f, .60f)]
        [TestCase(RowingStyle.Easy, .62f, 55, .70f, .20f, 2.00f)]
        public void MatchedStrokes_CruiseWithinComfortLimits(RowingStyle style, float travel, int rpm,
            float driveSeconds, float depth, float minimumCruise)
        {
            const float dt = RowingScenarios.Dt;
            var rig = MakeRig();
            RowingScenarios.Settle(rig);
            rig.Oars.Style = style;
            var boat = rig.Boat.Body;
            var left = rig.Oars.Geometry(Hand.Left);
            var right = rig.Oars.Geometry(Hand.Right);
            float up = OarMath.LiftForTipClearance(right, right.Pin.y, .15f);
            float down = OarMath.LiftForBladeDepth(right, right.Pin.y, depth);
            int cycle = Mathf.RoundToInt(60f / rpm / dt);
            int push = Mathf.RoundToInt(driveSeconds / dt);
            float sumAtEight = 0f;
            for (int step = 0; step <= 18 * cycle; step++)
            {
                int i = step % cycle;
                float t = i <= push ? (float)i / push : (float)(cycle - i) / (cycle - push);
                float z = travel * Mathf.SmoothStep(-.5f, .5f, t);
                float lift = Mathf.SmoothStep(up, down, Mathf.Min(i, push - i) / (.15f * push));
                float angle = Mathf.Asin(z / (right.Inboard * Mathf.Cos(lift)));
                if (step == 0) rig.Oars.SnapOars(angle, lift, angle, lift);
                rig.Oars.DriveHands(boat.position + boat.rotation * OarMath.HandlePoint(left, angle, lift),
                    boat.position + boat.rotation * OarMath.HandlePoint(right, angle, lift));
                rig.Step(dt);
                if (step == 8 * cycle) sumAtEight = rig.SumForwardSpeed;
            }
            float cruise = (rig.SumForwardSpeed - sumAtEight) / (10 * cycle);
            Assert.GreaterOrEqual(cruise, minimumCruise);
            Assert.LessOrEqual(rig.MaxSpeed, RowingScenarios.MaxSpeed);
            Assert.LessOrEqual(rig.MaxAcceleration, RowingScenarios.MaxAcceleration);
            Assert.LessOrEqual(rig.MaxDeceleration, 3f);
            Assert.LessOrEqual(rig.MaxAbsYawRate, RowingScenarios.MaxYawRate);
            Assert.LessOrEqual(rig.MaxAbsRoll, RowingScenarios.MaxRoll);
            Assert.Zero(rig.Boat.LimitClampCount);
        }

        [Test]
        public void Normal60s_CruiseInBand_StraightLine_SeparationUnder30mm()
        {
            var log = new StringBuilder();
            Report(log, RowingScenarios.Both(MakeRig(), log, RowingStrokeKind.Normal, 60f, RowingScenarios.Dt, true, out _));
        }

        [Test]
        public void Hard60s_TerminalUnder25_RollUnder2_PinDriftUnder5mm()
        {
            var log = new StringBuilder();
            Report(log, RowingScenarios.Both(MakeRig(), log, RowingStrokeKind.Hard, 60f, RowingScenarios.Dt, true, out _));
        }

        [Test]
        public void OneOar10Strokes_Turns15To25DegreesPerStroke()
        {
            var log = new StringBuilder();
            Report(log, RowingScenarios.OneOar(MakeRig(), log));
        }

        [Test]
        public void PivotPushOnePullOther_20To30DegreesPerSecond()
        {
            var log = new StringBuilder();
            Report(log, RowingScenarios.Pivot(MakeRig(), log));
        }

        [Test]
        public void Easy_Reverse_HoldAndPull_SteadyAstern_NeverJerksForward()
        {
            var log = new StringBuilder();
            Report(log, RowingScenarios.EasyReverse(MakeRig(), log));
        }

        [Test]
        public void Easy_Brake_HoldWithStillHands_StopsUnder4s()
        {
            var log = new StringBuilder();
            Report(log, RowingScenarios.EasyBrake(MakeRig(), log));
        }

        [Test]
        public void StopAt15_HalfIn25To4s_SlowIn8To12s()
        {
            var log = new StringBuilder();
            Report(log, RowingScenarios.CoastDown(MakeRig(), log));
        }

        [Test]
        public void BladesOutOfWater_HandsPushing_BoatDoesNotMove()
        {
            var log = new StringBuilder();
            Report(log, RowingScenarios.ClosedSystem(MakeRig(), log));
        }

        [Test]
        public void Roll10Degrees_UprightWithin3s()
        {
            var log = new StringBuilder();
            Report(log, RowingScenarios.Stability(MakeRig(), log));
        }

        [Test]
        public void RockWallAtMaxSpeed_DecelerationUnder3()
        {
            var log = new StringBuilder();
            Report(log, RowingScenarios.Collision(MakeRig(), log, 6f));
        }

        [Test]
        public void AcrossCurrentLaneEdge_CurrentOnlyYawUnder10()
        {
            var log = new StringBuilder();
            Report(log, RowingScenarios.CurrentOnly(MakeRig(), log, new LaneDouble(), -6f));
        }

        [Test]
        public void Cost_PhysicsUnder1msPerStep_ZeroGC()
        {
            var log = new StringBuilder();
            Report(log, RowingScenarios.Cost(MakeRig(), log));
        }

        [Test]
        public void RestOnLagoonWaves_PeakSpeedYawAndDriftInBand()
        {
#if UNITY_EDITOR
            // The shipped lagoon wave set (same sampler as the water shader: parity is tested in the Water module).
            WaveSet set = UnityEditor.AssetDatabase.LoadAssetAtPath<WaveSet>(LagoonWavesPath);
            Assert.IsNotNull(set, LagoonWavesPath + " missing: run the scene builder.");
            var log = new StringBuilder();
            Report(log, RowingScenarios.RestOnWaves(MakeRig(), log, new WaterQuery(new WaveSampler(set), new ConstantWaterLevel(0f), null), 70f));
#endif
        }

        [Test]
        public void Timestep_72And144HzAgree_NoBlowUp()
        {
            var log = new StringBuilder();
            RowingScenarioRig coarse = MakeRig();
            // Both rigs must be alive at once: the second gets its own scene.
            Scene first = scene;
            scene = default;
            RowingScenarioRig fine = MakeRig();
            bool pass = RowingScenarios.Timestep(coarse, fine, log);
            foreach (GameObject root in first.GetRootGameObjects())
            {
                Object.DestroyImmediate(root);
            }
            SceneManager.UnloadSceneAsync(first);
            Report(log, pass);
        }
    }
}
