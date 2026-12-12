using MyVrGame.Controls;
using MyVrGame.Core.Events;
using MyVrGame.Core.Flow;
using UnityEngine;

namespace MyVrGame.Radio
{
    /// <summary>
    /// The father's radio (02-gameplay.md §9–10), in the persistent scene so the hint state survives scene changes.
    /// Scripted lines arrive on <c>radioLineRequested</c> and queue at the back (<see cref="RadioQueue"/>); answers to the
    /// player go to the front. Each line plays through the loaded scene's <see cref="RadioSpeaker"/> after a short burst
    /// of static; while no speaker is registered (scene change) the queue waits. Hold A to talk (click + 0.2 / 20 ms at
    /// start and end, light on), release to send: the microphone (<see cref="IVoiceInput"/>, Wit.ai through the Voice SDK
    /// bridge) records while A is held and returns the intent (<see cref="VoiceAskFlow"/>: the light stays on while the
    /// answer is on its way; no answer within 4 s or a failure → I02); without a ready microphone the offline stubs answer
    /// at once. Then <see cref="HintSystem"/> picks the reply. Idle check-ins in the tutorial, the puzzle
    /// and the keepsake scenes. Silent before scene 2, during the memory (its own voice) and after the ending fade.
    /// Focus loss is not a release of A. 0 allocations per frame.
    /// </summary>
    public sealed class FatherRadio : MonoBehaviour
    {
        private const int QueueSize = 8;

        [SerializeField] private InputGatewayAnchor gatewayAnchor;
        [SerializeField] private RadioSpeakerAnchor speakerAnchor;
        [SerializeField] private RadioLineTable lines;
        [SerializeField] private HapticRequestEventChannel hapticRequested;
        [SerializeField] private StringEventChannel radioLineRequested;
        [SerializeField] private StringEventChannel hintContextChanged;
        [SerializeField] private IntEventChannel chapterStateChanged;
        [SerializeField] private VoidEventChannel radioFadeRequested;
        [Tooltip("Microphone bridge (Wit.ai); empty or not ready = the offline stub answers.")]
        [SerializeField] private VoiceInputAnchor voiceAnchor;
        [Tooltip("Longest wait for the speech service after A is released, s; then the hint for the step (I02).")]
        [SerializeField] private float voiceTimeoutSeconds = VoiceAskFlow.DefaultTimeoutSeconds;
        [Tooltip("Static before each line, s.")]
        [SerializeField] private float staticSeconds = 0.35f;
        /// <summary>The push-to-talk click plays on press and on release: kept low (user 2026-12-12, fewer harsh sounds).</summary>
        [SerializeField, Range(0f, 1f)] private float clickVolume = 0.45f;
        /// <summary>The static burst before every line sits under the father's voice, not over it.</summary>
        [SerializeField, Range(0f, 1f)] private float staticVolume = 0.4f;
        [Tooltip("Radio fade-out in the ending, s.")]
        [SerializeField] private float fadeSeconds = 2f;
        [Tooltip("Placeholder length of a line without a clip, s (~8 s answers, 02-gameplay.md §9).")]
        [SerializeField] private float missingClipSeconds = 3f;

        private readonly RadioQueue queue = new RadioQueue(QueueSize);
        private readonly HintSystem hints = new HintSystem(HintRules.Default);
        private readonly StubSpeechToText speech = new StubSpeechToText();
        private readonly StubIntentClassifier classifier = new StubIntentClassifier();
        private ISpeechToText speechToText;
        private IIntentClassifier intentClassifier;
        private LinePicker picker;
        private VoiceAskFlow voiceFlow;
        private int leadInEntry = -1;
        private int lastEntry = -1;
        private int lastVariant;
        private int playingEntry = -1;
        private int playingVariant;
        private float playTimer;
        private bool inStatic;
        private bool buttonWas;
        private bool active;
        private bool checkIns;
        private bool fading;
        private float volume = 1f;

        /// <summary>Hint state (tests).</summary>
        public HintSystem Hints => hints;

        /// <summary>Id of the last line played to the end of its static ("" before the first).</summary>
        public string LastLineId => lastEntry >= 0 && lines != null ? lines.Entry(lastEntry).id : "";

        /// <summary>Lines whose voice started since start (tests, scenario checks).</summary>
        public int LinesPlayed { get; private set; }

        /// <summary>Lines waiting.</summary>
        public int Queued => queue.Count;

        /// <summary>True while a line (static or voice) is playing.</summary>
        public bool IsSpeaking => playTimer > 0f;

        /// <summary>Test seam / offline path: set what an A press "says" when no microphone is ready.</summary>
        public StubSpeechToText Speech => speech;

        /// <summary>Push-to-talk state: idle, recording (A held) or waiting for the speech service (tests, diagnostics).</summary>
        public VoiceAskState VoiceState => voiceFlow != null ? voiceFlow.State : VoiceAskState.Idle;

        private void Awake()
        {
            speechToText = speech;
            intentClassifier = classifier;
            voiceFlow = new VoiceAskFlow(voiceTimeoutSeconds);
            if (lines == null)
            {
                Debug.LogError("FatherRadio: no RadioLineTable; the radio stays silent.", this);
                enabled = false;
                return;
            }
            picker = new LinePicker(lines.Count);
            leadInEntry = lines.Find(RadioIds.RepeatLeadIn);
        }

        private void OnEnable()
        {
            if (radioLineRequested != null)
            {
                radioLineRequested.Raised += Enqueue;
            }
            if (hintContextChanged != null)
            {
                hintContextChanged.Raised += OnContext;
            }
            if (chapterStateChanged != null)
            {
                chapterStateChanged.Raised += OnChapterState;
            }
            if (radioFadeRequested != null)
            {
                radioFadeRequested.Raised += OnFade;
            }
        }

        private void OnDisable()
        {
            if (radioLineRequested != null)
            {
                radioLineRequested.Raised -= Enqueue;
            }
            if (hintContextChanged != null)
            {
                hintContextChanged.Raised -= OnContext;
            }
            if (chapterStateChanged != null)
            {
                chapterStateChanged.Raised -= OnChapterState;
            }
            if (radioFadeRequested != null)
            {
                radioFadeRequested.Raised -= OnFade;
            }
        }

        private void OnChapterState(int value)
        {
            var state = (ChapterState)value;
            // The radio works from scene 2 (02-gameplay.md §9); the memory has its own voice, clear of static, and the
            // radio fades out in the ending.
            active = state >= ChapterState.IntoBoat && state != ChapterState.Memory && state != ChapterState.Title && !fading;
            checkIns = state == ChapterState.IntoBoat || state == ChapterState.Puzzle ||
                       state == ChapterState.FindKeepsake || state == ChapterState.Keepsake;
            if (!active)
            {
                Silence();
            }
        }

        private void OnContext(string context)
        {
            hints.SetStep(context, context == RadioIds.KeepsakeFindContext);
        }

        private void OnFade()
        {
            fading = true;
            active = false;
            CancelVoice();
            queue.Clear();
        }

        /// <summary>Queue a scripted line at the back (oldest dropped when full).</summary>
        public void Enqueue(string id)
        {
            if (!active || lines == null)
            {
                return;
            }
            int entry = lines.Find(id);
            if (entry >= 0)
            {
                queue.PushBack(new RadioItem(entry, -1));
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            RadioSpeaker speaker = speakerAnchor != null ? speakerAnchor.Speaker : null;
            if (fading)
            {
                volume = Mathf.MoveTowards(volume, 0f, dt / Mathf.Max(0.01f, fadeSeconds));
                if (speaker != null)
                {
                    speaker.SetVolume(volume);
                    if (volume <= 0f)
                    {
                        speaker.SetLight(false);
                    }
                }
                return;
            }
            if (!active)
            {
                buttonWas = false;
                return;
            }
            ReadButton(speaker);
            PollVoice(dt, speaker);
            if (checkIns && !IsSpeaking && queue.Count == 0 && hints.Tick(dt))
            {
                Enqueue(RadioIds.CheckIn);
            }
            if (playTimer > 0f)
            {
                playTimer -= dt;
                if (inStatic && playTimer <= 0f)
                {
                    StartVoice(speaker);
                }
                else if (playTimer <= 0f && speaker != null)
                {
                    speaker.SetLight(buttonWas || voiceFlow.State == VoiceAskState.Waiting);
                }
                return;
            }
            // No speaker during a scene change: keep the queue for the next scene's radio.
            if (speaker != null && queue.TryPop(out RadioItem item))
            {
                Play(item, speaker);
            }
        }

        private void ReadButton(RadioSpeaker speaker)
        {
            InputGateway gateway = gatewayAnchor != null ? gatewayAnchor.Gateway : null;
            if (gateway == null || !gateway.HasFocus)
            {
                // Focus loss masks the button: not a release, nothing is asked (a recording is dropped).
                buttonWas = false;
                CancelVoice();
                return;
            }
            bool down = gateway.GetHand(Hand.Right).Primary;
            if (down == buttonWas)
            {
                return;
            }
            buttonWas = down;
            Haptic(0.2f, 0.02f);
            IVoiceInput voice = voiceAnchor != null ? voiceAnchor.Input : null;
            bool offline = false;
            if (down)
            {
                if (voiceFlow.Press(voice != null && voice.Ready))
                {
                    voice.BeginListening();
                }
            }
            else if (voiceFlow.Release())
            {
                if (voice != null)
                {
                    voice.EndListening();
                }
            }
            else
            {
                offline = true;
            }
            if (speaker != null)
            {
                // Light on while recording and while the answer is on its way.
                speaker.SetLight(down || IsSpeaking || voiceFlow.State == VoiceAskState.Waiting);
                if (lines.Click != null && speaker.Source != null)
                {
                    speaker.Source.PlayOneShot(lines.Click, clickVolume);
                }
            }
            if (offline)
            {
                Ask(intentClassifier.Classify(speechToText.LastTranscript()));
            }
        }

        private void PollVoice(float dt, RadioSpeaker speaker)
        {
            if (voiceFlow.State != VoiceAskState.Waiting)
            {
                return;
            }
            IVoiceInput voice = voiceAnchor != null ? voiceAnchor.Input : null;
            VoiceResult result = default;
            bool hasResult = voice != null && voice.TryTakeResult(out result);
            if (!voiceFlow.Tick(dt, hasResult, result, out Intent intent))
            {
                return;
            }
            if (!hasResult && voice != null)
            {
                // Timed out: a late answer must not land on the next question.
                voice.Cancel();
            }
            Ask(intent);
            if (speaker != null && !IsSpeaking && queue.Count == 0)
            {
                speaker.SetLight(false);
            }
        }

        private void CancelVoice()
        {
            if (voiceFlow == null || voiceFlow.State == VoiceAskState.Idle)
            {
                return;
            }
            voiceFlow.Cancel();
            IVoiceInput voice = voiceAnchor != null ? voiceAnchor.Input : null;
            if (voice != null)
            {
                voice.Cancel();
            }
        }

        /// <summary>The player asked (A released, or a test): answer per the hint and intent rules, ahead of scripted lines.</summary>
        public void Ask(Intent intent)
        {
            if (!active || lines == null)
            {
                return;
            }
            RadioReply reply = hints.Ask(intent);
            switch (reply.Kind)
            {
                case ReplyKind.Hint:
                {
                    int entry = lines.FindHint(reply.Step, reply.Level);
                    Front(entry >= 0 ? entry : lines.Find(RadioIds.Intent(Intent.I02WhatNext)), -1);
                    if (reply.Encourage)
                    {
                        Front(lines.Find(RadioIds.Encourage), -1);
                    }
                    break;
                }
                case ReplyKind.Later:
                    Front(lines.Find(RadioIds.Later), -1);
                    break;
                case ReplyKind.Unclear:
                    Front(lines.Find(RadioIds.Unclear), -1);
                    break;
                case ReplyKind.Dizzy:
                    Front(lines.Find(RadioIds.Dizzy), -1);
                    break;
                case ReplyKind.Repeat:
                    // "Say that again" (I18): the lead-in, then the last line itself, same recording.
                    if (lastEntry >= 0)
                    {
                        Front(lastEntry, lastVariant);
                        Front(leadInEntry, 0);
                    }
                    break;
                default:
                    Front(lines.Find(RadioIds.Intent(reply.Intent)), -1);
                    break;
            }
        }

        private void Front(int entry, int variant)
        {
            if (entry >= 0)
            {
                queue.PushFront(new RadioItem(entry, variant));
            }
        }

        private void Play(RadioItem item, RadioSpeaker speaker)
        {
            RadioLineEntry e = lines.Entry(item.Entry);
            int clips = e.clips.Length;
            playingEntry = item.Entry;
            playingVariant = item.Variant >= 0 && item.Variant < clips ? item.Variant : picker.Next(item.Entry, clips);
            inStatic = true;
            playTimer = staticSeconds;
            speaker.SetLight(true);
            if (lines.StaticBurst != null && speaker.Source != null)
            {
                speaker.Source.PlayOneShot(lines.StaticBurst, staticVolume);
            }
        }

        private void StartVoice(RadioSpeaker speaker)
        {
            inStatic = false;
            RadioLineEntry e = lines.Entry(playingEntry);
            AudioClip clip = playingVariant >= 0 && playingVariant < e.clips.Length ? e.clips[playingVariant] : null;
            if (playingEntry != leadInEntry)
            {
                lastEntry = playingEntry;
                lastVariant = playingVariant;
            }
            LinesPlayed++;
            playTimer = clip != null ? clip.length : missingClipSeconds;
            if (speaker != null && speaker.Source != null && clip != null)
            {
                speaker.Source.PlayOneShot(clip);
            }
        }

        private void Silence()
        {
            queue.Clear();
            playTimer = 0f;
            inStatic = false;
            buttonWas = false;
            CancelVoice();
            RadioSpeaker speaker = speakerAnchor != null ? speakerAnchor.Speaker : null;
            if (speaker != null)
            {
                speaker.SetLight(false);
                if (speaker.Source != null)
                {
                    speaker.Source.Stop();
                }
            }
        }

        private void Haptic(float amplitude, float seconds)
        {
            if (hapticRequested != null)
            {
                hapticRequested.Raise(new HapticRequest(Hand.Right, amplitude, seconds));
            }
        }

        /// <summary>Test seam: the chapter state as GameFlow would broadcast it.</summary>
        public void SimulateChapterState(ChapterState value)
        {
            OnChapterState((int)value);
        }
    }
}
