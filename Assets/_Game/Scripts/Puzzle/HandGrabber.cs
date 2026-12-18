using MyVrGame.Controls;
using UnityEngine;

namespace MyVrGame.Puzzle
{
    /// <summary>
    /// Lets both hands take the scene's <see cref="Grabbable"/>s: hold the object's button (Grip or Trigger, 02-gameplay.md
    /// controls table) near its grab point to take the nearest one, release to let go. Reach is measured from the palm
    /// point (<see cref="GrabReach"/>, 15 cm by default, 18 cm for the book and box). The next object is highlighted with a light tick when it
    /// becomes that object (user 2026-12-12). Reads the hands only through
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
        private readonly Grabbable[] hovered = new Grabbable[2];
        private readonly Vector3[] localContact = new Vector3[2];
        private readonly float[] gripBuffer = new float[2];
        private readonly bool[] pinned = new bool[2];
        private readonly bool[] seekingKey = new bool[2];
        private InputGateway lastGateway;

        /// <summary>Object held by <paramref name="hand"/>, or null.</summary>
        public Grabbable Held(Hand hand) => held[(int)hand];

        private void OnDisable()
        {
            if (lastGateway != null) lastGateway.PuzzleHands = false;
            for (int i = 0; i < 2; i++)
            {
                gripBuffer[i] = 0f;
                seekingKey[i] = false;
                SetHover(i, null);
                if (held[i] != null)
                {
                    held[i].EndGrab();
                    held[i] = null;
                }
                Unpin(i);
            }
        }

        /// <summary>Stop drawing hand <paramref name="i"/> on a rim.</summary>
        private void Unpin(int i)
        {
            if (pinned[i] && lastGateway != null)
            {
                lastGateway.ClearVisualAttach((Hand)i);
            }
            pinned[i] = false;
        }

        private void Update()
        {
            InputGateway gateway = gatewayAnchor != null ? gatewayAnchor.Gateway : null;
            if (lastGateway != gateway)
            {
                if (lastGateway != null) lastGateway.PuzzleHands = false;
                Unpin(0);
                Unpin(1);
                lastGateway = gateway;
            }
            if (gateway == null) return;
            gateway.PuzzleHands = true;
            // Move the sleeve before the tray or match even when the right hand holds the box.
            Hand first = held[1] != null && held[1].Button == GrabButton.Grip ? Hand.Right : Hand.Left;
            Hand second = first == Hand.Left ? Hand.Right : Hand.Left;
            UpdateHand(first, gateway.GetHand(first));
            UpdateHand(second, gateway.GetHand(second));
        }

        // Sample after the puzzle has turned the mirror and before the wrist visuals are posed.
        private void LateUpdate()
        {
            if (lastGateway == null || Time.timeScale == 0f) return;
            for (int i = 0; i < held.Length; i++)
            {
                Grabbable current = held[i];
                if (current == null) continue;
                if (!current.IsHeld)
                {
                    Unpin(i);
                    continue;
                }
                if (current.Mode == GrabMode.Twist)
                {
                    pinned[i] = true;
                    // The flat part of the key lies 28–40 mm out from the shaft pivot.
                    Transform key = current.transform;
                    lastGateway.SetVisualAttach((Hand)i, key.TransformPoint(Vector3.forward * .034f),
                        Quaternion.LookRotation(-key.forward, key.up));
                    continue;
                }
                if (!current.IsOpticalGrip) continue;
                pinned[i] = true;
                lastGateway.SetVisualAttach((Hand)i, current.transform.TransformPoint(localContact[i]));
            }
        }

        private void UpdateHand(Hand hand, HandState state)
        {
            int i = (int)hand;
            bool gripWas = gripDown[i];
            bool triggerWas = triggerDown[i];
            // A lost pose releases the prop, but cannot turn a held button into a fresh press on recovery.
            gripDown[i] = gripWas ? !state.Tracked || state.Grip > releaseThreshold : state.Grip >= pressThreshold;
            triggerDown[i] = triggerWas ? !state.Tracked || state.Trigger > releaseThreshold : state.Trigger >= pressThreshold;
            bool available = state.Tracked && Time.timeScale > 0f && held[i] == null;
            gripBuffer[i] = BufferPress(available && gripDown[i], gripWas, gripBuffer[i]);
            // The key accepts a continuous squeeze started with a free, tracked hand.
            bool freshSqueeze = (triggerDown[i] && !triggerWas) || (gripDown[i] && !gripWas);
            seekingKey[i] = available && (triggerDown[i] || gripDown[i]) && (freshSqueeze || seekingKey[i]);
            // Consume button edges used by the pause menu without moving props or taking new ones.
            if (Time.timeScale == 0f)
            {
                SetHover(i, null);
                Unpin(i);
                return;
            }
            var pose = new Pose(state.Position, state.Rotation);
            Vector3 palm = GrabReach.PalmPoint(pose, tuning != null ? tuning.palmOffset : Vector3.zero);

            Grabbable current = held[i];
            if (current != null)
            {
                bool stillDown = GrabReach.StillHeld(current.Button, gripDown[i], triggerDown[i]);
                bool pulledAway = current.Mode == GrabMode.Twist && (palm - current.GrabPoint).sqrMagnitude > 0.38f * 0.38f;
                if (!state.Tracked || !stillDown || !current.CanGrab || !current.IsHeld || pulledAway)
                {
                    current.EndGrab();
                    held[i] = null;
                    Unpin(i);
                    return;
                }
                // Both hands can move between physics ticks. A match must see the box at its latest pose.
                Grabbable other = held[1 - i];
                if (current.UsesHeldSweep && other != null && other.UsesHeldSweep)
                {
                    Physics.SyncTransforms();
                }
                current.Follow(pose);
                SetHover(i, null);
                return;
            }
            Grabbable candidate = state.Tracked ? Nearest(palm, null) : null;
            SetHover(i, candidate);
            if (candidate != null && candidate.HeldAtRim)
            {
                pinned[i] = true;
                lastGateway.SetVisualAttach(hand, candidate.transform.TransformPoint(candidate.RimContactLocal(palm)));
            }
            else
            {
                Unpin(i);
            }
            if (candidate == null) return;
            bool buffered = gripBuffer[i] > 0f && candidate.IsOpticalGrip;
            if (seekingKey[i] && candidate.Mode == GrabMode.Twist)
            {
                TryGrab(hand, candidate, pose, palm);
            }
            else if (gripDown[i] && (!gripWas || buffered))
            {
                TryGrab(hand, Nearest(palm, GrabButton.Grip), pose, palm);
            }
            if (held[i] == null && triggerDown[i] && !triggerWas)
            {
                TryGrab(hand, Nearest(palm, GrabButton.Trigger), pose, palm);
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
                if (c.Mode == GrabMode.Twist)
                {
                    // Keep both buttons clear of the body behind the key.
                    Vector3 offset = palm - c.GrabPoint;
                    bool keySide = Vector3.Dot(offset, c.transform.forward) >= -0.055f;
                    if (keySide && offset.sqrMagnitude <= 0.27f * 0.27f)
                        return c;
                    continue;
                }
                float d = c.ReachDistanceSq(palm);
                float reach = radius + c.ExtraReach;
                if (d > reach * reach)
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

        private static float BufferPress(bool active, bool wasDown, float remaining)
        {
            if (!active) return 0f;
            return wasDown ? Mathf.Max(0f, remaining - Time.deltaTime) : 0.35f;
        }

        private void TryGrab(Hand hand, Grabbable pick, Pose pose, Vector3 palm)
        {
            if (pick == null)
            {
                return;
            }
            held[(int)hand] = pick;
            pick.BeginGrab(hand, pose);
            Unpin((int)hand);
            if (pick.IsOpticalGrip)
            {
                localContact[(int)hand] = pick.GripContactLocal(palm);
            }
            if (hapticRequested != null && tuning != null)
            {
                hapticRequested.Raise(new HapticRequest(hand, tuning.grabHaptic.x, tuning.grabHaptic.y));
            }
        }
    }
}
