using System.Globalization;
using System.IO;
using System.Text;
using MyVrGame.Boat;
using MyVrGame.Controls;
using MyVrGame.Rowing;
using UnityEditor;
using UnityEngine;

namespace MyVrGame.EditorTools.Recording
{
    /// <summary>
    /// Records the player's real hands while they row in Play mode (Simulator with forwarded controllers, or Link) and
    /// stores them as CSV under <see cref="Folder"/>, for replay in the scripted scenarios
    /// (<c>BoatBuilder.RunScenarios("run=replay:&lt;name&gt;")</c>). From the shell:
    /// <c>unity command script eval --code 'return MyVrGame.EditorTools.Recording.HandRecordingTool.Start("relaxed-1");'</c>
    /// then <c>…HandRecordingTool.Stop();</c>. Editor only.
    /// </summary>
    public static class HandRecordingTool
    {
        public const string Folder = "docs/captures/hand-recordings";

        private static HandRecorder recorder;
        private static string currentName;

        public static string PathOf(string name)
        {
            return Folder + "/" + name + ".csv";
        }

        /// <summary>Start recording both hands (Play mode only) for at most <paramref name="maxSeconds"/>.</summary>
        public static string Start(string name, float maxSeconds = 300f)
        {
            if (!EditorApplication.isPlaying)
            {
                return "FAIL not in Play mode";
            }
            if (string.IsNullOrEmpty(name) || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                return "FAIL bad name";
            }
            if (recorder != null && recorder.Recording)
            {
                return "FAIL already recording " + currentName;
            }
            InputGateway gateway = Object.FindFirstObjectByType<InputGateway>();
            if (gateway == null)
            {
                return "FAIL no InputGateway in the loaded scenes";
            }
            if (recorder == null)
            {
                var go = new GameObject("HandRecorder (dev)") { hideFlags = HideFlags.DontSave };
                recorder = go.AddComponent<HandRecorder>();
            }
            currentName = name;
            recorder.Begin(gateway, Object.FindFirstObjectByType<BoatBody>(), maxSeconds);
            OarRig rig = Object.FindFirstObjectByType<OarRig>();
            return $"recording {name} (max {maxSeconds:F0} s, step {Time.fixedDeltaTime:F5} s, style {(rig != null ? rig.Style.ToString() : "?")})";
        }

        /// <summary>Stop, write the CSV and return a summary of what the hands did.</summary>
        public static string Stop()
        {
            if (recorder == null || recorder.Result == null)
            {
                return "FAIL nothing recorded";
            }
            recorder.End();
            HandRecording r = recorder.Result;
            Directory.CreateDirectory(Folder);
            string path = PathOf(currentName);
            File.WriteAllText(path, r.ToCsv());
            string summary = path + ": " + Summary(r);
            Object.Destroy(recorder.gameObject);
            recorder = null;
            return summary;
        }

        /// <summary>Load a stored recording.</summary>
        public static HandRecording Load(string name)
        {
            return HandRecording.Parse(File.ReadAllText(PathOf(name)));
        }

        /// <summary>Duration, tracking share, how far and how fast each hand moved fore and aft, boat speed.</summary>
        public static string Summary(HandRecording r)
        {
            if (r.Count == 0)
            {
                return "0 samples";
            }
            CultureInfo c = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            sb.Append(r.Count).Append(" samples, ").Append(r.Duration.ToString("F1", c)).Append(" s");
            for (int hand = 0; hand < 2; hand++)
            {
                float minZ = float.MaxValue, maxZ = float.MinValue, minY = float.MaxValue, maxY = float.MinValue, peak = 0f, sumX = 0f;
                int tracked = 0, reversals = 0;
                float lastZ = 0f, lastDirection = 0f;
                for (int i = 0; i < r.Count; i++)
                {
                    HandSample s = r[i];
                    bool isTracked = hand == 0 ? s.LeftTracked : s.RightTracked;
                    if (!isTracked)
                    {
                        continue;
                    }
                    Vector3 p = hand == 0 ? s.LeftPosition : s.RightPosition;
                    if (tracked > 0)
                    {
                        float v = (p.z - lastZ) / r.Step;
                        peak = Mathf.Max(peak, Mathf.Abs(v));
                        float direction = v > 0.1f ? 1f : v < -0.1f ? -1f : lastDirection;
                        if (direction != lastDirection && lastDirection != 0f)
                        {
                            reversals++;
                        }
                        lastDirection = direction;
                    }
                    lastZ = p.z;
                    tracked++;
                    sumX += p.x;
                    minZ = Mathf.Min(minZ, p.z); maxZ = Mathf.Max(maxZ, p.z);
                    minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y);
                }
                sb.Append(hand == 0 ? "; left " : "; right ").Append((100f * tracked / r.Count).ToString("F0", c)).Append(" % tracked");
                if (tracked > 0)
                {
                    sb.Append(", z ").Append(minZ.ToString("F2", c)).Append("..").Append(maxZ.ToString("F2", c))
                        .Append(" m, y ").Append(minY.ToString("F2", c)).Append("..").Append(maxY.ToString("F2", c))
                        .Append(" m, mean x ").Append((sumX / tracked).ToString("F2", c))
                        .Append(" m, peak fore-aft speed ").Append(peak.ToString("F2", c)).Append(" m/s, about ")
                        .Append((reversals / 2f / Mathf.Max(1e-3f, r.Duration) * 60f).ToString("F0", c)).Append(" strokes/min");
                }
            }
            float sum = 0f, max = 0f;
            for (int i = 0; i < r.Count; i++)
            {
                sum += r[i].BoatSpeed;
                max = Mathf.Max(max, r[i].BoatSpeed);
            }
            sb.Append("; boat mean ").Append((sum / r.Count).ToString("F2", c)).Append(" m/s, max ").Append(max.ToString("F2", c))
                .Append(" m/s, heading ").Append(r[0].BoatHeading.ToString("F0", c)).Append(" → ").Append(r[r.Count - 1].BoatHeading.ToString("F0", c)).Append("°");
            return sb.ToString();
        }
    }
}
