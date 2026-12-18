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
    /// The modeler's Quest 3 packages (RowBoat, LightHouse, LampRoom, MusicBox, WoodHouse, FloorCrack, Ship1,
    /// FresnelLens; second delivery: OilLantern, Matchbox, Matchstick, Mirror, Rock1, Hands, RowBoatEdit1) under
    /// <see cref="ModelsRoot"/>/&lt;Name&gt;/{Models,Textures}: texture and model import settings, URP Lit materials
    /// remapped onto the FBX, LODGroups from the _LOD0/_LOD1/_LOD2 names, colliders as the vendor READMEs describe and
    /// the art prefabs (Radio, MusicBox, LampRoom_Interior, Rowboat_Visual, Beacon_Lighthouse, WoodHouse with the
    /// FloorCrack stages, Ship1, FresnelLens_L/M/S, OilLantern, Matchbox, Matchstick, Mirror, Rock1, Hand_L/R,
    /// RowBoatEdit1). Reimplements the vendor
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

        /// <summary>The player's boat since 2026-12-12 (Rowboat_Visual, hull proxy, oarlock pins).</summary>
        public const string RowBoatEdit1ModelPath = ModelsRoot + "/RowBoatEdit1/Models/RowBoatEdit1_Quest3.fbx";
        public const string MusicBoxPrefab = PrefabsDir + "/MusicBox.prefab";
        public const string LampRoomPrefab = PrefabsDir + "/LampRoom_Interior.prefab";
        public const string WoodHousePrefab = PrefabsDir + "/WoodHouse.prefab";
        public const string ShipPrefab = PrefabsDir + "/Ship1.prefab";
        public const string JettyPrefab = PrefabsDir + "/Jetty.prefab";
        public const string ReefPrefab = PrefabsDir + "/Reef.prefab";
        public const string HomeJettyPrefab = PrefabsDir + "/Jetty_Home.prefab";

        /// <summary>Own Sea1 props (Art/blender/sea1_props.py): jetty, reef, the lighthouse island's rock base.</summary>
        public const string PropsModelsDir = "Assets/_Game/Art/Models/Sea1Props";
        private const string PropsExportDir = "Art/models/export";
        private const string LightHouseMaterialsDir = "Assets/_Game/Art/Materials/Quest3/LightHouse";
        private static readonly string[] PropModels = { "Jetty.fbx", "JettyHome.fbx", "Reef.fbx", "IslandBase.fbx",
            "SeaRocks_A.fbx", "SeaRocks_B.fbx", "SeaRocks_C.fbx", "RepairTable.fbx", "Pedestal.fbx", "IslandRim.fbx",
            "JettyDressing.fbx", "HomeDressing.fbx", "WoodHouseDeskBracing.fbx",
            "KeeperIslandApron.fbx", "HomeTidalShelf.fbx", "KeeperSplitStack.fbx",
            "HomeWavecutHeadland.fbx", "KeeperSeawardShelf.fbx",
            "JettySolidTimber.fbx", "HomeJettySolidTimber.fbx", "KeeperHomeIsland.fbx", "KeeperQuaySteps.fbx", "KeeperQuayRails.fbx",
            "JettyStructural.fbx", "HomeJettyStructural.fbx", "KeeperTerrace.fbx", "PortableRadio.fbx" };
        /// <summary>Sea rock outcrops (Art/blender/sea_rocks.py, user request 2026-12-12): 3, 5 and 8 rocks.</summary>
        public static readonly string[] SeaRocks = { "SeaRocks_A", "SeaRocks_B", "SeaRocks_C" };
        private static readonly float[] SeaRocksLods = { 0.12f, 0.005f };
        private static readonly float[] PedestalLods = { 0.15f, 0.01f };
        public static string SeaRocksPrefab(string name) => PrefabsDir + "/" + name + ".prefab";
        /// <summary>Lamp-room repair table (Art/blender/repair_table.py, user request 2026-12-12): old chipped wood, own
        /// baked RT_Wood set copied to <c>{ModelsRoot}/RepairTable/Textures</c>.</summary>
        public const string RepairTablePrefab = PrefabsDir + "/RepairTable.prefab";
        /// <summary>Turned-wood pedestal of the lamp room (Art/blender/pedestal.py, world look pass 2026-12-15): origin on the
        /// floor, top plate (0.32 m square) at exactly 1 m; LampRoomBuilder scales it along Y to the stand height.</summary>
        public const string PedestalPrefab = PrefabsDir + "/Pedestal.prefab";
        private static readonly string[] RepairTableTextures = { "RT_Wood_Albedo.png", "RT_Wood_Normal.png", "RT_Wood_MetallicSmoothness.png" };
        /// <summary>Sea stone shared by the outcrops and the reef (Art/blender/sea_rocks.py v2, world look pass 2026-12-15):
        /// one 2048 atlas baked from height (wet base, barnacle band, moss), copied to <c>{ModelsRoot}/SeaRocks/Textures</c>.</summary>
        private const string SeaRockMaterial = "SR_Rock";
        private static readonly string[] SeaRockTextures = { "SR_Rock_Albedo.png", "SR_Rock_Normal.png", "SR_Rock_MetallicSmoothness.png" };
        /// <summary>
        /// The lamp room's puzzle lens (Art/blender/puzzle_lens.py, user request 2026-12-12): replaces the vendor lens
        /// (Lens_Glass / Lens_Frame). One mesh of brass (base, band rings, ribs), one of the glass that is never missing,
        /// and 60 separate glass panels <c>Panel_b{band}_s{segment}</c> (bands 0–4, 12 segments each) with a
        /// <c>Socket_b{band}_s{segment}</c> empty each. Glass = the room's LR_LensGlass, brass = PL_Brass (untextured).
        /// </summary>
        public const string PuzzleLensPrefab = PrefabsDir + "/PuzzleLens.prefab";
        public const string PuzzleLensModelPath = ModelsRoot + "/PuzzleLens/PuzzleLens.fbx";
        public const string PuzzleLensPanelPrefix = "Panel_b";
        public const string PuzzleLensSocketPrefix = "Socket_b";
        private const string PuzzleLensGlassMesh = "Lens_GlassStatic";
        /// <summary>Own texture work (Art/blender/rowboat_albedo.py, weather_textures.py): Art/textures/&lt;Pack&gt;/&lt;file&gt;.png
        /// replaces the delivered file of the same name in the pack's Textures folder; the delivery is kept in
        /// Art/textures/&lt;Pack&gt;/original.</summary>
        public const string OwnTexturesDir = "Art/textures";
        private static readonly float[] JettyLods = { 0.3f, 0.01f };
        private static readonly float[] ReefLods = { 0.25f, 0.01f };
        private static readonly float[] IslandBaseLods = { 0.35f, 0.01f };
        private static readonly float[] IslandRimLods = { 0.3f, 0.01f };
        public static readonly string[] FresnelLensPieces = { "FL_Lens_L", "FL_Lens_M", "FL_Lens_S" };

        /// <summary>FloorCrack stages in order (0 = intact). Only stage 0 is active in the prefab.</summary>
        public static readonly string[] FloorCrackStages = { "FC_Floor_Normal", "FC_Floor_Crack1", "FC_Floor_Crack2", "FC_Floor_Crack3" };

        public static string FresnelLensPrefab(string piece) => $"{PrefabsDir}/{piece.Replace("FL_Lens", "FresnelLens")}.prefab";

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
            public bool AllClips;         // import every take under its own name (hands: Open, Grip)
            public float DefaultSmoothness;
            public bool Lightmapped;      // static interior baked by LightBakeBuilder: Unity generates lightmap UVs (uv2)
        }

        private static readonly Package RowBoat = new Package { Name = "RowBoat", Fbx = "RowBoat_Quest3.fbx", Clip = "Row", ClipLoop = true, DefaultSmoothness = 0.5f };
        private static readonly Package LightHouse = new Package { Name = "LightHouse", Fbx = "LightHouse_Quest3.fbx", Readable = true, DefaultSmoothness = 0.9f };
        /// <summary>
        /// The modeler's lamp room v3 (user 2026-12-12: "use LampRoom_Quest3_v3 and redo everything to fit it"): interior Ø 4.4 m,
        /// a display table (<c>LR_TableWood</c>) and a shelf with <c>MusicBox_Socket</c>, 12 materials, ~47 k tris. It replaces
        /// our own Ø 6 m widening (Art/blender/lamproom_wide.py, no longer imported). The FBX and the new LR_TableWood textures
        /// were copied over the delivered ones in place; the other LR_* textures are the packs' originals, replaced at build
        /// time by the weathered ones of Art/textures/LampRoom (<see cref="ImportOwnArt"/>).
        /// Lamp room v4 (user 2026-12-12: "use v4"): only the FBX was copied over (the v4 textures are byte-identical to the
        /// delivered originals in Art/textures/LampRoom/original, so the weathered set still applies): the lens has a Ø 45 cm
        /// hole, <c>LensSlot_L/M/S</c> under <c>Lens_Pivot</c>, the three <c>Prop_SpareLens_*</c> pieces nest into it, the
        /// display table is 1.1 × 0.52 m. The vendor Scripts/ and Editor/ are not imported.
        /// </summary>
        private static readonly Package LampRoom = new Package { Name = "LampRoom", Fbx = "LampRoom_Quest3.fbx", Readable = true, DefaultSmoothness = 0.3f, Lightmapped = true };
        private static readonly Package MusicBox = new Package { Name = "MusicBox", Fbx = "Music_Box_Quest3.fbx", Clip = "LidOpen", ClipLoop = false, DefaultSmoothness = 0.5f };
        private static readonly Package WoodHouse = new Package { Name = "WoodHouse", Fbx = "WoodHouse_Quest3.fbx", Readable = true, DefaultSmoothness = 0.5f, Lightmapped = true };
        private static readonly Package FloorCrack = new Package { Name = "FloorCrack", Fbx = "FloorCrack_Quest3.fbx", DefaultSmoothness = 0.5f, Lightmapped = true };
        private static readonly Package Ship1 = new Package { Name = "Ship1", Fbx = "Ship1_Quest3.fbx", Readable = true, DefaultSmoothness = 0.5f };
        private static readonly Package FresnelLens = new Package { Name = "FresnelLens", Fbx = "FresnelLens_Quest3.fbx", Readable = true, DefaultSmoothness = 0.96f };
        // Second delivery (drive 2026-12-12): lamp-room puzzle props, a coastal rock, the player's hands, the reworked boat.
        private static readonly Package OilLantern = new Package { Name = "OilLantern", Fbx = "OilLantern_Quest3.fbx", Readable = true, DefaultSmoothness = 0.5f };
        private static readonly Package Matchbox = new Package { Name = "Matchbox", Fbx = "Matchbox_Quest3.fbx", DefaultSmoothness = 0.3f };
        private static readonly Package Matchstick = new Package { Name = "Matchstick", Fbx = "Matchstick_Quest3.fbx", DefaultSmoothness = 0.3f };
        private static readonly Package Mirror = new Package { Name = "Mirror", Fbx = "Mirror_Quest3.fbx", Readable = true, DefaultSmoothness = 0.9f };
        private static readonly Package Rock1 = new Package { Name = "Rock1", Fbx = "Rock1_Quest3.fbx", Readable = true, DefaultSmoothness = 0.1f };
        private static readonly Package HandL = new Package { Name = "Hands", Fbx = "Hand_L.fbx", AllClips = true, DefaultSmoothness = 0.3f };
        private static readonly Package HandR = new Package { Name = "Hands", Fbx = "Hand_R.fbx", AllClips = true, DefaultSmoothness = 0.3f };
        private static readonly Package RowBoatEdit1 = new Package { Name = "RowBoatEdit1", Fbx = "RowBoatEdit1_Quest3.fbx", DefaultSmoothness = 0.15f };
        // WoodHouse before FloorCrack: FloorCrack reuses WoodHouse's WH_Floor material (SharedMaterials).
        private static readonly Package[] Packages =
        {
            RowBoat, LightHouse, LampRoom, MusicBox, WoodHouse, FloorCrack, Ship1, FresnelLens,
            OilLantern, Matchbox, Matchstick, Mirror, Rock1, HandL, HandR, RowBoatEdit1,
        };

        public const string OilLanternPrefab = PrefabsDir + "/OilLantern.prefab";
        public const string MatchboxPrefab = PrefabsDir + "/Matchbox.prefab";
        public const string MatchstickPrefab = PrefabsDir + "/Matchstick.prefab";
        public const string MirrorPrefab = PrefabsDir + "/Mirror.prefab";
        public const string Rock1Prefab = PrefabsDir + "/Rock1.prefab";
        public const string HandLPrefab = PrefabsDir + "/Hand_L.prefab";
        public const string HandRPrefab = PrefabsDir + "/Hand_R.prefab";
        public const string RowBoatEdit1Prefab = PrefabsDir + "/RowBoatEdit1.prefab";

        // Textures sampled on clamped UVs (the matchstick's wood strip runs 0..1 along the stick: Repeat bleeds the head end).
        private static readonly HashSet<string> ClampTextures = new HashSet<string> { "MS_Wood", SeaRockMaterial };

        // Materials one package takes from another (same textures in both vendor packs; the copy is not imported).
        private static readonly Dictionary<string, Package> SharedMaterials = new Dictionary<string, Package> { { "WH_Floor", WoodHouse } };

        // Seen from both sides (sails).
        private static readonly HashSet<string> DoubleSided = new HashSet<string> { "SH_Sail" };

        private struct Untextured
        {
            public Color Color;
            public float Smoothness;
            public float Metallic;
            public bool Transparent;
            public Color Emission; // black = none
        }

        // Materials without an albedo texture. LampRoom prisms have their own shader and mask.
        private static readonly Dictionary<string, Untextured> UntexturedDefs = new Dictionary<string, Untextured>
        {
            { "LR_Glass", new Untextured { Color = new Color(0.85f, 0.92f, 0.95f, 0.12f), Smoothness = 0.72f, Transparent = true } },
            { "LR_Wick", new Untextured { Color = new Color(0.55f, 0.5f, 0.42f), Smoothness = 0.05f } },
            { "LH_Glass", new Untextured { Color = new Color(0.85f, 0.92f, 0.92f, 0.18f), Smoothness = 0.95f, Transparent = true } },
            { "LH_Lens", new Untextured { Color = new Color(0.88f, 0.9f, 0.9f), Smoothness = 0.92f, Metallic = 0.6f } },
            { "WH_Glass", new Untextured { Color = new Color(0.75f, 0.85f, 0.88f, 0.2f), Smoothness = 0.95f, Transparent = true } },
            { "WH_LampGlow", new Untextured { Color = new Color(1f, 0.75f, 0.42f), Smoothness = 0.4f, Emission = new Color(1f, 0.62f, 0.25f) * 3f } },
            { "FC_CrackDark", new Untextured { Color = new Color(0.02f, 0.012f, 0.008f), Smoothness = 0.05f } },
            { "SH_GlassDark", new Untextured { Color = new Color(0.03f, 0.04f, 0.045f), Smoothness = 0.93f } },
            // The standalone Fresnel props remain opaque to limit overdraw.
            { "FL_Glass", new Untextured { Color = new Color(0.30f, 0.38f, 0.37f), Smoothness = 0.97f, Metallic = 0.65f } },
            // Puzzle lens brass (Art/blender/puzzle_lens.py): LR_Brass without its texture (the lens has no UVs); the mean
            // of the room brass albedo made warmer; metallic 0.95, smoothness 0.5 (0.8 / 0.6 with a pale colour looked like yellow plastic, user 2026-12-12).
            { "PL_Brass", new Untextured { Color = new Color(0.78f, 0.57f, 0.25f), Smoothness = 0.5f, Metallic = 0.95f } },
            // Oil lantern (vendor values): glass chimney blends (small, close prop), flame is emissive.
            { "LN_Glass", new Untextured { Color = new Color(0.86f, 0.88f, 0.84f, 0.16f), Smoothness = 0.93f, Transparent = true } },
            { "LN_Dark", new Untextured { Color = new Color(0.02f, 0.016f, 0.012f), Smoothness = 0.2f } },
            { "LN_Wick", new Untextured { Color = new Color(0.62f, 0.52f, 0.36f), Smoothness = 0.05f } },
            { "LN_Flame", new Untextured { Color = new Color(0.2f, 0.08f, 0.02f), Smoothness = 0f, Emission = new Color(1f, 0.55f, 0.18f) * 6f } },
        };

        // FBX material names that reuse another package material (the LampRoom collider mesh carries a stray "Lit";
        // its renderer is disabled; the importer names it "Lit" or "No Name").
        private static readonly Dictionary<string, string> Aliases = new Dictionary<string, string> { { "Lit", "LR_IronPaint" }, { "No Name", "LR_IronPaint" } };

        // Screen-relative heights where each LOD stops (last = cull).
        private static readonly float[] PropLods = { 0.15f, 0.05f, 0.01f };
        private static readonly float[] BoatLods = { 0.3f, 0.1f, 0.01f };
        private static readonly float[] TowerLods = { 0.25f, 0.08f, 0.01f };
        private static readonly float[] IslandLods = { 0.2f, 0.06f, 0.01f };
        private static readonly float[] HouseLods = { 0.25f, 0.08f, 0.01f };
        private static readonly float[] ShipLods = { 0.25f, 0.08f, 0.01f };

        /// <summary>Warm point lights of the house (vendor values: range m, intensity), no shadows.</summary>
        private static readonly (string Node, float Range, float Intensity)[] HouseLights =
        {
            ("WH_Lantern_Light", 4.5f, 1.6f),
            ("WH_Desk_Lamp_Light", 4.0f, 1.2f),
        };

        public static void Build(StringBuilder log)
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null)
            {
                throw new InvalidOperationException("URP Lit shader not found.");
            }
            BuilderUtil.EnsureFolder(PrefabsDir);

            RetireLampRoomWide(log);
            ImportOwnArt(log);
            int texturesChanged = ConfigureTextures();
            foreach (Package p in Packages)
            {
                ConfigureModel(p, lit, log);
            }
            AssetDatabase.SaveAssets();
            log.AppendLine($"[Quest3Art] textures configured ({texturesChanged} reimported)");

            BuildRadio(lit, log);
            BuildMusicBox(log);
            BuildLampRoom(log);
            BuildRowboatVisual(log);
            string rockDir = MaterialsRoot + "/SeaRocks";
            BuilderUtil.EnsureFolder(rockDir);
            Material rock = SetupMaterial(new Package { Name = "SeaRocks", DefaultSmoothness = 0.15f }, rockDir, SeaRockMaterial, lit);
            BuildBeacon(rock, log);
            BuildJetty(log, "Jetty", "JettySolidTimber.fbx", JettyPrefab, 10f, new[] { 0.15f, 2.6f, 5.05f });
            BuildJetty(log, "Jetty_Home", "HomeJettySolidTimber.fbx", HomeJettyPrefab, 6f, new[] { 0.15f, 2.95f, 5.85f });
            BuildReef(rock, log);
            BuildSeaRocks(rock, log);
            BuildRepairTable(lit, log);
            BuildPedestal(log);
            BuildPuzzleLens(lit, log);
            BuildWoodHouse(log);
            BuildShip(log);
            BuildFresnelLenses(log);
            BuildOilLantern(log);
            BuildMatchbox(log);
            BuildMatchstick(log);
            BuildMirror(log);
            BuildRock1(log);
            BuildHand(log, HandL, "Hand_L", HandLPrefab);
            BuildHand(log, HandR, "Hand_R", HandRPrefab);
            BuildRowBoatEdit1(log);
            AssetDatabase.SaveAssets();
        }

        public static string ModelPath(string package, string fbx) => $"{ModelsRoot}/{package}/Models/{fbx}";

        private static string ModelPath(Package p) => ModelPath(p.Name, p.Fbx);

        // ---------------------------------------------------------------- import settings

        internal static int ConfigureTextures(string root = ModelsRoot)
        {
            var changed = new List<TextureImporter>();
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { root }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (root == ModelsRoot && !path.Contains("/Textures/"))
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
                string suffix = normal ? "_Normal" : albedo ? "_Albedo" : "_MetallicSmoothness";
                string material = file.Substring(0, file.Length - suffix.Length);
                if (material == "WH_Rope" || material == "WH_RoofTile" || material == "PortableRadio")
                {
                    ti.filterMode = FilterMode.Trilinear;
                    ti.anisoLevel = 4;
                }
                ti.wrapMode = ClampTextures.Contains(material) ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                TextureImporterPlatformSettings android = ti.GetPlatformTextureSettings("Android");
                android.overridden = true;
                android.maxTextureSize = max;
                bool closeUp = material == "PortableRadio" || file.StartsWith("RB2_", StringComparison.Ordinal) || file.StartsWith("HD_Hands_", StringComparison.Ordinal);
                android.format = normal || closeUp ? TextureImporterFormat.ASTC_4x4 : TextureImporterFormat.ASTC_6x6;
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
            return $"{ti.textureType}|{ti.sRGBTexture}|{ti.alphaSource}|{ti.mipmapEnabled}|{ti.maxTextureSize}|{ti.wrapMode}|{ti.filterMode}|{ti.anisoLevel}|{a.overridden}|{a.maxTextureSize}|{a.format}";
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
            imp.generateSecondaryUV = p.Lightmapped;
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            imp.materialLocation = ModelImporterMaterialLocation.InPrefab;
            if (p.Clip == null && !p.AllClips)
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
            else if (p.AllClips)
            {
                // Takes "<Armature>|R_Open" → "Open": one pose per clip, no loop (vendor HandsQuestImporter).
                ModelImporterClipAnimation[] clips = imp.clipAnimations;
                if (clips == null || clips.Length == 0)
                {
                    clips = imp.defaultClipAnimations;
                }
                if (clips == null || clips.Length == 0)
                {
                    throw new InvalidOperationException($"{path} has no animation takes.");
                }
                bool changed = imp.clipAnimations.Length == 0;
                foreach (ModelImporterClipAnimation c in clips)
                {
                    string want = PoseClipName(c.name);
                    if (c.name != want || c.loopTime)
                    {
                        c.name = want;
                        c.loopTime = false;
                        changed = true;
                    }
                }
                if (changed)
                {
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
                    Package owner = SharedMaterials.TryGetValue(target, out Package o) ? o : p;
                    string ownerDir = $"{MaterialsRoot}/{owner.Name}";
                    BuilderUtil.EnsureFolder(ownerDir);
                    mat = SetupMaterial(owner, ownerDir, target, lit);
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
            if (name == "LR_LensGlass") return LensGlass();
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
            bool emissive = look.Emission.maxColorComponent > 0f;
            mat.SetColor("_EmissionColor", emissive ? look.Emission : Color.black);
            SetKeyword(mat, "_EMISSION", emissive);
            mat.globalIlluminationFlags = emissive ? MaterialGlobalIlluminationFlags.RealtimeEmissive : MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            bool twoSided = DoubleSided.Contains(name);
            mat.SetFloat("_Cull", twoSided ? (float)CullMode.Off : (float)CullMode.Back);
            mat.doubleSidedGI = twoSided;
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
        internal static void AddLods(GameObject host, Transform owner, float[] heights)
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

        private static void BuildRadio(Shader lit, StringBuilder log) => SaveOrDiscard(new GameObject("Radio"), RadioPrefab, log, root =>
        {
            const string dir = MaterialsRoot + "/PortableRadio";
            BuilderUtil.EnsureFolder(dir);
            var paint = SetupMaterial(new Package { Name = "PortableRadio" }, dir, "PortableRadio", lit);
            Texture atlas = paint.GetTexture("_BaseMap");
            if (atlas == null) throw new InvalidOperationException("Missing radio atlas.");
            const string dialPath = dir + "/TuningScale.mat";
            var dial = AssetDatabase.LoadAssetAtPath<Material>(dialPath);
            if (dial == null)
            {
                dial = new Material(lit);
                AssetDatabase.CreateAsset(dial, dialPath);
            }
            dial.CopyPropertiesFromMaterial(paint);
            dial.SetTexture("_EmissionMap", atlas);
            dial.SetColor("_EmissionColor", new Color(.56f, .39f, .18f));
            dial.EnableKeyword("_EMISSION");
            dial.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(dial);

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(PropsModelsDir + "/PortableRadio.fbx");
            if (model == null) throw new InvalidOperationException("Missing portable radio export.");
            GameObject inst = Place(model, root.transform, "PortableRadio");
            foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterial = r.name == "TuningScale" ? dial : paint;
            Find(inst, "PTT");

            // Retain the exact desk and repair-table collision volume in its original Z-up frame.
            var contact = new GameObject("Radio_Body_LOD0");
            contact.transform.SetParent(root.transform, false);
            contact.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var box = contact.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, -.0008000005f, .0885f);
            box.size = new Vector3(.064f, .0306f, .177f);
        });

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
        /// Rowboat_Visual: root = the BoatBody frame (origin on the waterline at rest, bow +Z). The model is
        /// RowBoatEdit1 unscaled (3.42 × 1.4 m with stem and transom; user decision 2026-12-12), lifted so its keel is
        /// <see cref="BoatBuilder.DesignDraft"/> under the origin (the modeler's own waterline is for a loaded boat).
        /// Its oar nodes RB2_Oar_L / RB2_Oar_R are put in the oar frame of <see cref="MyVrGame.Rowing.OarMath"/>
        /// (origin at the oarlock pin, +Y along the shaft to the handle, +Z the blade normal) at the rest pose, the
        /// meshes slid along the shaft so the handle ends where <see cref="MyVrGame.Rowing.OarTuning"/> has it; at
        /// runtime <c>OarVisual</c> moves the nodes with the physics oars.
        /// </summary>
        private static void BuildRowboatVisual(StringBuilder log) => SaveOrDiscard(new GameObject("Rowboat_Visual"), ArtImportBuilder.RowboatVisualPrefab, log, root =>
        {
            GameObject model = Model(RowBoatEdit1);
            float lift = BoatBuilder.ModelLift(model);
            GameObject inst = Place(model, root.transform, "RowBoatEdit1_Quest3");
            RemoveCombinedLod(inst);
            inst.transform.localPosition = new Vector3(0f, lift, 0f);
            Transform hull = Find(inst, "RB2_Boat");
            AddLods(hull.gameObject, hull, BoatLods);

            var oarTuning = ScriptableObject.CreateInstance<MyVrGame.Rowing.OarTuning>();
            try
            {
                foreach (string oarName in new[] { "RB2_Oar_L", "RB2_Oar_R" })
                {
                    Transform oar = Find(inst, oarName);
                    MyVrGame.Rowing.OarGeometry g = oarTuning.Geometry(oarName == "RB2_Oar_R" ? 1f : -1f);
                    // The model's oar: node at the oarlock, the shaft through it toward the grip node, at a rest pose
                    // (swept aft, blade flat). Shaft and blade normal are read from the mesh itself.
                    Vector3 pivot = oar.position;
                    Vector3 shaft = (Find(inst, oarName + "_Grip").position - pivot).normalized;
                    MeshFilter meshFilter = Find(inst, oarName + "_Mesh").GetComponent<MeshFilter>();
                    Vector3[] points = meshFilter.sharedMesh.vertices;
                    Matrix4x4 toWorld = meshFilter.transform.localToWorldMatrix;
                    for (int i = 0; i < points.Length; i++)
                    {
                        points[i] = toWorld.MultiplyPoint3x4(points[i]);
                    }
                    OarMeshFrame(oarName, points, pivot, shaft, out float handleEnd, out float tip, out Vector3 normal);
                    // The node becomes the oar frame as the mesh lies now, its origin slid along the shaft so the
                    // handle ends where OarTuning has it; mesh and grip keep their place. Then the node goes on the
                    // pin at the rest pose.
                    float slide = handleEnd - oarTuning.HandleEnd;
                    Reframe(oar, pivot + shaft * slide, Quaternion.LookRotation(normal, shaft));
                    oar.SetPositionAndRotation(root.transform.TransformPoint(g.Pin),
                        root.transform.rotation * MyVrGame.Rowing.OarMath.Rotation(g.Side, oarTuning.RestSweep, oarTuning.RestLift));
                    log.AppendLine($"[Quest3Art] {oarName}: pin {g.Pin.ToString("F3")} (boat frame), mesh {handleEnd - tip:F2} m slid {slide:F2} m outboard (handle end {oarTuning.HandleEnd:F2} m, blade tip {slide - tip:F2} m from the pin; OarTuning outboard {oarTuning.Outboard:F2} m)");
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(oarTuning);
            }

            log.AppendLine($"[Quest3Art] Rowboat_Visual: model lifted {lift:F3} m (keel {BoatBuilder.DesignDraft:F3} m under the origin).");
        });

        /// <summary>
        /// Reads an oar mesh (points in world space): how far it reaches along <paramref name="shaft"/> from
        /// <paramref name="pivot"/> toward the handle (<paramref name="handleEnd"/>) and toward the blade
        /// (<paramref name="tip"/>, negative), and the blade's normal = the thin direction of the last 0.5 m before
        /// the tip, across the shaft. The sign of the normal is picked the same way for the two mirrored oars.
        /// </summary>
        private static void OarMeshFrame(string name, Vector3[] points, Vector3 pivot, Vector3 shaft, out float handleEnd, out float tip, out Vector3 normal)
        {
            handleEnd = float.MinValue;
            tip = float.MaxValue;
            foreach (Vector3 p in points)
            {
                float along = Vector3.Dot(p - pivot, shaft);
                handleEnd = Mathf.Max(handleEnd, along);
                tip = Mathf.Min(tip, along);
            }
            Vector3 u = Vector3.Cross(shaft, Vector3.up);
            u = u.sqrMagnitude > 0.01f ? u.normalized : Vector3.Cross(shaft, Vector3.forward).normalized;
            Vector3 w = Vector3.Cross(shaft, u);
            int count = 0;
            float meanU = 0f, meanW = 0f;
            foreach (Vector3 p in points)
            {
                if (Vector3.Dot(p - pivot, shaft) < tip + 0.5f)
                {
                    meanU += Vector3.Dot(p - pivot, u);
                    meanW += Vector3.Dot(p - pivot, w);
                    count++;
                }
            }
            if (count < 8)
            {
                throw new InvalidOperationException($"{name}: no blade found on the oar mesh ({count} vertices in the last 0.5 m).");
            }
            meanU /= count;
            meanW /= count;
            float uu = 0f, ww = 0f, uw = 0f;
            foreach (Vector3 p in points)
            {
                if (Vector3.Dot(p - pivot, shaft) < tip + 0.5f)
                {
                    float du = Vector3.Dot(p - pivot, u) - meanU;
                    float dw = Vector3.Dot(p - pivot, w) - meanW;
                    uu += du * du;
                    ww += dw * dw;
                    uw += du * dw;
                }
            }
            // Principal axis of the blade's cross-section = across the blade; the normal is the other one.
            float angle = 0.5f * Mathf.Atan2(2f * uw, uu - ww);
            Vector3 across = u * Mathf.Cos(angle) + w * Mathf.Sin(angle);
            normal = Vector3.Cross(shaft, across).normalized;
            float lead = Mathf.Abs(normal.y) >= Mathf.Abs(normal.z) ? normal.y : normal.z;
            if (lead < 0f)
            {
                normal = -normal;
            }
        }

        /// <summary>Move a node to a new pose and leave its children where they are in the world.</summary>
        private static void Reframe(Transform node, Vector3 position, Quaternion rotation)
        {
            int n = node.childCount;
            var positions = new Vector3[n];
            var rotations = new Quaternion[n];
            for (int i = 0; i < n; i++)
            {
                Transform child = node.GetChild(i);
                positions[i] = child.position;
                rotations[i] = child.rotation;
            }
            node.SetPositionAndRotation(position, rotation);
            for (int i = 0; i < n; i++)
            {
                node.GetChild(i).SetPositionAndRotation(positions[i], rotations[i]);
            }
        }

        private static void BuildBeacon(Material rock, StringBuilder log)
        {
            var root = new GameObject("Beacon_Lighthouse");
            GameObject inst = Place(Model(LightHouse), root.transform, "LightHouse_Quest3");
            AddMeshCollider(inst, "Island_LOD0", "Island_LOD1");
            AddMeshCollider(inst, "Lighthouse_LOD0", "Lighthouse_LOD2");
            AddBox(Find(inst, "Door_Mesh"));
            AddLods(inst, Find(inst, "Lighthouse"), TowerLods);
            AddLods(Find(inst, "Island").gameObject, Find(inst, "Island"), IslandLods);
            // The island is a 1.7 m slab whose flat bottom sits on the water: the rock apron takes it under the
            // surface (to -2.2 m) and the shore boulders break the rim (same frame as the lighthouse, same LH_Rock).
            // Only the boulders collide; the apron stays under the boat's draft next to the jetty.
            GameObject islandBase = PlaceProp("IslandBase.fbx", root.transform, "IslandBase", "LH_Rock", IslandBaseLods);
            AddMeshCollider(islandBase, "IslandBoulders_LOD0", "IslandBoulders_LOD1");
            // World look pass 2026-12-15 (user: side on, the islet read as one flat piece): a rim of sea-stone outcrops
            // 1.2-3.4 m tall round the shore (Art/blender/sea_rocks.py IslandRim, same frame, SR_Rock), the jetty lane
            // and the path to the door left open. Collides (LOD1) like the boulders.
            GameObject rim = PlaceProp("IslandRim.fbx", root.transform, "IslandRim", rock, IslandRimLods);
            AddMeshCollider(rim, "IslandRim_LOD0", "IslandRim_LOD1");
            Save(root, ArtImportBuilder.BeaconPrefab, log);
        }

        /// <summary>
        /// Jetty (lighthouse, 10 m) and Jetty_Home (start, 6 m): origin = the tip on the still water, the 2 m wide deck
        /// (top 0.56 m) runs along +Z. Colliders: the deck box of the old greybox plus a capsule on each pile row given
        /// (the rows standing in the water).
        /// </summary>
        private static void BuildJetty(StringBuilder log, string name, string fbx, string prefabPath, float length, float[] pileRows)
        {
            var root = new GameObject(name);
            try
            {
                GameObject model = PlaceProp(fbx, root.transform, "Jetty_Model", "LH_Wood", JettyLods);
                string structure = name == "Jetty" ? "JettyStructural" : "HomeJettyStructural";
                PlaceProp(structure + ".fbx", root.transform, structure, "LH_Wood", JettyLods);
                AddDressing(root.transform, name == "Jetty" ? "JettyDressing.fbx" : "HomeDressing.fbx");
                // The lighthouse jetty's bell (sea1_props.py build_bell, world look pass 2026-12-15) is iron, one draw call.
                Material iron = null;
                foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.name.Contains("_Bell_"))
                    {
                        iron = iron != null ? iron : AssetDatabase.LoadAssetAtPath<Material>(LightHouseMaterialsDir + "/LH_Iron.mat");
                        if (iron == null)
                        {
                            throw new InvalidOperationException("LH_Iron missing (lighthouse pack not configured).");
                        }
                        r.sharedMaterial = iron;
                    }
                }
                BoxCollider deck = root.AddComponent<BoxCollider>();
                // Close the spaces between piles down to -0.24 m, retaining the walkable top at 0.56 m.
                deck.center = new Vector3(0f, 0.16f, length * 0.5f);
                deck.size = new Vector3(2f, 0.80f, length);
                foreach (float z in pileRows)
                {
                    foreach (float x in new[] { -1.06f, 1.06f })
                    {
                        var pile = new GameObject("PileCollider");
                        pile.transform.SetParent(root.transform, false);
                        pile.transform.localPosition = new Vector3(x, -0.5f, z);
                        CapsuleCollider c = pile.AddComponent<CapsuleCollider>();
                        c.radius = 0.12f;
                        c.height = 3.2f;
                        c.direction = 1;
                    }
                }
            }
            catch
            {
                UnityEngine.Object.DestroyImmediate(root); // a throw before Save must not leave it in the scene
                throw;
            }
            Save(root, prefabPath, log);
        }

        /// <summary>Refresh the two approved, collider-free brace kits without rebuilding unrelated art prefabs.</summary>
        public static string RefreshJettyStructure()
        {
            BuilderUtil.RefuseDirtyScenes();
            var log = new StringBuilder();
            ImportOwnArt(log);
            BuildJetty(log, "Jetty", "JettySolidTimber.fbx", JettyPrefab, 10f, new[] { 0.15f, 2.6f, 5.05f });
            BuildJetty(log, "Jetty_Home", "HomeJettySolidTimber.fbx", HomeJettyPrefab, 6f, new[] { 0.15f, 2.95f, 5.85f });
            AssetDatabase.SaveAssets();
            return log.ToString();
        }

        /// <summary>Reef: six low rocks around the origin on the still water (about 5 × 4 m), MeshCollider of LOD1.</summary>
        private static void BuildReef(Material rock, StringBuilder log)
        {
            var root = new GameObject("Reef");
            try
            {
                GameObject inst = PlaceProp("Reef.fbx", root.transform, "Reef_Model", rock, ReefLods);
                AddMeshCollider(inst, "Reef_LOD0", "Reef_LOD1");
            }
            catch
            {
                UnityEngine.Object.DestroyImmediate(root);
                throw;
            }
            Save(root, ReefPrefab, log);
        }

        /// <summary>Sea rock outcrops: origin on the still water, the rocks go 1.2 m under it; MeshCollider of LOD1.</summary>
        private static void BuildSeaRocks(Material rock, StringBuilder log)
        {
            foreach (string name in SeaRocks)
            {
                var root = new GameObject(name);
                try
                {
                    GameObject inst = PlaceProp(name + ".fbx", root.transform, name + "_Model", rock, SeaRocksLods);
                    AddMeshCollider(inst, name + "_LOD0", name + "_LOD1");
                }
                catch
                {
                    UnityEngine.Object.DestroyImmediate(root);
                    throw;
                }
                Save(root, SeaRocksPrefab(name), log);
            }
        }

        /// <summary>
        /// Repair table: origin = floor under the table centre, top surface 0.74 m, 0.60 × 0.50 m (Unity X × Z); one
        /// renderer with M_RepairTable (RT_Wood set), BoxCollider on the top only (the props stand on it).
        /// </summary>
        private static void BuildRepairTable(Shader lit, StringBuilder log)
        {
            string matDir = MaterialsRoot + "/RepairTable";
            BuilderUtil.EnsureFolder(matDir);
            Material mat = SetupMaterial(new Package { Name = "RepairTable", DefaultSmoothness = 0.2f }, matDir, "RT_Wood", lit);
            string path = PropsModelsDir + "/RepairTable.fbx";
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null)
            {
                throw new InvalidOperationException($"Model {path} did not import.");
            }
            var root = new GameObject("RepairTable");
            GameObject inst = Place(asset, root.transform, "RepairTable_Model");
            foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterial = mat;
            }
            BoxCollider top = root.AddComponent<BoxCollider>();
            top.center = new Vector3(0f, 0.72f, 0f);
            top.size = new Vector3(0.6f, 0.04f, 0.5f);
            Save(root, RepairTablePrefab, log);
        }

        /// <summary>Pedestal: the lamp room pack's LR_Wood (tiling), LOD0 16 sides / LOD1 8; no collider (the mirror and the
        /// music box are held by their own logic, the pedestal is not a hand surface).</summary>
        private static void BuildPedestal(StringBuilder log)
        {
            string matPath = MaterialsRoot + "/LampRoom/LR_Wood.mat";
            var wood = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (wood == null)
            {
                throw new InvalidOperationException($"Material {matPath} missing (lamp room pack not configured).");
            }
            var root = new GameObject("Pedestal");
            try
            {
                PlaceProp("Pedestal.fbx", root.transform, "Pedestal_Model", wood, PedestalLods);
            }
            catch
            {
                UnityEngine.Object.DestroyImmediate(root);
                throw;
            }
            Save(root, PedestalPrefab, log);
        }

        /// <summary>
        /// PuzzleLens: origin = the lens base centre (Lens_Pivot of the room model), +Y up. Glass panels and the static
        /// glass take the room's LR_LensGlass, everything else PL_Brass. No colliders (the lens is not a hand surface),
        /// no LODs (always seen up close in the lamp room).
        /// </summary>
        private static void BuildPuzzleLens(Shader lit, StringBuilder log)
        {
            string matDir = MaterialsRoot + "/PuzzleLens";
            BuilderUtil.EnsureFolder(matDir);
            Material brass = SetupMaterial(new Package { Name = "PuzzleLens", DefaultSmoothness = 0.6f }, matDir, "PL_Brass", lit);
            var glass = LensGlass();
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(PuzzleLensModelPath);
            if (asset == null)
            {
                throw new InvalidOperationException($"Model {PuzzleLensModelPath} did not import.");
            }
            var root = new GameObject("PuzzleLens");
            try
            {
                GameObject inst = Place(asset, root.transform, "PuzzleLens_Model");
                foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(true))
                {
                    bool isGlass = r.name == PuzzleLensGlassMesh || r.name.StartsWith(PuzzleLensPanelPrefix, StringComparison.Ordinal);
                    r.sharedMaterial = isGlass ? glass : brass;
                }
            }
            catch
            {
                UnityEngine.Object.DestroyImmediate(root);
                throw;
            }
            Save(root, PuzzleLensPrefab, log);
        }

        internal static Material LensGlass()
        {
            var glass = AssetDatabase.LoadAssetAtPath<Material>(LensGlassMaterial);
            var shader = Shader.Find("MyVrGame/LampRoomPrism");
            if (shader == null) throw new InvalidOperationException("Missing lamp prism shader");
            if (glass == null)
            {
                glass = new Material(shader);
                AssetDatabase.CreateAsset(glass, LensGlassMaterial);
            }
            glass.shader = shader;
            glass.renderQueue = -1;
            glass.SetColor("_BaseColor", new Color(.34f, .60f, .62f, .84f));
            glass.SetFloat("_CoastalMoon", 0f);
            glass.SetFloat("_Smoothness", .98f);
            glass.SetTexture("_Wear", GlassWear());
            EditorUtility.SetDirty(glass);
            return glass;
        }

        private static Texture2D GlassWear()
        {
            const string path = MaterialsRoot + "/LampRoom/T_PrismWear.asset";
            var mask = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (mask != null) return mask;
            const int size = 256;
            var pixels = new byte[size * size];
            var rng = new System.Random(717);
            // Short hairlines and dust flecks in a repeating 20 cm patch.
            for (int line = 0; line < 130; line++)
            {
                float x = rng.Next(size), y = rng.Next(size);
                float angle = (float)rng.NextDouble() * Mathf.PI;
                int length = rng.Next(5, 34);
                for (int i = 0; i < length; i++)
                {
                    int px = (Mathf.RoundToInt(x + Mathf.Cos(angle) * i) + size) % size;
                    int py = (Mathf.RoundToInt(y + Mathf.Sin(angle) * i) + size) % size;
                    pixels[py * size + px] = (byte)(172 * Mathf.Sin(Mathf.PI * i / length));
                }
            }
            for (int i = 0; i < 1050; i++) pixels[rng.Next(pixels.Length)] = (byte)rng.Next(50, 230);
            mask = new Texture2D(size, size, TextureFormat.R8, true, true)
                { name = "T_PrismWear", filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Repeat };
            mask.SetPixelData(pixels, 0);
            mask.Apply();
            AssetDatabase.CreateAsset(mask, path);
            return mask;
        }

        /// <summary>Instance of an own prop model with one material of the lighthouse pack on every renderer and its LODs.</summary>
        /// <summary>Signs of life on a jetty (Art/blender/jetty_dressing.py, world look pass 2026-12-15 B2): fish crates and
        /// a lobster pot (LH_Wood), a rope coil (WoodHouse WH_Rope), a faded float (LH_RedMetal); 3 draw calls, no
        /// collider (all about 2 m or more from the tip where the boat docks).</summary>
        private static void AddDressing(Transform jetty, string fbx)
        {
            GameObject dressing = PlaceProp(fbx, jetty, "Dressing", "LH_Wood", JettyLods);
            var rope = AssetDatabase.LoadAssetAtPath<Material>(MaterialsRoot + "/WoodHouse/WH_Rope.mat");
            var red = AssetDatabase.LoadAssetAtPath<Material>(LightHouseMaterialsDir + "/LH_RedMetal.mat");
            if (rope == null || red == null)
            {
                throw new InvalidOperationException("WH_Rope / LH_RedMetal missing (packs not configured).");
            }
            foreach (Renderer r in dressing.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name.Contains("_Rope_"))
                {
                    r.sharedMaterial = rope;
                }
                else if (r.name.Contains("_Float_"))
                {
                    r.sharedMaterial = red;
                }
            }
        }

        /// <summary>Import the original, visual-only coastal kit for the targeted Sea1 art update.</summary>
        public static string RefreshCoastModels()
        {
            BuilderUtil.RefuseDirtyScenes();
            var log = new StringBuilder();
            ImportOwnArt(log);
            AssetDatabase.SaveAssets();
            return log.ToString();
        }

        public const string Sea1SlatePath = "Assets/_Game/Art/Materials/M_Sea1WetStone.mat";
        private const string SlateGrainPath = "Assets/_Game/Art/Textures/Sea1Slate/SlateGrain1024.jpg";

        public static Material Sea1Slate()
        {
            Shader shader = Shader.Find("MyVrGame/Sea1Slate");
            Texture2D photo = AssetDatabase.LoadAssetAtPath<Texture2D>(SlateGrainPath);
            if (shader == null || photo == null)
            {
                throw new InvalidOperationException("The Sea1 slate shader or its imported grain is missing.");
            }
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(Sea1SlatePath);
            if (mat == null || mat.shader != shader)
            {
                var authored = new Material(shader) { name = "M_Sea1WetStone" };
                if (mat == null)
                {
                    AssetDatabase.CreateAsset(authored, Sea1SlatePath);
                    mat = authored;
                }
                else
                {
                    EditorUtility.CopySerialized(authored, mat);
                    UnityEngine.Object.DestroyImmediate(authored);
                }
            }
            mat.SetTexture("_BaseMap", photo);
            mat.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static void ApplySea1Slate(Transform world, Transform masonry)
        {
            Material slate = Sea1Slate();
            foreach (Renderer r in world.GetComponentsInChildren<Renderer>(false))
            {
                if (masonry != null && r.transform.IsChildOf(masonry))
                {
                    continue;
                }
                Material[] mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] != null && (mats[i].name == "LH_Rock" || mats[i].name == "SR_Rock"))
                    {
                        mats[i] = slate;
                        changed = true;
                    }
                }
                if (changed)
                {
                    r.sharedMaterials = mats;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                }
            }
        }

        public static GameObject PlaceQuayArt(string name, Transform parent, bool timber)
        {
            return timber
                ? PlaceProp(name + ".fbx", parent, name, "LH_Wood", new[] { 0.26f, 0.014f })
                : PlaceProp(name + ".fbx", parent, name, Sea1Slate(), new[] { 0.26f, 0.014f });
        }

        public static GameObject PlaceCoastModule(string name, Transform parent, Vector3 position, float yaw, bool tidalBedrock = false)
        {
            var module = new GameObject(name);
            module.transform.SetParent(parent, false);
            module.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            if (tidalBedrock)
            {
                PlaceProp(name + ".fbx", module.transform, name + "_Mesh", Sea1Slate(), new[] { 0.18f, 0.07f, 0.01f });
            }
            else
            {
                PlaceProp(name + ".fbx", module.transform, name + "_Mesh", "LH_Rock", new[] { 0.23f, 0.09f, 0.012f });
            }
            return module;
        }

        public static void ApplySea1HouseFinish(Transform house)
        {
            const string dir = MaterialsRoot + "/WoodHouse/";
            Material siding = SceneFinish("M_Sea1HomeSiding", dir + "WH_Siding.mat",
                new Color(1.03f, 0.97f, 0.88f), new Color(0.23f, 0.19f, 0.13f));
            Material trim = SceneFinish("M_Sea1HomeTimber", dir + "WH_Timber.mat",
                new Color(1.04f, 0.93f, 0.83f), new Color(0.21f, 0.15f, 0.105f));
            Material glass = SceneFinish("M_Sea1HomeGlass", dir + "WH_Glass.mat",
                new Color(0.89f, 0.81f, 0.64f, 0.44f), new Color(0.20f, 0.105f, 0.034f));
            foreach (Renderer renderer in house.GetComponentsInChildren<Renderer>(true))
            {
                Material[] materials = renderer.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < materials.Length; i++)
                {
                    Material m = materials[i];
                    if (m == null)
                    {
                        continue;
                    }
                    switch (m.name)
                    {
                        case "WH_Siding": materials[i] = siding; changed = true; break;
                        case "WH_Timber": materials[i] = trim; changed = true; break;
                        case "WH_Glass": materials[i] = glass; changed = true; break;
                    }
                }
                if (changed)
                {
                    renderer.sharedMaterials = materials;
                }
            }
        }

        private static Material SceneFinish(string name, string source, Color tint, Color skyBounce)
        {
            const string output = "Assets/_Game/Art/Materials/";
            var original = AssetDatabase.LoadAssetAtPath<Material>(source);
            if (original == null)
            {
                throw new InvalidOperationException("Missing base material: " + source);
            }
            var authored = new Material(original) { name = name };
            authored.SetColor("_BaseColor", tint);
            // Textured, baked-in facade fill rather than extra lights, which would also touch gameplay actors.
            authored.SetTexture("_EmissionMap", original.GetTexture("_BaseMap"));
            authored.SetColor("_EmissionColor", skyBounce);
            authored.EnableKeyword("_EMISSION");
            authored.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(output + name + ".mat");
            if (existing == null)
            {
                AssetDatabase.CreateAsset(authored, output + name + ".mat");
                return authored;
            }
            EditorUtility.CopySerialized(authored, existing);
            UnityEngine.Object.DestroyImmediate(authored);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        private static GameObject PlaceProp(string fbx, Transform parent, string name, string materialName, float[] lods)
        {
            string matPath = LightHouseMaterialsDir + "/" + materialName + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                throw new InvalidOperationException($"Material {matPath} missing (lighthouse pack not configured).");
            }
            return PlaceProp(fbx, parent, name, mat, lods);
        }

        private static GameObject PlaceProp(string fbx, Transform parent, string name, Material mat, float[] lods)
        {
            string path = PropsModelsDir + "/" + fbx;
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null)
            {
                throw new InvalidOperationException($"Model {path} did not import.");
            }
            GameObject inst = Place(asset, parent, name);
            foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterial = mat;
            }
            AddLods(inst, inst.transform, lods);
            return inst;
        }

        /// <summary>
        /// Lamp room v3 replaces the old room models: drops the widened copy (<c>LampRoom_Wide.fbx</c>, nothing references it
        /// once <see cref="BuildLampRoom"/> re-saves the prefab from <c>LampRoom_Quest3.fbx</c>) and the floor rug that v3
        /// no longer has (<c>LR_Cloth</c>: its remap on the FBX, the material and the three textures; no other model uses it).
        /// Idempotent: does nothing when they are gone.
        /// </summary>
        private static void RetireLampRoomWide(StringBuilder log)
        {
            int removed = 0;
            string wide = ModelPath("LampRoom", "LampRoom_Wide.fbx");
            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(wide) != null)
            {
                removed += AssetDatabase.DeleteAsset(wide) ? 1 : 0;
            }
            var imp = AssetImporter.GetAtPath(ModelPath(LampRoom)) as ModelImporter;
            if (imp != null)
            {
                var stale = new AssetImporter.SourceAssetIdentifier(typeof(Material), "LR_Cloth");
                if (imp.GetExternalObjectMap().ContainsKey(stale))
                {
                    imp.RemoveRemap(stale);
                    imp.SaveAndReimport();
                }
            }
            string texDir = $"{ModelsRoot}/LampRoom/Textures/LR_Cloth";
            foreach (string path in new[]
            {
                $"{MaterialsRoot}/LampRoom/LR_Cloth.mat", texDir + "_Albedo.png", texDir + "_Normal.png", texDir + "_MetallicSmoothness.png",
            })
            {
                if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path) != null)
                {
                    removed += AssetDatabase.DeleteAsset(path) ? 1 : 0;
                }
            }
            if (removed > 0)
            {
                log.AppendLine($"[Quest3Art] lamp room v3: {removed} old asset(s) removed (LampRoom_Wide.fbx, LR_Cloth material + textures)");
            }
        }

        /// <summary>
        /// Own art made in Blender (scripts in Art/blender): copies the exported Sea1 props and the repainted rowboat
        /// albedo into Assets when the bytes differ, and sets the prop models' import (meters, no materials: the
        /// builder assigns the lighthouse pack's LH_Wood / LH_Rock).
        /// </summary>
        private static void ImportOwnArt(StringBuilder log)
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            BuilderUtil.EnsureFolder(PropsModelsDir);
            int copied = 0;
            // The repair table's own texture set: added here (the loop below only replaces delivered textures).
            BuilderUtil.EnsureFolder(ModelsRoot + "/RepairTable/Textures");
            foreach (string tex in RepairTableTextures)
            {
                copied += CopyIfChanged(projectRoot, OwnTexturesDir + "/RepairTable/" + tex, ModelsRoot + "/RepairTable/Textures/" + tex) ? 1 : 0;
            }
            BuilderUtil.EnsureFolder(ModelsRoot + "/SeaRocks/Textures");
            foreach (string tex in SeaRockTextures)
            {
                copied += CopyIfChanged(projectRoot, OwnTexturesDir + "/SeaRocks/" + tex, ModelsRoot + "/SeaRocks/Textures/" + tex) ? 1 : 0;
            }
            BuilderUtil.EnsureFolder("Assets/_Game/Art/Textures/Sea1Slate");
            copied += CopyIfChanged(projectRoot, OwnTexturesDir + "/Sea1Slate/SlateGrain1024.jpg", SlateGrainPath) ? 1 : 0;
            var grain = AssetImporter.GetAtPath(SlateGrainPath) as TextureImporter;
            if (grain == null)
            {
                throw new FileNotFoundException(SlateGrainPath);
            }
            string grainBefore = TextureSignature(grain);
            grain.sRGBTexture = true;
            grain.mipmapEnabled = true;
            grain.wrapMode = TextureWrapMode.Repeat;
            grain.maxTextureSize = 1024;
            TextureImporterPlatformSettings androidGrain = grain.GetPlatformTextureSettings("Android");
            androidGrain.overridden = true;
            androidGrain.maxTextureSize = 1024;
            androidGrain.format = TextureImporterFormat.ASTC_6x6;
            grain.SetPlatformTextureSettings(androidGrain);
            if (TextureSignature(grain) != grainBefore)
            {
                grain.SaveAndReimport();
            }
            BuilderUtil.EnsureFolder(ModelsRoot + "/PuzzleLens");
            foreach ((string export, string target) in OwnModels())
            {
                copied += CopyIfChanged(projectRoot, PropsExportDir + "/" + export, target) ? 1 : 0;
            }
            int textures = 0;
            BuilderUtil.EnsureFolder(ModelsRoot + "/PortableRadio/Textures");
            string[] packDirs = Directory.GetDirectories(Path.Combine(projectRoot, OwnTexturesDir));
            Array.Sort(packDirs, StringComparer.Ordinal);
            foreach (string packDir in packDirs)
            {
                string pack = Path.GetFileName(packDir);
                string target = ModelsRoot + "/" + pack + "/Textures";
                string[] files = Directory.GetFiles(packDir, "*.png");
                Array.Sort(files, StringComparer.Ordinal);
                foreach (string file in files)
                {
                    string name = Path.GetFileName(file);
                    if (pack != "PortableRadio" && !File.Exists(Path.Combine(projectRoot, target, name)))
                    {
                        continue; // Other packs repaint only the delivered textures.
                    }
                    textures++;
                    copied += CopyIfChanged(projectRoot, OwnTexturesDir + "/" + pack + "/" + name, target + "/" + name) ? 1 : 0;
                }
            }
            foreach ((string export, string path) in OwnModels())
            {
                var imp = AssetImporter.GetAtPath(path) as ModelImporter;
                if (imp == null)
                {
                    throw new FileNotFoundException($"Missing model {path}.");
                }
                string before = ModelSignature(imp) + imp.materialImportMode;
                imp.useFileScale = true;
                imp.globalScale = 1f;
                imp.bakeAxisConversion = false;
                imp.importCameras = false;
                imp.importLights = false;
                imp.importVisibility = false;
                imp.importBlendShapes = false;
                imp.importConstraints = false;
                imp.isReadable = false;
                imp.addCollider = false;
                imp.meshCompression = ModelImporterMeshCompression.Off;
                imp.importNormals = ModelImporterNormals.Import;
                imp.importTangents = ModelImporterTangents.CalculateMikk;
                imp.generateSecondaryUV = false;
                imp.materialImportMode = ModelImporterMaterialImportMode.None;
                imp.importAnimation = false;
                imp.animationType = ModelImporterAnimationType.None;
                if (ModelSignature(imp) + imp.materialImportMode != before)
                {
                    imp.SaveAndReimport();
                }
            }
            log.AppendLine($"[Quest3Art] own art: {PropModels.Length} prop models + {textures} repainted / weathered textures ({copied} file(s) copied)");
        }

        /// <summary>Own Blender models: the export file in Art/models/export and where it lands in Assets.</summary>
        private static IEnumerable<(string Export, string Target)> OwnModels()
        {
            foreach (string fbx in PropModels)
            {
                yield return (fbx == "RepairTable.fbx" ? "RepairTableBraced.fbx" : fbx, PropsModelsDir + "/" + fbx);
            }
            yield return ("PuzzleLens.fbx", PuzzleLensModelPath);
        }

        internal static bool CopyIfChanged(string projectRoot, string sourceRel, string targetRel)
        {
            string src = Path.Combine(projectRoot, sourceRel);
            if (!File.Exists(src))
            {
                throw new FileNotFoundException($"Missing {src}; run the Blender script in Art/blender first.");
            }
            string dst = Path.Combine(projectRoot, targetRel);
            if (File.Exists(dst))
            {
                byte[] a = File.ReadAllBytes(src);
                byte[] b = File.ReadAllBytes(dst);
                bool same = a.Length == b.Length;
                for (int i = 0; same && i < a.Length; i++)
                {
                    same = a[i] == b[i];
                }
                if (same)
                {
                    return false;
                }
            }
            File.Copy(src, dst, true);
            AssetDatabase.ImportAsset(targetRel, ImportAssetOptions.ForceSynchronousImport);
            return true;
        }

        /// <summary>
        /// WoodHouse: stilt house + dock, origin on the water under the house, door/stairs/dock toward +Z (README).
        /// The FloorCrack model (same frame) replaces the house's two floor panels: its 4 stages sit on the same pivot,
        /// stage 0 active, each with the same BoxCollider so the floor stays walkable whichever stage shows. The door is
        /// built standing open (swung 95° inward about its hinge, BoxCollider with it) so the player can walk in on foot
        /// (02-gameplay.md 4b, decision log 2026-12-12); door behaviour is later gameplay work. Stairs and the door sill
        /// get invisible ramp colliders (<see cref="AddWalkRamps"/>) so walking over them has no step pops.
        /// </summary>
        public const string CurtainMaterial = "WH_Cloth";
        /// <summary>The window curtain is the WH_Cloth part on the house's +Z side (prefab z above this); the small cloth on
        /// the -Z side is a flat table runner and stays as modelled.</summary>
        public const float CurtainMinZ = 0.5f;

        /// <summary>
        /// World look pass 2026-12-15 (art review Intro_Crack: "the curtain is a stiff folded sheet"): the modeller's
        /// curtain is a zig-zag of flat panels with split normals, so every fold reads as a hard crease. A copy of the
        /// house mesh (the team's FBX is untouched) gets one averaged normal per fold edge on the curtain's front and back
        /// faces, so the folds shade as soft drapes. Saved next to the model as WH_House_LODn_SoftCloth.asset.
        /// </summary>
        private static void SoftenCurtain(Transform node, StringBuilder log)
        {
            var mf = node.GetComponent<MeshFilter>();
            var mr = node.GetComponent<MeshRenderer>();
            int sub = Array.FindIndex(mr.sharedMaterials, m => m != null && m.name == CurtainMaterial);
            if (mf == null || sub < 0)
            {
                throw new InvalidOperationException($"{node.name}: no {CurtainMaterial} part (WoodHouse model changed?)");
            }
            Mesh mesh = UnityEngine.Object.Instantiate(mf.sharedMesh);
            mesh.name = node.name + "_SoftCloth";
            Vector3[] v = mesh.vertices;
            Vector3[] n = mesh.normals;
            var curtain = new HashSet<int>();
            foreach (int i in mesh.GetTriangles(sub))
            {
                if (node.TransformPoint(v[i]).z > CurtainMinZ) // house root at the origin while the prefab is built
                {
                    curtain.Add(i);
                }
            }
            var groups = new Dictionary<Vector3Int, List<int>>();
            foreach (int i in curtain)
            {
                var key = Vector3Int.RoundToInt(v[i] * 1000f);
                if (!groups.TryGetValue(key, out List<int> list))
                {
                    groups[key] = list = new List<int>();
                }
                list.Add(i);
            }
            var soft = (Vector3[])n.Clone();
            int changed = 0;
            foreach (List<int> list in groups.Values)
            {
                foreach (int i in list)
                {
                    // Average only over the same face of the thin sheet (front vs back must not cancel): the side is the
                    // sign of the prefab-space normal's z (the curtain hangs across the window, facing the room or the glass).
                    bool front = CurtainFront(node, n[i]);
                    Vector3 sum = Vector3.zero;
                    foreach (int j in list)
                    {
                        if (CurtainFront(node, n[j]) == front)
                        {
                            sum += n[j];
                        }
                    }
                    if (sum.sqrMagnitude > 1e-8f && Vector3.Dot(sum.normalized, n[i]) < 0.9999f)
                    {
                        soft[i] = sum.normalized;
                        changed++;
                    }
                }
            }
            mesh.normals = soft;
            mesh.RecalculateTangents();
            string dir = ModelsRoot + "/WoodHouse/Meshes";
            BuilderUtil.EnsureFolder(dir);
            string path = dir + "/" + mesh.name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                UnityEngine.Object.DestroyImmediate(mesh);
                mesh = existing;
            }
            else
            {
                AssetDatabase.CreateAsset(mesh, path);
            }
            mf.sharedMesh = mesh;
            log.AppendLine($"WoodHouse: curtain softened on {node.name} ({curtain.Count} vertices, {changed} normals averaged)");
        }

        /// <summary>Which face of the curtain sheet a normal belongs to (prefab-space z sign).</summary>
        public static bool CurtainFront(Transform node, Vector3 localNormal) => node.TransformDirection(localNormal).z >= 0f;

        // The importer combines all parts. Each renderer must belong only to its moving part's LODGroup.
        private static void RemoveCombinedLod(GameObject instance)
        {
            if (instance.TryGetComponent(out LODGroup combined)) UnityEngine.Object.DestroyImmediate(combined);
        }

        private static void BuildWoodHouse(StringBuilder log)
        {
            var root = new GameObject("WoodHouse");
            try
            {
                GameObject inst = Place(Model(WoodHouse), root.transform, "WoodHouse_Quest3");
                RemoveCombinedLod(inst);
                AddMeshCollider(inst, "WH_House_LOD0", "WH_House_LOD2");
                AddMeshCollider(inst, "WH_Dock_LOD0", "WH_Dock_LOD2");
                AddBox(Find(inst, "WH_Door_Mesh"));
                OpenDoor(Find(inst, "WH_Door"));
                AddWalkRamps(root.transform);
                SoftenCurtain(Find(inst, "WH_House_LOD0"), log);
                SoftenCurtain(Find(inst, "WH_House_LOD1"), log);
                AddLods(Find(inst, "WH_House").gameObject, Find(inst, "WH_House"), HouseLods);
                AddLods(Find(inst, "WH_Dock").gameObject, Find(inst, "WH_Dock"), HouseLods);
                AddDeskBracing(root.transform, Find(inst, "WH_House").GetComponent<LODGroup>());
                Find(inst, "WH_Floor_Panel_Normal").gameObject.SetActive(false);
                Find(inst, "WH_Floor_Panel_Cracked").gameObject.SetActive(false);
                foreach ((string node, float range, float intensity) in HouseLights)
                {
                    Light l = Find(inst, node).gameObject.AddComponent<Light>();
                    l.type = LightType.Point;
                    l.color = new Color(1f, 0.72f, 0.42f);
                    l.range = range;
                    l.intensity = intensity;
                    l.shadows = LightShadows.None;
                }

                GameObject floor = Place(Model(FloorCrack), root.transform, "FloorCrack");
                for (int i = 0; i < FloorCrackStages.Length; i++)
                {
                    Transform stage = Find(floor, FloorCrackStages[i]);
                    AddBox(stage);
                    // Same collider for every stage (README): the intact panel's bounds, not the sunken crack's.
                    if (i > 0)
                    {
                        BoxCollider first = Find(floor, FloorCrackStages[0]).GetComponent<BoxCollider>();
                        BoxCollider bc = stage.GetComponent<BoxCollider>();
                        bc.center = first.center;
                        bc.size = first.size;
                    }
                    stage.gameObject.SetActive(i == 0);
                }
                FurnitureColliders.WoodHouse(root, log); // what the drawn hands stop at (02-gameplay.md controls)
            }
            catch
            {
                UnityEngine.Object.DestroyImmediate(root); // Save destroys it on success; a throw before Save must not leave it in the scene
                throw;
            }
            Save(root, WoodHousePrefab, log);
        }

        /// <summary>Regenerate only the two furniture prefabs from their authored Blender parts.</summary>
        public static string RefreshJoinery()
        {
            BuilderUtil.RefuseDirtyScenes();
            var log = new StringBuilder();
            ImportOwnArt(log);
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null)
            {
                throw new InvalidOperationException("URP Lit shader not found.");
            }
            BuildRepairTable(lit, log);
            BuildWoodHouse(log);
            AssetDatabase.SaveAssets();
            return log.ToString();
        }

        private static void AddDeskBracing(Transform house, LODGroup lodGroup)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(PropsModelsDir + "/WoodHouseDeskBracing.fbx");
            Material wood = AssetDatabase.LoadAssetAtPath<Material>(MaterialsRoot + "/WoodHouse/WH_Furniture.mat");
            if (asset == null || wood == null)
            {
                throw new InvalidOperationException("WoodHouse desk bracing source or material was not imported.");
            }

            // Art only; the vendor desk, its gameplay colliders, and its prefab's relative anchors stay in place.
            GameObject brace = Place(asset, house, "DeskCrossbar");
            Renderer renderer = brace.GetComponentInChildren<MeshRenderer>();
            renderer.sharedMaterial = wood;
            LOD[] lods = lodGroup.GetLODs();
            var near = new List<Renderer>(lods[0].renderers) { renderer };
            lods[0].renderers = near.ToArray();
            lodGroup.SetLODs(lods);
            lodGroup.RecalculateBounds();
        }

        /// <summary>Door swing (degrees about world up, + = inward: the door leaf lies along +X from the hinge, the room is −Z).</summary>
        public const float DoorOpenDegrees = 95f;

        /// <summary>
        /// WoodHouse walking surfaces measured from the model's colliders (2 cm raycast grid, 2026-12-12, house frame):
        /// dock deck 0.76 m; 5 steps of 0.19 m rise / 0.31 m run, nosings from (z 4.92, 0.95 m) to (z 3.68, 1.71 m);
        /// porch 1.90 m from z 3.34; door sill 2.04 m (0.14 m) at z 2.34–2.28 over the door opening x 1.15–2.13.
        /// Invisible ramps make every one of them a slope change instead of a step (no camera pops, 07-comfort.md
        /// vertical speed ≤ 1.0 m/s): the stair ramp runs 2 cm over the nosing line (≈ 31.5°), its low end sunk into
        /// the deck; a flat landing bridges its top to the porch; two 19° ramps lead over the door sill.
        /// </summary>
        public static readonly Vector3 StairLow = new Vector3(1.65f, 0.76f, 5.263f);
        public static readonly Vector3 StairHigh = new Vector3(1.65f, 1.90f, 3.403f);
        public const float StairWidth = 1.5f;
        public const float StairLandingEndZ = 3.2f;
        public static readonly Vector3 SillOutsideLow = new Vector3(1.64f, 1.90f, 2.75f);
        public static readonly Vector3 SillOutsideHigh = new Vector3(1.64f, 2.04f, 2.34f);
        public static readonly Vector3 SillInsideHigh = new Vector3(1.64f, 2.04f, 2.28f);
        public static readonly Vector3 SillInsideLow = new Vector3(1.64f, 1.90f, 1.87f);
        public const float SillWidth = 0.95f;

        /// <summary>How far (m, along the slope) a ramp's low end is carried on below the floor it starts from.</summary>
        public const float RampSink = 0.15f;

        private const float RampThickness = 0.1f;

        private static void OpenDoor(Transform door)
        {
            // The prefab root is at the origin while building, so world = house frame.
            door.RotateAround(door.position, Vector3.up, DoorOpenDegrees);
        }

        private static void AddWalkRamps(Transform root)
        {
            AddRamp(root, "WH_StairRamp", StairLow, StairHigh, StairWidth);
            AddFlat(root, "WH_StairLanding", StairHigh, StairLandingEndZ, StairWidth);
            AddRamp(root, "WH_SillRampOutside", SillOutsideLow, SillOutsideHigh, SillWidth);
            AddFlat(root, "WH_SillTop", SillOutsideHigh, SillInsideHigh.z, SillWidth);
            AddRamp(root, "WH_SillRampInside", SillInsideLow, SillInsideHigh, SillWidth);
        }

        /// <summary>Box collider whose top face runs from <paramref name="low"/> up to <paramref name="high"/> (house frame).</summary>
        private static void AddRamp(Transform root, string name, Vector3 low, Vector3 high, float width)
        {
            Vector3 dir = (high - low).normalized;
            Vector3 sunk = low - dir * RampSink;
            Quaternion rotation = Quaternion.LookRotation(dir, Vector3.up);
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.localRotation = rotation;
            go.transform.localPosition = (sunk + high) * 0.5f - rotation * Vector3.up * (RampThickness * 0.5f);
            go.AddComponent<BoxCollider>().size = new Vector3(width, RampThickness, (high - sunk).magnitude);
        }

        /// <summary>Flat box collider, top at <paramref name="from"/>.y, from z = from.z to <paramref name="toZ"/>.</summary>
        private static void AddFlat(Transform root, string name, Vector3 from, float toZ, float width)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(from.x, from.y - RampThickness * 0.5f, (from.z + toZ) * 0.5f);
            go.AddComponent<BoxCollider>().size = new Vector3(width, RampThickness, Mathf.Abs(from.z - toZ));
        }

        /// <summary>
        /// Ship1: ~12 m wooden sailboat, origin on the waterline amidships, bow +Z (README); static (moored). Same LOD
        /// heights for hull, boom and jib; the rudder (176 tris) draws at every distance; MeshCollider of the LOD2 hull.
        /// </summary>
        private static void BuildShip(StringBuilder log)
        {
            var root = new GameObject("Ship1");
            try
            {
                GameObject inst = Place(Model(Ship1), root.transform, "Ship1_Quest3");
                RemoveCombinedLod(inst);
                AddMeshCollider(inst, "SH_Ship_LOD0", "SH_Ship_LOD2");
                foreach (string part in new[] { "SH_Ship", "SH_Boom", "SH_Jib" })
                {
                    Transform t = Find(inst, part);
                    AddLods(t.gameObject, t, ShipLods);
                }
            }
            catch
            {
                UnityEngine.Object.DestroyImmediate(root); // a throw before Save must not leave it in the scene
                throw;
            }
            Save(root, ShipPrefab, log);
        }

        /// <summary>
        /// FresnelLens_L/M/S: one prefab per lens, pivot at the centre of its flat base, curved face +Y (README). The
        /// model instance is unpacked so the other two lenses can be removed. Convex MeshCollider from LOD2; no
        /// Rigidbody yet (grabbing is gameplay work: masses 8 / 2 / 0.6 kg in the README).
        /// </summary>
        private static void BuildFresnelLenses(StringBuilder log)
        {
            foreach (string piece in FresnelLensPieces)
            {
                var root = new GameObject(piece.Replace("FL_Lens", "FresnelLens"));
                try
                {
                    GameObject inst = Place(Model(FresnelLens), root.transform, "FresnelLens_Quest3");
                    PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    foreach (string other in FresnelLensPieces)
                    {
                        if (other != piece)
                        {
                            UnityEngine.Object.DestroyImmediate(Find(inst, other).gameObject);
                        }
                    }
                    Transform lens = Find(inst, piece);
                    foreach (LODGroup g in inst.GetComponentsInChildren<LODGroup>(true))
                    {
                        if (g.gameObject != lens.gameObject)
                        {
                            UnityEngine.Object.DestroyImmediate(g); // would still list the removed lenses' renderers
                        }
                    }
                    inst.transform.localPosition -= root.transform.InverseTransformPoint(lens.position); // lens pivot onto the prefab root
                    MeshCollider mc = Find(inst, piece + "_LOD0").gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = Find(inst, piece + "_LOD2").GetComponent<MeshFilter>().sharedMesh;
                    mc.convex = true;
                    AddLods(lens.gameObject, lens, PropLods);
                }
                catch
                {
                    UnityEngine.Object.DestroyImmediate(root); // a throw before Save must not leave it in the scene
                    throw;
                }
                Save(root, FresnelLensPrefab(piece), log);
            }
        }

        // ---------------------------------------------------------------- second delivery (drive 2026-12-12)

        private static readonly float[] MatchboxLods = { 0.12f, 0.04f, 0.006f };   // README
        private static readonly float[] MatchstickLods = { 0.05f, 0.015f, 0.004f }; // README
        private static readonly float[] RockLods = { 0.30f, 0.11f, 0.015f };        // README

        /// <summary>"Hand_R_Rig|R_Open" → "Open" (take name after the armature, side prefix dropped).</summary>
        public static string PoseClipName(string take)
        {
            string n = take.Substring(take.LastIndexOf('|') + 1);
            if (n.StartsWith("R_", StringComparison.Ordinal) || n.StartsWith("L_", StringComparison.Ordinal))
            {
                n = n.Substring(2);
            }
            return n;
        }

        private static void SaveOrDiscard(GameObject root, string path, StringBuilder log, Action<GameObject> build)
        {
            try
            {
                build(root);
            }
            catch
            {
                UnityEngine.Object.DestroyImmediate(root); // a throw before Save must not leave it in the scene
                throw;
            }
            Save(root, path, log);
        }

        /// <summary>
        /// Oil (hurricane) lantern, 30.6 cm (36 cm with the bail up), pivot at the base centre: LODs on the body, convex
        /// MeshCollider from LOD2, box on the bail, warm point light at LN_Light without shadows (vendor values). Not placed
        /// yet; knob / wick / flame motion is gameplay work.
        /// </summary>
        private static void BuildOilLantern(StringBuilder log) => SaveOrDiscard(new GameObject("OilLantern"), OilLanternPrefab, log, root =>
        {
            GameObject inst = Place(Model(OilLantern), root.transform, "OilLantern_Quest3");
            RemoveCombinedLod(inst);
            MeshCollider mc = Find(inst, "LN_Lantern_LOD0").gameObject.AddComponent<MeshCollider>();
            mc.sharedMesh = Find(inst, "LN_Lantern_LOD2").GetComponent<MeshFilter>().sharedMesh;
            mc.convex = true;
            AddBox(Find(inst, "LN_Handle_Mesh"));
            Transform body = Find(inst, "LN_Lantern");
            AddLods(body.gameObject, body, PropLods);
            Light l = Find(inst, "LN_Light").gameObject.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.72f, 0.42f);
            l.range = 3f;
            l.intensity = 1.3f;
            l.shadows = LightShadows.None;
        });

        /// <summary>
        /// Matchbox 52 × 36.5 × 15.5 mm, pivot at the bottom centre; the "Drawer" node slides out along +Z (0–40 mm, at
        /// the closed position in the prefab). One LODGroup on Sleeve and one on Drawer, boxes on both LOD0 meshes.
        /// </summary>
        private static void BuildMatchbox(StringBuilder log) => SaveOrDiscard(new GameObject("Matchbox"), MatchboxPrefab, log, root =>
        {
            GameObject inst = Place(Model(Matchbox), root.transform, "Matchbox_Quest3");
            RemoveCombinedLod(inst);
            foreach (string part in new[] { "Sleeve", "Drawer" })
            {
                AddBox(Find(inst, part + "_LOD0"));
                Transform t = Find(inst, part);
                AddLods(t.gameObject, t, MatchboxLods);
            }
        });

        /// <summary>Matchstick 46 mm, pivot mid-stick, red head toward +Z (Head_Tip); box from LOD0, no Rigidbody yet.</summary>
        private static void BuildMatchstick(StringBuilder log) => SaveOrDiscard(new GameObject("Matchstick"), MatchstickPrefab, log, root =>
        {
            GameObject inst = Place(Model(Matchstick), root.transform, "Matchstick_Quest3");
            AddBox(Find(inst, "Matchstick_LOD0"));
            AddLods(inst, inst.transform, MatchstickLods);
        });

        /// <summary>
        /// Two-sided swivel mirror, 43.5 cm, pivot at the base centre: Yaw_Pivot (vertical axis) → Pitch_Pivot (mirror
        /// centre, horizontal axis) → Mirror_Front (+Z face) / Mirror_Back. MeshCollider on the static base, box on the
        /// frame (turns with the pitch). No LODs in the delivery (~15.4 k tris). Rotation logic is gameplay work.
        /// </summary>
        private static void BuildMirror(StringBuilder log) => SaveOrDiscard(new GameObject("Mirror"), MirrorPrefab, log, root =>
        {
            GameObject inst = Place(Model(Mirror), root.transform, "Mirror_Quest3");
            // The delivered mesh has Mirror_Front on its −Z side (EditMode test, 2026-12-12), against the README: turn it
            // half a turn about the base pivot so the reflecting face looks along the prefab's +Z.
            inst.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * inst.transform.localRotation; // keep the FBX root rotation
            AddMeshCollider(inst, "Base_Mesh", "Base_Mesh");
            AddBox(Find(inst, "Frame_Mesh"));
        });

        /// <summary>Coastal rock 5.5 × 4.3 × 2.8 m, pivot at the base centre on the ground, front +Z; MeshCollider from LOD2.</summary>
        private static void BuildRock1(StringBuilder log) => SaveOrDiscard(new GameObject("Rock1"), Rock1Prefab, log, root =>
        {
            GameObject inst = Place(Model(Rock1), root.transform, "Rock1_Quest3");
            RemoveCombinedLod(inst);
            AddMeshCollider(inst, "RK1_Rock_LOD0", "RK1_Rock_LOD2");
            Transform rock = Find(inst, "RK1_Rock");
            AddLods(rock.gameObject, rock, RockLods);
        });

        /// <summary>
        /// One player hand (skinned, 17 bones, clips Open / Grip), pivot at the wrist, fingers +Z, palm −Y. Visual only:
        /// wiring to the controllers and the grip pose blend belong to the hands work (skill vr-hands).
        /// </summary>
        private static void BuildHand(StringBuilder log, Package p, string name, string path) => SaveOrDiscard(new GameObject(name), path, log, root =>
        {
            GameObject inst = Place(Model(p), root.transform, name + "_Model");
            // Delivered with the fingers along −Z (EditMode test, 2026-12-12), against the README: half a turn about the
            // wrist (up axis) puts them along +Z with the palm still −Y.
            inst.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * inst.transform.localRotation; // keep the FBX root rotation
        });

        /// <summary>
        /// Reworked rowboat as delivered (3.42 × 1.4 m, origin on the modeler's waterline, bow +Z, 4 tiling materials,
        /// oars RB2_Oar_L/R pivoting at the oarlocks, at the modeler's rest pose). The player's boat is
        /// <see cref="BuildRowboatVisual"/>, built from the same model (user decision 2026-12-12).
        /// </summary>
        private static void BuildRowBoatEdit1(StringBuilder log) => SaveOrDiscard(new GameObject("RowBoatEdit1"), RowBoatEdit1Prefab, log, root =>
        {
            GameObject inst = Place(Model(RowBoatEdit1), root.transform, "RowBoatEdit1_Quest3");
            RemoveCombinedLod(inst);
            Transform boat = Find(inst, "RB2_Boat");
            AddLods(boat.gameObject, boat, BoatLods);
        });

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
                Mesh mesh = r is SkinnedMeshRenderer skinned ? skinned.sharedMesh
                    : r.GetComponent<MeshFilter>() != null ? r.GetComponent<MeshFilter>().sharedMesh : null;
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
