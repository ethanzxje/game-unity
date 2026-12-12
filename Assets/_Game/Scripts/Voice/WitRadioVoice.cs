using System.Collections;
using System.Collections.Generic;
using System.IO;
using Meta.Voice;
using Meta.WitAi;
using Meta.WitAi.Configuration;
using Meta.WitAi.Data.Configuration;
using Meta.WitAi.Data.Intents;
using Meta.WitAi.Json;
using Meta.WitAi.Requests;
using MyVrGame.Radio;
using Oculus.Voice;
using UnityEngine;
using UnityEngine.Networking;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace MyVrGame.Voice
{
    /// <summary>
    /// The microphone of the father's radio (docs/game/radio/README.md): Meta Voice SDK <see cref="AppVoiceExperience"/>
    /// sends the recording to the Wit.ai app, which returns the transcript and its intents in one request. The intent is
    /// then picked by Claude Haiku 5.5 from the transcript (<see cref="ClaudeIntentRequest"/>, user 2026-12-12; needs the
    /// key file <see cref="RadioKeys"/>), else by Wit's own intents (<see cref="IntentResolver"/>), else by the offline
    /// phrase match (<see cref="LocalIntentMatcher"/>) — <see cref="IntentChain"/>. Hold A records (<see cref="BeginListening"/>), release sends; silence
    /// while A is held does not cut the recording (push-to-talk keep-alive = the recording cap). Asks for the Android
    /// microphone permission at start. Lives in the persistent scene and registers in <see cref="VoiceInputAnchor"/>.
    /// </summary>
    [RequireComponent(typeof(AppVoiceExperience))]
    public sealed class WitRadioVoice : MonoBehaviour, IVoiceInput
    {
        [SerializeField] private VoiceInputAnchor anchor;
        [SerializeField] private AppVoiceExperience voice;
        [Tooltip("Wit app (client token only; the server token never enters the repo or the build).")]
        [SerializeField] private WitConfiguration witConfiguration;
        [Tooltip("Longest recording while A is held, s; also the silence allowed before Wit stops listening.")]
        [SerializeField] private float maxRecordingSeconds = 15f;
        [Tooltip("Longest wait for Claude's answer, s; past it Wit's intent or the offline match answers.")]
        [SerializeField] private int claudeTimeoutSeconds = 3;

        private readonly List<IntentCandidate> candidates = new List<IntentCandidate>(8);
        private VoiceServiceRequest request;
        private bool hasResult;
        private VoiceResult result;
        private LocalIntentMatcher localMatcher;
        private string anthropicKey = "";
        private Coroutine classifying;

        /// <summary>True when the key file gave an Anthropic key (Claude classifies the questions).</summary>
        public bool ClaudeReady => anthropicKey.Length > 0;

        /// <summary>Microphone allowed and the Wit app configured with a client token.</summary>
        public bool Ready => voice != null && voice.isActiveAndEnabled && HasToken() && MicrophoneAllowed();

        /// <summary>True between a press and the service's answer (tests, diagnostics).</summary>
        public bool RequestPending => request != null;

        /// <summary>
        /// Builder step: point the voice service at the Wit app with push-to-talk timings. Values are serialized in the
        /// persistent scene, so nothing is set up at run time.
        /// </summary>
        public void ApplyPushToTalkSettings()
        {
            if (voice == null)
            {
                voice = GetComponent<AppVoiceExperience>();
            }
            WitRuntimeConfiguration config = voice.RuntimeConfiguration ?? new WitRuntimeConfiguration();
            config.witConfiguration = witConfiguration;
            config.maxRecordingTime = maxRecordingSeconds;
            config.minKeepAliveTimeInSeconds = maxRecordingSeconds;
            config.minTranscriptionKeepAliveTimeInSeconds = maxRecordingSeconds;
            voice.RuntimeConfiguration = config;
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(voice);
#endif
        }

        private void Awake()
        {
            if (voice == null)
            {
                voice = GetComponent<AppVoiceExperience>();
            }
            localMatcher = new LocalIntentMatcher();
            anthropicKey = LoadAnthropicKey();
        }

        /// <summary>
        /// The key file: the app's persistent data folder (Quest: adb push), else on a PC the user's
        /// <c>~/.config/the-seven-lights/</c>. Read once at boot; the key never enters the repo or the build.
        /// </summary>
        private static string LoadAnthropicKey()
        {
            string key = ReadKey(Path.Combine(Application.persistentDataPath, RadioKeys.FileName));
#if UNITY_EDITOR || UNITY_STANDALONE
            if (key.Length == 0)
            {
                string home = System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile);
                key = ReadKey(Path.Combine(home, ".config", "the-seven-lights", RadioKeys.FileName));
            }
#endif
            return key;
        }

        private static string ReadKey(string path)
        {
            try
            {
                return File.Exists(path) ? RadioKeys.ParseAnthropicKey(File.ReadAllText(path)) : "";
            }
            catch (IOException)
            {
                return "";
            }
            catch (System.UnauthorizedAccessException)
            {
                return "";
            }
        }

        private void OnEnable()
        {
            if (voice != null)
            {
                voice.VoiceEvents.OnComplete.AddListener(OnComplete);
            }
            if (anchor != null)
            {
                anchor.Set(this);
            }
        }

        private void OnDisable()
        {
            if (anchor != null)
            {
                anchor.Clear(this);
            }
            Cancel();
            if (voice != null)
            {
                voice.VoiceEvents.OnComplete.RemoveListener(OnComplete);
            }
        }

        private void Start()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            // Asked once at boot (title screen), not at the first A press in the middle of play.
            if (!Permission.HasUserAuthorizedPermission(Permission.Microphone))
            {
                Permission.RequestUserPermission(Permission.Microphone);
            }
#endif
            if (Debug.isDebugBuild && !HasToken())
            {
                Debug.LogWarning("WitRadioVoice: no Wit client token; the radio uses its offline stub.", this);
            }
            if (Debug.isDebugBuild)
            {
                Debug.Log(ClaudeReady
                    ? "[Radio] Claude classifies the questions (key file found)."
                    : $"[Radio] no {RadioKeys.FileName} in {Application.persistentDataPath}: Wit intents / offline match only.", this);
            }
        }

        public void BeginListening()
        {
            Cancel();
            request = voice != null ? voice.ActivateImmediately(new WitRequestOptions(), new VoiceServiceRequestEvents()) : null;
            if (request == null)
            {
                // Could not start (no microphone, service not ready): answer at once with the fallback.
                Deliver(VoiceResult.Failure, "could not start listening");
            }
        }

        public void EndListening()
        {
            if (request != null && voice != null)
            {
                voice.Deactivate();
            }
        }

        public void Cancel()
        {
            hasResult = false;
            if (classifying != null)
            {
                StopCoroutine(classifying);
                classifying = null;
            }
            VoiceServiceRequest pending = request;
            request = null;
            // Cleared first: the cancel's own OnComplete then belongs to no request and is ignored.
            if (pending != null && pending.IsActive)
            {
                pending.Cancel();
            }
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

        private void OnComplete(VoiceServiceRequest completed)
        {
            if (completed == null || completed != request)
            {
                return;
            }
            request = null;
            VoiceServiceRequestResults results = completed.Results;
            switch (completed.State)
            {
                case VoiceRequestState.Successful:
                {
                    WitResponseNode response = results != null ? results.ResponseData : null;
                    string transcript = results != null && !string.IsNullOrEmpty(results.Transcription)
                        ? results.Transcription
                        : response.GetTranscription();
                    candidates.Clear();
                    WitIntentData[] intents = response != null ? response.GetIntents() : System.Array.Empty<WitIntentData>();
                    for (int i = 0; i < intents.Length; i++)
                    {
                        if (intents[i] != null)
                        {
                            candidates.Add(new IntentCandidate(intents[i].name, intents[i].confidence));
                        }
                    }
                    Intent wit = IntentResolver.Resolve(transcript, candidates);
                    Intent local = localMatcher.Match(transcript);
                    if (ClaudeReady && !string.IsNullOrWhiteSpace(transcript))
                    {
                        classifying = StartCoroutine(AskClaude(transcript, wit, local));
                    }
                    else
                    {
                        Deliver(new VoiceResult(IntentChain.Pick(transcript, Intent.None, wit, local), transcript, false), null);
                    }
                    break;
                }
                case VoiceRequestState.Canceled:
                    // Wit cancels a recording with nothing in it: the father asks again (I17).
                    Deliver(new VoiceResult(Intent.I17Unclear, "", false), null);
                    break;
                default:
                    Deliver(VoiceResult.Failure, results != null ? results.Message : "request failed");
                    break;
            }
        }

        /// <summary>One question to Claude (once per A press, not per frame); any failure falls back to Wit / offline.</summary>
        private IEnumerator AskClaude(string transcript, Intent wit, Intent local)
        {
            Intent claude = Intent.None;
            byte[] body = System.Text.Encoding.UTF8.GetBytes(ClaudeIntentRequest.BuildBody(transcript));
            using (var web = new UnityWebRequest(ClaudeIntentRequest.Url, UnityWebRequest.kHttpVerbPOST))
            {
                web.uploadHandler = new UploadHandlerRaw(body);
                web.downloadHandler = new DownloadHandlerBuffer();
                web.timeout = claudeTimeoutSeconds;
                web.SetRequestHeader("Content-Type", "application/json");
                web.SetRequestHeader("x-api-key", anthropicKey);
                web.SetRequestHeader("anthropic-version", ClaudeIntentRequest.ApiVersion);
                yield return web.SendWebRequest();
                if (web.result == UnityWebRequest.Result.Success)
                {
                    ClaudeIntentRequest.TryParseIntent(web.downloadHandler.text, out claude);
                }
                else if (Debug.isDebugBuild)
                {
                    Debug.LogWarning($"[Radio] Claude request failed: {web.responseCode} {web.error}", this);
                }
            }
            classifying = null;
            Deliver(new VoiceResult(IntentChain.Pick(transcript, claude, wit, local), transcript, false), null);
        }

        private void Deliver(VoiceResult value, string error)
        {
            result = value;
            hasResult = true;
            if (Debug.isDebugBuild)
            {
                // Once per question (not per frame): what the radio heard, for logcat checks on the headset.
                if (value.Failed)
                {
                    Debug.LogWarning($"[Radio] voice failed: {error}", this);
                }
                else
                {
                    Debug.Log($"[Radio] heard \"{value.Transcript}\" -> {value.Intent}", this);
                }
            }
        }

        private bool HasToken()
        {
            return witConfiguration != null && !string.IsNullOrEmpty(witConfiguration.GetClientAccessToken());
        }

        private static bool MicrophoneAllowed()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return Permission.HasUserAuthorizedPermission(Permission.Microphone);
#else
            return Microphone.devices.Length > 0;
#endif
        }
    }
}
