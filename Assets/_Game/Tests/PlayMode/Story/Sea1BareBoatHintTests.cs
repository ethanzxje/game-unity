#if UNITY_EDITOR
using System.Collections;
using MyVrGame.Boat;
using MyVrGame.Controls;
using MyVrGame.Rowing;
using MyVrGame.Core.Flow;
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
        public IEnumerator RealAButtonStillPlaysTheFatherThroughTheInvisibleBoatSpeaker()
        {
            yield return SceneManager.LoadSceneAsync("Sea1",LoadSceneMode.Additive);
            sea=SceneManager.GetSceneByName("Sea1");
            yield return SceneManager.LoadSceneAsync("Persistent",LoadSceneMode.Additive);
            persistent=SceneManager.GetSceneByName("Persistent");
            var father=Object.FindFirstObjectByType<FatherRadio>();
            var speaker=Object.FindFirstObjectByType<RadioSpeaker>();
            var flow=Object.FindFirstObjectByType<GameFlow>();
            Assert.IsNotNull(father);
            Assert.IsNotNull(speaker);
            Assert.AreEqual(sea,speaker.gameObject.scene);
            Assert.AreEqual("Sea1 Hint Audio",speaker.name);
            Assert.IsEmpty(speaker.GetComponentsInChildren<Renderer>(true));
            Assert.AreEqual(1f,speaker.Source.spatialBlend);
            var wiring=new SerializedObject(father);
            gateway=((InputGatewayAnchor)wiring.FindProperty("gatewayAnchor").objectReferenceValue).Gateway;
            Assert.IsNotNull(gateway);
            voice=(VoiceInputAnchor)wiring.FindProperty("voiceAnchor").objectReferenceValue;
            if(voice!=null){previousVoice=voice.Input;voice.Set(null);}
            father.Speech.Phrase="next";
            float until=Time.realtimeSinceStartup+8f;
            while (flow.ChapterState!=ChapterState.IntoBoat && flow.ChapterState!=ChapterState.RowToLighthouse
                && Time.realtimeSinceStartup<until)yield return null;
            Assert.IsTrue(flow.ChapterState is ChapterState.IntoBoat or ChapterState.RowToLighthouse);
            // This enters through the real InputGateway rather than Ask() or a playback callback.
            gateway.SimulateButtons(Hand.Right,Vector2.zero,false);
            yield return null;
            yield return null;
            gateway.SimulateButtons(Hand.Right,Vector2.zero,true);
            yield return null;
            yield return null;
            Assert.IsTrue(gateway.GetHand(Hand.Right).Primary);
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
            // Stage distance only. Reposition both physically connected oars in the same frame so
            // their joints do not apply an artificial launch impulse to the hull.
            start.y=boat.Body.position.y;
            Vector3 from=boat.Body.position;
            Quaternion delta=Quaternion.LookRotation(along)*Quaternion.Inverse(boat.Body.rotation);
            var bodies=boat.transform.root.GetComponentsInChildren<Rigidbody>(true);
            var pos=new Vector3[bodies.Length];
            var rot=new Quaternion[bodies.Length];
            for(int i=0;i<bodies.Length;i++)
            {
                pos[i]=start+delta*(bodies[i].position-from);
                rot[i]=delta*bodies[i].rotation;
            }
            for(int i=0;i<bodies.Length;i++)
            {
                bodies[i].position=pos[i];
                bodies[i].rotation=rot[i];
                if(bodies[i].isKinematic)continue;
                bodies[i].linearVelocity=Vector3.zero;
                bodies[i].angularVelocity=Vector3.zero;
            }
            Physics.SyncTransforms();
            yield return new WaitForFixedUpdate();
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
            Assert.IsTrue(director.Docked,$"real dock check did not fire: travelled {travel:F2}m at {boat.Speed:F2}m/s");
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
