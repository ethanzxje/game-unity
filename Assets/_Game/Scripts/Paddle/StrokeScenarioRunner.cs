using MyVrGame.Boat;
using MyVrGame.Water;
using UnityEngine;

namespace MyVrGame.Paddle
{
    /// <summary>
    /// Scene object that paddles the boat in real time with a <see cref="StrokeScript"/> (02-gameplay.md "Test
    /// seam"): for watching a scripted stroke in the Editor or the headset without holding the controllers. Off by
    /// default; <see cref="Play"/> / <see cref="Stop"/> from a scenario script, or tick <c>playOnStart</c>.
    /// The measured acceptance runs use <see cref="PaddleScenarioRig"/> (same script, manual stepping).
    /// </summary>
    [DefaultExecutionOrder(-20)]
    public sealed class StrokeScenarioRunner : MonoBehaviour
    {
        [SerializeField] private BoatBody boat;
        [SerializeField] private PaddleGrip grip;
        [SerializeField] private StrokeKind kind = StrokeKind.Normal;
        [SerializeField] private BoatSide side = BoatSide.Right;
        [SerializeField] private bool alternate = true;
        [SerializeField] private bool playOnStart;

        private StrokeScript script;
        private bool playing;
        private bool snapped;

        /// <summary>True while the script drives the hands.</summary>
        public bool Playing => playing;

        /// <summary>The running script (stroke index, phase) for scenario checks.</summary>
        public StrokeScript Script => script;

        /// <summary>Start paddling with the stroke table's pattern for <paramref name="strokeKind"/>.</summary>
        public void Play(StrokeKind strokeKind, BoatSide firstSide, bool alternateSides)
        {
            if (script == null)
            {
                script = new StrokeScript(StrokeGeometry.Default);
            }
            StrokeParams pattern = strokeKind == StrokeKind.Hard ? StrokeParams.Hard(firstSide, alternateSides)
                : strokeKind == StrokeKind.Sweep ? StrokeParams.Sweep(firstSide)
                : StrokeParams.Normal(firstSide, alternateSides);
            script.Begin(pattern);
            playing = true;
            snapped = false;
        }

        /// <summary>Stop paddling and give the hands back to the controllers.</summary>
        public void Stop()
        {
            playing = false;
            if (grip != null)
            {
                grip.StopDriving();
            }
        }

        private void Start()
        {
            if (playOnStart)
            {
                Play(kind, side, alternate);
            }
        }

        private void FixedUpdate()
        {
            if (!playing || boat == null || grip == null || boat.Body == null)
            {
                return;
            }
            Rigidbody body = boat.Body;
            WaterQuery water = boat.Water;
            Quaternion frame = Quaternion.Euler(0f, RigPoseMath.Yaw(body.rotation), 0f);
            Vector3 origin = body.position;
            Vector3 blade = origin + frame * script.BladeCenter;
            Vector3 through = body.GetPointVelocity(blade);
            if (water != null)
            {
                water.Sample(blade.x, blade.z, WaterTime.Wrap(Time.fixedTimeAsDouble), out WaterPoint w);
                through -= w.Velocity;
                origin.y = water.Level != null ? water.Level.LevelAt(origin.x, origin.z) : origin.y;
            }
            script.Advance(Time.fixedDeltaTime, Quaternion.Inverse(frame) * through);
            Pose left = new Pose(origin + frame * script.LeftHand.position, frame * script.LeftHand.rotation);
            Pose right = new Pose(origin + frame * script.RightHand.position, frame * script.RightHand.rotation);
            if (!snapped)
            {
                grip.SnapPaddleToHands(left, right);
                snapped = true;
            }
            grip.DriveHands(left, right);
        }
    }
}
