using UnityEngine;

namespace MyVrGame.Controls
{
    /// <summary>
    /// Keeps the drawn hands out of tables, walls and furniture (02-gameplay.md controls "Hand visual vs. world",
    /// decision log 2026-12-12). Visual only, no forces: each hand's palm sphere is swept from where the visual was
    /// toward the tracked palm (<see cref="InputGateway"/> pose, the same point grabbing uses) against the hand surface
    /// layer, stops at what it hits and slides along it (<see cref="HandSurfaceMath"/>); the hand visual is shifted by
    /// the difference, its rotation stays the tracked one. Beyond the ghost limit (07-comfort.md, 30 mm, as for the
    /// oars) a faint ghost hand is drawn at the tracked pose: the same skinned mesh and bones, moved back in the shader.
    /// A hand the gateway marks hidden (it holds an oar, <see cref="InputGateway.SetVisualHidden"/>) is not drawn at all.
    /// Grabbing, oars and haptics keep reading the tracked pose; the camera rig is never touched.
    /// Only colliders on the hand surface layer count (built by the editor's FurnitureColliders): the boat, the oars,
    /// grabbable props and the player's own body are not on it, so rowing looks exactly as before (offset zero).
    /// Order: after <see cref="InputGateway"/> (200), so the pose is this frame's.
    /// Test seam: drive the gateway with <c>SimulateHand</c> and read <see cref="PalmPosition"/> /
    /// <see cref="Separation"/> / <see cref="GhostVisible"/>.
    /// </summary>
    [DefaultExecutionOrder(300)]
    public sealed class HandVisualClamp : MonoBehaviour, ISurfaceSweep
    {
        private static readonly int GhostOffsetId = Shader.PropertyToID("_GhostOffset");
        private static readonly int GhostAlphaId = Shader.PropertyToID("_GhostAlpha");

        [SerializeField] private InputGateway gateway;
        [Tooltip("Hand visual roots (children of the OVRCameraRig hand anchors); shifted in their parent's frame.")]
        [SerializeField] private Transform leftVisual;
        [SerializeField] private Transform rightVisual;
        [Tooltip("The hand visuals' own skinned renderers: the ghosts copy their mesh and bones.")]
        [SerializeField] private SkinnedMeshRenderer leftSource;
        [SerializeField] private SkinnedMeshRenderer rightSource;
        [Tooltip("Ghost renderers (ghost material); off until a hand is past the ghost limit.")]
        [SerializeField] private SkinnedMeshRenderer leftGhost;
        [SerializeField] private SkinnedMeshRenderer rightGhost;
        [Tooltip("Layers the hands stop at (the hand surface layer only).")]
        [SerializeField] private LayerMask surfaces;
        [Tooltip("Palm sphere centre in the controller pose's frame, m; keep equal to PuzzleTuning.palmOffset (the grab point).")]
        [SerializeField] private Vector3 palmOffset = Vector3.zero;
        [Tooltip("Palm sphere radius, m (02-gameplay.md tuning).")]
        [SerializeField] private float palmRadius = 0.04f;
        [Tooltip("Gap kept between the palm sphere and a surface, m.")]
        [SerializeField] private float skin = 0.004f;
        [Tooltip("Ghost hand shown when the tracked palm is further than this from the visual, m (07-comfort.md).")]
        [SerializeField] private float ghostSeparation = 0.03f;
        [Tooltip("The ghost reaches its full opacity this far past the limit, m.")]
        [SerializeField] private float ghostFadeRange = 0.03f;
        [Tooltip("Ghost opacity at full strength (rim; the fill is fainter, set on the material).")]
        [SerializeField] private float ghostAlpha = 0.35f;
        [Tooltip("Past this separation the visual jumps to the tracked palm when that is in free space, m.")]
        [SerializeField] private float snapSeparation = 0.25f;
        [Tooltip("Past this separation the visual always jumps (recenter, scene change), m.")]
        [SerializeField] private float resetSeparation = 0.6f;

        private readonly Transform[] visuals = new Transform[2];
        private readonly SkinnedMeshRenderer[] sources = new SkinnedMeshRenderer[2];
        private readonly SkinnedMeshRenderer[] ghosts = new SkinnedMeshRenderer[2];
        private readonly Vector3[] restLocal = new Vector3[2];
        private readonly Vector3[] palm = new Vector3[2];
        private readonly Vector3[] offset = new Vector3[2];
        private readonly float[] separation = new float[2];
        private readonly bool[] valid = new bool[2];
        private readonly bool[] shifted = new bool[2];
        private readonly bool[] ghostShown = new bool[2];
        private readonly bool[] hiddenApplied = new bool[2];
        private readonly Mesh[] boundMesh = new Mesh[2];
        private readonly Transform[] boundProbe = new Transform[2];
        private MaterialPropertyBlock block;

        /// <summary>World position of the palm sphere of <paramref name="hand"/>'s visual (the tracked palm when nothing blocks).</summary>
        public Vector3 PalmPosition(Hand hand)
        {
            return palm[(int)hand];
        }

        /// <summary>Distance between the tracked palm and the visual's palm, m (0 when nothing blocks or untracked).</summary>
        public float Separation(Hand hand)
        {
            return separation[(int)hand];
        }

        /// <summary>World shift of <paramref name="hand"/>'s visual away from its tracked pose (zero when nothing blocks).</summary>
        public Vector3 Offset(Hand hand)
        {
            return offset[(int)hand];
        }

        /// <summary>True while the ghost hand rule holds for <paramref name="hand"/> (07-comfort.md: over 30 mm).</summary>
        public bool GhostVisible(Hand hand)
        {
            return ghostShown[(int)hand];
        }

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            visuals[0] = leftVisual;
            visuals[1] = rightVisual;
            sources[0] = leftSource;
            sources[1] = rightSource;
            ghosts[0] = leftGhost;
            ghosts[1] = rightGhost;
            for (int i = 0; i < 2; i++)
            {
                if (visuals[i] != null)
                {
                    restLocal[i] = visuals[i].localPosition;
                }
                if (ghosts[i] != null)
                {
                    ghosts[i].enabled = false;
                }
            }
        }

        private void OnDisable()
        {
            Release(0);
            Release(1);
            ApplyHidden(0, false);
            ApplyHidden(1, false);
        }

        /// <summary>True while <paramref name="hand"/>'s hand is not drawn at the gateway's request (holding an oar).</summary>
        public bool Hidden(Hand hand)
        {
            return hiddenApplied[(int)hand];
        }

        /// <summary>Draw or stop drawing hand <paramref name="i"/> without touching what Meta's hand toggles (enabled).</summary>
        private void ApplyHidden(int i, bool hidden)
        {
            if (hiddenApplied[i] == hidden)
            {
                return;
            }
            hiddenApplied[i] = hidden;
            if (sources[i] != null)
            {
                sources[i].forceRenderingOff = hidden;
            }
        }

        private void LateUpdate()
        {
            if (gateway == null)
            {
                return;
            }
            Step(0, gateway.GetHand(Hand.Left));
            Step(1, gateway.GetHand(Hand.Right));
        }

        private void Step(int i, HandState state)
        {
            Transform visual = visuals[i];
            if (visual == null)
            {
                return;
            }
            // Holding an oar (user 2026-12-12): no hand and no ghost are drawn; it comes back at the tracked pose.
            bool hidden = gateway.IsVisualHidden((Hand)i);
            ApplyHidden(i, hidden);
            if (hidden || !state.Tracked || !visual.gameObject.activeInHierarchy)
            {
                Release(i);
                return;
            }
            Vector3 target = state.Position + state.Rotation * palmOffset;
            // Attached (on an oar handle): the palm is drawn on the handle; past the ghost limit the ghost shows the real hand.
            bool pinned = gateway.TryGetVisualAttach((Hand)i, out Vector3 attach);
            Vector3 solved = pinned ? attach : Resolve(i, target);
            Vector3 shift = solved - target;
            float distance = shift.magnitude;
            if (distance < HandSurfaceMath.MinMove)
            {
                // Nothing in the way (always so in the boat): the visual sits exactly on its anchor, as before.
                shift = Vector3.zero;
                distance = 0f;
                solved = target;
            }
            palm[i] = solved;
            offset[i] = shift;
            separation[i] = distance;
            valid[i] = true;
            ApplyShift(i, visual, shift, distance > 0f);
            ShowGhost(i, HandSurfaceMath.GhostVisible(true, distance, ghostSeparation), distance, shift);
        }

        /// <summary>Where the palm sphere of hand <paramref name="i"/> goes this frame for the tracked palm <paramref name="target"/>.</summary>
        private Vector3 Resolve(int i, Vector3 target)
        {
            if (surfaces.value == 0 || !valid[i])
            {
                return target;
            }
            float gap = (target - palm[i]).magnitude;
            if (gap > snapSeparation)
            {
                bool free = gap <= resetSeparation
                    && !Physics.CheckSphere(target, palmRadius, surfaces, QueryTriggerInteraction.Ignore);
                if (HandSurfaceMath.ShouldSnap(gap, free, snapSeparation, resetSeparation))
                {
                    return target;
                }
            }
            return HandSurfaceMath.Solve(palm[i], target, this, skin);
        }

        /// <inheritdoc/>
        public bool Sweep(Vector3 origin, Vector3 direction, float distance, out float hitDistance, out Vector3 normal)
        {
            // The single-hit cast returns the nearest hit and skips colliders the sphere already overlaps.
            if (!Physics.SphereCast(origin, palmRadius, direction, out RaycastHit hit, distance, surfaces,
                    QueryTriggerInteraction.Ignore))
            {
                hitDistance = 0f;
                normal = Vector3.zero;
                return false;
            }
            hitDistance = hit.distance;
            // Touch point → sphere centre: also right on edges and corners, where the face normal is not.
            Vector3 toCentre = origin + direction * hit.distance - hit.point;
            normal = toCentre.sqrMagnitude > 1e-10f ? toCentre.normalized : hit.normal;
            return true;
        }

        private void ApplyShift(int i, Transform visual, Vector3 worldShift, bool isShifted)
        {
            if (!isShifted && !shifted[i])
            {
                return; // untouched while nothing blocks: no transform write, the anchor alone places the hand
            }
            Transform parent = visual.parent;
            Vector3 local = isShifted && parent != null ? parent.InverseTransformVector(worldShift) : worldShift;
            visual.localPosition = isShifted ? restLocal[i] + local : restLocal[i];
            shifted[i] = isShifted;
        }

        private void ShowGhost(int i, bool show, float distance, Vector3 worldShift)
        {
            SkinnedMeshRenderer ghost = ghosts[i];
            SkinnedMeshRenderer source = sources[i];
            if (ghost == null || source == null)
            {
                ghostShown[i] = show;
                return;
            }
            // The ghost only draws while the hand itself draws (Meta hides the hand on low tracking confidence).
            bool draw = show && source.enabled && source.sharedMesh != null;
            if (draw)
            {
                if (boundMesh[i] != source.sharedMesh || boundProbe[i] == null)
                {
                    Bind(i, ghost, source);
                }
                // The shared bones stand at the shifted visual: the shader moves the ghost back onto the tracked hand.
                block.SetVector(GhostOffsetId, -worldShift);
                block.SetFloat(GhostAlphaId, HandSurfaceMath.GhostAlpha(distance, ghostSeparation, ghostFadeRange, ghostAlpha));
                ghost.SetPropertyBlock(block);
            }
            if (ghost.enabled != draw)
            {
                ghost.enabled = draw;
            }
            ghostShown[i] = show;
        }

        /// <summary>Give the ghost the hand's mesh and bones (once per skeleton: Meta builds them at run time).</summary>
        private void Bind(int i, SkinnedMeshRenderer ghost, SkinnedMeshRenderer source)
        {
            Transform[] bones = source.bones;
            ghost.sharedMesh = source.sharedMesh;
            ghost.bones = bones;
            ghost.rootBone = source.rootBone;
            ghost.updateWhenOffscreen = true;
            boundMesh[i] = source.sharedMesh;
            boundProbe[i] = bones.Length > 0 ? bones[0] : source.transform;
        }

        private void Release(int i)
        {
            Transform visual = visuals[i];
            if (visual != null && shifted[i])
            {
                visual.localPosition = restLocal[i];
            }
            shifted[i] = false;
            valid[i] = false;
            offset[i] = Vector3.zero;
            separation[i] = 0f;
            ghostShown[i] = false;
            if (ghosts[i] != null && ghosts[i].enabled)
            {
                ghosts[i].enabled = false;
            }
        }
    }
}
