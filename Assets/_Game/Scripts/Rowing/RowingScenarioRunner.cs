using MyVrGame.Boat;
using MyVrGame.Controls;
using MyVrGame.Water;
using UnityEngine;

namespace MyVrGame.Rowing
{
    /// <summary>
    /// Scene object that rows the boat in real time with a <see cref="RowingScript"/> (02-gameplay.md "Rowing", test
    /// seam): for watching a scripted stroke in the Editor or the headset without holding the controllers. Off by
    /// default; <see cref="Play"/> / <see cref="Stop"/> from a scenario script, or tick <c>playOnStart</c>.
    /// The measured acceptance runs use <see cref="RowingScenarioRig"/> (same script, manual stepping).
    /// </summary>
    [DefaultExecutionOrder(-20)]
    public sealed class RowingScenarioRunner : MonoBehaviour
    {
        [SerializeField] private BoatBody boat;
        [SerializeField] private OarRig oars;
        [SerializeField] private RowingStrokeKind kind = RowingStrokeKind.Normal;
        [Tooltip("One-oar: the oar that rows. Pivot: the side the bow turns to.")]
        [SerializeField] private BoatSide side = BoatSide.Right;
        [SerializeField] private bool playOnStart;

        private RowingScript script;
        private bool playing;
        private bool snapped;
        private MyVrGame.Core.Settings.RowingStyle styleBefore;

        /// <summary>True while the script drives the hands.</summary>
        public bool Playing => playing;

        /// <summary>The running script (stroke index, phase) for scenario checks; null before the first <see cref="Play"/>.</summary>
        public RowingScript Script => script;

        /// <summary>Start rowing with the stroke table's pattern for <paramref name="strokeKind"/>.</summary>
        public void Play(RowingStrokeKind strokeKind, BoatSide strokeSide)
        {
            if (boat == null || oars == null)
            {
                return;
            }
            oars.Initialize();
            if (script == null)
            {
                OarGeometry g = oars.Geometry(Hand.Right);
                script = new RowingScript(oars.Geometry(Hand.Left), g, RowerGeometry.Default(g.Pin.y));
            }
            if (!playing)
            {
                styleBefore = oars.Style;
            }
            // The stroke table's hand paths lower and raise the blades themselves.
            oars.Style = MyVrGame.Core.Settings.RowingStyle.Realistic;
            script.Begin(RowingStroke.For(strokeKind, strokeSide));
            playing = true;
            snapped = false;
        }

        /// <summary>Stop rowing and give the hands back to the controllers.</summary>
        public void Stop()
        {
            if (playing && oars != null)
            {
                oars.Style = styleBefore;
            }
            playing = false;
            if (oars != null)
            {
                oars.StopDriving();
            }
        }

        private void Start()
        {
            if (playOnStart)
            {
                Play(kind, side);
            }
        }

        private void FixedUpdate()
        {
            if (!playing || boat.Body == null)
            {
                return;
            }
            Rigidbody body = boat.Body;
            WaterQuery water = boat.Water;
            Vector3 origin = body.position;
            Quaternion frame = body.rotation;
            Quaternion inverse = Quaternion.Inverse(frame);
            float waterTime = WaterTime.Wrap(Time.fixedTimeAsDouble);
            script.Advance(Time.fixedDeltaTime, Through(Hand.Left, body, origin, frame, inverse, water, waterTime),
                Through(Hand.Right, body, origin, frame, inverse, water, waterTime));
            if (!snapped)
            {
                oars.SnapOars(script.Sweep(Hand.Left), script.Lift(Hand.Left), script.Sweep(Hand.Right), script.Lift(Hand.Right));
                snapped = true;
            }
            oars.DriveHands(origin + frame * script.HandPoint(Hand.Left), origin + frame * script.HandPoint(Hand.Right));
        }

        private Vector3 Through(Hand hand, Rigidbody body, Vector3 origin, Quaternion frame, Quaternion inverse,
            WaterQuery water, float waterTime)
        {
            Vector3 blade = origin + frame * script.BladePoint(hand);
            Vector3 through = body.GetPointVelocity(blade);
            if (water != null)
            {
                water.Sample(blade.x, blade.z, waterTime, out WaterPoint w);
                through -= w.Velocity;
            }
            return inverse * through;
        }
    }
}
