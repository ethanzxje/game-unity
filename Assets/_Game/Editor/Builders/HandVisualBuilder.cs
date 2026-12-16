using System.Text;
using MyVrGame.Controls;
using UnityEditor;
using UnityEngine;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>
    /// Adds the hand visual clamp to the XR rig while <see cref="RigBuilder"/> builds it (02-gameplay.md controls "Hand
    /// visual vs. world"): one <see cref="HandVisualClamp"/> on the rig root wired to the gateway and both hand visuals,
    /// a ghost renderer under each hand (material <see cref="GhostMaterialPath"/>), and the hand surface layer as the
    /// only layer the hands stop at (<see cref="FurnitureColliders"/>). Numbers: 02-gameplay.md tuning "Hand visual".
    /// </summary>
    public static class HandVisualBuilder
    {
        public const string GhostShader = "MyVrGame/GhostHand";
        public const string GhostMaterialPath = SceneBuilder.CodeRoot + "/Art/Materials/M_GhostHand.mat";
        public const string GhostName = "GhostHand";

        /// <summary>Pale cold white, away from the warm skin tone, so the ghost never reads as a second real hand.</summary>
        public static readonly Color GhostColor = new Color(0.82f, 0.9f, 1f, 1f);

        /// <summary>Palm sphere radius, m.</summary>
        public const float PalmRadius = 0.04f;

        /// <summary>Gap kept to a surface, m.</summary>
        public const float Skin = 0.004f;

        /// <summary>Ghost limit, m (07-comfort.md; same as OarTuning.ghostSeparation).</summary>
        public const float GhostSeparation = 0.03f;

        /// <summary>Ghost fade-in range past the limit, m.</summary>
        public const float GhostFadeRange = 0.03f;

        /// <summary>Ghost rim opacity at full strength; the fill is <see cref="GhostFillShare"/> of it.</summary>
        public const float GhostAlpha = 0.35f;
        public const float GhostFillShare = 0.25f;
        public const float GhostRimPower = 2f;

        /// <summary>Jump to the tracked palm past this when it is free, m; always past <see cref="ResetSeparation"/>.</summary>
        public const float SnapSeparation = 0.25f;
        public const float ResetSeparation = 0.6f;

        /// <summary>Wire the clamp on <paramref name="rig"/> (the XRRig root being built).</summary>
        public static void Install(Transform rig, InputGateway gateway, StringBuilder log)
        {
            int layer = FurnitureColliders.EnsureLayer();
            Material ghostMaterial = GhostMaterial();
            HandVisualClamp clamp = rig.gameObject.AddComponent<HandVisualClamp>();
            BuilderUtil.SetRef(clamp, "gateway", gateway);
            Wire(clamp, rig, "LeftHandVisual", "left", ghostMaterial);
            Wire(clamp, rig, "RightHandVisual", "right", ghostMaterial);
            var so = new SerializedObject(clamp);
            so.FindProperty("surfaces").intValue = 1 << layer;
            so.FindProperty("palmRadius").floatValue = PalmRadius;
            so.FindProperty("skin").floatValue = Skin;
            so.FindProperty("ghostSeparation").floatValue = GhostSeparation;
            so.FindProperty("ghostFadeRange").floatValue = GhostFadeRange;
            so.FindProperty("ghostAlpha").floatValue = GhostAlpha;
            so.FindProperty("snapSeparation").floatValue = SnapSeparation;
            so.FindProperty("resetSeparation").floatValue = ResetSeparation;
            so.ApplyModifiedPropertiesWithoutUndo();
            PlayerRowingVisualBuilder.InstallHands(rig,gateway);
            log.AppendLine($"[HandSurface] rig: HandVisualClamp, palm sphere {PalmRadius * 100f:F1} cm, layer {layer} ({FurnitureColliders.HandSurfaceLayer}), "
                + $"ghost past {GhostSeparation * 1000f:F0} mm (alpha {GhostAlpha:F2}, {GhostMaterialPath})");
        }

        private static void Wire(HandVisualClamp clamp, Transform rig, string handName, string side, Material ghostMaterial)
        {
            Transform hand = LampRoomBuilder.FindDeep(rig, handName);
            if (hand == null)
            {
                throw new System.InvalidOperationException($"Rig has no {handName} (RigBuilder.AddHand changed?).");
            }
            SkinnedMeshRenderer source = hand.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (source == null)
            {
                throw new System.InvalidOperationException($"{handName} has no SkinnedMeshRenderer (OVRHandPrefab changed?).");
            }
            // Mesh and bones are Meta's, made at run time: the clamp copies them onto the ghost when it first shows.
            var ghostGo = new GameObject(GhostName);
            ghostGo.transform.SetParent(source.transform, false);
            SkinnedMeshRenderer ghost = ghostGo.AddComponent<SkinnedMeshRenderer>();
            ghost.sharedMaterial = ghostMaterial;
            ghost.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ghost.receiveShadows = false;
            ghost.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            ghost.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            ghost.enabled = false;
            BuilderUtil.SetRef(clamp, side + "Visual", hand);
            BuilderUtil.SetRef(clamp, side + "Source", source);
            BuilderUtil.SetRef(clamp, side + "Ghost", ghost);
        }

        private static Material GhostMaterial()
        {
            Shader shader = Shader.Find(GhostShader);
            if (shader == null)
            {
                throw new System.InvalidOperationException($"Shader '{GhostShader}' not found (is it imported and compiling?).");
            }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(GhostMaterialPath);
            if (mat == null)
            {
                BuilderUtil.EnsureFolder(GhostMaterialPath.Substring(0, GhostMaterialPath.LastIndexOf('/')));
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, GhostMaterialPath);
            }
            mat.shader = shader;
            mat.SetColor("_Color", GhostColor);
            mat.SetVector("_Rim", new Vector4(GhostFillShare, GhostRimPower, 0f, 0f));
            mat.SetFloat("_GhostAlpha", GhostAlpha);
            mat.SetVector("_GhostOffset", Vector4.zero);
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
