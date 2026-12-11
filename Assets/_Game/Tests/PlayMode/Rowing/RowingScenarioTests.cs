using System.Text;
using MyVrGame.Boat;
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
