using MyVrGame.Boat;
using MyVrGame.Controls;
using UnityEngine;

namespace MyVrGame.Rowing
{
    /// <summary>
    /// Development tool: records both hands from the <see cref="InputGateway"/> at the fixed step into a
    /// <see cref="HandRecording"/> (02-gameplay.md "Rowing", test seam). It is in no scene or prefab: the Editor tool
    /// <c>HandRecordingTool</c> adds it in Play mode while somebody rows, so a shipped game never runs it. The buffer
    /// is allocated once in <see cref="Begin"/>; a step copies one struct (no allocation per frame).
    /// </summary>
    [DefaultExecutionOrder(-15)]
    public sealed class HandRecorder : MonoBehaviour
    {
        private InputGateway gateway;
        private BoatBody boat;
        private HandRecording recording;
        private float startTime;

        /// <summary>True while samples are being taken.</summary>
        public bool Recording { get; private set; }

        /// <summary>What has been recorded so far (null before <see cref="Begin"/>).</summary>
        public HandRecording Result => recording;

        /// <summary>Start recording up to <paramref name="maxSeconds"/> from <paramref name="input"/>; <paramref name="boatBody"/> may be null.</summary>
        public void Begin(InputGateway input, BoatBody boatBody, float maxSeconds)
        {
            gateway = input;
            boat = boatBody;
            float step = Time.fixedDeltaTime;
            recording = new HandRecording(Mathf.CeilToInt(Mathf.Max(1f, maxSeconds) / step), step);
            startTime = Time.fixedTime;
            Recording = gateway != null;
        }

        /// <summary>Stop taking samples; <see cref="Result"/> keeps them.</summary>
        public void End()
        {
            Recording = false;
        }

        private void FixedUpdate()
        {
            if (!Recording || gateway == null)
            {
                return;
            }
            HandState left = gateway.GetHand(Hand.Left);
            HandState right = gateway.GetHand(Hand.Right);
            var sample = new HandSample
            {
                Time = Time.fixedTime - startTime,
                LeftPosition = left.RigLocalPosition, LeftRotation = left.RigLocalRotation, LeftGrip = left.Grip,
                LeftTrigger = left.Trigger, LeftTracked = left.Tracked,
                RightPosition = right.RigLocalPosition, RightRotation = right.RigLocalRotation, RightGrip = right.Grip,
                RightTrigger = right.Trigger, RightTracked = right.Tracked,
            };
            if (boat != null && boat.Body != null)
            {
                sample.BoatSpeed = boat.ForwardSpeed;
                sample.BoatYawRate = boat.YawRate;
                sample.BoatHeading = boat.Heading;
            }
            if (!recording.Add(sample))
            {
                Recording = false; // full
            }
        }
    }
}
