using System;
using System.Globalization;
using System.Text;
using MyVrGame.Boat;
using MyVrGame.Controls;
using MyVrGame.Rowing;
using MyVrGame.Water;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>
    /// Track A (physics): the boat + two oars prefab, tuning and event assets, physics settings (fixed step, layers),
    /// the floating crates and the scripted stroke runner of the <c>RowingPool</c> scene, from
    /// <see cref="RowingPoolLayout"/>. Called by <see cref="RowingPoolBuilder"/> with the open scene. Idempotent.
    /// The hull is the user's rowboat RowBoatEdit1 unscaled (3.42 × 1.4 m with stem and transom; user decision
    /// 2026-12-12): look = <c>Rowboat_Visual</c>, physics = a proxy cut from the same model
    /// (<see cref="HullSections"/>) in the boat frame (origin on the waterline at rest, bow +Z). The oars are two
    /// rigid bodies on the model's oarlocks; the model's own oar meshes follow them (<see cref="OarVisual"/>).
    /// <see cref="RunScenarios"/> runs the acceptance scenarios in a preview scene (tuning runs, no Play mode).
    /// </summary>
    public static class BoatBuilder
    {
        public const string PrefabPath = SceneBuilder.CodeRoot + "/Prefabs/BoatRig.prefab";
        public const string TuningDir = SceneBuilder.CodeRoot + "/Data/Tuning";
        public const string BoatTuningPath = TuningDir + "/BoatTuning.asset";
        public const string OarTuningPath = TuningDir + "/OarTuning.asset";
        public const string ModelsDir = SceneBuilder.CodeRoot + "/Art/Models/BoatPlaceholder";
        public const string HullProxyPath = ModelsDir + "/BoatHullProxy.asset";
        public const string WaterMaskMeshPath = ModelsDir + "/BoatWaterMask.asset";
        public const string WaterMaskShader = "MyVrGame/BoatWaterMask";

        /// <summary>After the boat, oars and hands (Geometry 2000), before the flow markers (AlphaTest 2450) and every
        /// water material (opaque fallback 2490, M_Water 2990).</summary>
        public const int WaterMaskQueue = 2440;
        public const string SeatAnchorPath = SceneBuilder.CodeRoot + "/Data/Anchors/BoatSeatAnchor.asset";
        public const string WaterAnchorPath = SceneBuilder.CodeRoot + "/Data/Anchors/WaterAnchor.asset";

        public const string BoatLayer = "Boat";
        public const string OarLayer = "Oar";

        /// <summary>
        /// Keel of the model below the boat frame's origin = draft at rest with 80 + 75 kg and the oars, m (computed
        /// with <see cref="HullForces"/> on the RowBoatEdit1 proxy: it displaces 158.8 kg at 0.106 m, level trim).
        /// The modeler's own waterline (0.187 m above the keel) is for a loaded boat, so the model is lifted by
        /// <see cref="ModelLift"/>; the oarlock pins of <see cref="OarTuning"/> are the model's pivots lifted with it.
        /// </summary>
        public const float DesignDraft = 0.106f;

        /// <summary>Hull mesh of the model the proxy, the keel line and the foredeck are read from (lowest LOD).</summary>
        public const string HullNode = "RB2_Boat_LOD2";

        /// <summary>Hull mesh the water mask follows (what the player sees up close).</summary>
        private const string HullNodeLod0 = "RB2_Boat_LOD0";

        // Proxy sections, stern (0) → bow (1): 10 stations × 10 points = 196 triangles before welding (limit 200).
        // The transom is raked: the first full section is 45 mm inside the aft end; the stem ends in a 0.1 m post.
        private static readonly float[] ProxyStations = { 0f, 0.10f, 0.22f, 0.34f, 0.46f, 0.58f, 0.70f, 0.80f, 0.90f, 1f };
        private const float ProxySternInset = 0.045f;
        private const float ProxyBowInset = 0.012f;
        public const string PropsLayer = "Props";

        /// <summary>Fixed step = display rate (08-architecture.md; 72 Hz), at most 2 steps per frame.</summary>
        public const float FixedStep = 1f / 72f;

        private static readonly Color PaddleWood = new Color32(0x8E, 0x6B, 0x4A, 0xFF);

        public static void Build(Scene scene, StringBuilder log)
        {
            ApplyPhysicsSettings(log);
            GameObject rig = BuildRigPrefab(log);
            rig.transform.SetPositionAndRotation(RowingPoolLayout.BoatStart, Quaternion.Euler(0f, RowingPoolLayout.BoatStartYaw, 0f));

            var runnerGo = new GameObject("RowingScenarioRunner");
            RowingScenarioRunner runner = runnerGo.AddComponent<RowingScenarioRunner>();
            BuilderUtil.SetRef(runner, "boat", rig.GetComponentInChildren<BoatBody>());
            BuilderUtil.SetRef(runner, "oars", rig.GetComponentInChildren<OarRig>());

            log.AppendLine($"boat: {PrefabPath} at {RowingPoolLayout.BoatStart}, stroke runner (off)");
        }

        /// <summary>Fixed step 1/72 s, max 2 steps per frame, layers Boat / Oar / Props (08-architecture.md).</summary>
        public static void ApplyPhysicsSettings(StringBuilder log)
        {
            // Written into ProjectSettings/TimeManager.asset itself: setting Time.fixedDeltaTime in the Editor does
            // not persist (the asset stayed at 0.02 s).
            UnityEngine.Object[] time = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TimeManager.asset");
            if (time.Length == 0)
            {
                throw new InvalidOperationException("ProjectSettings/TimeManager.asset not found: cannot set the fixed step.");
            }
            var timeSo = new SerializedObject(time[0]);
            SerializedProperty fixedStep = timeSo.FindProperty("Fixed Timestep")
                ?? throw new InvalidOperationException("TimeManager has no 'Fixed Timestep'.");
            SerializedProperty rational = fixedStep.FindPropertyRelative("m_Count");
            if (rational != null)
            {
                // Rational time: count / (numerator / denominator) seconds, in 1/141120000 s ticks (divisible by 72).
                SerializedProperty rate = fixedStep.FindPropertyRelative("m_Rate");
                long ticksPerSecond = rate.FindPropertyRelative("m_Numerator").longValue / Math.Max(1L, rate.FindPropertyRelative("m_Denominator").longValue);
                rational.longValue = ticksPerSecond / 72;
            }
            else
            {
                fixedStep.floatValue = FixedStep;
            }
            SerializedProperty maxStep = timeSo.FindProperty("Maximum Allowed Timestep");
            if (maxStep != null)
            {
                maxStep.floatValue = 2f * FixedStep;
            }
            timeSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(time[0]); // without it SaveAssets leaves the file on disk at the old step
            AssetDatabase.SaveAssets();
            Time.fixedDeltaTime = FixedStep;
            Time.maximumDeltaTime = 2f * FixedStep;

            int boat = EnsureLayer(BoatLayer);
            int oar = EnsureLayer(OarLayer, "Paddle");
            EnsureLayer(PropsLayer);
            // The oars never collide with the boat they are pinned to, nor with each other (skill vr-hands rule 4).
            Physics.IgnoreLayerCollision(boat, oar, true);
            Physics.IgnoreLayerCollision(oar, oar, true);
            log.AppendLine($"physics: fixed step 1/72 s (persisted: {Time.fixedDeltaTime:F6}), max step 2/72 s, layers {BoatLayer}/{OarLayer}/{PropsLayer}");
        }

        /// <summary>The layer called <paramref name="name"/>: existing, or <paramref name="formerName"/> renamed, or a free slot.</summary>
        private static int EnsureLayer(string name, string formerName = null)
        {
            int existing = LayerMask.NameToLayer(name);
            if (existing >= 0)
            {
                return existing;
            }
            UnityEngine.Object tagManager = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0];
            var so = new SerializedObject(tagManager);
            SerializedProperty layers = so.FindProperty("layers");
            int former = formerName != null ? LayerMask.NameToLayer(formerName) : -1;
            if (former >= 0)
            {
                layers.GetArrayElementAtIndex(former).stringValue = name;
                so.ApplyModifiedPropertiesWithoutUndo();
                return former;
            }
            for (int i = 6; i < layers.arraySize; i++)
            {
                SerializedProperty slot = layers.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(slot.stringValue))
                {
                    slot.stringValue = name;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    return i;
                }
            }
            throw new InvalidOperationException($"No free layer for '{name}'.");
        }

        /// <summary>Rewrite a tuning asset from its class defaults (the tuned values live in the class).</summary>
        private static T TuningAsset<T>(string path) where T : ScriptableObject
        {
            T asset = BuilderUtil.LoadOrCreate<T>(path);
            T defaults = ScriptableObject.CreateInstance<T>();
            string name = asset.name;
            EditorUtility.CopySerialized(defaults, asset);
            asset.name = name;
            UnityEngine.Object.DestroyImmediate(defaults);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static Mesh MeshAsset(string path, Vector3[] vertices, int[] triangles)
        {
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                BuilderUtil.EnsureFolder(ModelsDir);
                mesh = new Mesh();
                AssetDatabase.CreateAsset(mesh, path);
            }
            mesh.Clear();
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        /// <summary>
        /// Depth-only material of the water mask (<c>MyVrGame/BoatWaterMask</c>, queue <see cref="WaterMaskQueue"/>:
        /// after the opaque scene, before the water), created when missing.
        /// </summary>
        private static Material WaterMaskMaterial()
        {
            string path = RowingPoolBuilder.MaterialsDir + "/M_BoatWaterMask.mat";
            Shader shader = Shader.Find(WaterMaskShader);
            if (shader == null)
            {
                throw new InvalidOperationException($"Shader '{WaterMaskShader}' not found.");
            }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                BuilderUtil.EnsureFolder(RowingPoolBuilder.MaterialsDir);
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            mat.renderQueue = WaterMaskQueue;
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>The model of the player's boat (RowBoatEdit1), imported by <see cref="Quest3ArtBuilder"/>.</summary>
        private static GameObject BoatModel()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Quest3ArtBuilder.RowBoatEdit1ModelPath);
            if (model == null)
            {
                throw new InvalidOperationException($"{Quest3ArtBuilder.RowBoatEdit1ModelPath} not found: copy the RowBoatEdit1 package in and run ArtImportBuilder.");
            }
            return model;
        }

        /// <summary>
        /// Vertices and triangles of the mesh node <paramref name="node"/> of the boat model, in the model root's
        /// frame (+X starboard, +Y up, +Z bow; origin on the modeler's waterline).
        /// </summary>
        public static void VisualHull(GameObject model, string node, out Vector3[] vertices, out int[] triangles)
        {
            MeshFilter filter = null;
            foreach (MeshFilter mf in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.name == node)
                {
                    filter = mf;
                }
            }
            if (filter == null || filter.sharedMesh == null)
            {
                throw new InvalidOperationException($"{model.name}: no mesh node '{node}'.");
            }
            vertices = filter.sharedMesh.vertices;
            triangles = filter.sharedMesh.triangles;
            Matrix4x4 toRoot = filter.transform.localToWorldMatrix;
            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i] = toRoot.MultiplyPoint3x4(vertices[i]);
            }
        }

        /// <summary>
        /// How far the boat model is lifted into the boat frame, m: its keel ends <see cref="DesignDraft"/> under the
        /// origin. The art prefab, the hull proxy, the water mask and the oarlock pins all use this one number.
        /// </summary>
        public static float ModelLift(GameObject model)
        {
            VisualHull(model, HullNode, out Vector3[] hull, out _);
            float keel = float.MaxValue;
            foreach (Vector3 v in hull)
            {
                keel = Mathf.Min(keel, v.y);
            }
            return -keel - DesignDraft;
        }

        /// <summary>True when every edge of the mesh is shared by exactly two triangles running opposite ways.</summary>
        private static bool IsClosed(HullMesh mesh)
        {
            var edges = new System.Collections.Generic.Dictionary<long, int>();
            int[] t = mesh.Triangles;
            for (int i = 0; i < t.Length; i += 3)
            {
                for (int k = 0; k < 3; k++)
                {
                    long key = ((long)t[i + k] << 32) | (uint)t[i + (k + 1) % 3];
                    edges.TryGetValue(key, out int n);
                    edges[key] = n + 1;
                }
            }
            foreach (System.Collections.Generic.KeyValuePair<long, int> edge in edges)
            {
                long reverse = ((edge.Key & 0xFFFFFFFFL) << 32) | (edge.Key >> 32);
                if (edge.Value != 1 || !edges.TryGetValue(reverse, out int back) || back != 1)
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// The hull proxy in the boat frame, cut from the visual hull (<see cref="HullSections.Proxy"/>) and lifted
        /// with it, so buoyancy, drag and the collider are the boat the player sees. Checked: closed, outward,
        /// ≤ 200 triangles, as long and wide as the visual hull, and afloat at <see cref="DesignDraft"/> with the
        /// tuned mass (the pins and the waterline depend on it).
        /// </summary>
        private static Mesh BuildHullProxy(BoatTuning tuning, OarTuning oarTuning, StringBuilder log)
        {
            GameObject model = BoatModel();
            VisualHull(model, HullNode, out Vector3[] hull, out int[] hullTriangles);
            HullSections.Proxy(hull, hullTriangles, ProxyStations, ProxySternInset, ProxyBowInset, out Vector3[] vertices, out int[] triangles);
            float lift = ModelLift(model);
            var bounds = new Bounds();
            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i] = new Vector3(vertices[i].x, vertices[i].y + lift, vertices[i].z);
                if (i == 0) { bounds = new Bounds(vertices[i], Vector3.zero); } else { bounds.Encapsulate(vertices[i]); }
            }
            var visual = new Bounds();
            for (int i = 0; i < hull.Length; i++)
            {
                if (i == 0) { visual = new Bounds(hull[i], Vector3.zero); } else { visual.Encapsulate(hull[i]); }
            }
            HullMesh welded = HullMesh.FromArrays(vertices, triangles);
            if (welded.TriangleCount > 200 || welded.Volume() <= 0f || !IsClosed(welded))
            {
                throw new InvalidOperationException($"hull proxy: {welded.TriangleCount} triangles (≤ 200), volume {welded.Volume():F3} m³ (must be closed, outward).");
            }
            Vector3 size = visual.size;
            if (Mathf.Abs(size.x - bounds.size.x) > 0.05f || Mathf.Abs(size.z - bounds.size.z) > 0.1f || Mathf.Abs(size.y - bounds.size.y) > 0.05f
                || Mathf.Abs(bounds.min.y + DesignDraft) > 0.002f)
            {
                throw new InvalidOperationException($"hull proxy {bounds.size.ToString("F2")} (keel {bounds.min.y:F3}) does not match the RowBoatEdit1 hull {size.ToString("F2")} with its keel at −{DesignDraft:F3}.");
            }
            // Afloat at the design waterline: the water of the boat frame is y = 0.
            var forces = new HullForces(welded);
            forces.Compute(Vector3.zero, Quaternion.identity, tuning.CenterOfMass, Vector3.zero, Vector3.zero, WaterQuery.Flat(0f), 0f,
                tuning.ToHullDrag(), out HullResult rest);
            float afloat = tuning.Mass + 2f * oarTuning.Mass;
            float displaced = rest.SubmergedVolume * 1000f;
            if (Mathf.Abs(displaced - afloat) > 0.05f * afloat) // same 5 % as BoatRigGeometryTests
            {
                throw new InvalidOperationException($"hull proxy displaces {displaced:F1} kg at DesignDraft {DesignDraft:F3} m but the boat and oars weigh {afloat:F1} kg: DesignDraft (and the OarTuning pin height with it) is wrong for this hull.");
            }
            Mesh proxy = MeshAsset(HullProxyPath, welded.Vertices, welded.Triangles);
            log.AppendLine($"boat: hull proxy {welded.TriangleCount} triangles, {welded.Volume():F3} m³, size {bounds.size.ToString("F2")} (visual hull {size.ToString("F2")}), z {bounds.min.z:F3} … {bounds.max.z:F3}, keel at −{DesignDraft:F3}; at the design waterline it displaces {displaced:F1} kg (afloat {afloat:F1} kg), wetted {rest.WettedArea:F3} m², pitch torque {rest.Torque.x:F1} N·m");
            return proxy;
        }

        /// <summary>
        /// Lid of the water mask from the visual hull itself: per station along the boat, the hull's outer half-beam
        /// a little under the lowest point of the gunwale, pulled in by <paramref name="inset"/> (just inside the
        /// 25–30 mm planking, so no water is masked outside the boat; seen from inside the boat the gap is hidden by
        /// the flared sides). Boat frame.
        /// </summary>
        private static void WaterMaskLid(out Vector3[] vertices, out int[] triangles, float inset = 0.045f)
        {
            GameObject model = BoatModel();
            VisualHull(model, HullNodeLod0, out Vector3[] hull, out int[] hullTriangles);
            float lift = ModelLift(model);
            float maxY = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
            for (int i = 0; i < hull.Length; i++)
            {
                maxY = Mathf.Max(maxY, hull[i].y);
                minZ = Mathf.Min(minZ, hull[i].z);
                maxZ = Mathf.Max(maxZ, hull[i].z);
            }
            const int stations = 13;
            // Inside the transom, and short of the stem where the hull closes under the foredeck.
            float from = minZ + 0.08f, to = maxZ - 0.30f;
            float sheer = float.MaxValue;
            for (int s = 0; s < stations; s++)
            {
                float z = Mathf.Lerp(from, to, s / (stations - 1f));
                for (float y = maxY; y > maxY - 0.5f; y -= 0.005f)
                {
                    if (HullSections.HalfBeam(hull, hullTriangles, y, z) > 0.1f)
                    {
                        sheer = Mathf.Min(sheer, y);
                        break;
                    }
                }
            }
            if (sheer > maxY)
            {
                throw new InvalidOperationException($"{model.name}: no gunwale found on '{HullNodeLod0}' for the water mask.");
            }
            float lidY = sheer - 0.05f;
            vertices = new Vector3[stations * 2];
            for (int s = 0; s < stations; s++)
            {
                float z = Mathf.Lerp(from, to, s / (stations - 1f));
                float half = Mathf.Max(0f, HullSections.HalfBeam(hull, hullTriangles, lidY, z) - inset);
                vertices[s * 2] = new Vector3(-half, lidY + lift, z);
                vertices[s * 2 + 1] = new Vector3(half, lidY + lift, z);
            }
            triangles = new int[(stations - 1) * 6];
            int t = 0;
            for (int i = 0; i < stations - 1; i++)
            {
                int p0 = i * 2, s0 = i * 2 + 1, p1 = (i + 1) * 2, s1 = (i + 1) * 2 + 1;
                triangles[t++] = p0; triangles[t++] = s1; triangles[t++] = s0;
                triangles[t++] = p0; triangles[t++] = p1; triangles[t++] = s1;
            }
        }

        private static OarBody BuildOar(Transform root, string name, BoatSide side, OarTuning tuning, WaterAnchor waterAnchor,
            BladeEnteredWaterEventChannel entered, StrokeCompletedEventChannel completed, Transform boat)
        {
            var go = new GameObject(name) { layer = LayerMask.NameToLayer(OarLayer) };
            go.transform.SetParent(root, false);
            OarGeometry g = tuning.Geometry(side == BoatSide.Right ? 1f : -1f);
            go.transform.SetPositionAndRotation(boat.TransformPoint(g.Pin),
                boat.rotation * OarMath.Rotation(g.Side, tuning.RestSweep, tuning.RestLift));
            Rigidbody body = go.AddComponent<Rigidbody>();
            body.mass = tuning.Mass;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            // Outboard only (rocks, buoys, crates); the inboard part lives inside the boat it never collides with.
            float shaftLength = tuning.Outboard - tuning.BladeLength - 0.25f;
            CapsuleCollider shaft = go.AddComponent<CapsuleCollider>();
            shaft.direction = 1;
            shaft.radius = 0.02f;
            shaft.height = shaftLength;
            shaft.center = new Vector3(0f, -(0.25f + shaftLength * 0.5f), 0f);
            BoxCollider blade = go.AddComponent<BoxCollider>();
            blade.size = new Vector3(tuning.BladeWidth, tuning.BladeLength, 0.016f);
            blade.center = new Vector3(0f, -(tuning.Outboard - tuning.BladeLength * 0.5f), 0f);
            OarBody oar = go.AddComponent<OarBody>();
            BuilderUtil.SetRef(oar, "tuning", tuning);
            BuilderUtil.SetRef(oar, "waterAnchor", waterAnchor);
            BuilderUtil.SetRef(oar, "bladeEnteredWater", entered);
            BuilderUtil.SetRef(oar, "strokeCompleted", completed);
            var so = new SerializedObject(oar);
            so.FindProperty("side").enumValueIndex = (int)side;
            so.ApplyModifiedPropertiesWithoutUndo();

            // No handle ball (user request 2026-12-12: "remove the two lumps at the oar ends"); OarHandleMarker is
            // kept, unused. The old material is deleted so nothing references it.
            AssetDatabase.DeleteAsset(RowingPoolBuilder.MaterialsDir + "/M_HandleMarker.mat");
            return oar;
        }

        private static Transform FindDeep(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == name)
                {
                    return t;
                }
            }
            throw new InvalidOperationException($"'{name}' missing under {root.name}.");
        }

        private static void ApplyWetWood(GameObject rig)
        {
            const string path = TuningDir + "/WetWood.asset";
            var material = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
            if (material == null)
            {
                material = new PhysicsMaterial("WetWood");
                AssetDatabase.CreateAsset(material, path);
            }
            material.staticFriction = material.dynamicFriction = .08f;
            material.bounciness = 0f;
            material.frictionCombine = material.bounceCombine = PhysicsMaterialCombine.Minimum;
            EditorUtility.SetDirty(material);
            foreach (Collider part in rig.GetComponentsInChildren<Collider>(true))
            {
                if (part.GetComponent<BoatBody>() != null || part.GetComponent<OarBody>() != null)
                    part.sharedMaterial = material;
            }
        }

        private static GameObject BuildRigPrefab(StringBuilder log)
        {
            PlayerRowingVisualBuilder.ImportModels();
            var boatTuning = TuningAsset<BoatTuning>(BoatTuningPath);
            var oarTuning = TuningAsset<OarTuning>(OarTuningPath);
            var waterAnchor = BuilderUtil.LoadOrCreate<WaterAnchor>(WaterAnchorPath);
            var seatAnchor = BuilderUtil.LoadOrCreate<BoatSeatAnchor>(SeatAnchorPath);
            var inputAnchor = BuilderUtil.LoadOrCreate<InputGatewayAnchor>(RigBuilder.InputAnchorPath);
            var collided = BuilderUtil.LoadOrCreate<BoatCollidedEventChannel>(SceneBuilder.EventsDir + "/BoatCollided.asset");
            var entered = BuilderUtil.LoadOrCreate<BladeEnteredWaterEventChannel>(SceneBuilder.EventsDir + "/BladeEnteredWater.asset");
            var completed = BuilderUtil.LoadOrCreate<StrokeCompletedEventChannel>(SceneBuilder.EventsDir + "/StrokeCompleted.asset");

            // Superseded generated assets of the single paddle and the placeholder hull (git keeps them).
            foreach (string stale in new[]
                     {
                         TuningDir + "/PaddleTuning.asset", RowingPoolBuilder.MaterialsDir + "/M_PaddlePlaceholder.mat",
                         RowingPoolBuilder.MaterialsDir + "/M_BoatPlaceholder.mat", ModelsDir + "/BoatHullVisual.asset",
                     })
            {
                if (AssetDatabase.LoadMainAssetAtPath(stale) != null)
                {
                    AssetDatabase.DeleteAsset(stale);
                    log.AppendLine("boat: removed superseded " + stale);
                }
            }

            Mesh proxy = BuildHullProxy(boatTuning, oarTuning, log);
            var boatArt = AssetDatabase.LoadAssetAtPath<GameObject>(ArtImportBuilder.RowboatVisualPrefab);
            if (boatArt == null)
            {
                throw new InvalidOperationException($"{ArtImportBuilder.RowboatVisualPrefab} not found: run ArtImportBuilder (SceneBuilder.BuildAll runs it first).");
            }

            // The oarlock pins are the model's oar pivots (02-gameplay.md Numbers), in the boat frame.
            GameObject model = BoatModel();
            var modelLift = new Vector3(0f, ModelLift(model), 0f);
            OarGeometry starboard = oarTuning.Geometry(1f);
            Vector3 modelPin = FindDeep(model.transform, "RB2_Oar_R").position + modelLift;
            if ((modelPin - starboard.Pin).magnitude > 0.005f)
            {
                throw new InvalidOperationException($"OarTuning pin {starboard.Pin.ToString("F3")} is not the model's RB2_Oar_R pivot in the boat frame {modelPin.ToString("F3")}.");
            }
            // The model's rower point: on the centre line, sitting on the floor boards. It is modelled for a rower who
            // faces the stern (0.46 m bow-side of the pins); the game rows facing the bow (02-gameplay.md "Rowing"),
            // so the seat keeps its documented place aft of the pins and takes only the height from the model.
            Vector3 rowerPoint = FindDeep(model.transform, "RB2_Rower_Point").position + modelLift;
            if (Mathf.Abs(rowerPoint.x) > 0.01f)
            {
                throw new InvalidOperationException($"RB2_Rower_Point {rowerPoint.ToString("F3")} is not on the boat's centre line.");
            }

            var root = new GameObject("BoatRig");

            // Boat body.
            var boatGo = new GameObject("Boat") { layer = LayerMask.NameToLayer(BoatLayer) };
            boatGo.transform.SetParent(root.transform, false);
            Rigidbody boatBody = boatGo.AddComponent<Rigidbody>();
            boatBody.mass = boatTuning.Mass;
            boatBody.useGravity = false;
            boatBody.interpolation = RigidbodyInterpolation.Interpolate; // RigFollower copies the interpolated pose
            boatBody.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            MeshCollider hullCollider = boatGo.AddComponent<MeshCollider>();
            hullCollider.sharedMesh = proxy;
            hullCollider.convex = true;
            BoatBody body = boatGo.AddComponent<BoatBody>();
            BuilderUtil.SetRef(body, "tuning", boatTuning);
            BuilderUtil.SetRef(body, "hullProxy", proxy);
            BuilderUtil.SetRef(body, "waterAnchor", waterAnchor);
            BoatBumper bumper = boatGo.AddComponent<BoatBumper>();
            BuilderUtil.SetRef(bumper, "tuning", boatTuning);
            BuilderUtil.SetRef(bumper, "boatCollided", collided);
            var bumperSo = new SerializedObject(bumper);
            // Outline of the 3.42 × 1.4 m hull seen from above (gunwale half-beams of the proxy sections), at the
            // waterline height: stem tip, transom, widest beam, bow and stern quarters.
            Vector3[] probes =
            {
                new Vector3(0f, 0f, RowingScenarios.BowAhead), new Vector3(0f, 0f, -1.60f),
                new Vector3(0.70f, 0f, 0f), new Vector3(-0.70f, 0f, 0f),
                new Vector3(0.47f, 0f, 1.13f), new Vector3(-0.47f, 0f, 1.13f),
                new Vector3(0.63f, 0f, -1.2f), new Vector3(-0.63f, 0f, -1.2f),
            };
            SerializedProperty probesProp = bumperSo.FindProperty("probes");
            probesProp.arraySize = probes.Length;
            for (int i = 0; i < probes.Length; i++)
            {
                probesProp.GetArrayElementAtIndex(i).vector3Value = probes[i];
            }
            bumperSo.FindProperty("obstacles").intValue = (1 << 0) | (1 << LayerMask.NameToLayer(PropsLayer));
            bumperSo.ApplyModifiedPropertiesWithoutUndo();

            // The user's boat model (Rowboat_Visual: RowBoatEdit1 unscaled, keel DesignDraft under the origin),
            // nested so a rebuilt art prefab updates the boat. Visual only: the hull proxy above
            // stays the collider and the buoyancy shape.
            var visualGo = (GameObject)PrefabUtility.InstantiatePrefab(boatArt);
            visualGo.name = "Visual";
            visualGo.transform.SetParent(boatGo.transform, false);
            foreach (Collider c in visualGo.GetComponentsInChildren<Collider>(true))
            {
                if (c.enabled)
                {
                    throw new InvalidOperationException($"{ArtImportBuilder.RowboatVisualPrefab}: collider '{c.name}' would join the boat's compound collider.");
                }
            }

            // Water mask: a depth-only lid just under the gunwale, so the water surface does not show inside the open
            // hull. Renderer only: no collider, no shadows.
            WaterMaskLid(out Vector3[] lidVertices, out int[] lidTriangles);
            var maskGo = new GameObject("WaterMask");
            maskGo.transform.SetParent(boatGo.transform, false);
            maskGo.AddComponent<MeshFilter>().sharedMesh = MeshAsset(WaterMaskMeshPath, lidVertices, lidTriangles);
            MeshRenderer maskRenderer = maskGo.AddComponent<MeshRenderer>();
            maskRenderer.sharedMaterial = WaterMaskMaterial();
            maskRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            maskRenderer.receiveShadows = false;
            maskRenderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            maskRenderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;

            // Seat: on the centreline, 0.35 m aft of the oarlock pins (02-gameplay.md Numbers), at the height of the
            // model's rower point; the eye height comes from the water level (0.9 m), not from this transform.
            var seatGo = new GameObject("Seat");
            seatGo.transform.SetParent(boatGo.transform, false);
            seatGo.transform.localPosition = new Vector3(0f, rowerPoint.y, starboard.Pin.z - SeatAftOfPins);
            BoatSeat seat = seatGo.AddComponent<BoatSeat>();
            BuilderUtil.SetRef(seat, "anchor", seatAnchor);
            BuilderUtil.SetRef(seat, "boat", boatGo.transform);
            var seatSo = new SerializedObject(seat);
            seatSo.FindProperty("waterLevel").floatValue = RowingPoolLayout.WaterLevel;
            seatSo.FindProperty("eyeHeightAboveWater").floatValue = RowingPoolLayout.EyeHeight;
            // Stem tip brought down to the waterline (the hull outline's foremost point), for stepping ashore
            // (02-gameplay.md 4b).
            seatSo.FindProperty("bowLocal").vector3Value = new Vector3(0f, 0f, RowingScenarios.BowAhead);
            seatSo.ApplyModifiedPropertiesWithoutUndo();

            // Oars: sibling bodies, never children of the boat body (skill vr-hands: tools on joints).
            OarBody left = BuildOar(root.transform, "Oar_Left", BoatSide.Left, oarTuning, waterAnchor, entered, completed, boatGo.transform);
            OarBody right = BuildOar(root.transform, "Oar_Right", BoatSide.Right, oarTuning, waterAnchor, entered, completed, boatGo.transform);
            OarRig oarRig = root.AddComponent<OarRig>();
            BuilderUtil.SetRef(oarRig, "tuning", oarTuning);
            BuilderUtil.SetRef(oarRig, "boat", body);
            BuilderUtil.SetRef(oarRig, "seat", seat);
            BuilderUtil.SetRef(oarRig, "leftOar", left);
            BuilderUtil.SetRef(oarRig, "rightOar", right);
            BuilderUtil.SetRef(oarRig, "inputAnchor", inputAnchor);
            // Rowing Easy / Realistic from the settings menu (06-ui-ux.md).
            RowingSettingsApplier rowingSettings = root.AddComponent<RowingSettingsApplier>();
            BuilderUtil.SetRef(rowingSettings, "settings", BuilderUtil.LoadOrCreate<MyVrGame.Core.Settings.GameSettingsAnchor>(RigBuilder.SettingsAnchorPath));
            BuilderUtil.SetRef(rowingSettings, "oars", oarRig);

            // The visible player oars use the same physics shafts and remain noncolliding.
            // Knocks: the oar on a rock → that hand; the hull on something → both hands.
            var hapticChannel = AssetDatabase.LoadAssetAtPath<HapticRequestEventChannel>(RigBuilder.Channel("HapticRequested"));
            foreach (OarBody o in new[] { left, right })
            {
                OarImpactHaptics impact = o.gameObject.AddComponent<OarImpactHaptics>();
                BuilderUtil.SetRef(impact, "oar", o);
                BuilderUtil.SetRef(impact, "rig", oarRig);
                BuilderUtil.SetRef(impact, "hapticRequested", hapticChannel);
                BuilderUtil.SetRef(impact, "boatCollided", collided);
            }

            PlayerRowingVisualBuilder.InstallOars(root.transform,left,right,log);
            BowLanternBuilder.Install(boatGo.transform);
            ApplyWetWood(root);

            BuilderUtil.EnsureFolder(SceneBuilder.CodeRoot + "/Prefabs");
            PrefabUtility.SaveAsPrefabAssetAndConnect(root, PrefabPath, InteractionMode.AutomatedAction);
            log.AppendLine($"boat: prefab {PrefabPath} (2 oars on pins {starboard.Pin.ToString("F3")} mirrored = model pivot {modelPin.ToString("F3")}, seat {seatGo.transform.localPosition.ToString("F2")}, model rower point {rowerPoint.ToString("F2")}, tuning rewritten from class defaults)");
            return root;
        }

        /// <summary>Seat (eye point) aft of the oarlock pins, m (02-gameplay.md Numbers).</summary>
        public const float SeatAftOfPins = 0.35f;

        // ------------------------------------------------------------------ tuning runs (no Play mode)

        /// <summary>
        /// Run the acceptance scenarios in a preview scene (its own physics scene) and return the result table.
        /// <paramref name="overrides"/>: <c>;</c>-separated <c>boat.field=value</c>, <c>oar.field=value</c>
        /// (serialized field of the tuning assets, <c>.x/.y/.z</c> for vectors) and <c>run=name,name</c> (rest, one,
        /// normal, hard, oneoar, pivot, coast, closed, stability, collision, waves, current, timestep, cost, easyone,
        /// easycruise, easyhard, easyhand, replay:&lt;recording&gt;[:realistic], trace,
        /// tracehard, traceone, tracepivot; default all but the traces). Assets are not changed.
        /// </summary>
        public static string RunScenarios(string overrides)
        {
            var boatTuning = ScriptableObject.CreateInstance<BoatTuning>();
            var oarTuning = ScriptableObject.CreateInstance<OarTuning>();
            string run = "rest,one,normal,hard,oneoar,pivot,coast,closed,stability,collision,waves,current,timestep,cost,easyone,easycruise,easyhard,easyhand,easyreverse,easybrake";
            foreach (string raw in (overrides ?? string.Empty).Split(';'))
            {
                string entry = raw.Trim();
                if (entry.Length == 0)
                {
                    continue;
                }
                int eq = entry.IndexOf('=');
                string key = entry.Substring(0, eq).Trim();
                string value = entry.Substring(eq + 1).Trim();
                if (key == "run")
                {
                    run = value;
                }
                else if (key.StartsWith("boat."))
                {
                    SetSerialized(boatTuning, key.Substring(5), value);
                }
                else if (key.StartsWith("oar."))
                {
                    SetSerialized(oarTuning, key.Substring(4), value);
                }
                else
                {
                    throw new ArgumentException("Unknown override " + key);
                }
            }

            var log = new StringBuilder();
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Scene scene = EditorSceneManager.NewPreviewScene();
            try
            {
                Func<Scene, RowingScenarioRig> makeIn = (Scene target) =>
                {
                    foreach (GameObject old in target.GetRootGameObjects())
                    {
                        UnityEngine.Object.DestroyImmediate(old);
                    }
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, target);
                    // Off the origin and turned: nothing may depend on the world axes.
                    instance.transform.SetPositionAndRotation(new Vector3(7f, 0f, -3f), Quaternion.Euler(0f, 25f, 0f));
                    // The rigidbodies must be where the transforms are before the first measured step.
                    Physics.SyncTransforms();
                    instance.GetComponentInChildren<BoatBody>().SetTuning(boatTuning);
                    BuilderUtil.SetRef(instance.GetComponentInChildren<BoatBumper>(), "tuning", boatTuning);
                    BuilderUtil.SetRef(instance.GetComponentInChildren<OarRig>(), "tuning", oarTuning);
                    foreach (OarBody oar in instance.GetComponentsInChildren<OarBody>())
                    {
                        BuilderUtil.SetRef(oar, "tuning", oarTuning);
                    }
                    return RowingScenarioRig.Create(instance, target.GetPhysicsScene(), 0f);
                };
                Func<RowingScenarioRig> make = () => makeIn(scene);
                foreach (string name in run.Split(','))
                {
                    switch (name.Trim())
                    {
                        case "rest": RowingScenarios.RestDraft(make(), log); break;
                        case "one": RowingScenarios.OneStroke(make(), log); break;
                        case "normal": RowingScenarios.Both(make(), log, RowingStrokeKind.Normal, 60f, RowingScenarios.Dt, true, out _); break;
                        case "hard": RowingScenarios.Both(make(), log, RowingStrokeKind.Hard, 60f, RowingScenarios.Dt, true, out _); break;
                        case "oneoar": RowingScenarios.OneOar(make(), log); break;
                        case "pivot": RowingScenarios.Pivot(make(), log); break;
                        case "coast": RowingScenarios.CoastDown(make(), log); break;
                        case "closed": RowingScenarios.ClosedSystem(make(), log); break;
                        case "stability": RowingScenarios.Stability(make(), log); break;
                        case "collision": RowingScenarios.Collision(make(), log, 6f); break;
                        case "waves":
                        {
                            var set = ScriptableObject.CreateInstance<WaveSet>();
                            set.Configure(WaterSurfaceBuilder.LagoonWaves);
                            RowingScenarios.RestOnWaves(make(), log, new WaterQuery(new WaveSampler(set), new ConstantWaterLevel(0f), null), 70f);
                            UnityEngine.Object.DestroyImmediate(set);
                            break;
                        }
                        case "current": RowingScenarios.CurrentOnly(make(), log, new CurrentField(0f, 3f, 6f, 0.6f, -1000f, 1000f), -6f); break;
                        case "timestep":
                        {
                            // Two rigs alive at once: the second gets its own preview scene (own physics scene).
                            Scene second = EditorSceneManager.NewPreviewScene();
                            try
                            {
                                RowingScenarios.Timestep(make(), makeIn(second), log);
                            }
                            finally
                            {
                                EditorSceneManager.ClosePreviewScene(second);
                            }
                            break;
                        }
                        case "cost": RowingScenarios.Cost(make(), log); break;
                        case "easyone": RowingScenarios.EasyOnePush(make(), log); break;
                        case "easycruise": RowingScenarios.EasyCruise(make(), log); break;
                        case "easyhard": RowingScenarios.EasyHard(make(), log); break;
                        case "easyhand": RowingScenarios.EasyOneHand(make(), log); break;
                        case "easyreverse": RowingScenarios.EasyReverse(make(), log); break;
                        case "easybrake": RowingScenarios.EasyBrake(make(), log); break;
                        case "trace": Trace(make(), log, RowingStroke.Normal(), 4.2f); break;
                        case "tracehard": Trace(make(), log, RowingStroke.Hard(), 4f); break;
                        case "traceone": Trace(make(), log, RowingStroke.OneOar(BoatSide.Right), 4.2f); break;
                        case "tracepivot": Trace(make(), log, RowingStroke.Pivot(BoatSide.Right), 4.2f); break;
                        default:
                            if (name.Trim().StartsWith("replay:"))
                            {
                                // replay:<recording>[:realistic] — hands recorded by HandRecordingTool.
                                string[] parts = name.Trim().Split(':');
                                var style = parts.Length > 2 && parts[2] == "realistic" ? MyVrGame.Core.Settings.RowingStyle.Realistic : MyVrGame.Core.Settings.RowingStyle.Easy;
                                RowingScenarios.Replay(make(), log, Recording.HandRecordingTool.Load(parts[1]), style, parts[1]);
                                break;
                            }
                            throw new ArgumentException("Unknown scenario " + name);
                    }
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
                UnityEngine.Object.DestroyImmediate(boatTuning);
                UnityEngine.Object.DestroyImmediate(oarTuning);
            }
            return log.ToString();
        }

        /// <summary>Print the state of one scripted run every 4 steps (diagnosis of a failing scenario).</summary>
        private static void Trace(RowingScenarioRig rig, StringBuilder log, RowingStroke pattern, float seconds)
        {
            RowingScenarios.Settle(rig);
            rig.Begin(pattern);
            int n = Mathf.RoundToInt(seconds * 72f);
            for (int i = 0; i < n; i++)
            {
                rig.Step(RowingScenarios.Dt);
                if (i % 4 != 0)
                {
                    continue;
                }
                rig.Oars.Angles(Hand.Right, out float sweep, out float lift);
                Vector3 f = Quaternion.Inverse(rig.Boat.Body.rotation) * rig.Right.BladeForce;
                Vector3 fl = Quaternion.Inverse(rig.Boat.Body.rotation) * rig.Left.BladeForce;
                log.AppendLine(string.Format(CultureInfo.InvariantCulture,
                    "t={0:F2} {1,-7} slip={2:F2} want=({3:F1},{4:F1}) is=({5:F1},{6:F1}) sub={7:F2} FR=({8:F0},{9:F0},{10:F0}) FL=({11:F0},{12:F0},{13:F0}) sep={14:F0}/{15:F0}mm hand={16:F0}/{17:F0}N pin={18:F1}mm v={19:F3} yaw={20:F1} roll={21:F2} pitch={22:F2}",
                    i / 72f, rig.Script.CurrentPhase(Hand.Right), rig.Script.Slip(Hand.Right),
                    rig.Script.Sweep(Hand.Right) * Mathf.Rad2Deg, rig.Script.Lift(Hand.Right) * Mathf.Rad2Deg,
                    sweep * Mathf.Rad2Deg, lift * Mathf.Rad2Deg, rig.Right.Submerged, f.x, f.y, f.z, fl.x, fl.y, fl.z,
                    rig.Oars.Separation(Hand.Left) * 1000f, rig.Oars.Separation(Hand.Right) * 1000f,
                    rig.Oars.HandForce(Hand.Left), rig.Oars.HandForce(Hand.Right),
                    Mathf.Max(rig.Oars.PinDrift(Hand.Left), rig.Oars.PinDrift(Hand.Right)) * 1000f,
                    rig.Boat.ForwardSpeed, rig.Boat.YawRate, rig.Boat.Roll, rig.Boat.Pitch));
            }
        }


        private static void SetSerialized(UnityEngine.Object target, string path, string value)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(path);
            if (p == null)
            {
                throw new ArgumentException($"{target.GetType().Name} has no serialized field '{path}'.");
            }
            switch (p.propertyType)
            {
                case SerializedPropertyType.Float: p.floatValue = float.Parse(value, CultureInfo.InvariantCulture); break;
                case SerializedPropertyType.Integer: p.intValue = int.Parse(value, CultureInfo.InvariantCulture); break;
                case SerializedPropertyType.Boolean: p.boolValue = bool.Parse(value); break;
                default: throw new ArgumentException($"Field '{path}' is not a number or a flag.");
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
