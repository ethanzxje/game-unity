using System.Collections;
using MyVrGame.Controls;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR;

namespace MyVrGame.Controls.Tests
{
    /// <summary>
    /// Play mode without an XR device (Linux Editor, CI): the gateway must not call into the OVR native plugin every
    /// frame (it may be missing: DllNotFoundException per frame), hands read untracked, simulated hands still work.
    /// </summary>
    public sealed class InputGatewayNoXrTests
    {
        private GameObject go;

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(go);
        }

        [UnityTest]
        public IEnumerator NoXrDevice_HandsUntracked_NoErrors_SimulationStillWorks()
        {
            Assume.That(!XRSettings.isDeviceActive, "only meaningful without an XR device");
            go = new GameObject("Gateway");
            var anchor = new GameObject("LeftAnchor").transform;
            anchor.SetParent(go.transform);
            InputGateway gateway = go.AddComponent<InputGateway>();

            for (int i = 0; i < 5; i++)
            {
                yield return null; // LogAssert fails the test on any error/exception logged meanwhile
            }

            Assert.IsFalse(gateway.GetHand(Hand.Left).Tracked);
            Assert.AreEqual(0f, gateway.GetHand(Hand.Right).Grip);

            gateway.SimulateHand(Hand.Right, new Vector3(0.2f, 1f, 0.3f), Quaternion.identity, 1f);
            yield return null;
            HandState right = gateway.GetHand(Hand.Right);
            Assert.IsTrue(right.Tracked);
            Assert.IsTrue(right.GripHeld);
        }
    }
}
