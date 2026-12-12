using System;
using UnityEngine;

namespace MyVrGame.Radio
{
    /// <summary>
    /// The radio's API key file (never in the repo or the build): JSON <c>{"anthropic_api_key":"..."}</c>, pushed to the
    /// headset's persistent data folder or kept in the user's config folder on the PC (docs/game/radio/README.md).
    /// </summary>
    public static class RadioKeys
    {
        public const string FileName = "radio-keys.json";

        /// <summary>The Anthropic key in <paramref name="json"/>, or "" (no file, broken JSON, empty key).</summary>
        public static string ParseAnthropicKey(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return "";
            }
            try
            {
                File file = JsonUtility.FromJson<File>(json);
                return file != null && file.anthropic_api_key != null ? file.anthropic_api_key.Trim() : "";
            }
            catch (ArgumentException)
            {
                return "";
            }
        }

        [Serializable]
        private sealed class File
        {
            public string anthropic_api_key;
        }
    }
}
