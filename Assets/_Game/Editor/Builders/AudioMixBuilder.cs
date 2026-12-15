using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using MyVrGame.Radio;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>
    /// The game's AudioMixer (05-audio.md Mix; user decision 2026-12-13): Master → Music, Ambience, SFX, Voice; snapshots
    /// "Normal" and "FatherSpeaking" (Music and Ambience −6 dB) switched by <see cref="RadioMixDucker"/>. Unity has no
    /// public API to make mixer groups or snapshots, so the asset is created through the editor's internal
    /// <c>AudioMixerController</c> by reflection (checked on Unity 6000.3); a changed API fails the build with a clear
    /// message (a mixer left half-made by such a failure is completed by the next run). Idempotent: an existing mixer
    /// keeps its groups, missing groups / snapshots are added and the ducking level is set again. <see cref="RouteAll"/> puts every source of the built scenes and the boat prefab into its group.
    /// </summary>
    public static class AudioMixBuilder
    {
        public const string MixerDir = SceneBuilder.CodeRoot + "/Audio/Mix";
        public const string MixerPath = MixerDir + "/GameMix.mixer";
        public const string Music = "Music";
        public const string Ambience = "Ambience";
        public const string Sfx = "SFX";
        public const string Voice = "Voice";
        public const string NormalSnapshot = "Normal";
        public const string SpeakingSnapshot = "FatherSpeaking";

        /// <summary>Music and ambience under the father's voice, dB (goal 2026-12-13: ~−6 dB).</summary>
        public const float DuckDb = -6f;

        private static readonly string[] Groups = { Music, Ambience, Sfx, Voice };

        /// <summary>Scenes whose sources are routed (all built content scenes and the persistent one).</summary>
        private static readonly string[] Scenes = { "Intro", "Memory360", "Sea1", "LampRoom", "RowingPool", SceneBuilder.PersistentScene };

        /// <summary>Beds of the sea and the rooms (05-audio.md Sound list, "Ambience" bus), by clip name.</summary>
        private static readonly HashSet<string> AmbienceClips = new HashSet<string>
        {
            "SFX_WavesLoop", "SFX_WindLoop", "SFX_NightSea", "SFX_IntroAmbience",
        };

        private const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        public static void Build(StringBuilder log)
        {
            BuilderUtil.EnsureFolder(MixerDir);
            Type controllerType = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.Audio.AudioMixerController");
            if (controllerType == null)
            {
                throw new InvalidOperationException("UnityEditor.Audio.AudioMixerController not found: the mixer API changed; update AudioMixBuilder.");
            }
            Object controller = AssetDatabase.LoadMainAssetAtPath(MixerPath);
            bool created = false;
            if (controller == null)
            {
                controller = (Object)Call(controllerType, null, "CreateMixerControllerAtPath", MixerPath);
                created = true;
            }
            object master = Get(controllerType, controller, "masterGroup");
            var mixer = (AudioMixer)controller;
            foreach (string name in Groups)
            {
                if (FindGroup(mixer, name) != null)
                {
                    continue;
                }
                object group = Call(controllerType, controller, "CreateNewGroup", name, false);
                Call(controllerType, controller, "AddChildToParent", group, master);
            }

            var snapshots = (Array)Get(controllerType, controller, "snapshots");
            Object normal = FindByName(snapshots, NormalSnapshot);
            if (normal == null)
            {
                normal = (Object)snapshots.GetValue(0);
            }
            normal.name = NormalSnapshot;
            EditorUtility.SetDirty(normal);
            Object speaking = FindByName(snapshots, SpeakingSnapshot);
            if (speaking == null)
            {
                Set(controllerType, controller, "TargetSnapshot", normal);
                Call(controllerType, controller, "CloneNewSnapshotFromTarget", false);
                snapshots = (Array)Get(controllerType, controller, "snapshots");
                speaking = (Object)snapshots.GetValue(snapshots.Length - 1);
                speaking.name = SpeakingSnapshot;
                EditorUtility.SetDirty(speaking);
            }
            Set(controllerType, controller, "TargetSnapshot", normal);
            Set(controllerType, controller, "startSnapshot", normal);
            foreach (string name in Groups)
            {
                object group = FindGroup(mixer, name);
                bool ducked = name == Music || name == Ambience;
                Call(group.GetType(), group, "SetValueForVolume", controller, normal, 0f);
                Call(group.GetType(), group, "SetValueForVolume", controller, speaking, ducked ? DuckDb : 0f);
            }
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(MixerPath);
            if (mixer.FindSnapshot(NormalSnapshot) == null || mixer.FindSnapshot(SpeakingSnapshot) == null)
            {
                throw new InvalidOperationException($"{MixerPath}: snapshots {NormalSnapshot} / {SpeakingSnapshot} not found after the build.");
            }
            log.AppendLine($"[Mix] {MixerPath} {(created ? "created" : "updated")}: Master → {string.Join(", ", Groups)}; snapshots {NormalSnapshot}, {SpeakingSnapshot} (Music, Ambience {DuckDb} dB)");
        }

        /// <summary>The mixer group <paramref name="name"/> (Music, Ambience, SFX, Voice).</summary>
        public static AudioMixerGroup Group(string name)
        {
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            if (mixer == null)
            {
                throw new InvalidOperationException($"Missing {MixerPath} (AudioMixBuilder.Build first).");
            }
            AudioMixerGroup group = FindGroup(mixer, name);
            if (group == null)
            {
                throw new InvalidOperationException($"{MixerPath} has no group {name}.");
            }
            return group;
        }

        /// <summary>Volume of <paramref name="group"/> in <paramref name="snapshot"/>, dB (tests, the build log).</summary>
        public static float VolumeDb(string group, string snapshot)
        {
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            object g = mixer != null ? FindGroup(mixer, group) : null;
            AudioMixerSnapshot snap = mixer != null ? mixer.FindSnapshot(snapshot) : null;
            if (g == null || snap == null)
            {
                throw new InvalidOperationException($"{MixerPath}: no group {group} or snapshot {snapshot}.");
            }
            return (float)Call(g.GetType(), g, "GetValueForVolume", mixer, snap);
        }

        /// <summary>Persistent scene: the ducker next to the radio, fed by the radio's speaking signal.</summary>
        public static void AddDucker(GameObject radioGo, StringBuilder log)
        {
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            if (mixer == null)
            {
                throw new InvalidOperationException($"Missing {MixerPath} (AudioMixBuilder.Build first).");
            }
            AudioMixerSnapshot normal = mixer.FindSnapshot(NormalSnapshot);
            AudioMixerSnapshot speaking = mixer.FindSnapshot(SpeakingSnapshot);
            if (normal == null || speaking == null)
            {
                throw new InvalidOperationException($"{MixerPath} has no snapshot {NormalSnapshot} or {SpeakingSnapshot} (AudioMixBuilder.Build).");
            }
            var ducker = radioGo.AddComponent<RadioMixDucker>();
            BuilderUtil.SetRef(ducker, "radioSpeaking", ChapterAssetsBuilder.Bool(ChapterAssetsBuilder.RadioSpeaking));
            BuilderUtil.SetRef(ducker, "normal", normal);
            BuilderUtil.SetRef(ducker, "speaking", speaking);
            log.AppendLine("[Mix] RadioMixDucker on FatherRadio (attack 0.2 s, release 0.6 s)");
        }

        /// <summary>
        /// Which group a source belongs to: the father's voice and the radio speaker (static, click, lines) → Voice; a
        /// music cue → Music, except the music box (a diegetic object) → SFX; sea and wind beds → Ambience; the rest → SFX.
        /// </summary>
        public static string GroupFor(string objectName, string clipName, bool onRadioSpeaker)
        {
            clipName = clipName ?? "";
            if (onRadioSpeaker || objectName == "FatherVoice" || clipName.StartsWith("VO_", StringComparison.Ordinal))
            {
                return Voice;
            }
            if (clipName.StartsWith("Music_", StringComparison.Ordinal))
            {
                return clipName == "Music_MusicBox" ? Sfx : Music;
            }
            return AmbienceClips.Contains(clipName) ? Ambience : Sfx;
        }

        /// <summary>Every AudioSource of the boat prefab and the built scenes into its group; saves what changed.</summary>
        public static void RouteAll(StringBuilder log)
        {
            var counts = new Dictionary<string, int>();
            int routed = RoutePrefab(BoatBuilder.PrefabPath, counts);
            foreach (string name in Scenes)
            {
                string path = SceneBuilder.ScenesDir + "/" + name + ".unity";
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
                {
                    continue;
                }
                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                int changed = 0;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (AudioSource source in root.GetComponentsInChildren<AudioSource>(true))
                    {
                        // Sources inside a prefab instance take their group from the prefab asset.
                        if (!PrefabUtility.IsPartOfPrefabInstance(source) && Route(source, counts))
                        {
                            changed++;
                        }
                    }
                }
                if (changed > 0)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    if (!EditorSceneManager.SaveScene(scene))
                    {
                        throw new InvalidOperationException($"Could not save {path}.");
                    }
                }
                routed += changed;
            }
            var sb = new StringBuilder();
            foreach (string g in Groups)
            {
                counts.TryGetValue(g, out int n);
                sb.Append(sb.Length > 0 ? ", " : "").Append(g).Append(' ').Append(n);
            }
            log.AppendLine($"[Mix] sources routed: {sb} ({routed} changed)");
        }

        private static int RoutePrefab(string path, Dictionary<string, int> counts)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                return 0;
            }
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                int changed = 0;
                foreach (AudioSource source in root.GetComponentsInChildren<AudioSource>(true))
                {
                    if (Route(source, counts))
                    {
                        changed++;
                    }
                }
                if (changed > 0)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                return changed;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static bool Route(AudioSource source, Dictionary<string, int> counts)
        {
            string name = GroupFor(source.gameObject.name, source.clip != null ? source.clip.name : "",
                source.GetComponentInParent<RadioSpeaker>(true) != null);
            counts.TryGetValue(name, out int n);
            counts[name] = n + 1;
            AudioMixerGroup group = Group(name);
            if (source.outputAudioMixerGroup == group)
            {
                return false;
            }
            source.outputAudioMixerGroup = group;
            EditorUtility.SetDirty(source);
            return true;
        }

        private static AudioMixerGroup FindGroup(AudioMixer mixer, string name)
        {
            AudioMixerGroup[] found = mixer.FindMatchingGroups(name);
            for (int i = 0; i < found.Length; i++)
            {
                if (found[i].name == name)
                {
                    return found[i];
                }
            }
            return null;
        }

        private static Object FindByName(Array items, string name)
        {
            foreach (object o in items)
            {
                var u = o as Object;
                if (u != null && u.name == name)
                {
                    return u;
                }
            }
            return null;
        }

        private static object Call(Type type, object target, string method, params object[] args)
        {
            try
            {
                MethodInfo m = type.GetMethod(method, Any);
                if (m == null)
                {
                    throw new InvalidOperationException($"{type.Name}.{method} not found: the mixer API changed; update AudioMixBuilder.");
                }
                return m.Invoke(target, args);
            }
            catch (Exception e) when (e is AmbiguousMatchException || e is TargetInvocationException || e is ArgumentException)
            {
                throw new InvalidOperationException($"{type.Name}.{method} failed ({(e.InnerException ?? e).Message}): the mixer API changed; update AudioMixBuilder.", e);
            }
        }

        private static object Get(Type type, object target, string property)
        {
            PropertyInfo p = type.GetProperty(property, Any);
            if (p == null)
            {
                throw new InvalidOperationException($"{type.Name}.{property} not found: the mixer API changed; update AudioMixBuilder.");
            }
            return p.GetValue(target);
        }

        private static void Set(Type type, object target, string property, object value)
        {
            PropertyInfo p = type.GetProperty(property, Any);
            if (p == null)
            {
                throw new InvalidOperationException($"{type.Name}.{property} not found: the mixer API changed; update AudioMixBuilder.");
            }
            p.SetValue(target, value);
        }
    }
}
