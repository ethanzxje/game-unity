using System.Collections;
using System.Reflection;
using MyVrGame.Controls;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MyVrGame.Controls.Tests
{
    /// <summary>
    /// 02-gameplay.md controls "Hand visual vs. world" (decision log 2026-12-12): the hand visual stops at a table top
    /// and slides along it while the tracked hand goes in; a ghost shows past 30 mm (07-comfort.md "Hands"); colliders
    /// off the hand surface layer (boat, oars, props) never move the visual. Driven through the gateway's test seam.
    /// </summary>
    public sealed class HandVisualClampTests
    {
        private const int SurfaceLayer = 30;
        private const float TableTop = 1f;
        private const float Radius = 0.04f;
        private const float Skin = 0.004f;

        private GameObject gatewayGo;
        private GameObject anchor;
        private GameObject clampGo;
        private GameObject table;
        private InputGateway gateway;
        private HandVisualClamp clamp;
        private Transform visual;

        private static void SetField(object target, string name, object value)
        {
            FieldInfo f = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(f, $"{target.GetType().Name}.{name}");
            f.SetValue(target, value);
        }

        private IEnumerator Build(int tableLayer)
        {
            gatewayGo = new GameObject("Gateway");
            gateway = gatewayGo.AddComponent<InputGateway>();
            anchor = new GameObject("LeftHandAnchor");
            visual = new GameObject("LeftHandVisual").transform;
            visual.SetParent(anchor.transform, false);

            table = new GameObject("Table") { layer = tableLayer };
            table.transform.position = new Vector3(0f, TableTop - 0.1f, 0f);
            table.AddComponent<BoxCollider>().size = new Vector3(1f, 0.2f, 1f);

            clampGo = new GameObject("Clamp");
            clampGo.SetActive(false); // fields first: Awake reads them
            clamp = clampGo.AddComponent<HandVisualClamp>();
            SetField(clamp, "gateway", gateway);
            SetField(clamp, "leftVisual", visual);
            SetField(clamp, "surfaces", (LayerMask)(1 << SurfaceLayer));
            clampGo.SetActive(true);
            yield return new WaitForFixedUpdate(); // the collider is in the physics scene
        }

        private IEnumerator MoveHand(Vector3 from, Vector3 to, int frames)
        {
            for (int i = 1; i <= frames; i++)
            {
                Vector3 p = Vector3.Lerp(from, to, i / (float)frames);
                anchor.transform.position = p; // the real rig moves the anchor; the visual hangs under it
                gateway.SimulateHand(Hand.Left, p, Quaternion.identity, 0f);
                yield return null;
            }
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(clampGo);
            Object.DestroyImmediate(gatewayGo);
            Object.DestroyImmediate(anchor);
            Object.DestroyImmediate(table);
        }

        [UnityTest]
        public IEnumerator PuzzleWrist_ReplacesNativeHandAndGhost_WhenPinnedToMirror()
        {
            yield return Build(SurfaceLayer);
            Vector3 target = Vector3.up * 1.4f;
            gateway.PuzzleHands = true;
            gateway.SetVisualAttach(Hand.Left, target);
            gateway.SimulateHand(Hand.Left, target + Vector3.right * 0.12f, Quaternion.identity, 1f);
            yield return null;
            Assert.AreEqual(target, clamp.PalmPosition(Hand.Left));
            Assert.IsTrue(clamp.Hidden(Hand.Left));
            Assert.IsFalse(clamp.GhostVisible(Hand.Left));
            gateway.ClearVisualAttach(Hand.Left);
            gateway.PuzzleHands = false;
            yield return null;
            Assert.IsFalse(clamp.Hidden(Hand.Left));
        }

        [UnityTest]
        public IEnumerator HandPushedIntoTable_VisualStopsOnTop_SlidesAlong_GhostPast30mm_ThenComesBack()
        {
            yield return Build(SurfaceLayer);
            var above = new Vector3(0f, TableTop + 0.2f, 0f);
            yield return MoveHand(above, above, 2);
            Assert.AreEqual(0f, clamp.Separation(Hand.Left), 0f, "free hand: no shift at all");
            Assert.AreEqual(Vector3.zero, visual.localPosition);
            Assert.IsFalse(clamp.GhostVisible(Hand.Left));

            // 1 cm into the surface: held back, but under the 30 mm ghost limit.
            var shallow = new Vector3(0f, TableTop + Radius - 0.01f, 0f);
            yield return MoveHand(above, shallow, 10);
            Assert.AreEqual(TableTop + Radius + Skin, clamp.PalmPosition(Hand.Left).y, 1e-3f);
            Assert.AreEqual(0.014f, clamp.Separation(Hand.Left), 1e-3f);
            Assert.IsFalse(clamp.GhostVisible(Hand.Left), "07-comfort.md: no ghost up to 30 mm");

            // Tracked palm 5 cm below the top: the visual stays on the table, the ghost shows.
            var inside = new Vector3(0f, TableTop - 0.05f, 0f);
            yield return MoveHand(shallow, inside, 10);
            Assert.AreEqual(TableTop + Radius + Skin, clamp.PalmPosition(Hand.Left).y, 1e-3f, "palm sphere rests on the table top");
            Assert.AreEqual(0.094f, clamp.Separation(Hand.Left), 1e-3f);
            Assert.IsTrue(clamp.GhostVisible(Hand.Left), "07-comfort.md: ghost past 30 mm");
            Assert.AreEqual(TableTop + Radius + Skin, visual.position.y, 1e-3f, "the visual is shifted, not the tracked pose");
            Assert.AreEqual(inside.y, gateway.GetHand(Hand.Left).Position.y, 1e-6f, "grabbing keeps the tracked pose");

            // Dragging sideways inside the table: the visual slides along the top.
            var dragged = inside + new Vector3(0.2f, 0f, 0.1f);
            yield return MoveHand(inside, dragged, 20);
            Vector3 palm = clamp.PalmPosition(Hand.Left);
            Assert.AreEqual(TableTop + Radius + Skin, palm.y, 1e-3f);
            Assert.AreEqual(dragged.x, palm.x, 2e-3f);
            Assert.AreEqual(dragged.z, palm.z, 2e-3f);

            // Back out: the visual is the tracked hand again and the ghost is gone.
            yield return MoveHand(dragged, above, 10);
            Assert.AreEqual(0f, clamp.Separation(Hand.Left), 0f);
            Assert.AreEqual(Vector3.zero, visual.localPosition);
            Assert.IsFalse(clamp.GhostVisible(Hand.Left));
        }

        [UnityTest]
        public IEnumerator HandHiddenByTheGateway_IsNotDrawn_NoGhost_DrawnAgainWhenCleared()
        {
            // User 2026-12-12: the hand that holds an oar is not drawn (InputGateway.SetVisualHidden), not even as a ghost.
            yield return Build(SurfaceLayer);
            // Awake has copied the fields: a second clamp wired with the hand's renderer takes over.
            Object.DestroyImmediate(clampGo);
            SkinnedMeshRenderer source = visual.gameObject.AddComponent<SkinnedMeshRenderer>();
            clampGo = new GameObject("Clamp");
            clampGo.SetActive(false);
            clamp = clampGo.AddComponent<HandVisualClamp>();
            SetField(clamp, "gateway", gateway);
            SetField(clamp, "leftVisual", visual);
            SetField(clamp, "leftSource", source);
            SetField(clamp, "surfaces", (LayerMask)(1 << SurfaceLayer));
            clampGo.SetActive(true);
            var above = new Vector3(0f, TableTop + 0.2f, 0f);
            var inside = new Vector3(0f, TableTop - 0.05f, 0f);
            yield return MoveHand(above, inside, 10);
            Assert.IsTrue(clamp.GhostVisible(Hand.Left), "setup: ghost past 30 mm");
            Assert.IsFalse(source.forceRenderingOff);

            gateway.SetVisualHidden(Hand.Left, true);
            yield return MoveHand(inside, inside, 2);
            Assert.IsTrue(clamp.Hidden(Hand.Left));
            Assert.IsTrue(source.forceRenderingOff, "the hand's renderer draws nothing");
            Assert.IsFalse(clamp.GhostVisible(Hand.Left), "no ghost for a hidden hand");
            Assert.AreEqual(Vector3.zero, visual.localPosition, "hidden hand sits on its anchor");

            gateway.SetVisualHidden(Hand.Left, false);
            yield return MoveHand(above, above, 2);
            Assert.IsFalse(clamp.Hidden(Hand.Left));
            Assert.IsFalse(source.forceRenderingOff, "drawn again");
        }

        [UnityTest]
        public IEnumerator ColliderOffTheHandSurfaceLayer_NeverShiftsTheVisual()
        {
            // Boat, oars, grabbable props and the walking body are on other layers: rowing and grabbing look as before.
            yield return Build(0);
            var above = new Vector3(0f, TableTop + 0.2f, 0f);
            var inside = new Vector3(0f, TableTop - 0.05f, 0f);
            yield return MoveHand(above, inside, 10);

            Assert.AreEqual(0f, clamp.Separation(Hand.Left), 0f);
            Assert.AreEqual(Vector3.zero, visual.localPosition);
            Assert.IsFalse(clamp.GhostVisible(Hand.Left));
        }

        [UnityTest]
        public IEnumerator HandLosesTracking_VisualGoesBackToItsAnchor_NoGhost()
        {
            yield return Build(SurfaceLayer);
            var above = new Vector3(0f, TableTop + 0.2f, 0f);
            var inside = new Vector3(0f, TableTop - 0.05f, 0f);
            yield return MoveHand(above, inside, 10);
            Assert.IsTrue(clamp.GhostVisible(Hand.Left), "setup: blocked");

            gateway.StopSimulation();
            yield return null;

            Assert.AreEqual(Vector3.zero, visual.localPosition);
            Assert.AreEqual(0f, clamp.Separation(Hand.Left), 0f);
            Assert.IsFalse(clamp.GhostVisible(Hand.Left));
        }

        [UnityTest]
        public IEnumerator RigJumpsFarAway_VisualJumpsWithIt_NotDraggedAcrossTheWorld()
        {
            // 02-gameplay.md tuning "Hand visual": past 0.6 m the visual resets (recenter, scene change).
            yield return Build(SurfaceLayer);
            var inside = new Vector3(0f, TableTop - 0.05f, 0f);
            yield return MoveHand(new Vector3(0f, TableTop + 0.2f, 0f), inside, 10);
            var far = new Vector3(5f, 1.3f, 5f);

            yield return MoveHand(far, far, 1);

            Assert.AreEqual(0f, clamp.Separation(Hand.Left), 0f);
            Assert.AreEqual(0f, (clamp.PalmPosition(Hand.Left) - far).magnitude, 1e-5f);
        }
    }
}
