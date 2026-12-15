using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace MyVrGame.Shore.Tests
{
    /// <summary>
    /// The walking body on real colliders (02-gameplay.md 4b, 07-comfort.md, skill vr-locomotion acceptance): speed and
    /// acceleration caps over 5 s of full stick, no drift at rest, no walking off a ledge (and sliding along it),
    /// the stair ramp climbed at ≤ 1.0 m/s vertical, 0 B allocated per step. Fixed 72 Hz steps through
    /// <see cref="WalkBody.Step"/>.
    /// </summary>
    public sealed class WalkBodyTests
    {
        private const float Dt = 1f / 72f;
        private const float DeckY = 0.8f;
        private readonly List<GameObject> objects = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in objects)
            {
                if (go != null)
                {
                    Object.DestroyImmediate(go);
                }
            }
            objects.Clear();
        }

        private GameObject Box(string name, Vector3 center, Vector3 size, Quaternion rotation)
        {
            var go = new GameObject(name);
            go.transform.SetPositionAndRotation(center, rotation);
            go.AddComponent<BoxCollider>().size = size;
            objects.Add(go);
            return go;
        }

        /// <summary>A 2 × 4 m deck, top at 0.8 m, over x −1..1, z −2..2, with nothing under it (water).</summary>
        private void Deck()
        {
            Box("Deck", new Vector3(0f, DeckY - 0.1f, 0f), new Vector3(2f, 0.2f, 4f), Quaternion.identity);
        }

        private WalkBody Body(Vector3 feet)
        {
            var go = new GameObject("PlayerBody");
            objects.Add(go);
            CharacterController cc = go.AddComponent<CharacterController>();
            cc.radius = 0.25f;
            cc.height = 1.8f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.3f;
            cc.slopeLimit = 45f;
            cc.skinWidth = 0.02f;
            cc.minMoveDistance = 0f;
            WalkBody body = go.AddComponent<WalkBody>();
            body.StickWalking = true; // these tests cover the walking code (off in the game, see StickWalking_OffByDefault)
            Physics.SyncTransforms();
            body.Activate(feet, 0f);
            body.ResetStatistics();
            return body;
        }

        private static void Walk(WalkBody body, Vector2 stick, float seconds, System.Action<int> perStep = null)
        {
            int steps = Mathf.RoundToInt(seconds / Dt);
            for (int i = 0; i < steps; i++)
            {
                body.Step(stick, 0f, Dt);
                Physics.SyncTransforms();
                if (perStep != null)
                {
                    perStep(i);
                }
            }
        }

        [UnityTest]
        public IEnumerator Step_ControllerSwitchedOff_SkipsWithoutError()
        {
            // 2026-12-14: an XR capture of LampRoom logged "CharacterController.Move called on inactive controller" ×60.
            Box("Ground", new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 40f), Quaternion.identity);
            WalkBody body = Body(new Vector3(0f, 0f, 0f));
            yield return null;
            Vector3 start = body.transform.position;
            body.GetComponent<CharacterController>().enabled = false;
            Walk(body, new Vector2(0f, 1f), 0.5f);
            Assert.AreEqual(start, body.transform.position, "no step while the controller is off");
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator FullStick5s_SpeedAndAccelerationWithinCaps()
        {
            Box("Ground", new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 40f), Quaternion.identity);
            WalkBody body = Body(new Vector3(0f, 0f, -10f));
            yield return null;
            Vector3 start = body.transform.position;
            Walk(body, new Vector2(0f, 1f), 5f);
            float travelled = body.transform.position.z - start.z;
            Debug.Log($"WALK speed max {body.MaxSpeedSeen:F3} m/s, accel max {body.MaxAccelerationSeen:F2} m/s², 5 s → {travelled:F2} m");
            Assert.LessOrEqual(body.MaxSpeedSeen, 1.4f + 1e-3f, "07-comfort.md walk speed 1.4 m/s");
            Assert.LessOrEqual(body.MaxAccelerationSeen, 30f + 0.1f, "07-comfort.md walk acceleration 30 m/s²");
            // 1.4/30 s ramp: distance = 1.4·5 − 1.4·(1.4/30)/2 ≈ 6.967 m.
            Assert.AreEqual(6.967f, travelled, 0.05f);
            Assert.AreEqual(0f, body.transform.position.x, 1e-3f, "no sideways drift");
        }

        [UnityTest]
        public IEnumerator Idle30s_NoDrift()
        {
            Deck();
            WalkBody body = Body(new Vector3(0f, DeckY, 0f));
            yield return null;
            Walk(body, Vector2.zero, 0.5f); // settle onto the deck
            Vector3 start = body.transform.position;
            float yaw = body.transform.eulerAngles.y;
            Walk(body, new Vector2(0.1f, -0.1f), 30f); // inside the dead zone
            Assert.LessOrEqual((body.transform.position - start).magnitude, 0.001f, "skill vr-locomotion: ≤ 1 mm in 30 s");
            Assert.AreEqual(yaw, body.transform.eulerAngles.y, 0.1f, "no turning");
        }

        [UnityTest]
        public IEnumerator WalkTowardDeckEdge_StopsOnTheDeck()
        {
            Deck();
            WalkBody body = Body(new Vector3(0f, DeckY, 0f));
            yield return null;
            Walk(body, new Vector2(0f, 1f), 5f);
            Vector3 p = body.transform.position;
            Debug.Log($"WALK edge stop at z {p.z:F3} y {p.y:F3}, ledge stops {body.LedgeStops}");
            Assert.Greater(body.LedgeStops, 0, "the guard acted");
            Assert.LessOrEqual(p.z, 2f, "feet stay over the deck (edge at z = 2)");
            Assert.Greater(p.z, 1.6f, "walked up to the edge");
            Assert.AreEqual(DeckY, p.y, 0.05f, "still on the deck, not in the water");
        }

        [UnityTest]
        public IEnumerator DiagonalIntoEdge_SlidesAlongIt()
        {
            Deck();
            WalkBody body = Body(new Vector3(-0.6f, DeckY, 1.5f));
            yield return null;
            Walk(body, new Vector2(0.7f, 0.7f), 2f);
            Vector3 p = body.transform.position;
            Assert.LessOrEqual(p.z, 2f);
            Assert.Greater(p.x, 0.2f, "kept moving along the edge (+X)");
            Assert.AreEqual(DeckY, p.y, 0.05f);
        }

        [UnityTest]
        public IEnumerator StairRamp_ClimbedSlowly_VerticalSpeedAtMostHalf()
        {
            // Built like the WoodHouse stairs (Quest3ArtBuilder.AddWalkRamps): deck 0.76 m, ramp top face from
            // (z 5.263, 0.76 m) up to (z 3.403, 1.90 m), low end sunk 0.15 m along the slope, flat landing to z 3.2,
            // porch 1.90 m from z 3.34; walking −Z.
            Box("Dock", new Vector3(0f, 0.66f, 6f), new Vector3(2f, 0.2f, 2f), Quaternion.identity);
            Box("Porch", new Vector3(0f, 1.8f, 2f), new Vector3(2f, 0.2f, 2.68f), Quaternion.identity);
            Vector3 low = new Vector3(0f, 0.76f, 5.263f);
            Vector3 top = new Vector3(0f, 1.90f, 3.403f);
            Vector3 dir = (top - low).normalized;
            Vector3 sunk = low - dir * 0.15f;
            Quaternion r = Quaternion.LookRotation(dir, Vector3.up);
            Box("Ramp", (sunk + top) * 0.5f - r * Vector3.up * 0.05f, new Vector3(1.5f, 0.1f, (top - sunk).magnitude), r);
            Box("Landing", new Vector3(0f, 1.85f, (3.403f + 3.2f) * 0.5f), new Vector3(1.5f, 0.1f, 3.403f - 3.2f), Quaternion.identity);
            WalkBody body = Body(new Vector3(0f, 0.76f, 6.3f));
            yield return null;
            float maxUp = 0f;
            float lastY = body.transform.position.y;
            var spikes = new System.Text.StringBuilder();
            Walk(body, new Vector2(0f, -1f), 5f, i =>
            {
                Vector3 q = body.transform.position;
                float up = (q.y - lastY) / Dt;
                if (up > 0.55f && spikes.Length < 600)
                {
                    spikes.Append($" [{i}: z {q.z:F3} y {q.y:F3} up {up:F2}]");
                }
                maxUp = Mathf.Max(maxUp, up);
                lastY = q.y;
            });
            if (spikes.Length > 0)
            {
                Debug.Log("WALK ramp spikes:" + spikes);
            }
            Vector3 p = body.transform.position;
            Debug.Log($"WALK ramp: end y {p.y:F3} z {p.z:F2}, max vertical {maxUp:F2} m/s, ledge stops {body.LedgeStops}");
            Assert.AreEqual(1.9f, p.y, 0.08f, "reached the porch");
            Assert.LessOrEqual(maxUp, 0.5f + 0.05f, "07-comfort.md vertical speed on foot ≤ 0.5 m/s (walking slows on the ramp)");
        }

        [UnityTest]
        public IEnumerator StickWalking_OffByDefault_FullStickDoesNotMove()
        {
            // 07-comfort.md (user 2026-12-12): no stick walking anywhere; the body stands where it was put.
            Box("Ground", new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 40f), Quaternion.identity);
            WalkBody body = Body(new Vector3(0f, 0f, 0f));
            var fresh = new GameObject("FreshBody");
            objects.Add(fresh);
            body.StickWalking = fresh.AddComponent<WalkBody>().StickWalking; // the component's default
            yield return null;
            Walk(body, Vector2.zero, 0.3f); // settle
            Vector3 start = body.transform.position;
            Walk(body, new Vector2(0f, 1f), 2f);
            Assert.IsFalse(body.StickWalking, "off by default");
            Assert.LessOrEqual(Vector2.Distance(new Vector2(start.x, start.z), new Vector2(body.transform.position.x, body.transform.position.z)), 0.001f);
            Assert.IsFalse(body.Walking);
        }

        [UnityTest]
        public IEnumerator HalfStick_WalksAtFullSpeed_Quantized()
        {
            // 07-comfort.md: one walk speed; the stick's travel does not make slow, ever-changing speeds.
            Box("Ground", new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 40f), Quaternion.identity);
            WalkBody body = Body(new Vector3(0f, 0f, -10f));
            yield return null;
            Walk(body, new Vector2(0f, 0.45f), 1f);
            Assert.AreEqual(1.4f, body.Speed, 1e-3f);
        }

        [UnityTest]
        public IEnumerator BackStick_Walks60Percent()
        {
            Box("Ground", new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 40f), Quaternion.identity);
            WalkBody body = Body(new Vector3(0f, 0f, 0f));
            yield return null;
            Walk(body, new Vector2(0f, -1f), 1f);
            Assert.AreEqual(0.84f, body.Speed, 1e-3f, "07-comfort.md back/side 60 %");
        }

        [UnityTest]
        public IEnumerator LookAtStart_TurningHeadWhileWalking_KeepsHeading()
        {
            Box("Ground", new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 40f), Quaternion.identity);
            WalkBody body = Body(new Vector3(0f, 0f, -10f));
            body.Direction = MyVrGame.Core.Settings.WalkDirection.LookAtStart;
            yield return null;
            body.Step(new Vector2(0f, 1f), 0f, Dt); // push while looking +Z
            for (int i = 0; i < 72; i++)
            {
                body.Step(new Vector2(0f, 1f), 90f, Dt); // then look to the right (+X)
                Physics.SyncTransforms();
            }
            Assert.AreEqual(0f, body.transform.position.x, 1e-3f, "kept walking +Z");
            Assert.Greater(body.transform.position.z, -9f);
        }

        [UnityTest]
        public IEnumerator Look_TurningHeadWhileWalking_Steers()
        {
            Box("Ground", new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 40f), Quaternion.identity);
            WalkBody body = Body(new Vector3(0f, 0f, -10f));
            yield return null;
            body.Step(new Vector2(0f, 1f), 0f, Dt);
            for (int i = 0; i < 72; i++)
            {
                body.Step(new Vector2(0f, 1f), 90f, Dt);
                Physics.SyncTransforms();
            }
            Assert.Greater(body.transform.position.x, 1f, "default Look: walks where the head looks");
        }

        [UnityTest]
        public IEnumerator Step_AllocatesNothing()
        {
            Deck();
            WalkBody body = Body(new Vector3(0f, DeckY, 0f));
            yield return null;
            body.Step(new Vector2(0.3f, 0.5f), 10f, Dt); // warm up
            Assert.That(() =>
            {
                for (int i = 0; i < 50; i++)
                {
                    body.Step(new Vector2(0.3f, 0.5f), 10f, Dt);
                }
            }, Is.Not.AllocatingGCMemory());
        }

        [UnityTest]
        public IEnumerator Deactivate_StopsMovingAndDisablesCollider()
        {
            Deck();
            WalkBody body = Body(new Vector3(0f, DeckY, 0f));
            yield return null;
            body.Deactivate();
            Vector3 p = body.transform.position;
            Walk(body, new Vector2(0f, 1f), 1f);
            Assert.IsFalse(body.Active);
            Assert.AreEqual(p, body.transform.position);
            Assert.IsFalse(body.GetComponent<CharacterController>().enabled);
        }
    }
}
