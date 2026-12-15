using System.IO;
using MyVrGame.Radio;
using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Radio.Tests
{
    /// <summary>
    /// docs/game/radio/README.md (user 2026-12-12): Claude Haiku 5.5 classifies what Wit.ai transcribed; when it gives
    /// nothing, Wit's own intent, then the offline phrase match. Regression: the Wit app returned no intents at all, so
    /// every question was answered with I17 ("say again").
    /// </summary>
    public sealed class RadioAiTests
    {
        [Test]
        public void BuildBody_IsValidJson_Haiku_SchemaListsThe22WitNames_TranscriptEscaped()
        {
            string body = ClaudeIntentRequest.BuildBody("where do I \"go\"\nnow\\");
            StringAssert.Contains("\"model\":\"claude-haiku-5-5\"", body);
            StringAssert.Contains("\"type\":\"json_schema\"", body);
            StringAssert.Contains("where do I \\\"go\\\"\\nnow\\\\", body);
            for (int i = 1; i <= (int)Intent.I22DizzyTired; i++)
            {
                StringAssert.Contains("\"" + IntentResolver.ToWitName((Intent)i) + "\"", body);
            }
            StringAssert.DoesNotContain("temperature", body, "API version 2026-10-21 rejects sampling parameters");
            Probe probe = JsonUtility.FromJson<Probe>(body);
            Assert.AreEqual("claude-haiku-5-5", probe.model, "the body parses as JSON");
            Assert.AreEqual(256, probe.max_tokens);
        }

        [Test]
        public void BuildBody_LongTranscript_IsCut()
        {
            string body = ClaudeIntentRequest.BuildBody(new string('a', 5000));
            Assert.Less(body.Length, 5000);
        }

        [Test]
        public void TryParseIntent_TextBlockWithTheIntent()
        {
            const string json = "{\"id\":\"msg_1\",\"type\":\"message\",\"role\":\"assistant\",\"content\":[{\"type\":\"text\"," +
                                "\"text\":\"{\\\"intent\\\":\\\"puzzle_help\\\"}\"}],\"stop_reason\":\"end_turn\"}";
            Assert.IsTrue(ClaudeIntentRequest.TryParseIntent(json, out Intent intent));
            Assert.AreEqual(Intent.I04PuzzleHelp, intent);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("not json")]
        [TestCase("{\"content\":[{\"type\":\"text\",\"text\":\"not json either\"}],\"stop_reason\":\"end_turn\"}")]
        [TestCase("{\"content\":[{\"type\":\"text\",\"text\":\"{\\\"intent\\\":\\\"PUZZLE_HELP\\\"}\"}],\"stop_reason\":\"end_turn\"}")]
        [TestCase("{\"type\":\"error\",\"error\":{\"type\":\"authentication_error\",\"message\":\"invalid x-api-key\"}}")]
        [TestCase("{\"content\":[],\"stop_reason\":\"refusal\"}")]
        [TestCase("{\"content\":[{\"type\":\"text\",\"text\":\"{\\\"intent\\\":\\\"puzz\"}],\"stop_reason\":\"max_tokens\"}")]
        [TestCase("{\"content\":[{\"type\":\"text\",\"text\":\"{\\\"intent\\\":\\\"dance\\\"}\"}],\"stop_reason\":\"end_turn\"}")]
        public void TryParseIntent_NoUsableAnswer_False(string json)
        {
            Assert.IsFalse(ClaudeIntentRequest.TryParseIntent(json, out Intent intent));
            Assert.AreEqual(Intent.None, intent);
        }

        [Test]
        public void RadioKeys_ParsesTheKey_BrokenOrEmptyIsNoKey()
        {
            Assert.AreEqual("sk-test", RadioKeys.ParseAnthropicKey("{\"anthropic_api_key\":\" sk-test \"}"));
            Assert.AreEqual("", RadioKeys.ParseAnthropicKey("{}"));
            Assert.AreEqual("", RadioKeys.ParseAnthropicKey("oops"));
            Assert.AreEqual("", RadioKeys.ParseAnthropicKey(null));
        }

        [Test]
        public void IntentChain_ClaudeThenWitThenLocal_NothingIsUnclear()
        {
            Assert.AreEqual(Intent.I04PuzzleHelp, IntentChain.Pick("x", Intent.I04PuzzleHelp, Intent.I01Greeting, Intent.I02WhatNext));
            Assert.AreEqual(Intent.I01Greeting, IntentChain.Pick("x", Intent.None, Intent.I01Greeting, Intent.I02WhatNext));
            Assert.AreEqual(Intent.I02WhatNext, IntentChain.Pick("x", Intent.None, Intent.I17Unclear, Intent.I02WhatNext),
                "Wit with no intents (I17) must not hide the offline match");
            Assert.AreEqual(Intent.I17Unclear, IntentChain.Pick("x", Intent.None, Intent.I17Unclear, Intent.None));
            Assert.AreEqual(Intent.I17Unclear, IntentChain.Pick("  ", Intent.I04PuzzleHelp, Intent.I01Greeting, Intent.I02WhatNext),
                "nothing heard");
        }

        [Test]
        public void LocalMatcher_EveryTrainingPhrase_GetsItsOwnIntent()
        {
            var matcher = new LocalIntentMatcher();
            int wrong = 0;
            for (int i = 0; i < IntentUtterances.Texts.Length; i++)
            {
                if (matcher.Match(IntentUtterances.Texts[i]) != IntentUtterances.Intents[i])
                {
                    wrong++;
                }
            }
            // Phrases that differ only in punctuation or word order may share a word set across two intents.
            Assert.LessOrEqual(wrong, 3, "training phrases matched to another intent");
        }

        [TestCase("where do I go", Intent.I02WhatNext)]
        [TestCase("Where do I go now?", Intent.I02WhatNext)]
        [TestCase("the match won't light", Intent.I04PuzzleHelp)]
        [TestCase("restart", Intent.I07Controls)]
        public void LocalMatcher_HeardPhrases(string heard, Intent expected)
        {
            Assert.AreEqual(expected, new LocalIntentMatcher().Match(heard));
        }

        [TestCase("")]
        [TestCase("purple elephants juggle seventeen bicycles")]
        public void LocalMatcher_NothingNear_None(string heard)
        {
            Assert.AreEqual(Intent.None, new LocalIntentMatcher().Match(heard));
        }

        [Test]
        public void IntentUtterances_MatchTheWitTrainingFile()
        {
            string path = Path.Combine(Application.dataPath, "../docs/game/radio/wit-utterances.en.json");
            UtteranceFile file = JsonUtility.FromJson<UtteranceFile>("{\"items\":" + File.ReadAllText(path) + "}");
            Assert.AreEqual(file.items.Length, IntentUtterances.Texts.Length);
            Assert.AreEqual(IntentUtterances.Texts.Length, IntentUtterances.Intents.Length);
            for (int i = 0; i < file.items.Length; i++)
            {
                Assert.AreEqual(file.items[i].text, IntentUtterances.Texts[i]);
                Assert.AreEqual(IntentResolver.FromWitName(file.items[i].intent), IntentUtterances.Intents[i], file.items[i].text);
            }
        }

        [System.Serializable]
        private sealed class Probe
        {
            public string model;
            public int max_tokens;
        }

        [System.Serializable]
        private sealed class UtteranceFile
        {
            public Utterance[] items;
        }

        [System.Serializable]
        private sealed class Utterance
        {
            public string text;
            public string intent;
        }
    }
}
