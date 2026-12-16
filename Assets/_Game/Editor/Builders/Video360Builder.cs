using System.IO;
using System.Text;
using MyVrGame.Boat;
using MyVrGame.Core.Flow;
using MyVrGame.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>
    /// Builds <c>Memory360</c> (15-video-360.md "Playback in the game"; the intro is the real-time cut scene, see IntroBuilder, user decision 2026-12-14): a VideoPlayer into the
    /// 3840 × 1920 <c>RT_Video360</c>, the equirectangular skybox <c>M_Skybox360</c> (MyVrGame/Skybox360), Unity-played audio (2D music and
    /// ambience, 3D father's voice at the doc's direction) and a <see cref="Video360Player"/>. Until the .mp4 files exist
    /// the skybox shows generated 2:1 placeholder stills, one per shot (the doc's fallback; listed greybox in the assets
    /// list). The memory scene is an overlay above the lamp room: it has no seat of its own. Idempotent.
    /// </summary>
    public static class Video360Builder
    {
        public const string Dir = SceneBuilder.CodeRoot + "/Art/Video360";
        public const string RenderTexturePath = Dir + "/RT_Video360.renderTexture";
        public const string SkyboxPath = Dir + "/M_Skybox360.mat";
        public const int Width = 3840;
        public const int Height = 1920;

        public static void Build(StringBuilder log)
        {
            BuilderUtil.EnsureFolder(Dir);
            RenderTexture rt = RenderTextureAsset();
            Material sky = SkyboxAsset();
            Texture2D memory = Still("Still_Memory", Placeholder.NightRoom);

            BuildScene(ChapterScenes.Memory, Video360Kind.Memory, "memory_360.mp4", rt, sky, new Texture[] { memory },
                ChapterAssetsBuilder.MemoryFinished, null, "SFX_NightSea", new[] { "VO_Memory_01" }, new[] { "memory.narration" }, false, log);
        }

        /// <summary>Subtitle text (English, the recorded language) of each line id, from the father's line table.</summary>
        private static string[] SubtitleTexts(string[] ids)
        {
            var table = AssetDatabase.LoadAssetAtPath<MyVrGame.Radio.RadioLineTable>(ChapterAssetsBuilder.LinesAsset);
            var texts = new string[ids.Length];
            for (int i = 0; i < ids.Length; i++)
            {
                int e = table != null ? table.Find(ids[i]) : -1;
                texts[i] = e >= 0 ? MyVrGame.Radio.FatherRadio.SubtitleText(table.Entry(e), 0) : "";
            }
            return texts;
        }

        public static string ScenePath(string name) => SceneBuilder.ScenesDir + "/" + name + ".uni" + "ty";

        private static void BuildScene(string name, Video360Kind kind, string file, RenderTexture rt, Material sky,
            Texture[] stills, string finishedChannel, string musicClip, string ambienceClip, string[] lines, string[] lineIds,
            bool ownSeat, StringBuilder log)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("Video360");
            Vector3 eye;
            Quaternion facing;
            if (ownSeat)
            {
                // Intro: the player sits at the origin facing +Z (yaw 0 of the video = where the player faces).
                var seat = new GameObject("Seat");
                BoatSeat boatSeat = seat.AddComponent<BoatSeat>();
                BuilderUtil.SetRef(boatSeat, "anchor", ChapterAssetsBuilder.Load<BoatSeatAnchor>(RigBuilder.SeatAnchorPath));
                BuilderUtil.SetRef(boatSeat, "boat", seat.transform);
                var seatSo = new SerializedObject(boatSeat);
                seatSo.FindProperty("waterLevel").floatValue = 0f;
                seatSo.FindProperty("eyeHeightAboveWater").floatValue = LampRoomBuilder.EyeHeight;
                seatSo.ApplyModifiedPropertiesWithoutUndo();
                eye = new Vector3(0f, LampRoomBuilder.EyeHeight, 0f);
                facing = Quaternion.identity;
            }
            else
            {
                // Memory: above the lamp room, the player on its stool.
                eye = LampRoomBuilder.Seat + Vector3.up * LampRoomBuilder.EyeHeight;
                facing = Quaternion.Euler(0f, LampRoomBuilder.SeatYaw, 0f);
            }

            var videoGo = new GameObject("VideoPlayer");
            videoGo.transform.SetParent(root.transform, false);
            VideoPlayer video = videoGo.AddComponent<VideoPlayer>();
            video.playOnAwake = false;
            video.renderMode = VideoRenderMode.RenderTexture;
            video.targetTexture = rt;
            video.audioOutputMode = VideoAudioOutputMode.None;
            video.isLooping = false;

            AudioSource music = musicClip != null
                ? ChapterAssetsBuilder.Source(root.transform, "Music", ChapterAssetsBuilder.Clip(musicClip), false, volume: 0.6f)
                : null;
            AudioSource ambience = ChapterAssetsBuilder.Source(root.transform, "Ambience", ChapterAssetsBuilder.Clip(ambienceClip), false, true, volume: 0.4f);
            // Father's voice: intro at the radio (yaw 0°, 25° below the horizon, 0.45 m); memory at the father figure
            // (yaw 90° right, 10° below, 0.8 m), 15-video-360.md.
            Vector3 voiceDir = kind == Video360Kind.Intro
                ? Quaternion.Euler(25f, 0f, 0f) * Vector3.forward * 0.45f
                : Quaternion.Euler(10f, 90f, 0f) * Vector3.forward * 0.8f;
            AudioSource voice = ChapterAssetsBuilder.Source(root.transform, "FatherVoice", null, true, minDistance: 0.5f, maxDistance: 10f);
            voice.transform.position = eye + facing * voiceDir;
            AudioSource sfx = ChapterAssetsBuilder.Source(root.transform, "Sfx", null, false, volume: 0.6f);

            Video360Player player = root.AddComponent<Video360Player>();
            var so = new SerializedObject(player);
            so.FindProperty("kind").enumValueIndex = (int)kind;
            so.FindProperty("videoFile").stringValue = file;
            so.ApplyModifiedPropertiesWithoutUndo();
            BuilderUtil.SetRef(player, "video", video);
            BuilderUtil.SetRef(player, "target", rt);
            BuilderUtil.SetRef(player, "skybox", sky);
            SetArray(player, "stills", stills);
            BuilderUtil.SetRef(player, "finished", ChapterAssetsBuilder.Void(finishedChannel));
            BuilderUtil.SetRef(player, "pauseChanged", ChapterAssetsBuilder.Load<Core.Events.BoolEventChannel>(RigBuilder.Channel("PauseChanged")));
            BuilderUtil.SetRef(player, "hapticRequested", ChapterAssetsBuilder.Load<Controls.HapticRequestEventChannel>(RigBuilder.Channel("HapticRequested")));
            if (music != null)
            {
                BuilderUtil.SetRef(player, "music", music);
            }
            BuilderUtil.SetRef(player, "ambience", ambience);
            BuilderUtil.SetRef(player, "voice", voice);
            BuilderUtil.SetRef(player, "sfx", sfx);
            var clips = new Object[lines.Length];
            for (int i = 0; i < lines.Length; i++)
            {
                clips[i] = ChapterAssetsBuilder.CutSceneVoice(lines[i]);
            }
            SetArray(player, "lines", clips);
            var textSo = new SerializedObject(player);
            SerializedProperty textsProp = textSo.FindProperty("lineTexts");
            string[] texts = SubtitleTexts(lineIds);
            textsProp.arraySize = texts.Length;
            for (int i = 0; i < texts.Length; i++)
            {
                textsProp.GetArrayElementAtIndex(i).stringValue = texts[i];
            }
            textSo.ApplyModifiedPropertiesWithoutUndo();
            BuilderUtil.SetRef(player, "subtitleRequested", MenuBuilder.SubtitleChannel());
            if (kind == Video360Kind.Intro)
            {
                BuilderUtil.SetRef(player, "radioClick", ChapterAssetsBuilder.Clip("SFX_RadioClick"));
                BuilderUtil.SetRef(player, "cutFadeRequested", IntroBuilder.CutFadeChannel());
                BuilderUtil.SetRef(player, "radioStatic", ChapterAssetsBuilder.Clip("SFX_RadioStatic_Intro"));
                BuilderUtil.SetRef(player, "woodCrack", ChapterAssetsBuilder.Clip("SFX_WoodCrack"));
                BuilderUtil.SetRef(player, "jumpThud", ChapterAssetsBuilder.Clip("SFX_JumpThud"));
            }
            if (ownSeat)
            {
                RenderSettings.skybox = sky;
                RenderSettings.fog = false;
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = Color.black;
            }
            var view = new GameObject("CaptureView_" + name);
            view.transform.SetPositionAndRotation(eye, facing);

            BuilderUtil.EnsureFolder(SceneBuilder.ScenesDir);
            if (!EditorSceneManager.SaveScene(scene, ScenePath(name)))
            {
                throw new System.InvalidOperationException($"Could not save {ScenePath(name)}.");
            }
            log.AppendLine($"scene {ScenePath(name)}: {kind} 360 ({file} if present, else {stills.Length} still(s)), voice at {voice.transform.position.ToString("F2")}");
        }

        private static RenderTexture RenderTextureAsset()
        {
            var rt = AssetDatabase.LoadAssetAtPath<RenderTexture>(RenderTexturePath);
            if (rt == null)
            {
                rt = new RenderTexture(Width, Height, 0, RenderTextureFormat.ARGB32) { name = "RT_Video360" };
                AssetDatabase.CreateAsset(rt, RenderTexturePath);
            }
            if (rt.width != Width || rt.height != Height || rt.useMipMap)
            {
                rt.Release();
                rt.width = Width;
                rt.height = Height;
                rt.useMipMap = false;
            }
            rt.wrapModeU = TextureWrapMode.Repeat;
            rt.wrapModeV = TextureWrapMode.Clamp;
            rt.filterMode = FilterMode.Bilinear;
            EditorUtility.SetDirty(rt);
            return rt;
        }

        private static Material SkyboxAsset()
        {
            Shader shader = Shader.Find("MyVrGame/Skybox360");
            if (shader == null)
            {
                throw new System.InvalidOperationException("Shader MyVrGame/Skybox360 not found (Art/Shaders/Skybox360.shader).");
            }
            var m = AssetDatabase.LoadAssetAtPath<Material>(SkyboxPath);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, SkyboxPath);
            }
            m.shader = shader;
            m.SetFloat("_Exposure", 1f);
            m.SetFloat("_Rotation", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        private enum Placeholder
        {
            Porch,
            Room,
            NightRoom,
        }

        public static string RefreshMemoryStill()
        {
            BuilderUtil.RefuseDirtyScenes();
            Texture2D still = Still("Still_Memory", Placeholder.NightRoom);
            AssetDatabase.SaveAssets();
            return $"Memory still: {still.width} × {still.height}, no scene or audio change";
        }

        /// <summary>Equirectangular still (u = yaw, front = centre column; v = pitch).</summary>
        private static Texture2D Still(string name, Placeholder kind)
        {
            string path = Dir + "/" + name + ".png";
            const string panorama = "Art/previews/keeper_memory/KeeperMemory_3840.png";
            if (name == "Still_Memory" && File.Exists(panorama))
            {
                byte[] authored = File.ReadAllBytes(panorama);
                bool changed = !File.Exists(path) || !System.Linq.Enumerable.SequenceEqual(authored, File.ReadAllBytes(path));
                if (changed)
                {
                    File.WriteAllBytes(path, authored);
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                }
            }
            if (!File.Exists(path))
            {
                const int w = 1920;
                const int h = 960;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                var px = new Color32[w * h];
                for (int y = 0; y < h; y++)
                {
                    float pitch = (y + 0.5f) / h * 180f - 90f;
                    for (int x = 0; x < w; x++)
                    {
                        float yaw = (x + 0.5f) / w * 360f - 180f;
                        px[y * w + x] = Pixel(kind, yaw, pitch);
                    }
                }
                tex.SetPixels32(px);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);
            }
            ConfigureStill(path);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void ConfigureStill(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.mipmapEnabled || importer.maxTextureSize != 4096 || importer.wrapModeU != TextureWrapMode.Repeat)
            {
                importer.mipmapEnabled = false;
                importer.maxTextureSize = 4096;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.wrapModeU = TextureWrapMode.Repeat;
                importer.wrapModeV = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
        }

        private static Color32 Pixel(Placeholder kind, float yaw, float pitch)
        {
            float a = Mathf.Abs(yaw);
            switch (kind)
            {
                case Placeholder.Porch:
                {
                    // Sunset sea ahead; seven dark lighthouses on the horizon within ±40°; the porch wall behind.
                    if (a > 110f)
                    {
                        return new Color32(0x4A, 0x36, 0x28, 0xFF);
                    }
                    if (pitch > 0f)
                    {
                        float t = Mathf.Clamp01(pitch / 60f);
                        return Color.Lerp(new Color32(0xF2, 0xA5, 0x41, 0xFF), new Color32(0x6E, 0x62, 0x9C, 0xFF), t);
                    }
                    for (int i = 0; i < 7; i++)
                    {
                        float lx = -36f + i * 12f;
                        if (Mathf.Abs(yaw - lx) < 0.35f && pitch > -1.2f + (i % 3) * 0.1f)
                        {
                            return new Color32(0x1A, 0x16, 0x18, 0xFF);
                        }
                    }
                    return Color.Lerp(new Color32(0x2C, 0x4E, 0x66, 0xFF), new Color32(0x10, 0x24, 0x33, 0xFF), Mathf.Clamp01(-pitch / 40f));
                }
                case Placeholder.Room:
                {
                    // Weathered wood room; a window ahead with the dark sea; the desk and radio below the front.
                    bool window = a < 22f && pitch > 2f && pitch < 30f;
                    if (window)
                    {
                        return pitch < 8f ? new Color32(0x1C, 0x2E, 0x3C, 0xFF) : new Color32(0x8A, 0x6E, 0x8C, 0xFF);
                    }
                    if (pitch < -18f && a < 50f)
                    {
                        bool radio = a < 6f && pitch < -20f && pitch > -32f;
                        return radio ? new Color32(0x2A, 0x2A, 0x26, 0xFF) : new Color32(0x5A, 0x3E, 0x2A, 0xFF);
                    }
                    float plank = Mathf.Repeat(yaw * 0.4f, 1f) < 0.04f ? 0.8f : 1f;
                    var wall = new Color(0.36f, 0.27f, 0.2f) * plank;
                    return wall;
                }
                default:
                {
                    // The lamp room at night, lit warm; seven burning lights on the horizon ahead.
                    if (a < 60f && pitch > -2f && pitch < 2f)
                    {
                        for (int i = 0; i < 7; i++)
                        {
                            float lx = -36f + i * 12f;
                            if (Mathf.Abs(yaw - lx) < 0.5f && Mathf.Abs(pitch) < 0.5f)
                            {
                                return new Color32(0xF4, 0xC6, 0x6B, 0xFF);
                            }
                        }
                    }
                    if (a < 60f && pitch > -10f && pitch < 35f)
                    {
                        return pitch > 0f ? new Color32(0x10, 0x16, 0x30, 0xFF) : new Color32(0x06, 0x12, 0x22, 0xFF);
                    }
                    return Color.Lerp(new Color32(0x6A, 0x46, 0x26, 0xFF), new Color32(0x2A, 0x1C, 0x14, 0xFF), Mathf.Clamp01((pitch + 90f) / 180f));
                }
            }
        }

        private static void SetArray(Object target, string property, Object[] values)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(property);
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
