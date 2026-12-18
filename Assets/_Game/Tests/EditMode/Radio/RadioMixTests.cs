using System.IO;
using MyVrGame.EditorTools.Builders;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace MyVrGame.Radio.Tests
{
    /// <summary>
    /// Listening feel of the radio (goal 2026-12-13, 05-audio.md Mix): static ≤ 0.35 s before a line, one line at a
    /// time, music and ambience −6 dB under the father's voice through the GameMix snapshots, every source in a group.
    /// </summary>
    public sealed class RadioMixTests
    {
        /// <summary>Compressed import pads the clip to a whole block (measured 1.2 ms of silence); FatherRadio waits for it.</summary>
        private const float ImportPadding = 0.002f;

        [Test]
        public void StaticBurst_ClipAndSetting_AtMostPointThreeFiveSeconds()
        {
            Assert.LessOrEqual(FatherRadio.MaxStaticSeconds, 0.35f);
            string path = Path.Combine(Application.dataPath, "_Game/Audio/Placeholder/Chapter1/SFX_RadioStatic.wav");
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/Placeholder/Chapter1/SFX_RadioStatic.wav");
            Assert.IsNotNull(clip, path);
            Assert.LessOrEqual(clip.length, 0.35f + ImportPadding, "the burst is a one-shot: a longer clip would run under the voice");
        }

        [Test]
        public void LineTable_StaticIsTheShortBurst()
        {
            var table = AssetDatabase.LoadAssetAtPath<RadioLineTable>(ChapterAssetsBuilder.LinesAsset);
            Assert.IsNotNull(table);
            Assert.IsNotNull(table.StaticBurst);
            Assert.IsNotNull(table.Click);
            Assert.LessOrEqual(table.StaticBurst.length, 0.35f + ImportPadding);
        }

        [TestCase("RowingMusic", "Music_Rowing", false, AudioMixBuilder.Music)]
        [TestCase("LightMusic", "Music_LightOn", false, AudioMixBuilder.Music)]
        [TestCase("MusicBoxTune", "Music_MusicBox", false, AudioMixBuilder.Sfx)]
        [TestCase("Waves", "SFX_WavesLoop", false, AudioMixBuilder.Ambience)]
        [TestCase("Wind", "SFX_WindLoop", false, AudioMixBuilder.Ambience)]
        [TestCase("Ambience", "SFX_NightSea", false, AudioMixBuilder.Ambience)]
        [TestCase("Bell", "SFX_Bell", false, AudioMixBuilder.Sfx)]
        [TestCase("OarOneShots", "", false, AudioMixBuilder.Sfx)]
        [TestCase("RadioSpeaker", "", true, AudioMixBuilder.Voice)]
        [TestCase("FatherVoice", "", false, AudioMixBuilder.Voice)]
        public void GroupFor_SourceGoesToItsBus(string objectName, string clip, bool onRadio, string expected)
        {
            Assert.AreEqual(expected, AudioMixBuilder.GroupFor(objectName, clip, onRadio));
        }

        [Test]
        public void GameMix_FourGroupsUnderMaster_TwoSnapshots()
        {
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(AudioMixBuilder.MixerPath);
            Assert.IsNotNull(mixer, AudioMixBuilder.MixerPath);
            foreach (string g in new[] { AudioMixBuilder.Music, AudioMixBuilder.Ambience, AudioMixBuilder.Sfx, AudioMixBuilder.Voice })
            {
                Assert.IsNotNull(AudioMixBuilder.Group(g), g);
            }
            Assert.IsNotNull(mixer.FindSnapshot(AudioMixBuilder.NormalSnapshot));
            Assert.IsNotNull(mixer.FindSnapshot(AudioMixBuilder.SpeakingSnapshot));
        }

        [TestCase(AudioMixBuilder.Music, -6f)]
        [TestCase(AudioMixBuilder.Ambience, -6f)]
        [TestCase(AudioMixBuilder.Sfx, 0f)]
        [TestCase(AudioMixBuilder.Voice, 0f)]
        public void FatherSpeaking_DucksMusicAndAmbienceSixDecibels(string group, float expectedDb)
        {
            Assert.AreEqual(0f, AudioMixBuilder.VolumeDb(group, AudioMixBuilder.NormalSnapshot), 0.01f);
            Assert.AreEqual(expectedDb, AudioMixBuilder.VolumeDb(group, AudioMixBuilder.SpeakingSnapshot), 0.01f);
        }

        [Test]
        public void BoatPrefab_EverySourceInAGroup()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BoatBuilder.PrefabPath);
            Assert.IsNotNull(prefab);
            foreach (AudioSource a in prefab.GetComponentsInChildren<AudioSource>(true))
            {
                Assert.IsNotNull(a.outputAudioMixerGroup, a.name);
            }
        }
    }
}
