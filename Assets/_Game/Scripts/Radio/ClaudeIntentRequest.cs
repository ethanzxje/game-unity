using System;
using System.Text;
using UnityEngine;

namespace MyVrGame.Radio
{
    /// <summary>
    /// The request that asks Claude which of the 22 intents the player meant (docs/game/radio/README.md, user decision
    /// 2026-12-12: classifier = Claude Haiku 5.5, Wit.ai = speech to text). Plain text in, JSON out: builds the Messages
    /// API body (structured output: one of the Wit intent names) and reads the answer. No network here; the Voice module
    /// sends it.
    /// </summary>
    public static class ClaudeIntentRequest
    {
        public const string Url = "https://api.anthropic.com/v1/messages";
        public const string ApiVersion = "2026-10-21";
        public const string Model = "claude-haiku-5-5";

        /// <summary>Longest transcript sent, characters (15 s of speech is far below it).</summary>
        public const int MaxTranscriptLength = 400;

        private const string SystemPrompt =
            "You route what a player says into a hand radio to their father, a lighthouse keeper, in a VR game. " +
            "The player rows a boat to a dark lighthouse and repairs its lamp (matches, a mirror that reflects sunlight " +
            "onto the wick, three lens pieces), then finds a keepsake music box. The text is speech recognition output " +
            "and may contain errors. Answer with the one intent that fits best: " +
            "greet = hello, are you there; what_next = what to do or where to go now; rowing_help = how to row, steer or " +
            "stop the boat; puzzle_help = stuck on the lamp, match, mirror or lens; ask_hint = asks for a hint, the answer " +
            "or to skip; check_progress = did I do it right, is this correct; controls = buttons, menu, pause, restart; " +
            "keepsake = the music box or keepsake; lighthouses = the lighthouses and their lights; storm_night = the storm " +
            "or that night; where_father = where the father is or what happened to him; memories = the past, childhood; " +
            "island = the island, the sea, the weather; feelings = how the father feels; acknowledge = ok, thanks, bye; " +
            "who_are_you = are you real, are you an AI; player_emotion = the player says how they feel (sad, scared, " +
            "lonely, happy); family = the mother or the family; discomfort = dizzy, sick, tired, wants to stop; " +
            "repeat = say that again; off_topic = anything unrelated to the game; unclear = noise or no meaning.";

        /// <summary>JSON body of the request for <paramref name="transcript"/>.</summary>
        public static string BuildBody(string transcript)
        {
            string text = (transcript ?? "").Trim();
            if (text.Length > MaxTranscriptLength)
            {
                text = text.Substring(0, MaxTranscriptLength);
            }
            var sb = new StringBuilder(2048);
            sb.Append("{\"model\":\"").Append(Model).Append("\",\"max_tokens\":256,");
            // Classification: no thinking, lowest effort (an answer is due within 5 s of the release).
            sb.Append("\"thinking\":{\"type\":\"disabled\"},");
            sb.Append("\"output_config\":{\"effort\":\"low\",\"format\":{\"type\":\"json_schema\",\"schema\":{");
            sb.Append("\"type\":\"object\",\"properties\":{\"intent\":{\"type\":\"string\",\"enum\":[");
            for (int i = 1; i <= (int)Intent.I22DizzyTired; i++)
            {
                if (i > 1)
                {
                    sb.Append(',');
                }
                sb.Append('"').Append(IntentResolver.ToWitName((Intent)i)).Append('"');
            }
            sb.Append("]}},\"required\":[\"intent\"],\"additionalProperties\":false}}},");
            sb.Append("\"system\":\"");
            AppendEscaped(sb, SystemPrompt);
            sb.Append("\",\"messages\":[{\"role\":\"user\",\"content\":\"");
            AppendEscaped(sb, text);
            sb.Append("\"}]}");
            return sb.ToString();
        }

        /// <summary>
        /// The intent in a Messages API response, or false (refusal, cut off, no text, unknown name, broken JSON).
        /// </summary>
        public static bool TryParseIntent(string responseJson, out Intent intent)
        {
            intent = Intent.None;
            if (string.IsNullOrEmpty(responseJson))
            {
                return false;
            }
            try
            {
                Response response = JsonUtility.FromJson<Response>(responseJson);
                if (response == null || response.content == null || response.stop_reason != "end_turn")
                {
                    return false;
                }
                for (int i = 0; i < response.content.Length; i++)
                {
                    Block block = response.content[i];
                    if (block == null || block.type != "text" || string.IsNullOrEmpty(block.text))
                    {
                        continue;
                    }
                    Answer answer = JsonUtility.FromJson<Answer>(block.text);
                    intent = answer != null ? IntentResolver.FromWitName(answer.intent) : Intent.None;
                    return intent != Intent.None;
                }
            }
            catch (ArgumentException)
            {
                // Not JSON: no answer.
            }
            return false;
        }

        private static void AppendEscaped(StringBuilder sb, string s)
        {
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < ' ')
                        {
                            sb.Append("\\u").Append(((int)c).ToString("x4"));
                        }
                        else
                        {
                            sb.Append(c);
                        }
                        break;
                }
            }
        }

        [Serializable]
        private sealed class Response
        {
            public string stop_reason;
            public Block[] content;
        }

        [Serializable]
        private sealed class Block
        {
            public string type;
            public string text;
        }

        [Serializable]
        private sealed class Answer
        {
            public string intent;
        }
    }
}
