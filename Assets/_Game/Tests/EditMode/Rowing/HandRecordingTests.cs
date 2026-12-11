using System;
using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Rowing.Tests
{
    /// <summary>Hand recordings (development tool, 02-gameplay.md "Rowing" test seam): CSV round trip and limits.</summary>
    public sealed class HandRecordingTests
    {
        private static HandSample Sample(int i)
        {
            return new HandSample
            {
                Time = i / 72f,
                LeftPosition = new Vector3(-0.25f, -0.3f + 0.01f * i, 0.4f), LeftRotation = Quaternion.Euler(10f, 20f, 30f),
                LeftGrip = 0.25f, LeftTrigger = 1f, LeftTracked = true,
                RightPosition = new Vector3(0.25f, -0.31f, 0.4f - 0.02f * i), RightRotation = Quaternion.identity,
                RightGrip = 0f, RightTrigger = 0.5f, RightTracked = i % 2 == 0,
                BoatSpeed = 1.25f, BoatYawRate = -2.5f, BoatHeading = 12f,
            };
        }

        [Test]
        public void ToCsv_Parse_RoundTripsEverySample()
        {
            var recording = new HandRecording(8, 1f / 72f);
            for (int i = 0; i < 5; i++)
            {
                recording.Add(Sample(i));
            }

            HandRecording back = HandRecording.Parse(recording.ToCsv());

            Assert.AreEqual(5, back.Count);
            Assert.AreEqual(1f / 72f, back.Step, 1e-7f);
            for (int i = 0; i < 5; i++)
            {
                HandSample a = recording[i], b = back[i];
                Assert.AreEqual(a.Time, b.Time, 1e-4f);
                Assert.AreEqual(0f, (a.LeftPosition - b.LeftPosition).magnitude, 1e-4f);
                Assert.AreEqual(0f, (a.RightPosition - b.RightPosition).magnitude, 1e-4f);
                Assert.AreEqual(0f, Quaternion.Angle(a.LeftRotation, b.LeftRotation), 0.01f);
                Assert.AreEqual(a.LeftGrip, b.LeftGrip, 1e-3f);
                Assert.AreEqual(a.RightTrigger, b.RightTrigger, 1e-3f);
                Assert.AreEqual(a.LeftTracked, b.LeftTracked);
                Assert.AreEqual(a.RightTracked, b.RightTracked);
                Assert.AreEqual(a.BoatSpeed, b.BoatSpeed, 1e-3f);
                Assert.AreEqual(a.BoatYawRate, b.BoatYawRate, 1e-3f);
            }
        }

        [Test]
        public void Add_WhenFull_ReturnsFalseAndKeepsTheCount()
        {
            var recording = new HandRecording(2, 1f / 72f);

            Assert.IsTrue(recording.Add(Sample(0)));
            Assert.IsTrue(recording.Add(Sample(1)));
            Assert.IsFalse(recording.Add(Sample(2)));
            Assert.AreEqual(2, recording.Count);
        }

        [Test]
        public void Parse_WrongHeaderOrColumnCount_Throws()
        {
            Assert.Throws<FormatException>(() => HandRecording.Parse("t,x\n0,1\n"));
            Assert.Throws<FormatException>(() => HandRecording.Parse("# step=0.0138889\n" + HandRecording.Header + "\n0,1,2\n"));
            Assert.Throws<FormatException>(() => HandRecording.Parse(""));
        }
    }
}
