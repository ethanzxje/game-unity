using MyVrGame.Radio;
using NUnit.Framework;

namespace MyVrGame.Tests.EditMode.Radio
{
    /// <summary>Push-to-talk (02-gameplay.md controls "hold A, release to send"; radio/README.md; O4 answer ≤ 5 s).</summary>
    public sealed class VoiceAskFlowTests
    {
        private static VoiceResult Heard(Intent intent) => new VoiceResult(intent, "what do I do now", false);

        [Test]
        public void Press_MicrophoneReady_StartsListening()
        {
            var flow = new VoiceAskFlow();

            Assert.IsTrue(flow.Press(true));
            Assert.AreEqual(VoiceAskState.Listening, flow.State);
        }

        [Test]
        public void Press_NoMicrophone_StaysIdle()
        {
            var flow = new VoiceAskFlow();

            Assert.IsFalse(flow.Press(false));
            Assert.AreEqual(VoiceAskState.Idle, flow.State);
        }

        [Test]
        public void Press_WhileWaiting_DoesNotStartAnotherRecording()
        {
            var flow = new VoiceAskFlow();
            flow.Press(true);
            flow.Release();

            Assert.IsFalse(flow.Press(true));
            Assert.AreEqual(VoiceAskState.Waiting, flow.State);
        }

        [Test]
        public void Release_WhileListening_Sends()
        {
            var flow = new VoiceAskFlow();
            flow.Press(true);

            Assert.IsTrue(flow.Release());
            Assert.AreEqual(VoiceAskState.Waiting, flow.State);
        }

        [Test]
        public void Release_NothingRecording_ReturnsFalse()
        {
            var flow = new VoiceAskFlow();

            Assert.IsFalse(flow.Release());
            Assert.AreEqual(VoiceAskState.Idle, flow.State);
        }

        [Test]
        public void Tick_ResultArrives_AnswersItsIntent()
        {
            var flow = new VoiceAskFlow();
            flow.Press(true);
            flow.Release();

            Assert.IsTrue(flow.Tick(0.5f, true, Heard(Intent.I04PuzzleHelp), out Intent intent));
            Assert.AreEqual(Intent.I04PuzzleHelp, intent);
            Assert.AreEqual(VoiceAskState.Idle, flow.State);
        }

        [Test]
        public void Tick_UnclearSpeech_AnswersUnclear()
        {
            var flow = new VoiceAskFlow();
            flow.Press(true);
            flow.Release();

            flow.Tick(0.1f, true, Heard(Intent.I17Unclear), out Intent intent);

            Assert.AreEqual(Intent.I17Unclear, intent);
        }

        [Test]
        public void Tick_ServiceFailed_FallsBackToWhatNext()
        {
            var flow = new VoiceAskFlow();
            flow.Press(true);
            flow.Release();

            Assert.IsTrue(flow.Tick(0.1f, true, VoiceResult.Failure, out Intent intent));
            Assert.AreEqual(Intent.I02WhatNext, intent);
        }

        [Test]
        public void Tick_NoResultBeforeTimeout_KeepsWaiting()
        {
            var flow = new VoiceAskFlow(4f);
            flow.Press(true);
            flow.Release();

            for (int i = 0; i < 39; i++)
            {
                Assert.IsFalse(flow.Tick(0.1f, false, default, out _), $"answered early at {(i + 1) * 0.1f:F1} s");
            }
            Assert.AreEqual(VoiceAskState.Waiting, flow.State);
        }

        [Test]
        public void Tick_NoResultByTimeout_FallsBackToWhatNext()
        {
            var flow = new VoiceAskFlow(4f);
            flow.Press(true);
            flow.Release();
            flow.Tick(3.9f, false, default, out _);

            Assert.IsTrue(flow.Tick(0.11f, false, default, out Intent intent));
            Assert.AreEqual(Intent.I02WhatNext, intent);
            Assert.AreEqual(VoiceAskState.Idle, flow.State);
        }

        [Test]
        public void Tick_DefaultTimeout_LeavesRoomForStaticWithinFiveSeconds()
        {
            // O4: the answer starts within 5 s of release; the static burst before each line is 0.35 s.
            Assert.LessOrEqual(VoiceAskFlow.DefaultTimeoutSeconds + 0.35f, 5f);
        }

        [Test]
        public void Tick_WhileListening_DoesNotTimeOut()
        {
            // Holding A for a long sentence is not a timeout: the clock starts at release.
            var flow = new VoiceAskFlow(4f);
            flow.Press(true);

            Assert.IsFalse(flow.Tick(10f, false, default, out _));
            Assert.AreEqual(VoiceAskState.Listening, flow.State);
        }

        [Test]
        public void Cancel_WhileWaiting_AnswersNothing()
        {
            var flow = new VoiceAskFlow();
            flow.Press(true);
            flow.Release();

            flow.Cancel();

            Assert.AreEqual(VoiceAskState.Idle, flow.State);
            Assert.IsFalse(flow.Tick(0.1f, true, Heard(Intent.I01Greeting), out _));
        }

        [Test]
        public void Release_SecondQuestion_TimerRestarts()
        {
            var flow = new VoiceAskFlow(4f);
            flow.Press(true);
            flow.Release();
            flow.Tick(3f, true, Heard(Intent.I01Greeting), out _);
            flow.Press(true);
            flow.Release();

            Assert.IsFalse(flow.Tick(3f, false, default, out _));
        }
    }
}
