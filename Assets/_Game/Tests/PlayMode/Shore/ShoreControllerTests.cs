using System.Collections;
using System.Collections.Generic;
using MyVrGame.Boat;
using MyVrGame.Controls;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MyVrGame.Shore.Tests
{
    /// <summary>
    /// Stepping between the boat and a landing spot (02-gameplay.md 4b) on the shipped <c>BoatRig</c> prefab, A pressed
    /// through <see cref="InputGateway.SimulateButtons"/>: offered only near and slow, one haptic tick, A → on foot at
    /// the stand point with the boat moored and the seat empty; next to the boat A → seated again, boat released.
    /// No fader here: the steps happen at once (the fade itself is covered by the screen fader tests).
    /// </summary>
    public sealed class ShoreControllerTests
    {
        private const string BoatPrefab = "Assets/_Game/Prefabs/BoatRig.prefab";
        private const string SeatAnchorAsset = "Assets/_Game/Data/Anchors/BoatSeatAnchor.asset";

        private readonly List<Object> objects = new List<Object>();
        private InputGateway gateway;
        private ShoreController shore;
        private WalkBody body;
        private BoatSeat seat;
        private BoatBody boat;
        private LandingSpot spot;

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in objects)
            {
                if (o != null)
                {
                    Object.DestroyImmediate(o);
                }
            }
            objects.Clear();
        }

        private T Add<T>(T o) where T : Object
        {
            objects.Add(o);
            return o;
        }

        /// <summary>Boat at the origin (bow +Z), a dock whose near edge is <paramref name="bowGap"/> ahead of the bow.</summary>
        private IEnumerator Build(float bowGap)
        {
#if UNITY_EDITOR
            GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(BoatPrefab);
            var seatAnchor = UnityEditor.AssetDatabase.LoadAssetAtPath<BoatSeatAnchor>(SeatAnchorAsset);
            Assert.IsNotNull(prefab, BoatPrefab + " is missing: run the scene builder.");
            Assert.IsNotNull(seatAnchor, SeatAnchorAsset + " is missing: run the scene builder.");
#else
            GameObject prefab = null;
            BoatSeatAnchor seatAnchor = null;
            Assert.Ignore("Needs the Editor (loads the prefab through the AssetDatabase).");
#endif
            GameObject boatGo = Add(Object.Instantiate(prefab, Vector3.zero, Quaternion.identity));
            seat = boatGo.GetComponentInChildren<BoatSeat>();
            boat = boatGo.GetComponentInChildren<BoatBody>();
            Assert.IsNotNull(seat);
            Assert.IsNotNull(boat);

            var inputAnchor = Add(ScriptableObject.CreateInstance<InputGatewayAnchor>());
            var spots = Add(ScriptableObject.CreateInstance<LandingSpotSet>());

            var gatewayGo = Add(new GameObject("Gateway"));
            gatewayGo.SetActive(false);
            gateway = gatewayGo.AddComponent<InputGateway>();
            SetField(gateway, "gatewayAnchor", inputAnchor);
            gatewayGo.SetActive(true);

            // Dock 2 × 2 m, deck top 0.8 m, near edge bowGap ahead of the bow; stand point 0.5 m onto it, facing +Z.
            float bowZ = seat.BowWorld.z;
            var dockGo = Add(new GameObject("Dock"));
            dockGo.transform.position = new Vector3(0f, 0.7f, bowZ + bowGap + 1f);
            dockGo.AddComponent<BoxCollider>().size = new Vector3(2f, 0.2f, 2f);
            var spotGo = Add(new GameObject("LandingSpot"));
            spotGo.SetActive(false);
            var stand = new GameObject("Stand");
            stand.transform.SetParent(spotGo.transform, false);
            stand.transform.position = new Vector3(0f, 0.8f, bowZ + bowGap + 0.5f);
            spot = spotGo.AddComponent<LandingSpot>();
            SetField(spot, "set", spots);
            SetField(spot, "standPoint", stand.transform);
            SetValue(spot, "dockCenter", new Vector3(0f, 0.8f, bowZ + bowGap + 1f));
            SetValue(spot, "dockSize", new Vector3(2f, 1f, 2f));
            spotGo.SetActive(true);

            var bodyGo = Add(new GameObject("PlayerBody"));
            bodyGo.SetActive(false);
            CharacterController cc = bodyGo.AddComponent<CharacterController>();
            cc.radius = 0.25f;
            cc.height = 1.8f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            body = bodyGo.AddComponent<WalkBody>();
            SetField(body, "inputAnchor", inputAnchor);
            bodyGo.SetActive(true);

            var shoreGo = Add(new GameObject("Shore"));
            shoreGo.SetActive(false);
            shore = shoreGo.AddComponent<ShoreController>();
            SetField(shore, "inputAnchor", inputAnchor);
            SetField(shore, "seatAnchor", seatAnchor);
            SetField(shore, "landingSpots", spots);
            SetField(shore, "walkBody", body);
            shoreGo.SetActive(true);
            Physics.SyncTransforms();
            yield return null;
            yield return null;
        }

        private static void SetField(Object target, string name, Object value)
        {
            var f = target.GetType().GetField(name, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.IsNotNull(f, name);
            f.SetValue(target, value);
        }

        private static void SetValue(Object target, string name, object value)
        {
            var f = target.GetType().GetField(name, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.IsNotNull(f, name);
            f.SetValue(target, value);
        }

        private IEnumerator PressA()
        {
            gateway.SimulateButtons(Hand.Right, Vector2.zero, true);
            yield return null;
            yield return null;
            gateway.SimulateButtons(Hand.Right, Vector2.zero, false);
            yield return null;
        }

        [UnityTest]
        public IEnumerator BowWithinReachAndSlow_OffersOnceWithOneTick()
        {
            yield return Build(1.2f);
            for (int i = 0; i < 10; i++)
            {
                yield return null;
            }
            Assert.IsTrue(shore.StepOffered, "bow 1.2 m ≤ 1.5 m, boat at rest");
            Assert.AreEqual(1, shore.TickCount, "one tick, not one per frame");
        }

        [UnityTest]
        public IEnumerator BowTooFar_NotOffered_ANoEffect()
        {
            yield return Build(1.8f);
            yield return PressA();
            Assert.IsFalse(shore.StepOffered);
            Assert.AreEqual(ShoreState.Seated, shore.State);
            Assert.IsTrue(seat.Occupied);
            Assert.IsFalse(boat.Moored);
        }

        [UnityTest]
        public IEnumerator PressA_StepsAshore_ThenBackIn()
        {
            yield return Build(1.0f);
            yield return PressA();
            Assert.AreEqual(ShoreState.OnFoot, shore.State);
            Assert.IsTrue(body.Active);
            Assert.IsTrue(boat.Moored, "boat moored while ashore");
            Assert.IsFalse(seat.Occupied, "oars let go");
            Assert.AreEqual(0f, ShoreRules.HorizontalDistance(body.transform.position, spot.StandPosition), 0.05f, "on the stand point");

            // The stand point is within 2.0 m of the seat? Walk back toward the boat if not.
            float d = ShoreRules.HorizontalDistance(body.transform.position, seat.transform.position);
            Debug.Log($"SHORE landed {d:F2} m from the seat");
            for (int i = 0; i < 300 && !shore.StepOffered; i++)
            {
                gateway.SimulateButtons(Hand.Right, Vector2.zero, false);
                body.Step(new Vector2(0f, -1f), 0f, 1f / 72f);
                Physics.SyncTransforms();
                yield return null;
            }
            Assert.IsTrue(shore.StepOffered, "next to the boat: stepping back in is offered");
            yield return PressA();
            Assert.AreEqual(ShoreState.Seated, shore.State);
            Assert.IsFalse(body.Active);
            Assert.IsFalse(boat.Moored, "boat released");
            Assert.IsTrue(seat.Occupied);
            Assert.LessOrEqual(boat.Speed, 0.05f, "released without a kick");
        }
    }
}
