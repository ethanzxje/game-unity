using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>
    /// Baked indirect light for the two interiors (04-art-direction.md "Lighting": baked bounce light indoors; world look
    /// pass 2026-12-15, plan step 1). Mixed lights in Baked Indirect mode: the sun (and the named fills) keep their
    /// realtime direct light and shadows, and only their bounce plus the sky light is baked into small non-directional
    /// lightmaps; every other light stays realtime because the story switches it. Static = the opaque LOD0 meshes of the
    /// interior root that no game script owns (the puzzle props move). A light probe grid lights the hands and props.
    /// Runs after the scene builders (BuildAll), so every rebuild is baked again.
    /// </summary>
    public static class LightBakeBuilder
    {
        public const string SettingsPath = SceneBuilder.CodeRoot + "/Art/Lighting/LS_InteriorBaked.lighting";
        /// <summary>Texels per metre: soft bounce light only, so low (Quest memory).</summary>
        public const float Resolution = 10f;
        public const int MaxLightmapSize = 1024;
        public const float ProbeSpacing = 1.0f;
        /// <summary>Only renderers within this horizontal distance of the interior root are baked (the lamp room's sea,
        /// ship and reef 150 m out stay realtime).</summary>
        public const float InteriorRadius = 8f;

        public static void BuildAll(StringBuilder log)
        {
            Bake(IntroBuilder.ScenePath, "WoodHouse", new string[0], log);
            Scene gallery=EditorSceneManager.OpenScene(LampRoomBuilder.ScenePath,OpenSceneMode.Single);
            var theme=Sea1Builder.InScene<MyVrGame.Environment.EnvironmentApplier>(gallery);
            if(theme!=null && theme.Preset!=null && (theme.Preset.name=="TOD_"+CoastalNightBuilder.GalleryPreset ||
                theme.Preset.name=="TOD_"+CoastalSunsetBuilder.GalleryPreset ||
                theme.Preset.name=="TOD_"+CoastalDawnBuilder.GalleryPreset ||
                theme.Preset.name=="TOD_"+ReferenceCoastBuilder.GalleryPreset))
            {
                // Do not overwrite the archived daytime bake or reattach it to a coastal scene.
                log.AppendLine("LampRoom: scene-local coastal lighting, using its separate offline mirror/room reflection.");
            }
            else Bake(LampRoomBuilder.ScenePath, "Present", new[] { "Fill" }, log);
            // Sea1 Showcase stone AO and tree wind are baked into mesh copies before the GI bake reads them.
            // The water cubes are refreshed afterwards as a separate command (Sea1ShelvesBuilder.RefreshShowcaseWater).
            log.AppendLine(Sea1RockBuilder.Apply());
            log.AppendLine(Sea1ModelFinishBuilder.Apply());
            log.AppendLine(Sea1FoliageBuilder.Apply());
            log.AppendLine(Sea1GroundCoverBuilder.Apply());
            log.AppendLine(Sea1SkyBuilder.Apply());
            log.AppendLine(Sea1LightingBuilder.Bake());
            // Refresh the view through the windows after the final coast materials, rock AO and canopy tiers exist.
            log.AppendLine(LampRoomFinishBuilder.Refresh(true));
        }

        /// <summary>Bakes <paramref name="scenePath"/>: statics under the root named <paramref name="interiorRoot"/>,
        /// the directional light and <paramref name="mixedLights"/> as Mixed.</summary>
        public static void Bake(string scenePath, string interiorRoot, string[] mixedLights, StringBuilder log)
        {
            LightingSettings settings = Settings();
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Lightmapping.lightingSettings = settings;

            Transform root = FindRoot(scene, interiorRoot);
            if (root == null)
            {
                throw new System.InvalidOperationException($"{scenePath}: no '{interiorRoot}' to bake");
            }
            Bounds bounds = PrepareInterior(scene, root, ReceiveGI.Lightmaps, out int statics);
            int mixed = 0;
            foreach (GameObject g in scene.GetRootGameObjects())
            {
                foreach (Light l in g.GetComponentsInChildren<Light>(true))
                {
                    bool mix = l.type == LightType.Directional || System.Array.IndexOf(mixedLights, l.name) >= 0;
                    l.lightmapBakeType = mix ? LightmapBakeType.Mixed : LightmapBakeType.Realtime;
                    mixed += mix ? 1 : 0;
                }
            }

            if (!Lightmapping.Bake())
            {
                throw new System.InvalidOperationException($"{scenePath}: lightmap bake failed or was cancelled");
            }
            if (!EditorSceneManager.SaveScene(scene))
            {
                throw new System.InvalidOperationException("could not save " + scenePath);
            }
            log.AppendLine($"light bake {scene.name}: {statics} static renderers, {mixed} mixed light(s), " +
                           $"{LightmapSettings.lightmaps.Length} lightmap(s), probes over {bounds.size:F1} m");
        }

        /// <summary>Keep static surfaces and the probe grid when a coastal preset replaces the old lightmaps.</summary>
        internal static Bounds PrepareInterior(Scene scene, Transform root, ReceiveGI receive, out int statics)
        {
            statics = 0;
            Bounds bounds = new Bounds(root.position, Vector3.zero);
            foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(false))
            {
                Vector3 off = r.bounds.center - root.position;
                if (!Bakeable(r) || new Vector2(off.x, off.z).magnitude > InteriorRadius)
                {
                    continue;
                }
                StaticEditorFlags flags = GameObjectUtility.GetStaticEditorFlags(r.gameObject);
                GameObjectUtility.SetStaticEditorFlags(r.gameObject, flags | StaticEditorFlags.ContributeGI);
                r.receiveGI = receive;
                bounds.Encapsulate(r.bounds);
                statics++;
            }

            AddProbes(scene, bounds);
            return bounds;
        }

        /// <summary>Opaque, enabled, a LOD0 (or LOD-less) mesh with lightmap UVs, and not part of anything a game script
        /// moves or switches.</summary>
        public static bool Bakeable(MeshRenderer r)
        {
            var mf = r.GetComponent<MeshFilter>();
            if (!r.enabled || mf == null || mf.sharedMesh == null || mf.sharedMesh.uv2.Length == 0)
            {
                return false;
            }
            string n = r.name;
            int lod = n.LastIndexOf("_LOD", System.StringComparison.Ordinal);
            if (lod >= 0 && lod + 4 < n.Length && n[lod + 4] != '0')
            {
                return false;
            }
            foreach (Material m in r.sharedMaterials)
            {
                if (m == null || m.renderQueue >= (int)RenderQueue.AlphaTest + 50)
                {
                    return false;
                }
            }
            for (Transform t = r.transform; t != null; t = t.parent)
            {
                if (t.GetComponent<Rigidbody>() != null)
                {
                    return false;
                }
                foreach (MonoBehaviour mb in t.GetComponents<MonoBehaviour>())
                {
                    if (mb != null && mb.GetType().Namespace != null && mb.GetType().Namespace.StartsWith("MyVrGame"))
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        internal static LightingSettings Settings(string path = SettingsPath)
        {
            var s = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
            if (s == null)
            {
                BuilderUtil.EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
                s = new LightingSettings { name = System.IO.Path.GetFileNameWithoutExtension(path) };
                AssetDatabase.CreateAsset(s, path);
            }
            s.bakedGI = true;
            s.realtimeGI = false;
            s.mixedBakeMode = MixedLightingMode.IndirectOnly;
            s.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
            s.lightmapResolution = Resolution;
            s.lightmapMaxSize = MaxLightmapSize;
            s.lightmapPadding = 2;
            s.directionalityMode = LightmapsMode.NonDirectional;
            s.lightmapCompression = LightmapCompression.NormalQuality;
            s.maxBounces = 2;
            s.directSampleCount = 32;
            s.indirectSampleCount = 256;
            s.environmentSampleCount = 256;
            s.ao = false;
            EditorUtility.SetDirty(s);
            return s;
        }

        private static void AddProbes(Scene scene, Bounds b)
        {
            const string name = "LightProbes";
            foreach (GameObject g in scene.GetRootGameObjects())
            {
                if (g.name == name)
                {
                    Object.DestroyImmediate(g);
                }
            }
            var go = new GameObject(name);
            SceneManager.MoveGameObjectToScene(go, scene);
            var group = go.AddComponent<LightProbeGroup>();
            var points = new List<Vector3>();
            int nx = Mathf.Max(2, Mathf.CeilToInt(b.size.x / ProbeSpacing) + 1);
            int ny = Mathf.Max(2, Mathf.CeilToInt(b.size.y / ProbeSpacing) + 1);
            int nz = Mathf.Max(2, Mathf.CeilToInt(b.size.z / ProbeSpacing) + 1);
            for (int x = 0; x < nx; x++)
            {
                for (int y = 0; y < ny; y++)
                {
                    for (int z = 0; z < nz; z++)
                    {
                        points.Add(b.min + Vector3.Scale(b.size, new Vector3(x / (nx - 1f), y / (ny - 1f), z / (nz - 1f))));
                    }
                }
            }
            group.probePositions = points.ToArray();
        }

        private static Transform FindRoot(Scene scene, string name)
        {
            foreach (GameObject g in scene.GetRootGameObjects())
            {
                foreach (Transform t in g.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == name)
                    {
                        return t;
                    }
                }
            }
            return null;
        }
    }
}
