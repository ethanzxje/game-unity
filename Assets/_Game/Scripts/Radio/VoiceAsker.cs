namespace MyVrGame.Radio
{
    /// <summary>
    /// One spoken question through the microphone (<see cref="IVoiceInput"/>) and <see cref="VoiceAskFlow"/>: press
    /// records, release sends, the answer is the service's intent or I02 after a failure or the 4 s timeout
    /// (02-gameplay.md §9). A timed-out request is cancelled, and a stale answer still waiting at the next press is
    /// dropped, so a late answer never lands on the next question. Plain C#: the radio calls it once per frame.
    /// </summary>
    public sealed class VoiceAsker
    {
        private readonly VoiceAskFlow flow;

        public VoiceAsker(float timeoutSeconds)
        {
            flow = new VoiceAskFlow(timeoutSeconds);
        }

        public VoiceAskState State => flow.State;

        /// <summary>A pressed. True = recording; false = no ready microphone (the caller answers offline on release).</summary>
        public bool Press(IVoiceInput voice)
        {
            if (!flow.Press(voice != null && voice.Ready))
            {
                return false;
            }
            while (voice.TryTakeResult(out _))
            {
                // A late answer of an earlier, timed-out question.
            }
            voice.BeginListening();
            return true;
        }

        /// <summary>A released. True = sent and waiting; false = nothing was recording.</summary>
        public bool Release(IVoiceInput voice)
        {
            if (!flow.Release())
            {
                return false;
            }
            if (voice != null)
            {
                voice.EndListening();
            }
            return true;
        }

        /// <summary>While waiting: true = answer <paramref name="intent"/> now.</summary>
        public bool Poll(float deltaTime, IVoiceInput voice, out Intent intent)
        {
            intent = Intent.None;
            if (flow.State != VoiceAskState.Waiting)
            {
                return false;
            }
            VoiceResult result = default;
            bool hasResult = voice != null && voice.TryTakeResult(out result);
            if (!flow.Tick(deltaTime, hasResult, result, out intent))
            {
                return false;
            }
            if (!hasResult && voice != null)
            {
                // Timed out: a late answer must not land on the next question.
                voice.Cancel();
            }
            return true;
        }

        /// <summary>Focus loss or the radio silenced: drop the recording or the pending answer.</summary>
        public void Cancel(IVoiceInput voice)
        {
            if (flow.State == VoiceAskState.Idle)
            {
                return;
            }
            flow.Cancel();
            if (voice != null)
            {
                voice.Cancel();
            }
        }
    }
}
