using System;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace MyVrGame.Rowing
{
    /// <summary>
    /// A recording of the player's hands at the fixed step (development tool, 02-gameplay.md "Rowing", test seam):
    /// made by <see cref="HandRecorder"/> while somebody rows with real controllers, stored as CSV, replayed into
    /// <c>OarRig.DriveHandsRigLocal</c> by the scripted scenarios so tuning runs on real hand motion. Plain C#.
    /// CSV: one header line (<see cref="Header"/>), then one line per step, invariant culture; the first line is
    /// <c># step=&lt;seconds&gt;</c>.
    /// </summary>
    public sealed class HandRecording
    {
        public const string Header =
            "t,lx,ly,lz,lqx,lqy,lqz,lqw,lgrip,ltrigger,ltracked,rx,ry,rz,rqx,rqy,rqz,rqw,rgrip,rtrigger,rtracked,boat_speed,boat_yaw_rate,boat_heading";

        private const int Columns = 24;

        private readonly HandSample[] samples;

        public HandRecording(int capacity, float step)
        {
            samples = new HandSample[Mathf.Max(1, capacity)];
            Step = step;
        }

        /// <summary>Fixed step the samples were taken at, s.</summary>
        public float Step { get; }

        public int Count { get; private set; }
        public int Capacity => samples.Length;
        public float Duration => Count * Step;

        public HandSample this[int index] => samples[index];

        /// <summary>Append a sample; false (and nothing stored) when the recording is full. No allocation.</summary>
        public bool Add(in HandSample sample)
        {
            if (Count >= samples.Length)
            {
                return false;
            }
            samples[Count++] = sample;
            return true;
        }

        public void Clear()
        {
            Count = 0;
        }

        public string ToCsv()
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            var sb = new StringBuilder(Count * 190 + 256);
            sb.Append("# step=").Append(Step.ToString("R", c)).Append('\n').Append(Header).Append('\n');
            for (int i = 0; i < Count; i++)
            {
                HandSample s = samples[i];
                sb.Append(s.Time.ToString("F4", c));
                Hand(sb, s.LeftPosition, s.LeftRotation, s.LeftGrip, s.LeftTrigger, s.LeftTracked, c);
                Hand(sb, s.RightPosition, s.RightRotation, s.RightGrip, s.RightTrigger, s.RightTracked, c);
                sb.Append(',').Append(s.BoatSpeed.ToString("F4", c)).Append(',').Append(s.BoatYawRate.ToString("F3", c))
                    .Append(',').Append(s.BoatHeading.ToString("F3", c)).Append('\n');
            }
            return sb.ToString();
        }

        private static void Hand(StringBuilder sb, Vector3 p, Quaternion q, float grip, float trigger, bool tracked, CultureInfo c)
        {
            sb.Append(',').Append(p.x.ToString("F5", c)).Append(',').Append(p.y.ToString("F5", c)).Append(',').Append(p.z.ToString("F5", c))
                .Append(',').Append(q.x.ToString("F5", c)).Append(',').Append(q.y.ToString("F5", c)).Append(',').Append(q.z.ToString("F5", c))
                .Append(',').Append(q.w.ToString("F5", c)).Append(',').Append(grip.ToString("F3", c)).Append(',').Append(trigger.ToString("F3", c))
                .Append(',').Append(tracked ? '1' : '0');
        }

        /// <summary>Read a recording written by <see cref="ToCsv"/>. Throws <see cref="FormatException"/> on a bad file.</summary>
        public static HandRecording Parse(string csv)
        {
            if (string.IsNullOrEmpty(csv))
            {
                throw new FormatException("Empty hand recording.");
            }
            CultureInfo c = CultureInfo.InvariantCulture;
            string[] lines = csv.Split('\n');
            float step = 1f / 72f;
            int first = 0;
            if (lines[0].StartsWith("# step=", StringComparison.Ordinal))
            {
                step = float.Parse(lines[0].Substring(7).Trim(), c);
                first = 1;
            }
            if (first >= lines.Length || lines[first].Trim() != Header)
            {
                throw new FormatException("Hand recording: header line missing or different.");
            }
            var recording = new HandRecording(lines.Length, step);
            for (int i = first + 1; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0)
                {
                    continue;
                }
                string[] f = line.Split(',');
                if (f.Length != Columns)
                {
                    throw new FormatException($"Hand recording line {i + 1}: {f.Length} columns, expected {Columns}.");
                }
                var s = new HandSample
                {
                    Time = float.Parse(f[0], c),
                    LeftPosition = new Vector3(float.Parse(f[1], c), float.Parse(f[2], c), float.Parse(f[3], c)),
                    LeftRotation = new Quaternion(float.Parse(f[4], c), float.Parse(f[5], c), float.Parse(f[6], c), float.Parse(f[7], c)),
                    LeftGrip = float.Parse(f[8], c), LeftTrigger = float.Parse(f[9], c), LeftTracked = f[10] == "1",
                    RightPosition = new Vector3(float.Parse(f[11], c), float.Parse(f[12], c), float.Parse(f[13], c)),
                    RightRotation = new Quaternion(float.Parse(f[14], c), float.Parse(f[15], c), float.Parse(f[16], c), float.Parse(f[17], c)),
                    RightGrip = float.Parse(f[18], c), RightTrigger = float.Parse(f[19], c), RightTracked = f[20] == "1",
                    BoatSpeed = float.Parse(f[21], c), BoatYawRate = float.Parse(f[22], c), BoatHeading = float.Parse(f[23], c),
                };
                recording.Add(s);
            }
            return recording;
        }
    }
}
