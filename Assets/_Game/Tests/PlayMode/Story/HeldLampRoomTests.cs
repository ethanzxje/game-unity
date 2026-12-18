using System.Collections;
using System.Collections.Generic;
using MyVrGame.Controls;
using MyVrGame.Puzzle;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MyVrGame.Story.Tests
{
    /// <summary>Check the imported props against their actual neighbours, pivots, scales and table colliders.</summary>
    public sealed class HeldLampRoomTests
    {
        private Scene room;

        [UnityTearDown]
        public IEnumerator Unload()
        {
            if (room.isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(room);
            }
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator Controllers_LiftBookAndBox_PullTray_TakeAndStrike()
        {
            yield return TakeAndStrike(Hand.Left, Hand.Right);
        }

        [UnityTest]
        public IEnumerator Controllers_RightHandBox_LeftHandStrikes()
        {
            yield return TakeAndStrike(Hand.Right, Hand.Left);
        }

        private IEnumerator TakeAndStrike(Hand boxHand, Hand matchHand)
        {
            yield return SceneManager.LoadSceneAsync("LampRoom", LoadSceneMode.Additive);
            room = SceneManager.GetSceneByName("LampRoom");
            var puzzle = Object.FindFirstObjectByType<LampPuzzleController>();
            var grabber = Object.FindFirstObjectByType<HandGrabber>();
            var io = new UnityEditor.SerializedObject(puzzle);
            T Get<T>(string key) where T : Object => (T)io.FindProperty(key).objectReferenceValue;
            var tray = Get<Grabbable>("tray");
            var box = tray.transform.parent.GetComponent<Grabbable>();
            var book = box.transform.parent.Find("Logbook").GetComponent<Grabbable>();
            var match = Get<Grabbable>("match");
            var strip = Get<Transform>("striker");
            var input = new GameObject("Test hands").AddComponent<InputGateway>();
            var anchor = Get<InputGatewayAnchor>("gatewayAnchor");
            var previous = anchor.Gateway;
            anchor.Set(input);
            var haptics = Get<HapticRequestEventChannel>("hapticRequested");
            HapticRequest pulse = default;
            void Record(HapticRequest request) => pulse = request;
            float originalScale = Time.timeScale;
            haptics.Raised += Record;
            try
            {
                puzzle.Puzzle.Arrive();
                puzzle.SimulateLookAtTable();
                Assert.IsFalse(match.CanGrab);
                // A menu press near the book must neither take it nor carry through Continue.
                Time.timeScale = 0f;
                input.SimulateHand(boxHand, book.transform.position, Quaternion.identity, 1f);
                yield return null;
                Assert.IsFalse(book.IsHeld);
                // A masked controller looks released during focus loss, even with the button still held.
                input.WatchOnly = true;
                yield return null;
                input.WatchOnly = false;
                Time.timeScale = originalScale;
                yield return null;
                Assert.IsFalse(book.IsHeld, "returning with Grip held is not a new press");
                input.SimulateHand(boxHand, book.transform.position, Quaternion.identity, 0f);
                yield return null;

                foreach (var hand in new[] { Hand.Left, Hand.Right })
                {
                    foreach (var prop in new[] { book, box })
                    {
                        Vector3 start = prop.transform.position;
                        Vector3 palm = start + Vector3.up * .17f;
                        input.SimulateHand(hand, palm, Quaternion.identity, 1f);
                        yield return null;
                        Assert.AreSame(prop, grabber.Held(hand));
                        Assert.Less(Vector3.Distance(start, prop.transform.position), .003f);
                        input.SimulateHand(hand, palm + Vector3.up * .12f, Quaternion.identity, 1f);
                        yield return null;
                        Assert.AreEqual(start.y + .12f, prop.transform.position.y, .003f);
                        if (prop == book && hand == boxHand)
                        {
                            var pages = Object.FindFirstObjectByType<LogbookController>();
                            Vector3 free = palm + Vector3.up * .4f;
                            input.SimulateHand(matchHand, free, Quaternion.identity, 0f);
                            yield return null;
                            input.SimulateHand(matchHand, free, Quaternion.identity, 0f, 1f, false);
                            yield return null;
                            Assert.AreEqual(1, pages.Page);
                            yield return new WaitForSeconds(.35f);
                            input.StopSimulation();
                            input.SimulateHand(hand, palm + Vector3.up * .12f, Quaternion.identity, 1f);
                            yield return null;
                            input.SimulateHand(matchHand, free, Quaternion.identity, 0f, 1f, false);
                            yield return null;
                            Assert.AreEqual(1, pages.Page, "tracking recovery cannot turn another page");
                            input.SimulateHand(matchHand, free, Quaternion.identity, 0f);
                            yield return null;
                            var spread = book.transform.Find("Pages").GetComponent<Renderer>();
                            Material first = spread.sharedMaterial;
                            input.SimulateHand(hand, palm + Vector3.up * .12f, Quaternion.Euler(0f, 110f, 0f), 1f);
                            yield return null;
                            foreach (int next in new[] { 2, 3, 4, 3, 2, 1, 0 })
                            {
                                Vector3 side = spread.transform.right * (next < pages.Page ? -.06f : .06f);
                                Vector3 at = spread.transform.position + side + Vector3.up * .05f;
                                input.SimulateHand(matchHand, at, Quaternion.identity, 0f);
                                yield return new WaitForSeconds(.35f);
                                input.SimulateHand(matchHand, at, Quaternion.identity, 0f, 1f, false);
                                yield return null;
                                Assert.AreEqual(next, pages.Page);
                                Assert.AreEqual(next != 0, spread.enabled);
                                if (next == 1) Assert.AreSame(first, spread.sharedMaterial);
                            }
                            input.SimulateHand(matchHand, free, Quaternion.identity, 0f);
                            yield return null;
                        }
                        input.SimulateHand(hand, palm, Quaternion.identity, 0f);
                        yield return null;
                        Assert.IsFalse(prop.IsHeld);
                        prop.ReturnHome();
                        yield return null;
                    }
                }

                Vector3 grip = box.transform.position;
                input.SimulateHand(boxHand, grip, Quaternion.identity, 1f);
                yield return null;
                input.SimulateHand(boxHand, grip + Vector3.up * .24f, Quaternion.identity, 1f);
                yield return null;
                Vector3 centre = box.transform.position;
                void Trigger(Vector3 at, float value) => input.SimulateHand(matchHand, at, Quaternion.identity, 0f, value, false);
                Trigger(centre, 1f);
                yield return null;
                Assert.AreSame(tray, grabber.Held(matchHand));
                Vector3 shift = strip.forward * .05f;
                input.SimulateHand(boxHand, grip + Vector3.up * .24f + shift, Quaternion.identity, 1f);
                Trigger(centre + shift, 1f);
                yield return null;
                Assert.IsFalse(puzzle.Puzzle.TrayOpen, "moving both hands together cannot open the tray");
                centre = box.transform.position;
                Trigger(centre + strip.forward * .02f, 1f);
                yield return null;
                yield return null;
                Assert.IsFalse(match.CanGrab);
                Assert.Less(Vector3.Distance(match.transform.position, tray.transform.position - tray.transform.up * .0049f), .0001f);
                Trigger(centre + strip.forward * .045f, 1f);
                yield return null;
                Assert.IsTrue(puzzle.Puzzle.TrayOpen);
                Assert.AreEqual(.04f, Vector3.Distance(tray.transform.position, centre), .001f);
                yield return null;
                Vector3 inDrawer = match.transform.position;
                Assert.Less(Vector3.Distance(inDrawer, tray.transform.position - tray.transform.up * .0049f), .0001f);
                Trigger(match.transform.position, 0f);
                yield return null;
                Trigger(match.transform.position, 1f);
                yield return null;
                Assert.AreSame(match, grabber.Held(matchHand));
                Assert.Greater(Vector3.Dot(match.transform.position - centre, tray.transform.up), .00775f,
                    "Take the match above the sleeve, never through the bottom.");
                // The tray and scrape share a source. Let the tray finish before testing ignition.
                var sfx = Get<AudioSource>("sfx");
                float timeout = Time.realtimeSinceStartup + 3f;
                while (sfx.isPlaying && Time.realtimeSinceStartup < timeout) yield return null;
                Assert.IsFalse(sfx.isPlaying);
                Vector3 contact = strip.position + strip.up * .008f - strip.forward * .023f;
                Trigger(contact + strip.forward * .05f, 1f);
                yield return null;
                Assert.Zero(puzzle.Puzzle.Strikes);
                Assert.IsFalse(sfx.isPlaying);
                Trigger(contact - strip.forward * .02f, 1f);
                yield return null;
                Assert.AreEqual(1, puzzle.Puzzle.Strikes);
                Assert.IsTrue(Get<GameObject>("sparks").activeSelf);
                Assert.IsFalse(puzzle.Puzzle.WickLit);
                Assert.IsNotNull(Get<AudioClip>("scrape"));
                Assert.IsTrue(sfx.isPlaying);
                Assert.AreEqual(matchHand, pulse.Hand);
                Assert.AreEqual(.3f, pulse.Amplitude);
                Assert.AreEqual(.04f, pulse.DurationSeconds);
                Trigger(contact, 0f);
                yield return null;
                Assert.IsFalse(Get<GameObject>("sparks").activeSelf);
                yield return new WaitForSeconds(.45f);
                Assert.Less(Vector3.Distance(inDrawer, match.transform.position), .0001f, "Air drops return to the open tray.");
            }
            finally
            {
                Time.timeScale = originalScale;
                haptics.Raised -= Record;
                anchor.Set(previous);
                Object.Destroy(input.gameObject);
            }
        }
#endif

        [UnityTest]
        public IEnumerator BuiltLampRoom_AllSevenPropsLiftFree_MatchStillStrikes()
        {
            yield return SceneManager.LoadSceneAsync("LampRoom", LoadSceneMode.Additive);
            room = SceneManager.GetSceneByName("LampRoom");
            var props = new Dictionary<string, Grabbable>();
            Grabbable keepsake = null;
            LampPuzzleController puzzle = null;
            foreach (GameObject root in room.GetRootGameObjects())
            {
                if (puzzle == null)
                {
                    puzzle = root.GetComponentInChildren<LampPuzzleController>();
                }
                foreach (Grabbable prop in root.GetComponentsInChildren<Grabbable>(true))
                {
                    if (prop.name == "Keepsake_MusicBox")
                    {
                        keepsake = prop;
                    }
                    if (prop.UsesHeldSweep)
                    {
                        Assert.AreEqual(GrabMode.Free, prop.Mode);
                        props.Add(prop.name, prop);
                    }
                }
            }
            Assert.AreEqual(7, props.Count);
            Assert.IsNotNull(keepsake);
            BoxCollider[] parts = keepsake.GetComponentsInChildren<BoxCollider>(true);
            Assert.AreEqual(3, System.Array.FindAll(parts, part => part.isTrigger && part.gameObject.layer ==
                LayerMask.NameToLayer("HandSurface")).Length, "body, lid and key are obstacles only");
            Assert.IsNotNull(puzzle);
            GameObject present = System.Array.Find(room.GetRootGameObjects(), root => root.name == "Present");
            int surface = LayerMask.NameToLayer("HandSurface");
            BoxCollider[] radio = present.transform.Find("Radio").GetComponentsInChildren<BoxCollider>(true);
            Assert.IsTrue(System.Array.Exists(radio, part => part.isTrigger && part.gameObject.layer == surface));
            var meshes = present.GetComponentsInChildren<MeshCollider>();
            foreach (string node in new[] { "Lens_Glass", "Lens_Frame" })
            {
                Assert.IsTrue(System.Array.Exists(meshes, mesh => mesh.gameObject.layer == surface &&
                    mesh.transform.parent.name == node && mesh.sharedMesh != null && !mesh.convex), node);
            }
            puzzle.SimulateLookAtTable();
            puzzle.SimulateOpenTray();
            yield return null;

            const float lift = 0.10f;
            var names = new[] { "Matchbox", "Match", "Logbook", "OilCan", "Prop_SpareLens_L", "Prop_SpareLens_M", "Prop_SpareLens_S" };
            foreach (string name in names)
            {
                Grabbable prop = props[name];
                Assert.IsTrue(prop.CanGrab, name);
                Vector3 start = prop.transform.position;
                prop.BeginGrab(Hand.Left, new Pose(start, Quaternion.identity));
                prop.Follow(new Pose(start + Vector3.up * lift, Quaternion.identity));
                Assert.AreEqual(start.y + lift, prop.transform.position.y, 0.002f, name);

                if (name == "Matchbox")
                {
                    yield return null;
                    Assert.Less(Vector3.Distance(props["Match"].transform.position, prop.transform.Find("Tray").position), 0.012f);
                }
                if (name == "Match")
                {
                    Transform strip = props["Matchbox"].transform.Find("Striker");
                    Vector3 contact = strip.position + strip.up * .008f - strip.forward * .023f;
                    prop.Follow(new Pose(contact + strip.forward * .05f, Quaternion.identity));
                    yield return null;
                    prop.Follow(new Pose(contact - strip.forward * .02f, Quaternion.identity));
                    yield return null;
                    Assert.AreEqual(1, puzzle.Puzzle.Strikes);
                }
                if (name.StartsWith("Prop_SpareLens_"))
                {
                    // Sweep through the real opening. The square proxy's corners must not jam on its round rim.
                    string socket = "LensSlot_" + name[name.Length - 1];
                    Transform slot = System.Array.Find(present.GetComponentsInChildren<Transform>(), t => t.name == socket);
                    Assert.IsNotNull(slot, socket);
                    Quaternion turn = slot.rotation * Quaternion.Inverse(prop.transform.rotation);
                    prop.Follow(new Pose(LampRoomLayout.Stand + Vector3.up * slot.position.y, turn));
                    prop.Follow(new Pose(slot.position, turn));
                    Assert.Less(Vector3.Distance(slot.position, prop.transform.position), 0.002f, name);
                    prop.EndGrab();
                    Assert.IsFalse(prop.Returning, name);
                    yield return new WaitForSeconds(0.4f);
                    Assert.IsTrue(prop.Seated, name);
                }
                else
                {
                    prop.EndGrab();
                    prop.ReturnHome();
                    yield return null;
                }
            }
        }
    }
}
