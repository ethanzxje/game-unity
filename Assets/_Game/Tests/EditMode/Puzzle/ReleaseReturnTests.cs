using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Puzzle.Tests
{
    /// <summary>
    /// 02-gameplay.md controls "Let go of a loose object" (user 2026-12-12): a let-go object glides back to its place
    /// in 0.35 s, eased, and lands exactly on it; taking it again stops the glide.
    /// </summary>
    public sealed class ReleaseReturnTests
    {
        private const float Tolerance = 1e-4f;
        private static readonly Pose Start = new Pose(new Vector3(0f, 1.2f, 0.3f), Quaternion.Euler(0f, 90f, 30f));
        private static readonly Pose Home = new Pose(new Vector3(0.1f, 0.76f, 0f), Quaternion.identity);

        [Test]
        public void Step_FullDuration_LandsExactlyHomeAndEnds()
        {
            var glide = new ReleaseReturn();
            glide.Begin(Start, Home, 0.35f);
            Pose p = Start;
            for (int i = 0; i < 40 && glide.Active; i++)
            {
                p = glide.Step(1f / 72f);
            }
            Assert.IsFalse(glide.Active);
            Assert.AreEqual(0f, Vector3.Distance(Home.position, p.position), Tolerance);
            Assert.AreEqual(0f, Quaternion.Angle(Home.rotation, p.rotation), 0.01f);
            Assert.AreEqual(26, Mathf.CeilToInt(0.35f * 72f), "about 26 frames at 72 Hz");
        }

        [Test]
        public void Step_Halfway_EasedMidpoint()
        {
            var glide = new ReleaseReturn();
            glide.Begin(Start, Home, 0.4f);
            Pose p = glide.Step(0.2f);
            Assert.IsTrue(glide.Active);
            Vector3 mid = (Start.position + Home.position) * 0.5f;
            Assert.AreEqual(0f, Vector3.Distance(mid, p.position), Tolerance, "smoothstep(0.5) = 0.5");
            glide.Begin(Start, Home, 0.4f);
            Pose early = glide.Step(0.04f);
            float linear = 0.1f * Vector3.Distance(Start.position, Home.position);
            Assert.Less(Vector3.Distance(Start.position, early.position), linear, "eased: slow start");
        }

        [Test]
        public void Cancel_DuringGlide_StopsIt()
        {
            var glide = new ReleaseReturn();
            glide.Begin(Start, Home, 0.35f);
            glide.Step(0.1f);
            glide.Cancel();
            Assert.IsFalse(glide.Active);
        }

        [Test]
        public void Begin_ZeroSeconds_FirstStepIsHome()
        {
            var glide = new ReleaseReturn();
            glide.Begin(Start, Home, 0f);
            Pose p = glide.Step(0f);
            Assert.IsFalse(glide.Active);
            Assert.AreEqual(0f, Vector3.Distance(Home.position, p.position), Tolerance);
        }
    }
}
