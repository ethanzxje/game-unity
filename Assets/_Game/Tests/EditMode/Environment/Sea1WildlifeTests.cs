using System;
using MyVrGame.EditorTools.Builders;
using MyVrGame.Environment;
using MyVrGame.Water;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVrGame.Environment.Tests
{
    public class Sea1WildlifeTests
    {
        [Test]
        public void ReplayAndProductionSeeds_VaryConstrainingImmediateRepeatsAndHerdSize()
        {
            var a=new WildlifeRhythm(654197);
            var b=new WildlifeRhythm(654197);
            var other=new WildlifeRhythm(194673);
            Assert.That(b.FirstDelay(),Is.EqualTo(a.FirstDelay()));
            other.FirstDelay();
            int seen=0, prior=-1, varied=0;
            float earliest=60f, latest=0f;
            for(int i=0;i<70;i++)
            {
                var x=a.Next();var y=b.Next();var z=other.Next();
                Assert.AreEqual((x.Kind,x.Count,x.Seconds,x.QuietAfter),(y.Kind,y.Count,y.Seconds,y.QuietAfter));
                Assert.AreNotEqual(prior,x.Kind);
                Assert.That(x.Count,Is.InRange(1,Sea1Wildlife.MaxBirds));
                Assert.That(x.QuietAfter,Is.GreaterThanOrEqualTo(7.0f));
                if(x.Kind!=z.Kind || x.Count!=z.Count) varied++;
                seen|=1<<x.Kind;
                prior=x.Kind;
                earliest=Mathf.Min(earliest,x.QuietAfter);
                latest=Mathf.Max(latest,x.QuietAfter);
            }
            Assert.AreEqual((1<<5)-1,seen);
            Assert.That(varied,Is.GreaterThan(24));
            Assert.That(latest-earliest,Is.GreaterThan(20f));
        }

        [Test]
        public void FlightKeepsEntireWingspanAboveLandmarks_AndDoesNotLiftInOpenWater()
        {
            var obstacle=new[]{new Vector4(10f,12f,4f,11f)};
            Assert.AreEqual(11f,Sea1Wildlife.SafeAltitude(new Vector3(10f,4.9f,12f),obstacle));
            Assert.AreEqual(11f,Sea1Wildlife.SafeAltitude(new Vector3(14f,8f,12f),obstacle));
            Assert.That(Sea1Wildlife.SafeAltitude(new Vector3(16f,5f,12f),obstacle),Is.InRange(5.1f,10.9f));
            Assert.AreEqual(4.9f,Sea1Wildlife.SafeAltitude(new Vector3(20.1f,4.9f,12f),obstacle));
            Assert.AreEqual(14f,Sea1Wildlife.SafeAltitude(new Vector3(10f,14f,12f),obstacle));
        }

        [Test]
        public void DolphinArc_IsSubmergedBeforeAndAfter_AndClearsTheCrestOnce()
        {
            Assert.That(Sea1Dolphin.ArcHeight(0f,1.34f),Is.LessThan(-.65f));
            Assert.That(Sea1Dolphin.ArcHeight(.5f,1.93f),Is.GreaterThan(.90f));
            Assert.That(Sea1Dolphin.ArcHeight(1f,1.34f),Is.LessThan(-.85f));
            Assert.That(Sea1Dolphin.ArcHeight(1.1f,1.34f),Is.LessThan(-1.4f));
        }

        [Test]
        public void Sea1_HasThreeLowPolyBirdKindsVerifiedPerchesAndOneDolphin_NoShoalOrCollider()
        {
            Scene scene=SceneManager.GetSceneByPath(Sea1Builder.ScenePath);
            bool wasLoaded=scene.isLoaded;
            if(!wasLoaded) scene=EditorSceneManager.OpenScene(Sea1Builder.ScenePath,OpenSceneMode.Additive);
            try
            {
                var life=Sea1Builder.InScene<Sea1Wildlife>(scene);
                Assert.IsNotNull(life);
                Assert.IsEmpty(life.GetComponentsInChildren<Collider>(true));
                Assert.IsEmpty(life.GetComponentsInChildren<Rigidbody>(true));
                Assert.IsEmpty(life.GetComponentsInChildren<AudioSource>(true));
                var serialize=new SerializedObject(life);
                Assert.That(serialize.FindProperty("flightKeepouts").arraySize,Is.GreaterThanOrEqualTo(4));
                Assert.AreEqual(0,serialize.FindProperty("captureSeed").intValue,"normal visits are not replay seeds");
                var plumage=(Material)serialize.FindProperty("gullMaterial").objectReferenceValue;
                Assert.AreEqual(0f,plumage.GetFloat("_CoastalMoon"),"the gull must use the golden dawn light, not the archived moon plumage");
                var mesh=(Mesh)serialize.FindProperty("gullMesh").objectReferenceValue;
                Assert.That(mesh.triangles.Length/3*Sea1Wildlife.MaxBirds,Is.LessThanOrEqualTo(3625));
                Assert.That(mesh.colors.Length,Is.EqualTo(mesh.vertexCount));
                var tern=(Mesh)serialize.FindProperty("ternMesh").objectReferenceValue;
                var cormorant=(Mesh)serialize.FindProperty("cormorantMesh").objectReferenceValue;
                var folded=(Mesh)serialize.FindProperty("perchedGullMesh").objectReferenceValue;
                Assert.IsNotNull(tern);
                Assert.IsNotNull(cormorant);
                Assert.IsNotNull(folded);
                Assert.That(tern.bounds.size.x,Is.InRange(1.05f,1.20f));
                Assert.That(cormorant.bounds.size.z,Is.GreaterThan(1.20f),"different long-necked silhouette");
                Assert.That(folded.bounds.min.y,Is.InRange(-.005f,.01f),"feet have a true ground plane");
                Assert.That(folded.bounds.size.x,Is.LessThan(.31f));
                Assert.That(serialize.FindProperty("perches").arraySize,Is.GreaterThanOrEqualTo(2));
                Assert.IsNotNull(serialize.FindProperty("window").objectReferenceValue);
                var leap=Sea1Builder.InScene<Sea1Dolphin>(scene);
                Assert.IsNotNull(leap);
                Assert.AreEqual(1,life.GetComponentsInChildren<Sea1Dolphin>(true).Length);
                Assert.IsNull(serialize.FindProperty("fishPatches"));
                var lr=new SerializedObject(leap);
                var dolphin=(MeshRenderer)lr.FindProperty("animal").objectReferenceValue;
                Assert.IsFalse(dolphin.enabled,"No dolphin is visible until an eligible deep-water event");
                Assert.That(dolphin.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3,Is.LessThan(1500));
                Assert.IsNotNull(lr.FindProperty("ripples").objectReferenceValue);
                Assert.IsNotNull(lr.FindProperty("water").objectReferenceValue);
                Assert.IsEmpty(life.GetComponentsInChildren<Collider>(true));
            }
            finally
            {
                if(!wasLoaded && scene.isLoaded)EditorSceneManager.CloseScene(scene,true);
            }
        }
    }
}
