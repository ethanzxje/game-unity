using System;
using System.Collections.Generic;

namespace MyVrGame.Radio
{
    /// <summary>
    /// The father's lines, parsed from the line file (<c>Data/Radio/RadioLines.en.txt</c>): one take per line,
    /// <c>&lt;pool&gt;/&lt;n&gt;&lt;TAB&gt;&lt;text&gt;</c>, '#' starts a comment. A pool is every take of one
    /// situation; the key (<c>pool/n</c>) names the take's text and its recorded clip.
    /// </summary>
    public sealed class RadioLineBook
    {
        private readonly Dictionary<string, List<string>> pools = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> texts = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly List<string> errors = new List<string>();

        /// <summary>Problems found while parsing (bad lines, duplicate keys), "line N: …".</summary>
        public IReadOnlyList<string> Errors => errors;

        /// <summary>All pool names.</summary>
        public IEnumerable<string> Pools => pools.Keys;

        /// <summary>All take keys with their text.</summary>
        public IReadOnlyDictionary<string, string> Texts => texts;

        /// <summary>Parse a line file. Never throws; bad lines go to <see cref="Errors"/>.</summary>
        public static RadioLineBook Parse(string fileText)
        {
            var book = new RadioLineBook();
            if (string.IsNullOrEmpty(fileText)) return book;

            string[] lines = fileText.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].TrimEnd('\r');
                if (line.Trim().Length == 0 || line.TrimStart().StartsWith("#", StringComparison.Ordinal)) continue;

                int tab = line.IndexOf('\t');
                if (tab <= 0)
                {
                    book.errors.Add("line " + (i + 1) + ": no TAB between key and text");
                    continue;
                }
                string key = line.Substring(0, tab).Trim();
                string text = line.Substring(tab + 1).Trim();
                int slash = key.LastIndexOf('/');
                if (slash <= 0 || slash == key.Length - 1 || text.Length == 0)
                {
                    book.errors.Add("line " + (i + 1) + ": expected <pool>/<n><TAB><text>, got '" + key + "'");
                    continue;
                }
                if (book.texts.ContainsKey(key))
                {
                    book.errors.Add("line " + (i + 1) + ": duplicate key '" + key + "'");
                    continue;
                }
                string pool = key.Substring(0, slash);
                if (!book.pools.TryGetValue(pool, out List<string> takes))
                {
                    takes = new List<string>();
                    book.pools.Add(pool, takes);
                }
                takes.Add(key);
                book.texts.Add(key, text);
            }
            return book;
        }

        /// <summary>Number of takes in the pool (0 when the pool does not exist).</summary>
        public int Count(string pool)
        {
            return pool != null && pools.TryGetValue(pool, out List<string> takes) ? takes.Count : 0;
        }

        /// <summary>Key of take <paramref name="index"/> of the pool, in file order.</summary>
        public string Key(string pool, int index) => pools[pool][index];

        /// <summary>Text of a take, null when unknown.</summary>
        public string Text(string key)
        {
            return key != null && texts.TryGetValue(key, out string text) ? text : null;
        }

        /// <summary>Clip name of a take: the key with '/' and '.' made file-safe ("I02.Rowing/3" → "I02_Rowing_3").</summary>
        public static string ClipName(string key) => key.Replace('/', '_').Replace('.', '_');
    }
}
