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
    /// bridge) records while A is held and returns the intent (<see cref="VoiceAsker"/>: the light stays on while the
    /// answer is on its way; no answer within 4 s or a failure → I02); without a ready microphone the offline stubs answer
    /// at once. Then <see cref="HintSystem"/> picks the reply. Idle check-ins in the tutorial, the puzzle
    /// and the keepsake scenes; a stroke that moves the boat (<c>hintProgress</c>) counts as progress. While a step
    /// ashore / back in is offered, A belongs to the step (<see cref="PushToTalkGate"/>, user 2026-12-13). One line at a
    /// time, static ≤ 0.35 s; <c>radioSpeaking</c> tells the mix to duck music and ambience (<see cref="SpeakingGate"/>).
    /// Silent before scene 2, during the memory (its own voice) and after the ending fade.
    /// Focus loss is not a release of A. 0 allocations per frame.
    /// </summary>
    public sealed class FatherRadio : MonoBehaviour
    {
        private const int QueueSize = 8;

        /// <summary>Longest static burst before a line, s (goal 2026-12-13: static ≤ 0.35 s).</summary>
        public const float MaxStaticSeconds = 0.35f;

        /// <summary>Silence that ends the ducking, s: shorter gaps (two lines back to back) keep the music down.</summary>
        private const float DuckHoldSeconds = 0.25f;

        [SerializeField] private InputGatewayAnchor gatewayAnchor;
        [SerializeField] private RadioSpeakerAnchor speakerAnchor;
        [SerializeField] private RadioLineTable lines;
        [SerializeField] private HapticRequestEventChannel hapticRequested;
        [SerializeField] private StringEventChannel radioLineRequested;
        [SerializeField] private StringEventChannel hintContextChanged;
        [SerializeField] private IntEventChannel chapterStateChanged;
        [SerializeField] private VoidEventChannel radioFadeRequested;
        [Tooltip("A stroke that moved the boat (SeaJourneyDirector): progress for the idle check-in.")]
        [SerializeField] private VoidEventChannel hintProgress;
        [Tooltip("ShoreController: a step ashore / back in is offered; A then belongs to the step.")]
        [SerializeField] private BoolEventChannel stepOffered;
        [Tooltip("Raised true when a line starts (static included) and false after it, for the mix (RadioMixDucker).")]
        [SerializeField] private BoolEventChannel radioSpeaking;
        [Tooltip("The father's line as a subtitle (text of the recorded language and the voice length).")]
        [SerializeField] private SubtitleEventChannel subtitleRequested;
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
        private VoiceAsker asker;
        private readonly PushToTalkGate pushToTalk = new PushToTalkGate();
        private readonly SpeakingGate speakingGate = new SpeakingGate(DuckHoldSeconds);
        private bool stepIsOffered;
        /// <summary>Frame in which the step stopped being offered: the press that started the step may be read after it.</summary>
        private int stepEndedFrame = -1;
        private bool offlinePress;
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

        /// <summary>Raised with the line id when a line's voice starts (scenario logs of the line order).</summary>
        public event System.Action<string> LineStarted;

        /// <summary>Lines waiting.</summary>
        public int Queued => queue.Count;

        /// <summary>True while a line (static or voice) is playing.</summary>
        public bool IsSpeaking => playTimer > 0f;

        /// <summary>Test seam / offline path: set what an A press "says" when no microphone is ready.</summary>
        public StubSpeechToText Speech => speech;

        /// <summary>Push-to-talk state: idle, recording (A held) or waiting for the speech service (tests, diagnostics).</summary>
        public VoiceAskState VoiceState => asker != null ? asker.State : VoiceAskState.Idle;

        /// <summary>True while the mix is told the father speaks (tests).</summary>
        public bool Ducking => speakingGate.Speaking;

        private void Awake()
        {
            speechToText = speech;
            intentClassifier = classifier;
            asker = new VoiceAsker(voiceTimeoutSeconds);
            staticSeconds = Mathf.Clamp(staticSeconds, 0f, MaxStaticSeconds);
            if (lines == null)
            {
                Debug.LogError("FatherRadio: no RadioLineTable; the radio stays silent.", this);
                enabled = false;
                return;
            }
            picker = new LinePicker(lines.Count);
            leadInEntry = lines.Find(RadioIds.RepeatLeadIn);
        }

        private void Start()
        {
            // Goal 2026-12-13 B8: with no voice input (no Wit asset / Voice SDK object) the mode is Offline; a Wit
            // object logs its own mode (WitRadioVoice.Start).
            if (voiceAnchor == null || voiceAnchor.Input == null)
            {
                Debug.Log(RadioAiModes.LogLine(RadioAiMode.Offline), this);
            }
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
            if (hintProgress != null)
            {
                hintProgress.Raised += OnProgress;
            }
            if (stepOffered != null)
            {
                stepOffered.Raised += OnStepOffered;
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
            if (hintProgress != null)
            {
                hintProgress.Raised -= OnProgress;
            }
            if (stepOffered != null)
            {
                stepOffered.Raised -= OnStepOffered;
            }
            Duck(speakingGate.ForceOff());
        }

        private void OnProgress()
        {
            hints.Progress();
        }

        private void OnStepOffered(bool offered)
        {
            stepIsOffered = offered;
            if (!offered)
            {
                // ShoreController clears the offer in the same frame as the A press that steps; whichever Update runs
                // first, that press still belongs to the step (review 2026-12-13).
                stepEndedFrame = Time.frameCount;
            }
        }

        private void Duck(int change)
        {
            if (change != 0 && radioSpeaking != null)
            {
                radioSpeaking.Raise(change > 0);
            }
        }

        private void OnChapterState(int value)
        {
            var state = (ChapterState)value;
            // The radio works from scene 2 (02-gameplay.md §9); the memory has its own voice, clear of static, and the
            // radio fades out in the ending.
            if (RadioActivity.StartsNewRun(state) && fading)
            {
                // A new run after credits: undo the ending's fade (review 2026-12-14: the radio stayed silent).
                fading = false;
                volume = 1f;
                RadioSpeaker speaker = speakerAnchor != null ? speakerAnchor.Speaker : null;
                if (speaker != null)
                {
                    speaker.SetVolume(1f);
                }
            }
            if (RadioActivity.StartsNewRun(state))
            {
                hints.SetStep("", false);
                lastEntry = -1;
            }
            active = RadioActivity.IsActive(state, fading);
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
            Duck(speakingGate.ForceOff());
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
                pushToTalk.Reset();
                return;
            }
            ReadButton(speaker);
            PollVoice(dt, speaker);
            Duck(speakingGate.Update(IsSpeaking, dt));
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
                    speaker.SetLight(buttonWas || asker.State == VoiceAskState.Waiting);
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
                pushToTalk.Reset();
                CancelVoice();
                return;
            }
            bool stepNow = stepIsOffered || stepEndedFrame == Time.frameCount;
            PushEdge edge = pushToTalk.Read(gateway.GetHand(Hand.Right).Primary, stepNow);
            if (edge == PushEdge.None)
            {
                return;
            }
            bool down = edge == PushEdge.Press;
            buttonWas = down;
            Haptic(0.2f, 0.02f);
            IVoiceInput voice = voiceAnchor != null ? voiceAnchor.Input : null;
            // A press without a ready microphone records nothing; its release answers from the offline stub. A press
            // while an answer is still on its way is ignored (one question at a time).
            bool offline = false;
            if (down)
            {
                offlinePress = !asker.Press(voice) && asker.State == VoiceAskState.Idle;
            }
            else if (!asker.Release(voice))
            {
                offline = offlinePress;
                offlinePress = false;
            }
            if (speaker != null)
            {
                // Light on while recording and while the answer is on its way.
                speaker.SetLight(down || IsSpeaking || asker.State == VoiceAskState.Waiting);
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
            IVoiceInput voice = voiceAnchor != null ? voiceAnchor.Input : null;
            if (!asker.Poll(dt, voice, out Intent intent))
            {
                return;
            }
            Ask(intent);
            if (speaker != null && !IsSpeaking && queue.Count == 0)
            {
                speaker.SetLight(false);
            }
        }

        private void CancelVoice()
        {
            if (asker == null)
            {
                return;
            }
            asker.Cancel(voiceAnchor != null ? voiceAnchor.Input : null);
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
            // The voice starts when the burst has ended (an imported clip can be a block longer than its source).
            playTimer = lines.StaticBurst != null ? Mathf.Max(staticSeconds, lines.StaticBurst.length) : staticSeconds;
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
            LineStarted?.Invoke(e.id);
            playTimer = clip != null ? clip.length : missingClipSeconds;
            if (subtitleRequested != null)
            {
                subtitleRequested.Raise(new Subtitle(SubtitleText(e, playingVariant), playTimer));
            }
            if (speaker != null && speaker.Source != null && clip != null)
            {
                speaker.Source.PlayOneShot(clip);
            }
        }

        /// <summary>
        /// Subtitle text of a recording: the English wording, the language the lines are recorded in (05-audio.md Voice
        /// production; the Vietnamese script is kept in <c>text</c> until the voice language is decided).
        /// </summary>
        public static string SubtitleText(RadioLineEntry e, int variant)
        {
            string[] t = e.textEn != null && e.textEn.Length > 0 ? e.textEn : e.text;
            if (t == null || t.Length == 0)
            {
                return "";
            }
            return t[variant >= 0 && variant < t.Length ? variant : 0];
        }

        private void Silence()
        {
            queue.Clear();
            playTimer = 0f;
            inStatic = false;
            buttonWas = false;
            pushToTalk.Reset();
            CancelVoice();
            Duck(speakingGate.ForceOff());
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
