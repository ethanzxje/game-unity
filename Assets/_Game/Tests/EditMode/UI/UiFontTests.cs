using System.IO;
using System.Text;
using MyVrGame.EditorTools.Builders;
using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.UI.Tests
{
    /// <summary>Use the Vietnamese script as a coverage sample for the existing static UI font.</summary>
    public sealed class UiFontTests
    {
        [Test]
        public void FontCharacters_CoverEveryLetterOfTheVietnameseLines()
        {
            string[] rows = File.ReadAllLines(Path.Combine(Application.dataPath, "_Game/Data/Radio/father_lines.tsv"), Encoding.UTF8);
            var missing = new StringBuilder();
            for (int i = 1; i < rows.Length; i++)
            {
                string[] c = rows[i].Split('\t');
                if (c.Length < 8)
                {
                    continue;
                }
                foreach (char ch in c[7])
                {
                    if (MenuBuilder.FontCharacters.IndexOf(ch) < 0 && missing.ToString().IndexOf(ch) < 0)
                    {
                        missing.Append(ch);
                    }
                }
            }
            Assert.AreEqual("", missing.ToString(), "letters of text_vi that the UI font would not hold");
        }

        [Test]
        public void FontCharacters_HaveTheWholeVietnameseAlphabet()
        {
            // breve, circumflex, d stroke and horn letters in both cases, then letters with stacked marks.
            const string sample = "\u0103\u00E2\u0111\u00EA\u00F4\u01A1\u01B0\u0102\u00C2\u0110\u00CA\u00D4\u01A0\u01AF\u1EA1\u1EA7\u1EA9\u1EEF\u1EF1\u1EF9\u1EF4\u1EB6\u1EC6";
            foreach (char ch in sample)
            {
                Assert.GreaterOrEqual(MenuBuilder.FontCharacters.IndexOf(ch), 0, "'" + ch + "' not in the UI font");
            }
        }

        [Test]
        public void SavedUiFont_IsStatic_AndHoldsEveryCharacter()
        {
            Assert.AreEqual("", MenuBuilder.UiFontProblems());
        }
    }
}
