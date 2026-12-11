using System.Text;
using MyVrGame.Boat;
using MyVrGame.Water;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVrGame.Paddle.Tests
{
    /// <summary>
    /// Acceptance of the core action: the scripted paddling scenarios of 02-gameplay.md "Paddling" (scenario table,
    /// numbers table) and the limits of 07-comfort.md, on the shipped <c>BoatRig</c> prefab with its tuning assets.
    /// Every scenario is driven only through <c>PaddleGrip.DriveHands</c> fed by <c>StrokeScript</c>
    /// (<see cref="PaddleScenarioRig"/>), in its own physics scene stepped at 1/72 s. Each prints
    /// <c>SCENARIO &lt;name&gt; value=… band=… PASS|FAIL</c> lines.
    /// </summary>
    public sealed class PaddlingScenarioTests
    {
        private const string PrefabPath = "Assets/_Game/Prefabs/BoatRig.prefab";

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

        private PaddleScenarioRig MakeRig()
        {
#if UNITY_EDITOR
            GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(prefab, PrefabPath + " is missing: run the scene builder.");
            Dispose();
            scene = SceneManager.CreateScene("PaddlingScenario" + sceneCount++, new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            GameObject instance = Object.Instantiate(prefab);
            SceneManager.MoveGameObjectToScene(instance, scene);
            return PaddleScenarioRig.Create(instance, scene.GetPhysicsScene(), StrokeGeometry.Default, 0f);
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
            Report(log, PaddleScenarios.RestDraft(MakeRig(), log));
        }

        [Test]
        public void OneNormalStrokeFromRest_Adds05To07()
        {
            var log = new StringBuilder();
            Report(log, PaddleScenarios.OneStroke(MakeRig(), log));
        }

        [Test]
        public void NormalAlternating60s_CruiseInBand_StraightLine()
        {
            var log = new StringBuilder();
            Report(log, PaddleScenarios.Alternating(MakeRig(), log, StrokeKind.Normal, 60f, PaddleScenarios.Dt, true, out _));
        }

        [Test]
        public void HardAlternating60s_TerminalUnder25_NoReleases_RollUnder2()
        {
            var log = new StringBuilder();
            Report(log, PaddleScenarios.Alternating(MakeRig(), log, StrokeKind.Hard, 60f, PaddleScenarios.Dt, true, out _));
        }

        [Test]
        public void NormalOneSide10Strokes_Turns15To25DegreesPerStroke()
        {
            var log = new StringBuilder();
            Report(log, PaddleScenarios.OneSide(MakeRig(), log));
        }

        [Test]
        public void SweepOneSide_Pivots20To30DegreesPerSecond()
        {
            var log = new StringBuilder();
            Report(log, PaddleScenarios.Sweep(MakeRig(), log));
        }

        [Test]
        public void StopAt15_HalfIn25To4s_SlowIn8To12s()
        {
            var log = new StringBuilder();
            Report(log, PaddleScenarios.CoastDown(MakeRig(), log));
        }

        [Test]
        public void BladeOutOfWater_HandsPushing_BoatDoesNotMove()
        {
            var log = new StringBuilder();
            Report(log, PaddleScenarios.ClosedSystem(MakeRig(), log));
        }

        [Test]
        public void Roll10Degrees_UprightWithin3s()
        {
            var log = new StringBuilder();
            Report(log, PaddleScenarios.Stability(MakeRig(), log));
        }

        [Test]
        public void RockWallAtMaxSpeed_DecelerationUnder3()
        {
            var log = new StringBuilder();
            Report(log, PaddleScenarios.Collision(MakeRig(), log, 6f));
        }

        [Test]
        public void AcrossCurrentLaneEdge_CurrentOnlyYawUnder10()
        {
            var log = new StringBuilder();
            Report(log, PaddleScenarios.CurrentOnly(MakeRig(), log, new LaneDouble(), -6f));
        }

        [Test]
        public void Timestep_72And144HzAgree_NoBlowUp()
        {
            var log = new StringBuilder();
            PaddleScenarioRig coarse = MakeRig();
            // Both rigs must be alive at once: the second gets its own scene.
            Scene first = scene;
            scene = default;
            PaddleScenarioRig fine = MakeRig();
            bool pass = PaddleScenarios.Timestep(coarse, fine, log);
            foreach (GameObject root in first.GetRootGameObjects())
            {
                Object.DestroyImmediate(root);
            }
            SceneManager.UnloadSceneAsync(first);
            Report(log, pass);
        }

        [Test]
        public void Cost_PhysicsUnder1msPerStep_ZeroGC()
        {
            var log = new StringBuilder();
            Report(log, PaddleScenarios.Cost(MakeRig(), log));
        }
    }
}
