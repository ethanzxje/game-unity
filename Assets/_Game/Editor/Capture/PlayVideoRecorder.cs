using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using MyVrGame.Controls;
using MyVrGame.Core.Flow;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.LowLevel;
using UnityEngine.PlayerLoop;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace MyVrGame.EditorTools.Capture
{
    /// <summary>
    /// Records a Play session of the Editor as a video of what the player's head sees, with the game's sound, without
    /// a headset: <c>tools/video/record-chapter.sh</c> writes a request file, starts the full-chapter PlayMode
    /// scenario and muxes the result. While a request file exists, entering Play mode arms the recorder; while it
    /// records, the frame step is fixed (<see cref="Time.captureFramerate"/>: game time advances exactly 1 / fps per
    /// frame, however long a frame takes to render and encode). From the first frame with an eye camera (and the start fade clearing) every frame is rendered by a mono
    /// camera on the head pose into an ffmpeg pipe, and the frame's audio (<see cref="AudioRenderer"/>) into a raw PCM file.
    /// Head pose = <see cref="InputGateway.HeadPose"/>, so scripted gaze (SimulateHead) is followed. The screen fade
    /// is drawn from <see cref="ScreenFader.Alpha"/>, because the fader quad hangs on the real eye camera and is not
    /// in front of a scripted head. Editor only; never part of gameplay or a build.
    /// </summary>
    [InitializeOnLoad]
    public static class PlayVideoRecorder
    {
        /// <summary>Project-relative request file: its presence arms the recorder for the next Play session.</summary>
        public const string RequestPath = "Temp/play-video.request";
        public const string VideoFile = "video.mp4";
        public const string AudioFile = "audio.f32";
        public const string InfoFile = "capture.info";

        private static PlayVideoRequest request;
        private static bool armed;
        private static bool recording;
        private static int frames;
        private static long audioSampleFrames;
        private static int audioChannels;
        private static Camera eye;
        private static Camera captureCamera;
        private static InputGateway gateway;
        private static readonly System.Collections.Generic.List<Renderer> controllerHands = new();
        private static readonly System.Collections.Generic.List<Renderer> hidden = new();
        private static ScreenFader fader;
        private static MeshRenderer faderRenderer;
        private static RenderTexture target;
        private static Texture2D readback;
        private static Material overlay;
        private static Process ffmpeg;
        private static Stream videoPipe;
        private static FileStream audioOut;
        private static byte[] frameBytes;
        private static byte[] audioBytes = new byte[0];
        private static int searchCountdown;
        private static bool wasMuted;
        private static readonly Stopwatch frameClock = new Stopwatch();
        private static float audioPeak;
        private static int maxPlayingSources;

        static PlayVideoRecorder()
        {
            EditorApplication.playModeStateChanged += OnPlayMode;
            AssemblyReloadEvents.beforeAssemblyReload += Stop;
        }

        /// <summary>"idle", "armed" (waiting for an eye camera) or "recording frames=&lt;n&gt;", for the shell script.</summary>
        public static string Status()
        {
            if (recording)
            {
                return "recording frames=" + frames.ToString(CultureInfo.InvariantCulture);
            }
            return armed ? "armed" : "idle";
        }

        private static void OnPlayMode(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredPlayMode && File.Exists(RequestPath))
            {
                Arm();
            }
            else if (change == PlayModeStateChange.ExitingPlayMode)
            {
                Stop();
            }
        }

        private static void Arm()
        {
            string error = PlayVideoRequest.TryParse(File.ReadAllText(RequestPath), out request);
            if (error != null)
            {
                Debug.LogError("PlayVideoRecorder: " + RequestPath + ": " + error);
                return;
            }
            Directory.CreateDirectory(request.OutDir);
            SetLoopSystem(true);
            armed = true;
            frames = 0;
            audioSampleFrames = 0;
            searchCountdown = 0;
            Debug.Log($"VIDEO armed: {request.Width}x{request.Height} at {request.Fps} fps, fov {request.FieldOfView}, out {request.OutDir}");
        }

        /// <summary>Adds or removes the per-frame step at the end of PostLateUpdate (every transform is final there).</summary>
        private static void SetLoopSystem(bool add)
        {
            PlayerLoopSystem loop = PlayerLoop.GetCurrentPlayerLoop();
            PlayerLoopSystem[] phases = loop.subSystemList;
            for (int i = 0; i < phases.Length; i++)
            {
                if (phases[i].type != typeof(PostLateUpdate))
                {
                    continue;
                }
                var list = new System.Collections.Generic.List<PlayerLoopSystem>(phases[i].subSystemList);
                list.RemoveAll(s => s.type == typeof(PlayVideoRecorder));
                if (add)
                {
                    list.Add(new PlayerLoopSystem { type = typeof(PlayVideoRecorder), updateDelegate = Tick });
                }
                phases[i].subSystemList = list.ToArray();
            }
            loop.subSystemList = phases;
            PlayerLoop.SetPlayerLoop(loop);
        }

        private static void Tick()
        {
            if (!armed || !EditorApplication.isPlaying)
            {
                return;
            }
            try
            {
                if (eye == null && !FindEye())
                {
                    if (!recording)
                    {
                        return;
                    }
                }
                if (!recording)
                {
                    // The game starts behind an opaque fade while its first scene loads: the video starts when the
                    // fade begins to clear, not with seconds of black.
                    if (fader != null && fader.Alpha >= 0.999f)
                    {
                        return;
                    }
                    if (request.StartScene.Length > 0 && !SceneManager.GetSceneByName(request.StartScene).isLoaded)
                    {
                        return;
                    }
                    Begin();
                }
                CaptureFrame();
                CaptureAudio();
                frames++;
                HoldFrame();
                if (request.MaxFrames > 0 && frames >= request.MaxFrames)
                {
                    Stop();
                }
            }
            catch (Exception e)
            {
                Debug.LogError("PlayVideoRecorder stopped: " + e);
                Stop();
            }
        }

        /// <summary>
        /// Keeps a recorded frame at least 1 / fps long in real time. The fades (ScreenFader) and other unscaled-time
        /// code advance by the real frame time, which the fixed capture step does not change: a frame that renders
        /// faster than its game step would make them run slower than the game (seen: an intro cut before the screen
        /// was black). Slower frames are fine: the fader caps its step at 1/30 s.
        /// </summary>
        private static void HoldFrame()
        {
            double step = 1.0 / request.Fps;
            while (frameClock.Elapsed.TotalSeconds < step)
            {
                System.Threading.Thread.Sleep(1);
            }
            frameClock.Restart();
        }

        /// <summary>Looks for the enabled CenterEyeAnchor camera (the rig lives in the persistent scene, loaded after Play starts).</summary>
        private static bool FindEye()
        {
            if (searchCountdown-- > 0)
            {
                return false;
            }
            searchCountdown = 10;
            foreach (Camera c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            {
                if (c.enabled && c != captureCamera && c.name == "CenterEyeAnchor")
                {
                    eye = c;
                }
            }
            if (eye == null)
            {
                return false;
            }
            InputGateway[] gateways = Object.FindObjectsByType<InputGateway>(FindObjectsSortMode.None);
            gateway = gateways.Length > 0 ? gateways[0] : null;
            ScreenFader[] faders = Object.FindObjectsByType<ScreenFader>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            fader = faders.Length > 0 ? faders[0] : null;
            faderRenderer = fader != null ? fader.GetComponent<MeshRenderer>() : null;
            if (captureCamera != null)
            {
                ConfigureCamera();
            }
            return true;
        }

        private static void Begin()
        {
            target = new RenderTexture(request.Width, request.Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
            {
                hideFlags = HideFlags.HideAndDontSave,
            };
            readback = new Texture2D(request.Width, request.Height, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            frameBytes = new byte[request.Width * request.Height * 4];
            overlay = new Material(Shader.Find("Hidden/Internal-Colored")) { hideFlags = HideFlags.HideAndDontSave };
            overlay.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            overlay.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            overlay.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            overlay.SetInt("_ZWrite", 0);
            overlay.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.Always);
            var go = new GameObject("PlayVideoCamera") { hideFlags = HideFlags.HideAndDontSave };
            captureCamera = go.AddComponent<Camera>();
            ConfigureCamera();

            var start = new ProcessStartInfo(request.Ffmpeg, request.FfmpegArguments(Path.Combine(request.OutDir, VideoFile)))
            {
                UseShellExecute = false,
                RedirectStandardInput = true,
                CreateNoWindow = true,
            };
            ffmpeg = Process.Start(start);
            videoPipe = ffmpeg.StandardInput.BaseStream;
            audioOut = new FileStream(Path.Combine(request.OutDir, AudioFile), FileMode.Create, FileAccess.Write);
            audioChannels = ChannelCount(AudioSettings.speakerMode);
            // A muted Game view (the Editor's "Mute Audio") also silences what the AudioRenderer returns. The
            // speakers stay silent anyway while the AudioRenderer runs. Restored in Stop.
            wasMuted = EditorUtility.audioMasterMute;
            EditorUtility.audioMasterMute = false;
            audioPeak = 0f;
            maxPlayingSources = 0;
            PlayVideoGaze.Reset();
            controllerHands.Clear();
            if (gateway != null)
            {
                foreach (string name in new[] { Builders.PlayerRowingVisualBuilder.LeftWristName,
                    Builders.PlayerRowingVisualBuilder.RightWristName })
                {
                    Transform visual = gateway.transform.Find(name);
                    if (visual != null) controllerHands.AddRange(visual.GetComponentsInChildren<Renderer>(true));
                }
            }
            // Fixed frame step only while recording: before that the game runs in real time.
            Time.captureFramerate = request.Fps;
            frameClock.Restart();
            if (!AudioRenderer.Start())
            {
                Debug.LogWarning("PlayVideoRecorder: AudioRenderer.Start failed: the video will have no sound");
            }
            recording = true;
            Debug.Log($"VIDEO recording from game time {Time.time:F2} s");
        }

        private static void ConfigureCamera()
        {
            captureCamera.CopyFrom(eye);
            captureCamera.stereoTargetEye = StereoTargetEyeMask.None;
            captureCamera.targetTexture = target;
            captureCamera.rect = new Rect(0f, 0f, 1f, 1f);
            captureCamera.fieldOfView = request.FieldOfView;
            captureCamera.ResetAspect();
            captureCamera.enabled = false; // rendered by hand, once per captured frame
        }

        private static void CaptureFrame()
        {
            if (eye != null)
            {
                Pose head = gateway != null ? gateway.HeadPose : new Pose(eye.transform.position, eye.transform.rotation);
                // In the lamp room the video camera looks at what the player is working on (PlayVideoGaze).
                head = PlayVideoGaze.Apply(head, Time.deltaTime);
                captureCamera.transform.SetPositionAndRotation(head.position, head.rotation);
            }
            // The fader quad follows the real eye camera: keep it out of this camera and draw the fade from its alpha.
            bool hideFader = faderRenderer != null && !faderRenderer.forceRenderingOff;
            if (hideFader)
            {
                faderRenderer.forceRenderingOff = true;
            }
            // The chapter script poses the head but leaves the simulator controllers parked over the table.
            if (SceneManager.GetSceneByName(ChapterScenes.LampRoom).isLoaded)
            {
                foreach (Renderer r in controllerHands)
                {
                    if (r == null || r.forceRenderingOff) continue;
                    r.forceRenderingOff = true;
                    hidden.Add(r);
                }
            }
            try { captureCamera.Render(); }
            finally
            {
                foreach (Renderer r in hidden) r.forceRenderingOff = false;
                hidden.Clear();
            }
            if (hideFader)
            {
                faderRenderer.forceRenderingOff = false;
            }
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = target;
            float alpha = fader != null ? fader.Alpha : 0f;
            if (alpha > 0.001f)
            {
                DrawFade(alpha);
            }
            readback.ReadPixels(new Rect(0, 0, request.Width, request.Height), 0, 0, false);
            RenderTexture.active = previous;
            NativeArray<byte> raw = readback.GetRawTextureData<byte>();
            NativeArray<byte>.Copy(raw, frameBytes, frameBytes.Length);
            videoPipe.Write(frameBytes, 0, frameBytes.Length);
        }

        /// <summary>Black over the whole frame at the fader's opacity (the fade color is black, 07-comfort.md).</summary>
        private static void DrawFade(float alpha)
        {
            GL.PushMatrix();
            GL.LoadOrtho();
            overlay.SetPass(0);
            GL.Begin(GL.QUADS);
            GL.Color(new Color(0f, 0f, 0f, alpha));
            GL.Vertex3(0f, 0f, 0f);
            GL.Vertex3(0f, 1f, 0f);
            GL.Vertex3(1f, 1f, 0f);
            GL.Vertex3(1f, 0f, 0f);
            GL.End();
            GL.PopMatrix();
        }

        private static void CaptureAudio()
        {
            int sampleFrames = AudioRenderer.GetSampleCountForCaptureFrame();
            if (sampleFrames <= 0)
            {
                return;
            }
            var buffer = new NativeArray<float>(sampleFrames * audioChannels, Allocator.Temp);
            try
            {
                if (!AudioRenderer.Render(buffer))
                {
                    return;
                }
                for (int i = 0; i < buffer.Length; i++)
                {
                    float a = Mathf.Abs(buffer[i]);
                    if (a > audioPeak)
                    {
                        audioPeak = a;
                    }
                }
                if (frames % 30 == 0)
                {
                    int playing = 0;
                    foreach (AudioSource s in Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
                    {
                        if (s.isPlaying)
                        {
                            playing++;
                        }
                    }
                    maxPlayingSources = Mathf.Max(maxPlayingSources, playing);
                }
                int bytes = buffer.Length * sizeof(float);
                if (audioBytes.Length < bytes)
                {
                    audioBytes = new byte[bytes];
                }
                NativeArray<byte>.Copy(buffer.Reinterpret<byte>(sizeof(float)), audioBytes, bytes);
                audioOut.Write(audioBytes, 0, bytes);
                audioSampleFrames += sampleFrames;
            }
            finally
            {
                buffer.Dispose();
            }
        }

        private static int ChannelCount(AudioSpeakerMode mode)
        {
            switch (mode)
            {
                case AudioSpeakerMode.Mono: return 1;
                case AudioSpeakerMode.Stereo: return 2;
                case AudioSpeakerMode.Quad: return 4;
                case AudioSpeakerMode.Surround: return 5;
                case AudioSpeakerMode.Mode5point1: return 6;
                case AudioSpeakerMode.Mode7point1: return 8;
                default: return 2;
            }
        }

        /// <summary>Ends the recording (also called when Play mode ends): closes the pipe and files, writes the info file.</summary>
        public static void Stop()
        {
            if (!armed)
            {
                return;
            }
            armed = false;
            Time.captureFramerate = 0;
            SetLoopSystem(false);
            if (recording)
            {
                recording = false;
                AudioRenderer.Stop();
                EditorUtility.audioMasterMute = wasMuted;
                try
                {
                    videoPipe.Close();
                    if (!ffmpeg.WaitForExit(120000))
                    {
                        ffmpeg.Kill();
                        Debug.LogError("PlayVideoRecorder: ffmpeg did not finish in 120 s");
                    }
                }
                catch (Exception e)
                {
                    Debug.LogError("PlayVideoRecorder: closing ffmpeg: " + e.Message);
                }
                ffmpeg.Dispose();
                audioOut.Dispose();
                File.WriteAllText(Path.Combine(request.OutDir, InfoFile), string.Format(CultureInfo.InvariantCulture,
                    "fps={0}\nframes={1}\naudio_rate={2}\naudio_channels={3}\naudio_sample_frames={4}\naudio_peak={5:0.0000}\nmax_playing_sources={6}\n",
                    request.Fps, frames, AudioSettings.outputSampleRate, audioChannels, audioSampleFrames, audioPeak, maxPlayingSources));
                Debug.Log($"VIDEO stopped: {frames} frames ({frames / (float)request.Fps:F1} s), {audioSampleFrames} audio sample frames");
            }
            if (captureCamera != null)
            {
                Object.DestroyImmediate(captureCamera.gameObject);
            }
            if (target != null)
            {
                Object.DestroyImmediate(target);
            }
            if (readback != null)
            {
                Object.DestroyImmediate(readback);
            }
            if (overlay != null)
            {
                Object.DestroyImmediate(overlay);
            }
            eye = null;
            gateway = null;
            fader = null;
            faderRenderer = null;
        }
    }
}
