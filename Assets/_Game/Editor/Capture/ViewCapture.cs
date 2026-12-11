using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using MyVrGame.Water;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace MyVrGame.EditorTools.Capture
{
    /// <summary>
    /// Mono-camera capture of the fixed visual-eval views (04-art-direction.md "Visual eval views", V1–V5) without the
    /// Meta XR Simulator: opens a content scene, renders every <c>CaptureView_*</c> transform through a temporary non-XR
    /// camera (vertical fov 90, 1440 × 1584, the scene's URP renderer) at a frozen water time and writes PNGs. It is a
    /// stand-in for the XR captures (it cannot show a one-eye bug), used for water look passes. Editor only; never
    /// part of gameplay.
    /// </summary>
    public static class ViewCapture
    {
        public const int Width = 1440;
        public const int Height = 1584;
        public const float FieldOfView = 90f;

        /// <summary>Fixed water time of the captures, s (inside the 600 s wrap, away from t = 0).</summary>
        public const float WaterSeconds = 123.4f;

        /// <summary>
        /// Render all <c>CaptureView_*</c> of the scene at <paramref name="scenePath"/> into <paramref name="outDir"/>
        /// (project-relative or absolute). Returns one line per view: file, and whether the water mesh bounds are in the
        /// frustum with its triangle count (the mesh is always drawn whole: one renderer = one draw call). These are
        /// not GPU measurements (use the Frame Debugger / OVR Metrics on the headset), or "error: …".
        /// </summary>
        public static string CaptureViews(string scenePath, string outDir)
        {
            try
            {
                return CaptureViewsImpl(scenePath, outDir);
            }
            catch (Exception e)
            {
                return "error: " + e.Message;
            }
        }

        /// <summary>
        /// Debug / extra view: opens the scene, renders one frame from <paramref name="position"/> /
        /// <paramref name="euler"/> into <paramref name="outDir"/>/&lt;name&gt;.png (same camera, water time and centring
        /// as <see cref="CaptureViews"/>). Used for aerial checks of the lane and the shore, not for the V1-V5 set.
        /// </summary>
        public static string CaptureAt(string scenePath, string outDir, string name, Vector3 position, Vector3 euler)
        {
            ExtraName = name;
            ExtraPosition = position;
            ExtraEuler = euler;
            try
            {
                return CaptureViews(scenePath, outDir);
            }
            finally
            {
                ExtraName = null;
            }
        }

        /// <summary>
        /// Motion evidence for one view: renders it at the frozen water time and again <paramref name="dt"/> s later (only the
        /// flow markers advanced), writes <c>&lt;view&gt;_motion_a.png</c>, <c>_motion_b.png</c> and
        /// <c>&lt;view&gt;_motion_diff.png</c> (per-pixel absolute difference x4, grey). Moving things light up only where they move.
        /// </summary>
        public static string CaptureMotion(string scenePath, string outDir, string viewName, float dt)
        {
            MotionView = viewName;
            MotionDt = dt;
            try
            {
                return CaptureViews(scenePath, outDir);
            }
            finally
            {
                MotionView = null;
                MotionDt = 0f;
            }
        }

        /// <summary>
        /// Quality-tier variant of <see cref="CaptureViews"/> (09-performance.md "Quality tiers", V3 once per tier).
        /// There is no runtime tier switch for the water yet; this approximates the tier rows that exist in code:
        /// Low = the opaque fallback material (M_Water_Opaque) and no leaves (WaterLeaves.ApplyTier); Medium = M_Water with
        /// leaves; High = Medium (no High-only water feature exists yet). With <paramref name="motionView"/> set, captures
        /// only that view's motion pair (see <see cref="CaptureMotion"/>).
        /// </summary>
        public static string CaptureViewsTier(string scenePath, string outDir, string tier, string motionView = null, float dt = 1f)
        {
            if (!Enum.TryParse(tier, true, out MyVrGame.Core.Settings.QualityTier parsed) || parsed == MyVrGame.Core.Settings.QualityTier.Auto)
            {
                return "error: tier must be Low, Medium or High";
            }
            Tier = parsed;
            try
            {
                return motionView != null ? CaptureMotion(scenePath, outDir, motionView, dt) : CaptureViews(scenePath, outDir);
            }
            finally
            {
                Tier = null;
            }
        }

        /// <summary>
        /// Time-of-day variant of <see cref="CaptureViews"/>: shows <paramref name="preset"/> (Dawn, Morning, Afternoon,
        /// Night; <c>TimeOfDayBuilder</c>) in the opened scene before rendering. The scene is not saved.
        /// </summary>
        public static string CaptureViewsPreset(string scenePath, string outDir, string preset)
        {
            Preset = preset;
            try
            {
                return CaptureViews(scenePath, outDir);
            }
            finally
            {
                Preset = null;
            }
        }

        private static string Preset;
        private static MyVrGame.Core.Settings.QualityTier? Tier;
        private static string MotionView;
        private static float MotionDt;
        private static string ExtraName;
        private static Vector3 ExtraPosition;
        private static Vector3 ExtraEuler;

        private static string CaptureViewsImpl(string scenePath, string outDir)
        {
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            {
                if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)
                {
                    return "error: a scene has unsaved changes; save or discard first";
                }
            }
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            if (Preset != null)
            {
                string shown = MyVrGame.EditorTools.Builders.TimeOfDayBuilder.Preview(Preset);
                if (shown != "ok")
                {
                    return shown;
                }
            }
            string dir = Path.IsPathRooted(outDir) ? outDir : Path.Combine(Directory.GetCurrentDirectory(), outDir);
            Directory.CreateDirectory(dir);

            GameObject extraView = null;
            var views = new List<Transform>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.StartsWith(XrCaptureTool.ViewPrefix, StringComparison.Ordinal))
                    {
                        views.Add(t);
                    }
                }
            }
            if (ExtraName != null)
            {
                views.Clear();
                extraView = new GameObject(XrCaptureTool.ViewPrefix + ExtraName) { hideFlags = HideFlags.HideAndDontSave };
                extraView.transform.SetPositionAndRotation(ExtraPosition, Quaternion.Euler(ExtraEuler));
                views.Add(extraView.transform);
            }
            views.Sort((a, b) => string.CompareOrdinal(a.name, b.name));

            var applier = UnityEngine.Object.FindFirstObjectByType<WaterSurfaceApplier>();
            MeshRenderer water = null;
            if (applier != null)
            {
                applier.SetTimeOverride(WaterSeconds);
                water = applier.GetComponentInChildren<MeshRenderer>();
                if (water != null && water.sharedMaterial != null)
                {
                    applier.EnsureMesh();
                }
            }

            var leaves = UnityEngine.Object.FindFirstObjectByType<WaterLeaves>();
            Material savedWater = null;
            if (Tier.HasValue)
            {
                if (leaves != null)
                {
                    leaves.ApplyTier(Tier.Value);
                }
                if (Tier.Value == MyVrGame.Core.Settings.QualityTier.Low && water != null)
                {
                    var opaque = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Materials/M_Water_Opaque.mat");
                    if (opaque != null)
                    {
                        savedWater = water.sharedMaterial;
                        water.sharedMaterial = opaque;
                    }
                }
            }
            var report = new StringBuilder();
            var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 2 };
            var camGo = new GameObject("ViewCaptureCamera") { hideFlags = HideFlags.HideAndDontSave };
            Camera cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = FieldOfView;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 1000f;
            cam.allowHDR = false;
            cam.targetTexture = rt;
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            var planes = new Plane[6];
            try
            {
                foreach (Transform view in views)
                {
                    camGo.transform.SetPositionAndRotation(view.position, view.rotation);
                    if (applier != null)
                    {
                        applier.SetCenterOverride(view.position);
                        applier.Apply();
                    }
                    string viewName = view.name.Substring(XrCaptureTool.ViewPrefix.Length);
                    bool motion = MotionView != null && viewName == MotionView;
                    if (MotionView != null && !motion)
                    {
                        continue;
                    }
                    if (leaves != null)
                    {
                        leaves.Render(0f, WaterSeconds); // markers are drawn by Update in play mode only
                    }
                    cam.Render();
                    RenderTexture.active = rt;
                    tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                    tex.Apply();
                    RenderTexture.active = null;
                    string file = viewName + (motion ? "_motion_a" : string.Empty) + ".png";
                    File.WriteAllBytes(Path.Combine(dir, file), tex.EncodeToPNG());
                    if (motion)
                    {
                        Color32[] a = tex.GetPixels32();
                        // The water time stays frozen: only the flow markers move, so the difference shows them alone
                        // (the ripple animation would light up the whole surface).
                        if (leaves != null)
                        {
                            leaves.Render(MotionDt, WaterSeconds);
                        }
                        cam.Render();
                        RenderTexture.active = rt;
                        tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                        tex.Apply();
                        RenderTexture.active = null;
                        File.WriteAllBytes(Path.Combine(dir, viewName + "_motion_b.png"), tex.EncodeToPNG());
                        Color32[] b = tex.GetPixels32();
                        var diff = new Color32[a.Length];
                        for (int k = 0; k < a.Length; k++)
                        {
                            int d = Mathf.Abs(a[k].r - b[k].r) + Mathf.Abs(a[k].g - b[k].g) + Mathf.Abs(a[k].b - b[k].b);
                            byte v = (byte)Mathf.Min(255, d * 4);
                            diff[k] = new Color32(v, v, v, 255);
                        }
                        tex.SetPixels32(diff);
                        tex.Apply();
                        File.WriteAllBytes(Path.Combine(dir, viewName + "_motion_diff.png"), tex.EncodeToPNG());
                        file = viewName + "_motion_diff.png";
                    }

                    int tris = 0;
                    int calls = 0;
                    if (water != null && water.sharedMaterial != null && water.sharedMaterial.shader != null)
                    {
                        GeometryUtility.CalculateFrustumPlanes(cam, planes);
                        if (GeometryUtility.TestPlanesAABB(planes, water.bounds))
                        {
                            tris = (int)(water.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0) / 3);
                            calls = 1;
                        }
                    }
                    report.AppendLine($"{file}: water mesh in frustum: {(calls > 0 ? "yes" : "no")}, mesh triangles {tris}, draw calls {calls}");
                }
            }
            finally
            {
                RenderTexture.active = null;
                cam.targetTexture = null;
                UnityEngine.Object.DestroyImmediate(camGo);
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(tex);
                if (applier != null)
                {
                    applier.SetTimeOverride(-1f);
                    applier.ClearCenterOverride();
                    applier.ReleaseMesh();
                }
                if (extraView != null)
                {
                    UnityEngine.Object.DestroyImmediate(extraView);
                }
                if (savedWater != null)
                {
                    water.sharedMaterial = savedWater;
                }
                if (leaves != null)
                {
                    leaves.ApplyTier(MyVrGame.Core.Settings.QualityTier.Medium);
                }
            }
            return $"ok {views.Count} views -> {dir}\n{report}";
        }
    }
}
