using MyVrGame.Controls;
using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Controls.Tests
{
    /// <summary>
    /// Test seam of the gateway (<c>SimulateHand</c> / <c>StopSimulation</c>): a scripted hand ends when the
    /// simulation stops. 02-gameplay.md "Rowing": an untracked hand lets its oar rest — physics that steps before the
    /// next controller read must not keep following the last scripted pose.
    /// </summary>
    public sealed class InputGatewaySimulationTests
    {
        private GameObject go;

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(go);
        }

        [Test]
        public void StopSimulation_ScriptedHandReadsUntrackedAtOnce_OtherHandUntouched()
        {
            go = new GameObject("Gateway");
            InputGateway gateway = go.AddComponent<InputGateway>();
            gateway.SimulateHand(Hand.Right, new Vector3(0.2f, 1f, 0.3f), Quaternion.identity, 1f);
            Assert.IsTrue(gateway.GetHand(Hand.Right).Tracked, "setup: scripted hand is tracked");
            Assert.IsTrue(gateway.GetHand(Hand.Right).GripHeld, "setup: scripted grip is held");

            gateway.StopSimulation();

            Assert.IsFalse(gateway.GetHand(Hand.Right).Tracked, "no stale scripted pose before the next controller read");
            Assert.IsFalse(gateway.GetHand(Hand.Right).GripHeld);
            Assert.IsFalse(gateway.GetHand(Hand.Left).Tracked, "a hand that was never scripted stays as it was");
        }

        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator SimulateButtons_StickAndPrimarySurviveTheControllerRead_StopClears()
        {
            // 02-gameplay.md 4b: left stick walks, A steps; scripted runs press them through this seam.
            go = new GameObject("Gateway");
            InputGateway gateway = go.AddComponent<InputGateway>();
            gateway.SimulateButtons(Hand.Left, new Vector2(0f, 1f), false);
            gateway.SimulateButtons(Hand.Right, Vector2.zero, true);
            yield return null; // LateUpdate reads the (absent) controllers; the scripted values must stay
            Assert.AreEqual(new Vector2(0f, 1f), gateway.GetHand(Hand.Left).Stick);
            Assert.IsTrue(gateway.GetHand(Hand.Right).Primary);

            gateway.StopSimulation();

            Assert.AreEqual(Vector2.zero, gateway.GetHand(Hand.Left).Stick);
            Assert.IsFalse(gateway.GetHand(Hand.Right).Primary);
        }
    }
}
