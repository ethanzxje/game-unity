using System.Collections.Generic;
using System.IO;
using System.Text;
using MyVrGame.Core.Events;
using MyVrGame.Puzzle;
using MyVrGame.Radio;
using UnityEditor;
using UnityEngine;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>
    /// Shared Chapter 1 data: event channels, <see cref="PuzzleTuning"/>, the radio speaker anchor, import settings of the
    /// placeholder audio (tools/audio/make_placeholders.py) and the father's line table (Data/Radio/father_lines.tsv →
    /// FatherLines.asset). Idempotent; called by <see cref="SceneBuilder.BuildAll"/> before the chapter scenes.
    /// </summary>
    public static class ChapterAssetsBuilder
    {
        public const string AudioDir = SceneBuilder.CodeRoot + "/Audio/Placeholder/Chapter1";
        /// <summary>The father's recorded lines (tools/audio/make_father_voice.py; 05-audio.md, Voice production).</summary>
        public const string VoiceDir = SceneBuilder.CodeRoot + "/" + FatherVoiceFiles.Folder;
        public const string RadioDir = SceneBuilder.CodeRoot + "/Data/Radio";
        public const string LinesTsv = RadioDir + "/father_lines.tsv";
        public const string LinesAsset = RadioDir + "/FatherLines.asset";
        /// <summary>father_lines.tsv: id, step, level, variants, length, meaning, status, text_vi, text_en (the recorded words).</summary>
        private const int LineColumns = 9;
        private static readonly string[] TextSeparator = { " | " };
        public const string PuzzleTuningPath = SceneBuilder.CodeRoot + "/Data/Tuning/PuzzleTuning.asset";
        public const string SpeakerAnchorPath = RigBuilder.AnchorsDir + "/RadioSpeakerAnchor.asset";

        /// <summary>The radio's microphone bridge (Wit.ai, persistent scene) registers here.</summary>
        public const string VoiceAnchorPath = RigBuilder.AnchorsDir + "/VoiceInputAnchor.asset";

        public const string IntroFinished = "IntroFinished";
        public const string TutorialFinished = "TutorialFinished";
        public const string BoatDocked = "BoatDocked";
        public const string LightIsLit = "LightIsLit";
        public const string LightSequenceFinished = "LightSequenceFinished";
        public const string KeepsakeSeen = "KeepsakeSeen";
        public const string KeepsakeOpened = "KeepsakeOpened";
        public const string MemoryFinished = "MemoryFinished";
        public const string EndingFinished = "EndingFinished";
        public const string CreditsFinished = "CreditsFinished";
        public const string StartRequested = "StartRequested";
        public const string NewJourneyRequested = "NewJourneyRequested";
        public const string RestartCheckpointRequested = "RestartCheckpointRequested";
        public const string RadioFadeRequested = "RadioFadeRequested";
        public const string ChapterStateChanged = "ChapterStateChanged";
        public const string ChapterStateApplied = "ChapterStateApplied";
        public const string PuzzleStepChanged = "PuzzleStepChanged";
        public const string RadioLineRequested = "RadioLineRequested";
        public const string HintContextChanged = "HintContextChanged";
        /// <summary>A stroke that moved the boat (SeaJourneyDirector → FatherRadio: idle check-ins wait).</summary>
        public const string HintProgress = "HintProgress";
        /// <summary>A step ashore / back in is offered (ShoreController → FatherRadio: A belongs to the step).</summary>
        public const string StepOffered = "StepOffered";
        /// <summary>The father is speaking (FatherRadio → RadioMixDucker: music and ambience duck).</summary>
        public const string RadioSpeaking = "RadioSpeaking";

        private static readonly string[] VoidChannels =
        {
            IntroFinished, TutorialFinished, BoatDocked, LightIsLit, LightSequenceFinished, KeepsakeSeen, KeepsakeOpened,
            MemoryFinished, EndingFinished, RadioFadeRequested, HintProgress, CreditsFinished, StartRequested, NewJourneyRequested,
            RestartCheckpointRequested,
        };

        /// <summary>Music and long loops stream compressed; short effects and lines decompress on load.</summary>
        private static readonly HashSet<string> Long = new HashSet<string>
        {
            "Music_Intro", "Music_LightOn", "Music_MusicBox", "Music_Ending", "Music_Rowing", "SFX_WavesLoop", "SFX_NightSea",
            "SFX_IntroAmbience", "SFX_RadioStaticLoop", "VO_Memory_01",
        };

        public static void Build(StringBuilder log)
        {
            foreach (string name in VoidChannels)
            {
                BuilderUtil.LoadOrCreate<VoidEventChannel>(Channel(name));
            }
            BuilderUtil.LoadOrCreate<IntEventChannel>(Channel(ChapterStateChanged));
            BuilderUtil.LoadOrCreate<IntEventChannel>(Channel(ChapterStateApplied));
            BuilderUtil.LoadOrCreate<IntEventChannel>(Channel(PuzzleStepChanged));
            BuilderUtil.LoadOrCreate<StringEventChannel>(Channel(RadioLineRequested));
            BuilderUtil.LoadOrCreate<StringEventChannel>(Channel(HintContextChanged));
            BuilderUtil.LoadOrCreate<BoolEventChannel>(Channel(StepOffered));
            BuilderUtil.LoadOrCreate<BoolEventChannel>(Channel(RadioSpeaking));
            BuilderUtil.LoadOrCreate<RadioSpeakerAnchor>(SpeakerAnchorPath);
            BuilderUtil.LoadOrCreate<VoiceInputAnchor>(VoiceAnchorPath);
            // Values are the class defaults (02-gameplay.md §5–6); a tuned asset is kept as it is until the defaults'
            // version changes (PuzzleTuning.CurrentVersion), then it is reset so the new numbers reach the scenes.
            var tuning = BuilderUtil.LoadOrCreate<PuzzleTuning>(PuzzleTuningPath);
            if (tuning.Version != PuzzleTuning.CurrentVersion)
            {
                var fresh = ScriptableObject.CreateInstance<PuzzleTuning>();
                EditorUtility.CopySerialized(fresh, tuning);
                Object.DestroyImmediate(fresh);
                tuning.MarkCurrentVersion();
                EditorUtility.SetDirty(tuning);
                log.AppendLine($"[Chapter1] PuzzleTuning reset to the defaults of version {PuzzleTuning.CurrentVersion}");
            }
            int clips = ImportAudio();
            int voiceClips = ImportVoice();
            int lines = BuildLines(out int recorded, out int placeholders);
            AssetDatabase.SaveAssets();
            log.AppendLine($"[Chapter1] channels {VoidChannels.Length + 7}, PuzzleTuning, RadioSpeakerAnchor, {clips} placeholder clips, {voiceClips} voice clips, {lines} father lines ({recorded} recordings, {placeholders} placeholder tones)");
            if (placeholders > 0)
            {
                log.AppendLine($"[Chapter1] WARNING {placeholders} father recordings missing in {VoiceDir}: run python3 -I tools/audio/make_father_voice.py");
            }
        }

        public static string Channel(string name) => SceneBuilder.EventsDir + "/" + name + ".asset";

        public static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                throw new System.InvalidOperationException($"Missing {path} (ChapterAssetsBuilder.Build first).");
            }
            return asset;
        }

        public static VoidEventChannel Void(string name) => Load<VoidEventChannel>(Channel(name));
        public static IntEventChannel Int(string name) => Load<IntEventChannel>(Channel(name));
        public static StringEventChannel Str(string name) => Load<StringEventChannel>(Channel(name));
        public static BoolEventChannel Bool(string name) => Load<BoolEventChannel>(Channel(name));

        /// <summary>A placeholder clip by file name (no extension).</summary>
        public static AudioClip Clip(string name) => Load<AudioClip>(AudioDir + "/" + name + ".wav");

        /// <summary>
        /// A cut-scene line (VO_Intro_01–03, VO_Memory_01): the VoiceStudio recording in <see cref="VoiceDir"/>
        /// (tools/audio/make_father_voice.py, profile C, user 2026-12-13) or the placeholder tone while it is missing.
        /// </summary>
        public static AudioClip CutSceneVoice(string name)
        {
            var recorded = AssetDatabase.LoadAssetAtPath<AudioClip>(VoiceDir + "/" + name + ".wav");
            return recorded != null ? recorded : Clip(name);
        }

        private static int ImportAudio()
        {
            if (!AssetDatabase.IsValidFolder(AudioDir))
            {
                throw new System.InvalidOperationException($"{AudioDir} missing: run python3 -I tools/audio/make_placeholders.py");
            }
            int count = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { AudioDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (AudioImporter)AssetImporter.GetAtPath(path);
                bool isLong = Long.Contains(Path.GetFileNameWithoutExtension(path));
                AudioImporterSampleSettings s = importer.defaultSampleSettings;
                AudioClipLoadType load = isLong ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
                AudioCompressionFormat format = isLong ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
                if (s.loadType != load || s.compressionFormat != format || !importer.forceToMono || importer.loadInBackground != isLong)
                {
                    s.loadType = load;
                    s.compressionFormat = format;
                    s.quality = 0.6f;
                    importer.defaultSampleSettings = s;
                    importer.forceToMono = true;
                    importer.loadInBackground = isLong;
                    importer.SaveAndReimport();
                }
                count++;
            }
            return count;
        }

        /// <summary>
        /// Import settings of the father's recordings: mono, Vorbis kept compressed in memory (140 clips of 2–15 s are
        /// all referenced by the line table of the persistent scene; decompressed they would hold ~30 MB), loaded in
        /// the background. One line plays at a time, so decoding costs one voice.
        /// </summary>
        private static int ImportVoice()
        {
            if (!AssetDatabase.IsValidFolder(VoiceDir))
            {
                return 0;
            }
            int count = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { VoiceDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (AudioImporter)AssetImporter.GetAtPath(path);
                AudioImporterSampleSettings s = importer.defaultSampleSettings;
                if (s.loadType != AudioClipLoadType.CompressedInMemory || s.compressionFormat != AudioCompressionFormat.Vorbis ||
                    !importer.forceToMono || !importer.loadInBackground)
                {
                    s.loadType = AudioClipLoadType.CompressedInMemory;
                    s.compressionFormat = AudioCompressionFormat.Vorbis;
                    s.quality = 0.6f;
                    importer.defaultSampleSettings = s;
                    importer.forceToMono = true;
                    importer.loadInBackground = true;
                    importer.SaveAndReimport();
                }
                count++;
            }
            return count;
        }

        private static int BuildLines(out int recorded, out int placeholders)
        {
            recorded = 0;
            placeholders = 0;
            string[] rows = File.ReadAllLines(LinesTsv);
            var entries = new List<RadioLineEntry>();
            AudioClip shortClip = Clip("VO_Placeholder_Short");
            AudioClip mediumClip = Clip("VO_Placeholder_Medium");
            AudioClip longClip = Clip("VO_Placeholder_Long");
            for (int i = 1; i < rows.Length; i++)
            {
                if (rows[i].Trim().Length == 0)
                {
                    continue;
                }
                string[] c = rows[i].Split('\t');
                if (c.Length != LineColumns)
                {
                    throw new System.InvalidOperationException($"{LinesTsv}:{i + 1}: expected {LineColumns} tab-separated columns, found {c.Length}.");
                }
                int variants = Mathf.Max(1, int.Parse(c[3]));
                string[] wordings = c[7].Split(TextSeparator, System.StringSplitOptions.None);
                if (wordings.Length != variants)
                {
                    throw new System.InvalidOperationException($"{LinesTsv}:{i + 1}: '{c[0]}' has {variants} variants but {wordings.Length} wordings in text_vi (separator \" | \").");
                }
                string[] wordingsEn = c[8].Split(TextSeparator, System.StringSplitOptions.None);
                if (wordingsEn.Length != variants)
                {
                    throw new System.InvalidOperationException($"{LinesTsv}:{i + 1}: '{c[0]}' has {variants} variants but {wordingsEn.Length} wordings in text_en (separator \" | \").");
                }
                AudioClip clip = c[4] == "short" ? shortClip : c[4] == "long" ? longClip : mediumClip;
                var clipsArr = new AudioClip[variants];
                for (int v = 0; v < variants; v++)
                {
                    // The recording of this wording, or the placeholder tone of its length while it is not recorded.
                    AudioClip voice = AssetDatabase.LoadAssetAtPath<AudioClip>(VoiceDir + "/" + FatherVoiceFiles.Name(c[0], v) + ".wav");
                    clipsArr[v] = voice != null ? voice : clip;
                    if (voice != null)
                    {
                        recorded++;
                    }
                    else
                    {
                        placeholders++;
                    }
                }
                entries.Add(new RadioLineEntry { id = c[0], step = c[1], level = int.Parse(c[2]), clips = clipsArr, meaning = c[5], status = c[6], text = wordings, textEn = wordingsEn });
            }
            RadioLineTable table = BuilderUtil.LoadOrCreate<RadioLineTable>(LinesAsset);
            table.Configure(entries.ToArray(), Clip("SFX_RadioStatic"), Clip("SFX_RadioClick"));
            EditorUtility.SetDirty(table);
            return entries.Count;
        }

        /// <summary>A 3D (or 2D) AudioSource child, not playing on awake unless <paramref name="loop"/> and asked.</summary>
        public static AudioSource Source(Transform parent, string name, AudioClip clip, bool spatial, bool loop = false,
            bool playOnAwake = false, float minDistance = 1f, float maxDistance = 30f, float volume = 1f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var a = go.AddComponent<AudioSource>();
            a.clip = clip;
            a.loop = loop;
            a.playOnAwake = playOnAwake;
            a.spatialBlend = spatial ? 1f : 0f;
            a.rolloffMode = AudioRolloffMode.Logarithmic;
            a.minDistance = minDistance;
            a.maxDistance = maxDistance;
            a.volume = volume;
            a.dopplerLevel = 0f;
            return a;
        }
    }
}
