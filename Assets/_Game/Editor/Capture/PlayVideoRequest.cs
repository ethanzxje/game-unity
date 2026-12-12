using System.Globalization;

namespace MyVrGame.EditorTools.Capture
{
    /// <summary>
    /// The settings of one video recording, read from the request file that <c>tools/video/record-chapter.sh</c>
    /// writes for <see cref="PlayVideoRecorder"/>: one <c>key=value</c> per line (out, ffmpeg, fps, width, height,
    /// fov, scene, seconds). Plain data and parsing, no Unity API, so it is covered by EditMode tests.
    /// </summary>
    public sealed class PlayVideoRequest
    {
        /// <summary>Absolute folder the recorder writes into.</summary>
        public string OutDir { get; private set; } = "";

        /// <summary>Path of the ffmpeg executable.</summary>
        public string Ffmpeg { get; private set; } = "ffmpeg";

        /// <summary>Frames per second of the video; game time advances 1 / Fps per frame while recording.</summary>
        public int Fps { get; private set; } = 30;

        public int Width { get; private set; } = 1920;
        public int Height { get; private set; } = 1080;

        /// <summary>Vertical field of view of the video camera, degrees.</summary>
        public float FieldOfView { get; private set; } = 80f;

        /// <summary>Scene that must be loaded before the recording starts (e.g. "LampRoom"); "" = from the start.</summary>
        public string StartScene { get; private set; } = "";

        /// <summary>Length of the recording, s of video; 0 = until Play mode ends.</summary>
        public float MaxSeconds { get; private set; }

        /// <summary>Frames after which the recording ends by itself; 0 = no limit.</summary>
        public int MaxFrames => MaxSeconds > 0f ? (int)System.Math.Ceiling(MaxSeconds * Fps) : 0;

        /// <summary>Parses the request text. Returns null and the request, or an error message.</summary>
        public static string TryParse(string text, out PlayVideoRequest request)
        {
            request = new PlayVideoRequest();
            foreach (string rawLine in (text ?? "").Split('\n'))
            {
                string line = rawLine.Trim();
                if (line.Length == 0 || line[0] == '#')
                {
                    continue;
                }
                int eq = line.IndexOf('=');
                if (eq <= 0)
                {
                    return "line without '=': " + line;
                }
                string key = line.Substring(0, eq).Trim();
                string value = line.Substring(eq + 1).Trim();
                bool ok = true;
                int number = 0;
                float real = 0f;
                switch (key)
                {
                    case "out": request.OutDir = value; break;
                    case "ffmpeg": request.Ffmpeg = value; break;
                    case "fps": ok = TryInt(value, out number); request.Fps = number; break;
                    case "width": ok = TryInt(value, out number); request.Width = number; break;
                    case "height": ok = TryInt(value, out number); request.Height = number; break;
                    case "fov":
                        ok = float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out real);
                        request.FieldOfView = real;
                        break;
                    case "scene": request.StartScene = value; break;
                    case "seconds":
                        ok = float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out real);
                        request.MaxSeconds = real;
                        break;
                    default: return "unknown key: " + key;
                }
                if (!ok)
                {
                    return "not a number: " + line;
                }
            }
            if (request.OutDir.Length == 0)
            {
                return "out is missing";
            }
            if (request.Ffmpeg.Length == 0)
            {
                return "ffmpeg is empty";
            }
            if (request.Fps < 1 || request.Fps > 120)
            {
                return "fps must be 1–120";
            }
            // yuv420p (the pixel format every player reads) needs even sizes.
            if (request.Width < 16 || request.Height < 16 || request.Width % 2 != 0 || request.Height % 2 != 0)
            {
                return "width and height must be even and at least 16";
            }
            if (request.FieldOfView < 20f || request.FieldOfView > 120f)
            {
                return "fov must be 20–120 degrees";
            }
            if (request.MaxSeconds < 0f)
            {
                return "seconds must be 0 (whole run) or more";
            }
            return null;
        }

        private static bool TryInt(string value, out int number)
        {
            return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out number);
        }

        /// <summary>
        /// ffmpeg arguments that read raw RGBA frames from stdin and write an H.264 file. The frames arrive bottom row
        /// first (Unity texture data), hence the vertical flip.
        /// </summary>
        public string FfmpegArguments(string videoPath)
        {
            return string.Format(CultureInfo.InvariantCulture,
                "-y -loglevel error -f rawvideo -pix_fmt rgba -s {0}x{1} -r {2} -i - -vf vflip -an -c:v libx264 -preset veryfast -crf 18 -pix_fmt yuv420p \"{3}\"",
                Width, Height, Fps, videoPath);
        }
    }
}
