#if UNITY_EDITOR
using System.Collections;
using MyVrGame.Controls;
using MyVrGame.Puzzle;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MyVrGame.Story.Tests
{
    public sealed class SunsetMirrorInteractionTests
    {
        private Scene scene;
        private InputGatewayAnchor anchor;
        private InputGateway prior;
        private GameObject gatewayGo;

        [UnityTest]
        public IEnumerator RealGripAndTurn_MissResetsDwell_OnlySustainedSunlightIgnitesWick()
        {
            yield return SceneManager.LoadSceneAsync("LampRoom", LoadSceneMode.Additive);
            scene = SceneManager.GetSceneByName("LampRoom");
            Assert.IsTrue(scene.isLoaded);
            var p = Object.FindFirstObjectByType<LampPuzzleController>();
            Assert.IsNotNull(p);
            var io = new SerializedObject(p);
            T Get<T>(string name) where T : Object => (T)io.FindProperty(name).objectReferenceValue;
            var mirror = Get<Grabbable>("mirror");
            var face = Get<Transform>("mirrorFace");
            var sun = Get<Transform>("sun");
            var wick = Get<Transform>("wick");
            var lightSpot = Get<Transform>("lightSpot");
            var flame = Get<GameObject>("flame");
            var tuning = Get<PuzzleTuning>("tuning");
            var grabber = Object.FindFirstObjectByType<HandGrabber>();
            Assert.IsNotNull(grabber);

            anchor = Get<InputGatewayAnchor>("gatewayAnchor");
            prior = anchor.Gateway;
            gatewayGo = new GameObject("Mirror interaction test input");
            var input = gatewayGo.AddComponent<InputGateway>();
            anchor.Set(input);
            input.SimulateHead(LampRoomLayout.Stand + Vector3.up * LampRoomLayout.EyeHeight,
                Quaternion.LookRotation(mirror.transform.position - LampRoomLayout.Stand));
            var until = Time.time + 6f;
            while (!p.Puzzle.Arrived && Time.time < until) yield return null;
            Assert.IsTrue(p.Puzzle.Arrived);
            Assert.That(MirrorAim.SpotDistance(face.position, face.forward, sun.forward, wick.position), Is.GreaterThan(tuning.mirrorHitRadius));
            Assert.IsFalse(flame.activeSelf);
            Assert.IsFalse(p.Puzzle.WickLit);

            // The pose enters through the same gateway as a controller; the production grabber must acquire the rim.
            Quaternion startRotation = mirror.transform.rotation;
            Vector3 rim = mirror.transform.TransformPoint(mirror.RimContactLocal(mirror.transform.position + Vector3.up));
            Vector3 hand = rim + face.forward * 0.095f - tuning.palmOffset;
            input.SimulateHand(Hand.Right, hand, Quaternion.identity, 0f);
            yield return null;
            Assert.IsTrue(mirror.Highlighted);
            Assert.IsTrue(input.TryGetVisualAttach(Hand.Right, out Vector3 attach));
            Assert.Less(Vector3.Distance(rim, attach), .001f);
            input.SimulateHand(Hand.Right, hand, Quaternion.identity, 1f);
            yield return null;
            yield return null;
            Assert.AreSame(mirror, grabber.Held(Hand.Right), "grip should take the existing swivel rim");

            // Count more than the normal trigger time at the parked incorrect angle; it may never self-ignite.
            yield return new WaitForSeconds(tuning.mirrorDwellSeconds + .15f);
            Assert.AreEqual(0f, p.Puzzle.Dwell, .001f);
            Assert.IsFalse(p.Puzzle.WickLit);
            Assert.IsFalse(flame.activeSelf);

            var wantedNormal = ((wick.position - face.position).normalized - sun.forward).normalized;
            Quaternion faceToRoot = Quaternion.Inverse(face.rotation) * mirror.transform.rotation;
            var targetHand = Quaternion.LookRotation(wantedNormal, Vector3.up) * faceToRoot * Quaternion.Inverse(startRotation);
            input.SimulateHand(Hand.Right, hand, targetHand, 1f);
            yield return new WaitForSeconds(tuning.mirrorDwellSeconds * .55f);
            Assert.That(p.Puzzle.Dwell, Is.GreaterThan(.8f).And.LessThan(tuning.mirrorDwellSeconds));
            Assert.Less(Vector3.Distance(lightSpot.position, wick.position), .008f, "visible beam follows the real hit");
            Assert.IsFalse(flame.activeSelf, "partial alignment must not ignite");

            input.SimulateHand(Hand.Right, hand, Quaternion.identity, 1f);
            yield return null;
            yield return null;
            Assert.AreEqual(0f, p.Puzzle.Dwell, .001f, "letting the spot leave resets the whole continuous dwell");
            Assert.IsFalse(p.Puzzle.WickLit);

            input.SimulateHand(Hand.Right, hand, targetHand, 1f);
            yield return new WaitForSeconds(tuning.mirrorDwellSeconds * .59f);
            Assert.IsFalse(p.Puzzle.WickLit, "earlier partial dwell must not be added");
            yield return new WaitForSeconds(tuning.mirrorDwellSeconds * .58f);
            Assert.IsTrue(p.Puzzle.WickLit);
            Assert.IsTrue(flame.activeSelf);
            Assert.IsFalse(p.Puzzle.IsLit, "the main beacon still needs the pieces and the correctly turned lens");
            input.SimulateHand(Hand.Right, hand, targetHand, 0f);
            yield return null;
            yield return null;
            Assert.IsNull(grabber.Held(Hand.Right));
        }

        [UnityTest]
        public IEnumerator Slot_WrongPieceHasNoGhost_PullingOutDoesNotRecapture()
        {
            yield return SceneManager.LoadSceneAsync("LampRoom", LoadSceneMode.Additive);
            scene = SceneManager.GetSceneByName("LampRoom");
            var controller = Object.FindFirstObjectByType<LampPuzzleController>();
            controller.SimulateLookAtTable();
            var io = new SerializedObject(controller);
            T At<T>(string name, int i) where T : Object =>
                (T)io.FindProperty(name).GetArrayElementAtIndex(i).objectReferenceValue;
            var middle = At<Grabbable>("rings", 1);
            var slot = At<Transform>("ringSlots", 1);
            var outward = Vector3.ProjectOnPlane(slot.position, Vector3.up).normalized;
            middle.transform.position = slot.position + outward * .2f;
            middle.BeginGrab(Hand.Right, new Pose(middle.transform.position, Quaternion.identity));
            yield return null;
            Assert.IsFalse(At<GameObject>("ringGhosts", 1).activeSelf);
            middle.EndGrab();
            controller.SimulatePlaceRing(0);
            yield return new WaitForSeconds(.5f);
            controller.SimulatePlaceRing(1);
            yield return new WaitForSeconds(.4f);
            Assert.AreEqual(2, controller.Puzzle.RingsLocked);
            Assert.IsFalse(At<Grabbable>("rings", 0).CanGrab);
            Assert.IsTrue(middle.CanGrab);
            middle.BeginGrab(Hand.Right, new Pose(slot.position, Quaternion.identity));
            middle.Follow(new Pose(slot.position + outward * .065f, Quaternion.identity));
            yield return null;
            yield return null;
            Assert.AreEqual(1, controller.Puzzle.RingsLocked);
            Assert.IsTrue(middle.IsHeld);
            middle.EndGrab();
            Assert.IsTrue(middle.Returning);
            Assert.IsTrue(At<Grabbable>("rings", 0).CanGrab);
        }

        [UnityTest]
        public IEnumerator Ending_DistantHornWaitsForGaze_TurnAndHornBeginAtBeamContact()
        {
            yield return SceneManager.LoadSceneAsync("LampRoom", LoadSceneMode.Additive);
            scene = SceneManager.GetSceneByName("LampRoom");
            var ending = Object.FindFirstObjectByType<EndingDirector>();
            var so = new SerializedObject(ending);
            T Get<T>(string name) where T : Object => (T)so.FindProperty(name).objectReferenceValue;
            anchor = Get<InputGatewayAnchor>("gatewayAnchor");
            prior = anchor.Gateway;
            gatewayGo = new GameObject("Window test input");
            var input = gatewayGo.AddComponent<InputGateway>();
            anchor.Set(input);
            Vector3 eye = LampRoomLayout.Stand + Vector3.up * LampRoomLayout.EyeHeight;
            var sail = Get<Transform>("sail");
            Vector3 start = sail.position;
            input.SimulateHead(eye, Quaternion.LookRotation(eye - start));
            var light = Object.FindFirstObjectByType<LampRoomLighting>();
            var lit = (Core.Events.VoidEventChannel)new SerializedObject(light).FindProperty("lightIsLit").objectReferenceValue;
            lit.Raise();
            Get<Core.Events.IntEventChannel>("chapterStateChanged").Raise((int)Core.Flow.ChapterState.Ending);
            yield return null;
            yield return null;
            Assert.IsFalse(ending.Turning);
            Assert.AreEqual(start, sail.position);
            Assert.IsTrue(Get<AudioSource>("distantHorn").isPlaying);
            input.SimulateHead(eye, Quaternion.LookRotation(start - eye));
            float until = Time.time + 7.2f;
            while (!ending.Turning && Time.time < until) yield return null;
            Assert.IsTrue(ending.Turning);
            var beam = Get<Transform>("beam");
            Assert.IsTrue(ShipTurn.Hit(beam.forward, sail.position - beam.position));
            Assert.IsTrue(Get<AudioSource>("horn").isPlaying);
            var title = Get<GameObject>("title");
            Assert.IsFalse(title.activeSelf);
            title.SetActive(true);
            foreach (var label in title.GetComponentsInChildren<TMPro.TextMeshPro>())
            {
                label.ForceMeshUpdate();
                Assert.LessOrEqual(label.textBounds.size.x, label.rectTransform.rect.width + .01f);
                Assert.LessOrEqual(label.textBounds.size.y, label.rectTransform.rect.height + .01f);
            }
        }

        [UnityTearDown]
        public IEnumerator Unload()
        {
            if (anchor != null) anchor.Set(prior);
            if (gatewayGo != null) Object.Destroy(gatewayGo);
            if (scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
        }
    }
}
#endif
