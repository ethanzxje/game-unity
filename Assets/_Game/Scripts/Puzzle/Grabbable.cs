using System;
using MyVrGame.Controls;
using UnityEngine;

namespace MyVrGame.Puzzle
{
    /// <summary>
    /// An object the player can take with one hand (<see cref="HandGrabber"/> drives it). Kinematic: it follows the hand
    /// per <see cref="GrabMode"/> and stays where it is released ("release to keep the angle", 02-gameplay.md §5).
    /// Props read its state (held, slide offset, twist) and may switch <see cref="CanGrab"/> off.
    /// </summary>
    public sealed class Grabbable : MonoBehaviour
    {
        [SerializeField] private GrabMode mode = GrabMode.Free;
        [SerializeField] private GrabButton button = GrabButton.Grip;
        [Tooltip("Point the hand must be near to grab (default: this transform).")]
        [SerializeField] private Transform grabPoint;
        [Tooltip("Slide mode: travel along local +Z, m.")]
        [SerializeField] private float slideTravel = 0.06f;
        [SerializeField] private bool canGrab = true;

        private Pose home;
        private Vector3 slideZero;
        private Pose handAtGrab;
        private Pose objectInHand;
        private Quaternion objectAtGrab;
        private float offsetAtGrab;
        private float twistAtLastFollow;

        /// <summary>Grabbed by a hand (hand, this).</summary>
        public event Action<Hand, Grabbable> Grabbed;

        /// <summary>Released by a hand.</summary>
        public event Action<Hand, Grabbable> Released;

        public GrabMode Mode => mode;
        public GrabButton Button => button;
        public Vector3 GrabPoint => grabPoint != null ? grabPoint.position : transform.position;
        public bool IsHeld { get; private set; }
        public Hand Holder { get; private set; }

        /// <summary>Slide mode: current offset along local +Z from the closed position, m.</summary>
        public float SlideOffset { get; private set; }

        /// <summary>Twist mode: degrees turned since the last <see cref="ConsumeTwist"/>.</summary>
        public float PendingTwist { get; private set; }

        public bool CanGrab
        {
            get => canGrab;
            set
            {
                canGrab = value;
                if (!value && IsHeld)
                {
                    EndGrab();
                }
            }
        }

        private void Awake()
        {
            home = new Pose(transform.position, transform.rotation);
            slideZero = transform.localPosition;
        }

        /// <summary>Remember where the object returns to (the builder's place, or after a ring locks).</summary>
        public void SetHome(Pose pose)
        {
            home = pose;
        }

        /// <summary>Put the object back at its place (02-gameplay.md §5: out of reach → back after 3 s).</summary>
        public void ReturnHome()
        {
            if (IsHeld)
            {
                EndGrab();
            }
            transform.SetPositionAndRotation(home.position, home.rotation);
        }

        /// <summary>Called by <see cref="HandGrabber"/> when a hand takes the object.</summary>
        public void BeginGrab(Hand hand, Pose handPose)
        {
            IsHeld = true;
            Holder = hand;
            handAtGrab = handPose;
            Quaternion inv = Quaternion.Inverse(handPose.rotation);
            objectInHand = new Pose(inv * (transform.position - handPose.position), inv * transform.rotation);
            objectAtGrab = transform.rotation;
            offsetAtGrab = SlideOffset;
            twistAtLastFollow = 0f;
            Grabbed?.Invoke(hand, this);
        }

        /// <summary>Called by <see cref="HandGrabber"/> every frame while held.</summary>
        public void Follow(Pose handPose)
        {
            switch (mode)
            {
                case GrabMode.Free:
                    Pose p = GrabFollow.Free(handPose, objectInHand);
                    transform.SetPositionAndRotation(p.position, p.rotation);
                    break;
                case GrabMode.Swivel:
                    transform.rotation = GrabFollow.Swivel(handAtGrab.rotation, handPose.rotation, objectAtGrab);
                    break;
                case GrabMode.Yaw:
                    float yaw = GrabFollow.YawDelta(transform.position, handAtGrab.position, handPose.position);
                    transform.rotation = Quaternion.AngleAxis(yaw, Vector3.up) * objectAtGrab;
                    break;
                case GrabMode.Slide:
                    Vector3 axis = transform.parent != null ? transform.parent.rotation * Vector3.forward : Vector3.forward;
                    SetSlideOffset(GrabFollow.Slide(axis, handAtGrab.position, handPose.position, offsetAtGrab, slideTravel));
                    break;
                case GrabMode.Twist:
                    float twist = GrabFollow.Twist(handAtGrab.rotation, handPose.rotation, transform.rotation * Vector3.forward);
                    float step = Mathf.DeltaAngle(twistAtLastFollow, twist);
                    twistAtLastFollow = twist;
                    Twist(step);
                    break;
            }
        }

        private void OnDisable()
        {
            // A hidden or destroyed object is let go, so the grabber stops driving it.
            EndGrab();
        }

        /// <summary>Called by <see cref="HandGrabber"/> (or <see cref="CanGrab"/> = false) when the hand lets go.</summary>
        public void EndGrab()
        {
            if (!IsHeld)
            {
                return;
            }
            IsHeld = false;
            Released?.Invoke(Holder, this);
        }

        /// <summary>Slide mode: set the offset (also the test seam), clamped to 0..travel.</summary>
        public void SetSlideOffset(float offset)
        {
            SlideOffset = Mathf.Clamp(offset, 0f, slideTravel);
            transform.localPosition = slideZero + Vector3.forward * SlideOffset;
        }

        /// <summary>Twist mode: turn the object about its local +Z (also the test seam).</summary>
        public void Twist(float degrees)
        {
            transform.localRotation *= Quaternion.AngleAxis(degrees, Vector3.forward);
            PendingTwist += degrees;
        }

        /// <summary>Read and clear the twist since the last call.</summary>
        public float ConsumeTwist()
        {
            float t = PendingTwist;
            PendingTwist = 0f;
            return t;
        }
    }
}
