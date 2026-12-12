using System.Collections;
using MyVrGame.Controls;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MyVrGame.Puzzle.Tests
{
    /// <summary>
    /// Taking a seated lens panel out again (02-gameplay.md §5, user 2026-12-12) on the built <c>LampRoom</c> scene: a
    /// locked panel can be grabbed until the light is lit; it leaves its gap (free again, count drops), is not taken
    /// straight back while still inside the capture distance, and goes back in once pulled out and brought close again.
    /// </summary>
    public sealed class LensPanelRemovalTests
    {
        private const string SceneName = "LampRoom";
        private LampPuzzleController puzzle;

        [UnitySetUp]
        public IEnumerator Load()
        {
            yield return SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Additive);
            puzzle = Object.FindAnyObjectByType<LampPuzzleController>();
            Assert.IsNotNull(puzzle, "LampRoom has no LampPuzzleController: run the scene builder.");
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Unload()
        {
            yield return SceneManager.UnloadSceneAsync(SceneName);
        }

        private IEnumerator PlaceAndLock(int i)
        {
            puzzle.SimulatePlaceRing(i);
            yield return WaitUntil(() => puzzle.IsRingLocked(i), 2f);
            Assert.IsTrue(puzzle.IsRingLocked(i), "panel " + i + " did not lock");
        }

        private static IEnumerator WaitUntil(System.Func<bool> done, float timeout)
        {
            float end = Time.time + timeout;
            while (!done() && Time.time < end)
            {
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator LockedPanel_Removed_GapFreeAndCountDrops()
        {
            yield return PlaceAndLock(0);
            Assert.AreEqual(1, puzzle.Puzzle.RingsLocked);
            Assert.IsTrue(puzzle.Ring(0).CanGrab, "a locked panel stays grabbable until the light is lit");

            Transform socket = puzzle.RingSocket(0);
            Assert.IsTrue(puzzle.SimulateRemoveRing(0, 0.3f));
            yield return null;
            Assert.IsFalse(puzzle.IsRingLocked(0));
            Assert.AreEqual(0, puzzle.Puzzle.RingsLocked);
            Assert.AreNotSame(socket, puzzle.Ring(0).transform.parent, "no longer parented to its gap");
            Assert.Greater(Vector3.Distance(puzzle.Ring(0).transform.position, socket.position), 0.25f,
                "let go outside the capture distance: not taken back in");
            // A loose panel let go away from a gap glides back to its place in the tray (user 2026-12-12).
            yield return WaitUntil(() => !puzzle.Ring(0).IsReturning, 2f);
            Assert.AreEqual(0f, Vector3.Distance(puzzle.Ring(0).Home.position, puzzle.Ring(0).transform.position), 1e-3f,
                "back in the tray");

            // Put back: it locks again.
            yield return PlaceAndLock(0);
            Assert.AreEqual(1, puzzle.Puzzle.RingsLocked);
        }

        [UnityTest]
        public IEnumerator RemovedPanel_HeldInsideCaptureDistance_NotRetakenUntilPulledOut()
        {
            yield return PlaceAndLock(0);
            Grabbable ring = puzzle.Ring(0);
            Transform socket = puzzle.RingSocket(0);
            ring.BeginGrab(Hand.Right, new Pose(ring.transform.position, ring.transform.rotation));
            Assert.IsTrue(ring.IsHeld);
            Assert.IsFalse(puzzle.IsRingLocked(0));

            // Still 5 cm out of its gap (inside the 15 cm capture distance): stays in the hand.
            ring.transform.position = socket.position + socket.forward * 0.05f;
            yield return null;
            yield return null;
            Assert.IsTrue(ring.IsHeld, "taken straight back in right after pulling it out");

            // Pulled out past the capture distance, then brought back: it is taken again and locks.
            ring.transform.position = socket.position + socket.forward * 0.4f;
            yield return null;
            ring.transform.position = socket.position + socket.forward * 0.05f;
            yield return null;
            Assert.IsFalse(ring.IsHeld, "brought back to the gap: leaves the hand");
            yield return WaitUntil(() => puzzle.IsRingLocked(0), 2f);
            Assert.IsTrue(puzzle.IsRingLocked(0));
        }

        [UnityTest]
        public IEnumerator LitLamp_PanelsCannotBeRemoved()
        {
            puzzle.SimulateLookAtTable();
            puzzle.SimulateAimMirrorAtWick();
            yield return WaitUntil(() => puzzle.Puzzle.WickLit, 5f);
            Assert.IsTrue(puzzle.Puzzle.WickLit, "wick not lit by the mirror");
            for (int i = 0; i < puzzle.Puzzle.RingCount; i++)
            {
                yield return PlaceAndLock(i);
            }
            puzzle.SimulateAimLensAtSea();
            yield return WaitUntil(() => puzzle.Puzzle.IsLit, 2f);
            Assert.IsTrue(puzzle.Puzzle.IsLit);
            Assert.IsFalse(puzzle.SimulateRemoveRing(0));
            Assert.IsFalse(puzzle.Ring(0).CanGrab);
            Assert.AreEqual(puzzle.Puzzle.RingCount, puzzle.Puzzle.RingsLocked);
        }
    }
}
