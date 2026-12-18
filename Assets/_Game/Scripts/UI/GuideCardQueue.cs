using System;

namespace MyVrGame.UI
{
    /// <summary>
    /// Plain C# rules of the guide cards (tab guide, section A; 06-ui-ux.md "Guide cards"): one card at a time, a new
    /// one waits until the old one has faded out; 0.3 s fades; at least 3 s on screen (counted from the start of the
    /// fade-in) even when the action is done at once; each card once per run unless forced (father's hint level 3);
    /// an optional timeout per card. Cards are indices into the card set. No allocation after construction.
    /// </summary>
    public sealed class GuideCardQueue
    {
        public const float FadeSeconds = 0.3f;
        public const float MinVisibleSeconds = 3f;

        private readonly float[] timeouts;
        private readonly int[] queue;
        private readonly bool[] seen;
        private readonly int[] seenOrder;
        private int queueCount;
        private int seenCount;
        private float phaseTime;
        private float shownTime;
        private bool doneRequested;

        /// <param name="timeoutSeconds">Per card: seconds on screen before it hides by itself (≤ 0: no timeout).</param>
        public GuideCardQueue(float[] timeoutSeconds)
        {
            if (timeoutSeconds == null)
            {
                throw new ArgumentNullException(nameof(timeoutSeconds));
            }
            timeouts = (float[])timeoutSeconds.Clone();
            int n = timeouts.Length;
            queue = new int[n];
            seen = new bool[n];
            seenOrder = new int[n];
            Current = -1;
        }

        /// <summary>Card on screen (or fading), -1 when none.</summary>
        public int Current { get; private set; }

        public GuidePhase Phase { get; private set; }

        /// <summary>Opacity 0..1 of the current card.</summary>
        public float Alpha
        {
            get
            {
                switch (Phase)
                {
                    case GuidePhase.FadingIn: return Math.Min(1f, phaseTime / FadeSeconds);
                    case GuidePhase.Visible: return 1f;
                    case GuidePhase.FadingOut: return Math.Max(0f, 1f - phaseTime / FadeSeconds);
                    default: return 0f;
                }
            }
        }

        /// <summary>Seconds since the current card started to fade in.</summary>
        public float ShownSeconds => shownTime;

        public int QueuedCount => queueCount;

        /// <summary>Number of cards shown this run (Controls page).</summary>
        public int SeenCount => seenCount;

        /// <summary>The <paramref name="i"/>-th card shown this run, in order.</summary>
        public int SeenAt(int i)
        {
            return seenOrder[i];
        }

        public bool WasSeen(int card)
        {
            return card >= 0 && card < seen.Length && seen[card];
        }

        /// <summary>
        /// Ask for a card. Ignored (false) when it is unknown, already on screen or queued, or already seen this run
        /// and not <paramref name="force"/>d.
        /// </summary>
        public bool Request(int card, bool force)
        {
            if (card < 0 || card >= seen.Length)
            {
                return false;
            }
            if (card == Current && Phase != GuidePhase.FadingOut)
            {
                return false;
            }
            if (IndexInQueue(card) >= 0 || (seen[card] && !force))
            {
                return false;
            }
            queue[queueCount++] = card;
            return true;
        }

        /// <summary>
        /// The action of <paramref name="card"/> was done: the card hides once it has been on screen long enough; a
        /// queued card is dropped (nothing left to teach).
        /// </summary>
        public void Done(int card)
        {
            if (card == Current && Phase != GuidePhase.FadingOut)
            {
                doneRequested = true;
                return;
            }
            int at = IndexInQueue(card);
            if (at >= 0)
            {
                for (int i = at; i < queueCount - 1; i++)
                {
                    queue[i] = queue[i + 1];
                }
                queueCount--;
            }
        }

        /// <summary>Advance by <paramref name="deltaTime"/> (game time: nothing advances while paused).</summary>
        public void Tick(float deltaTime)
        {
            if (Current < 0)
            {
                if (queueCount == 0)
                {
                    return;
                }
                Current = queue[0];
                for (int i = 0; i < queueCount - 1; i++)
                {
                    queue[i] = queue[i + 1];
                }
                queueCount--;
                Phase = GuidePhase.FadingIn;
                phaseTime = 0f;
                shownTime = 0f;
                doneRequested = false;
                if (!seen[Current])
                {
                    seen[Current] = true;
                    seenOrder[seenCount++] = Current;
                }
                return;
            }
            shownTime += deltaTime;
            phaseTime += deltaTime;
            switch (Phase)
            {
                case GuidePhase.FadingIn:
                    if (phaseTime >= FadeSeconds)
                    {
                        Phase = GuidePhase.Visible;
                        phaseTime = 0f;
                    }
                    break;
                case GuidePhase.Visible:
                    float timeout = timeouts[Current];
                    bool over = doneRequested || (timeout > 0f && shownTime >= timeout);
                    if (over && shownTime >= MinVisibleSeconds)
                    {
                        Phase = GuidePhase.FadingOut;
                        phaseTime = 0f;
                    }
                    break;
                case GuidePhase.FadingOut:
                    if (phaseTime >= FadeSeconds)
                    {
                        Phase = GuidePhase.Hidden;
                        Current = -1;
                        phaseTime = 0f;
                    }
                    break;
            }
        }

        /// <summary>Discard scene-local prompts. A checkpoint keeps the Controls page history.</summary>
        public void ResetRun(bool keepHistory = false)
        {
            if (!keepHistory)
            {
                Array.Clear(seen, 0, seen.Length);
                seenCount = 0;
            }
            queueCount = 0;
            Current = -1;
            Phase = GuidePhase.Hidden;
            phaseTime = 0f;
            shownTime = 0f;
            doneRequested = false;
        }

        private int IndexInQueue(int card)
        {
            for (int i = 0; i < queueCount; i++)
            {
                if (queue[i] == card)
                {
                    return i;
                }
            }
            return -1;
        }
    }
}
