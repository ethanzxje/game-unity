#if UNITY_EDITOR
using System.Collections;
using MyVrGame.Boat;
using MyVrGame.Controls;
using MyVrGame.Rowing;
using MyVrGame.Core.Flow;
using MyVrGame.Core.Settings;
using MyVrGame.Radio;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MyVrGame.Story.Tests
{
    public sealed class Sea1BareBoatHintTests
    {
        private Scene sea,persistent;
        private InputGateway gateway;
        private VoiceInputAnchor voice;
        private IVoiceInput previousVoice;

        [UnityTest]
        public IEnumerator RigSpeakerAndLantern_AButtonStillPlaysTheFather()
        {
            yield return SceneManager.LoadSceneAsync("Sea1",LoadSceneMode.Additive);
            sea=SceneManager.GetSceneByName("Sea1");
            yield return SceneManager.LoadSceneAsync("Persistent",LoadSceneMode.Additive);
            persistent=SceneManager.GetSceneByName("Persistent");
            var boat = Object.FindFirstObjectByType<BoatBody>();
            Assert.IsNotNull(boat.GetComponentInChildren<BowLantern>());
            Assert.IsNull(boat.transform.Find("Visual/Radio_Mount"));
            var hull = System.Array.Find(boat.GetComponentsInChildren<Transform>(), t => t.name == "RB2_Boat");
            var wood = System.Array.Find(hull.GetComponentInChildren<MeshRenderer>().sharedMaterials,
                mat => mat.name == "M_Sea1First_RB2_Wood");
            Assert.IsNotNull(wood);
            Assert.AreEqual("RB2_Wood_Albedo", wood.GetTexture("_BaseMap").name);
            var father=Object.FindFirstObjectByType<FatherRadio>();
            var speaker=Object.FindFirstObjectByType<RadioSpeaker>();
            var flow=Object.FindFirstObjectByType<GameFlow>();
            Assert.IsNotNull(father);
            Assert.IsNotNull(speaker);
            Assert.AreEqual(persistent,speaker.gameObject.scene);
            Assert.IsNotNull(speaker.transform.parent.GetComponent<RigFollower>());
            Assert.IsEmpty(speaker.GetComponentsInChildren<Renderer>(true));
            Assert.AreEqual(1f,speaker.Source.spatialBlend);
            var wiring=new SerializedObject(father);
            var anchor=(RadioSpeakerAnchor)wiring.FindProperty("speakerAnchor").objectReferenceValue;
            Assert.AreSame(speaker, anchor.Speaker);
            var head=(Transform)new SerializedObject(speaker).FindProperty("head").objectReferenceValue;
            gateway=((InputGatewayAnchor)wiring.FindProperty("gatewayAnchor").objectReferenceValue).Gateway;
            Assert.IsNotNull(gateway);
            voice=(VoiceInputAnchor)wiring.FindProperty("voiceAnchor").objectReferenceValue;
            if(voice!=null){previousVoice=voice.Input;voice.Set(null);}
            father.Speech.Phrase="next";
            float until=Time.realtimeSinceStartup+8f;
            while (flow.ChapterState!=ChapterState.IntoBoat && flow.ChapterState!=ChapterState.RowToLighthouse
                && Time.realtimeSinceStartup<until)yield return null;
            Assert.IsTrue(flow.ChapterState is ChapterState.IntoBoat or ChapterState.RowToLighthouse);
            int level = father.Hints.Level;
            float scale = Time.timeScale;
            try
            {
                Time.timeScale = 0f;
                gateway.SimulateButtons(Hand.Right,Vector2.zero,true);
                yield return null;
                Time.timeScale = scale;
                yield return null;
                gateway.SimulateButtons(Hand.Right,Vector2.zero,false);
                yield return null;
                Assert.AreEqual(level, father.Hints.Level, "A held across Continue cannot ask the radio");
            }
            finally { Time.timeScale = scale; }
            // This enters through the real InputGateway rather than Ask() or a playback callback.
            gateway.SimulateButtons(Hand.Right,Vector2.zero,false);
            yield return null;
            yield return null;
            gateway.SimulateButtons(Hand.Right,Vector2.zero,true);
            yield return null;
            yield return null;
            Assert.IsTrue(gateway.GetHand(Hand.Right).Primary);
            Vector3 offset=speaker.transform.position-head.position;
            Assert.AreEqual(-.28f,offset.y,.01f);
            Assert.AreEqual(.14f,Vector3.Dot(offset,speaker.transform.parent.right),.01f);
            int before=father.Hints.Level;
            var lines=(RadioLineTable)wiring.FindProperty("lines").objectReferenceValue;
            int entry=lines.FindHint(father.Hints.Step,Mathf.Min(3,before+1));
            string expected=entry>=0?lines.Entry(entry).id:RadioIds.Intent(Intent.I02WhatNext);
            gateway.SimulateButtons(Hand.Right,Vector2.zero,false);
            until=Time.realtimeSinceStartup+24f;
            while (father.LastLineId!=expected && Time.realtimeSinceStartup<until)yield return null;
            Assert.AreEqual(expected,father.LastLineId);
            Assert.Greater(father.Hints.Level,before,"the real A release asked the next hint");
            Assert.IsTrue(father.IsSpeaking);
            until=Time.realtimeSinceStartup+.30f;
            while(!speaker.Source.isPlaying && Time.realtimeSinceStartup<until)yield return null;
            Assert.IsTrue(speaker.Source.isPlaying,"PlayOneShot must actually be playing even though AudioSource.clip is unset");
        }

        [UnityTest]
        public IEnumerator Sea1_RowPastBuoyAndJetty_CanBackOutWithoutSpinning()
        {
            yield return SceneManager.LoadSceneAsync("Sea1",
                new LoadSceneParameters(LoadSceneMode.Additive, LocalPhysicsMode.Physics3D));
            sea = SceneManager.GetSceneByName("Sea1");
            var boat = Object.FindFirstObjectByType<BoatBody>();
            var buoy = GameObject.Find("World/ReferenceCoast/ReferenceBuoy").GetComponent<Rigidbody>();
            var jetty = GameObject.Find("World/Jetty").transform;
            Physics.SyncTransforms();
            // EasyCycle supplies its own controller poses. Each mode gets a fresh script driver.
            void RunGroup(RowingStyle style, RowingStroke stroke)
            {
                var rig = RowingScenarioRig.Create(boat.GetComponentInParent<OarRig>().gameObject, sea.GetPhysicsScene(), 0f);
                rig.Oars.Style = style;
                bool easy = style == RowingStyle.Easy;
                foreach (float side in new[] { -1f, 1f })
                {
                    Approach(false, 5.5f, side * .35f);
                    Approach(false, 5.5f, side * 2.3f);
                    Approach(false, 5.5f, side * 2.7f);
                    Approach(false, 8.1f, side * 1.5f);
                    Approach(true, 6.6f, side * .35f);
                    Approach(true, 5.5f, side * 1.25f);
                    Approach(true, 5.5f, side * 1.5f);
                    Approach(true, 5.5f, side * 1.9f);
                    Approach(true, 8.1f, side * 1.25f);
                    Approach(true, 6.6f, side * 1.25f);
                    Approach(true, 4.5f, side * 2.7f);
                    Approach(true, 6.6f, side * 1.9f);
                    Approach(true, 6.6f, side * 2.7f);
                }

                void Approach(bool pier, float range, float offset)
                {
                    var target = pier ? jetty.position : buoy.position;
                    var rotation = pier ? jetty.rotation : Quaternion.identity;
                    var forward = rotation * Vector3.forward;
                    var start = target + rotation * new Vector3(offset, 0, -range);
                    start.y = 0f;
                    rig.MoveBoat(start, rotation);
                    foreach (var part in new[] { boat.Body, rig.Left.Body, rig.Right.Body })
                        part.linearVelocity = part.angularVelocity = Vector3.zero;
                    rig.Oars.DriveHandsRigLocal(default, false, false, default, false, false);
                    if (rig.Steps > 0) rig.StopRowing();
                    RowingScenarios.Settle(rig);
                    if (easy)
                    {
                        for (int i = 0; i < 5; i++) RowingScenarios.EasyCycle(rig, .55f, 1f, 1f);
                    }
                    else
                    {
                        rig.Begin(stroke);
                        rig.Run(10f, RowingScenarios.Dt);
                    }

                    var stopped = boat.Body.position;
                    float advance = Vector3.Dot(stopped - start, forward);
                    bool reverseNeeded = advance < range + .5f || boat.Speed < .35f;
                    float back = 0f;
                    if (reverseNeeded)
                    {
                        // Switch direction without resetting the oars or the boat's momentum.
                        if (easy)
                        {
                            for (int i = 0; i < 3; i++) RowingScenarios.EasyCycle(rig, .4f, 1.6f, .8f, reverse: true);
                        }
                        else
                        {
                            var reverse = RowingStroke.Normal();
                            reverse.Left = reverse.Right = RowingStroke.OarAction.Pull;
                            rig.Script.Begin(reverse);
                            rig.Run(5f, RowingScenarios.Dt);
                        }
                        back = Vector3.Dot(stopped - boat.Body.position, forward);
                    }

                    string label = $"pier={pier} range={range} mode={(easy ? "Easy" : stroke.Kind.ToString())} offset={offset:F2}";
                    Debug.Log($"BUOY {label} yaw={rig.MaxAbsYawRate:F2} decel={rig.MaxDeceleration:F3} accel={rig.MaxAcceleration:F3} speed={rig.MaxSpeed:F2} back={back:F2} advance={advance:F2} clamps={boat.LimitClampCount}");
                    Assert.Greater(advance, range - 2.7f, label);
                    if (pier && Mathf.Abs(offset) < .5f) Assert.Less(advance, range - 1f, label);
                    if (reverseNeeded) Assert.Greater(back, .9f, label);
                    Assert.LessOrEqual(rig.MaxSpeed, RowingScenarios.MaxSpeed, label);
                    Assert.LessOrEqual(rig.MaxAcceleration, RowingScenarios.MaxAcceleration, label);
                    Assert.LessOrEqual(rig.MaxDeceleration, 3f, label);
                    Assert.LessOrEqual(rig.MaxAbsYawRate, RowingScenarios.MaxYawRate, label);
                    Assert.Zero(boat.LimitClampCount, label);
                }
            }
            RunGroup(RowingStyle.Easy, RowingStroke.Normal());
            RunGroup(RowingStyle.Realistic, RowingStroke.Normal());
            RunGroup(RowingStyle.Realistic, RowingStroke.Hard());
        }

        [UnityTest]
        public IEnumerator Sea1_PivotWhileCruising_DoesNotHitTheYawLimiter()
        {
            yield return SceneManager.LoadSceneAsync("Sea1",
                new LoadSceneParameters(LoadSceneMode.Additive, LocalPhysicsMode.Physics3D));
            sea = SceneManager.GetSceneByName("Sea1");
            var boat = Object.FindFirstObjectByType<BoatBody>();
            var water = boat.Water;
            Assert.IsNotNull(water);
            var rig = RowingScenarioRig.Create(boat.GetComponentInParent<OarRig>().gameObject, sea.GetPhysicsScene(), 0f);
            rig.Water = water;
            var swell = Object.FindFirstObjectByType<MyVrGame.Water.Sea1SwellDriver>().Field;
            void Run(float seconds)
            {
                // Manual steps bypass LateUpdate. Keep the swell protection zone centred on the moving hull.
                int steps = Mathf.RoundToInt(seconds / RowingScenarios.Dt);
                for (int n = 0; n < steps; n++)
                {
                    var p = boat.Body.position;
                    var v = boat.Body.linearVelocity;
                    var centre = new Vector2(p.x, p.z);
                    swell.SetBoat(centre, new Vector2(v.x, v.z));
                    swell.SetView(centre);
                    rig.Step(RowingScenarios.Dt);
                }
            }

            // Eight stroke phases per side, with a normal, a hard and a sustained hard approach.
            for (int i = 0; i < 48; i++)
            {
                rig.MoveBoat(new Vector3(-32f, 0f, -32f), Quaternion.Euler(0f, 45f, 0f));
                foreach (var part in new[] { boat.Body, rig.Left.Body, rig.Right.Body })
                    part.linearVelocity = part.angularVelocity = Vector3.zero;
                rig.StopRowing();
                Run(3f);
                rig.ResetStatistics();
                rig.Begin(i < 16 ? RowingStroke.Normal() : RowingStroke.Hard());
                Run((i < 32 ? 6f : 16f) + .25f * (i % 8));
                var side = i % 16 < 8 ? BoatSide.Right : BoatSide.Left;
                float speed = boat.Speed;
                Assert.Greater(speed, .7f);
                Assert.LessOrEqual(rig.MaxSpeed, RowingScenarios.MaxSpeed);
                Assert.LessOrEqual(rig.MaxAcceleration, RowingScenarios.MaxAcceleration);
                rig.ResetStatistics();
                rig.Begin(RowingStroke.Pivot(side));
                Run(6f);
                Debug.Log($"SEA1 PIVOT {i} side={side} entry={speed:F3} yaw={rig.MaxAbsYawRate:F3} " +
                    $"heading={rig.HeadingChange:F2} clamps={boat.LimitClampCount} decel={rig.MaxDeceleration:F3}");
                Assert.LessOrEqual(rig.MaxAbsYawRate, RowingScenarios.MaxYawRate);
                Assert.LessOrEqual(rig.MaxDeceleration, 3f);
                Assert.Greater(side == BoatSide.Right ? rig.HeadingChange : -rig.HeadingChange, 50f);
                Assert.Zero(boat.LimitClampCount);
            }
        }

        [UnityTest]
        public IEnumerator Sea1_ActualPiersAndRocks_SlowTheHullFromTopSpeed()
        {
            yield return SceneManager.LoadSceneAsync("Sea1",
                new LoadSceneParameters(LoadSceneMode.Additive, LocalPhysicsMode.Physics3D));
            sea = SceneManager.GetSceneByName("Sea1");
            var physics = sea.GetPhysicsScene();
            var boat = Object.FindFirstObjectByType<BoatBody>();
            var rig = RowingScenarioRig.Create(boat.GetComponentInParent<OarRig>().gameObject, physics, 0f);
            var body = rig.Boat.Body;
            Physics.SyncTransforms();

            void Approach(string target, float x, float z, float heading, float relative)
            {
                var direction = Quaternion.Euler(0f, heading, 0f) * Vector3.forward;
                var ray = new Vector3(x, .15f, z);
                Assert.IsTrue(physics.Raycast(ray, direction, out var hit, 18f, 1, QueryTriggerInteraction.Ignore),
                    $"Missing solid waterline at {ray} heading {heading}");
                Assert.AreEqual(target, hit.collider.name);
                var start = hit.point - direction * 4.1f;
                start.y = 0f;
                Assert.IsFalse(physics.Raycast(start + Vector3.up * 20f, Vector3.down, out var above, 20f, 1,
                    QueryTriggerInteraction.Ignore), $"Test must start in open water at {start}, clear of {above.collider}");
                rig.MoveBoat(start, Quaternion.Euler(0f, heading + relative, 0f));
                foreach (var part in new[] { body, rig.Left.Body, rig.Right.Body })
                    part.linearVelocity = part.angularVelocity = Vector3.zero;
                RowingScenarios.Settle(rig);
                rig.Left.Body.linearVelocity = rig.Right.Body.linearVelocity = body.linearVelocity = direction * 2.5f;
                rig.Run(5f, RowingScenarios.Dt);
                float advance = Vector3.Dot(body.position - start, direction);
                Debug.Log($"SEA1 CONTACT {hit.collider.name} angle={relative} advance={advance:F3} decel={rig.MaxDeceleration:F3} yaw={rig.MaxAbsYawRate:F2} speed={boat.Speed:F3}");
                Assert.That(advance, Is.InRange(.5f, 3.8f), target);
                Assert.LessOrEqual(rig.MaxDeceleration, 3f, hit.collider.name);
                Assert.LessOrEqual(rig.MaxAbsYawRate, RowingScenarios.MaxYawRate, hit.collider.name);
            }
            Approach("HomeJetty", -28f, -28f, -135f, 180f);
            Approach("Reef_LOD0", 2.6f, 3f, 0f, 90f);
            Approach("SeaRocks_A_LOD0", 6.4f, -22f, 180f, -90f);
            Approach("SeaRocks_B_LOD0", -5.7f, 26f, 0f, 35f);
            Approach("SeaRocks_C_LOD0", 65.5f, 26f, 180f, -35f);
            foreach (var name in new[] { "ReferenceBuoy", "ReferenceSail" })
            {
                var centre = GameObject.Find("World/ReferenceCoast/" + name).GetComponent<Rigidbody>().position;
                Approach(name, centre.x, centre.z - 8f, 0f, 0f);
            }
            Approach("Jetty", 30f, 30f, 45f, 0f);

            // Keep rowing at the real pier, then back out with both blades. No velocity reset here.
            var stopped = body.position;
            rig.ResetStatistics();
            rig.Begin(RowingStroke.Hard());
            rig.Run(6f, RowingScenarios.Dt);
            float pressed = Vector3.Distance(stopped, body.position);
            Debug.Log($"SEA1 PUSH advance={pressed:F3} decel={rig.MaxDeceleration:F3} yaw={rig.MaxAbsYawRate:F2}");
            Assert.Less(pressed, .35f);
            Assert.LessOrEqual(rig.MaxDeceleration, 3f);
            Assert.LessOrEqual(rig.MaxAbsYawRate, RowingScenarios.MaxYawRate);
            var back = RowingStroke.Normal();
            back.Left = back.Right = RowingStroke.OarAction.Pull;
            rig.Begin(back);
            rig.Run(4f, RowingScenarios.Dt);
            float retreat = Vector3.Dot(stopped - body.position, Quaternion.Euler(0f, 45f, 0f) * Vector3.forward);
            Debug.Log($"SEA1 REVERSE distance={retreat:F3}");
            Assert.Greater(retreat, .75f);
        }

        [UnityTest]
        public IEnumerator LastTwelveMetres_RealRowingAndCoast_ReachTheOriginalDock()
        {
            yield return SceneManager.LoadSceneAsync("Sea1",LoadSceneMode.Additive);
            sea=SceneManager.GetSceneByName("Sea1");
            var director=Object.FindFirstObjectByType<SeaJourneyDirector>();
            var boat=Object.FindFirstObjectByType<BoatBody>();
            var runner=Object.FindFirstObjectByType<RowingScenarioRunner>();
            var wires=new SerializedObject(director);
            var jetty=(Transform)wires.FindProperty("jetty").objectReferenceValue;
            var bow=(Transform)wires.FindProperty("bow").objectReferenceValue;
            Assert.IsNotNull(jetty);
            Vector3 along=jetty.forward;
            Vector3 start=jetty.position-along*12f-jetty.right*1.8f;
            // Teleport the interpolated hull and both oarlocks together. SnapOars reads the
            // transform, while the stroke runner reads the rigidbody on the first physics step.
            start.y = boat.Body.position.y;
            var heading = Quaternion.LookRotation(along);
            boat.transform.SetPositionAndRotation(start, heading);
            boat.Body.position = start;
            boat.Body.rotation = heading;
            boat.Body.linearVelocity = Vector3.zero;
            boat.Body.angularVelocity = Vector3.zero;
            var oars = boat.GetComponentInParent<OarRig>();
            oars.SnapOars(0f, 0f, 0f, 0f);
            Physics.SyncTransforms();
            yield return new WaitForFixedUpdate();
            Assert.Less(Vector3.Distance(boat.Body.position, start), .1f, "staging moved the hull");
            Assert.Less(Quaternion.Angle(heading, boat.Body.rotation), 3f, "staging turned the hull");
            runner.Play(RowingStrokeKind.Normal,BoatSide.Right);
            float until=Time.realtimeSinceStartup+25f;int stroke=0;
            while (!director.Docked && Time.realtimeSinceStartup<until)
            {
                float edge=DockingCheck.BowToJetty(bow.position,jetty.position,along,10f,1f);
                if(edge<2.8f)
                {
                    if(runner.Playing && boat.Speed>.5f)runner.Stop();
                    else if(!runner.Playing && boat.Speed<.2f)
                    {
                        runner.Play(RowingStrokeKind.Normal,BoatSide.Right);
                        stroke=runner.Script.StrokeIndex;
                    }
                    else if(runner.Playing && runner.Script.StrokeIndex!=stroke)runner.Stop();
                }
                yield return null;
            }
            runner.Stop();
            float travel=Vector3.Dot(boat.Body.position-start,along);
            float gap = DockingCheck.BowToJetty(bow.position, jetty.position, along, 10f, 1f);
            Assert.IsTrue(director.Docked,$"real dock check did not fire: travelled {travel:F2}m at {boat.Speed:F2}m/s, gap {gap:F2}m");
            Assert.Greater(travel,8f,"the hull must really move into range");
            Assert.LessOrEqual(boat.Speed,.81f);
            Debug.Log($"SEA1 real shore approach: {travel:F2}m on oars and drift; docked at {boat.Speed:F2}m/s.");
        }

        [UnityTearDown]
        public IEnumerator Unload()
        {
            if(gateway!=null)gateway.StopSimulation();
            if(voice!=null && voice.Input==null)voice.Set(previousVoice);
            if(persistent.isLoaded)yield return SceneManager.UnloadSceneAsync(persistent);
            if(sea.isLoaded)yield return SceneManager.UnloadSceneAsync(sea);
        }
    }
}
#endif
