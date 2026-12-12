using MyVrGame.Controls;
using UnityEngine;

namespace MyVrGame.Puzzle
{
    /// <summary>
    /// Lets both hands take the scene's <see cref="Grabbable"/>s: hold the object's button (Grip or Trigger, 02-gameplay.md
    /// controls table) near its grab point to take the nearest one, release to let go. Reach is measured from the palm
    /// point (<see cref="GrabReach"/>, 15 cm); the object a free hand would take is highlighted, with a light tick when it
    /// becomes that object (user 2026-12-12). Reads the hands only through
    /// <see cref="InputGateway"/> (via its anchor), so scripted tests drive it with <c>InputGateway.SimulateHand</c>.
    /// Grab haptic 0.2 / 20 ms (feedback matrix). A held loose object stops at the <c>surfaces</c> layers (tables, walls) and
    /// glides back to its place when let go (<see cref="Grabbable"/>, user 2026-12-12). 0 allocations per frame.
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
        [Tooltip("Layers a held loose object stops at instead of passing through (the hand surface layer: tables, walls).")]
        [SerializeField] private LayerMask surfaces;

        private readonly Grabbable[] held = new Grabbable[2];
        private readonly bool[] gripDown = new bool[2];
        private readonly bool[] triggerDown = new bool[2];
        private readonly Grabbable[] hovered = new Grabbable[2];

        /// <summary>Object held by <paramref name="hand"/>, or null.</summary>
        public Grabbable Held(Hand hand) => held[(int)hand];

        private void OnDisable()
        {
            for (int i = 0; i < 2; i++)
            {
                SetHover(i, null);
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
            Vector3 palm = GrabReach.PalmPoint(pose, tuning != null ? tuning.palmOffset : Vector3.zero);

            Grabbable current = held[i];
            if (current != null)
            {
                bool stillDown = GrabReach.StillHeld(current.Button, gripDown[i], triggerDown[i]);
                if (!stillDown || !current.CanGrab || !current.IsHeld)
                {
                    current.EndGrab();
                    held[i] = null;
                    return;
                }
                current.Follow(pose, surfaces.value);
                SetHover(i, null);
                return;
            }
            SetHover(i, state.Tracked ? Nearest(palm, null) : null);
            if (gripDown[i] && !gripWas)
            {
                TryGrab(hand, GrabButton.Grip, pose, palm);
            }
            if (held[i] == null && triggerDown[i] && !triggerWas)
            {
                TryGrab(hand, GrabButton.Trigger, pose, palm);
            }
            if (held[i] != null)
            {
                SetHover(i, null);
            }
        }

        /// <summary>
        /// The grabbable nearest the palm within the grab radius that can be taken now (any button when
        /// <paramref name="button"/> is null), or null.
        /// </summary>
        private Grabbable Nearest(Vector3 palm, GrabButton? button)
        {
            float radius = tuning != null ? tuning.grabRadius : 0.15f;
            float radiusSq = radius * radius;
            float best = float.MaxValue;
            float bestCentre = float.MaxValue;
            Grabbable pick = null;
            for (int g = 0; g < grabbables.Length; g++)
            {
                Grabbable c = grabbables[g];
                if (c == null || !c.CanGrab || c.IsHeld || !c.isActiveAndEnabled || (button.HasValue && !GrabReach.Accepts(c.Button, button.Value)))
                {
                    continue;
                }
                float d = c.ReachDistanceSq(palm);
                if (d > radiusSq)
                {
                    continue;
                }
                float centre = (c.GrabPoint - palm).sqrMagnitude;
                if (GrabReach.Better(d, centre, best, bestCentre))
                {
                    best = d;
                    bestCentre = centre;
                    pick = c;
                }
            }
            return pick;
        }

        /// <summary>Move hand <paramref name="i"/>'s highlight to <paramref name="next"/> (tick when it changes to an object).</summary>
        private void SetHover(int i, Grabbable next)
        {
            Grabbable before = hovered[i];
            if (before == next)
            {
                return;
            }
            hovered[i] = next;
            if (before != null && hovered[1 - i] != before)
            {
                before.SetHighlight(false);
            }
            if (next == null)
            {
                return;
            }
            next.SetHighlight(true);
            if (hapticRequested != null && tuning != null)
            {
                hapticRequested.Raise(new HapticRequest((Hand)i, tuning.grabHoverHaptic.x, tuning.grabHoverHaptic.y));
            }
        }

        private void TryGrab(Hand hand, GrabButton button, Pose pose, Vector3 palm)
        {
            Grabbable pick = Nearest(palm, button);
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
