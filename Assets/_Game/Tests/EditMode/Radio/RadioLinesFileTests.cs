using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Radio.Tests
{
    /// <summary>
    /// The shipped English line file covers every pool the radio can ask for and follows the sheet's rules (O5: max
    /// 2 sentences / about 8 s, never says "AI"; O6: level 3 needs at least 2 wordings; check-ins 3 takes; I17 3 takes).
    /// </summary>
    public sealed class RadioLinesFileTests
    {
        /// <summary>About 8 s at the father's slow pace (~2.5 words/s, O5 voice row).</summary>
        private const int MaxReplyWords = 24;

        private static RadioLineBook book;

        [OneTimeSetUp]
        public void Load()
        {
            string path = Path.Combine(Application.dataPath, "_Game/Data/Radio/RadioLines.en.txt");
            book = RadioLineBook.Parse(File.ReadAllText(path));
        }

        [Test]
        public void File_ParsesWithoutErrors()
        {
            Assert.IsEmpty(book.Errors, string.Join("\n", book.Errors));
        }

        [Test]
        public void File_HasEveryHintLevelOfEveryStepWithHints()
        {
            var missing = new List<string>();
            for (var step = RadioStep.None; step <= RadioStep.Ending; step++)
            {
                if (!RadioSteps.HasHints(step)) continue;
                for (int level = RadioSteps.FirstHintLevel(step); level <= RadioBrain.MaxHintLevel; level++)
                {
                    string pool = RadioSteps.HintPool(step, level);
                    int need = level == RadioBrain.MaxHintLevel ? 2 : 1;
                    if (book.Count(pool) < need) missing.Add(pool + " (needs " + need + ")");
                }
            }
            Assert.IsEmpty(missing, string.Join("\n", missing));
        }

        [Test]
        public void File_HasTheWhatNextLineOfEveryStep()
        {
            var missing = new List<string>();
            for (var step = RadioStep.None; step <= RadioStep.Ending; step++)
            {
                string pool = RadioSteps.WhatNextPool(step);
                if (pool != null && book.Count(pool) < 2) missing.Add(pool);
            }
            Assert.IsEmpty(missing, string.Join("\n", missing));
        }

        [TestCase("I01", 2)] [TestCase("I03.Straight", 2)] [TestCase("I03.Turn", 2)] [TestCase("I03.TurnAround", 2)]
        [TestCase("I03.Stuck", 2)] [TestCase("I04.Dropped", 2)] [TestCase("I05.Hint", 2)] [TestCase("I05.Skip", 2)]
        [TestCase("I05.DoForMe", 2)] [TestCase("I06.Correct", 2)] [TestCase("I06.NotYet", 2)] [TestCase("I07", 2)]
        [TestCase("I08", 2)] [TestCase("I09", 2)] [TestCase("I10", 2)] [TestCase("I11", 2)] [TestCase("I12.Memories", 2)]
        [TestCase("I12.Father", 2)] [TestCase("I13", 2)] [TestCase("I14", 2)] [TestCase("I15", 2)] [TestCase("I16", 2)]
        [TestCase("I17", 3)] [TestCase("I18", 2)] [TestCase("I19", 2)] [TestCase("I20.Sad", 2)] [TestCase("I20.Happy", 2)]
        [TestCase("I21", 2)] [TestCase("I22", 2)] [TestCase("CHECKIN", 3)] [TestCase("HINT.LensNoFlame", 1)]
        public void File_HasPool(string pool, int minTakes)
        {
            Assert.GreaterOrEqual(book.Count(pool), minTakes, pool);
        }

        [Test]
        public void File_RepliesAreShort()
        {
            var tooLong = new List<string>();
            foreach (KeyValuePair<string, string> take in book.Texts)
            {
                // Scene lines are timed by the scene, not by the 8 s reply rule.
                if (take.Key.StartsWith("SCENE.")) continue;
                int words = take.Value.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries).Length;
                if (words > MaxReplyWords) tooLong.Add(take.Key + " (" + words + " words)");
            }
            Assert.IsEmpty(tooLong, string.Join("\n", tooLong));
        }

        [Test]
        public void File_FatherNeverSaysAI()
        {
            var bad = new List<string>();
            foreach (KeyValuePair<string, string> take in book.Texts)
            {
                if (Regex.IsMatch(take.Value, @"\bAI\b|artificial|robot|computer|game", RegexOptions.IgnoreCase)) bad.Add(take.Key);
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }
    }
}
