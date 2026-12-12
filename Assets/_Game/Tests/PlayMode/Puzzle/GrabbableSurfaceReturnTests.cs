using System.Collections;
using MyVrGame.Controls;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MyVrGame.Puzzle.Tests
{
    /// <summary>
    /// 02-gameplay.md controls "Let go of a loose object" (user 2026-12-12): a held loose object stops on a table top on
    /// the hand surface layer instead of passing through it, and glides back to its place (0.35 s) when let go; a
    /// release handler may keep it where it is (a panel taken by a gap).
    /// </summary>
    public sealed class GrabbableSurfaceReturnTests
    {
        private const int SurfaceLayer = 30;
        private const float TableTop = 0.74f;
        private const float Size = 0.05f;

        private GameObject table;
        private GameObject prop;
        private Grabbable grab;
        private Vector3 home;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            table = new GameObject("Table") { layer = SurfaceLayer };
            table.transform.position = new Vector3(0f, TableTop - 0.02f, 0f);
            table.AddComponent<BoxCollider>().size = new Vector3(0.6f, 0.04f, 0.5f); // only the top, as RepairTable

            prop = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(prop.GetComponent<Collider>());
            prop.transform.localScale = Vector3.one * Size;
            home = new Vector3(0.1f, TableTop + Size * 0.5f, 0f); // resting on the top
            prop.transform.position = home;
            grab = prop.AddComponent<Grabbable>(); // Free + return on release by default
            yield return new WaitForFixedUpdate();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(prop);
            Object.DestroyImmediate(table);
        }

        private IEnumerator MoveHand(Vector3 from, Vector3 to, int frames)
        {
            for (int i = 1; i <= frames; i++)
            {
                grab.Follow(new Pose(Vector3.Lerp(from, to, i / (float)frames), Quaternion.identity), 1 << SurfaceLayer);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator HeldObjectPushedThroughTable_StaysOnTop_ThenGlidesHomeOnRelease()
        {
            grab.BeginGrab(Hand.Right, new Pose(home, Quaternion.identity));
            Vector3 up = home + Vector3.up * 0.2f;
            yield return MoveHand(home, up, 5);
            Assert.AreEqual(up.y, prop.transform.position.y, 1e-3f, "free space: follows the hand");

            yield return MoveHand(up, home + new Vector3(0.05f, -0.4f, 0.02f), 20);
            float bottom = prop.transform.position.y - Size * 0.5f;
            Assert.GreaterOrEqual(bottom, TableTop - Grabbable.SweepMargin, "never below the table top");
            Assert.LessOrEqual(bottom, TableTop + 0.01f, "rests on it");
            Assert.AreEqual(0.15f, prop.transform.position.x, 2e-3f, "slides along it with the hand");

            grab.EndGrab();
            Assert.IsTrue(grab.IsReturning);
            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(grab.IsReturning);
            Assert.AreEqual(0f, Vector3.Distance(home, prop.transform.position), 1e-4f, "back at its place");
        }

        [UnityTest]
        public IEnumerator ReleaseHandlerKeepsIt_NoGlide()
        {
            grab.Released += (h, g) => g.KeepWhereReleased();
            grab.BeginGrab(Hand.Right, new Pose(home, Quaternion.identity));
            Vector3 up = home + Vector3.up * 0.3f;
            yield return MoveHand(home, up, 5);
            grab.EndGrab();
            Assert.IsFalse(grab.IsReturning);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(up.y, prop.transform.position.y, 1e-3f, "stays where the handler left it");
        }

        [UnityTest]
        public IEnumerator TakenAgainWhileGliding_StaysInTheHand()
        {
            grab.BeginGrab(Hand.Right, new Pose(home, Quaternion.identity));
            Vector3 up = home + Vector3.up * 0.3f;
            yield return MoveHand(home, up, 5);
            grab.EndGrab();
            yield return null;
            grab.BeginGrab(Hand.Left, new Pose(prop.transform.position, Quaternion.identity));
            Assert.IsFalse(grab.IsReturning);
            Vector3 at = prop.transform.position;
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(0f, Vector3.Distance(at, prop.transform.position), 1e-4f);
        }
    }
}
