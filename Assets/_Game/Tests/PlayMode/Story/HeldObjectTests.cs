using System.Collections;
using System.Reflection;
using MyVrGame.Controls;
using MyVrGame.Puzzle;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MyVrGame.Story.Tests
{
    /// <summary>Runs Grabbable through the same trigger boxes and hand surface used by the room builder.</summary>
    public sealed class HeldObjectTests
    {
        private const int Surface = 30;
        private GameObject table;
        private Vector3 top;
        private PuzzleTuning tuning;

        [SetUp]
        public void Build()
        {
            table = new GameObject("Table") { layer = Surface };
            table.transform.position = LampRoomLayout.RepairTable;
            table.AddComponent<BoxCollider>().size = new Vector3(0.6f, 0.04f, 0.5f);
            top = table.transform.position + Vector3.up * 0.02f;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(table);
            if (tuning != null)
            {
                Object.DestroyImmediate(tuning);
            }
        }

        private static void Set(object target, string name, object value)
        {
            target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        }

        private Grabbable Prop(Vector3 position)
        {
            var root = new GameObject("Free");
            root.SetActive(false);
            root.transform.SetParent(table.transform);
            root.transform.position = position;
            var child = new GameObject("HandSurface") { layer = Surface };
            child.transform.SetParent(root.transform, false);
            var shape = child.AddComponent<BoxCollider>();
            shape.isTrigger = true;
            shape.size = new Vector3(0.2f, 0.04f, 0.08f);
            var prop = root.AddComponent<Grabbable>();
            Set(prop, "sweepBox", shape);
            root.SetActive(true);
            return prop;
        }

        [UnityTest]
        public IEnumerator RestingBoxCanLiftSlideAndStayOnTableUnderDeepPressure()
        {
            Vector3 start = top + Vector3.up * 0.02f;
            Grabbable prop = Prop(start);
            yield return new WaitForFixedUpdate();
            prop.BeginGrab(Hand.Left, new Pose(start, Quaternion.identity));
            prop.Follow(new Pose(start + Vector3.up * 0.2f, Quaternion.identity));
            Assert.Greater(prop.transform.position.y, start.y + 0.19f);
            Vector3 target = top + new Vector3(0.12f, -0.6f, 0f);
            prop.Follow(new Pose(target, Quaternion.Euler(0f, 0f, 90f)));
            Assert.AreEqual(start.y, prop.transform.position.y, 0.002f);
            Assert.AreEqual(target.x, prop.transform.position.x, 0.001f);
            Assert.Less(Quaternion.Angle(prop.transform.rotation, Quaternion.identity), 0.1f, "rotation would sink the long side");
            prop.EndGrab();
            Assert.IsFalse(prop.Returning);
        }

        [UnityTest]
        public IEnumerator TiltedBook_LowestEdgeBeyondTable_HasNoSupport()
        {
            Quaternion tilt = Quaternion.Euler(0f, 0f, -45f);
            Vector3 lowest = tilt * new Vector3(0.1f, -0.02f, 0f);
            Vector3 centre = top + Vector3.right * 0.28f - Vector3.up * lowest.y;
            Grabbable prop = Prop(centre);
            prop.transform.rotation = tilt;
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(HeldSweep.OnTable(centre, centre.y + lowest.y), "the centre is inside the tabletop");
            prop.BeginGrab(Hand.Left, new Pose(centre, tilt));
            prop.EndGrab();
            Assert.IsTrue(prop.Returning, "the low edge overhangs the physical table");
            prop.transform.position -= Vector3.right * 0.1f;
            prop.BeginGrab(Hand.Left, new Pose(prop.transform.position, tilt));
            prop.EndGrab();
            Assert.IsFalse(prop.Returning, "the same edge now touches the tabletop");
        }

        [UnityTest]
        public IEnumerator FastFlip_BothEndsClear_CannotRotateThroughTable()
        {
            Vector3 start = top + Vector3.up * 0.025f;
            Grabbable prop = Prop(start);
            yield return new WaitForFixedUpdate();
            prop.BeginGrab(Hand.Left, new Pose(start, Quaternion.identity));
            prop.Follow(new Pose(start, Quaternion.Euler(0f, 0f, 180f)));
            Assert.Less(Quaternion.Angle(prop.transform.rotation, Quaternion.identity), 3f);
        }

        [UnityTest]
        public IEnumerator OtherPropStopsMotionAndAnAirDropGlidesHome()
        {
            Vector3 start = top + new Vector3(-0.3f, 0.3f, 0f);
            Grabbable prop = Prop(start);
            Prop(start + Vector3.right * 0.4f);
            yield return new WaitForFixedUpdate();
            prop.BeginGrab(Hand.Left, new Pose(start, Quaternion.identity));
            prop.Follow(new Pose(start + Vector3.right, Quaternion.identity));
            Assert.AreEqual(start.x + 0.2f, prop.transform.position.x, 0.002f);
            prop.EndGrab();
            Assert.IsTrue(prop.Returning);
            yield return new WaitForSeconds(0.2f);
            Assert.That(prop.transform.position.x - start.x, Is.InRange(0.01f, 0.19f));
            yield return new WaitForSeconds(0.25f);
            Assert.IsFalse(prop.Returning);
            Assert.Less(Vector3.Distance(start, prop.transform.position), 1e-5f);
        }

        [UnityTest]
        public IEnumerator RegrabOverlappingTableCanLiftOut()
        {
            Vector3 start = top + Vector3.up * 0.012f;
            Grabbable prop = Prop(start);
            yield return new WaitForFixedUpdate();
            prop.BeginGrab(Hand.Left, new Pose(start, Quaternion.identity));
            Assert.GreaterOrEqual(prop.transform.position.y, top.y + 0.02f);
            prop.Follow(new Pose(start + Vector3.up * 0.25f, Quaternion.identity));
            Assert.Greater(prop.transform.position.y, top.y + 0.25f);
        }

        [UnityTest]
        public IEnumerator MatchCanStrikeWithinOneCentimetreOfScaledBox()
        {
            var box = new GameObject("Matchbox");
            box.transform.SetParent(table.transform);
            box.transform.position = top + Vector3.up;
            box.transform.localScale = new Vector3(0.0365f, 0.0155f, 0.052f);
            Transform striker = new GameObject("Striker").transform;
            striker.SetParent(box.transform, false);
            striker.localPosition = Vector3.forward * 0.5f;
            striker.localRotation = Quaternion.LookRotation(Vector3.right, Vector3.forward);
            Vector3 contact = striker.position + striker.up * 0.01f;
            Vector3 start = contact - striker.forward * 0.2f;
            Grabbable match = Prop(start);
            var logic = new GameObject("Puzzle");
            logic.transform.SetParent(table.transform);
            logic.SetActive(false);
            var controller = logic.AddComponent<LampPuzzleController>();
            tuning = ScriptableObject.CreateInstance<PuzzleTuning>();
            Set(controller, "tuning", tuning);
            Set(controller, "match", match);
            Set(controller, "matchHead", match.transform);
            Set(controller, "striker", striker);
            logic.SetActive(true);
            controller.Puzzle.Arrive();
            controller.Puzzle.OpenTray();
            match.CanGrab = true;
            match.BeginGrab(Hand.Left, new Pose(start, Quaternion.identity));
            yield return null;
            match.Follow(new Pose(contact, Quaternion.identity));
            yield return null;
            Assert.AreEqual(1, controller.Puzzle.Strikes);
        }

        [Test]
        public void SeatedPieceReportsPullWithoutMovingOrReturning()
        {
            Vector3 start = top + Vector3.up;
            Grabbable prop = Prop(start);
            prop.Seated = true;
            prop.BeginGrab(Hand.Left, new Pose(start, Quaternion.identity));
            prop.Follow(new Pose(start + Vector3.forward * 0.06f, Quaternion.identity));
            Assert.AreEqual(0.06f, prop.PullDelta.z, 1e-5f);
            Assert.AreEqual(start, prop.transform.position);
            prop.EndGrab();
            Assert.IsFalse(prop.Returning);
        }
    }
}
