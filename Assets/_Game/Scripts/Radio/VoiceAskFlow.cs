namespace MyVrGame.Radio
{
    /// <summary>Where one spoken question is: nothing, recording while A is held, or waiting for the service.</summary>
    public enum VoiceAskState
    {
        Idle,
        Listening,
        Waiting,
    }

    /// <summary>
    /// Push-to-talk on the father's radio (02-gameplay.md controls: hold A, release to send; radio/README.md): a press
    /// records only when the microphone is ready, a release sends, and the answer is the service's intent, or the hint
    /// for the step (I02) when the service fails or is silent past <see cref="TimeoutSeconds"/> (O4: an answer within
    /// 5 s of release). Plain C#, time injected.
    /// </summary>
    public sealed class VoiceAskFlow
    {
        /// <summary>Wait after release before falling back to I02, s: leaves room for the static (0.35 s) inside 5 s.</summary>
        public const float DefaultTimeoutSeconds = 4f;

        private float waited;

        public VoiceAskFlow(float timeoutSeconds = DefaultTimeoutSeconds)
        {
            TimeoutSeconds = timeoutSeconds > 0f ? timeoutSeconds : DefaultTimeoutSeconds;
        }

        public float TimeoutSeconds { get; }

        public VoiceAskState State { get; private set; }

        /// <summary>A pressed. True = start recording; false = no microphone (the caller keeps its offline path).</summary>
        public bool Press(bool microphoneReady)
        {
            if (State != VoiceAskState.Idle || !microphoneReady)
            {
                return false;
            }
            State = VoiceAskState.Listening;
            return true;
        }

        /// <summary>A released. True = stop recording and send; false = nothing was recording.</summary>
        public bool Release()
        {
            if (State != VoiceAskState.Listening)
            {
                return false;
            }
            State = VoiceAskState.Waiting;
            waited = 0f;
            return true;
        }

        /// <summary>Focus loss or the radio silenced: the question is dropped, nothing is answered.</summary>
        public void Cancel()
        {
            State = VoiceAskState.Idle;
        }

        /// <summary>
        /// Once per frame while waiting. True = answer <paramref name="intent"/> now (the service's, or I02 after a failure
        /// or the timeout) and the flow is idle again.
        /// </summary>
        public bool Tick(float deltaTime, bool hasResult, VoiceResult result, out Intent intent)
        {
            intent = Intent.None;
            if (State != VoiceAskState.Waiting)
            {
                return false;
            }
            if (hasResult)
            {
                intent = result.Failed || result.Intent == Intent.None ? Intent.I02WhatNext : result.Intent;
                State = VoiceAskState.Idle;
                return true;
            }
            waited += deltaTime > 0f ? deltaTime : 0f;
            if (waited >= TimeoutSeconds)
            {
                intent = Intent.I02WhatNext;
                State = VoiceAskState.Idle;
                return true;
            }
            return false;
        }
    }
}
