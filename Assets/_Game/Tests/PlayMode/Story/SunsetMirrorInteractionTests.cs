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
            Vector3 hand = rim - tuning.palmOffset;
            input.SimulateHand(Hand.Right, hand, Quaternion.identity, 0f);
            yield return null;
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
