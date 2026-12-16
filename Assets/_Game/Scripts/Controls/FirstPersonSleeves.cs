using MyVrGame.Core.Flow;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace MyVrGame.Controls
{
    /// <summary>
    /// Optional first-person sleeve geometry, driven by Meta's actual wrist bones after HandVisualClamp.
    /// Visual-only: no collider, hand pose output, tracking changes, or camera changes.
    /// </summary>
    [DefaultExecutionOrder(310)]
    public sealed class FirstPersonSleeves : MonoBehaviour
    {
        private const int Rings = 11;
        private const int Sides = 14;
        private const float ViewClearance = 0.14f;

        [SerializeField] private Transform eye;
        [SerializeField] private InputGateway gateway;
        [SerializeField] private HandVisualClamp clamp;
        [SerializeField] private OVRSkeleton leftSkeleton;
        [SerializeField] private OVRSkeleton rightSkeleton;
        [SerializeField] private SkinnedMeshRenderer leftHand;
        [SerializeField] private SkinnedMeshRenderer rightHand;
        [SerializeField] private Material cloth;

        private Sleeve left;
        private Sleeve right;
        private bool playable;

        private sealed class Sleeve
        {
            public readonly Mesh Mesh;
            public readonly MeshRenderer Renderer;
            public readonly Vector3[] Vertices = new Vector3[Rings * Sides];
            public readonly Vector3[] Normals = new Vector3[Rings * Sides];

            public Sleeve(Transform parent, string label, Material cloth)
            {
                var obj = new GameObject(label);
                obj.transform.SetParent(parent, false);
                Mesh = new Mesh { name = label };
                Mesh.MarkDynamic();
                var tris = new int[(Rings - 1) * Sides * 6];
                for (int i = 0; i < Rings - 1; i++)
                {
                    for (int j = 0; j < Sides; j++)
                    {
                        int a = i * Sides + j;
                        int b = i * Sides + (j + 1) % Sides;
                        int t = a * 6;
                        tris[t] = a;
                        tris[t + 1] = b;
                        tris[t + 2] = a + Sides;
                        tris[t + 3] = b;
                        tris[t + 4] = b + Sides;
                        tris[t + 5] = a + Sides;
                    }
                }

                Mesh.SetVertices(Vertices);
                Mesh.SetNormals(Normals);
                Mesh.SetTriangles(tris, 0);
                obj.AddComponent<MeshFilter>().sharedMesh = Mesh;
                Renderer = obj.AddComponent<MeshRenderer>();
                Renderer.sharedMaterial = cloth;
                Renderer.shadowCastingMode = ShadowCastingMode.Off;
                Renderer.receiveShadows = true;
                Renderer.enabled = false;
            }
        }

        private void Awake()
        {
            if (cloth != null)
            {
                left = new Sleeve(transform, "LeftSleeveVisual", cloth);
                right = new Sleeve(transform, "RightSleeveVisual", cloth);
            }
        }

        private void OnEnable()
        {
            SceneManager.activeSceneChanged += SceneChanged;
            SceneChanged(default, SceneManager.GetActiveScene());
        }

        private void OnDisable()
        {
            SceneManager.activeSceneChanged -= SceneChanged;
            if (left != null)
            {
                left.Renderer.enabled = false;
                right.Renderer.enabled = false;
            }
        }

        private void OnDestroy()
        {
            if (left != null)
            {
                Destroy(left.Mesh);
                Destroy(right.Mesh);
            }
        }

        private void SceneChanged(Scene previous, Scene next)
        {
            playable = next.name == ChapterScenes.Sea || next.name == ChapterScenes.LampRoom;
        }

        private void LateUpdate()
        {
            if (left == null || eye == null || gateway == null || clamp == null)
            {
                return;
            }
            Draw(left, Hand.Left, leftSkeleton, leftHand, -1f);
            Draw(right, Hand.Right, rightSkeleton, rightHand, 1f);
        }

        private void Draw(Sleeve sleeve, Hand hand, OVRSkeleton skeleton, Renderer handRenderer, float side)
        {
            if (!playable || handRenderer == null || !handRenderer.enabled || handRenderer.forceRenderingOff
                || clamp.Hidden(hand) || !gateway.GetHand(hand).Tracked || !TryWrist(skeleton, out Transform wrist))
            {
                SetDrawn(sleeve, false);
                return;
            }

            // Shoulder inference is fixed to the rig's frame, not head pitch. Mesh geometry never drives tracking.
            Vector3 head = transform.InverseTransformPoint(eye.position);
            Vector3 end = transform.InverseTransformPoint(wrist.position);
            Vector3 shoulder = head + new Vector3(side * 0.17f, -0.28f, -0.055f);
            if (!TryElbow(shoulder, end, new Vector3(side * 0.61f, -1f, -0.16f), out Vector3 elbow) ||
                !ClearsEye(head, shoulder, elbow, end))
            {
                SetDrawn(sleeve, false);
                return;
            }

            Fill(sleeve, shoulder, elbow, end);
            SetDrawn(sleeve, true);
        }

        private static void SetDrawn(Sleeve sleeve, bool value)
        {
            if (sleeve.Renderer.enabled != value)
            {
                sleeve.Renderer.enabled = value;
            }
        }

        private static bool TryWrist(OVRSkeleton skeleton, out Transform wrist)
        {
            wrist = null;
            if (skeleton == null || !skeleton.IsDataValid || skeleton.Bones == null)
            {
                return false;
            }
            for (int i = 0; i < skeleton.Bones.Count; i++)
            {
                OVRBone bone = skeleton.Bones[i];
                if (bone.Id == OVRSkeleton.BoneId.Hand_WristRoot || bone.Id == OVRSkeleton.BoneId.XRHand_Wrist)
                {
                    wrist = bone.Transform;
                    return wrist != null;
                }
            }
            return false;
        }

        public static bool TryElbow(Vector3 shoulder, Vector3 wrist, Vector3 bend, out Vector3 elbow)
        {
            elbow = default;
            Vector3 delta = wrist - shoulder;
            float length = delta.magnitude;
            if (length < 0.11f || length > 0.64f)
            {
                return false;
            }
            const float Upper = 0.29f;
            const float Fore = 0.27f;
            float scale = Mathf.Max(1f, length / (Upper + Fore - 0.015f));
            float l0 = Upper * scale;
            float l1 = Fore * scale;
            Vector3 axis = delta / length;
            Vector3 across = Vector3.ProjectOnPlane(bend, axis).normalized;
            if (across.sqrMagnitude < 0.5f)
            {
                return false;
            }
            float along = (length * length + l0 * l0 - l1 * l1) / (2f * length);
            elbow = shoulder + axis * along + across * Mathf.Sqrt(Mathf.Max(0f, l0 * l0 - along * along));
            return true;
        }

        public static bool ClearsEye(Vector3 eyeLocal, Vector3 shoulder, Vector3 elbow, Vector3 wrist) =>
            SegmentClear(eyeLocal, shoulder, elbow) && SegmentClear(eyeLocal, elbow, wrist);

        private static bool SegmentClear(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 d = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(p - a, d) / Mathf.Max(d.sqrMagnitude, 1e-6f));
            return (a + d * t - p).sqrMagnitude >= ViewClearance * ViewClearance;
        }

        private static void Fill(Sleeve sleeve, Vector3 shoulder, Vector3 elbow, Vector3 wrist)
        {
            var bounds = new Bounds(shoulder, Vector3.zero);
            Vector3 arm = (elbow - shoulder).normalized;
            Vector3 fore = (wrist - elbow).normalized;
            Vector3 bend = Vector3.Cross(arm, fore).normalized;
            if (bend.sqrMagnitude < 0.5f)
            {
                bend = Vector3.Cross(arm, Mathf.Abs(arm.y) < 0.8f ? Vector3.up : Vector3.right).normalized;
            }
            for (int i = 0; i < Rings; i++)
            {
                float t = (float)i / (Rings - 1);
                Vector3 center = t < 0.5f ? Vector3.Lerp(shoulder, elbow, t * 2f) : Vector3.Lerp(elbow, wrist, (t - 0.5f) * 2f);
                Vector3 tangent = Vector3.Lerp(arm, fore, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.35f) / 0.30f))).normalized;
                Vector3 other = Vector3.Cross(tangent, bend).normalized;
                float radius = Mathf.Lerp(0.072f, 0.032f, t);
                // Small raised cuff and a seam-shaped transition to the actual hand.
                radius += i == Rings - 2 ? 0.004f : 0f;
                for (int j = 0; j < Sides; j++)
                {
                    float a = 2f * Mathf.PI * j / Sides;
                    Vector3 radial = bend * Mathf.Cos(a) + other * Mathf.Sin(a);
                    int index = i * Sides + j;
                    sleeve.Normals[index] = radial;
                    sleeve.Vertices[index] = center + radial * radius;
                    bounds.Encapsulate(sleeve.Vertices[index]);
                }
            }
            sleeve.Mesh.SetVertices(sleeve.Vertices);
            sleeve.Mesh.SetNormals(sleeve.Normals);
            sleeve.Mesh.bounds = bounds;
        }
    }
}
