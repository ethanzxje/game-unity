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
    /// Data/Radio/father_lines.tsv (id, step, level, variants, length, meaning, status, text_vi): shape, wording counts,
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
            Assert.AreEqual("id\tstep\tlevel\tvariants\tlength\tmeaning\tstatus\ttext_vi", lines[0], "header");
            rows = new List<Row>();
            byId = new Dictionary<string, Row>();
            for (int i = 1; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0)
                {
                    continue;
                }
                string[] c = lines[i].Split('\t');
                Assert.AreEqual(8, c.Length, "line " + (i + 1) + " column count");
                var row = new Row
                {
                    Id = c[0],
                    Step = c[1],
                    Level = int.Parse(c[2]),
                    Variants = int.Parse(c[3]),
                    Status = c[6],
                    Wordings = c[7].Split(Separator, StringSplitOptions.None),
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
    }
}
