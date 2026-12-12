using UnityEngine;

namespace MyVrGame.Controls
{
    /// <summary>
    /// Plain C# focus gate: while the app has no input focus (system menu, headset off) the hands read as untracked
    /// with no grip, the menu button is ignored and no haptics are accepted (store rule; 07-comfort.md "pause").
    /// </summary>
    public sealed class InputFocusGate
    {
        /// <summary>True while the app has input focus.</summary>
        public bool HasFocus { get; set; } = true;

        /// <summary>Mask <paramref name="hand"/> when focus is lost.</summary>
        public void Apply(ref HandState hand)
        {
            if (HasFocus)
            {
                return;
            }
            hand.Tracked = false;
            hand.Grip = 0f;
            hand.Trigger = 0f;
            hand.PrimaryButton = false;
            hand.GripHeld = false;
            hand.Stick = Vector2.zero;
            hand.Primary = false;
        }

        /// <summary>True when buttons (menu) and haptic requests may pass.</summary>
        public bool AcceptsInput => HasFocus;
    }
}
