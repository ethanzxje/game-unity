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
                    Assert.Less(Vector3.Distance(props["Match"].transform.position, prop.transform.position), 0.012f);
                }
                if (name == "Match")
                {
                    // Drag the head across the end of the box just above its sleeve, in world metres.
                    prop.Follow(new Pose(start + props["Matchbox"].transform.right * 0.12f, Quaternion.identity));
                    yield return null;
                    prop.Follow(new Pose(start, Quaternion.identity));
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
