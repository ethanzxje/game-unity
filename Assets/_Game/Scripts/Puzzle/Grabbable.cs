using System;
using MyVrGame.Controls;
using UnityEngine;

namespace MyVrGame.Puzzle
{
    /// <summary>
    /// An object the player can take with one hand (<see cref="HandGrabber"/> drives it). Kinematic: it follows the hand
    /// per <see cref="GrabMode"/>. Fixed parts (mirror, lens, tray, key) stay where they are released ("release to keep
    /// the angle", 02-gameplay.md §5); a loose object (<see cref="GrabMode.Free"/>) glides back to its place when let go
    /// (user 2026-12-12), unless a release handler keeps it (<see cref="KeepWhereReleased"/>: a panel taken by a gap).
    /// While held, a loose object stops at the hand surfaces (tables, walls: <see cref="HandGrabber"/>'s layer) instead
    /// of following the hand into them: its renderers' box is swept like the hand visual's palm sphere
    /// (<see cref="HandSurfaceMath"/>). Props read its state (held, slide offset, twist) and may switch
    /// <see cref="CanGrab"/> off.
    /// </summary>
    public sealed class Grabbable : MonoBehaviour, ISurfaceSweep
    {
        [SerializeField] private GrabMode mode = GrabMode.Free;
        [SerializeField] private GrabButton button = GrabButton.Grip;
        [Tooltip("Point the hand must be near to grab (default: this transform).")]
        [SerializeField] private Transform grabPoint;
        [Tooltip("Slide mode: travel along local +Z, m.")]
        [SerializeField] private float slideTravel = 0.06f;
        [SerializeField] private bool canGrab = true;
        [Tooltip("Free mode: glide back to the place when let go (02-gameplay.md controls, user 2026-12-12).")]
        [SerializeField] private bool returnOnRelease = true;
        [Tooltip("Free mode: duration of the glide back to the place, s.")]
        [SerializeField] private float returnSeconds = 0.35f;

        /// <summary>Box shrunk by this on every side before it is swept, m: an object resting on the table does not start inside it.</summary>
        public const float SweepMargin = 0.006f;

        /// <summary>Gap kept between the swept box and a surface, m.</summary>
        public const float SweepSkin = 0.002f;

        private Pose home;
        private Vector3 slideZero;
        private Pose handAtGrab;
        private Pose objectInHand;
        private Quaternion objectAtGrab;
        private float offsetAtGrab;
        private float twistAtLastFollow;
        private Renderer[] renderers;
        private Color[][] baseColors;
        private MaterialPropertyBlock block;
        private readonly ReleaseReturn glide = new ReleaseReturn();
        private Vector3 boxCentre;
        private Vector3 boxHalf;
        private bool hasBox;
        private Vector3 sweepHalf;
        private Quaternion sweepRotation;
        private int sweepMask;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        /// <summary>Highlight brightness: base colour × this while a hand would take the object (02-gameplay.md controls).</summary>
        public const float HighlightGain = 1.6f;

        /// <summary>True while the object shows the "Grip takes me" highlight.</summary>
        public bool Highlighted { get; private set; }

        /// <summary>Grabbed by a hand (hand, this).</summary>
        public event Action<Hand, Grabbable> Grabbed;

        /// <summary>Released by a hand.</summary>
        public event Action<Hand, Grabbable> Released;

        public GrabMode Mode => mode;
        public GrabButton Button => button;
        public Vector3 GrabPoint => grabPoint != null ? grabPoint.position : transform.position;
        public bool IsHeld { get; private set; }

        /// <summary>True while the object glides back to its place after being let go.</summary>
        public bool IsReturning => glide.Active;

        /// <summary>The place the object returns to.</summary>
        public Pose Home => home;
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
            renderers = GetComponentsInChildren<Renderer>(true);
            baseColors = new Color[renderers.Length][];
            for (int r = 0; r < renderers.Length; r++)
            {
                Material[] mats = renderers[r].sharedMaterials;
                baseColors[r] = new Color[mats.Length];
                for (int m = 0; m < mats.Length; m++)
                {
                    baseColors[r][m] = mats[m] != null && mats[m].HasProperty(BaseColorId) ? mats[m].GetColor(BaseColorId) : Color.white;
                }
            }
            block = new MaterialPropertyBlock();
            MeasureBox();
        }

        /// <summary>The visible renderers' box in this object's local frame (the shape swept while held).</summary>
        private void MeasureBox()
        {
            Vector3 min = Vector3.positiveInfinity;
            Vector3 max = Vector3.negativeInfinity;
            for (int r = 0; r < renderers.Length; r++)
            {
                Renderer rend = renderers[r];
                if (rend == null || !rend.enabled || !rend.gameObject.activeInHierarchy)
                {
                    continue; // sparks, ghosts and other hidden parts do not count
                }
                Bounds b = rend.localBounds;
                Matrix4x4 toLocal = transform.worldToLocalMatrix * rend.transform.localToWorldMatrix;
                for (int c = 0; c < 8; c++)
                {
                    Vector3 corner = b.center + Vector3.Scale(b.extents, new Vector3((c & 1) == 0 ? -1f : 1f, (c & 2) == 0 ? -1f : 1f, (c & 4) == 0 ? -1f : 1f));
                    Vector3 p = toLocal.MultiplyPoint3x4(corner);
                    min = Vector3.Min(min, p);
                    max = Vector3.Max(max, p);
                }
            }
            hasBox = min.x <= max.x;
            boxCentre = hasBox ? (min + max) * 0.5f : Vector3.zero;
            boxHalf = hasBox ? (max - min) * 0.5f : Vector3.zero;
        }

        private void Update()
        {
            if (!glide.Active)
            {
                return;
            }
            Pose p = glide.Step(Time.deltaTime);
            transform.SetPositionAndRotation(p.position, p.rotation);
        }

        /// <summary>
        /// Called by a <see cref="Released"/> handler that takes the object somewhere else (a panel captured by a gap):
        /// it does not glide back to its place.
        /// </summary>
        public void KeepWhereReleased()
        {
            glide.Cancel();
        }

        /// <summary>
        /// Squared distance from <paramref name="point"/> to the object: to its grab point when one is set (handles), else
        /// to the nearest point of its visible renderers' bounds (0 inside), so a palm touching any part of it is near.
        /// </summary>
        public float ReachDistanceSq(Vector3 point)
        {
            if (grabPoint != null || renderers == null)
            {
                return (GrabPoint - point).sqrMagnitude;
            }
            float best = float.MaxValue;
            for (int r = 0; r < renderers.Length; r++)
            {
                Renderer rend = renderers[r];
                if (rend == null || !rend.enabled || !rend.gameObject.activeInHierarchy)
                {
                    continue;
                }
                float d = rend.bounds.SqrDistance(point);
                if (d < best)
                {
                    best = d;
                }
            }
            return best < float.MaxValue ? best : (transform.position - point).sqrMagnitude;
        }

        /// <summary>
        /// Show or hide the highlight (brighter base colour through a property block, cleared again when off so the
        /// renderer batches normally). Called by <see cref="HandGrabber"/> when the object becomes / stops being the one
        /// a hand's Grip or Trigger would take.
        /// </summary>
        public void SetHighlight(bool on)
        {
            if (on == Highlighted || renderers == null)
            {
                return;
            }
            Highlighted = on;
            for (int r = 0; r < renderers.Length; r++)
            {
                Renderer rend = renderers[r];
                if (rend == null)
                {
                    continue;
                }
                if (!on)
                {
                    rend.SetPropertyBlock(null);
                    for (int m = 0; m < baseColors[r].Length; m++)
                    {
                        rend.SetPropertyBlock(null, m);
                    }
                    continue;
                }
                for (int m = 0; m < baseColors[r].Length; m++)
                {
                    Color c = baseColors[r][m];
                    block.Clear();
                    block.SetColor(BaseColorId, new Color(c.r * HighlightGain, c.g * HighlightGain, c.b * HighlightGain, c.a));
                    rend.SetPropertyBlock(block, m);
                }
            }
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
            glide.Cancel();
            transform.SetPositionAndRotation(home.position, home.rotation);
        }

        /// <summary>Called by <see cref="HandGrabber"/> when a hand takes the object.</summary>
        public void BeginGrab(Hand hand, Pose handPose)
        {
            glide.Cancel(); // caught on its way home: it stays in the hand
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
            Follow(handPose, 0);
        }

        /// <summary>
        /// Called by <see cref="HandGrabber"/> every frame while held; a loose object stops at colliders on
        /// <paramref name="surfaceMask"/> (0 = none) and slides along them.
        /// </summary>
        public void Follow(Pose handPose, int surfaceMask)
        {
            switch (mode)
            {
                case GrabMode.Free:
                    Pose p = GrabFollow.Free(handPose, objectInHand);
                    if (surfaceMask != 0 && hasBox)
                    {
                        p.position = StopAtSurfaces(p, surfaceMask);
                    }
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

        /// <summary>
        /// Where the object goes for the hand's <paramref name="target"/> pose: its box is swept from where it is now
        /// toward it and stops a skin short of the first surface, sliding along it (an object pressed onto the table
        /// stays on the table, one pushed through it never comes out below).
        /// </summary>
        private Vector3 StopAtSurfaces(Pose target, int surfaceMask)
        {
            Vector3 scale = transform.lossyScale;
            Vector3 half = Vector3.Scale(boxHalf, scale);
            half = new Vector3(Mathf.Abs(half.x), Mathf.Abs(half.y), Mathf.Abs(half.z));
            sweepHalf = Vector3.Max(half - Vector3.one * SweepMargin, Vector3.one * 0.002f);
            sweepRotation = target.rotation;
            sweepMask = surfaceMask;
            Vector3 centreNow = transform.position + transform.rotation * Vector3.Scale(boxCentre, scale);
            Vector3 centreOffset = target.rotation * Vector3.Scale(boxCentre, scale);
            Vector3 solved = HandSurfaceMath.Solve(centreNow, target.position + centreOffset, this, SweepSkin);
            return solved - centreOffset;
        }

        /// <inheritdoc/>
        bool ISurfaceSweep.Sweep(Vector3 origin, Vector3 direction, float distance, out float hitDistance, out Vector3 normal)
        {
            // Single-hit cast: nearest hit, colliders the box already overlaps are skipped (hence the margin).
            if (!Physics.BoxCast(origin, sweepHalf, direction, out RaycastHit hit, sweepRotation, distance, sweepMask,
                    QueryTriggerInteraction.Ignore))
            {
                hitDistance = 0f;
                normal = Vector3.zero;
                return false;
            }
            hitDistance = hit.distance;
            normal = hit.normal;
            return true;
        }

        private void OnDisable()
        {
            // A hidden or destroyed object is let go, so the grabber stops driving it.
            EndGrab();
            glide.Cancel();
        }

        /// <summary>Called by <see cref="HandGrabber"/> (or <see cref="CanGrab"/> = false) when the hand lets go.</summary>
        public void EndGrab()
        {
            if (!IsHeld)
            {
                return;
            }
            IsHeld = false;
            if (mode == GrabMode.Free && returnOnRelease)
            {
                // Started before the handlers run, so one of them may keep it where it is (KeepWhereReleased).
                glide.Begin(new Pose(transform.position, transform.rotation), home, returnSeconds);
            }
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
