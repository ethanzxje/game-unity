using MyVrGame.Radio;
using NUnit.Framework;

namespace MyVrGame.Tests.EditMode.Radio
{
    /// <summary>
    /// The radio's voice path with fakes only (no network): push-to-talk vs stepping ashore (A, decision 2026-12-13),
    /// the microphone round trip through <see cref="VoiceAsker"/> (02-gameplay.md §9: timeout 4 s → I02), and the
    /// "father is speaking" signal that ducks music and ambience (05-audio.md Mix).
    /// </summary>
    public sealed class RadioVoicePipelineTests
    {
        /// <summary>A microphone that answers when the test says so; records the calls the radio made.</summary>
        private sealed class FakeVoiceInput : IVoiceInput
        {
            private bool hasResult;
            private VoiceResult result;

            public bool Ready { get; set; } = true;
            public int Begins;
            public int Ends;
            public int Cancels;

            public void BeginListening() => Begins++;
            public void EndListening() => Ends++;

            public void Cancel()
            {
                Cancels++;
            }

            /// <summary>The service answers (even late: a real request cancelled at the wire can still land).</summary>
            public void Answer(VoiceResult value)
            {
                result = value;
                hasResult = true;
            }

            public bool TryTakeResult(out VoiceResult value)
            {
                value = result;
                if (!hasResult)
                {
                    return false;
                }
                hasResult = false;
                return true;
            }
        }

        private static VoiceResult Heard(Intent intent) => new VoiceResult(intent, "where is the music box", false);

        private static bool PollUntil(VoiceAsker asker, FakeVoiceInput voice, float seconds, out Intent intent)
        {
            for (float t = 0f; t < seconds; t += 0.1f)
            {
                if (asker.Poll(0.1f, voice, out intent))
                {
                    return true;
                }
            }
            intent = Intent.None;
            return false;
        }

        // ---- A: talk vs step ashore (11-open-questions.md, user 2026-12-13: the step wins while it is offered).

        [Test]
        public void PushToTalk_NoStepOffered_PressAndRelease()
        {
            var gate = new PushToTalkGate();
            Assert.AreEqual(PushEdge.Press, gate.Read(true, false));
            Assert.AreEqual(PushEdge.None, gate.Read(true, false));
            Assert.AreEqual(PushEdge.Release, gate.Read(false, false));
        }

        [Test]
        public void PushToTalk_PressWhileStepOffered_BelongsToTheStep_ReleaseIgnoredToo()
        {
            var gate = new PushToTalkGate();
            Assert.AreEqual(PushEdge.None, gate.Read(true, true));
            Assert.AreEqual(PushEdge.None, gate.Read(true, false), "the step ended while A is still held");
            Assert.AreEqual(PushEdge.None, gate.Read(false, false));
            Assert.AreEqual(PushEdge.Press, gate.Read(true, false), "the next press talks again");
        }

        [Test]
        public void PushToTalk_StepOfferedWhileTalking_ReleaseStillSends()
        {
            var gate = new PushToTalkGate();
            gate.Read(true, false);
            Assert.AreEqual(PushEdge.Release, gate.Read(false, true));
        }

        [Test]
        public void PushToTalk_Reset_ForgetsTheHeldButton()
        {
            var gate = new PushToTalkGate();
            gate.Read(true, false);
            gate.Reset();
            Assert.AreEqual(PushEdge.Press, gate.Read(true, false));
        }

        [Test]
        public void PushToTalk_PauseDuringQuestion_RequiresReleaseAndFreshPress()
        {
            var gate = new PushToTalkGate();
            Assert.AreEqual(PushEdge.Press, gate.Read(true, false));
            gate.Reset(waitForRelease: true);
            Assert.AreEqual(PushEdge.None, gate.Read(true, false));
            Assert.AreEqual(PushEdge.None, gate.Read(false, false));
            Assert.AreEqual(PushEdge.Press, gate.Read(true, false));
            Assert.AreEqual(PushEdge.Release, gate.Read(false, false));
        }

        // ---- Microphone round trip with a fake IVoiceInput.

        [Test]
        public void VoiceAsker_Success_AnswersTheServiceIntent()
        {
            var voice = new FakeVoiceInput();
            var asker = new VoiceAsker(4f);
            Assert.IsTrue(asker.Press(voice));
            Assert.IsTrue(asker.Release(voice));
            Assert.IsFalse(asker.Poll(0.5f, voice, out _));
            voice.Answer(Heard(Intent.I08Keepsake));
            Assert.IsTrue(asker.Poll(0.1f, voice, out Intent intent));
            Assert.AreEqual(Intent.I08Keepsake, intent);
            Assert.AreEqual(1, voice.Begins);
            Assert.AreEqual(1, voice.Ends);
            Assert.AreEqual(VoiceAskState.Idle, asker.State);
        }

        [Test]
        public void VoiceAsker_Failure_AnswersWhatNext()
        {
            var voice = new FakeVoiceInput();
            var asker = new VoiceAsker(4f);
            asker.Press(voice);
            asker.Release(voice);
            voice.Answer(VoiceResult.Failure);
            Assert.IsTrue(asker.Poll(0.1f, voice, out Intent intent));
            Assert.AreEqual(Intent.I02WhatNext, intent);
        }

        [Test]
        public void VoiceAsker_NoAnswerInFourSeconds_WhatNextAndTheRequestIsCancelled()
        {
            var voice = new FakeVoiceInput();
            var asker = new VoiceAsker(4f);
            asker.Press(voice);
            asker.Release(voice);
            int cancelsBefore = voice.Cancels;
            Assert.IsFalse(PollUntil(asker, voice, 3.85f, out _), "still waiting before 4 s");
            Assert.IsTrue(PollUntil(asker, voice, 0.3f, out Intent intent));
            Assert.AreEqual(Intent.I02WhatNext, intent);
            Assert.AreEqual(cancelsBefore + 1, voice.Cancels, "a late answer must not land on the next question");
        }

        [Test]
        public void VoiceAsker_LateAnswerAfterTimeout_NotUsedForTheNextQuestion()
        {
            var voice = new FakeVoiceInput();
            var asker = new VoiceAsker(4f);
            asker.Press(voice);
            asker.Release(voice);
            PollUntil(asker, voice, 5f, out _);
            voice.Answer(Heard(Intent.I10StormyNight));

            Assert.IsTrue(asker.Press(voice));
            asker.Release(voice);
            Assert.IsFalse(asker.Poll(0.1f, voice, out _), "the stale answer was dropped at the press");
            voice.Answer(Heard(Intent.I05HintOrSkip));
            Assert.IsTrue(asker.Poll(0.1f, voice, out Intent intent));
            Assert.AreEqual(Intent.I05HintOrSkip, intent);
        }

        [Test]
        public void VoiceAsker_MicrophoneNotReady_PressFalse_OfflinePathKept()
        {
            var voice = new FakeVoiceInput { Ready = false };
            var asker = new VoiceAsker(4f);
            Assert.IsFalse(asker.Press(voice));
            Assert.IsFalse(asker.Release(voice));
            Assert.AreEqual(0, voice.Begins);
        }

        [Test]
        public void VoiceAsker_NoMicrophoneObject_PressFalse()
        {
            var asker = new VoiceAsker(4f);
            Assert.IsFalse(asker.Press(null));
            Assert.IsFalse(asker.Poll(0.1f, null, out _));
        }

        [Test]
        public void VoiceAsker_Cancel_DropsTheQuestionAndTellsTheMicrophone()
        {
            var voice = new FakeVoiceInput();
            var asker = new VoiceAsker(4f);
            asker.Press(voice);
            asker.Release(voice);
            asker.Cancel(voice);
            voice.Answer(Heard(Intent.I08Keepsake));
            Assert.IsFalse(asker.Poll(0.1f, voice, out _));
            Assert.AreEqual(VoiceAskState.Idle, asker.State);
            Assert.GreaterOrEqual(voice.Cancels, 1);
        }

        // ---- Ducking signal (05-audio.md Mix: music and ambience under the father's voice).

        [Test]
        public void SpeakingGate_StartsAtOnce()
        {
            var gate = new SpeakingGate(0.25f);
            Assert.AreEqual(0, gate.Update(false, 0.1f));
            Assert.AreEqual(1, gate.Update(true, 0.1f));
            Assert.AreEqual(0, gate.Update(true, 0.1f));
            Assert.IsTrue(gate.Speaking);
        }

        [Test]
        public void SpeakingGate_BackToBackLines_NoReleaseBetweenThem()
        {
            var gate = new SpeakingGate(0.25f);
            gate.Update(true, 0.1f);
            Assert.AreEqual(0, gate.Update(false, 0.014f), "one frame between two lines");
            Assert.AreEqual(0, gate.Update(true, 0.014f));
            Assert.IsTrue(gate.Speaking);
        }

        [Test]
        public void SpeakingGate_SilenceLongerThanHold_Releases()
        {
            var gate = new SpeakingGate(0.25f);
            gate.Update(true, 0.1f);
            Assert.AreEqual(0, gate.Update(false, 0.2f));
            Assert.AreEqual(-1, gate.Update(false, 0.1f));
            Assert.IsFalse(gate.Speaking);
            Assert.AreEqual(0, gate.Update(false, 1f));
        }

        [Test]
        public void SpeakingGate_ForceOff_ReleasesAtOnce()
        {
            var gate = new SpeakingGate(0.25f);
            gate.Update(true, 0.1f);
            Assert.AreEqual(-1, gate.ForceOff());
            Assert.AreEqual(0, gate.ForceOff());
        }
    }
}
