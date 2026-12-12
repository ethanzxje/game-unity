namespace MyVrGame.Radio
{
    /// <summary>
    /// Hint and idle rules of the father's radio (02-gameplay.md §9–10): hints only on request, one level up per ask
    /// on the same step (level 3 repeats in other words), a new step starts at level 1, the music-box search gives level
    /// 3 at once; idle check-ins (not hints) after 20 s and once more 40 s later, then silence until the player asks or
    /// reaches a new step. Plain C#: time comes in through <see cref="Tick"/>.
    /// </summary>
    public sealed class HintSystem
    {
        private readonly HintRules rules;
        private string step = "";
        private bool directLevel3;
        private int level;
        private float idle;
        private int checkIns;

        public HintSystem(HintRules rules)
        {
            this.rules = rules;
        }

        public string Step => step;
        public int Level => level;

        /// <summary>A new step began (same step again keeps the level). <paramref name="levelThreeDirectly"/>: music box.</summary>
        public void SetStep(string value, bool levelThreeDirectly)
        {
            value = value ?? "";
            if (value == step)
            {
                return;
            }
            step = value;
            directLevel3 = levelThreeDirectly;
            level = 0;
            idle = 0f;
            checkIns = 0;
        }

        /// <summary>The player made progress without a new step (resets the idle timer).</summary>
        public void Progress()
        {
            idle = 0f;
        }

        /// <summary>The player asked; <paramref name="intent"/> is the classified line.</summary>
        public RadioReply Ask(Intent intent)
        {
            idle = 0f;
            switch (intent)
            {
                case Intent.I22DizzyTired:
                    return new RadioReply(ReplyKind.Dizzy, step, 0, intent, false);
                case Intent.I17Unclear:
                    return new RadioReply(ReplyKind.Unclear, step, 0, intent, false);
                case Intent.I18Repeat:
                    return new RadioReply(ReplyKind.Repeat, step, 0, intent, false);
                case Intent.I10StormyNight:
                case Intent.I21MotherFamily:
                    return new RadioReply(ReplyKind.Later, step, 0, intent, false);
                case Intent.None:
                case Intent.I02WhatNext:
                case Intent.I03HowToRow:
                case Intent.I04PuzzleHelp:
                case Intent.I05HintOrSkip:
                    return NextHint(intent);
                case Intent.I08Keepsake when directLevel3:
                    return NextHint(intent);
                default:
                    return new RadioReply(ReplyKind.Intent, step, 0, intent, false);
            }
        }

        private RadioReply NextHint(Intent intent)
        {
            level = directLevel3 ? rules.MaxLevel : (level < rules.MaxLevel ? level + 1 : rules.MaxLevel);
            return new RadioReply(ReplyKind.Hint, step, level, intent == Intent.None ? Intent.I02WhatNext : intent,
                intent == Intent.I05HintOrSkip);
        }

        /// <summary>Per frame; true when the father should check in now (never a hint).</summary>
        public bool Tick(float deltaTime)
        {
            idle += deltaTime;
            if (checkIns == 0 && idle >= rules.FirstCheckInSeconds)
            {
                checkIns = 1;
                idle = 0f;
                return true;
            }
            if (checkIns == 1 && idle >= rules.SecondCheckInSeconds)
            {
                checkIns = 2;
                idle = 0f;
                return true;
            }
            return false;
        }
    }
}
