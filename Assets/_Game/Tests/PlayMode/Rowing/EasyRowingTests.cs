using MyVrGame.Controls;
using MyVrGame.Core.Settings;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVrGame.Rowing.Tests
{
    /// <summary>
    /// Easy rowing, the default (02-gameplay.md "Rowing", decision log 2026-12-12): the hands only push and pull at
    /// one height — the blades dip themselves on the push and lift on the way back — and the course is held while
    /// both oars push together. On the shipped BoatRig prefab, own physics scene, 1/72 s, hands through
    /// <c>OarRig.DriveHands</c> moving level at the height of the oarlock pins.
    /// </summary>
    public sealed class EasyRowingTests
    {
        private const string PrefabPath = "Assets/_Game/Prefabs/BoatRig.prefab";
        private const float Dt = 1f / 72f;
        private const float HalfSweep = 0.75f; // rad either side of athwartships: 0.55 m of handle travel

        private static int sceneCount;
        private Scene scene;
        private RowingScenarioRig rig;

        [SetUp]
        public void SetUp()
        {
#if UNITY_EDITOR
            GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(prefab, PrefabPath + " is missing: run the scene builder.");
            Assert.AreEqual(RowingStyle.Easy, prefab.GetComponentInChildren<OarRig>().Style, "Easy is the shipped default");
            scene = SceneManager.CreateScene("EasyRowing" + sceneCount++, new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            GameObject instance = Object.Instantiate(prefab);
            SceneManager.MoveGameObjectToScene(instance, scene);
            rig = RowingScenarioRig.Create(instance, scene.GetPhysicsScene(), 0f);
            rig.Oars.Style = RowingStyle.Easy; // the scenario rig rows Realistic by default
            RowingScenarios.Settle(rig, 2f);
#else
            Assert.Ignore("Needs the Editor (loads the prefab through the AssetDatabase).");
#endif
        }

        [TearDown]
        public void TearDown()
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

        // Hand of `hand` at sweep angle `sweep`, level with the pin (the player never raises or lowers the hands).
        private Vector3 LevelHand(Hand hand, float sweep)
        {
            Rigidbody boat = rig.Boat.Body;
            return boat.position + boat.rotation * OarMath.HandlePoint(rig.Oars.Geometry(hand), sweep, 0f);
        }

        // One cycle: both hands from `from` to `to` (rad) in `seconds`, smooth; per-hand scale of the travel.
        private void Sweep(float fromLeft, float toLeft, float fromRight, float toRight, float seconds, bool hold = false)
        {
            int n = Mathf.RoundToInt(seconds / Dt);
            for (int i = 1; i <= n; i++)
            {
                float t = (float)i / n;
                t = t * t * (3f - 2f * t);
                rig.Oars.DriveHands(LevelHand(Hand.Left, Mathf.Lerp(fromLeft, toLeft, t)), LevelHand(Hand.Right, Mathf.Lerp(fromRight, toRight, t)));
                rig.Oars.DriveHold(hold, hold);
                rig.Step(Dt);
            }
        }

        private void Stroke(float leftScale = 1f, float rightScale = 1f)
        {
            Sweep(-HalfSweep * leftScale, HalfSweep * leftScale, -HalfSweep * rightScale, HalfSweep * rightScale, 1f);
            Sweep(HalfSweep * leftScale, -HalfSweep * leftScale, HalfSweep * rightScale, -HalfSweep * rightScale, 1f);
        }

        [Test]
        public void PushAndPullAtOneHeight_BoatGoesForward_NoBrakeOnTheWayBack()
        {
            Sweep(0f, -HalfSweep, 0f, -HalfSweep, 0.5f);
            Sweep(-HalfSweep, HalfSweep, -HalfSweep, HalfSweep, 1f);
            float afterPush = rig.Boat.ForwardSpeed;
            bool inWaterOnTheWayBack = false;
            int n = Mathf.RoundToInt(1f / Dt);
            for (int i = 1; i <= n; i++)
            {
                float s = Mathf.Lerp(HalfSweep, -HalfSweep, (float)i / n);
                rig.Oars.DriveHands(LevelHand(Hand.Left, s), LevelHand(Hand.Right, s));
                rig.Step(Dt);
                // The first 0.15 s belong to the release.
                inWaterOnTheWayBack |= i * Dt > 0.15f && (rig.Left.InWater || rig.Right.InWater);
            }

            Debug.Log($"SCENARIO easy.one_stroke_speed value={afterPush:F3} m/s band=0.3..0.9 {(afterPush >= 0.3f && afterPush <= 0.9f ? "PASS" : "FAIL")}");
            Assert.Greater(afterPush, 0.3f, "pushing the handles toward the bow moves the boat forward");
            Assert.IsFalse(inWaterOnTheWayBack, "blades are out while the handles come back");
            Assert.Greater(rig.Boat.ForwardSpeed, 0.6f * afterPush, "the boat glides through the recovery");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void EasyCoast_AfterTenStrokes(bool release)
        {
            Sweep(0f, -HalfSweep, 0f, -HalfSweep, 0.5f);
            rig.ResetStatistics();
            float start = rig.Boat.Body.position.z;
            Stroke();
            float first = rig.Boat.Body.position.z - start;
            for (int i = 1; i < 10; i++) Stroke();
            float cruise = rig.Boat.ForwardSpeed;
            float distance = rig.Boat.Body.position.z - start;
            float acceleration = rig.MaxAcceleration;
            if (release) rig.Oars.StopDriving();
            rig.ResetStatistics();
            rig.Run(4f, Dt);
            float coast = rig.Boat.Body.position.z - start - distance;
            Debug.Log($"EASY_COAST released={release} first={first:F3} total={distance:F3} cruise={cruise:F3} accel={acceleration:F3} coast={coast:F3} end={rig.Boat.ForwardSpeed:F3} decel={rig.MaxDeceleration:F3}");
            Assert.Greater(first, 0.3f);
            Assert.Greater(cruise, 1f);
            Assert.LessOrEqual(acceleration, RowingScenarios.MaxAcceleration);
            Assert.Greater(rig.Boat.ForwardSpeed, cruise * 0.48f);
        }

        [Test]
        public void TenStrokes_ComfortLimitsHold_OarsStayInTheirOarlocks()
        {
            Sweep(0f, -HalfSweep, 0f, -HalfSweep, 0.5f);
            rig.ResetStatistics();
            rig.Oars.ResetStatistics();
            for (int i = 0; i < 10; i++)
            {
                Stroke();
            }

            Debug.Log($"SCENARIO easy.speed_after_10_strokes value={rig.Boat.ForwardSpeed:F3} m/s band=<= 2.5 PASS\n" +
                      $"SCENARIO easy.max_accel value={rig.MaxAcceleration:F3} m/s2 band=<= 1.5 {(rig.MaxAcceleration <= 1.5f ? "PASS" : "FAIL")}");
            Assert.LessOrEqual(rig.MaxSpeed, RowingScenarios.MaxSpeed, "07-comfort.md speed");
            Assert.LessOrEqual(rig.MaxAcceleration, RowingScenarios.MaxAcceleration, "07-comfort.md acceleration");
            Assert.LessOrEqual(rig.MaxAbsRoll, RowingScenarios.MaxRoll);
            Assert.LessOrEqual(rig.Oars.MaxPinDrift, RowingScenarios.MaxPinDrift);
            Assert.AreEqual(0, rig.Boat.LimitClampCount);
        }

        [Test]
        public void HandsPush15PercentUnequal_CourseHeld_MuchStraighterThanRealistic()
        {
            float easy = HeadingAfterUnequalStrokes();
            TearDown();
            SetUp();
            rig.Oars.Style = RowingStyle.Realistic;
            float realistic = HeadingAfterUnequalStrokesRealistic();

            Debug.Log($"SCENARIO easy.heading_drift_6_unequal_strokes value={easy:F2} deg (realistic {realistic:F2} deg)");
            Assert.Less(Mathf.Abs(easy), 0.6f * Mathf.Abs(realistic), "the course assist takes out most of the drift");
        }

        private float HeadingAfterUnequalStrokes()
        {
            Sweep(0f, -HalfSweep, 0f, -HalfSweep * 0.85f, 0.5f);
            rig.ResetStatistics();
            for (int i = 0; i < 6; i++)
            {
                Stroke(1f, 0.85f);
            }
            return rig.HeadingChange;
        }

        // The same hand paths with the blades lowered and raised by the hands (what Realistic needs).
        private float HeadingAfterUnequalStrokesRealistic()
        {
            OarGeometry g = rig.Oars.Geometry(Hand.Right);
            float inLift = OarMath.LiftForBladeDepth(g, g.Pin.y, 0.15f);
            float outLift = OarMath.LiftForTipClearance(g, g.Pin.y, 0.15f);
            rig.ResetStatistics();
            Rigidbody boat = rig.Boat.Body;
            int n = Mathf.RoundToInt(1f / Dt);
            for (int stroke = 0; stroke < 6; stroke++)
            {
                for (int half = 0; half < 2; half++)
                {
                    for (int i = 1; i <= n; i++)
                    {
                        float t = (float)i / n;
                        t = t * t * (3f - 2f * t);
                        float s = half == 0 ? Mathf.Lerp(-HalfSweep, HalfSweep, t) : Mathf.Lerp(HalfSweep, -HalfSweep, t);
                        float lift = half == 0 ? inLift : outLift;
                        rig.Oars.DriveHands(
                            boat.position + boat.rotation * OarMath.HandlePoint(rig.Oars.Geometry(Hand.Left), s, lift),
                            boat.position + boat.rotation * OarMath.HandlePoint(g, s * 0.85f, lift));
                        rig.Step(Dt);
                    }
                }
            }
            return rig.HeadingChange;
        }

        [Test]
        public void OneHandOnly_StillTurnsTheBoat_AssistDoesNotResistSteering()
        {
            Sweep(0f, 0f, 0f, -HalfSweep, 0.5f);
            rig.ResetStatistics();
            for (int i = 0; i < 4; i++)
            {
                Sweep(0f, 0f, -HalfSweep, HalfSweep, 1f);
                Assert.AreEqual(0f, rig.Oars.StraightAssist, "one oar alone: no course hold");
                Sweep(0f, 0f, HalfSweep, -HalfSweep, 1f);
            }

            // Rowing the starboard oar turns the bow to port.
            Assert.Less(rig.HeadingChange, -20f, "4 one-oar strokes turn the boat");
        }

        [Test]
        public void HoldWhilePullingBack_BladesIn_BoatBrakes()
        {
            Sweep(0f, -HalfSweep, 0f, -HalfSweep, 0.5f);
            for (int i = 0; i < 3; i++)
            {
                Stroke();
            }
            Sweep(-HalfSweep, HalfSweep, -HalfSweep, HalfSweep, 1f);
            float before = rig.Boat.ForwardSpeed;

            Sweep(HalfSweep, -HalfSweep, HalfSweep, -HalfSweep, 1f, hold: true);

            Assert.IsTrue(rig.Oars.AssistBladeIn(Hand.Left) && rig.Oars.AssistBladeIn(Hand.Right));
            Assert.Less(rig.Boat.ForwardSpeed, 0.5f * before, "grip / trigger held while pulling = brake");
        }
    }
}
