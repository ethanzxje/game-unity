using MyVrGame.EditorTools.Capture;
using NUnit.Framework;

namespace MyVrGame.EditorTools.Tests
{
    /// <summary>
    /// The request file of the video recorder (tools/video/record-chapter.sh → PlayVideoRecorder): defaults, every
    /// key, and the values that would make ffmpeg or the camera fail are refused with a message.
    /// </summary>
    public sealed class PlayVideoRequestTests
    {
        [Test]
        public void TryParse_OnlyOut_UsesDefaults()
        {
            string error = PlayVideoRequest.TryParse("out=/tmp/v\n", out PlayVideoRequest request);

            Assert.IsNull(error);
            Assert.AreEqual("/tmp/v", request.OutDir);
            Assert.AreEqual("ffmpeg", request.Ffmpeg);
            Assert.AreEqual(30, request.Fps);
            Assert.AreEqual(1920, request.Width);
            Assert.AreEqual(1080, request.Height);
            Assert.AreEqual(80f, request.FieldOfView, 0.001f);
            Assert.AreEqual(0, request.MaxFrames, "no length given: record until Play mode ends");
            Assert.AreEqual("", request.StartScene, "no scene given: record from the start");
        }

        [Test]
        public void MaxFrames_SecondsGiven_RoundsUpToWholeFrames()
        {
            PlayVideoRequest.TryParse("out=/v\nfps=30\nseconds=2.51\n", out PlayVideoRequest request);

            Assert.AreEqual(76, request.MaxFrames);
        }

        [Test]
        public void TryParse_AllKeysWithCommentsAndBlankLines_ReadsEveryValue()
        {
            string text = "# request\n\nout = /a b/c\r\nffmpeg=/opt/homebrew/bin/ffmpeg\nfps=60\nwidth=1280\nheight=720\nfov=92.5\nscene=LampRoom\n";

            string error = PlayVideoRequest.TryParse(text, out PlayVideoRequest request);

            Assert.IsNull(error);
            Assert.AreEqual("/a b/c", request.OutDir);
            Assert.AreEqual("/opt/homebrew/bin/ffmpeg", request.Ffmpeg);
            Assert.AreEqual(60, request.Fps);
            Assert.AreEqual(1280, request.Width);
            Assert.AreEqual(720, request.Height);
            Assert.AreEqual(92.5f, request.FieldOfView, 0.001f);
            Assert.AreEqual("LampRoom", request.StartScene);
        }

        [TestCase("fps=30\n", "out is missing")]
        [TestCase("out=/v\nfps=0\n", "fps must be 1–120")]
        [TestCase("out=/v\nfps=abc\n", "not a number: fps=abc")]
        [TestCase("out=/v\nwidth=1921\n", "width and height must be even and at least 16")]
        [TestCase("out=/v\nfov=150\n", "fov must be 20–120 degrees")]
        [TestCase("out=/v\nseconds=-1\n", "seconds must be 0 (whole run) or more")]
        [TestCase("out=/v\ncolour=red\n", "unknown key: colour")]
        [TestCase("out=/v\nfps\n", "line without '=': fps")]
        public void TryParse_BadRequest_ReturnsTheReason(string text, string expected)
        {
            string error = PlayVideoRequest.TryParse(text, out _);

            Assert.AreEqual(expected, error);
        }

        // 02-gameplay.md §5: tray + match, two strikes of the damp match, mirror, three rings, lens, light.
        [TestCase(false, 0, false, false, false, PlayVideoGaze.GazeFocus.Matchbox)]
        [TestCase(true, 1, false, false, false, PlayVideoGaze.GazeFocus.Strike)]
        [TestCase(true, 2, false, false, false, PlayVideoGaze.GazeFocus.Mirror)]
        [TestCase(true, 2, true, false, false, PlayVideoGaze.GazeFocus.Ring)]
        [TestCase(true, 2, true, true, false, PlayVideoGaze.GazeFocus.Lens)]
        [TestCase(true, 2, true, true, true, PlayVideoGaze.GazeFocus.Beam)]
        public void FocusFor_PuzzleState_IsTheObjectOfTheCurrentStep(bool hasMatch, int strikes, bool wickLit, bool ringsDone, bool lit,
            PlayVideoGaze.GazeFocus expected)
        {
            Assert.AreEqual(expected, PlayVideoGaze.FocusFor(hasMatch, strikes, wickLit, ringsDone, lit));
        }

        [TestCase(0f, false)]
        [TestCase(2.9f, false)]
        [TestCase(3.1f, true)]
        [TestCase(5.2f, false)]
        public void LooksAtGoal_GlanceCycle_ThreeSecondsOnTheObjectThenTwoOnItsGoal(float seconds, bool expected)
        {
            Assert.AreEqual(expected, PlayVideoGaze.LooksAtGoal(seconds));
        }

        [Test]
        public void FfmpegArguments_Request_ReadsRawFramesAtItsSizeAndRateAndFlipsThem()
        {
            PlayVideoRequest.TryParse("out=/v\nfps=36\nwidth=1280\nheight=720\n", out PlayVideoRequest request);

            string args = request.FfmpegArguments("/v/video.mp4");

            StringAssert.Contains("-f rawvideo -pix_fmt rgba -s 1280x720 -r 36 -i -", args);
            StringAssert.Contains("-vf vflip", args);
            StringAssert.EndsWith("\"/v/video.mp4\"", args);
        }
    }
}
