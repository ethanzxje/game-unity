using System.Collections;
using System.Reflection;
using MyVrGame.Core.Events;
using MyVrGame.LampRoom;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MyVrGame.LampRoom.Tests
{
    public sealed class LampRoomDriversTests
    {
        private GameObject root;
        private BoolEventChannel beaconLit;

        private static void Set(object target, string field, object value)
        {
            FieldInfo f = target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(f, "missing field " + field);
            f.SetValue(target, value);
        }

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("LampRoom_Root");
            beaconLit = ScriptableObject.CreateInstance<BoolEventChannel>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(root);
            Object.Destroy(beaconLit);
        }

        [UnityTest]
        public IEnumerator Lens_TurnsAboutVertical_CrankFollows_StopsOnBeaconDark()
        {
            var lensGo = new GameObject("Lens_Pivot");
            lensGo.SetActive(false);
            lensGo.transform.SetParent(root.transform, false);
            var crankGo = new GameObject("Crank_Pivot");
            crankGo.transform.SetParent(root.transform, false);
            crankGo.transform.localPosition = new Vector3(0.5f, 0.6f, 0f);
            LampRoomLens lens = lensGo.AddComponent<LampRoomLens>();
            Set(lens, "crank", crankGo.transform);
            Set(lens, "beaconLit", beaconLit);
            Set(lens, "easeSeconds", 0f);
            lensGo.SetActive(true);

            for (int i = 0; i < 10; i++)
            {
                yield return null;
            }
            float angle = lens.Rotation.Angle;
            Assert.Greater(angle, 0f, "spins on start");
            Assert.AreEqual(angle, lensGo.transform.localEulerAngles.y, 0.01f);
            Assert.AreEqual(1f, (lensGo.transform.rotation * Vector3.up).y, 1e-5f, "vertical axis only");
            Assert.AreEqual(0.5f, crankGo.transform.localPosition.x, 1e-6f, "the crank turns in place");
            // Crank axis = radial line lens -> crank (+X): its own X stays on X.
            Assert.AreEqual(1f, Vector3.Dot(crankGo.transform.right, Vector3.right), 1e-4f);
            Assert.Greater(Quaternion.Angle(Quaternion.identity, crankGo.transform.localRotation), 0.01f);

            beaconLit.Raise(false);
            yield return null;
            float stopped = lens.Rotation.Angle;
            yield return null;
            yield return null;
            Assert.AreEqual(stopped, lens.Rotation.Angle, 1e-6f, "no ease: stopped at once");
        }

        [UnityTest]
        public IEnumerator Door_ToggleSwingsToOpenAngle_AboutVertical()
        {
            var doorGo = new GameObject("Door_Pivot");
            doorGo.SetActive(false);
            doorGo.transform.SetParent(root.transform, false);
            LampRoomDoor door = doorGo.AddComponent<LampRoomDoor>();
            Set(door, "degreesPerSecond", 0f); // instant, for a frame-rate-independent check
            doorGo.SetActive(true);
            door.Toggle();
            yield return null;
            Assert.AreEqual(-100f, door.Hinge.Angle, 1e-4f);
            Assert.AreEqual(0f, Mathf.DeltaAngle(-100f, doorGo.transform.localEulerAngles.y), 0.01f);
            door.Close();
            yield return null;
            Assert.AreEqual(0f, Quaternion.Angle(Quaternion.identity, doorGo.transform.localRotation), 0.01f);
        }

        [UnityTest]
        public IEnumerator BeaconLight_RampsOnChannel_DisabledWhenDark()
        {
            var lightGo = new GameObject("BeaconLight");
            lightGo.SetActive(false);
            lightGo.transform.SetParent(root.transform, false);
            Light light = lightGo.AddComponent<Light>();
            BeaconLight beacon = lightGo.AddComponent<BeaconLight>();
            Set(beacon, "beaconLit", beaconLit);
            Set(beacon, "startLit", false);
            lightGo.SetActive(true);
            yield return null;
            Assert.IsFalse(light.enabled, "dark light costs nothing");

            beaconLit.Raise(true);
            yield return null;
            yield return null;
            Assert.IsTrue(light.enabled);
            Assert.Less(beacon.Ramp.Level, 1f, "ramps, never pops on");
            Assert.AreEqual(2f * beacon.Ramp.Level, light.intensity, 1e-4f);
        }
    }
}
