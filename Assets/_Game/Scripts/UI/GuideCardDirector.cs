using MyVrGame.Controls;
using MyVrGame.Core.Events;
using UnityEngine;

namespace MyVrGame.UI
{
    /// <summary>
    /// Shows the guide cards (tab "guide", 06-ui-ux.md "Guide cards") through <see cref="GuideCardQueue"/>: listens to
    /// <c>guideRequested</c> / <c>guideDone</c> (card id), places the card around the player in the rig's frame (so it
    /// rides with the boat), slides it back in front only after a long look away (<see cref="CardFollow"/>), checks
    /// built-in done rules (G01: A held ≥ 1 s then released), and hides it while the game is paused. Game time: a
    /// paused game freezes every card timer. Lives in the persistent scene. Test seams: <see cref="Request"/>,
    /// <see cref="Done"/>, <see cref="Tick"/>.
    /// </summary>
    [DefaultExecutionOrder(220)]
    public sealed class GuideCardDirector : MonoBehaviour
    {
        public const float HoldSeconds = 1f;

        [SerializeField] private GuideCardSet cards;
        [SerializeField] private GuideCardView view;
        [SerializeField] private StringEventChannel guideRequested;
        [SerializeField] private StringEventChannel guideDone;
        [SerializeField] private BoolEventChannel pauseChanged;
        [Tooltip("After a recenter the head moved inside the rig: the card is re-anchored around the new head pose.")]
        [SerializeField] private VoidEventChannel recenterApplied;
        [SerializeField] private InputGatewayAnchor inputAnchor;
        [Tooltip("Centre eye (head) of the rig.")]
        [SerializeField] private Transform head;
        [Tooltip("Rig root: the card is parented here so it moves with the boat.")]
        [SerializeField] private Transform rigRoot;

        private GuideCardQueue queue;
        private readonly CardFollow follow = new CardFollow();
        private readonly HoldReleaseDetector hold = new HoldReleaseDetector(HoldSeconds);
        private int shownCard = -1;
        private Vector3 headAtShow;
        private float cardYaw;
        private bool paused;

        /// <summary>Card on screen, or null.</summary>
        public GuideCardDefinition CurrentCard => queue != null && queue.Current >= 0 ? cards[queue.Current] : null;

        public GuidePhase Phase => queue != null ? queue.Phase : GuidePhase.Hidden;

        public GuideCardView View => view;

        /// <summary>Cards shown this run, in order (pause menu Controls page).</summary>
        public int SeenCount => queue != null ? queue.SeenCount : 0;

        public GuideCardDefinition SeenCard(int i)
        {
            return cards[queue.SeenAt(i)];
        }

        private void Awake()
        {
            int n = cards != null ? cards.Count : 0;
            var timeouts = new float[n];
            for (int i = 0; i < n; i++)
            {
                timeouts[i] = cards[i] != null ? cards[i].TimeoutSeconds : 0f;
            }
            queue = new GuideCardQueue(timeouts);
            if (view != null)
            {
                if (rigRoot != null)
                {
                    view.transform.SetParent(rigRoot, false);
                }
                view.SetAlpha(0f);
            }
        }

        private void OnEnable()
        {
            if (guideRequested != null)
            {
                guideRequested.Raised += OnRequested;
            }
            if (guideDone != null)
            {
                guideDone.Raised += Done;
            }
            if (pauseChanged != null)
            {
                pauseChanged.Raised += OnPauseChanged;
            }
            if (recenterApplied != null)
            {
                recenterApplied.Raised += OnRecentered;
            }
        }

        private void OnDisable()
        {
            if (guideRequested != null)
            {
                guideRequested.Raised -= OnRequested;
            }
            if (guideDone != null)
            {
                guideDone.Raised -= Done;
            }
            if (pauseChanged != null)
            {
                pauseChanged.Raised -= OnPauseChanged;
            }
            if (recenterApplied != null)
            {
                recenterApplied.Raised -= OnRecentered;
            }
        }

        /// <summary>Ask for card <paramref name="id"/>; <paramref name="force"/> shows a seen card again (hint level 3).</summary>
        public bool Request(string id, bool force)
        {
            return cards != null && queue.Request(cards.IndexOf(id), force);
        }

        /// <summary>The action card <paramref name="id"/> teaches was done.</summary>
        public void Done(string id)
        {
            if (cards != null)
            {
                queue.Done(cards.IndexOf(id));
            }
        }

        /// <summary>New run (New Journey): every card can show again; the Controls page empties.</summary>
        public void ResetRun()
        {
            queue.ResetRun();
            shownCard = -1;
            hold.Reset();
            follow.Reset();
            if (view != null)
            {
                view.SetAlpha(0f);
            }
        }

        private void OnRequested(string id)
        {
            Request(id, false);
        }

        private void OnPauseChanged(bool value)
        {
            paused = value;
            // A button held across a pause must not count as one long hold.
            hold.Reset();
        }

        private void OnRecentered()
        {
            if (shownCard >= 0)
            {
                headAtShow = HeadLocal();
                cardYaw = HeadYawLocal() + cards[shownCard].YawOffsetDegrees;
                follow.Reset();
            }
        }

        private void LateUpdate()
        {
            Tick(Time.deltaTime);
        }

        /// <summary>One update with <paramref name="deltaTime"/> of game time (LateUpdate; tests call it directly).</summary>
        public void Tick(float deltaTime)
        {
            if (paused)
            {
                if (view != null)
                {
                    view.SetAlpha(0f);
                }
                return;
            }
            queue.Tick(deltaTime);
            if (queue.Current != shownCard)
            {
                shownCard = queue.Current;
                if (shownCard >= 0)
                {
                    Begin(cards[shownCard]);
                }
            }
            if (shownCard >= 0)
            {
                CheckDoneRule(cards[shownCard], deltaTime);
                Place(cards[shownCard], deltaTime);
            }
            if (view != null)
            {
                view.SetAlpha(queue.Alpha);
            }
        }

        private void Begin(GuideCardDefinition card)
        {
            if (view != null)
            {
                view.Show(card);
            }
            headAtShow = HeadLocal();
            cardYaw = HeadYawLocal() + card.YawOffsetDegrees;
            follow.Reset();
            hold.Reset();
        }

        private void CheckDoneRule(GuideCardDefinition card, float deltaTime)
        {
            if (card.DoneRule != GuideDoneRule.RightPrimaryHoldRelease)
            {
                return;
            }
            InputGateway gateway = inputAnchor != null ? inputAnchor.Gateway : null;
            bool held = gateway != null && gateway.GetHand(Hand.Right).Primary;
            if (hold.Update(held, deltaTime))
            {
                queue.Done(shownCard);
            }
        }

        private void Place(GuideCardDefinition card, float deltaTime)
        {
            if (view == null)
            {
                return;
            }
            // After looking away, return to the card's own side of the view, never over the central work area.
            cardYaw = follow.Update(cardYaw, HeadYawLocal() + card.YawOffsetDegrees, deltaTime);
            Vector3 position = PanelPlacement.AroundHead(headAtShow, cardYaw, card.Distance, card.DegreesBelowEye);
            Quaternion rotation = Quaternion.LookRotation(position - headAtShow, Vector3.up);
            view.transform.SetLocalPositionAndRotation(position, rotation);
        }

        private Vector3 HeadLocal()
        {
            if (head == null)
            {
                return Vector3.zero;
            }
            return rigRoot != null ? rigRoot.InverseTransformPoint(head.position) : head.position;
        }

        private float HeadYawLocal()
        {
            if (head == null)
            {
                return 0f;
            }
            Vector3 f = rigRoot != null ? rigRoot.InverseTransformDirection(head.forward) : head.forward;
            return Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
        }
    }
}
