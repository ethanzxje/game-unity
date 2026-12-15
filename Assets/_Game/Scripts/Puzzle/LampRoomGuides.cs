using MyVrGame.Core.Events;
using UnityEngine;

namespace MyVrGame.Puzzle
{
    /// <summary>
    /// Thin bridge for the lamp-room guide cards G02–G09 (06-ui-ux.md "Guide cards"; rules in <see cref="PuzzleGuides"/>):
    /// reads the props' held / glow state, the puzzle, the logbook and the keepsake each frame, and raises
    /// <c>guideRequested</c> / <c>guideDone</c> with the card id for the <c>GuideCardDirector</c>. The father's
    /// "wind the key" line is seen on <c>radioLineRequested</c>, his voice on <c>radioSpeaking</c>. 0 allocations per frame.
    /// </summary>
    public sealed class LampRoomGuides : MonoBehaviour
    {
        [SerializeField] private StringEventChannel guideRequested;
        [SerializeField] private StringEventChannel guideDone;
        [SerializeField] private StringEventChannel radioLineRequested;
        [SerializeField] private BoolEventChannel radioSpeaking;

        [SerializeField] private LampPuzzleController puzzle;
        [SerializeField] private KeepsakeController keepsake;
        [SerializeField] private LogbookController logbook;

        [Tooltip("Every object the player can pick up in the lamp room (glow = a hand is near).")]
        [SerializeField] private Grabbable[] grabbables = new Grabbable[0];
        [Tooltip("The matchbox and its tray.")]
        [SerializeField] private Grabbable[] matchbox = new Grabbable[0];
        [SerializeField] private Grabbable mirror;
        [SerializeField] private Grabbable[] rings = new Grabbable[0];
        [SerializeField] private Grabbable lensFrame;
        [SerializeField] private Grabbable logbookGrab;
        [SerializeField] private Grabbable musicBox;
        [SerializeField] private Grabbable musicBoxKey;

        private readonly PuzzleGuides guides = new PuzzleGuides();
        private System.Action<string> onLine;
        private System.Action<bool> onSpeaking;
        private bool windSaid;
        private bool speaking;

        /// <summary>The rules (tests).</summary>
        public PuzzleGuides Guides => guides;

        private void Awake()
        {
            onLine = OnLine;
            onSpeaking = OnSpeaking;
            guides.Requested += OnRequested;
            guides.Done += OnDone;
        }

        private void OnEnable()
        {
            if (radioLineRequested != null)
            {
                radioLineRequested.Raised += onLine;
            }
            if (radioSpeaking != null)
            {
                radioSpeaking.Raised += onSpeaking;
            }
        }

        private void OnDisable()
        {
            if (radioLineRequested != null)
            {
                radioLineRequested.Raised -= onLine;
            }
            if (radioSpeaking != null)
            {
                radioSpeaking.Raised -= onSpeaking;
            }
        }

        private void OnLine(string id)
        {
            if (id == PuzzleLineIds.WindItUp)
            {
                windSaid = true;
            }
        }

        private void OnSpeaking(bool value)
        {
            speaking = value;
        }

        private void OnRequested(string id)
        {
            if (guideRequested != null)
            {
                guideRequested.Raise(id);
            }
        }

        private void OnDone(string id)
        {
            if (guideDone != null)
            {
                guideDone.Raise(id);
            }
        }

        private void Update()
        {
            LampPuzzle p = puzzle != null ? puzzle.Puzzle : null;
            var s = new PuzzleGuideInput
            {
                OpeningLineSaid = p != null && p.Entered,
                RadioSpeaking = speaking,
                HandNearGrabbable = AnyHighlighted(grabbables),
                AnyHeld = AnyHeld(grabbables),
                MatchboxHeld = AnyHeld(matchbox),
                MatchTaken = p != null && p.HasMatch,
                Struck = p != null && p.Strikes > 0,
                MirrorHeld = mirror != null && mirror.IsHeld,
                WickLit = p != null && p.WickLit,
                RingHeld = AnyHeld(rings),
                RingLocked = p != null && p.RingsLocked > 0,
                LensHeld = lensFrame != null && lensFrame.IsHeld,
                Lit = p != null && p.IsLit,
                LogbookHeld = logbookGrab != null && logbookGrab.IsHeld,
                LogbookPage = logbook != null ? logbook.Page : 0,
                WindLineSaid = windSaid,
                MusicBoxHeld = (musicBox != null && musicBox.IsHeld) || (musicBoxKey != null && musicBoxKey.IsHeld),
                KeepsakeOpened = keepsake != null && keepsake.Logic != null && keepsake.Logic.IsOpened,
            };
            guides.Tick(s, Time.deltaTime);
        }

        private static bool AnyHeld(Grabbable[] list)
        {
            for (int i = 0; i < list.Length; i++)
            {
                if (list[i] != null && list[i].IsHeld)
                {
                    return true;
                }
            }
            return false;
        }

        private static bool AnyHighlighted(Grabbable[] list)
        {
            for (int i = 0; i < list.Length; i++)
            {
                if (list[i] != null && list[i].Highlighted)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
