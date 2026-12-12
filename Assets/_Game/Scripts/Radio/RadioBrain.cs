using System.Collections.Generic;

namespace MyVrGame.Radio
{
    /// <summary>
    /// Decides what the father says (team sheet O5 "Radio AI" + O6 hint rules). Plain C#, no Unity: the radio bridge
    /// feeds it the current step, the resolved intent with the transcript, a failed request, and elapsed time; it
    /// returns line keys to play.
    /// Rules:
    /// - Hints only when asked (I02, I04, I05, I06 not yet, I03 in the rowing tutorial): each ask in the same step goes
    ///   one level up, 1 → 2 → 3, then level 3 again in other words; a new step starts over (music box: level 3 at once).
    /// - Takes are picked at random from their pool but never the one said last from that pool.
    /// - No progress for 20 s: a check-in (no hint), again after 40 s more, at most 2 per step.
    /// - No answer from the service: the I02 line of the current step.
    /// </summary>
    public sealed class RadioBrain
    {
        /// <summary>Idle seconds before the first check-in of a step (O6).</summary>
        public const float FirstCheckInSeconds = 20f;

        /// <summary>Further idle seconds before the second check-in (O6).</summary>
        public const float SecondCheckInSeconds = 40f;

        /// <summary>Check-ins per step (O6).</summary>
        public const int MaxCheckInsPerStep = 2;

        /// <summary>"Did I do it right?" within this many seconds of progress → praise (I06).</summary>
        public const float PraiseWindowSeconds = 10f;

        /// <summary>Highest hint level (O6).</summary>
        public const int MaxHintLevel = 3;

        private const string CheckInPool = "CHECKIN";
        private const string LensNoFlamePool = "HINT.LensNoFlame";

        private readonly RadioLineBook lines;
        private readonly System.Random random;
        private readonly Dictionary<string, int> lastTake = new Dictionary<string, int>(64);

        private bool glassReadyNoFlame;
        private float idleSeconds;
        private int checkIns;
        private float secondsSinceProgress = float.PositiveInfinity;
        private int nextMemory;
        private RadioReply lastSaid;

        /// <param name="lines">The father's lines.</param>
        /// <param name="seed">Seed of the take picker (fixed in tests).</param>
        public RadioBrain(RadioLineBook lines, int seed)
        {
            this.lines = lines;
            random = new System.Random(seed);
        }

        /// <summary>The step the radio answers for.</summary>
        public RadioStep Step { get; private set; }

        /// <summary>Hint level given last in this step (0 = none yet).</summary>
        public int HintLevel { get; private set; }

        /// <summary>Check-ins said in this step.</summary>
        public int CheckIns => checkIns;

        /// <summary>
        /// Set the current step. A different step resets the hint level and the check-ins and counts as progress.
        /// <paramref name="glassInButNoFlame"/>: all three rings are in but the wick is not lit yet (O6 step 7, out of
        /// order) — the first hint then starts with "the glass is in, but no flame". Pass it on every call: the default
        /// clears it. Entering a step counts as progress, so "did I do it right?" just after it gets praise.
        /// </summary>
        public void SetStep(RadioStep step, bool glassInButNoFlame = false)
        {
            glassReadyNoFlame = glassInButNoFlame;
            if (step == Step) return;
            Step = step;
            HintLevel = 0;
            checkIns = 0;
            idleSeconds = 0f;
            secondsSinceProgress = step == RadioStep.None ? float.PositiveInfinity : 0f;
        }

        /// <summary>Progress inside the step (a ring locked, the tray opened): resets the idle timer, allows praise.</summary>
        public void NotifyProgress()
        {
            idleSeconds = 0f;
            secondsSinceProgress = 0f;
        }

        /// <summary>
        /// Advance time while the radio is quiet (not listening, not speaking). Returns true with a check-in when the
        /// player has made no progress for long enough. Does not allocate.
        /// </summary>
        public bool Tick(float deltaSeconds, out RadioReply checkIn)
        {
            checkIn = default;
            if (!(deltaSeconds > 0f)) return false;
            secondsSinceProgress += deltaSeconds;
            if (!RadioSteps.HasHints(Step) || checkIns >= MaxCheckInsPerStep) return false;

            idleSeconds += deltaSeconds;
            float wait = checkIns == 0 ? FirstCheckInSeconds : SecondCheckInSeconds;
            if (idleSeconds < wait) return false;

            string key = Pick(CheckInPool);
            if (key == null) return false;
            idleSeconds = 0f;
            checkIns++;
            checkIn = new RadioReply(RadioIntent.None, key);
            lastSaid = checkIn;
            return true;
        }

        /// <summary>The answer to what the player said.</summary>
        public RadioReply Answer(RadioIntent intent, string transcript)
        {
            idleSeconds = 0f;
            if (intent == RadioIntent.Repeat) return Replay();
            RadioReply reply = Compose(intent, transcript ?? string.Empty);
            if (!reply.IsEmpty) lastSaid = reply;
            return reply;
        }

        /// <summary>No answer came back (no network, error, timeout): the I02 line of the step (O5), else I17.</summary>
        public RadioReply NoAnswer()
        {
            idleSeconds = 0f;
            string key = Pick(RadioSteps.WhatNextPool(Step)) ?? Pick("I17");
            var reply = new RadioReply(RadioIntent.None, key);
            if (!reply.IsEmpty) lastSaid = reply;
            return reply;
        }

        private RadioReply Compose(RadioIntent intent, string transcript)
        {
            switch (intent)
            {
                case RadioIntent.Greet: return Say(intent, "I01");
                case RadioIntent.WhatNext:
                    return RadioSteps.HasHints(Step) ? Hint(intent, null) : StepFallback(intent);
                case RadioIntent.Rowing:
                    if (RadioSteps.IsRowingTutorial(Step)) return Hint(intent, null);
                    if (RadioTopics.Mentions(transcript, RadioTopics.TurnAround)) return Say(intent, "I03.TurnAround");
                    if (RadioTopics.Mentions(transcript, RadioTopics.Stuck)) return Say(intent, "I03.Stuck");
                    if (RadioTopics.Mentions(transcript, RadioTopics.Turn)) return Say(intent, "I03.Turn");
                    return Say(intent, "I03.Straight");
                case RadioIntent.PuzzleHelp:
                    if (RadioTopics.Mentions(transcript, RadioTopics.Dropped)) return Say(intent, "I04.Dropped");
                    return RadioSteps.HasHints(Step) ? Hint(intent, null) : StepFallback(intent);
                case RadioIntent.AskHint:
                    if (RadioTopics.Mentions(transcript, RadioTopics.DoForMe)) return Say(intent, "I05.DoForMe");
                    if (!RadioSteps.HasHints(Step)) return StepFallback(intent);
                    return Hint(intent, RadioTopics.Mentions(transcript, RadioTopics.Skip) ? "I05.Skip" : "I05.Hint");
                case RadioIntent.CheckProgress:
                    if (secondsSinceProgress <= PraiseWindowSeconds) return Say(intent, "I06.Correct");
                    return RadioSteps.HasHints(Step) ? Hint(intent, "I06.NotYet") : StepFallback(intent);
                case RadioIntent.Controls: return Say(intent, "I07");
                case RadioIntent.Keepsake: return Say(intent, "I08");
                case RadioIntent.Lighthouses: return Say(intent, "I09");
                case RadioIntent.StormNight: return Say(intent, "I10");
                case RadioIntent.WhereFather: return Say(intent, "I11");
                case RadioIntent.Memories:
                    if (RadioTopics.Mentions(transcript, RadioTopics.AboutFather)) return Say(intent, "I12.Father");
                    return NextMemory(intent);
                case RadioIntent.Island: return Say(intent, "I13");
                case RadioIntent.Feelings: return Say(intent, "I14");
                case RadioIntent.Acknowledge: return Say(intent, "I15");
                case RadioIntent.OffTopic: return Say(intent, "I16");
                case RadioIntent.WhoAreYou: return Say(intent, "I19");
                case RadioIntent.PlayerEmotion:
                    return Say(intent, RadioTopics.Mentions(transcript, RadioTopics.Sad) ? "I20.Sad" : "I20.Happy");
                case RadioIntent.Family: return Say(intent, "I21");
                case RadioIntent.Discomfort: return Say(intent, "I22");
                case RadioIntent.Unclear: return Say(intent, "I17");
                default:
                    // Understood but outside the list (O5 last row): lead back to the task in hand.
                    return StepFallback(intent);
            }
        }

        /// <summary>Opener (optional) + the next hint level of the step.</summary>
        private RadioReply Hint(RadioIntent intent, string openerPool)
        {
            int level = HintLevel == 0 ? RadioSteps.FirstHintLevel(Step) : HintLevel + 1;
            if (level > MaxHintLevel) level = MaxHintLevel;
            string hint = Pick(RadioSteps.HintPool(Step, level));
            if (hint == null) return StepFallback(intent);
            bool firstAsk = HintLevel == 0;
            HintLevel = level;

            string opener = openerPool == null ? null : Pick(openerPool);
            string noFlame = firstAsk && glassReadyNoFlame ? Pick(LensNoFlamePool) : null;
            if (opener != null && noFlame != null) return new RadioReply(intent, opener, noFlame, hint);
            if (opener != null) return new RadioReply(intent, opener, hint);
            if (noFlame != null) return new RadioReply(intent, noFlame, hint);
            return new RadioReply(intent, hint);
        }

        private RadioReply StepFallback(RadioIntent intent)
        {
            string key = Pick(RadioSteps.WhatNextPool(Step)) ?? Pick("I15") ?? Pick("I17");
            return new RadioReply(intent, key);
        }

        private RadioReply NextMemory(RadioIntent intent)
        {
            const string pool = "I12.Memories";
            int count = lines.Count(pool);
            if (count == 0) return default;
            string key = lines.Key(pool, nextMemory % count);
            nextMemory++;
            return new RadioReply(intent, key);
        }

        /// <summary>I18: an opener, then the last thing said (its last two keys: the hint after an opener).</summary>
        private RadioReply Replay()
        {
            if (lastSaid.IsEmpty) return Say(RadioIntent.Unclear, "I17");
            string opener = Pick("I18");
            int n = lastSaid.Count;
            string a = n >= 2 ? lastSaid[n - 2] : lastSaid[0];
            string b = n >= 2 ? lastSaid[n - 1] : null;
            return opener == null ? new RadioReply(RadioIntent.Repeat, a, b) : new RadioReply(RadioIntent.Repeat, opener, a, b);
        }

        /// <summary>A take from the pool; a missing pool falls back to "say again" so the father never goes silent.</summary>
        private RadioReply Say(RadioIntent intent, string pool) => new RadioReply(intent, Pick(pool) ?? Pick("I17"));

        /// <summary>A take from the pool, never the one picked last from it; null when the pool is empty.</summary>
        private string Pick(string pool)
        {
            int count = lines.Count(pool);
            if (count == 0) return null;
            int index = 0;
            bool had = lastTake.TryGetValue(pool, out int last);
            if (count > 1)
            {
                if (had)
                {
                    index = random.Next(count - 1);
                    if (index >= last) index++;
                }
                else
                {
                    index = random.Next(count);
                }
            }
            lastTake[pool] = index;
            return lines.Key(pool, index);
        }
    }
}
