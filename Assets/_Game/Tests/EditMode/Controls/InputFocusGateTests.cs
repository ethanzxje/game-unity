using MyVrGame.Controls;
using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Controls.Tests
{
    // Store rule / 08-architecture.md Core "pause on focus loss": without input focus the hands read untracked,
    // buttons and haptics are ignored.
    public sealed class InputFocusGateTests
    {
        private static HandState Gripping()
        {
            return new HandState { Position = Vector3.one, Grip = 0.9f, Trigger = 0.5f, GripHeld = true, Tracked = true };
        }

        [Test]
        public void Apply_WithFocus_LeavesHandUnchanged()
        {
            var gate = new InputFocusGate();
            HandState h = Gripping();
            gate.Apply(ref h);
            Assert.IsTrue(h.Tracked);
            Assert.AreEqual(0.9f, h.Grip, 1e-6f);
            Assert.IsTrue(gate.AcceptsInput);
        }

        [Test]
        public void Apply_FocusLost_HandUntrackedNoGrip()
        {
            var gate = new InputFocusGate { HasFocus = false };
            HandState h = Gripping();
            gate.Apply(ref h);
            Assert.IsFalse(h.Tracked);
            Assert.AreEqual(0f, h.Grip, 1e-6f);
            Assert.AreEqual(0f, h.Trigger, 1e-6f);
            Assert.IsFalse(h.GripHeld);
            Assert.IsFalse(gate.AcceptsInput, "menu button and haptics ignored");
        }

        [Test]
        public void Apply_FocusLost_FaceButtonsReleased()
        {
            var gate = new InputFocusGate { HasFocus = false };
            HandState h = Gripping();
            h.Primary = true;
            h.Secondary = true;
            gate.Apply(ref h);
            Assert.IsFalse(h.Primary, "the radio (hold A) must not keep recording while the system menu has focus");
            Assert.IsFalse(h.Secondary, "B (menu Back) must not fire while the system menu has focus");
        }
    }
}
