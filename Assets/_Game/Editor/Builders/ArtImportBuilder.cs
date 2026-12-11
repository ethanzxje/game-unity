using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>
    /// Imports the user's Blender models (Art/models/export/*_game.fbx, made by Art/blender/export_game.py and
    /// hull_proxy.py from the untouched originals in Art/models/): copies them into Assets/_Game/Art/Models, sets the
    /// import settings, remaps the source materials to URP Lit placeholder materials in the art-bible palette, and
    /// builds Rowboat_Visual.prefab and Beacon_Lighthouse.prefab. Idempotent.
    /// </summary>
    public static class ArtImportBuilder
    {
        private const string SourceExportDir = "Art/models/export";
        private const string ModelsDir = "Assets/_Game/Art/Models";
        private const string MaterialsDir = "Assets/_Game/Art/Materials/Models";
        private const string PrefabsDir = "Assets/_Game/Prefabs/Art";
        public const string RowboatVisualPrefab = PrefabsDir + "/Rowboat_Visual.prefab";
        public const string BeaconPrefab = PrefabsDir + "/Beacon_Lighthouse.prefab";
        public const string HullProxyModel = ModelsDir + "/Rowboat_HullProxy.fbx";

        // Local Y of the lamp deck of the Lighthouse (top of Gallery_Deck); the Lamp Room origin is its floor.
        private const float LampDeckHeight = 11.57f;

        private struct ModelDef
        {
            public string Source;      // file in Art/models/export
            public string Target;      // file name in Assets/_Game/Art/Models
            public bool Readable;
            public bool Materials;
        }

        private static readonly ModelDef[] Models =
        {
            new ModelDef { Source = "Rowboat_lods.fbx", Target = "Rowboat.fbx", Materials = true },
            new ModelDef { Source = "Lighthouse_lods.fbx", Target = "Lighthouse.fbx", Materials = true },
            new ModelDef { Source = "LampRoom_lods.fbx", Target = "LampRoom.fbx", Materials = true },
            new ModelDef { Source = "FresnelLenses_lods.fbx", Target = "FresnelLenses.fbx", Materials = true },
            // Physics reads the proxy mesh (volume, buoyancy sample points) at runtime: Read/Write on, no materials.
            new ModelDef { Source = "Rowboat_HullProxy.fbx", Target = "Rowboat_HullProxy.fbx", Readable = true },
        };

        private struct MatDef
        {
            public string Name;
            public Color Color;
            public float Smoothness;
            public float Metallic;
            public Color Emission;
        }

        private static Color Hex(string h)
        {
            ColorUtility.TryParseHtmlString(h, out Color c);
            return c;
        }

        // Placeholder palette (04-art-direction.md): wood #7A5A3C, limestone #CFCBC0, moss #6F8F4F, amber #F2A541,
        // lavender #B9A9D3. No pure black or white. Amber lamp glass is the only emissive group.
        private static MatDef[] Palette() => new[]
        {
            new MatDef { Name = "MA_Wood_Weathered", Color = Hex("#7A5A3C"), Smoothness = 0.25f },
            new MatDef { Name = "MA_Wood_Dark", Color = Hex("#5A4230"), Smoothness = 0.3f },
            new MatDef { Name = "MA_Leather", Color = Hex("#4A3A2C"), Smoothness = 0.35f },
            new MatDef { Name = "MA_Limestone", Color = Hex("#CFCBC0"), Smoothness = 0.15f },
            new MatDef { Name = "MA_Moss", Color = Hex("#6F8F4F"), Smoothness = 0.1f },
            new MatDef { Name = "MA_RoofTile", Color = Hex("#A8583C"), Smoothness = 0.2f },
            new MatDef { Name = "MA_Iron", Color = Hex("#4D4A47"), Smoothness = 0.4f, Metallic = 0.6f },
            new MatDef { Name = "MA_Brass", Color = Hex("#B08D4A"), Smoothness = 0.5f, Metallic = 0.8f },
            new MatDef { Name = "MA_LampGlass_Amber", Color = Hex("#F2A541"), Smoothness = 0.8f,
                Emission = Hex("#F2A541") * 0.6f },
            new MatDef { Name = "MA_WindowGlass", Color = Hex("#CFE3E0"), Smoothness = 0.8f },
            new MatDef { Name = "MA_Cloth", Color = Hex("#B9A9D3"), Smoothness = 0.1f },
            new MatDef { Name = "MA_Paper", Color = Hex("#E8E0CC"), Smoothness = 0.1f },
            new MatDef { Name = "MA_Rubber", Color = Hex("#3A3A38"), Smoothness = 0.2f },
            new MatDef { Name = "MA_RadioBody", Color = Hex("#6F8F4F"), Smoothness = 0.35f },
        };

        // Source material name (Blender) -> palette group.
        private static readonly Dictionary<string, string> SourceToGroup = new Dictionary<string, string>
        {
            { "M_Hull", "MA_Wood_Weathered" }, { "M_HullInterior", "MA_Wood_Dark" }, { "M_Rail", "MA_Wood_Weathered" },
            { "M_Trim", "MA_Wood_Dark" }, { "M_DeckX", "MA_Wood_Weathered" }, { "M_Floor", "MA_Wood_Dark" },
            { "M_Oar", "MA_Wood_Weathered" }, { "M_WoodBox", "MA_Wood_Weathered" }, { "M_WoodShelf", "MA_Wood_Weathered" },
            { "M_Door", "MA_Wood_Weathered" }, { "M_WinFrame", "MA_Wood_Dark" },
            { "M_Leather", "MA_Leather" }, { "M_Stitch", "MA_Wood_Weathered" },
            { "M_Metal", "MA_Iron" }, { "M_Iron", "MA_Iron" }, { "M_FloorIron", "MA_Iron" }, { "M_RedMetal", "MA_Iron" },
            { "M_LanternMetal", "MA_Iron" }, { "M_Wick", "MA_Leather" },
            { "M_Brass", "MA_Brass" }, { "M_BrassAged", "MA_Brass" }, { "M_Bronze", "MA_Brass" }, { "M_Inlay", "MA_Brass" },
            { "M_Limestone", "MA_Limestone" }, { "M_Tower", "MA_Limestone" }, { "M_Stone", "MA_Limestone" },
            { "M_Ashlar", "MA_Limestone" }, { "M_Island", "MA_Limestone" }, { "M_Ground", "MA_Limestone" },
            { "M_Grass", "MA_Moss" },
            { "M_Tile", "MA_RoofTile" }, { "M_RoofRed", "MA_RoofTile" },
            { "M_Lens", "MA_LampGlass_Amber" }, { "M_LensGlass", "MA_LampGlass_Amber" },
            { "M_Glass", "MA_LampGlass_Amber" }, { "Glass_Aqua", "MA_LampGlass_Amber" }, { "M_Flame", "MA_LampGlass_Amber" },
            { "M_RadioScreen", "MA_LampGlass_Amber" },
            { "M_WinGlass", "MA_WindowGlass" }, { "M_WindowGlass", "MA_WindowGlass" },
            { "M_Cloth", "MA_Cloth" }, { "M_Paper", "MA_Paper" }, { "M_Matchbox", "MA_Paper" },
            { "M_MatchHead", "MA_RoofTile" }, { "M_MatchInner", "MA_Wood_Weathered" },
            { "M_Rubber", "MA_Rubber" }, { "M_RadioBody", "MA_RadioBody" },
            { "M_HullProxy", "MA_Wood_Weathered" },
        };

        public static void Build(StringBuilder log)
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            BuilderUtil.EnsureFolder(ModelsDir);
            BuilderUtil.EnsureFolder(MaterialsDir);
            BuilderUtil.EnsureFolder(PrefabsDir);

            Dictionary<string, Material> palette = BuildPalette();

            // 1. copy exports (only when bytes differ, so a re-run does not reimport)
            foreach (ModelDef m in Models)
            {
                string src = Path.Combine(projectRoot, SourceExportDir, m.Source);
                if (!File.Exists(src))
                {
                    throw new FileNotFoundException($"Missing export {src}; run the Blender export scripts first.");
                }
                string dstRel = ModelsDir + "/" + m.Target;
                string dst = Path.Combine(projectRoot, dstRel);
                if (!File.Exists(dst) || !FilesEqual(src, dst))
                {
                    File.Copy(src, dst, true);
                }
                AssetDatabase.ImportAsset(dstRel, ImportAssetOptions.ForceSynchronousImport);
            }

            // 2. import settings + material remap
            foreach (ModelDef m in Models)
            {
                ConfigureImporter(ModelsDir + "/" + m.Target, m, palette);
            }
            AssetDatabase.SaveAssets();

            // 3. report
            foreach (ModelDef m in Models)
            {
                string path = ModelsDir + "/" + m.Target;
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go == null)
                {
                    throw new InvalidOperationException($"Model {path} did not import.");
                }
                log.AppendLine($"[ArtImport] {m.Target}: {Describe(go)}");
            }
            LogProxy(log);

            // 4. prefabs
            var rowboat = AssetDatabase.LoadAssetAtPath<GameObject>(ModelsDir + "/Rowboat.fbx");
            var lighthouse = AssetDatabase.LoadAssetAtPath<GameObject>(ModelsDir + "/Lighthouse.fbx");
            var lampRoom = AssetDatabase.LoadAssetAtPath<GameObject>(ModelsDir + "/LampRoom.fbx");
            var lenses = AssetDatabase.LoadAssetAtPath<GameObject>(ModelsDir + "/FresnelLenses.fbx");

            BuildPrefab(RowboatVisualPrefab, "Rowboat_Visual", new[]
            {
                new Part { Model = rowboat, Name = "Rowboat", Position = Vector3.zero, Active = true,
                    LodHeights = new[] { 0.15f, 0.01f } },
            });
            BuildPrefab(BeaconPrefab, "Beacon_Lighthouse", new[]
            {
                new Part { Model = lighthouse, Name = "Lighthouse", Position = Vector3.zero, Active = true,
                    LodHeights = new[] { 0.25f, 0.08f, 0.01f } },
                // Detailed lamp room: its floor sits on the lighthouse gallery deck. Off by default because the
                // Lighthouse model already has its own (simpler, smaller) lantern; the user picks one later.
                new Part { Model = lampRoom, Name = "LampRoom", Position = new Vector3(0f, LampDeckHeight, 0f), Active = false },
                new Part { Model = lenses, Name = "FresnelLenses", Position = new Vector3(0f, LampDeckHeight, 0f), Active = false },
            });
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            log.AppendLine($"[ArtImport] prefabs: {RowboatVisualPrefab}, {BeaconPrefab}");
        }

        private static bool FilesEqual(string a, string b)
        {
            var fa = new FileInfo(a);
            var fb = new FileInfo(b);
            if (fa.Length != fb.Length)
            {
                return false;
            }
            byte[] ba = File.ReadAllBytes(a);
            byte[] bb = File.ReadAllBytes(b);
            for (int i = 0; i < ba.Length; i++)
            {
                if (ba[i] != bb[i])
                {
                    return false;
                }
            }
            return true;
        }

        private static Dictionary<string, Material> BuildPalette()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null)
            {
                throw new InvalidOperationException("URP Lit shader not found.");
            }
            var result = new Dictionary<string, Material>();
            foreach (MatDef def in Palette())
            {
                string path = $"{MaterialsDir}/{def.Name}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(lit) { name = def.Name };
                    AssetDatabase.CreateAsset(mat, path);
                }
                mat.shader = lit;
                mat.SetColor("_BaseColor", def.Color);
                mat.SetFloat("_Smoothness", def.Smoothness);
                mat.SetFloat("_Metallic", def.Metallic);
                if (def.Emission.maxColorComponent > 0f)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                    mat.SetColor("_EmissionColor", def.Emission);
                }
                else
                {
                    mat.DisableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", Color.black);
                }
                EditorUtility.SetDirty(mat);
                result[def.Name] = mat;
            }
            return result;
        }

        private static void ConfigureImporter(string path, ModelDef def, Dictionary<string, Material> palette)
        {
            var imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (imp == null)
            {
                throw new InvalidOperationException($"No ModelImporter at {path}.");
            }
            // The Blender export bakes meters (FBX_SCALE_ALL, Y up, -Z forward): 1 file unit = 1 m.
            imp.useFileScale = true;
            imp.globalScale = 1f;
            imp.bakeAxisConversion = false;
            imp.importCameras = false;
            imp.importLights = false;
            imp.importVisibility = false;
            imp.importBlendShapes = false;
            imp.importConstraints = false;
            imp.importAnimation = false;
            imp.animationType = ModelImporterAnimationType.None;
            imp.isReadable = def.Readable;
            imp.addCollider = false;
            imp.meshCompression = def.Readable ? ModelImporterMeshCompression.Off : ModelImporterMeshCompression.Medium;
            imp.optimizeMeshPolygons = true;
            imp.optimizeMeshVertices = true;
            imp.weldVertices = true;
            imp.generateSecondaryUV = false;
            imp.importNormals = ModelImporterNormals.Import;
            imp.importTangents = ModelImporterTangents.None;   // no normal maps yet
            imp.swapUVChannels = false;

            if (def.Materials)
            {
                imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                imp.materialLocation = ModelImporterMaterialLocation.InPrefab;
                imp.materialSearch = ModelImporterMaterialSearch.Local;
                foreach (KeyValuePair<string, string> kv in SourceToGroup)
                {
                    var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key);
                    imp.AddRemap(id, palette[kv.Value]);
                }
            }
            else
            {
                imp.materialImportMode = ModelImporterMaterialImportMode.None;
            }
            imp.SaveAndReimport();
        }

        private struct Part
        {
            public GameObject Model;
            public string Name;
            public Vector3 Position;
            public bool Active;
            // Screen-relative height at which each LOD stops being used (last = cull); null = no LODGroup.
            public float[] LodHeights;
        }

        private static void BuildPrefab(string path, string rootName, Part[] parts)
        {
            var root = new GameObject(rootName);
            try
            {
                foreach (Part p in parts)
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(p.Model);
                    inst.name = p.Name;
                    inst.transform.SetParent(root.transform, false);
                    inst.transform.localPosition = p.Position;
                    inst.SetActive(p.Active);
                    if (p.LodHeights != null)
                    {
                        AddLodGroup(root, inst, p.Name, p.LodHeights);
                    }
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        // LOD meshes are children named <Name>_L0.._Ln in the FBX; the LODGroup lives on the prefab root.
        private static void AddLodGroup(GameObject root, GameObject inst, string baseName, float[] heights)
        {
            var group = root.GetComponent<LODGroup>();
            if (group == null)
            {
                group = root.AddComponent<LODGroup>();
            }
            var lods = new LOD[heights.Length];
            for (int i = 0; i < heights.Length; i++)
            {
                Transform t = FindDeep(inst.transform, $"{baseName}_L{i}");
                if (t == null)
                {
                    throw new InvalidOperationException($"LOD mesh {baseName}_L{i} missing in model.");
                }
                lods[i] = new LOD(heights[i], t.GetComponentsInChildren<Renderer>(true));
            }
            group.SetLODs(lods);
            group.fadeMode = LODFadeMode.None;
            group.RecalculateBounds();
        }

        private static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name)
            {
                return t;
            }
            for (int i = 0; i < t.childCount; i++)
            {
                Transform r = FindDeep(t.GetChild(i), name);
                if (r != null)
                {
                    return r;
                }
            }
            return null;
        }

        private static string Describe(GameObject go)
        {
            int tris = 0;
            int meshes = 0;
            bool hasBounds = false;
            Bounds b = default;
            var mats = new HashSet<string>();
            var perMesh = new StringBuilder();
            foreach (MeshFilter mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null)
                {
                    continue;
                }
                meshes++;
                int mt = (int)(CountIndices(mf.sharedMesh) / 3);
                tris += mt;
                perMesh.Append($" [{mf.name}:{mt}]");
                var r = mf.GetComponent<MeshRenderer>();
                Bounds wb = TransformBounds(mf.transform, mf.sharedMesh.bounds);
                if (!hasBounds) { b = wb; hasBounds = true; } else { b.Encapsulate(wb); }
                if (r != null)
                {
                    foreach (Material m in r.sharedMaterials)
                    {
                        mats.Add(m != null ? m.name : "null");
                    }
                }
            }
            var sb = new StringBuilder();
            sb.Append($"meshes={meshes} tris={tris} size=({b.size.x:F3},{b.size.y:F3},{b.size.z:F3}) m, min=({b.min.x:F2},{b.min.y:F2},{b.min.z:F2}) max=({b.max.x:F2},{b.max.y:F2},{b.max.z:F2}) mats={string.Join("|", mats)} perMeshTris={perMesh}");
            return sb.ToString();
        }

        private static long CountIndices(Mesh m)
        {
            long n = 0;
            for (int i = 0; i < m.subMeshCount; i++)
            {
                n += m.GetIndexCount(i);
            }
            return n;
        }

        private static Bounds TransformBounds(Transform t, Bounds local)
        {
            Vector3 c = local.center;
            Vector3 e = local.extents;
            bool first = true;
            Bounds r = default;
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3(
                    c.x + ((i & 1) == 0 ? -e.x : e.x),
                    c.y + ((i & 2) == 0 ? -e.y : e.y),
                    c.z + ((i & 4) == 0 ? -e.z : e.z));
                Vector3 w = t.localToWorldMatrix.MultiplyPoint3x4(corner);
                if (first) { r = new Bounds(w, Vector3.zero); first = false; } else { r.Encapsulate(w); }
            }
            return r;
        }

        private static void LogProxy(StringBuilder log)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(HullProxyModel);
            if (mesh == null)
            {
                foreach (UnityEngine.Object o in AssetDatabase.LoadAllAssetsAtPath(HullProxyModel))
                {
                    if (o is Mesh mm) { mesh = mm; break; }
                }
            }
            if (mesh == null)
            {
                throw new InvalidOperationException("Hull proxy mesh missing.");
            }
            Vector3[] v = mesh.vertices;
            int[] t = mesh.triangles;
            double vol = 0;
            for (int i = 0; i < t.Length; i += 3)
            {
                vol += Vector3.Dot(v[t[i]], Vector3.Cross(v[t[i + 1]], v[t[i + 2]])) / 6.0;
            }
            Bounds b = mesh.bounds;
            log.AppendLine($"[ArtImport] hull proxy mesh '{mesh.name}' readable={mesh.isReadable} tris={t.Length / 3} volume={vol:F4} m3 size(beam,depth,length)=({b.size.x:F3},{b.size.y:F3},{b.size.z:F3}) min=({b.min.x:F3},{b.min.y:F3},{b.min.z:F3}) max=({b.max.x:F3},{b.max.y:F3},{b.max.z:F3})");
        }
    }
}
