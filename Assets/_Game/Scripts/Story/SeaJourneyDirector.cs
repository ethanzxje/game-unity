using MyVrGame.Boat;
using MyVrGame.Controls;
using MyVrGame.Core.Events;
using MyVrGame.Rowing;
using UnityEngine;

namespace MyVrGame.Story
{
    /// <summary>
    /// Scenes 2–3 bridge (02-gameplay.md §2–4, 03-content.md §2): feeds <see cref="RowingTutorial"/> from the boat, the
    /// oars and the stroke events; requests the father's beats; raises <c>tutorialFinished</c> after ~10 m and
    /// <c>boatDocked</c> when the bow is ≤ 1.5 m from the jetty at ≤ 0.8 m/s (jump haptics 0.3 / 40 ms + 0.5 / 60 ms,
    /// hull-on-wood thud). Never moves the boat. 0 allocations per frame.
    /// </summary>
    public sealed class SeaJourneyDirector : MonoBehaviour
    {
        [SerializeField] private BoatBody boat;
        [SerializeField] private OarRig oars;
        [SerializeField] private StrokeCompletedEventChannel strokeCompleted;
        [SerializeField] private VoidEventChannel tutorialFinished;
        [SerializeField] private VoidEventChannel boatDocked;
        [SerializeField] private StringEventChannel radioLineRequested;
        [SerializeField] private StringEventChannel hintContextChanged;
        [Tooltip("Raised on every stroke that moved the boat: the radio's idle check-in waits while the player rows.")]
        [SerializeField] private VoidEventChannel hintProgress;
        [Tooltip("Guide card request (06-ui-ux.md Guide cards): the card below is asked for when scene 3 starts.")]
        [SerializeField] private StringEventChannel guideRequested;
        [Tooltip("Guide card shown when the tutorial ends and the crossing starts (G01: talk to father).")]
        [SerializeField] private string crossingGuideId = "G01";
        [SerializeField] private HapticRequestEventChannel hapticRequested;
        [SerializeField] private Transform lighthouse;
        [SerializeField] private Transform jetty;
        [SerializeField] private Transform reef;
        [Tooltip("Bow point on the boat (child of the boat body).")]
        [SerializeField] private Transform bow;
        [SerializeField] private float dockDistance = 1.5f;
        [Tooltip("Jetty deck: length from the tip toward the island along the jetty's +Z, and half its width, m.")]
        [SerializeField] private float jettyLength = 10f;
        [SerializeField] private float jettyHalfWidth = 1f;
        [SerializeField] private float dockSpeed = 0.8f;
        [Tooltip("Strokes of both oars this close in time count as one straight stroke, s.")]
        [SerializeField] private float pairWindow = 0.5f;
        [SerializeField] private AudioSource dockSound;
        [Tooltip("Rowing music (scene 3): starts quiet when the tutorial ends, under the waves (05-audio.md Music).")]
        [SerializeField] private AudioSource rowingMusic;

        private RowingTutorial tutorial;
        private DockingCheck docking;
        private Vector3 start;
        private readonly float[] pendingStroke = { -1f, -1f };

        public RowingTutorial Tutorial => tutorial;
        public bool Docked => docking != null && docking.Docked;

        /// <summary>What the tutorial was last fed (scenario checks: the bow's angle to the lighthouse when a line starts).</summary>
        public SeaInput LastInput { get; private set; }

        private void Awake()
        {
            tutorial = new RowingTutorial(SeaRules.Default);
            docking = new DockingCheck(dockDistance, dockSpeed);
            tutorial.Beat += OnBeat;
            tutorial.ContextChanged += OnContext;
            tutorial.Progressed += OnProgressed;
            tutorial.TutorialFinished += OnTutorialFinished;
        }

        private void OnEnable()
        {
            if (strokeCompleted != null)
            {
                strokeCompleted.Raised += OnStroke;
            }
        }

        private void OnDisable()
        {
            if (strokeCompleted != null)
            {
                strokeCompleted.Raised -= OnStroke;
            }
        }

        private void Start()
        {
            start = boat != null ? boat.transform.position : transform.position;
            tutorial.Start();
            // Load the rowing music now (in the background) so starting it at the end of the tutorial cannot hitch.
            if (rowingMusic != null && rowingMusic.clip != null)
            {
                rowingMusic.clip.LoadAudioData();
            }
        }

        private void OnStroke(StrokeCompleted stroke)
        {
            int side = stroke.Side == BoatSide.Left ? 0 : 1;
            int other = 1 - side;
            float now = Time.time;
            if (pendingStroke[other] >= 0f && now - pendingStroke[other] <= pairWindow)
            {
                pendingStroke[other] = -1f;
                tutorial.DoubleStroke();
                return;
            }
            if (pendingStroke[side] >= 0f)
            {
                tutorial.SideStroke();
            }
            pendingStroke[side] = now;
        }

        private void Update()
        {
            // Docked: the first-light line is the last one of the sea; nothing more may queue behind it during the fade.
            if (boat == null || Docked)
            {
                return;
            }
            float now = Time.time;
            for (int i = 0; i < 2; i++)
            {
                if (pendingStroke[i] >= 0f && now - pendingStroke[i] > pairWindow)
                {
                    pendingStroke[i] = -1f;
                    tutorial.SideStroke();
                }
            }
            Vector3 p = boat.transform.position;
            Vector3 forward = boat.transform.forward;
            var input = new SeaInput
            {
                BothOarsHeld = oars == null || (oars.IsHeld(Hand.Left) && oars.IsHeld(Hand.Right)),
                HeadingDegrees = boat.Heading,
                AngleToLighthouse = lighthouse != null ? FlatAngle(forward, lighthouse.position - p) : 0f,
                DistanceRowed = Flat(p - start),
                DistanceToLighthouse = lighthouse != null ? Flat(lighthouse.position - p) : 1000f,
                DistanceToReef = reef != null ? Flat(reef.position - p) : 1000f,
                PositionX = p.x,
                PositionZ = p.z,
            };
            LastInput = input;
            tutorial.Tick(input, Time.deltaTime);

            if (jetty != null)
            {
                Vector3 b = bow != null ? bow.position : p;
                float toJetty = DockingCheck.BowToJetty(b, jetty.position, jetty.forward, jettyLength, jettyHalfWidth);
                if (docking.Update(toJetty, boat.Speed))
                {
                    Dock();
                }
            }
        }

        private void Dock()
        {
            Haptic(0.3f, 0.04f);
            if (dockSound != null)
            {
                dockSound.Play();
            }
            Line(SeaLineIds.Beat(SeaBeat.FirstLight));
            // The jump pulse: GameFlow fades to black (0.5 s) on boatDocked; the pulse lands in the fade.
            Haptic(0.5f, 0.06f);
            if (boatDocked != null)
            {
                boatDocked.Raise();
            }
        }

        private void OnBeat(SeaBeat beat)
        {
            // The original recording assumes the oars are already held. Teach the actual controller binding.
            if (beat == SeaBeat.TakeOars && oars != null && oars.GripToHold && guideRequested != null)
            {
                guideRequested.Raise("G00");
                return;
            }
            Line(SeaLineIds.Beat(beat));
        }

        /// <summary>Tutorial step, turn-around while the bow is away, or the crossing (RowingTutorial.HintContext).</summary>
        private void OnContext(string context)
        {
            if (hintContextChanged != null)
            {
                hintContextChanged.Raise(context);
            }
        }

        private void OnProgressed()
        {
            if (hintProgress != null)
            {
                hintProgress.Raise();
            }
        }

        private void OnTutorialFinished()
        {
            if (rowingMusic != null && !rowingMusic.isPlaying)
            {
                rowingMusic.Play();
            }
            if (guideRequested != null && !string.IsNullOrEmpty(crossingGuideId))
            {
                guideRequested.Raise(crossingGuideId);
            }
            if (tutorialFinished != null)
            {
                tutorialFinished.Raise();
            }
        }

        private void Line(string id)
        {
            if (radioLineRequested != null)
            {
                radioLineRequested.Raise(id);
            }
        }

        private void Haptic(float amplitude, float seconds)
        {
            if (hapticRequested == null)
            {
                return;
            }
            hapticRequested.Raise(new HapticRequest(Hand.Left, amplitude, seconds));
            hapticRequested.Raise(new HapticRequest(Hand.Right, amplitude, seconds));
        }

        private static float Flat(Vector3 v)
        {
            v.y = 0f;
            return v.magnitude;
        }

        private static float FlatAngle(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return a.sqrMagnitude < 1e-8f || b.sqrMagnitude < 1e-8f ? 0f : Vector3.Angle(a, b);
        }
    }
}
