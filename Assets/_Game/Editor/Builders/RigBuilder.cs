using System.Text;
using MyVrGame.Boat;
using MyVrGame.Controls;
using MyVrGame.Core.Events;
using MyVrGame.Core.Flow;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>
    /// Builds <c>Assets/_Game/Prefabs/XRRig.prefab</c> from Meta's OVRCameraRig (nested prefab, OVRManager tracking
    /// origin FloorLevel): XRRig (RigFollower, InputGateway) → RecenterOffset → OVRCameraRig → … → CenterEyeAnchor
    /// (+ ScreenFader quad). Idempotent: the prefab is rebuilt from scratch every run (its GUID is kept, so scenes
    /// that reference it stay linked). Called from <see cref="SceneBuilder.BuildAll"/>.
    /// </summary>
    public static class RigBuilder
    {
        public const string OvrCameraRigPrefab = "Packages/com.meta.xr.sdk.core/Prefabs/OVRCameraRig.prefab";
        public const string AnchorsDir = SceneBuilder.CodeRoot + "/Data/Anchors";
        public const string SeatAnchorPath = AnchorsDir + "/BoatSeatAnchor.asset";
        public const string InputAnchorPath = AnchorsDir + "/InputGatewayAnchor.asset";
        public const string SettingsAnchorPath = AnchorsDir + "/GameSettingsAnchor.asset";

        /// <summary>Camera near clip (m): the paddle shaft passes close to the face.</summary>
        public const float NearClip = 0.05f;

        /// <summary>Camera far clip (m): beacons read at 300 m (04-art-direction.md, Mist).</summary>
        public const float FarClip = 600f;

        /// <summary>Event channel asset path by name.</summary>
        public static string Channel(string name)
        {
            return SceneBuilder.EventsDir + "/" + name + ".asset";
        }

        /// <summary>Build (or rebuild) the rig prefab and return its asset.</summary>
        public static GameObject Build(StringBuilder log)
        {
            var ovrPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(OvrCameraRigPrefab);
            if (ovrPrefab == null)
            {
                throw new System.InvalidOperationException($"{OvrCameraRigPrefab} not found (Meta XR Core SDK installed?).");
            }
            var haptics = BuilderUtil.LoadOrCreate<HapticRequestEventChannel>(Channel("HapticRequested"));
            var recenter = BuilderUtil.LoadOrCreate<VoidEventChannel>(Channel("RecenterRequested"));
            var menu = BuilderUtil.LoadOrCreate<VoidEventChannel>(Channel("MenuPressed"));
            var focus = BuilderUtil.LoadOrCreate<BoolEventChannel>(Channel("InputFocusChanged"));
            var pause = BuilderUtil.LoadOrCreate<BoolEventChannel>(Channel("PauseChanged"));
            var seatAnchor = BuilderUtil.LoadOrCreate<BoatSeatAnchor>(SeatAnchorPath);
            var inputAnchor = BuilderUtil.LoadOrCreate<InputGatewayAnchor>(InputAnchorPath);

            Scene preview = EditorSceneManager.NewPreviewScene();
            try
            {
                var root = new GameObject("XRRig");
                SceneManager.MoveGameObjectToScene(root, preview);
                var offset = new GameObject("RecenterOffset");
                offset.transform.SetParent(root.transform, false);

                var ovr = (GameObject)PrefabUtility.InstantiatePrefab(ovrPrefab, preview);
                ovr.transform.SetParent(offset.transform, false);

                Transform center = Require(ovr.transform, "CenterEyeAnchor");
                Transform leftController = Require(ovr.transform, "LeftControllerAnchor");
                Transform rightController = Require(ovr.transform, "RightControllerAnchor");

                Camera eye = center.GetComponent<Camera>();
                if (eye == null)
                {
                    throw new System.InvalidOperationException("OVRCameraRig CenterEyeAnchor has no Camera.");
                }
                eye.nearClipPlane = NearClip;
                eye.farClipPlane = FarClip;
                // Single-pass instanced XR: MSAA comes from the URP asset; no HDR (09-performance.md).
                eye.allowHDR = false;

                Component manager = ovr.GetComponent("OVRManager");
                if (manager == null)
                {
                    throw new System.InvalidOperationException("OVRCameraRig has no OVRManager.");
                }
                var so = new SerializedObject(manager);
                SerializedProperty origin = so.FindProperty("_trackingOriginType");
                if (origin == null)
                {
                    throw new System.InvalidOperationException("OVRManager._trackingOriginType not found (SDK changed?).");
                }
                // FloorLevel (enum index of OVRManager.TrackingOrigin.FloorLevel); the seated eye point comes from
                // RigFollower's recenter offset (07-comfort.md "Recenter and height").
                int floor = System.Array.IndexOf(origin.enumNames, "FloorLevel");
                if (floor < 0)
                {
                    throw new System.InvalidOperationException("OVRManager.TrackingOrigin has no FloorLevel (SDK changed?).");
                }
                origin.enumValueIndex = floor;
                so.ApplyModifiedPropertiesWithoutUndo();

                ScreenFader fader = BuildFader(center, eye);
                BuildVignette(center, eye);

                InputGateway gateway = root.AddComponent<InputGateway>();
                BuilderUtil.SetRef(gateway, "leftAnchor", leftController);
                BuilderUtil.SetRef(gateway, "rightAnchor", rightController);
                BuilderUtil.SetRef(gateway, "hapticRequested", haptics);
                BuilderUtil.SetRef(gateway, "recenterRequested", recenter);
                BuilderUtil.SetRef(gateway, "menuPressed", menu);
                BuilderUtil.SetRef(gateway, "inputFocusChanged", focus);
                BuilderUtil.SetRef(gateway, "gatewayAnchor", inputAnchor);
                BuilderUtil.SetRef(gateway, "head", center);

                RigFollower follower = root.AddComponent<RigFollower>();
                BuilderUtil.SetRef(follower, "seatAnchor", seatAnchor);
                BuilderUtil.SetRef(follower, "recenterOffset", offset.transform);
                BuilderUtil.SetRef(follower, "head", center);
                BuilderUtil.SetRef(follower, "fader", fader);
                BuilderUtil.SetRef(follower, "recenterRequested", recenter);
                BuilderUtil.SetRef(follower, "pauseChanged", pause);
                BuilderUtil.SetRef(follower, "recenterApplied", BuilderUtil.LoadOrCreate<VoidEventChannel>(Channel("RecenterApplied")));
                // Boat motion setting from the settings menu (06-ui-ux.md, 07-comfort.md).
                var boatSettings = root.AddComponent<MyVrGame.Boat.BoatSettingsApplier>();
                BuilderUtil.SetRef(boatSettings, "settings", BuilderUtil.LoadOrCreate<MyVrGame.Core.Settings.GameSettingsAnchor>(SettingsAnchorPath));
                BuilderUtil.SetRef(boatSettings, "rigFollower", follower);

                BuilderUtil.EnsureFolder(SceneBuilder.RigPrefabPath.Substring(0, SceneBuilder.RigPrefabPath.LastIndexOf('/')));
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, SceneBuilder.RigPrefabPath, out bool ok);
                if (!ok || saved == null)
                {
                    throw new System.InvalidOperationException($"Could not save {SceneBuilder.RigPrefabPath}.");
                }
                log.AppendLine($"prefab {SceneBuilder.RigPrefabPath}: OVRCameraRig (FloorLevel), InputGateway, RigFollower, ScreenFader, ComfortVignette");
                return saved;
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
            }
        }

        public const string VignetteShader = "MyVrGame/ComfortVignette";
        public const string VignetteMaterialPath = SceneBuilder.CodeRoot + "/Art/Materials/M_ComfortVignette.mat";

        /// <summary>On-foot comfort vignette (07-comfort.md): a ring carrier under the eye; its shader is eye-locked.</summary>
        private static void BuildVignette(Transform center, Camera eye)
        {
            Shader shader = Shader.Find(VignetteShader);
            if (shader == null)
            {
                throw new System.InvalidOperationException($"Shader '{VignetteShader}' not found (is it imported and compiling?).");
            }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(VignetteMaterialPath);
            if (mat == null)
            {
                BuilderUtil.EnsureFolder(VignetteMaterialPath.Substring(0, VignetteMaterialPath.LastIndexOf('/')));
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, VignetteMaterialPath);
            }
            mat.shader = shader;
            mat.SetColor("_Color", Color.black);
            EditorUtility.SetDirty(mat);

            var go = new GameObject("ComfortVignette");
            SceneManager.MoveGameObjectToScene(go, center.gameObject.scene);
            go.transform.SetParent(center, false);
            go.transform.localPosition = new Vector3(0f, 0f, Mathf.Max(0.3f, eye.nearClipPlane * 2f));
            go.AddComponent<MeshFilter>();
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var vignette = go.AddComponent<MyVrGame.Core.Comfort.ComfortVignette>();
            BuilderUtil.SetRef(vignette, "motionChanged", BuilderUtil.LoadOrCreate<FloatEventChannel>(Channel("OnFootMotion")));
        }

        private static ScreenFader BuildFader(Transform center, Camera eye)
        {
            // A quad in front of the eye camera; the shader covers each eye's whole view.
            GameObject faderGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            faderGo.name = "ScreenFader";
            Object.DestroyImmediate(faderGo.GetComponent<Collider>());
            SceneManager.MoveGameObjectToScene(faderGo, center.gameObject.scene);
            faderGo.transform.SetParent(center, false);
            faderGo.transform.localPosition = new Vector3(0f, 0f, Mathf.Max(0.3f, eye.nearClipPlane * 2f));
            var faderRenderer = faderGo.GetComponent<MeshRenderer>();
            faderRenderer.sharedMaterial = SceneBuilder.FadeMaterial();
            faderRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            faderRenderer.receiveShadows = false;
            return faderGo.AddComponent<ScreenFader>();
        }

        private static Transform Require(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == name)
                {
                    return t;
                }
            }
            throw new System.InvalidOperationException($"OVRCameraRig has no child '{name}' (SDK layout changed?).");
        }
    }
}
