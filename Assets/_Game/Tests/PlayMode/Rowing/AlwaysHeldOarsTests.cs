using MyVrGame.Boat;
using MyVrGame.Controls;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVrGame.Rowing.Tests
{
    /// <summary>
    /// 02-gameplay.md "Rowing" (player action, rule 3) and "Controls": left hand = left oar, right hand = right oar,
    /// each held only while that hand's Grip is held (user 2026-12-12, kept after "keep the Grip, but the virtual hand
    /// sticks to the oar"): release the Grip and the oar rests, blade out, rowing nothing (GripToHold off = always held); the oars never leave their oarlocks; a hand off the handle's sphere only shows the
    /// ghost hand; an untracked or broken hand pose lets its oar rest. On the shipped BoatRig prefab with a real
    /// InputGateway registered in the shipped anchor (hands through <c>SimulateHand</c>), own physics scene, 1/72 s.
    /// </summary>
    public sealed class AlwaysHeldOarsTests
    {
        private const string PrefabPath = "Assets/_Game/Prefabs/BoatRig.prefab";
        private const float Dt = 1f / 72f;

        private static int sceneCount;
        private Scene scene;
        private GameObject gatewayGo;
        private InputGateway gateway;
        private RowingScenarioRig rig;

        [SetUp]
        public void SetUp()
        {
#if UNITY_EDITOR
            GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(prefab, PrefabPath + " is missing: run the scene builder.");
            scene = SceneManager.CreateScene("AlwaysHeldOars" + sceneCount++, new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            GameObject instance = Object.Instantiate(prefab);
            SceneManager.MoveGameObjectToScene(instance, scene);
            rig = RowingScenarioRig.Create(instance, scene.GetPhysicsScene(), 0f);

            var anchor = new UnityEditor.SerializedObject(rig.Oars).FindProperty("inputAnchor").objectReferenceValue;
            Assert.IsInstanceOf<InputGatewayAnchor>(anchor, "OarRig.inputAnchor not wired: run the scene builder.");
            gatewayGo = new GameObject("Gateway");
            gatewayGo.SetActive(false);
            gateway = gatewayGo.AddComponent<InputGateway>();
            var so = new UnityEditor.SerializedObject(gateway);
            so.FindProperty("gatewayAnchor").objectReferenceValue = anchor;
            so.ApplyModifiedPropertiesWithoutUndo();
            gatewayGo.SetActive(true);
            RowingScenarios.Settle(rig, 2f);
#else
            Assert.Ignore("Needs the Editor (loads the prefab through the AssetDatabase).");
#endif
        }

        [TearDown]
        public void TearDown()
        {
            if (gatewayGo != null)
            {
                Object.DestroyImmediate(gatewayGo);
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

        /// <summary>
        /// Puts the hand at a point of the boat frame, through the gateway exactly as a controller would arrive: the
        /// gateway object stands where the rig root follows the seat, so the pose is rig-local there.
        /// </summary>
        private void PlaceInBoat(Hand hand, Vector3 boatLocal, float grip = 1f)
        {
            Rigidbody boat = rig.Boat.Body;
            BoatSeat seat = rig.Root.GetComponentInChildren<BoatSeat>();
            Vector3 seatOffset = Quaternion.Inverse(boat.rotation) * (seat.transform.position - boat.position);
            seatOffset.y = 0f;
            RigPoseMath.FollowPose(boat.position, boat.rotation, seatOffset, seat.RestEyeY, out Vector3 rigPosition, out Quaternion rigRotation);
            gatewayGo.transform.SetPositionAndRotation(rigPosition, rigRotation);
            gateway.SimulateHand(hand, boat.position + boat.rotation * boatLocal, rigRotation, grip);
        }

        private Vector3 HandleInBoat(Hand hand)
        {
            Rigidbody boat = rig.Boat.Body;
            Rigidbody oar = rig.Oars.Oar(hand).Body;
            Vector3 handle = oar.position + oar.rotation * new Vector3(0f, rig.Oars.Geometry(hand).Inboard, 0f);
            return Quaternion.Inverse(boat.rotation) * (handle - boat.position);
        }

        private void Run(float seconds, System.Action everyStep = null)
        {
            int n = Mathf.RoundToInt(seconds / Dt);
            for (int i = 0; i < n; i++)
            {
                everyStep?.Invoke();
                rig.Step(Dt);
            }
        }

        [Test]
        public void TrackedHands_GripHeld_EachHandHoldsItsOwnOar_HandleAtTheHand()
        {
            OarGeometry left = rig.Oars.Geometry(Hand.Left);
            OarGeometry right = rig.Oars.Geometry(Hand.Right);
            Vector3 leftTarget = OarMath.HandlePoint(left, 0.3f, 0.05f);
            Vector3 rightTarget = OarMath.HandlePoint(right, -0.2f, -0.1f);

            Run(1.5f, () =>
            {
                PlaceInBoat(Hand.Left, leftTarget);
                PlaceInBoat(Hand.Right, rightTarget);
            });

            Assert.IsTrue(rig.Oars.IsHeld(Hand.Left));
            Assert.IsTrue(rig.Oars.IsHeld(Hand.Right));
            Assert.Less((HandleInBoat(Hand.Left) - leftTarget).magnitude, 0.03f, "left handle at the left hand (ghost limit 30 mm)");
            Assert.Less((HandleInBoat(Hand.Right) - rightTarget).magnitude, 0.03f, "right handle at the right hand");
            Assert.IsFalse(rig.Oars.GhostVisible(Hand.Left));
            Assert.Less(HandleInBoat(Hand.Left).x, 0f, "left hand holds the port oar");
            Assert.Greater(HandleInBoat(Hand.Right).x, 0f, "right hand holds the starboard oar");
        }

        [Test]
        public void OarGrip_UsesOnlyItsOwnHandleAndClearsWhenTheTrackedHandLetsGo()
        {
            Vector3 left = OarMath.HandlePoint(rig.Oars.Geometry(Hand.Left),.22f,-.11f);
            Vector3 right = OarMath.HandlePoint(rig.Oars.Geometry(Hand.Right),.2f,-.1f);
            Run(1f,() =>
            {
                PlaceInBoat(Hand.Left,left,0f);
                PlaceInBoat(Hand.Right,right);
            });
            rig.Oars.ApplyHandVisuals();
            Assert.IsFalse(gateway.TryGetOarGrip(Hand.Left,out _),"the open left hand cannot stick to either handle");
            Assert.IsTrue(gateway.TryGetOarGrip(Hand.Right,out Pose socket));
            Transform shaft = rig.Oars.Oar(Hand.Right).transform;
            Assert.That(Vector3.Distance(socket.position,shaft.TransformPoint(0f,rig.Oars.Geometry(Hand.Right).Inboard,0f)),
                Is.LessThan(.0005f),"visual grip centre is the exact drawn handle");
            Assert.That(Vector3.Dot(socket.rotation*Vector3.right,shaft.up),Is.LessThan(-.999f),
                "the right wrist spans the cylinder instead of meeting it end-on");
            Assert.IsFalse(gateway.TryGetVisualAttach(Hand.Right,out _),"rowing does not steal puzzle palm ownership");

            Run(1f,() =>
            {
                PlaceInBoat(Hand.Right,right,0f);
                PlaceInBoat(Hand.Left,left);
            });
            rig.Oars.ApplyHandVisuals();
            Assert.IsFalse(gateway.TryGetOarGrip(Hand.Right,out _));
            Assert.IsTrue(gateway.TryGetOarGrip(Hand.Left,out socket));
            shaft=rig.Oars.Oar(Hand.Left).transform;
            Assert.That(Vector3.Dot(socket.rotation*Vector3.right,shaft.up),Is.GreaterThan(.999f),
                "the left wrist is mirrored correctly on its own side");
        }

        [Test]
        public void GripToHoldOff_NoGrip_OarsHeld_HandleAtTheHand()
        {
            OarGeometry right = rig.Oars.Geometry(Hand.Right);
            Vector3 target = OarMath.HandlePoint(right, 0.4f, -0.3f);
            Assert.IsTrue(rig.Oars.GripToHold, "shipped BoatRig: Grip to hold (user 2026-12-12)");
            rig.Oars.GripToHold = false;

            Run(1.5f, () =>
            {
                PlaceInBoat(Hand.Left, OarMath.HandlePoint(rig.Oars.Geometry(Hand.Left), 0.4f, -0.3f), 0f);
                PlaceInBoat(Hand.Right, target, 0f);
            });

            Assert.IsTrue(rig.Oars.IsHeld(Hand.Left), "tracked hand = held, no Grip");
            Assert.IsTrue(rig.Oars.IsHeld(Hand.Right));
            Assert.Less((HandleInBoat(Hand.Right) - target).magnitude, 0.03f, "the handle follows the hand without a Grip");
        }

        [Test]
        public void TrackedHands_NoGrip_OarsNotHeld_RestBladeOut()
        {
            OarGeometry right = rig.Oars.Geometry(Hand.Right);
            Vector3 target = OarMath.HandlePoint(right, 0.4f, -0.3f); // where a held oar's blade would be in the water

            Run(1.5f, () =>
            {
                PlaceInBoat(Hand.Left, OarMath.HandlePoint(rig.Oars.Geometry(Hand.Left), 0.4f, -0.3f), 0f);
                PlaceInBoat(Hand.Right, target, 0f);
            });

            Assert.IsFalse(rig.Oars.IsHeld(Hand.Left), "no Grip, no oar");
            Assert.IsFalse(rig.Oars.IsHeld(Hand.Right));
            Assert.IsFalse(rig.Right.InWater, "an oar nobody grips rests with its blade out of the water");
            Assert.Greater((HandleInBoat(Hand.Right) - target).magnitude, 0.05f, "the handle does not follow a hand that does not grip");
        }

        [Test]
        public void GripReleasedMidStroke_OarRestsAndRowsNothing_GripAgain_HeldAgain()
        {
            OarGeometry right = rig.Oars.Geometry(Hand.Right);
            Vector3 target = OarMath.HandlePoint(right, 0.4f, -0.3f); // blade in the water
            Run(1f, () => PlaceInBoat(Hand.Right, target));
            Assert.IsTrue(rig.Oars.IsHeld(Hand.Right), "setup: gripped");
            Assert.IsTrue(rig.Right.InWater, "setup: blade in the water");

            // Grip relaxed under the release threshold (GripLatch 0.35): the hand lets go.
            Run(1.5f, () => PlaceInBoat(Hand.Right, target, 0.2f));
            Assert.IsFalse(rig.Oars.IsHeld(Hand.Right));
            Assert.IsFalse(rig.Right.InWater, "released oar rests, blade out");

            // Hand sweeping as if rowing without the Grip: the boat stays where it is.
            Vector3 start = rig.Boat.Body.position;
            float t = 0f;
            Run(3f, () =>
            {
                t += Dt;
                PlaceInBoat(Hand.Right, OarMath.HandlePoint(right, 0.4f * Mathf.Sin(t * 3f), -0.3f), 0f);
            });
            Assert.Less((rig.Boat.Body.position - start).magnitude, 0.05f, "no Grip = no rowing");

            Run(1.5f, () => PlaceInBoat(Hand.Right, target));
            Assert.IsTrue(rig.Oars.IsHeld(Hand.Right), "Grip again: the oar is back in the hand");
            Assert.Less((HandleInBoat(Hand.Right) - target).magnitude, 0.03f);
        }

        [Test]
        public void HandFarOffTheHandleSphere_OarStaysInItsOarlock_GhostShown()
        {
            OarGeometry right = rig.Oars.Geometry(Hand.Right);
            rig.Oars.ResetStatistics();

            // A hand 0.8 m above the boat and far forward, the other pulling 1 m astern: full-speed mismatched pulls.
            Run(3f, () =>
            {
                PlaceInBoat(Hand.Right, right.Pin + new Vector3(-0.2f, 0.8f, 1.5f));
                PlaceInBoat(Hand.Left, rig.Oars.Geometry(Hand.Left).Pin + new Vector3(0.1f, -0.6f, -1.0f));
            });

            Assert.LessOrEqual(rig.Oars.MaxPinDrift, 0.005f, "02-gameplay.md: pin drift ≤ 5 mm — the oar never leaves its oarlock");
            Assert.IsTrue(rig.Oars.GhostVisible(Hand.Right), "07-comfort.md: ghost hand above 30 mm");
            rig.Oars.Angles(Hand.Right, out float sweep, out float lift);
            Assert.LessOrEqual(Mathf.Abs(sweep), right.SweepMax + 0.03f, "sweep inside the limit");
            Assert.GreaterOrEqual(lift, right.LiftMin - 0.03f);
            Assert.LessOrEqual(lift, right.LiftMax + 0.03f);
            Assert.AreEqual(0, rig.Boat.LimitClampCount, "no comfort clamp from hands yanking the oars");
        }

        [Test]
        public void TrackingLost_OarRestsBladeOutOfWater_ThenComesBackToTheHand()
        {
            OarGeometry right = rig.Oars.Geometry(Hand.Right);
            Vector3 target = OarMath.HandlePoint(right, 0.4f, -0.3f); // blade in the water
            Run(1f, () => PlaceInBoat(Hand.Right, target));
            Assert.IsTrue(rig.Right.InWater, "setup: blade in the water");

            gateway.StopSimulation();
            Run(1.5f);

            Assert.IsFalse(rig.Oars.IsHeld(Hand.Right));
            Assert.IsFalse(rig.Right.InWater, "an oar nobody holds rests with its blade out of the water");

            Run(1.5f, () => PlaceInBoat(Hand.Right, target));
            Assert.IsTrue(rig.Oars.IsHeld(Hand.Right));
            Assert.Less((HandleInBoat(Hand.Right) - target).magnitude, 0.03f);
        }

        [Test]
        public void HandPoseNotFinite_CountsAsUntracked_NothingBreaks()
        {
            Run(0.5f, () =>
            {
                rig.Oars.DriveHands(new Vector3(float.NaN, 0f, 0f), new Vector3(0f, float.PositiveInfinity, 0f));
            });

            Assert.IsFalse(rig.Oars.IsHeld(Hand.Left));
            Assert.IsFalse(rig.Oars.IsHeld(Hand.Right));
            Vector3 p = rig.Right.Body.position;
            Assert.IsFalse(float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsNaN(p.z));
            Assert.IsFalse(float.IsNaN(rig.Boat.Body.position.x));
            Assert.LessOrEqual(rig.Oars.MaxPinDrift, 0.005f);
        }

        [Test]
        public void HandsPushWithBladesInTheWater_BoatMovesForward()
        {
            // 02-gameplay.md: push the handles toward the bow with the blades in = forward.
            rig.Begin(RowingStroke.Normal());
            while (rig.Script.StrokeIndex < 1 && rig.Steps < 400)
            {
                rig.Step(Dt);
            }

            Assert.Greater(rig.Boat.ForwardSpeed, 0.2f);
        }
    }
}
