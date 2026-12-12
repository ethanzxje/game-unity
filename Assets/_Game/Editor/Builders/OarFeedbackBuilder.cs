using System;
using System.IO;
using System.Text;
using MyVrGame.Boat;
using MyVrGame.Controls;
using MyVrGame.Rowing;
using MyVrGame.Water;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>
    /// Oar–water feedback (roadmap Phase 1, 02-gameplay.md "Feedback matrix"): placeholder oar sounds (procedural
    /// WAVs, replaced in the base-audio item), the ripple anchor, ripple and particle materials, OarFeedback (one per oar) + splash /
    /// drip particles + audio sources on each BoatRig oar, BoatWake on the boat, and the scene's WaterRipples.
    /// Runs after <see cref="BoatBuilder"/> (which recreates the prefab) from <see cref="RowingPoolBuilder"/>. Idempotent.
    /// </summary>
    public static class OarFeedbackBuilder
    {
        public const string AudioDir = SceneBuilder.CodeRoot + "/Audio/Placeholder";
        public const string RippleAnchorPath = SceneBuilder.CodeRoot + "/Data/Anchors/RippleAnchor.asset";
        public const string RippleMaterialPath = SceneBuilder.CodeRoot + "/Art/Materials/M_WaterRipple.mat";
        /// <summary>Ring colour (was 0.86, 0.93, 0.88: a near-white ring), trough colour, and shape: ring width
        /// (was 0.12), max alpha (was 0.55), trough alpha (was 0.18). User feedback 2026-12-12: -40 %.</summary>
        public static readonly Color RippleRingColor = new Color(0.74f, 0.83f, 0.79f, 1f);
        public static readonly Color RippleTroughColor = new Color(0.07f, 0.24f, 0.25f, 1f);
        public static readonly Vector4 RippleShape = new Vector4(0.075f, 0.33f, 0.11f, 0f);
        public const string SplashMaterialPath = SceneBuilder.CodeRoot + "/Art/Materials/M_PaddleSplash.mat";
        public const string SoftDotPath = SceneBuilder.CodeRoot + "/Art/Textures/T_SoftDot.png";
        private const int SampleRate = 48000;

        /// <summary>Audio DSP buffer (samples): "Best latency" = 256 ≈ 5.3 ms at 48 kHz (1024 would be 21 ms of the 28 ms budget).</summary>
        public const int DspBufferSize = 256;

        public static void Build(Scene scene, StringBuilder log)
        {
            SetDspBuffer(log);
            AudioClip[] plunks = new AudioClip[3];
            for (int i = 0; i < plunks.Length; i++)
            {
                plunks[i] = Wav($"Paddle_Plunk_{i}", Plunk(i), false);
            }
            // The team's cut oar strokes (sheet O8 oar row, files mai_cheo_1/2/4 → SFX_OarSplash_01/02/04;
            // 03 is a much quieter stroke) replace the generated plunks once they exist; the attack is trimmed so the
            // sound still starts on the blade's entry (tools/audio/import_team_cut.py).
            string[] real = { "SFX_OarSplash_01", "SFX_OarSplash_02", "SFX_OarSplash_04" };
            for (int i = 0; i < plunks.Length && i < real.Length; i++)
            {
                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(ChapterAssetsBuilder.AudioDir + "/" + real[i] + ".wav");
                if (clip != null)
                {
                    plunks[i] = clip;
                }
            }
            AudioClip drip = Wav("Paddle_Drip", Drip(), false);
            AudioClip rush = Wav("Paddle_Rush_Loop", Rush(), true);

            RippleAnchor anchor = BuilderUtil.LoadOrCreate<RippleAnchor>(RippleAnchorPath);
            Material rippleMat = MaterialAt(RippleMaterialPath, "MyVrGame/WaterRipple");
            // Ripple / wake look, set every run (the shader defaults only apply to a new material). Toned down ~40 %
            // after user feedback 2026-12-12 ("the effect when the boat passes is over the top"); timing unchanged.
            rippleMat.SetColor("_Color", RippleRingColor);
            rippleMat.SetColor("_Trough", RippleTroughColor);
            rippleMat.SetVector("_Shape", RippleShape);
            EditorUtility.SetDirty(rippleMat);
            Material splashMat = SplashMaterial();

            BuildPrefab(anchor, splashMat, plunks, drip, rush);

            var ripplesGo = new GameObject("WaterRipples");
            SceneManager.MoveGameObjectToScene(ripplesGo, scene);
            ripplesGo.AddComponent<MeshFilter>();
            var mr = ripplesGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = rippleMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            WaterRipples ripples = ripplesGo.AddComponent<WaterRipples>();
            BuilderUtil.SetRef(ripples, "rippleAnchor", anchor);
            BuilderUtil.SetRef(ripples, "waterAnchor", AssetDatabase.LoadAssetAtPath<WaterAnchor>(BoatBuilder.WaterAnchorPath));
            log.AppendLine($"oar feedback: {plunks.Length} plunks ({plunks[0].name}…) + drip + rush loop (placeholder WAVs), OarFeedback x2 + BoatWake in {BoatBuilder.PrefabPath}, WaterRipples (64) in scene");
        }

        private static void SetDspBuffer(StringBuilder log)
        {
            UnityEngine.Object[] objs = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/AudioManager.asset");
            if (objs.Length == 0)
            {
                throw new InvalidOperationException("ProjectSettings/AudioManager.asset not found: cannot set the DSP buffer (latency budget)");
            }
            var so = new SerializedObject(objs[0]);
            // The Audio settings UI writes both: the requested size is what persists, the other follows it.
            SerializedProperty requested = so.FindProperty("m_RequestedDSPBufferSize")
                ?? throw new InvalidOperationException("AudioManager has no m_RequestedDSPBufferSize: the 28 ms latency budget needs a 256-sample buffer");
            SerializedProperty size = so.FindProperty("m_DSPBufferSize")
                ?? throw new InvalidOperationException("AudioManager has no m_DSPBufferSize");
            if (requested.intValue != DspBufferSize || size.intValue != DspBufferSize)
            {
                requested.intValue = DspBufferSize;
                size.intValue = DspBufferSize;
                so.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
            }
            so.Update();
            if (so.FindProperty("m_RequestedDSPBufferSize").intValue != DspBufferSize)
            {
                throw new InvalidOperationException("DSP buffer did not stay at " + DspBufferSize);
            }
            log.AppendLine("audio: DSP buffer " + DspBufferSize);
        }

        private static void BuildPrefab(RippleAnchor anchor, Material splashMat, AudioClip[] plunks, AudioClip drip, AudioClip rush)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(BoatBuilder.PrefabPath);
            try
            {
                OarBody[] oars = root.GetComponentsInChildren<OarBody>(true);
                OarRig rig = root.GetComponentInChildren<OarRig>(true);
                BoatBody boat = root.GetComponentInChildren<BoatBody>(true);
                if (oars.Length != 2 || rig == null || boat == null)
                {
                    throw new InvalidOperationException($"{BoatBuilder.PrefabPath} needs 2 OarBody, an OarRig and a BoatBody");
                }
                // One feedback set per blade; the haptic goes to the hand of that oar (02-gameplay.md feedback matrix).
                foreach (OarBody oar in oars)
                {
                    GameObject oarGo = oar.gameObject;
                    Remove<OarFeedback>(oarGo);
                    foreach (string child in new[] { "Splash", "Drips", "OarOneShots", "OarRush" })
                    {
                        Transform t = oarGo.transform.Find(child);
                        if (t != null)
                        {
                            UnityEngine.Object.DestroyImmediate(t.gameObject);
                        }
                    }

                    ParticleSystem splash = Particles(oarGo.transform, "Splash", splashMat, 40, 0.45f, 1.6f, 0.035f, 1.4f, 0.06f);
                    ParticleSystem drips = Particles(oarGo.transform, "Drips", splashMat, 20, 0.6f, 0.1f, 0.018f, 1f, 0.02f);
                    AudioSource oneShots = Source(oarGo.transform, "OarOneShots", null, false);
                    AudioSource rushSource = Source(oarGo.transform, "OarRush", rush, true);

                    OarFeedback fb = oarGo.AddComponent<OarFeedback>();
                    BuilderUtil.SetRef(fb, "oar", oar);
                    BuilderUtil.SetRef(fb, "rig", rig);
                    BuilderUtil.SetRef(fb, "rippleAnchor", anchor);
                    BuilderUtil.SetRef(fb, "hapticRequested", AssetDatabase.LoadAssetAtPath<HapticRequestEventChannel>(RigBuilder.Channel("HapticRequested")));
                    BuilderUtil.SetRef(fb, "splash", splash);
                    BuilderUtil.SetRef(fb, "drips", drips);
                    BuilderUtil.SetRef(fb, "oneShots", oneShots);
                    BuilderUtil.SetRef(fb, "rush", rushSource);
                    BuilderUtil.SetRef(fb, "drip", drip);
                    var so = new SerializedObject(fb);
                    SerializedProperty arr = so.FindProperty("plunks");
                    arr.arraySize = plunks.Length;
                    for (int i = 0; i < plunks.Length; i++)
                    {
                        arr.GetArrayElementAtIndex(i).objectReferenceValue = plunks[i];
                    }
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                Remove<BoatWake>(boat.gameObject);
                BoatWake wake = boat.gameObject.AddComponent<BoatWake>();
                BuilderUtil.SetRef(wake, "boat", boat);
                BuilderUtil.SetRef(wake, "rippleAnchor", anchor);

                PrefabUtility.SaveAsPrefabAsset(root, BoatBuilder.PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void Remove<T>(GameObject go) where T : Component
        {
            foreach (T c in go.GetComponents<T>())
            {
                UnityEngine.Object.DestroyImmediate(c, true);
            }
        }

        private static ParticleSystem Particles(Transform parent, string name, Material mat, int max, float lifetime,
            float speed, float size, float gravity, float radius)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1f;
            main.maxParticles = max;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.7f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new Color(0.86f, 0.93f, 0.9f, 0.85f);
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = radius;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        private static AudioSource Source(Transform parent, string name, AudioClip clip, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var a = go.AddComponent<AudioSource>();
            a.playOnAwake = loop;
            a.loop = loop;
            a.clip = clip;
            a.volume = loop ? 0f : 1f;
            a.spatialBlend = 1f;
            a.dopplerLevel = 0f;
            a.rolloffMode = AudioRolloffMode.Logarithmic;
            a.minDistance = 0.5f;
            a.maxDistance = 25f;
            return a;
        }

        private static Material MaterialAt(string path, string shaderName)
        {
            Shader shader = Shader.Find(shaderName) ?? throw new InvalidOperationException("shader not found: " + shaderName);
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                BuilderUtil.EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = shader;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material SplashMaterial()
        {
            Texture2D dot = SoftDot();
            Material m = MaterialAt(SplashMaterialPath, "Universal Render Pipeline/Particles/Unlit");
            m.SetTexture("_BaseMap", dot);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            m.SetOverrideTag("RenderType", "Transparent");
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Texture2D SoftDot()
        {
            const int n = 32;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f;
                    float dy = (y + 0.5f) / n * 2f - 1f;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a * (3f - 2f * a)));
                }
            }
            byte[] png = tex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tex);
            BuilderUtil.EnsureFolder(Path.GetDirectoryName(SoftDotPath).Replace('\\', '/'));
            WriteIfChanged(SoftDotPath, png);
            AssetDatabase.ImportAsset(SoftDotPath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(SoftDotPath);
            if (importer.alphaIsTransparency != true || importer.mipmapEnabled)
            {
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(SoftDotPath);
        }

        // --- Placeholder sounds (procedural, deterministic). Replaced by sourced sounds in the base-audio item.

        private static float[] Plunk(int variant)
        {
            var rng = new System.Random(101 + variant);
            int n = (int)(0.28f * SampleRate);
            var s = new float[n];
            float f0 = 190f + 35f * variant;
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Exp(-t * 22f);
                float bloop = Mathf.Sin(2f * Mathf.PI * f0 * (1f + 1.2f * Mathf.Exp(-t * 30f)) * t) * Mathf.Exp(-t * 14f);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += 0.25f * (noise - lp);
                s[i] = Mathf.Clamp(0.55f * bloop + 0.5f * lp * env, -1f, 1f) * Fade(i, n);
            }
            return s;
        }

        private static float[] Drip()
        {
            int n = (int)(0.07f * SampleRate);
            var s = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float f = 1400f + 900f * (t / 0.07f);
                s[i] = 0.4f * Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-t * 70f) * Fade(i, n);
            }
            return s;
        }

        private static float[] Rush()
        {
            // 2 s loop of low-passed noise; the ends are cross-faded so the loop has no click.
            var rng = new System.Random(7);
            int n = 2 * SampleRate;
            int x = SampleRate / 10;
            var raw = new float[n + x];
            float lp1 = 0f, lp2 = 0f;
            for (int i = 0; i < raw.Length; i++)
            {
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp1 += 0.08f * (noise - lp1);
                lp2 += 0.08f * (lp1 - lp2);
                raw[i] = lp2 * 2.2f;
            }
            var s = new float[n];
            for (int i = 0; i < n; i++)
            {
                s[i] = raw[i];
            }
            for (int i = 0; i < x; i++)
            {
                float k = (float)i / x;
                s[i] = Mathf.Lerp(raw[n + i], raw[i], k);
            }
            return s;
        }

        private static float Fade(int i, int n)
        {
            int edge = SampleRate / 500;
            return Mathf.Clamp01(Mathf.Min(i, n - 1 - i) / (float)edge);
        }

        private static AudioClip Wav(string name, float[] samples, bool loop)
        {
            BuilderUtil.EnsureFolder(AudioDir);
            string path = AudioDir + "/" + name + ".wav";
            using (var ms = new MemoryStream())
            using (var w = new BinaryWriter(ms))
            {
                int bytes = samples.Length * 2;
                w.Write(Encoding.ASCII.GetBytes("RIFF"));
                w.Write(36 + bytes);
                w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
                w.Write(16);
                w.Write((short)1);
                w.Write((short)1);
                w.Write(SampleRate);
                w.Write(SampleRate * 2);
                w.Write((short)2);
                w.Write((short)16);
                w.Write(Encoding.ASCII.GetBytes("data"));
                w.Write(bytes);
                foreach (float v in samples)
                {
                    w.Write((short)Mathf.RoundToInt(Mathf.Clamp(v, -1f, 1f) * 32767f));
                }
                w.Flush();
                WriteIfChanged(path, ms.ToArray());
            }
            AssetDatabase.ImportAsset(path);
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            AudioImporterSampleSettings set = importer.defaultSampleSettings;
            // Short one-shots stay decompressed in memory (no decode latency); the loop streams nothing either (2 s).
            AudioClipLoadType wanted = AudioClipLoadType.DecompressOnLoad;
            if (set.loadType != wanted || importer.forceToMono != true)
            {
                set.loadType = wanted;
                set.compressionFormat = AudioCompressionFormat.ADPCM;
                importer.defaultSampleSettings = set;
                importer.forceToMono = true;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        private static void WriteIfChanged(string assetPath, byte[] data)
        {
            string full = Path.Combine(Directory.GetCurrentDirectory(), assetPath);
            if (File.Exists(full))
            {
                byte[] old = File.ReadAllBytes(full);
                if (old.Length == data.Length && old.AsSpan().SequenceEqual(data))
                {
                    return;
                }
            }
            File.WriteAllBytes(full, data);
        }
    }
}
