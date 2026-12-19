#if UNITY_EDITOR
using System.Collections;
using MyVrGame.Controls;
using MyVrGame.Environment;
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

        /// <summary>
        /// 02-gameplay.md §5 step 3 (playtest 2026-12-18): the production grabber takes the rim, the mirror follows the
        /// hand's POSITION on its two-axis mount (a twisting wrist does nothing), the light is always readable (beam and
        /// spot on a real surface, aim halo while held, dwell ring on target), a miss restarts the dwell, and a hand
        /// shaking ±1 cm lights the wick from the start pose within 10 s.
        /// </summary>
        [UnityTest]
        public IEnumerator RimDrag_TwistIgnored_MissResetsDwell_NoisyHandLightsWickWithinTenSeconds()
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
            var flame = Get<GameObject>("flame");
            var tuning = Get<PuzzleTuning>("tuning");
            var view = new SerializedObject(Get<MirrorLightView>("mirrorLight"));
            var lightSpot = ((Renderer)view.FindProperty("spot").objectReferenceValue).transform;
            var beam = (Transform)view.FindProperty("beam").objectReferenceValue;
            var halo = ((Renderer)view.FindProperty("halo").objectReferenceValue).gameObject;
            var ring = ((Renderer)view.FindProperty("ring").objectReferenceValue).gameObject;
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
            yield return null;
            MirrorGimbal mount = p.MirrorMount;
            Assert.IsNotNull(mount);
            Assert.That(MirrorAim.SpotDistance(face.position, face.forward, sun.forward, wick.position), Is.GreaterThan(tuning.mirrorHitRadius));
            Assert.IsFalse(flame.activeSelf);
            Assert.IsFalse(p.Puzzle.WickLit);

            // Readable before anything is touched: the beam and its spot show, the spot lies on a real surface, no hint yet.
            Assert.IsTrue(beam.gameObject.activeSelf, "the reflected beam shows without holding the mirror");
            Assert.IsTrue(lightSpot.gameObject.activeSelf);
            Assert.IsFalse(halo.activeSelf, "the aim halo is a hint for the hand on the mirror only");
            Assert.IsFalse(ring.activeSelf);
            AssertSpotOnSurface(face, sun, lightSpot);

            // Grip slightly early, then touch the shoulder-height glass away from the low handle.
            var lens = Get<Grabbable>("lensFrame");
            Vector3 glass = new Vector3(0f, 1.48f, 0.75f);
            Assert.IsTrue(input.PuzzleHands);
            input.SimulateHand(Hand.Left, glass + Vector3.forward * 0.4f, Quaternion.identity, 1f);
            yield return null;
            Assert.IsNull(grabber.Held(Hand.Left));
            input.SimulateHand(Hand.Left, glass, Quaternion.identity, 1f);
            yield return null;
            Assert.AreSame(lens, grabber.Held(Hand.Left));
            input.SimulateHand(Hand.Left, glass, Quaternion.identity, 0f);
            yield return null;
            Assert.IsFalse(input.TryGetVisualAttach(Hand.Left, out _));

            // The pose enters through the same gateway as a controller; the production grabber must acquire the rim.
            Quaternion startRotation = mirror.transform.rotation;
            float startYaw = mount.Yaw;
            float startPitch = mount.Pitch;
            Vector3 rim = mirror.transform.TransformPoint(mirror.RimContactLocal(mirror.transform.position + Vector3.up));
            Vector3 hand = rim + face.forward * 0.125f - tuning.palmOffset;
            input.SimulateHand(Hand.Right, hand, Quaternion.identity, 0f);
            yield return null;
            Assert.IsTrue(mirror.Highlighted);
            Assert.IsTrue(input.TryGetVisualAttach(Hand.Right, out Vector3 attach));
            Assert.Less(Vector3.Distance(rim, attach), .001f);
            input.SimulateHand(Hand.Right, hand, Quaternion.identity, 1f);
            yield return null;
            yield return null;
            Assert.AreSame(mirror, grabber.Held(Hand.Right), "grip should take the rim");
            Assert.IsTrue(halo.activeSelf, "holding the mirror shows where to aim");

            // Wrist twist has no effect, and the grab itself moved nothing.
            for (int i = 0; i < 20; i++)
            {
                input.SimulateHand(Hand.Right, hand, Quaternion.Euler(4f * i, 7f * i, 3f * i), 1f);
                yield return null;
            }
            Assert.Less(Quaternion.Angle(startRotation, mirror.transform.rotation), .05f, "the mirror follows the hand's position, not the wrist");

            // Count more than the normal trigger time at the parked incorrect angle; it may never self-ignite.
            yield return new WaitForSeconds(tuning.mirrorDwellSeconds + .15f);
            Assert.AreEqual(0f, p.Puzzle.Dwell, .001f);
            Assert.IsFalse(p.Puzzle.WickLit);
            Assert.IsFalse(flame.activeSelf);

            // Drag the rim to the pose that hits the wick: partial dwell shows the ring and must not ignite.
            Vector3 wantedNormal = ((wick.position - face.position).normalized - sun.forward).normalized;
            float wantYaw = MirrorGimbal.YawOf(wantedNormal);
            float wantPitch = MirrorGimbal.PitchOf(wantedNormal);
            Vector3 centre = face.position;
            input.SimulateHand(Hand.Right, centre + mount.HandFor(wantYaw, wantPitch), Quaternion.identity, 1f);
            until = Time.time + 2f;
            while (p.Puzzle.Dwell <= 0f && Time.time < until)
            {
                Assert.IsTrue(lightSpot.gameObject.activeSelf, "the spot never disappears while the mirror turns");
                yield return null;
            }
            yield return new WaitForSeconds(tuning.mirrorDwellSeconds * .5f);
            Assert.That(p.Puzzle.Dwell, Is.GreaterThan(.8f).And.LessThan(tuning.mirrorDwellSeconds));
            Assert.Less(Vector3.Distance(lightSpot.position, wick.position), .012f, "visible beam follows the real hit");
            Assert.IsTrue(ring.activeSelf, "the dwell ring tells the player to hold still");
            Assert.IsFalse(flame.activeSelf, "partial alignment must not ignite");

            input.SimulateHand(Hand.Right, centre + mount.HandFor(startYaw, startPitch), Quaternion.identity, 1f);
            until = Time.time + 2f;
            while (p.Puzzle.Dwell > 0f && Time.time < until) yield return null;
            Assert.AreEqual(0f, p.Puzzle.Dwell, .001f, "letting the spot leave resets the whole continuous dwell");
            Assert.IsFalse(p.Puzzle.WickLit);
            yield return new WaitForSeconds(.5f);
            Assert.IsFalse(ring.activeSelf);
            AssertSpotOnSurface(face, sun, lightSpot);

            // Acceptance: a hand on the rim shaking ±1 cm per axis steers by watching the mirror (up to 60°/s) and has
            // the wick burning within 10 s; the spot is on screen every frame.
            var random = new System.Random(2026);
            float handYaw = mount.Yaw;
            float handPitch = mount.Pitch;
            float started = Time.time;
            while (!p.Puzzle.WickLit && Time.time - started < 10f)
            {
                float dt = Time.deltaTime;
                float maxStep = 60f * dt;
                handYaw += Mathf.Clamp(Mathf.DeltaAngle(mount.Yaw, wantYaw) * 4f * dt, -maxStep, maxStep);
                handPitch += Mathf.Clamp((wantPitch - mount.Pitch) * 4f * dt, -maxStep, maxStep);
                var noise = new Vector3((float)random.NextDouble() - .5f, (float)random.NextDouble() - .5f, (float)random.NextDouble() - .5f) * .02f;
                input.SimulateHand(Hand.Right, centre + mount.HandFor(handYaw, handPitch) + noise, Quaternion.identity, 1f);
                yield return null;
                Assert.IsTrue(lightSpot.gameObject.activeSelf, "the spot never disappears while the mirror turns");
                Assert.Greater(Vector3.Dot(face.forward, -sun.forward), 0f, "the face never turns its back to the sun");
            }
            float took = Time.time - started;
            Assert.IsTrue(p.Puzzle.WickLit, "wick not lit by the shaking hand within 10 s");
            Debug.Log($"[MirrorAcceptance] noisy hand lit the wick in {took:F2} s (dwell {tuning.mirrorDwellSeconds:F1} s, hit radius {tuning.mirrorHitRadius:F2} m)");
            Assert.IsTrue(flame.activeSelf);
            Assert.IsFalse(p.Puzzle.IsLit, "the main beacon still needs the pieces and the correctly turned lens");
            yield return null;
            Assert.IsFalse(beam.gameObject.activeSelf, "the beam goes once the wick burns");
            Assert.IsFalse(halo.activeSelf);
            Assert.IsFalse(ring.activeSelf);

            // Release keeps the angle.
            Quaternion kept = mirror.transform.rotation;
            input.SimulateHand(Hand.Right, centre + mount.HandFor(handYaw, handPitch), Quaternion.identity, 0f);
            yield return null;
            yield return null;
            Assert.IsNull(grabber.Held(Hand.Right));
            yield return new WaitForSeconds(.5f);
            Assert.Less(Quaternion.Angle(kept, mirror.transform.rotation), .1f, "a released mirror keeps its angle");
            Assert.AreEqual(0f, (mirror.transform.rotation * Vector3.right).y, 1e-3f, "roll stays 0");
        }

        /// <summary>
        /// The spot sits where the reflected ray first meets a visible surface (hand-surface colliders = the visible
        /// room mesh, the lens, tables and stands), or the room's wall line: never mid-air.
        /// </summary>
        private static void AssertSpotOnSurface(Transform face, Transform sun, Transform lightSpot)
        {
            Vector3 dir = MirrorAim.Reflected(face.forward, sun.forward);
            Vector3 origin = face.position + dir * .02f;
            float along = Vector3.Dot(lightSpot.position - origin, dir);
            Assert.Less(Vector3.Cross(lightSpot.position - origin, dir).magnitude, .02f, "the spot is on the reflected ray");
            float surface;
            string name = "the wall line";
            if (Physics.Raycast(origin, dir, out RaycastHit hit, 12f, LayerMask.GetMask("HandSurface"), QueryTriggerInteraction.Ignore))
            {
                surface = hit.distance;
                name = hit.transform.parent != null ? hit.transform.parent.name : hit.transform.name;
                Assert.IsNotNull(hit.transform.GetComponentInParent<Renderer>(), "a surface the player can see");
            }
            else
            {
                surface = MirrorAim.RoomExit(origin, dir, LampRoomLayout.WallRadius, 0f, 4f);
            }
            Debug.Log($"[MirrorAcceptance] spot lands {along:F2} m from the mirror on {name}");
            Assert.AreEqual(surface, along, .03f, "the spot lies on the first visible surface the ray meets");
        }

        [UnityTest]
        public IEnumerator LensGuide_LocksAtSea_ThenGripAndTriggerWindKeyOnReveal()
        {
            yield return SceneManager.LoadSceneAsync("LampRoom", LoadSceneMode.Additive);
            scene = SceneManager.GetSceneByName("LampRoom");
            var controller = Object.FindFirstObjectByType<LampPuzzleController>();
            var io = new SerializedObject(controller);
            T Get<T>(string name) where T : Object => (T)io.FindProperty(name).objectReferenceValue;
            var lens = Get<Grabbable>("lensFrame");
            var sea = Get<Transform>("sea");
            var view = new SerializedObject(Get<MirrorLightView>("mirrorLight"));
            var ring = (Renderer)view.FindProperty("ring").objectReferenceValue;
            anchor = Get<InputGatewayAnchor>("gatewayAnchor");
            prior = anchor.Gateway;
            gatewayGo = new GameObject("Lens and key input");
            var input = gatewayGo.AddComponent<InputGateway>();
            anchor.Set(input);
            input.SimulateHead(LampRoomLayout.Stand + Vector3.up * LampRoomLayout.EyeHeight, Quaternion.Euler(0f, 180f, 0f));
            controller.Puzzle.Arrive();
            controller.SimulateAimMirrorAtWick();
            for (int i = 0; i < controller.Puzzle.RingCount; i++)
            {
                controller.SimulatePlaceRing(i);
                yield return new WaitForSeconds(.45f);
            }
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(controller.Puzzle.RingsDone && controller.Puzzle.WickLit);
            var block = new MaterialPropertyBlock();
            ring.GetPropertyBlock(block);
            Assert.IsTrue(ring.gameObject.activeSelf);
            Assert.AreEqual(1f, block.GetFloat("_Turn"), "drag right from the starting position");
            float before = block.GetFloat("_Arc");
            Vector3 rail = new Vector3(0f, 1.38f, .75f);
            Quaternion start = lens.transform.rotation;
            input.SimulateHand(Hand.Right, rail, Quaternion.identity, 1f);
            yield return new WaitForSeconds(.7f);
            Assert.IsTrue(lens.IsHeld);
            Assert.Less(Quaternion.Angle(start, lens.transform.rotation), .1f, "holding still must not turn the lens");
            input.SimulateHand(Hand.Right, rail, Quaternion.identity, 0f);
            yield return null;
            lens.transform.rotation = Quaternion.AngleAxis(24f, Vector3.up) * sea.rotation;
            yield return null;
            ring.GetPropertyBlock(block);
            Assert.Greater(block.GetFloat("_Arc"), before);
            Assert.IsFalse(controller.Puzzle.IsLit);
            lens.transform.rotation = Quaternion.AngleAxis(8f, Vector3.up) * sea.rotation;
            yield return null;
            yield return null;
            Assert.IsTrue(controller.Puzzle.IsLit);
            Assert.IsFalse(lens.CanGrab);
            Assert.Less(LensAim.AngleToSea(lens.transform.forward, sea.forward), .1f);
            ring.GetPropertyBlock(block);
            Assert.AreEqual(1f, block.GetFloat("_Arc"));

            var keepsake = Object.FindFirstObjectByType<KeepsakeController>();
            var box = new SerializedObject(keepsake);
            var key = (Grabbable)box.FindProperty("key").objectReferenceValue;
            Assert.IsTrue(key.CanGrab, "the key is available on reveal, before the gaze timer");
            // Only LampRoom is loaded here. Relay Seen as the persistent GameFlow does.
            var chapter = (Core.Events.IntEventChannel)box.FindProperty("chapterStateChanged").objectReferenceValue;
            keepsake.Logic.Cue += cue =>
            {
                if (cue == KeepsakeCue.Seen) chapter.Raise((int)Core.Flow.ChapterState.Keepsake);
            };
            Quaternion keyStart = key.transform.localRotation;
            Vector3 approach = key.transform.forward;
            void Trigger(float value, Quaternion rotation, float distance = 0f) =>
                input.SimulateHand(Hand.Left, key.GrabPoint + approach * distance, rotation, 0f, value, false);

            var body = (GameObject)box.FindProperty("boxVisual").objectReferenceValue;
            Vector3 centre = body.transform.position + Vector3.up * .08f;
            var hands = Object.FindFirstObjectByType<HandGrabber>();
            input.SimulateHand(Hand.Right, centre, Quaternion.identity, 1f, 1f, false);
            yield return null;
            Assert.IsNull(hands.Held(Hand.Right), "neither button takes the body or reaches through it");
            input.SimulateHand(Hand.Right, centre, Quaternion.identity, 0f);
            Trigger(1f, Quaternion.identity, .45f);
            yield return new WaitForSeconds(.6f);
            Assert.IsFalse(key.IsHeld);
            Trigger(1f, Quaternion.identity, .22f);
            yield return new WaitForSeconds(2.1f);
            Assert.IsTrue(key.IsHeld);
            Assert.IsTrue(input.TryGetVisualAttach(Hand.Left, out Vector3 keyPalm));
            Assert.Less(Vector3.Distance(keyPalm, key.GrabPoint + approach * .034f), .002f);
            Assert.AreEqual(0f, keepsake.Logic.KeyTurnDegrees, "holding still never winds the key");
            var glow = (GameObject)box.FindProperty("keyGlow").objectReferenceValue;
            Assert.IsFalse(glow.activeSelf);
            var keyRenderer = key.GetComponentInChildren<Renderer>();
            keyRenderer.GetPropertyBlock(block, 0);
            Assert.IsTrue(keyRenderer.sharedMaterial.IsKeywordEnabled("_EMISSION"));
            Color heldTint = block.GetColor("_EmissionColor");
            Assert.That(heldTint.r, Is.InRange(.05f, .2f));
            Assert.IsTrue(input.PinchRotation(Hand.Left).HasValue);
            Trigger(1f, Quaternion.AngleAxis(2f, Vector3.forward));
            yield return null;
            yield return null;
            Assert.AreEqual(0f, keepsake.Logic.KeyTurnDegrees);

            Trigger(1f, Quaternion.AngleAxis(19f, Vector3.forward));
            yield return null;
            yield return null;
            float partial = keepsake.Logic.KeyTurnDegrees;
            Assert.AreEqual(180f, partial, .1f);
            Assert.AreEqual(17.5f, Quaternion.Angle(keyStart, key.transform.localRotation), .1f);
            Assert.Less(Quaternion.Angle(input.PinchRotation(Hand.Left).Value,
                Quaternion.LookRotation(-approach, key.transform.up)), .1f);
            Trigger(1f, Quaternion.identity);
            yield return new WaitForSeconds(.3f);
            Assert.AreEqual(partial, keepsake.Logic.KeyTurnDegrees, "returning to centre does not wind the key");
            Trigger(0f, Quaternion.identity);
            yield return null;
            yield return null;
            Assert.IsFalse(input.TryGetVisualAttach(Hand.Left, out _));
            Assert.IsTrue(key.Highlighted);
            yield return null; // KeepsakeController applies the glow in LateUpdate.
            Assert.IsTrue(glow.activeSelf);
            keyRenderer.GetPropertyBlock(block, 0);
            Color hover = block.GetColor("_EmissionColor");
            Assert.Greater(hover.r, heldTint.r * 2f, "the free key is clearly visible in reach");
            Assert.Greater(hover.r, hover.g);
            Assert.Greater(hover.g, hover.b);
            Assert.IsFalse(input.PinchRotation(Hand.Left).HasValue);
            Trigger(0f, Quaternion.identity, .45f);
            yield return null;
            keyRenderer.GetPropertyBlock(block, 0);
            Assert.IsTrue(block.isEmpty, "leaving reach restores the original material");
            yield return null;
            Assert.IsFalse(glow.activeSelf);
            Assert.AreEqual(partial, keepsake.Logic.KeyTurnDegrees);
            Assert.IsFalse(ring.gameObject.activeSelf);

            input.SimulateHand(Hand.Left, key.GrabPoint + approach * .26f, Quaternion.identity, 1f);
            yield return null;
            Assert.IsTrue(key.IsHeld, "Grip alone takes the key from the shaft side");
            keyRenderer.GetPropertyBlock(block, 0);
            Assert.AreEqual(heldTint, block.GetColor("_EmissionColor"));
            input.SimulateHand(Hand.Left, key.GrabPoint, Quaternion.AngleAxis(-23f, approach), 1f);
            yield return null;
            yield return null;
            Assert.AreEqual(360f, keepsake.Logic.KeyTurnDegrees);
            Assert.IsTrue(keepsake.Logic.IsOpened);
            Assert.IsFalse(key.CanGrab);
            keyRenderer.GetPropertyBlock(block, 0);
            Assert.IsTrue(block.isEmpty, "opening the lid clears the held highlight");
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
        public IEnumerator MusicBoxOpening_FadesTheGalleryAndSeaToStars_WithoutTurningTheClouds()
        {
            yield return SceneManager.LoadSceneAsync("LampRoom", LoadSceneMode.Additive);
            scene = SceneManager.GetSceneByName("LampRoom");
            var light = Object.FindFirstObjectByType<LampRoomLighting>();
            var fields = new SerializedObject(light);
            T Get<T>(string name) where T : Object => (T)fields.FindProperty(name).objectReferenceValue;
            var sky = Get<EnvironmentApplier>("sky");
            var sea = Get<Renderer>("sea").sharedMaterial;
            var patch = Get<Light>("sunPatch");
            var shaft = Get<Renderer>("sunShaft");
            var lit = Get<Core.Events.VoidEventChannel>("lightIsLit");
            var chapter = Get<Core.Events.IntEventChannel>("chapterStateApplied");
            yield return null;
            Assert.AreEqual(0f, sky.Current.Stars);
            Assert.AreEqual(0f, sea.GetFloat("_Night"));
            Assert.Greater(patch.intensity, 0f);
            Assert.IsTrue(patch.enabled && shaft.enabled);

            lit.Raise();
            yield return new WaitForSeconds(4.2f);
            chapter.Raise((int)Core.Flow.ChapterState.Keepsake);
            yield return null;
            Assert.AreEqual(0f, sky.Current.Stars);
            Assert.AreEqual(0f, sea.GetFloat("_Night"), "Daylight while waiting for the key to turn");
            Assert.AreEqual(0f, patch.intensity);
            Assert.IsFalse(patch.enabled);
            Assert.IsFalse(shaft.enabled);
            Assert.AreEqual(1f, light.Warmth);

            chapter.Raise((int)Core.Flow.ChapterState.Memory);
            yield return new WaitForSeconds(7f);
            Assert.That(sea.GetFloat("_Night"), Is.InRange(.45f, .6f));
            Assert.That(sky.Current.Stars, Is.InRange(.1f, .4f));
            Assert.AreEqual(sky.Preset.Values.CloudYaw, sky.Current.CloudYaw);

            yield return new WaitForSeconds(7.2f);
            chapter.Raise((int)Core.Flow.ChapterState.Ending);
            yield return null;
            Assert.AreEqual(1f, sea.GetFloat("_Night"));
            Assert.IsTrue(sky.Sky.IsKeywordEnabled(EnvironmentWriter.StarsKeyword));
            Assert.AreEqual(Get<TimeOfDayPreset>("moonlit").Values.SkyTop, sky.Current.SkyTop);
            Assert.Greater(sky.Current.Stars, .9f);
            Assert.AreEqual(sky.Preset.Values.CloudYaw, sky.Current.CloudYaw);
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
