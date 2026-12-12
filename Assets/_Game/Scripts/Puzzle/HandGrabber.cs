using MyVrGame.Controls;
using UnityEngine;

namespace MyVrGame.Puzzle
{
    /// <summary>
    /// Lets both hands take the scene's <see cref="Grabbable"/>s: hold the object's button (Grip or Trigger, 02-gameplay.md
    /// controls table) near its grab point to take the nearest one, release to let go. Reads the hands only through
    /// <see cref="InputGateway"/> (via its anchor), so scripted tests drive it with <c>InputGateway.SimulateHand</c>.
    /// Grab haptic 0.2 / 20 ms (feedback matrix). 0 allocations per frame.
    /// </summary>
    public sealed class HandGrabber : MonoBehaviour
    {
        [SerializeField] private InputGatewayAnchor gatewayAnchor;
        [SerializeField] private HapticRequestEventChannel hapticRequested;
        [SerializeField] private PuzzleTuning tuning;
        [SerializeField] private Grabbable[] grabbables = new Grabbable[0];
        [Tooltip("Analog value above which grip / trigger counts as pressed.")]
        [SerializeField] private float pressThreshold = 0.55f;
        [Tooltip("Pressed value must fall below this to release (hysteresis).")]
        [SerializeField] private float releaseThreshold = 0.35f;

        private readonly Grabbable[] held = new Grabbable[2];
        private readonly bool[] gripDown = new bool[2];
        private readonly bool[] triggerDown = new bool[2];

        /// <summary>Object held by <paramref name="hand"/>, or null.</summary>
        public Grabbable Held(Hand hand) => held[(int)hand];

        private void OnDisable()
        {
            for (int i = 0; i < 2; i++)
            {
                if (held[i] != null)
                {
                    held[i].EndGrab();
                    held[i] = null;
                }
            }
        }

        private void Update()
        {
            InputGateway gateway = gatewayAnchor != null ? gatewayAnchor.Gateway : null;
            if (gateway == null)
            {
                return;
            }
            UpdateHand(Hand.Left, gateway.GetHand(Hand.Left));
            UpdateHand(Hand.Right, gateway.GetHand(Hand.Right));
        }

        private void UpdateHand(Hand hand, HandState state)
        {
            int i = (int)hand;
            bool gripWas = gripDown[i];
            bool triggerWas = triggerDown[i];
            gripDown[i] = state.Tracked && (gripWas ? state.Grip > releaseThreshold : state.Grip >= pressThreshold);
            triggerDown[i] = state.Tracked && (triggerWas ? state.Trigger > releaseThreshold : state.Trigger >= pressThreshold);
            var pose = new Pose(state.Position, state.Rotation);

            Grabbable current = held[i];
            if (current != null)
            {
                bool stillDown = current.Button == GrabButton.Grip ? gripDown[i] : triggerDown[i];
                if (!stillDown || !current.CanGrab || !current.IsHeld)
                {
                    current.EndGrab();
                    held[i] = null;
                    return;
                }
                current.Follow(pose);
                return;
            }
            if (gripDown[i] && !gripWas)
            {
                TryGrab(hand, GrabButton.Grip, pose);
            }
            if (held[i] == null && triggerDown[i] && !triggerWas)
            {
                TryGrab(hand, GrabButton.Trigger, pose);
            }
        }

        private void TryGrab(Hand hand, GrabButton button, Pose pose)
        {
            float radius = tuning != null ? tuning.grabRadius : 0.12f;
            float best = radius * radius;
            Grabbable pick = null;
            for (int g = 0; g < grabbables.Length; g++)
            {
                Grabbable c = grabbables[g];
                if (c == null || !c.CanGrab || c.IsHeld || c.Button != button || !c.isActiveAndEnabled)
                {
                    continue;
                }
                float d = (c.GrabPoint - pose.position).sqrMagnitude;
                if (d <= best)
                {
                    best = d;
                    pick = c;
                }
            }
            if (pick == null)
            {
                return;
            }
            held[(int)hand] = pick;
            pick.BeginGrab(hand, pose);
            if (hapticRequested != null && tuning != null)
            {
                hapticRequested.Raise(new HapticRequest(hand, tuning.grabHaptic.x, tuning.grabHaptic.y));
            }
        }
    }
}
