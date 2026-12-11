using System;
using System.Globalization;
using System.Reflection;
using System.Text;
using MyVrGame.Boat;
using MyVrGame.Paddle;
using MyVrGame.Water;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>
    /// Track A (physics): the boat + paddle prefab, tuning and event assets, physics settings (fixed step, layers),
    /// the floating crates and the scripted stroke runner of the <c>RowingPool</c> scene, from
    /// <see cref="RowingPoolLayout"/>. Called by <see cref="RowingPoolBuilder"/> with the open scene. Idempotent.
    /// The hull is the procedural 3.0 × 0.85 m placeholder (<see cref="HullMesh.Canoe"/>) for both the look and the
    /// physics proxy until the user's boat model has the design size.
    /// <see cref="RunScenarios"/> runs the acceptance scenarios in a preview scene (tuning runs, no Play mode).
    /// </summary>
    public static class BoatBuilder
    {
        public const string PrefabPath = SceneBuilder.CodeRoot + "/Prefabs/BoatRig.prefab";
        public const string TuningDir = SceneBuilder.CodeRoot + "/Data/Tuning";
        public const string BoatTuningPath = TuningDir + "/BoatTuning.asset";
        public const string PaddleTuningPath = TuningDir + "/PaddleTuning.asset";
        public const string ModelsDir = SceneBuilder.CodeRoot + "/Art/Models/BoatPlaceholder";
        public const string HullProxyPath = ModelsDir + "/BoatHullProxy.asset";
        public const string HullVisualPath = ModelsDir + "/BoatHullVisual.asset";
        public const string WaterMaskMeshPath = ModelsDir + "/BoatWaterMask.asset";
        public const string WaterMaskShader = "MyVrGame/BoatWaterMask";

        /// <summary>After the boat, paddle and hands (Geometry 2000), before the flow markers (AlphaTest 2450) and every
        /// water material (opaque fallback 2490, M_Water 2990).</summary>
        public const int WaterMaskQueue = 2440;
        public const string SeatAnchorPath = SceneBuilder.CodeRoot + "/Data/Anchors/BoatSeatAnchor.asset";
        public const string WaterAnchorPath = SceneBuilder.CodeRoot + "/Data/Anchors/WaterAnchor.asset";

        public const string BoatLayer = "Boat";
        public const string PaddleLayer = "Paddle";
        public const string PropsLayer = "Props";

        /// <summary>Fixed step = display rate (08-architecture.md; 72 Hz), at most 2 steps per frame.</summary>
        public const float FixedStep = 1f / 72f;

        private static readonly Color Wood = new Color32(0x7A, 0x5A, 0x3C, 0xFF);
        private static readonly Color PaddleWood = new Color32(0x8E, 0x6B, 0x4A, 0xFF);

        public static void Build(Scene scene, StringBuilder log)
        {
            ApplyPhysicsSettings(log);
            GameObject rig = BuildRigPrefab(log);
            rig.transform.SetPositionAndRotation(RowingPoolLayout.BoatStart, Quaternion.Euler(0f, RowingPoolLayout.BoatStartYaw, 0f));

            var runnerGo = new GameObject("StrokeScenarioRunner");
            StrokeScenarioRunner runner = runnerGo.AddComponent<StrokeScenarioRunner>();
            BuilderUtil.SetRef(runner, "boat", rig.GetComponentInChildren<BoatBody>());
            BuilderUtil.SetRef(runner, "grip", rig.GetComponentInChildren<PaddleGrip>());

            var waterAnchor = BuilderUtil.LoadOrCreate<WaterAnchor>(WaterAnchorPath);
            Material crateMaterial = RowingPoolBuilder.LitMaterial("M_CrateWood", new Color32(0x6B, 0x55, 0x40, 0xFF), 0.85f);
            var crates = new GameObject("Crates");
            for (int i = 0; i < RowingPoolLayout.Crates.Length; i++)
            {
                GameObject crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
                crate.name = "Crate_" + i;
                crate.layer = LayerMask.NameToLayer(PropsLayer);
                crate.transform.SetParent(crates.transform, false);
                crate.transform.position = RowingPoolLayout.Crates[i] + new Vector3(0f, 0.2f, 0f);
                crate.transform.localScale = Vector3.one * 0.5f;
                crate.GetComponent<MeshRenderer>().sharedMaterial = crateMaterial;
                Rigidbody body = crate.AddComponent<Rigidbody>();
                body.mass = 12f;
                body.interpolation = RigidbodyInterpolation.Interpolate;
                FloatingProp prop = crate.AddComponent<FloatingProp>();
                BuilderUtil.SetRef(prop, "waterAnchor", waterAnchor);
            }
            log.AppendLine($"boat: {PrefabPath} at {RowingPoolLayout.BoatStart}, {RowingPoolLayout.Crates.Length} crates, stroke runner (off)");
        }

        /// <summary>Fixed step 1/72 s, max 2 steps per frame, layers Boat / Paddle / Props (08-architecture.md).</summary>
        public static void ApplyPhysicsSettings(StringBuilder log)
        {
            // In the Editor (not playing) these write the project's TimeManager.
            Time.fixedDeltaTime = FixedStep;
            Time.maximumDeltaTime = 2f * FixedStep;

            int boat = EnsureLayer(BoatLayer);
            int paddle = EnsureLayer(PaddleLayer);
            EnsureLayer(PropsLayer);
            // The paddle never collides with the boat it is held in (skill vr-hands rule 4).
            Physics.IgnoreLayerCollision(boat, paddle, true);
            log.AppendLine($"physics: fixed step 1/72 s, max step 2/72 s, layers {BoatLayer}/{PaddleLayer}/{PropsLayer}");
        }

        private static int EnsureLayer(string name)
        {
            int existing = LayerMask.NameToLayer(name);
            if (existing >= 0)
            {
                return existing;
            }
            UnityEngine.Object tagManager = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0];
            var so = new SerializedObject(tagManager);
            SerializedProperty layers = so.FindProperty("layers");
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

        /// <summary>The open-topped look of the placeholder: hull shell, outside and inside, flat shaded.</summary>
        private static Mesh BuildVisualMesh()
        {
            HullMesh.CanoeArrays(CanoeShape.Default, out Vector3[] v, out int[] t);
            const int m = HullMesh.CanoeSectionPoints;
            int stations = v.Length / m;
            int quads = (stations - 1) * (m - 1);
            var vertices = new Vector3[quads * 12];
            var triangles = new int[quads * 12];
            int n = 0;
            for (int i = 0; i < stations - 1; i++)
            {
                for (int k = 0; k < m - 1; k++)
                {
                    Vector3 a = v[i * m + k], b = v[i * m + k + 1], c = v[(i + 1) * m + k + 1], d = v[(i + 1) * m + k];
                    Vector3[] corners = { a, b, c, a, c, d, a, c, b, a, d, c };
                    for (int j = 0; j < 12; j++)
                    {
                        vertices[n] = corners[j];
                        triangles[n] = n;
                        n++;
                    }
                }
            }
            return MeshAsset(HullVisualPath, vertices, triangles);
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

        private static GameObject BuildRigPrefab(StringBuilder log)
        {
            var boatTuning = TuningAsset<BoatTuning>(BoatTuningPath);
            var paddleTuning = TuningAsset<PaddleTuning>(PaddleTuningPath);
            var waterAnchor = BuilderUtil.LoadOrCreate<WaterAnchor>(WaterAnchorPath);
            var seatAnchor = BuilderUtil.LoadOrCreate<BoatSeatAnchor>(SeatAnchorPath);
            var collided = BuilderUtil.LoadOrCreate<BoatCollidedEventChannel>(SceneBuilder.EventsDir + "/BoatCollided.asset");
            var entered = BuilderUtil.LoadOrCreate<BladeEnteredWaterEventChannel>(SceneBuilder.EventsDir + "/BladeEnteredWater.asset");
            var completed = BuilderUtil.LoadOrCreate<StrokeCompletedEventChannel>(SceneBuilder.EventsDir + "/StrokeCompleted.asset");

            HullMesh.CanoeArrays(CanoeShape.Default, out Vector3[] hullVertices, out int[] hullTriangles);
            Mesh proxy = MeshAsset(HullProxyPath, hullVertices, hullTriangles);
            Mesh visual = BuildVisualMesh();
            Material wood = RowingPoolBuilder.LitMaterial("M_BoatPlaceholder", Wood, 0.8f);
            Material paddleWood = RowingPoolBuilder.LitMaterial("M_PaddlePlaceholder", PaddleWood, 0.75f);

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
            Vector3[] probes =
            {
                new Vector3(0f, 0f, 1.5f), new Vector3(0f, 0f, -1.5f),
                new Vector3(0.425f, 0f, 0f), new Vector3(-0.425f, 0f, 0f),
                new Vector3(0.32f, 0f, 0.75f), new Vector3(-0.32f, 0f, 0.75f),
                new Vector3(0.32f, 0f, -0.75f), new Vector3(-0.32f, 0f, -0.75f),
            };
            SerializedProperty probesProp = bumperSo.FindProperty("probes");
            probesProp.arraySize = probes.Length;
            for (int i = 0; i < probes.Length; i++)
            {
                probesProp.GetArrayElementAtIndex(i).vector3Value = probes[i];
            }
            bumperSo.FindProperty("obstacles").intValue = (1 << 0) | (1 << LayerMask.NameToLayer(PropsLayer));
            bumperSo.ApplyModifiedPropertiesWithoutUndo();

            var visualGo = new GameObject("Visual");
            visualGo.transform.SetParent(boatGo.transform, false);
            visualGo.AddComponent<MeshFilter>().sharedMesh = visual;
            visualGo.AddComponent<MeshRenderer>().sharedMaterial = wood;
            GameObject thwart = GameObject.CreatePrimitive(PrimitiveType.Cube);
            thwart.name = "Thwart";
            UnityEngine.Object.DestroyImmediate(thwart.GetComponent<Collider>());
            thwart.transform.SetParent(visualGo.transform, false);
            thwart.transform.localPosition = new Vector3(0f, 0.12f, StrokeGeometry.Default.SeatZ - 0.05f);
            thwart.transform.localScale = new Vector3(0.74f, 0.03f, 0.25f);
            thwart.GetComponent<MeshRenderer>().sharedMaterial = wood;

            // Water mask: a depth-only lid at the gunwale, so the water surface does not show inside the open hull
            // (over the floor and the paddle in its holder). Renderer only: no collider, no shadows.
            HullMesh.CanoeDeckArrays(CanoeShape.Default, out Vector3[] lidVertices, out int[] lidTriangles);
            var maskGo = new GameObject("WaterMask");
            maskGo.transform.SetParent(boatGo.transform, false);
            maskGo.AddComponent<MeshFilter>().sharedMesh = MeshAsset(WaterMaskMeshPath, lidVertices, lidTriangles);
            MeshRenderer maskRenderer = maskGo.AddComponent<MeshRenderer>();
            maskRenderer.sharedMaterial = WaterMaskMaterial();
            maskRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            maskRenderer.receiveShadows = false;
            maskRenderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            maskRenderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;

            var seatGo = new GameObject("Seat");
            seatGo.transform.SetParent(boatGo.transform, false);
            seatGo.transform.localPosition = new Vector3(0f, 0.15f, StrokeGeometry.Default.SeatZ);
            BoatSeat seat = seatGo.AddComponent<BoatSeat>();
            BuilderUtil.SetRef(seat, "anchor", seatAnchor);
            BuilderUtil.SetRef(seat, "boat", boatGo.transform);
            var seatSo = new SerializedObject(seat);
            seatSo.FindProperty("waterLevel").floatValue = RowingPoolLayout.WaterLevel;
            seatSo.FindProperty("eyeHeightAboveWater").floatValue = RowingPoolLayout.EyeHeight;
            seatSo.ApplyModifiedPropertiesWithoutUndo();

            var holderGo = new GameObject("PaddleHolder");
            holderGo.transform.SetParent(boatGo.transform, false);
            holderGo.transform.localPosition = new Vector3(0f, 0.02f, -0.8f); // on the centreline: no heel
            holderGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // shaft along the keel, blade aft

            // Paddle: a sibling body, never a child of the boat body (skill vr-hands: held by joints).
            var paddleGo = new GameObject("Paddle") { layer = LayerMask.NameToLayer(PaddleLayer) };
            paddleGo.transform.SetParent(root.transform, false);
            paddleGo.transform.SetPositionAndRotation(holderGo.transform.position, holderGo.transform.rotation);
            Rigidbody paddleBody = paddleGo.AddComponent<Rigidbody>();
            paddleBody.mass = paddleTuning.Mass;
            paddleBody.interpolation = RigidbodyInterpolation.Interpolate;
            paddleBody.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            float shaftLength = paddleTuning.Length - paddleTuning.BladeLength;
            CapsuleCollider shaft = paddleGo.AddComponent<CapsuleCollider>();
            shaft.direction = 1;
            shaft.radius = 0.016f;
            shaft.height = shaftLength;
            shaft.center = new Vector3(0f, paddleTuning.BladeLength + shaftLength * 0.5f, 0f);
            BoxCollider blade = paddleGo.AddComponent<BoxCollider>();
            blade.size = new Vector3(paddleTuning.BladeWidth, paddleTuning.BladeLength, 0.012f);
            blade.center = new Vector3(0f, paddleTuning.BladeLength * 0.5f, 0f);
            PaddleBody paddle = paddleGo.AddComponent<PaddleBody>();
            BuilderUtil.SetRef(paddle, "tuning", paddleTuning);
            BuilderUtil.SetRef(paddle, "waterAnchor", waterAnchor);
            BuilderUtil.SetRef(paddle, "boat", boatGo.transform);
            BuilderUtil.SetRef(paddle, "bladeEnteredWater", entered);
            BuilderUtil.SetRef(paddle, "strokeCompleted", completed);
            PaddleGrip grip = paddleGo.AddComponent<PaddleGrip>();
            BuilderUtil.SetRef(grip, "tuning", paddleTuning);
            BuilderUtil.SetRef(grip, "paddle", paddle);
            BuilderUtil.SetRef(grip, "boat", body);
            BuilderUtil.SetRef(grip, "seat", seat);
            BuilderUtil.SetRef(grip, "holder", holderGo.transform);

            GameObject shaftVisual = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shaftVisual.name = "ShaftVisual";
            UnityEngine.Object.DestroyImmediate(shaftVisual.GetComponent<Collider>());
            shaftVisual.transform.SetParent(paddleGo.transform, false);
            shaftVisual.transform.localPosition = shaft.center;
            shaftVisual.transform.localScale = new Vector3(0.032f, shaftLength * 0.5f, 0.032f);
            shaftVisual.GetComponent<MeshRenderer>().sharedMaterial = paddleWood;
            GameObject bladeVisual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bladeVisual.name = "BladeVisual";
            UnityEngine.Object.DestroyImmediate(bladeVisual.GetComponent<Collider>());
            bladeVisual.transform.SetParent(paddleGo.transform, false);
            bladeVisual.transform.localPosition = blade.center;
            bladeVisual.transform.localScale = blade.size;
            bladeVisual.GetComponent<MeshRenderer>().sharedMaterial = paddleWood;

            BuilderUtil.EnsureFolder(SceneBuilder.CodeRoot + "/Prefabs");
            PrefabUtility.SaveAsPrefabAssetAndConnect(root, PrefabPath, InteractionMode.AutomatedAction);
            log.AppendLine($"boat: prefab {PrefabPath} (hull proxy {hullTriangles.Length / 3} triangles, tuning rewritten from class defaults)");
            return root;
        }

        // ------------------------------------------------------------------ tuning runs (no Play mode)

        /// <summary>
        /// Run the acceptance scenarios in a preview scene (its own physics scene) and return the result table.
        /// <paramref name="overrides"/>: <c>;</c>-separated <c>boat.field=value</c>, <c>paddle.field=value</c>
        /// (serialized field of the tuning assets, <c>.x/.y/.z</c> for vectors), <c>geo.Field=value</c>
        /// (<see cref="StrokeGeometry"/>) and <c>run=name,name</c> (rest, one, normal, hard, side, sweep, coast,
        /// closed, stability, collision, current, timestep, cost; default all). Assets are not changed.
        /// </summary>
        public static string RunScenarios(string overrides)
        {
            var boatTuning = ScriptableObject.CreateInstance<BoatTuning>();
            var paddleTuning = ScriptableObject.CreateInstance<PaddleTuning>();
            object geometry = StrokeGeometry.Default;
            string run = "rest,one,normal,hard,side,sweep,coast,closed,stability,collision,current,timestep,cost";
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
                else if (key.StartsWith("paddle."))
                {
                    SetSerialized(paddleTuning, key.Substring(7), value);
                }
                else if (key.StartsWith("geo."))
                {
                    FieldInfo field = typeof(StrokeGeometry).GetField(key.Substring(4));
                    if (field == null)
                    {
                        throw new ArgumentException("No StrokeGeometry field " + key);
                    }
                    field.SetValue(geometry, float.Parse(value, CultureInfo.InvariantCulture));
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
                PhysicsScene physics = scene.GetPhysicsScene();
                var geo = (StrokeGeometry)geometry;
                Func<PaddleScenarioRig> make = () =>
                {
                    foreach (GameObject old in scene.GetRootGameObjects())
                    {
                        UnityEngine.Object.DestroyImmediate(old);
                    }
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                    // Off the origin and turned: nothing may depend on the world axes.
                    instance.transform.SetPositionAndRotation(new Vector3(7f, 0f, -3f), Quaternion.Euler(0f, 25f, 0f));
                    instance.GetComponentInChildren<BoatBody>().SetTuning(boatTuning);
                    BuilderUtil.SetRef(instance.GetComponentInChildren<BoatBumper>(), "tuning", boatTuning);
                    BuilderUtil.SetRef(instance.GetComponentInChildren<PaddleGrip>(), "tuning", paddleTuning);
                    instance.GetComponentInChildren<PaddleBody>().SetTuning(paddleTuning);
                    return PaddleScenarioRig.Create(instance, physics, geo, 0f);
                };
                foreach (string name in run.Split(','))
                {
                    switch (name.Trim())
                    {
                        case "rest": PaddleScenarios.RestDraft(make(), log); break;
                        case "one": PaddleScenarios.OneStroke(make(), log); break;
                        case "normal": PaddleScenarios.Alternating(make(), log, StrokeKind.Normal, 60f, PaddleScenarios.Dt, true, out _); break;
                        case "hard": PaddleScenarios.Alternating(make(), log, StrokeKind.Hard, 60f, PaddleScenarios.Dt, true, out _); break;
                        case "side": PaddleScenarios.OneSide(make(), log); break;
                        case "sweep": PaddleScenarios.Sweep(make(), log); break;
                        case "coast": PaddleScenarios.CoastDown(make(), log); break;
                        case "closed": PaddleScenarios.ClosedSystem(make(), log); break;
                        case "stability": PaddleScenarios.Stability(make(), log); break;
                        case "collision": PaddleScenarios.Collision(make(), log, 6f); break;
                        case "waves":
                        case "waves1":
                        case "waves2":
                        case "waves3":
                        {
                            var set = ScriptableObject.CreateInstance<WaveSet>();
                            WaveComponent[] all = WaterSurfaceBuilder.LagoonWaves;
                            int keep = name.Trim().Length > 5 ? name.Trim()[5] - '0' : all.Length;
                            var used = new WaveComponent[keep];
                            Array.Copy(all, used, keep);
                            set.Configure(used);
                            PaddleScenarios.RestOnWaves(make(), log, new WaterQuery(new WaveSampler(set), new ConstantWaterLevel(0f), null), 70f);
                            break;
                        }
                        case "current": PaddleScenarios.CurrentOnly(make(), log, new CurrentField(0f, 3f, 6f, 0.6f, -1000f, 1000f), -6f); break;
                        case "timestep":
                            PaddleScenarioRig coarse = make();
                            PaddleScenarios.Alternating(coarse, log, StrokeKind.Normal, 20f, 1f / 72f, false, out float a);
                            float coarseMax = coarse.MaxSpeed;
                            PaddleScenarioRig fine = make();
                            PaddleScenarios.Alternating(fine, log, StrokeKind.Normal, 20f, 1f / 144f, false, out float b);
                            log.AppendLine($"INFO timestep speed72={a:F3} speed144={b:F3} max72={coarseMax:F2} max144={fine.MaxSpeed:F2} roll144={fine.MaxAbsRoll:F2}");
                            break;
                        case "cost": PaddleScenarios.Cost(make(), log); break;
                        case "probe": log.AppendLine(ProbeDrive(scene, physics)); break;
                        case "exp":
                        {
                            PaddleScenarioRig r = make();
                            Rigidbody pb = r.Paddle.Body;
                            pb.isKinematic = false;
                            pb.useGravity = false;
                            r.Paddle.Water = WaterQuery.Flat(10f);
                            pb.linearVelocity = pb.rotation * Vector3.forward * 1.2f;
                            log.AppendLine("exp com=" + pb.centerOfMass + " boatcom=" + r.Boat.Body.centerOfMass + " kin=" + pb.isKinematic);
                            for (int i = 0; i < 15; i++)
                            {
                                r.Paddle.Step(FixedStep, 0f);
                                physics.Simulate(FixedStep);
                                log.AppendLine($"exp {i} v={pb.linearVelocity.magnitude:F3} w={pb.angularVelocity.magnitude:F2} F={r.Paddle.BladeForce.magnitude:F1} sub={r.Paddle.Submerged:F2}");
                            }
                            break;
                        }
                        case "stab":
                        {
                            PaddleScenarioRig r = make();
                            Rigidbody sb = r.Boat.Body;
                            for (int i = 0; i < 40; i++)
                            {
                                r.Step(FixedStep);
                                if (i < 3)
                                {
                                    foreach (ConfigurableJoint j in r.Paddle.GetComponents<ConfigurableJoint>())
                                    {
                                        Vector3 aw = r.Paddle.Body.position + r.Paddle.Body.rotation * j.anchor;
                                        Vector3 cw = j.connectedBody != null ? j.connectedBody.position + j.connectedBody.rotation * j.connectedAnchor : j.connectedAnchor;
                                        log.AppendLine($"  joint {(j.connectedBody != null ? "boat" : "world")} anchor={j.anchor} aw={aw} cw={cw} spring={j.xDrive.positionSpring} damper={j.xDrive.positionDamper}/{j.yDrive.positionDamper} max={j.xDrive.maximumForce} tv={j.targetVelocity} tp={j.targetPosition} F={j.currentForce}");
                                    }
                                }
                                if (i < 6 || i % 8 == 0)
                                {
                                    Transform h = sb.transform.Find("PaddleHolder");
                                    log.AppendLine($"pre {i} boat={sb.position} e={sb.rotation.eulerAngles} v={sb.linearVelocity} w={sb.angularVelocity} paddle={r.Paddle.Body.position} pe={r.Paddle.Body.rotation.eulerAngles} pv={r.Paddle.Body.linearVelocity} holder={(h != null ? h.position.ToString() : "none")} stowed={r.Paddle.Stowed} grav={r.Paddle.Body.useGravity}");
                                }
                            }
                            PaddleScenarios.Settle(r);
                            log.AppendLine($"stab settle roll={r.Boat.Roll:F2} clamps={r.Boat.LimitClampCount} paddle={r.Paddle.Body.position} w={r.Paddle.Body.angularVelocity} boatw={sb.angularVelocity} v={sb.linearVelocity}");
                            r.MoveBoat(sb.position, sb.rotation * Quaternion.Euler(0f, 0f, 10f));
                            for (int i = 0; i < 144; i++)
                            {
                                r.Step(FixedStep);
                                if (i % 8 == 0)
                                {
                                    log.AppendLine($"stab {i} roll={r.Boat.Roll:F2} euler={sb.rotation.eulerAngles} boatw={sb.angularVelocity} pw={r.Paddle.Body.angularVelocity} T={r.Boat.LastHull.Torque} F={r.Boat.LastHull.Force} sub={r.Paddle.Submerged:F2} rollErr={r.Grip.LastRollError:F2}");
                                }
                            }
                            break;
                        }
                        case "probe2": log.AppendLine(ProbeDrive2(scene, physics)); break;
                        case "trace": Trace(make(), log, StrokeParams.Normal(BoatSide.Right, false), 1.6f); break;
                        case "tracehard": Trace(make(), log, StrokeParams.Hard(BoatSide.Right, true), 2.1f); break;
                        case "tracesweep": Trace(make(), log, StrokeParams.Sweep(BoatSide.Right), 1.8f); break;
                        default: throw new ArgumentException("Unknown scenario " + name);
                    }
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
                UnityEngine.Object.DestroyImmediate(boatTuning);
                UnityEngine.Object.DestroyImmediate(paddleTuning);
            }
            return log.ToString();
        }

        /// <summary>Print the state of one scripted run every 4 steps (diagnosis of a failing scenario).</summary>
        private static void Trace(PaddleScenarioRig rig, StringBuilder log, StrokeParams pattern, float seconds)
        {
            PaddleScenarios.Settle(rig);
            rig.Begin(pattern);
            foreach (ConfigurableJoint j in rig.Paddle.GetComponents<ConfigurableJoint>())
            {
                log.AppendLine("joint connected=" + (j.connectedBody != null ? j.connectedBody.name : "world") + " anchor=" + j.anchor + " axis=" + j.axis);
            }
            log.AppendLine("paddle inertia=" + rig.Paddle.Body.inertiaTensor + " com=" + rig.Paddle.Body.centerOfMass + " boat inertia=" + rig.Boat.Body.inertiaTensor + " kin=" + rig.Paddle.Body.isKinematic);
            int n = Mathf.RoundToInt(seconds * 72f);
            for (int i = 0; i < n; i++)
            {
                rig.Step(PaddleScenarios.Dt);
                if (i % 4 != 0)
                {
                    continue;
                }
                Rigidbody p = rig.Paddle.Body;
                Vector3 blade = p.position + p.rotation * rig.Paddle.BladeCenterLocal;
                Vector3 want = rig.Boat.Body.position + Quaternion.Euler(0f, rig.Boat.Heading, 0f) * rig.Script.BladeCenter;
                Vector3 f = rig.Paddle.BladeForce;
                Vector3 n3 = p.rotation * Vector3.forward;
                log.AppendLine(string.Format(CultureInfo.InvariantCulture,
                    "t={0:F2} {1,-7} slip={2:F2} blade=({3:F2},{4:F2},{5:F2}) want=({6:F2},{7:F2},{8:F2}) n=({9:F2},{10:F2},{11:F2}) sub={12:F2} F=({13:F0},{14:F0},{15:F0}) sep={16:F0}/{17:F0}mm hand={18:F0}/{19:F0}N v={20:F3} yaw={21:F1} roll={22:F2} pitch={23:F2} rollErr={24:F2} w={25:F1}",
                    i / 72f, rig.Script.CurrentPhase, rig.Script.Slip, blade.x, blade.y, blade.z, want.x, want.y, want.z,
                    n3.x, n3.y, n3.z, rig.Paddle.Submerged, f.x, f.y, f.z,
                    rig.Grip.Separation(MyVrGame.Controls.Hand.Left) * 1000f, rig.Grip.Separation(MyVrGame.Controls.Hand.Right) * 1000f,
                    rig.Grip.HandForce(MyVrGame.Controls.Hand.Left), rig.Grip.HandForce(MyVrGame.Controls.Hand.Right),
                    rig.Boat.ForwardSpeed, rig.Boat.YawRate, rig.Boat.Roll, rig.Boat.Pitch, rig.Grip.LastRollError, p.angularVelocity.magnitude));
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

        /// <summary>
        /// What a ConfigurableJoint damper drive to the world does (PaddleBody relies on it): which frame the drive
        /// axes live in, the sign of the target velocity, and stability with a very stiff damper.
        /// </summary>
        private static string ProbeDrive2(Scene scene, PhysicsScene physics)
        {
            var sb = new StringBuilder();
            string[] names = { "base", "anchor", "yzDrives", "setEachStep", "lateRaise", "tinyThenRaise", "massProps", "kinematicFirst", "childOfRotated" };
            for (int test = 0; test < names.Length; test++)
            {
                var parent = new GameObject("P");
                SceneManager.MoveGameObjectToScene(parent, scene);
                if (test == 8)
                {
                    parent.transform.SetPositionAndRotation(new Vector3(7f, 0f, -3f), Quaternion.Euler(0f, 25f, 0f));
                }
                var go = new GameObject("Probe");
                go.transform.SetParent(parent.transform, false);
                Rigidbody body = go.AddComponent<Rigidbody>();
                body.useGravity = false;
                body.mass = 0.9f;
                if (test == 7)
                {
                    body.isKinematic = true;
                }
                ConfigurableJoint joint = go.AddComponent<ConfigurableJoint>();
                joint.autoConfigureConnectedAnchor = false;
                if (test >= 1)
                {
                    joint.anchor = new Vector3(0f, 0.2f, 0f);
                }
                joint.axis = Vector3.forward;
                joint.secondaryAxis = Vector3.up;
                JointDrive drive = default;
                drive.maximumForce = float.MaxValue;
                drive.positionDamper = test == 4 ? 0f : test == 5 ? 1e-4f : 50f;
                joint.xDrive = drive;
                if (test >= 2)
                {
                    JointDrive t = drive;
                    t.positionDamper = 2f;
                    joint.yDrive = t;
                    joint.zDrive = t;
                }
                if (test == 6)
                {
                    body.centerOfMass = new Vector3(0f, 0.62f, 0f);
                    body.inertiaTensor = new Vector3(0.16f, 0.004f, 0.16f);
                    body.solverIterations = 12;
                }
                physics.Simulate(FixedStep);
                if (test == 7)
                {
                    body.isKinematic = false;
                }
                body.linearVelocity = body.rotation * Vector3.forward * 1.2f;
                for (int i = 0; i < 36; i++)
                {
                    if (test >= 3)
                    {
                        drive.positionDamper = 50f;
                        joint.xDrive = drive;
                    }
                    physics.Simulate(FixedStep);
                }
                sb.Append(names[test]).Append($": v={body.linearVelocity.magnitude:F3} readback={joint.xDrive.positionDamper:F1} xMotion={joint.xMotion} angX={joint.angularXMotion}; ");
                UnityEngine.Object.DestroyImmediate(parent);
            }
            return sb.ToString();
        }

        private static string ProbeDrive(Scene scene, PhysicsScene physics)
        {
            var sb = new StringBuilder("PROBE ");
            for (int test = 0; test < 4; test++)
            {
                var go = new GameObject("Probe");
                SceneManager.MoveGameObjectToScene(go, scene);
                Rigidbody body = go.AddComponent<Rigidbody>();
                body.useGravity = false;
                body.mass = 0.9f;
                ConfigurableJoint joint = go.AddComponent<ConfigurableJoint>();
                joint.autoConfigureConnectedAnchor = false;
                joint.axis = Vector3.forward;
                joint.secondaryAxis = Vector3.up;
                JointDrive drive = default;
                drive.positionDamper = test == 3 ? 5000f : 50f;
                drive.maximumForce = float.MaxValue;
                joint.xDrive = drive;
                physics.Simulate(FixedStep);
                if (test <= 1)
                {
                    // Body turned 90° about Y after the joint was made: body normal (local z) now points along world x.
                    body.rotation = Quaternion.Euler(0f, 90f, 0f);
                    body.linearVelocity = test == 0 ? Vector3.right : Vector3.forward;
                }
                else if (test == 2)
                {
                    joint.targetVelocity = new Vector3(1f, 0f, 0f);
                }
                else
                {
                    body.linearVelocity = Vector3.forward * 3f;
                }
                float peak = 0f;
                for (int i = 0; i < 72; i++)
                {
                    physics.Simulate(FixedStep);
                    peak = Mathf.Max(peak, body.linearVelocity.magnitude);
                }
                Vector3 v = body.linearVelocity;
                sb.Append(test == 0 ? "alongBodyNormal" : test == 1 ? "alongBodyTangent" : test == 2 ? "targetVelocity+1" : "stiff")
                    .Append($": v=({v.x:F3},{v.y:F3},{v.z:F3}) peak={peak:F3}; ");
                UnityEngine.Object.DestroyImmediate(go);
            }
            return sb.ToString();
        }
    }
}
