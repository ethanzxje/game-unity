using System;
using System.Reflection;
using MyVrGame.Core;
using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Water.Tests
{
    // One physical dolphin at a time; seeded routes can now have distinct openings, middle and late breaches.
    public sealed class Sea1DolphinOnceTests
    {
        private GameObject root;
        private Transform boat;
        private Camera eye;
        private CoastalWildlifeWindow window;
        private Sea1Dolphin dolphin;
        private MeshRenderer model;
        private System.Action<float> advance;

        [SetUp]
        public void SetUp()
        {
            root=new GameObject("Distant wildlife test");
            root.SetActive(false);
            boat=new GameObject("Bow").transform;
            boat.SetParent(root.transform,false);
            eye=new GameObject("Head").AddComponent<Camera>();
            eye.transform.SetParent(boat,false);
            eye.transform.localPosition=Vector3.up*1.58f;
            eye.fieldOfView=66;eye.aspect=1.53f;eye.tag="MainCamera";
            model=new GameObject("Dolphin").AddComponent<MeshRenderer>();
            model.transform.SetParent(root.transform,false);
            var water=root.AddComponent<WaterSource>();
            window=root.AddComponent<CoastalWildlifeWindow>();
            window.Configure(boat,Vector3.zero,Vector3.forward);
            dolphin=root.AddComponent<Sea1Dolphin>();
            Assign(dolphin,"window",window); Assign(dolphin,"water",water); Assign(dolphin,"animal",model);
            Assign(window,"eye",eye);
            root.SetActive(true);
            advance=(System.Action<float>)typeof(Sea1Dolphin).GetMethod("Advance",BindingFlags.Instance|BindingFlags.NonPublic)
                .CreateDelegate(typeof(System.Action<float>),dolphin);
        }

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(root);

        [Test]
        public void SeededChoices_UseBothSides_AreFarAndActuallyInsideTheHeadView()
        {
            var pick=(Func<CoastalView,bool>)typeof(Sea1Dolphin).GetMethod("Plan",BindingFlags.Instance|BindingFlags.NonPublic)
                .CreateDelegate(typeof(Func<CoastalView,bool>),dolphin);
            var view=new CoastalView(eye,boat.position,boat.forward);
            int mask=0;
            for(int seed=11;seed<70;seed+=3)
            {
                dolphin.ResetVisit(seed);
                Assert.IsFalse(model.enabled);
                Assert.That(dolphin.BeginsAt,Is.InRange(10.5f,17.8f));
                Assert.IsTrue(pick(view));
                mask|=dolphin.Side<0?1:2;
                Assert.IsTrue(view.InFrontAndVisible(dolphin.Centre,Sea1Dolphin.MinDistance,Sea1Dolphin.MaxDistance));
                Assert.AreEqual(dolphin.Centre.x<0?-1:1,dolphin.Side);
            }
            Assert.AreEqual(3,mask);
            eye.transform.localRotation=Quaternion.Euler(0,180f,0);
            Assert.IsFalse(pick(view),"never surface behind the player or deliberately offscreen");
        }

        [Test]
        public void MovingBow_AllowsThreeSeparatedBreaches_NoReplaysOrPhysicalContact()
        {
            dolphin.ResetVisit(73711);
            Ride(19f);
            Assert.AreEqual(1,dolphin.JumpCount);
            Assert.AreEqual(2,dolphin.SplashCount);
            Assert.IsFalse(dolphin.Jumping);
            Assign(window,"reservedUntil",0f);
            Ride(61f);
            Assert.AreEqual(1,dolphin.JumpCount,"quiet stationary opening is not a farmable repeat");
            boat.position=Vector3.forward*43f;
            Ride(10f);
            Assert.AreEqual(2,dolphin.JumpCount);
            Assert.AreEqual(4,dolphin.SplashCount);
            Assert.Greater(dolphin.Centre.z,66f);
            Assign(window,"reservedUntil",0f);
            boat.position=Vector3.forward*76f;
            Ride(49f);
            Assert.AreEqual(3,dolphin.JumpCount);
            Assert.AreEqual(6,dolphin.SplashCount);
            Assert.IsFalse(dolphin.Jumping);
            Assert.IsFalse(model.enabled);
            Assert.IsEmpty(root.GetComponentsInChildren<Collider>());
        }

        private void Ride(float seconds)
        {
            int ticks=Mathf.CeilToInt(60f*seconds);
            for(int i=0;i<ticks;i++)advance(1f/60f);
        }

        private static void Assign(object value,string field,object data)
            => value.GetType().GetField(field,BindingFlags.NonPublic|BindingFlags.Instance).SetValue(value,data);
    }
}
