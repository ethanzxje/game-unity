using System;
using MyVrGame.Controls;
using UnityEngine;

namespace MyVrGame.Puzzle
{
    /// <summary>
    /// An object the player can take with one hand (<see cref="HandGrabber"/> drives it). Kinematic: it follows the hand
    /// per <see cref="GrabMode"/>. Loose lamp-room props rest on tabletops or glide home on release.
    /// Props read its state (held, slide offset, twist) and may switch <see cref="CanGrab"/> off.
    /// </summary>
    public sealed class Grabbable : MonoBehaviour
    {
        [SerializeField] private GrabMode mode = GrabMode.Free;
        [SerializeField] private GrabButton button = GrabButton.Grip;
        [Tooltip("Point the hand must be near to grab (default: this transform).")]
        [SerializeField] private Transform grabPoint;
        [Tooltip("Renderers that count for reach and highlight instead of the children (a visual that is not a child, e.g. the mirror stand model).")]
        [SerializeField] private Renderer[] reachRenderers;
        [Tooltip("> 0: taken only by its rim, a circle of this radius in the local XY plane (the round mirror's frame), m.")]
        [SerializeField] private float rimRadius;
        [Tooltip("How near the palm must be to the rim, m.")]
        [SerializeField] private float rimReach = 0.08f;
        [Tooltip("Slide mode: travel along local +Z, m.")]
        [SerializeField] private float slideTravel = 0.04f;
        [SerializeField] private bool canGrab = true;
        [Tooltip("Loose lamp-room props only. Query-only box in the prop's local frame.")]
        [SerializeField] private BoxCollider sweepBox;
        [Tooltip("Extra pickup distance from the oriented surface of a loose prop, in metres.")]
        [SerializeField] private float extraReach;
        [Tooltip("Clear the round socket while inserting or extracting a loose lens piece.")]
        [SerializeField] private Transform lensSlot;
        [Tooltip("Moving home for a loose match, inside the sliding tray.")]
        [SerializeField] private Transform homeAnchor;

        private Pose home;
        private HeldBox body;
        private Pose releasedAt;
        private float returnTime;
        private bool anchored;
        private Vector3 slideZero;
        private Pose handAtGrab;
        private Pose objectInHand;
        private Quaternion objectAtGrab;
        private float offsetAtGrab;
        private float woundThisGrab;
        private Renderer[] renderers;
        private Color[][] baseColors;
        private MaterialPropertyBlock block;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        /// <summary>Highlight brightness: base colour × this while a hand would take the object (02-gameplay.md controls).</summary>
        public const float HighlightGain = 1.6f;
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private static readonly Color KeyHover = new Color(.85f, .42f, .07f);
        private static readonly Color KeyHeld = new Color(.12f, .055f, .01f);

        /// <summary>True while the object shows the "Grip takes me" highlight.</summary>
        public bool Highlighted { get; private set; }

        /// <summary>Grabbed by a hand (hand, this).</summary>
        public event Action<Hand, Grabbable> Grabbed;

        /// <summary>Released by a hand.</summary>
        public event Action<Hand, Grabbable> Released;

        public GrabMode Mode => mode;
        public GrabButton Button => button;
        public float ExtraReach => extraReach;
        public Vector3 GrabPoint => grabPoint != null ? grabPoint.position : transform.position;
        public bool IsHeld { get; private set; }
        public Hand Holder { get; private set; }
        public bool UsesHeldSweep => body != null;
        public bool Returning { get; private set; }
        public Vector3 PullDelta { get; private set; }

        /// <summary>World position of the holding hand at the last grab or follow (Gimbal mode: the owner turns the object from it).</summary>
        public Vector3 HandPosition { get; private set; }

        /// <summary>A seated ring is driven by its slot. Its solid proxy must leave the nested hole clear.</summary>
        public bool Seated
        {
            get => seated;
            set
            {
                seated = value;
                if (value)
                {
                    Returning = false;
                }
                if (sweepBox != null)
                {
                    sweepBox.enabled = !value;
                }
            }
        }
        private bool seated;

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
            if (mode == GrabMode.Free && sweepBox != null)
            {
                body = new HeldBox(sweepBox, lensSlot);
                anchored = homeAnchor != null;
                sweepBox.enabled = !anchored && !Seated;
            }
            slideZero = transform.localPosition;
            renderers = reachRenderers != null && reachRenderers.Length > 0 ? reachRenderers : GetComponentsInChildren<Renderer>(true);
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
        }

        /// <summary>
        /// Squared distance from <paramref name="point"/> to the object: to its grab point when one is set (handles), else
        /// to the oriented pickup box for table props, or the nearest visible bounds for other shapes.
        /// </summary>
        public float ReachDistanceSq(Vector3 point)
        {
            if (mode == GrabMode.Yaw && grabPoint != null)
            {
                return (LensContact(point) - point).sqrMagnitude;
            }
            if (rimRadius > 0f)
            {
                // Allow approaching the frame from either face, while keeping the centre of the glass clear.
                Vector3 local = transform.InverseTransformPoint(point);
                if (Mathf.Abs(new Vector2(local.x, local.y).magnitude - rimRadius) > rimReach) return float.MaxValue;
                return (local - GrabReach.RimPoint(local, rimRadius)).sqrMagnitude;
            }
            if (sweepBox != null && lensSlot == null && grabPoint == null)
            {
                // Use the current transform even when the previous physics sync predates a hand movement.
                var bounds = new Bounds(sweepBox.center, sweepBox.size);
                Vector3 local = bounds.ClosestPoint(sweepBox.transform.InverseTransformPoint(point));
                return (sweepBox.transform.TransformPoint(local) - point).sqrMagnitude;
            }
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

        /// <summary>Radius of the rim the object is taken by, m (0 = not rim-held).</summary>
        public float RimRadius => rimRadius;

        /// <summary>True when the object is taken by its rim (the hand is drawn on the rim while it holds it).</summary>
        public bool HeldAtRim => rimRadius > 0f;

        public bool IsOpticalGrip => HeldAtRim || mode == GrabMode.Yaw || lensSlot != null;

        public Vector3 GripContactLocal(Vector3 palm)
        {
            if (HeldAtRim) return RimContactLocal(palm);
            Vector3 contact = mode == GrabMode.Yaw ? LensContact(palm) : renderers[0].bounds.ClosestPoint(palm);
            return transform.InverseTransformPoint(contact);
        }

        // The frame turns around Y. The authored handle gives its radius and the height of its bottom rail.
        private Vector3 LensContact(Vector3 palm)
        {
            Vector3 axis = transform.position;
            float radius = Vector3.ProjectOnPlane(GrabPoint - axis, Vector3.up).magnitude;
            Vector3 radial = Vector3.ProjectOnPlane(palm - axis, Vector3.up);
            if (radial.sqrMagnitude < 1e-8f) return GrabPoint;
            Vector3 contact = axis + radial.normalized * radius;
            contact.y = Mathf.Clamp(palm.y, GrabPoint.y, LampRoomLayout.LensHoleHeight + LampRoomLayout.LensHoleDiameter * 0.5f);
            return contact;
        }

        /// <summary>The rim point nearest <paramref name="world"/>, in the object's local frame.</summary>
        public Vector3 RimContactLocal(Vector3 world)
        {
            return GrabReach.RimPoint(transform.InverseTransformPoint(world), rimRadius);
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
            if (mode != GrabMode.Twist || !IsHeld) ApplyHighlight(on);
        }

        private void ApplyHighlight(bool on)
        {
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
                    if (mode == GrabMode.Twist)
                        block.SetColor(EmissionId, IsHeld ? KeyHeld : KeyHover);
                    else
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

        private Pose Home => homeAnchor != null ? new Pose(homeAnchor.position, homeAnchor.rotation) : home;

        /// <summary>Put the object back at its place immediately.</summary>
        public void ReturnHome()
        {
            if (IsHeld)
            {
                EndGrab();
            }
            Returning = false;
            anchored = homeAnchor != null;
            if (anchored)
            {
                sweepBox.enabled = false;
            }
            Pose target = Home;
            transform.SetPositionAndRotation(target.position, target.rotation);
        }

        private void LateUpdate()
        {
            if (anchored)
            {
                transform.SetPositionAndRotation(homeAnchor.position, homeAnchor.rotation);
            }
            else if (Returning)
            {
                returnTime += Time.deltaTime;
                if (returnTime >= HeldSweep.ReturnSeconds)
                {
                    ReturnHome();
                    return;
                }
                Pose p = RingStack.SlidePose(releasedAt, Home, returnTime, HeldSweep.ReturnSeconds);
                transform.SetPositionAndRotation(p.position, p.rotation);
            }
        }

        /// <summary>Called by <see cref="HandGrabber"/> when a hand takes the object.</summary>
        public void BeginGrab(Hand hand, Pose handPose)
        {
            Returning = false;
            Transform pickup = anchored ? homeAnchor : transform;
            if (anchored)
            {
                anchored = false;
                sweepBox.enabled = true;
                // Start the sweep at the tray lip so the solid sleeve pushes the match up, preserving the grab point.
                transform.SetPositionAndRotation(homeAnchor.parent.TransformPoint(Vector3.up * 0.5f), homeAnchor.rotation);
            }
            if (body != null && !Seated)
            {
                transform.position = body.Unstick(new Pose(transform.position, transform.rotation));
            }
            IsHeld = true;
            Holder = hand;
            handAtGrab = handPose;
            PullDelta = Vector3.zero;
            HandPosition = handPose.position;
            Quaternion inv = Quaternion.Inverse(handPose.rotation);
            objectInHand = new Pose(inv * (pickup.position - handPose.position), inv * pickup.rotation);
            objectAtGrab = transform.rotation;
            if (mode == GrabMode.Slide)
            {
                Vector3 axis = transform.parent != null ? transform.parent.forward : Vector3.forward;
                offsetAtGrab = Vector3.Dot(transform.position - handPose.position, axis);
            }
            if (mode == GrabMode.Twist)
            {
                woundThisGrab = 0f;
                ApplyHighlight(true);
            }
            Grabbed?.Invoke(hand, this);
        }

        /// <summary>Called by <see cref="HandGrabber"/> every frame while held.</summary>
        public void Follow(Pose handPose)
        {
            HandPosition = handPose.position;
            switch (mode)
            {
                case GrabMode.Free:
                    PullDelta = handPose.position - handAtGrab.position;
                    if (Seated)
                    {
                        break;
                    }
                    Pose p = GrabFollow.Free(handPose, objectInHand);
                    if (body != null)
                    {
                        p = body.Move(new Pose(transform.position, transform.rotation), p);
                    }
                    transform.SetPositionAndRotation(p.position, p.rotation);
                    break;
                case GrabMode.Swivel:
                    transform.rotation = GrabFollow.Swivel(handAtGrab.rotation, handPose.rotation, objectAtGrab);
                    break;
                case GrabMode.Gimbal:
                    // The owner reads HandPosition and turns the object (no wrist rotation involved).
                    break;
                case GrabMode.Yaw:
                    float yaw = GrabFollow.YawDelta(transform.position, handAtGrab.position, handPose.position);
                    transform.rotation = Quaternion.AngleAxis(yaw, Vector3.up) * objectAtGrab;
                    break;
                case GrabMode.Slide:
                    Vector3 axis = transform.parent != null ? transform.parent.rotation * Vector3.forward : Vector3.forward;
                    Vector3 origin = transform.parent != null ? transform.parent.TransformPoint(slideZero) : slideZero;
                    SetSlideOffset(GrabFollow.Slide(axis, origin, handPose.position, offsetAtGrab, slideTravel));
                    break;
                case GrabMode.Twist:
                    // Count only the furthest turn since pickup so tracking jitter cannot accumulate.
                    Quaternion start = handAtGrab.rotation;
                    float roll = GrabFollow.Twist(start, handPose.rotation, start * Vector3.forward);
                    float shaft = GrabFollow.Twist(start, handPose.rotation, objectAtGrab * Vector3.forward);
                    // The fingers follow the short physical stroke. Only the winding mechanism multiplies it.
                    if (Vector3.Dot(start * Vector3.forward, objectAtGrab * Vector3.forward) < 0f) roll = -roll;
                    float turn = Mathf.Abs(shaft) >= Mathf.Abs(roll) ? shaft : roll;
                    float stroke = Mathf.InverseLerp(3f, 35f, Mathf.Abs(turn));
                    transform.rotation = objectAtGrab * Quaternion.AngleAxis(Mathf.Sign(turn) * stroke * 35f, Vector3.forward);
                    float wound = 360f * stroke;
                    if (wound > woundThisGrab)
                    {
                        Twist(wound - woundThisGrab);
                        woundThisGrab = wound;
                    }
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
            if (mode == GrabMode.Twist) ApplyHighlight(Highlighted && CanGrab);
            Released?.Invoke(Holder, this);
            // A successful slot capture takes ownership during Released, before the fallback can start.
            if (body != null && CanGrab && !Seated && !IsHeld)
            {
                releasedAt = new Pose(transform.position, transform.rotation);
                Returning = !body.OnTable(releasedAt);
                returnTime = 0f;
            }
        }

        /// <summary>Slide mode: set the offset (also the test seam), clamped to 0..travel.</summary>
        public void SetSlideOffset(float offset)
        {
            SlideOffset = Mathf.Clamp(offset, 0f, slideTravel);
            // SlideOffset is in metres. A matchbox is a scaled primitive, and the holding hand can move it.
            Vector3 axis = transform.parent != null ? transform.parent.InverseTransformVector(transform.parent.forward) : Vector3.forward;
            transform.localPosition = slideZero + axis * SlideOffset;
        }

        /// <summary>Queue winding for the keepsake to apply up to its stop (also the test seam).</summary>
        public void Twist(float degrees)
        {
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
