using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using MyVrGame.Environment;
using Unity.Profiling;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR;
using Object = UnityEngine.Object;

namespace MyVrGame.EditorTools.Capture
{
    /// <summary>
    /// Editor side of the kit's <c>tools/playmode/capture-xr.sh</c>: captures what the player sees through the
    /// <b>XR render path</b> of the Meta XR Simulator, not a mono camera. Activates the Simulator without dialogs,
    /// reports the active OpenXR runtime, opens a content scene next to the persistent one, and poses the rig so the
    /// eye camera sits on each <c>CaptureView_*</c> transform. The shell script grabs the Game view (the XR eye
    /// texture); <see cref="RenderEyeReference"/> renders the same left-eye framing through a non-XR camera.
    /// Moving the rig here is a capture-only Editor action: the rig writers are paused by <see cref="Begin"/> and
    /// re-enabled by <see cref="End"/>; gameplay never does this. Every public method returns a string for the CLI
    /// ("ok", a value, or "error: …").
    /// </summary>
    public static class XrCaptureTool
    {
        /// <summary>Name prefix of the capture view transforms that level builders place (skill level-design).</summary>
        public const string ViewPrefix = "CaptureView_";
        // The CLI bridge starts before the domain can answer RPCs. Signal the capture runner after reload.
        [InitializeOnLoadMethod]
        private static void RegisterPlaySignal()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                const string request = "Temp/Sea1WaitingForPlay";
                if (state == PlayModeStateChange.EnteredPlayMode && File.Exists(request)) File.Delete(request);
            };
        }

        public const string PersistentScenePath = "Assets/_Game/Scenes/Persistent.unity";

        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly List<Behaviour> Paused = new List<Behaviour>();
        private static readonly Plane[] Planes = new Plane[6];
        private static ProfilerRecorder drawCalls;
        private static ProfilerRecorder triangles;
        private static ProfilerRecorder batches;

        // --- Simulator and runtime

        /// <summary>
        /// The Simulator's editor utilities. Internal API of the Meta XR Core SDK (read by reflection, checked on
        /// SDK 209): when an SDK update renames it, activation fails with a clear error instead of a compile error.
        /// </summary>
        private static object SimUtils(out Type originType)
        {
            originType = null;
            foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (a.GetName().Name != "MetaXRSimulatorCore.Editor")
                {
                    continue;
                }
                Type utils = a.GetType("Meta.XR.Simulator.Editor.Utils");
                originType = a.GetType("Meta.XR.Simulator.Editor.Origin");
                PropertyInfo prop = utils != null ? utils.GetProperty("XRSimUtils", Any) : null;
                return prop != null ? prop.GetValue(null) : null;
            }
            return null;
        }

        /// <summary>True when the Meta XR Simulator is the active OpenXR runtime for the next Play session.</summary>
        public static bool IsSimulatorActivated()
        {
            object u = SimUtils(out _);
            MethodInfo m = u != null ? u.GetType().GetMethod("IsSimulatorActivated", Any) : null;
            return m != null && (bool)m.Invoke(u, null);
        }

        /// <summary>Activate the Simulator with no modal dialog (the menu item can open one and block the CLI).</summary>
        public static string ActivateSimulator()
        {
            object u = SimUtils(out Type origin);
            if (u == null || origin == null)
            {
                return "error: MetaXRSimulatorCore.Editor not loaded (install/configure the Simulator: meta-vr skill hz-xr-simulator-install-and-configure)";
            }
            if (EditorApplication.isPlaying)
            {
                return "error: leave Play mode first";
            }
            if (!IsSimulatorActivated())
            {
                MethodInfo m = u.GetType().GetMethod("ActivateSimulator", Any);
                if (m == null)
                {
                    return "error: XRSimUtils.ActivateSimulator not found (SDK changed): activate it from the Meta XR Simulator menu once";
                }
                m.Invoke(u, new object[] { true, Enum.Parse(origin, "Console") });
            }
            return IsSimulatorActivated() ? "activated" : "error: activation did not stick";
        }

        /// <summary>Name of the running OpenXR runtime ("" when XR is not running), e.g. "Meta XR Simulator".</summary>
        public static string RuntimeName()
        {
            Type t = Type.GetType("UnityEngine.XR.OpenXR.OpenXRRuntime, Unity.XR.OpenXR");
            PropertyInfo p = t != null ? t.GetProperty("name", Any) : null;
            return p != null ? (string)p.GetValue(null) ?? "" : "";
        }

        // --- Scenes and views

        /// <summary>
        /// Open the persistent scene and <paramref name="contentScene"/> additively (active), as GameFlow has them in
        /// the game. The persistent scene's own path opens it alone. Refuses when an open scene has unsaved changes.
        /// </summary>
        public static string OpenForPlay(string contentScene)
        {
            if (EditorApplication.isPlaying)
            {
                return "error: leave Play mode first";
            }
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                if (SceneManager.GetSceneAt(i).isDirty)
                {
                    return "error: scene " + SceneManager.GetSceneAt(i).path + " has unsaved changes";
                }
            }
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(PersistentScenePath) == null)
            {
                return "error: no " + PersistentScenePath + " (run the scene builder)";
            }
            EditorSceneManager.OpenScene(PersistentScenePath, OpenSceneMode.Single);
            if (contentScene == PersistentScenePath)
            {
                return "ok";
            }
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(contentScene) == null)
            {
                return "error: no scene " + contentScene;
            }
            Scene content = EditorSceneManager.OpenScene(contentScene, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(content);
            return "ok";
        }

        /// <summary>Names (without the prefix) of every active CaptureView_* in the loaded scenes, comma separated.</summary>
        public static string Views()
        {
            var names = new List<string>();
            foreach (Transform t in FindViews())
            {
                names.Add(t.name.Substring(ViewPrefix.Length));
            }
            return string.Join(",", names);
        }

        private static List<Transform> FindViews()
        {
            var list = new List<Transform>();
            for (int s = 0; s < SceneManager.sceneCount; s++)
            {
                Scene scene = SceneManager.GetSceneAt(s);
                if (!scene.isLoaded)
                {
                    continue;
                }
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                    {
                        if (t.name.StartsWith(ViewPrefix, StringComparison.Ordinal) && t.gameObject.activeInHierarchy)
                        {
                            list.Add(t);
                        }
                    }
                }
            }
            return list;
        }

        private static Camera EyeCamera()
        {
            foreach (Camera c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            {
                if (c.enabled && c.name == "CenterEyeAnchor")
                {
                    return c;
                }
            }
            return Camera.main;
        }

        /// <summary>The rig root: the highest ancestor of the eye camera (OVRCameraRig / XR Origin / placeholder).</summary>
        private static Transform RigRoot(Transform eye)
        {
            Transform t = eye;
            while (t.parent != null)
            {
                t = t.parent;
            }
            return t;
        }

        // --- Capture session

        /// <summary>
        /// Turn the Game view's gizmos on/off. Gizmo icons (the TextMeshPro "T", AudioSource speakers) are drawn into
        /// the Game view and would pass for visible content in a screen capture. Returns the Game views changed.
        /// </summary>
        public static int SetGameViewGizmos(bool on)
        {
            Type t = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
            PropertyInfo show = t != null ? t.GetProperty("showGizmos", Any) : null;
            PropertyInfo draw = t != null ? t.GetProperty("drawGizmos", Any) : null;
            if (show == null || draw == null)
            {
                return -1;
            }
            int n = 0;
            foreach (Object w in Resources.FindObjectsOfTypeAll(t))
            {
                show.SetValue(w, on);
                draw.SetValue(w, on);
                ((EditorWindow)w).Repaint();
                n++;
            }
            return n;
        }

        /// <summary>
        /// Start a capture (Play mode only): Game view gizmos off, pause every enabled behaviour whose type name is in
        /// <paramref name="rigWriters"/> (comma separated, the profile's RIG_WRITERS) so nothing moves the rig back,
        /// and open the render counters.
        /// </summary>
        public static string Begin(string rigWriters)
        {
            if (!EditorApplication.isPlaying)
            {
                return "error: enter Play mode first";
            }
            End();
            if (SetGameViewGizmos(false) < 1)
            {
                return "error: no Game view (or its gizmo toggle) found";
            }
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (string n in (rigWriters ?? "").Split(','))
            {
                if (n.Trim().Length > 0)
                {
                    names.Add(n.Trim());
                }
            }
            foreach (MonoBehaviour b in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if (b.enabled && names.Contains(b.GetType().Name))
                {
                    b.enabled = false;
                    Paused.Add(b);
                }
            }
            drawCalls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            return EyeCamera() != null ? "ok paused=" + Paused.Count : "error: no CenterEyeAnchor camera";
        }

        /// <summary>Move the rig root so the eye camera sits on CaptureView_&lt;name&gt; (position + rotation).</summary>
        public static string Pose(string view)
        {
            Camera cam = EyeCamera();
            if (cam == null)
            {
                return "error: no eye camera";
            }
            Transform target = null;
            foreach (Transform t in FindViews())
            {
                if (t.name == ViewPrefix + view)
                {
                    target = t;
                }
            }
            if (target == null)
            {
                return "error: no " + ViewPrefix + view;
            }
            PlaceRig(cam.transform, target.localToWorldMatrix);
            return "ok";
        }

        /// <summary>
        /// Pose the head <paramref name="distance"/> m from a world point and <paramref name="height"/> m above it,
        /// looking at it, approaching from <paramref name="fromYaw"/> degrees (0 = from -Z looking toward +Z).
        /// </summary>
        public static string LookAt(Vector3 point, float distance, float fromYaw, float height)
        {
            Camera cam = EyeCamera();
            if (cam == null)
            {
                return "error: no eye camera";
            }
            Vector3 dir = Quaternion.Euler(0f, fromYaw, 0f) * Vector3.forward;
            Vector3 eyePos = point - dir * distance + Vector3.up * height;
            PlaceRig(cam.transform, Matrix4x4.TRS(eyePos, Quaternion.LookRotation(point - eyePos, Vector3.up), Vector3.one));
            return "ok";
        }

        /// <summary>rig' = eyeTarget * inverse(eyeLocalToRig): place the rig so the tracked head lands on the target.</summary>
        private static void PlaceRig(Transform eye, Matrix4x4 eyeTarget)
        {
            Transform rig = RigRoot(eye);
            Matrix4x4 eyeInRig = rig.worldToLocalMatrix * eye.localToWorldMatrix;
            Matrix4x4 m = eyeTarget * eyeInRig.inverse;
            rig.SetPositionAndRotation(m.GetColumn(3), Quaternion.LookRotation(m.GetColumn(2), m.GetColumn(1)));
        }

        /// <summary>
        /// One tab-separated stats line for the current pose: view, draw calls, batches, triangles (render profiler
        /// of the XR frame, includes Editor overhead), renderers and triangles inside the eye frustum.
        /// </summary>
        public static string Stats(string view)
        {
            Camera cam = EyeCamera();
            int renderers = 0;
            long tris = 0;
            if (cam != null)
            {
                GeometryUtility.CalculateFrustumPlanes(cam, Planes);
                foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                {
                    if (!r.enabled || !r.gameObject.activeInHierarchy || !GeometryUtility.TestPlanesAABB(Planes, r.bounds))
                    {
                        continue;
                    }
                    renderers++;
                    tris += Triangles(r);
                }
                tris += GrassTriangles(cam, Planes, Planes);
            }
            var sb = new StringBuilder();
            sb.Append(view).Append('\t').Append(drawCalls.Valid ? drawCalls.LastValue : -1)
              .Append('\t').Append(batches.Valid ? batches.LastValue : -1)
              .Append('\t').Append(triangles.Valid ? triangles.LastValue : -1)
              .Append('\t').Append(renderers).Append('\t').Append(tris);
            return sb.ToString();
        }

        /// <summary>
        /// Reproducible scene-geometry estimate: one instance of each selected renderer in either eye, not the
        /// per-pass submission counter. Uses the saved/predicted LOD; does not claim pixel occlusion or GPU timing.
        /// </summary>
        public static string MeshBudget(string view,bool breakdown=false)
        {
            Camera camera = EyeCamera();
            if (camera == null)
            {
                return "error: no eye camera";
            }

            Matrix4x4 leftProjection = camera.stereoEnabled
                ? camera.GetStereoProjectionMatrix(Camera.StereoscopicEye.Left) : camera.projectionMatrix;
            Matrix4x4 rightProjection = camera.stereoEnabled
                ? camera.GetStereoProjectionMatrix(Camera.StereoscopicEye.Right) : camera.projectionMatrix;
            Matrix4x4 leftView = camera.stereoEnabled
                ? camera.GetStereoViewMatrix(Camera.StereoscopicEye.Left) : camera.worldToCameraMatrix;
            Matrix4x4 rightView = camera.stereoEnabled
                ? camera.GetStereoViewMatrix(Camera.StereoscopicEye.Right) : camera.worldToCameraMatrix;
            Plane[] left = GeometryUtility.CalculateFrustumPlanes(leftProjection * leftView);
            Plane[] right = GeometryUtility.CalculateFrustumPlanes(rightProjection * rightView);
            float scale = Mathf.Max(Mathf.Abs(leftProjection[1, 1]), Mathf.Abs(rightProjection[1, 1]));
            Vector3 eye = camera.transform.position;
            var controlled = new HashSet<Renderer>();
            var selected = new HashSet<Renderer>();
            foreach (LODGroup group in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None))
            {
                if (!group.enabled)
                {
                    continue;
                }
                LOD[] lods = group.GetLODs();
                Vector3 s = group.transform.lossyScale;
                float size = group.size * Mathf.Max(Mathf.Abs(s.x), Mathf.Max(Mathf.Abs(s.y), Mathf.Abs(s.z)));
                float height = size * scale * 0.5f * QualitySettings.lodBias;
                if (!camera.orthographic)
                {
                    height /= Mathf.Max(0.001f, Vector3.Distance(eye, group.transform.TransformPoint(group.localReferencePoint)));
                }

                int tier = lods.Length;
                for (int i = Mathf.Max(0, QualitySettings.maximumLODLevel); i < lods.Length; i++)
                {
                    if (height >= lods[i].screenRelativeTransitionHeight)
                    {
                        tier = i;
                        break;
                    }
                }
                for (int i = 0; i < lods.Length; i++)
                {
                    foreach (Renderer r in lods[i].renderers)
                    {
                        if (r != null)
                        {
                            controlled.Add(r);
                            if (i == tier)
                            {
                                selected.Add(r);
                            }
                        }
                    }
                }
            }

            int count = 0;
            long coast = 0, world = 0, boat = 0, water = 0, rest = 0, particles = 0;
            var detailed=new long[8]; // survey-only: rocks, trees/scrub, turf, water, hull/oars, tower, architecture, other
            foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled || r.forceRenderingOff || r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly
                    || (camera.cullingMask & (1 << r.gameObject.layer)) == 0
                    || (controlled.Contains(r) && !selected.Contains(r))
                    || (!GeometryUtility.TestPlanesAABB(left, r.bounds) && !GeometryUtility.TestPlanesAABB(right, r.bounds)))
                {
                    continue;
                }
                if (r is ParticleSystemRenderer)
                {
                    ParticleSystem system = r.GetComponent<ParticleSystem>();
                    if (system != null)
                    {
                        particles += system.particleCount * 2L;
                    }
                    continue;
                }

                long tris = Triangles(r);
                if (tris == 0)
                {
                    continue;
                }
                count++;
                int group = BudgetGroup(r.transform);
                if (group == 1) coast += tris;
                else if (group == 2) world += tris;
                else if (group == 3) boat += tris;
                else if (group == 4) water += tris;
                else rest += tris;
                if(breakdown)detailed[LandmarkBudgetGroup(r.transform,group)]+=tris;
            }
            long fans = GrassTriangles(camera, left, right);
            world += fans;
            detailed[2] += fans;
            long total = coast + world + boat + water + rest + particles;
            if(breakdown)
                return string.Join("\t",view,count,detailed[0],detailed[1],detailed[2],detailed[3],
                    detailed[4],detailed[5],detailed[6],detailed[7],particles,total,750000L-total);
            return string.Join("\t", view, count, coast, world, boat, water, rest, particles, total, 750000L - total);
        }

        private static long GrassTriangles(Camera camera, Plane[] left, Plane[] right)
        {
            long total = 0;
            // Graphics.RenderMeshInstanced has no Renderer. Count individual fans in either eye.
            foreach (var grass in Object.FindObjectsByType<Sea1Grass>(FindObjectsSortMode.None))
            {
                if (!grass.isActiveAndEnabled || (camera.cullingMask & (1 << grass.gameObject.layer)) == 0) continue;
                int visible = 0;
                float radius = grass.blades.bounds.extents.magnitude;
                foreach (var m in grass.placements)
                {
                    if ((m.GetPosition() - camera.transform.position).sqrMagnitude > Sea1Grass.DrawDistance * Sea1Grass.DrawDistance) continue;
                    var bounds = new Bounds(m.MultiplyPoint3x4(grass.blades.bounds.center),
                        2f * radius * m.lossyScale);
                    if (GeometryUtility.TestPlanesAABB(left, bounds) || GeometryUtility.TestPlanesAABB(right, bounds)) visible++;
                }
                long tris = visible * (long)grass.blades.GetIndexCount(0) / 3;
                total += tris;
            }
            return total;
        }

        // Still an Editor geometry survey, not a submitted GPU counter. Include all authored LOD tiers and
        // renderer instances in active Sea1 (not inactive backups, canvases, or temporary particles).
        public static string MeshInventory(string scenePath)
        {
            var unique=new HashSet<Mesh>();
            long assetTriangles=0,instancedTriangles=0,staticTriangles=0;
            int renderers=0;
            foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if(r.gameObject.scene.path!=scenePath || !r.enabled || r.forceRenderingOff
                    || r.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly)continue;
                Mesh mesh=r is MeshRenderer?r.GetComponent<MeshFilter>()?.sharedMesh:(r as SkinnedMeshRenderer)?.sharedMesh;
                if(mesh==null)continue;
                long tris=Triangles(r);
                renderers++;
                instancedTriangles+=tris;
                if(r.gameObject.isStatic)staticTriangles+=tris;
                if(unique.Add(mesh))
                    for(int i=0;i<mesh.subMeshCount;i++)assetTriangles+=(long)mesh.GetIndexCount(i)/3L;
            }
            foreach (var grass in Object.FindObjectsByType<Sea1Grass>(FindObjectsSortMode.None))
            {
                if (grass.gameObject.scene.path != scenePath || !grass.isActiveAndEnabled) continue;
                long tris = grass.blades.GetIndexCount(0) / 3;
                instancedTriangles += tris * grass.placements.Length;
                if (unique.Add(grass.blades)) assetTriangles += tris;
            }
            return string.Join("\t",scenePath,renderers,unique.Count,assetTriangles,instancedTriangles,staticTriangles);
        }

        private static int LandmarkBudgetGroup(Transform t,int role)
        {
            if(role==3)return 4;
            if(role==4)return 3;
            static bool Has(string n,string bit)=>n.IndexOf(bit,StringComparison.OrdinalIgnoreCase)>=0;
            for(var item=t;item!=null;item=item.parent)
            {
                string n=item.name;
                if(Has(n,"Groundcover")||Has(n,"ledge grass"))return 2;
                if(Has(n,"Conifer") && !Has(n,"headland and open arch")||Has(n,"Bark")||Has(n,"Shrub")
                    ||Has(n,"Botanical")||Has(n,"Vegetation")||Has(n,"Scrub"))return 1;
                if(Has(n,"Ivory lighthouse and keeper cottage"))return 5;
                if(Has(n,"TidalArch")||Has(n,"BasaltHeadland")||Has(n,"ArchScree")
                    ||Has(n,"HeadlandRock")||Has(n,"RockFace")||Has(n,"LayeredRock")
                    ||Has(n,"Cliff")||Has(n,"Headland_")||Has(n,"Bedrock")||Has(n,"StackRock")
                    ||Has(n,"RockRidge")||Has(n,"CoastDressing")||Has(n,"ShoreRocks"))return 0;
                if(Has(n,"hamlet")||Has(n,"catwalk")||Has(n,"Jetty")||Has(n,"WoodHouse"))return 6;
            }
            return 7;
        }

        private static int BudgetGroup(Transform t)
        {
            while (t != null)
            {
                switch (t.name)
                {
                    case "CoastDressing": return 1;
                    case "World": return 2;
                    case "BoatRig": return 3;
                    case "Water":
                    case "WaterRipples": return 4;
                }
                t = t.parent;
            }
            return 0;
        }

        private static long Triangles(Renderer r)
        {
            Mesh mesh = null;
            if (r is MeshRenderer)
            {
                MeshFilter f = r.GetComponent<MeshFilter>();
                if (f != null)
                {
                    mesh = f.sharedMesh;
                }
            }
            else if (r is SkinnedMeshRenderer smr)
            {
                mesh = smr.sharedMesh;
            }
            if (mesh == null)
            {
                return 0;
            }
            int first = 0;
            int end = mesh.subMeshCount;
            if (r.isPartOfStaticBatch && r is MeshRenderer mr)
            {
                first = mr.subMeshStartIndex;
                end = Mathf.Min(mesh.subMeshCount, first + r.sharedMaterials.Length);
            }
            long tris = 0;
            for (int i = first; i < end; i++)
            {
                tris += (long)mesh.GetIndexCount(i) / 3;
            }
            return tris;
        }

        /// <summary>
        /// The render setup of the XR frame: "quality=&lt;level&gt; rp=&lt;pipeline asset&gt; msaa=&lt;asset samples&gt;
        /// eyeMsaa=&lt;eye texture samples&gt; scale=&lt;render scale&gt; eye=&lt;w&gt;x&lt;h&gt;". Read by reflection so the
        /// Editor assembly needs no render-pipeline reference.
        /// </summary>
        public static string RenderInfo()
        {
            object rp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            object msaa = rp != null ? rp.GetType().GetProperty("msaaSampleCount", Any)?.GetValue(rp) : null;
            object scale = rp != null ? rp.GetType().GetProperty("renderScale", Any)?.GetValue(rp) : null;
            return string.Format(CultureInfo.InvariantCulture,
                "quality={0} rp={1} msaa={2} eyeMsaa={3} scale={4} eye={5}x{6}",
                QualitySettings.names[QualitySettings.GetQualityLevel()],
                rp != null ? ((Object)rp).name : "none", msaa ?? "?",
                UnityEngine.XR.XRSettings.eyeTextureDesc.msaaSamples, scale ?? "?",
                UnityEngine.XR.XRSettings.eyeTextureWidth, UnityEngine.XR.XRSettings.eyeTextureHeight);
        }

        /// <summary>Read both uncropped XR eye slices from the same Simulator frame, without rendering a second camera.</summary>
        public static string SaveStereoPair(string path)
        {
            var displays = new List<XRDisplaySubsystem>();
            SubsystemManager.GetSubsystems(displays);
            var display = displays.Find(d => d.running);
            if (display == null || !display.GetMirrorViewBlitDesc(null, out var desc, XRMirrorViewBlitMode.SideBySide)
                || desc.blitParamsCount != 2)
            {
                return "error: no stereo mirror source";
            }
            desc.GetBlitParameter(0, out var left);
            desc.GetBlitParameter(1, out var right);
            RenderTexture eyes = left.srcTex;
            if (eyes == null || eyes != right.srcTex || eyes.volumeDepth != 2 || eyes.antiAliasing != 1
                || left.srcTexArraySlice != 0 || right.srcTexArraySlice != 1)
            {
                return "error: expected resolved XR array with left and right slices";
            }

            var previous = RenderTexture.active;
            var pixels = new Texture2D(eyes.width, eyes.height, TextureFormat.RGB24, false);
            try
            {
                for (int eye = 0; eye < 2; eye++)
                {
                    Graphics.SetRenderTarget(eyes, 0, CubemapFace.Unknown, eye);
                    pixels.ReadPixels(new Rect(0, 0, eyes.width, eyes.height), 0, 0, false);
                    File.WriteAllBytes(path + (eye == 0 ? ".left.png" : ".right.png"), pixels.EncodeToPNG());
                }
            }
            finally
            {
                RenderTexture.active = previous;
                Object.DestroyImmediate(pixels);
            }
            return "ok";
        }

        /// <summary>
        /// The non-XR reference image: a temporary mono camera (same culling, clip planes, background as the eye)
        /// rendered with the LEFT eye's view and projection matrices, cropped like the Game view's mirror of that eye,
        /// so both images frame the same content and differ only in the render path (a shader that works in the mono
        /// path but not in stereo shows up as a difference). Returns "ok keep=&lt;share of eye height&gt;" or "error: …".
        /// </summary>
        public static string RenderEyeReference(string pngPath, int width, int height)
        {
            Camera eye = EyeCamera();
            if (eye == null)
            {
                return "error: no eye camera";
            }
            if (!eye.stereoEnabled)
            {
                return "error: the eye camera is not rendering in stereo";
            }
            var go = new GameObject("XrCaptureReference") { hideFlags = HideFlags.HideAndDontSave };
            RenderTexture rt = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                Camera cam = go.AddComponent<Camera>();
                cam.CopyFrom(eye);
                cam.stereoTargetEye = StereoTargetEyeMask.None;
                cam.targetTexture = rt;
                cam.worldToCameraMatrix = eye.GetStereoViewMatrix(Camera.StereoscopicEye.Left);
                Matrix4x4 p = eye.GetStereoProjectionMatrix(Camera.StereoscopicEye.Left);
                float eyeAspect = (float)UnityEngine.XR.XRSettings.eyeTextureWidth / Math.Max(1, UnityEngine.XR.XRSettings.eyeTextureHeight);
                float keep = eyeAspect / ((float)width / height);
                if (keep < 1f)
                {
                    p.m11 /= keep;
                    p.m12 /= keep;
                }
                cam.projectionMatrix = p;
                cam.Render();
                RenderTexture prev = RenderTexture.active;
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                RenderTexture.active = prev;
                System.IO.File.WriteAllBytes(pngPath, tex.EncodeToPNG());
                return string.Format(CultureInfo.InvariantCulture, "ok keep={0:0.000}", Math.Min(1f, keep));
            }
            finally
            {
                RenderTexture.ReleaseTemporary(rt);
                Object.DestroyImmediate(tex);
                Object.DestroyImmediate(go);
            }
        }

        /// <summary>
        /// Pixel difference of two PNGs of the same size: pixels whose largest channel difference exceeds
        /// <paramref name="tolerance"/> (0–255). Returns "changed=&lt;n&gt; total=&lt;n&gt; bbox=x0,y0,x1,y1" — e.g. a UI
        /// panel must change enough pixels between hidden and shown to count as visible in XR.
        /// </summary>
        public static string Diff(string pngA, string pngB, int tolerance = 24)
        {
            var a = new Texture2D(2, 2);
            var b = new Texture2D(2, 2);
            try
            {
                if (!a.LoadImage(System.IO.File.ReadAllBytes(pngA)) || !b.LoadImage(System.IO.File.ReadAllBytes(pngB)))
                {
                    return "error: cannot read png";
                }
                if (a.width != b.width || a.height != b.height)
                {
                    return $"error: size {a.width}x{a.height} vs {b.width}x{b.height}";
                }
                Color32[] pa = a.GetPixels32();
                Color32[] pb = b.GetPixels32();
                int n = 0, x0 = int.MaxValue, y0 = int.MaxValue, x1 = -1, y1 = -1;
                for (int i = 0; i < pa.Length; i++)
                {
                    int d = Math.Max(Math.Abs(pa[i].r - pb[i].r), Math.Max(Math.Abs(pa[i].g - pb[i].g), Math.Abs(pa[i].b - pb[i].b)));
                    if (d <= tolerance)
                    {
                        continue;
                    }
                    n++;
                    int x = i % a.width, y = a.height - 1 - i / a.width;
                    x0 = Math.Min(x0, x);
                    x1 = Math.Max(x1, x);
                    y0 = Math.Min(y0, y);
                    y1 = Math.Max(y1, y);
                }
                return $"changed={n} total={pa.Length} bbox={(n > 0 ? $"{x0},{y0},{x1},{y1}" : "none")}";
            }
            finally
            {
                Object.DestroyImmediate(a);
                Object.DestroyImmediate(b);
            }
        }

        /// <summary>Close the counters, give the rig back to its writers and turn the Game view gizmos back on.</summary>
        public static string End()
        {
            if (drawCalls.Valid)
            {
                drawCalls.Dispose();
            }
            if (triangles.Valid)
            {
                triangles.Dispose();
            }
            if (batches.Valid)
            {
                batches.Dispose();
            }
            foreach (Behaviour b in Paused)
            {
                if (b != null)
                {
                    b.enabled = true;
                }
            }
            Paused.Clear();
            SetGameViewGizmos(true);
            return "ok";
        }
    }
}
