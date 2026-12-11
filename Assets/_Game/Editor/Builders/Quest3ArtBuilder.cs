using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using MyVrGame.Boat;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>
    /// The modeler's Quest 3 packages (Radio, RowBoat, LightHouse, LampRoom, MusicBox) under
    /// <see cref="ModelsRoot"/>/&lt;Name&gt;/{Models,Textures}: texture and model import settings, URP Lit materials
    /// remapped onto the FBX, LODGroups from the _LOD0/_LOD1/_LOD2 names, colliders as the vendor READMEs describe and
    /// the art prefabs (Radio, MusicBox, LampRoom_Interior, Rowboat_Visual, Beacon_Lighthouse). Reimplements the vendor
    /// AssetPostprocessors (not imported) as an idempotent builder; called from <see cref="ArtImportBuilder.Build"/>.
    /// Axis conversion is NOT baked (baking turns the boat 180° against the README's socket poses): every FBX root
    /// carries Blender's −90° X, so vendor transforms (sockets, Spawn_Point, pivots) are Z-up frames. A Y-up prefab
    /// placed on a socket therefore gets <see cref="SocketToUnity"/> as its local rotation (same pose as the README's
    /// "model root at local 0").
    /// </summary>
    public static class Quest3ArtBuilder
    {
        public const string ModelsRoot = "Assets/_Game/Art/Models/Quest3";
        public const string MaterialsRoot = "Assets/_Game/Art/Materials/Quest3";
        public const string PrefabsDir = "Assets/_Game/Prefabs/Art";
        public const string RadioPrefab = PrefabsDir + "/Radio.prefab";
        public const string RowBoatModelPath = ModelsRoot + "/RowBoat/Models/RowBoat_Quest3.fbx";
        public const string MusicBoxPrefab = PrefabsDir + "/MusicBox.prefab";
        public const string LampRoomPrefab = PrefabsDir + "/LampRoom_Interior.prefab";

        /// <summary>Material that starts opaque with high smoothness (user decision; measure GPU on Quest later).</summary>
        public const string LensGlassMaterial = MaterialsRoot + "/LampRoom/LR_LensGlass.mat";

        private const int MaxTextureSize = 2048;

        /// <summary>Local rotation of a Y-up prefab under a Z-up (Blender-frame) vendor socket.</summary>
        public static readonly Quaternion SocketToUnity = Quaternion.Euler(90f, 0f, 0f);
        private static readonly Regex LodName = new Regex(@"_LOD(\d)$");

        private sealed class Package
        {
            public string Name;           // folder under ModelsRoot / MaterialsRoot
            public string Fbx;            // file in <Name>/Models
            public bool Readable;         // MeshCollider on the mesh (static level geometry)
            public string Clip;           // first take renamed to this; null = no animation import
            public bool ClipLoop;
            public float DefaultSmoothness;
        }

        private static readonly Package Radio = new Package { Name = "Radio", Fbx = "Radio_Quest3.fbx", DefaultSmoothness = 0.75f };
        private static readonly Package RowBoat = new Package { Name = "RowBoat", Fbx = "RowBoat_Quest3.fbx", Clip = "Row", ClipLoop = true, DefaultSmoothness = 0.5f };
        private static readonly Package LightHouse = new Package { Name = "LightHouse", Fbx = "LightHouse_Quest3.fbx", Readable = true, DefaultSmoothness = 0.9f };
        private static readonly Package LampRoom = new Package { Name = "LampRoom", Fbx = "LampRoom_Quest3.fbx", Readable = true, DefaultSmoothness = 0.3f };
        private static readonly Package MusicBox = new Package { Name = "MusicBox", Fbx = "Music_Box_Quest3.fbx", Clip = "LidOpen", ClipLoop = false, DefaultSmoothness = 0.5f };
        private static readonly Package[] Packages = { Radio, RowBoat, LightHouse, LampRoom, MusicBox };

        private struct Untextured
        {
            public Color Color;
            public float Smoothness;
            public float Metallic;
            public bool Transparent;
        }

        // Materials without an albedo texture (vendor values). Window glass may blend (tiny tri count); the LampRoom
        // lens glass starts OPAQUE (13.9k tris of overdraw otherwise).
        private static readonly Dictionary<string, Untextured> UntexturedDefs = new Dictionary<string, Untextured>
        {
            { "RD_Screen", new Untextured { Color = new Color(0.40f, 0.43f, 0.37f), Smoothness = 0.75f } },
            { "RD_LED", new Untextured { Color = new Color(0.44f, 0.46f, 0.41f), Smoothness = 0.75f } },
            { "LR_Glass", new Untextured { Color = new Color(0.85f, 0.92f, 0.95f, 0.12f), Smoothness = 0.95f, Transparent = true } },
            { "LR_LensGlass", new Untextured { Color = new Color(0.9f, 0.97f, 0.96f, 1f), Smoothness = 0.98f, Metallic = 0.2f } },
            { "LR_Wick", new Untextured { Color = new Color(0.55f, 0.5f, 0.42f), Smoothness = 0.05f } },
            { "LH_Glass", new Untextured { Color = new Color(0.85f, 0.92f, 0.92f, 0.18f), Smoothness = 0.95f, Transparent = true } },
            { "LH_Lens", new Untextured { Color = new Color(0.88f, 0.9f, 0.9f), Smoothness = 0.92f, Metallic = 0.6f } },
        };

        // FBX material names that reuse another package material (the LampRoom collider mesh carries a stray "Lit";
        // its renderer is disabled; the importer names it "Lit" or "No Name").
        private static readonly Dictionary<string, string> Aliases = new Dictionary<string, string> { { "Lit", "LR_IronPaint" }, { "No Name", "LR_IronPaint" } };

        // Screen-relative heights where each LOD stops (last = cull).
        private static readonly float[] PropLods = { 0.15f, 0.05f, 0.01f };
        private static readonly float[] BoatLods = { 0.3f, 0.1f, 0.01f };
        private static readonly float[] TowerLods = { 0.25f, 0.08f, 0.01f };
        private static readonly float[] IslandLods = { 0.2f, 0.06f, 0.01f };

        public static void Build(StringBuilder log)
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null)
            {
                throw new InvalidOperationException("URP Lit shader not found.");
            }
            BuilderUtil.EnsureFolder(PrefabsDir);

            int texturesChanged = ConfigureTextures();
            foreach (Package p in Packages)
            {
                ConfigureModel(p, lit, log);
            }
            AssetDatabase.SaveAssets();
            log.AppendLine($"[Quest3Art] textures configured ({texturesChanged} reimported)");

            BuildRadio(log);
            BuildMusicBox(log);
            BuildLampRoom(log);
            BuildRowboatVisual(log);
            BuildBeacon(log);
            AssetDatabase.SaveAssets();
        }

        public static string ModelPath(string package, string fbx) => $"{ModelsRoot}/{package}/Models/{fbx}";

        private static string ModelPath(Package p) => ModelPath(p.Name, p.Fbx);

        // ---------------------------------------------------------------- import settings

        private static int ConfigureTextures()
        {
            var changed = new List<TextureImporter>();
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ModelsRoot }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.Contains("/Textures/"))
                {
                    continue;
                }
                var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti == null)
                {
                    continue;
                }
                string file = Path.GetFileNameWithoutExtension(path);
                bool normal = file.EndsWith("_Normal", StringComparison.Ordinal);
                bool albedo = file.EndsWith("_Albedo", StringComparison.Ordinal);
                bool mask = file.EndsWith("_MetallicSmoothness", StringComparison.Ordinal);
                if (!normal && !albedo && !mask)
                {
                    throw new InvalidOperationException($"Unexpected texture {path} (only Albedo/Normal/MetallicSmoothness belong here).");
                }
                ti.GetSourceTextureWidthAndHeight(out int w, out int h);
                int max = Mathf.Min(MaxTextureSize, Mathf.NextPowerOfTwo(Mathf.Max(w, h)));
                string before = TextureSignature(ti);
                ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                ti.sRGBTexture = albedo;
                ti.alphaSource = mask ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
                ti.mipmapEnabled = true;
                ti.maxTextureSize = max;
                TextureImporterPlatformSettings android = ti.GetPlatformTextureSettings("Android");
                android.overridden = true;
                android.maxTextureSize = max;
                android.format = normal ? TextureImporterFormat.ASTC_4x4 : TextureImporterFormat.ASTC_6x6;
                ti.SetPlatformTextureSettings(android);
                if (TextureSignature(ti) != before)
                {
                    changed.Add(ti);
                }
            }
            if (changed.Count > 0)
            {
                AssetDatabase.StartAssetEditing();
                try
                {
                    foreach (TextureImporter ti in changed)
                    {
                        ti.SaveAndReimport();
                    }
                }
                finally
                {
                    AssetDatabase.StopAssetEditing();
                }
            }
            return changed.Count;
        }

        private static string TextureSignature(TextureImporter ti)
        {
            TextureImporterPlatformSettings a = ti.GetPlatformTextureSettings("Android");
            return $"{ti.textureType}|{ti.sRGBTexture}|{ti.alphaSource}|{ti.mipmapEnabled}|{ti.maxTextureSize}|{a.overridden}|{a.maxTextureSize}|{a.format}";
        }

        private static void ConfigureModel(Package p, Shader lit, StringBuilder log)
        {
            string path = ModelPath(p);
            var imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (imp == null)
            {
                throw new FileNotFoundException($"Missing model {path} (copy the package's Models/*.fbx there first).");
            }
            string before = ModelSignature(imp);
            imp.useFileScale = true;
            imp.globalScale = 1f;
            imp.bakeAxisConversion = false;
            imp.importCameras = false;
            imp.importLights = false;
            imp.importVisibility = false;
            imp.importBlendShapes = false;
            imp.importConstraints = false;
            imp.isReadable = p.Readable;
            imp.addCollider = false;
            imp.meshCompression = ModelImporterMeshCompression.Off;
            imp.importNormals = ModelImporterNormals.Import;
            imp.importTangents = ModelImporterTangents.CalculateMikk;
            imp.generateSecondaryUV = false;
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            imp.materialLocation = ModelImporterMaterialLocation.InPrefab;
            if (p.Clip == null)
            {
                imp.importAnimation = false;
                imp.animationType = ModelImporterAnimationType.None;
            }
            else
            {
                imp.importAnimation = true;
                imp.animationType = ModelImporterAnimationType.Generic;
            }
            if (ModelSignature(imp) != before)
            {
                imp.SaveAndReimport();
                imp = (ModelImporter)AssetImporter.GetAtPath(path);
            }

            bool reimport = false;
            if (p.Clip != null)
            {
                ModelImporterClipAnimation[] clips = imp.clipAnimations;
                if (clips == null || clips.Length == 0)
                {
                    clips = imp.defaultClipAnimations;
                }
                if (clips == null || clips.Length == 0)
                {
                    throw new InvalidOperationException($"{path} has no animation take for clip '{p.Clip}'.");
                }
                if (clips[0].name != p.Clip || clips[0].loopTime != p.ClipLoop || imp.clipAnimations.Length == 0)
                {
                    clips[0].name = p.Clip;
                    clips[0].loopTime = p.ClipLoop;
                    imp.clipAnimations = clips;
                    reimport = true;
                }
            }

            // Materials: every name the FBX carries (embedded, or already remapped).
            string matDir = $"{MaterialsRoot}/{p.Name}";
            BuilderUtil.EnsureFolder(matDir);
            Dictionary<AssetImporter.SourceAssetIdentifier, UnityEngine.Object> existing = imp.GetExternalObjectMap();
            var names = new SortedSet<string>(StringComparer.Ordinal);
            foreach (UnityEngine.Object o in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (o is Material m)
                {
                    names.Add(m.name);
                }
            }
            foreach (AssetImporter.SourceAssetIdentifier id in existing.Keys)
            {
                if (id.type == typeof(Material))
                {
                    names.Add(id.name);
                }
            }
            var built = new Dictionary<string, Material>();
            foreach (string name in names)
            {
                string target = Aliases.TryGetValue(name, out string alias) ? alias : name;
                if (!built.TryGetValue(target, out Material mat))
                {
                    mat = SetupMaterial(p, matDir, target, lit);
                    built[target] = mat;
                }
                var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), name);
                if (!existing.TryGetValue(id, out UnityEngine.Object cur) || cur != mat)
                {
                    imp.AddRemap(id, mat);
                    reimport = true;
                }
            }
            AssetDatabase.SaveAssets();
            if (reimport)
            {
                imp.SaveAndReimport();
            }
            log.AppendLine($"[Quest3Art] {p.Fbx}: readable={p.Readable} clip={p.Clip ?? "-"} materials={string.Join(",", built.Keys)}");
        }

        private static string ModelSignature(ModelImporter i) =>
            $"{i.useFileScale}|{i.globalScale}|{i.bakeAxisConversion}|{i.importCameras}|{i.importLights}|{i.importVisibility}|" +
            $"{i.importBlendShapes}|{i.importConstraints}|{i.isReadable}|{i.addCollider}|{i.meshCompression}|{i.importNormals}|" +
            $"{i.importTangents}|{i.generateSecondaryUV}|{i.materialImportMode}|{i.materialLocation}|{i.importAnimation}|{i.animationType}";

        private static Material SetupMaterial(Package p, string matDir, string name, Shader lit)
        {
            string path = $"{matDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(lit) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = lit;
            string texDir = $"{ModelsRoot}/{p.Name}/Textures/{name}";
            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(texDir + "_Albedo.png");
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(texDir + "_Normal.png");
            var mask = AssetDatabase.LoadAssetAtPath<Texture2D>(texDir + "_MetallicSmoothness.png");

            var look = new Untextured { Color = Color.white, Smoothness = 1f };
            if (albedo == null && !UntexturedDefs.TryGetValue(name, out look))
            {
                look = new Untextured { Color = new Color(0.2f, 0.22f, 0.23f), Smoothness = p.DefaultSmoothness };
            }

            mat.SetFloat("_WorkflowMode", 1f); // metallic
            mat.SetColor("_BaseColor", look.Color);
            mat.SetTexture("_BaseMap", albedo);
            mat.SetTexture("_MainTex", albedo);
            mat.SetTexture("_BumpMap", normal);
            mat.SetFloat("_BumpScale", 1f);
            SetKeyword(mat, "_NORMALMAP", normal != null);
            mat.SetTexture("_MetallicGlossMap", mask);
            SetKeyword(mat, "_METALLICSPECGLOSSMAP", mask != null);
            mat.SetFloat("_SmoothnessTextureChannel", 0f); // smoothness in the metallic map's alpha
            // With a mask map URP multiplies its alpha by _Smoothness and ignores _Metallic.
            mat.SetFloat("_Smoothness", mask != null ? 1f : look.Smoothness);
            mat.SetFloat("_Metallic", mask != null ? 0f : look.Metallic);
            SetSurface(mat, look.Transparent);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void SetKeyword(Material m, string keyword, bool on)
        {
            if (on)
            {
                m.EnableKeyword(keyword);
            }
            else
            {
                m.DisableKeyword(keyword);
            }
        }

        private static void SetSurface(Material m, bool transparent)
        {
            m.SetFloat("_Surface", transparent ? 1f : 0f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_AlphaClip", 0f);
            m.DisableKeyword("_ALPHATEST_ON");
            m.SetFloat("_SrcBlend", (float)(transparent ? BlendMode.SrcAlpha : BlendMode.One));
            m.SetFloat("_DstBlend", (float)(transparent ? BlendMode.OneMinusSrcAlpha : BlendMode.Zero));
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)(transparent ? BlendMode.OneMinusSrcAlpha : BlendMode.Zero));
            m.SetFloat("_ZWrite", transparent ? 0f : 1f);
            SetKeyword(m, "_SURFACE_TYPE_TRANSPARENT", transparent);
            m.SetOverrideTag("RenderType", transparent ? "Transparent" : "Opaque");
            m.renderQueue = transparent ? (int)RenderQueue.Transparent : (int)RenderQueue.Geometry;
            m.SetShaderPassEnabled("DepthOnly", !transparent);
            m.SetShaderPassEnabled("ShadowCaster", !transparent);
        }

        // ---------------------------------------------------------------- prefabs

        private static GameObject Model(Package p)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(p));
            if (go == null)
            {
                throw new InvalidOperationException($"Model {ModelPath(p)} did not import.");
            }
            return go;
        }

        private static GameObject Place(GameObject asset, Transform parent, string name)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            inst.name = name;
            inst.transform.SetParent(parent, false);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = asset.transform.localRotation; // FBX roots carry Blender's -90° X
            return inst;
        }

        private static Transform Find(GameObject root, string name)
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

        private static void AddBox(Transform t)
        {
            Mesh mesh = t.GetComponent<MeshFilter>().sharedMesh;
            BoxCollider bc = t.gameObject.AddComponent<BoxCollider>();
            bc.center = mesh.bounds.center;
            bc.size = mesh.bounds.size;
        }

        private static void AddMeshCollider(GameObject root, string target, string meshFrom)
        {
            MeshCollider mc = Find(root, target).gameObject.AddComponent<MeshCollider>();
            mc.sharedMesh = Find(root, meshFrom).GetComponent<MeshFilter>().sharedMesh;
        }

        /// <summary>
        /// LODGroup on <paramref name="host"/> (reuses the one the importer makes from the _LOD names): renderers named
        /// *_LOD&lt;i&gt; below <paramref name="owner"/> go to level i; other renderers below it (screen, LED, lantern
        /// glass) are in every level.
        /// </summary>
        private static void AddLods(GameObject host, Transform owner, float[] heights)
        {
            var levels = new List<Renderer>[heights.Length];
            for (int i = 0; i < levels.Length; i++)
            {
                levels[i] = new List<Renderer>();
            }
            var extras = new List<Renderer>();
            foreach (Renderer r in owner.GetComponentsInChildren<Renderer>(true))
            {
                Match m = LodName.Match(r.name);
                if (!m.Success)
                {
                    extras.Add(r);
                    continue;
                }
                int level = int.Parse(m.Groups[1].Value);
                if (level >= heights.Length)
                {
                    throw new InvalidOperationException($"{r.name}: LOD level {level} but only {heights.Length} heights.");
                }
                levels[level].Add(r);
            }
            var lods = new LOD[heights.Length];
            for (int i = 0; i < heights.Length; i++)
            {
                if (levels[i].Count == 0)
                {
                    throw new InvalidOperationException($"{owner.name}: no _LOD{i} renderers.");
                }
                levels[i].AddRange(extras);
                lods[i] = new LOD(heights[i], levels[i].ToArray());
            }
            LODGroup group = host.GetComponent<LODGroup>();
            if (group == null)
            {
                group = host.AddComponent<LODGroup>();
            }
            group.SetLODs(lods);
            group.fadeMode = LODFadeMode.None;
            group.RecalculateBounds();
        }

        private static GameObject Save(GameObject root, string path, StringBuilder log)
        {
            try
            {
                string stats = Describe(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                log.AppendLine($"[Quest3Art] {path}: {stats}");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        private static void BuildRadio(StringBuilder log)
        {
            var root = new GameObject("Radio");
            GameObject inst = Place(Model(Radio), root.transform, "Radio_Quest3");
            AddBox(Find(inst, "Radio_Body_LOD0")); // grab volume incl. antenna (README)
            AddLods(inst, Find(inst, "Radio_Body"), PropLods);
            Save(root, RadioPrefab, log);
        }

        private static void BuildMusicBox(StringBuilder log)
        {
            var root = new GameObject("MusicBox");
            GameObject inst = Place(Model(MusicBox), root.transform, "Music_Box_Quest3");
            foreach (string n in new[] { "Static_LOD0", "Lid_LOD0", "Winding_Key_LOD0" })
            {
                AddBox(Find(inst, n));
            }
            AddLods(inst, inst.transform, PropLods); // one group: all parts switch together
            Save(root, MusicBoxPrefab, log);
        }

        private static void BuildLampRoom(StringBuilder log)
        {
            var musicBox = AssetDatabase.LoadAssetAtPath<GameObject>(MusicBoxPrefab);
            var root = new GameObject("LampRoom_Interior");
            GameObject inst = Place(Model(LampRoom), root.transform, "LampRoom_Quest3");
            Transform col = Find(inst, "Collider_Room");
            col.GetComponent<MeshRenderer>().enabled = false;
            col.gameObject.AddComponent<MeshCollider>().sharedMesh = col.GetComponent<MeshFilter>().sharedMesh;
            foreach (Transform t in inst.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Door_Mesh" || t.name.StartsWith("Prop_", StringComparison.Ordinal))
                {
                    AddBox(t);
                }
            }
            // The room is always seen up close: no LODs (README). No vendor runtime scripts.
            GameObject box = Place(musicBox, Find(inst, "MusicBox_Socket"), "MusicBox");
            box.transform.localRotation = SocketToUnity; // position 0; upright, yaw from the socket
            Save(root, LampRoomPrefab, log);
        }

        /// <summary>
        /// Rowboat_Visual: root = the BoatBody frame (origin on the design waterline, bow +Z). The model is unscaled
        /// (3.3 × 1.4 m), its keel <see cref="BoatBuilder.DesignDraft"/> under the origin. Its oar nodes are put in
        /// the oar frame of <see cref="MyVrGame.Rowing.OarMath"/> (origin at the oarlock pin, +Y along the shaft to
        /// the handle, +Z the blade normal) at the rest pose, the meshes slid along the shaft so the handle ends where
        /// <see cref="MyVrGame.Rowing.OarTuning"/> has it; at runtime <c>OarVisual</c> moves the nodes with the
        /// physics oars. The radio hangs under Radio_Mount at the socket's pose, its collider off so the boat's
        /// compound collider is unchanged.
        /// </summary>
        private static void BuildRowboatVisual(StringBuilder log)
        {
            var radio = AssetDatabase.LoadAssetAtPath<GameObject>(RadioPrefab);
            var root = new GameObject("Rowboat_Visual");
            GameObject inst = Place(Model(RowBoat), root.transform, "RowBoat_Quest3");
            inst.transform.localPosition = new Vector3(0f, -BoatBuilder.DesignDraft, 0f);
            Animator animator = inst.GetComponent<Animator>();
            if (animator != null)
            {
                animator.enabled = false; // the Row clip would fight the physics oars
            }
            AddLods(inst, Find(inst, "Boat"), BoatLods);

            var oarTuning = ScriptableObject.CreateInstance<MyVrGame.Rowing.OarTuning>();
            try
            {
                foreach (string oarName in new[] { "Oar_L", "Oar_R" })
                {
                    Transform oar = Find(inst, oarName);
                    MyVrGame.Rowing.OarGeometry g = oarTuning.Geometry(oarName == "Oar_R" ? 1f : -1f);
                    // Mesh frame: +X along the shaft to the handle, Y across the blade, Z the blade normal; the mesh
                    // origin is the modeler's pivot, HandleEndInMesh from the handle end.
                    Bounds mesh = Find(inst, oarName + "_LOD0").GetComponent<MeshFilter>().sharedMesh.bounds;
                    float slide = mesh.max.x - oarTuning.HandleEnd;
                    foreach (Transform lod in oar)
                    {
                        lod.localRotation = Quaternion.LookRotation(Vector3.back, Vector3.right);
                        lod.localPosition = new Vector3(0f, -slide, 0f);
                    }
                    oar.SetPositionAndRotation(root.transform.TransformPoint(g.Pin),
                        root.transform.rotation * MyVrGame.Rowing.OarMath.Rotation(g.Side, oarTuning.RestSweep, oarTuning.RestLift));
                    LODGroup group = oar.gameObject.AddComponent<LODGroup>();
                    AddLods(oar.gameObject, oar, BoatLods);
                    log.AppendLine($"[Quest3Art] {oarName}: pin {g.Pin.ToString("F3")} (boat frame), mesh {mesh.size.x:F2} m slid {slide:F2} m outboard (handle end {oarTuning.HandleEnd:F2} m, blade tip {mesh.size.x - oarTuning.HandleEnd:F2} m from the pin), LODs {group.lodCount}");
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(oarTuning);
            }

            Transform socket = Find(inst, "Radio_Socket");
            var mount = new GameObject("Radio_Mount");
            mount.transform.SetParent(root.transform, false);
            mount.transform.SetPositionAndRotation(socket.position, socket.rotation * SocketToUnity);
            GameObject radioInst = Place(radio, mount.transform, "Radio");
            foreach (Collider c in radioInst.GetComponentsInChildren<Collider>(true))
            {
                c.enabled = false;
            }
            log.AppendLine($"[Quest3Art] radio mount at {mount.transform.localPosition.ToString("F3")} yaw {mount.transform.localEulerAngles.y:F0}, lossyScale {radioInst.transform.lossyScale.ToString("F3")}");
            Save(root, ArtImportBuilder.RowboatVisualPrefab, log);
        }

        private static void BuildBeacon(StringBuilder log)
        {
            var root = new GameObject("Beacon_Lighthouse");
            GameObject inst = Place(Model(LightHouse), root.transform, "LightHouse_Quest3");
            AddMeshCollider(inst, "Island_LOD0", "Island_LOD1");
            AddMeshCollider(inst, "Lighthouse_LOD0", "Lighthouse_LOD2");
            AddBox(Find(inst, "Door_Mesh"));
            AddLods(inst, Find(inst, "Lighthouse"), TowerLods);
            AddLods(Find(inst, "Island").gameObject, Find(inst, "Island"), IslandLods);
            Save(root, ArtImportBuilder.BeaconPrefab, log);
        }

        // ---------------------------------------------------------------- report

        /// <summary>Triangles per LOD view (renderers outside LODGroups count in every view), draws at LOD0, materials.</summary>
        private static string Describe(GameObject root)
        {
            var inLod = new Dictionary<Renderer, int>();
            int levels = 1;
            foreach (LODGroup g in root.GetComponentsInChildren<LODGroup>(true))
            {
                LOD[] lods = g.GetLODs();
                levels = Mathf.Max(levels, lods.Length);
                for (int i = lods.Length - 1; i >= 0; i--)
                {
                    foreach (Renderer r in lods[i].renderers)
                    {
                        inLod[r] = i; // lowest level wins for renderers shared across levels
                    }
                }
            }
            var tris = new long[levels];
            int draws = 0;
            var mats = new HashSet<Material>();
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy)
                {
                    continue;
                }
                Mesh mesh = r.GetComponent<MeshFilter>() != null ? r.GetComponent<MeshFilter>().sharedMesh : null;
                if (mesh == null)
                {
                    continue;
                }
                long t = 0;
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    t += mesh.GetIndexCount(s) / 3;
                }
                for (int lvl = 0; lvl < levels; lvl++)
                {
                    if (!inLod.ContainsKey(r) || InLevel(r, root, lvl))
                    {
                        tris[lvl] += t;
                    }
                }
                if (!inLod.ContainsKey(r) || InLevel(r, root, 0))
                {
                    draws += mesh.subMeshCount;
                }
                foreach (Material m in r.sharedMaterials)
                {
                    if (m != null)
                    {
                        mats.Add(m);
                    }
                }
            }
            var sb = new StringBuilder();
            for (int i = 0; i < levels; i++)
            {
                sb.Append($"LOD{i} tris={tris[i]} ");
            }
            sb.Append($"draws@LOD0={draws} materials={mats.Count}");
            return sb.ToString();
        }

        private static bool InLevel(Renderer r, GameObject root, int level)
        {
            foreach (LODGroup g in root.GetComponentsInChildren<LODGroup>(true))
            {
                LOD[] lods = g.GetLODs();
                if (level < lods.Length && Array.IndexOf(lods[level].renderers, r) >= 0)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
