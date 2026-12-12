namespace MyVrGame.Radio
{
    /// <summary>
    /// What the player meant when talking to the radio (team sheet O5, player intents I01–I22). Wit.ai returns
    /// one of the <see cref="RadioIntents.WitNames"/>; <see cref="None"/> = nothing usable came back.
    /// </summary>
    public enum RadioIntent
    {
        None = 0,
        Greet = 1,            // I01 greet, call the father
        WhatNext = 2,         // I02 what now, where to go
        Rowing = 3,           // I03 how to row, boat trouble
        PuzzleHelp = 4,       // I04 puzzle trouble, lamp not lit, dropped something
        AskHint = 5,          // I05 hint / skip / do it for me
        CheckProgress = 6,    // I06 did I do it right
        Controls = 7,         // I07 buttons, system commands
        Keepsake = 8,         // I08 the music box, the memory
        Lighthouses = 9,      // I09 why light the lamp, the seven lights
        StormNight = 10,      // I10 the storm night (secret)
        WhereFather = 11,     // I11 where is the father
        Memories = 12,        // I12 stories, about the father
        Island = 13,          // I13 island, sea, weather
        Feelings = 14,        // I14 father and child
        Acknowledge = 15,     // I15 yes, thanks, bye
        OffTopic = 16,        // I16 outside the game, teasing
        Unclear = 17,         // I17 unclear, silence
        Repeat = 18,          // I18 say that again
        WhoAreYou = 19,       // I19 the radio, the diary, "are you real"
        PlayerEmotion = 20,   // I20 the player is sad / happy
        Family = 21,          // I21 mother, family
        Discomfort = 22,      // I22 dizzy, tired (highest priority)
    }

    /// <summary>Intent names as trained in the Wit.ai app (docs/game/radio/wit-utterances.en.json).</summary>
    public static class RadioIntents
    {
        /// <summary>Wit intent name per <see cref="RadioIntent"/> value (index = enum value; 0 unused).</summary>
        public static readonly string[] WitNames =
        {
            null,
            "greet",
            "what_next",
            "rowing_help",
            "puzzle_help",
            "ask_hint",
            "check_progress",
            "controls",
            "keepsake",
            "lighthouses",
            "storm_night",
            "where_father",
            "memories",
            "island",
            "feelings",
            "acknowledge",
            "off_topic",
            "unclear",
            "repeat",
            "who_are_you",
            "player_emotion",
            "family",
            "discomfort",
        };

        /// <summary>The intent for a Wit intent name (case-insensitive); <see cref="RadioIntent.None"/> when unknown.</summary>
        public static RadioIntent FromWitName(string name)
        {
            if (string.IsNullOrEmpty(name)) return RadioIntent.None;
            for (int i = 1; i < WitNames.Length; i++)
            {
                if (string.Equals(WitNames[i], name, System.StringComparison.OrdinalIgnoreCase))
                {
                    return (RadioIntent)i;
                }
            }
            return RadioIntent.None;
        }

        /// <summary>The Wit intent name of <paramref name="intent"/>, null for <see cref="RadioIntent.None"/>.</summary>
        public static string ToWitName(RadioIntent intent)
        {
            int i = (int)intent;
            return i > 0 && i < WitNames.Length ? WitNames[i] : null;
        }
    }
}
