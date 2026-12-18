using System;
using System.Collections.Generic;
using System.IO;
using MyVrGame.Puzzle;
using MyVrGame.Story;
using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Radio.Tests
{
    /// <summary>
    /// Data/Radio/father_lines.tsv (id, step, level, variants, length, meaning, status, text_vi, text_en): shape, wording counts,
    /// hint levels per context and every line id the code asks for. Reads the file straight from the project folder.
    /// </summary>
    public sealed class FatherLinesTableTests
    {
        private sealed class Row
        {
            public string Id;
            public string Step;
            public int Level;
            public int Variants;
            public string Status;
            public string[] Wordings;
            public string[] WordingsEn;
        }

        private static readonly string[] Statuses = { "FINAL", "SHEET", "DRAFT" };
        private static readonly string[] Separator = { " | " };
        private List<Row> rows;
        private Dictionary<string, Row> byId;

        private static string TsvPath => Path.Combine(Application.dataPath, "_Game/Data/Radio/father_lines.tsv");

        [SetUp]
        public void SetUp()
        {
            string[] lines = File.ReadAllLines(TsvPath);
            Assert.AreEqual("id\tstep\tlevel\tvariants\tlength\tmeaning\tstatus\ttext_vi\ttext_en", lines[0], "header");
            rows = new List<Row>();
            byId = new Dictionary<string, Row>();
            for (int i = 1; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0)
                {
                    continue;
                }
                string[] c = lines[i].Split('\t');
                Assert.AreEqual(9, c.Length, "line " + (i + 1) + " column count");
                var row = new Row
                {
                    Id = c[0],
                    Step = c[1],
                    Level = int.Parse(c[2]),
                    Variants = int.Parse(c[3]),
                    Status = c[6],
                    Wordings = c[7].Split(Separator, StringSplitOptions.None),
                    WordingsEn = c[8].Split(Separator, StringSplitOptions.None),
                };
                rows.Add(row);
                if (!byId.ContainsKey(row.Id))
                {
                    byId.Add(row.Id, row);
                }
            }
        }

        private static IEnumerable<string> HintContexts()
        {
            for (int step = 0; step <= 8; step++)
            {
                yield return PuzzleLineIds.Step(step);
            }
            foreach (TutorialStep step in Enum.GetValues(typeof(TutorialStep)))
            {
                yield return SeaLineIds.Step(step);
            }
            yield return SeaLineIds.TurnAroundContext;
            yield return SeaLineIds.CrossingContext;
            yield return RadioIds.KeepsakeFindContext;
            yield return PuzzleLineIds.FindContext;
            yield return PuzzleLineIds.WindContext;
        }

        private static IEnumerable<string> LineIds()
        {
            foreach (SeaBeat beat in Enum.GetValues(typeof(SeaBeat)))
            {
                yield return SeaLineIds.Beat(beat);
            }
            foreach (PuzzleLine line in Enum.GetValues(typeof(PuzzleLine)))
            {
                yield return PuzzleLineIds.Line(line);
            }
            yield return PuzzleLineIds.LeftSomething;
            yield return PuzzleLineIds.Remember;
            yield return PuzzleLineIds.WindItUp;
            yield return EndingDirector.ShipLine;
            yield return EndingDirector.LastLine;
            yield return RadioIds.CheckIn;
            yield return RadioIds.Later;
            yield return RadioIds.Unclear;
            yield return RadioIds.Dizzy;
            yield return RadioIds.RepeatLeadIn;
            yield return RadioIds.Encourage;
            foreach (Intent intent in Enum.GetValues(typeof(Intent)))
            {
                if (intent != Intent.None)
                {
                    yield return RadioIds.Intent(intent);
                }
            }
        }

        [Test]
        public void Ids_AreUnique()
        {
            var seen = new HashSet<string>();
            foreach (Row row in rows)
            {
                Assert.IsTrue(seen.Add(row.Id), "duplicate id " + row.Id);
            }
        }

        [Test]
        public void Status_IsFinalSheetOrDraft()
        {
            foreach (Row row in rows)
            {
                CollectionAssert.Contains(Statuses, row.Status, row.Id);
            }
        }

        [Test]
        public void Wordings_CountMatchesVariantsAndNoneEmpty()
        {
            foreach (Row row in rows)
            {
                Assert.AreEqual(row.Variants, row.Wordings.Length, row.Id + " wording count");
                foreach (string wording in row.Wordings)
                {
                    Assert.IsFalse(string.IsNullOrWhiteSpace(wording), row.Id + " has an empty wording");
                }
            }
        }

        /// <summary>The English script (text_en, kept for the English radio input and a later English voice): one English wording per variant, plain ASCII letters only.</summary>
        [Test]
        public void EnglishWordings_CountMatchesVariants_NoneEmpty_NoVietnameseLetters()
        {
            foreach (Row row in rows)
            {
                Assert.AreEqual(row.Variants, row.WordingsEn.Length, row.Id + " English wording count");
                foreach (string wording in row.WordingsEn)
                {
                    Assert.IsFalse(string.IsNullOrWhiteSpace(wording), row.Id + " has an empty English wording");
                    foreach (char ch in wording)
                    {
                        Assert.IsTrue(ch < 128, $"{row.Id}: '{ch}' in the English wording \"{wording}\"");
                    }
                }
            }
        }

        [Test]
        public void HintContexts_UsedByCode_HaveLevelsOneToThree()
        {
            foreach (string context in HintContexts())
            {
                for (int level = 1; level <= 3; level++)
                {
                    bool found = false;
                    foreach (Row row in rows)
                    {
                        found |= row.Step == context && row.Level == level;
                    }
                    Assert.IsTrue(found, "context " + context + " has no level " + level);
                }
            }
        }

        [Test]
        public void HintRows_LevelAndStepGoTogether()
        {
            foreach (Row row in rows)
            {
                Assert.AreEqual(row.Step.Length > 0, row.Level > 0, row.Id);
                Assert.IsTrue(row.Level >= 0 && row.Level <= 3, row.Id);
            }
        }

        [Test]
        public void LevelThree_HasAtLeastTwoDistinctWordings()
        {
            foreach (Row row in rows)
            {
                if (row.Level == 3)
                {
                    Assert.GreaterOrEqual(row.Variants, 2, row.Id);
                    Assert.GreaterOrEqual(new HashSet<string>(row.Wordings).Count, 2, row.Id + " wordings must differ");
                }
            }
        }

        [Test]
        public void CheckIn_HasAtLeastThreeDistinctWordings()
        {
            Assert.IsTrue(byId.TryGetValue(RadioIds.CheckIn, out Row row), "checkin row");
            Assert.GreaterOrEqual(new HashSet<string>(row.Wordings).Count, 3);
        }

        [Test]
        public void LineIds_ReferencedByCode_Exist()
        {
            foreach (string id in LineIds())
            {
                Assert.IsTrue(byId.ContainsKey(id), "missing line id " + id);
            }
        }

        [Test]
        public void RowGrip_NoLongerExists()
        {
            foreach (Row row in rows)
            {
                Assert.IsFalse(row.Id.StartsWith("hint.row.grip", StringComparison.Ordinal), row.Id);
                Assert.AreNotEqual("row.grip", row.Step, row.Id);
            }
            foreach (string context in HintContexts())
            {
                Assert.AreNotEqual("row.grip", context);
            }
        }

        [Test]
        public void IntroAndMemoryLines_Exist()
        {
            foreach (string id in new[] { "intro.1", "intro.2", "intro.3", "memory.narration" })
            {
                Assert.IsTrue(byId.TryGetValue(id, out Row row), id);
                Assert.AreEqual(0, row.Level, id);
                Assert.AreEqual(1, row.Variants, id);
            }
            Assert.AreEqual("FINAL", byId["memory.narration"].Status);
        }

        [Test]
        public void VoiceFileName_DotsBecomeUnderscores_VariantsCountFromOne()
        {
            Assert.AreEqual("VO_Father_intro_1_1", FatherVoiceFiles.Name("intro.1", 0));
            Assert.AreEqual("VO_Father_hint_row_straight_3_2", FatherVoiceFiles.Name("hint.row.straight.3", 1));
        }

        [Test]
        public void VoiceFileNames_AreUniqueAcrossTheTable()
        {
            var seen = new HashSet<string>();
            foreach (Row row in rows)
            {
                for (int v = 0; v < row.Variants; v++)
                {
                    Assert.IsTrue(seen.Add(FatherVoiceFiles.Name(row.Id, v)), $"{row.Id} variant {v + 1}: file name already used");
                }
            }
        }

        /// <summary>Every wording has its recording on disk (tools/audio/make_father_voice.py), not the placeholder tone.</summary>
        [Test]
        public void EveryWording_HasItsRecording()
        {
            string folder = Path.Combine(Application.dataPath, "_Game", FatherVoiceFiles.Folder);
            var missing = new List<string>();
            foreach (Row row in rows)
            {
                for (int v = 0; v < row.Variants; v++)
                {
                    string name = FatherVoiceFiles.Name(row.Id, v) + ".wav";
                    if (!File.Exists(Path.Combine(folder, name)))
                    {
                        missing.Add(name);
                    }
                }
            }
            Assert.IsEmpty(missing, $"{missing.Count} recordings missing in {folder}: run python3 -I tools/audio/make_father_voice.py");
        }

        /// <summary>The built line table plays the recordings: each clip is the file named after its line and variant.</summary>
        [Test]
        public void LineTable_ClipsAreTheRecordings()
        {
            var table = UnityEditor.AssetDatabase.LoadAssetAtPath<RadioLineTable>("Assets/_Game/Data/Radio/FatherLines.asset");
            Assert.IsNotNull(table, "FatherLines.asset");
            Assert.AreEqual(rows.Count, table.Count, "lines in the asset");
            for (int i = 0; i < table.Count; i++)
            {
                RadioLineEntry entry = table.Entry(i);
                for (int v = 0; v < entry.clips.Length; v++)
                {
                    Assert.IsNotNull(entry.clips[v], $"{entry.id} variant {v + 1}: no clip");
                    Assert.AreEqual(FatherVoiceFiles.Name(entry.id, v), entry.clips[v].name, $"{entry.id} variant {v + 1}");
                }
            }
        }

        // 02-gameplay.md §3 (goal A4): "follow the bell" repeats at most 3 times, a different wording each time.
        [Test]
        public void FollowBell_HasADistinctWordingForEachRepeat()
        {
            Assert.IsTrue(byId.TryGetValue(SeaLineIds.Beat(SeaBeat.FollowTheBell), out Row row));
            int times = SeaRules.Default.FollowBellMaxTimes;
            Assert.GreaterOrEqual(new HashSet<string>(row.WordingsEn).Count, times);
            var picker = new LinePicker(1);
            var seen = new HashSet<int>();
            for (int i = 0; i < times; i++)
            {
                Assert.IsTrue(seen.Add(picker.Next(0, row.Variants)), $"repeat {i + 1} reuses a wording");
            }
        }

        // 02-gameplay.md §2 (goal A3, B6): rowing but not moving, and going round in circles.
        [TestCase("row.stuck")]
        [TestCase("row.circle")]
        public void RowingTroubleLines_TwoDistinctDraftWordings(string id)
        {
            Assert.IsTrue(byId.TryGetValue(id, out Row row), id);
            Assert.GreaterOrEqual(new HashSet<string>(row.WordingsEn).Count, 2, id);
            Assert.AreEqual("", row.Step, "said by the tutorial, not a hint");
        }

        /// <summary>The cut-scene lines are VoiceStudio recordings (profile C, user 2026-12-13), not the placeholder tones.</summary>
        [TestCase("VO_Intro_01")]
        [TestCase("VO_Intro_02")]
        [TestCase("VO_Intro_03")]
        [TestCase("VO_Memory_01")]
        public void CutSceneLine_HasItsRecording(string name)
        {
            string path = Path.Combine(Application.dataPath, "_Game", FatherVoiceFiles.Folder, name + ".wav");
            Assert.IsTrue(File.Exists(path), $"{path} missing: run python3 -I tools/audio/make_father_voice.py");
        }
    }
}
