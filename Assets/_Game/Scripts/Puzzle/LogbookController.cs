using MyVrGame.Controls;
using UnityEngine;

namespace MyVrGame.Puzzle
{
    /// <summary>
    /// The keeper's logbook, a red herring (02-gameplay.md §5, team sheet O13 part C): Grip holds it (its own
    /// <see cref="Grabbable"/>, driven by <see cref="HandGrabber"/>); while it is held, a Trigger press of the OTHER hand
    /// turns one page (left goes back, right goes forward, 0.3 s between turns). A turn plays
    /// the paper sound and a light haptic on the turning hand (0.1 / 15 ms). The pages are art (materials); this class
    /// never touches the lamp puzzle and nothing in the puzzle waits for it. Reads the hand only through
    /// <see cref="InputGateway"/>. 0 allocations per frame.
    /// </summary>
    // After HandGrabber (default order 0): a Trigger press that grabs another object this frame is already registered.
    [DefaultExecutionOrder(50)]
    public sealed class LogbookController : MonoBehaviour
    {
        [SerializeField] private Grabbable logbook;
        [SerializeField] private HandGrabber grabber;
        [SerializeField] private InputGatewayAnchor gatewayAnchor;
        [SerializeField] private HapticRequestEventChannel hapticRequested;
        [Tooltip("Renders the open pages; disabled while the cover is closed.")]
        [SerializeField] private Renderer pageRenderer;
        [Tooltip("One material per page (page 1 first).")]
        [SerializeField] private Material[] pageMaterials = new Material[0];
        [SerializeField] private AudioSource sfx;
        [Tooltip("Paper sound (optional until the sound exists).")]
        [SerializeField] private AudioClip pageSound;
        [Tooltip("Feedback matrix: amplitude 0-1, seconds.")]
        [SerializeField] private Vector2 pageHaptic = new Vector2(0.1f, 0.015f);
        [SerializeField] private float minTurnInterval = 0.3f;
        [SerializeField] private float pressThreshold = 0.55f;
        [SerializeField] private float releaseThreshold = 0.35f;

        private PageTurner turner;
        private bool triggerDown;
        private bool armed;

        /// <summary>0 = closed, 1.. = page shown.</summary>
        public int Page => turner != null ? turner.Page : 0;

        private void Awake()
        {
            turner = new PageTurner(Mathf.Max(1, pageMaterials.Length), minTurnInterval);
            Apply();
        }

        private void Update()
        {
            if (Time.timeScale == 0f || logbook == null || !logbook.IsHeld)
            {
                armed = false;
                return;
            }
            InputGateway gateway = gatewayAnchor != null ? gatewayAnchor.Gateway : null;
            if (gateway == null)
            {
                return;
            }
            Hand other = logbook.Holder == Hand.Left ? Hand.Right : Hand.Left;
            HandState state = gateway.GetHand(other);
            if (!state.Tracked)
            {
                armed = false;
                return;
            }
            bool was = triggerDown;
            triggerDown = was ? state.Trigger > releaseThreshold : state.Trigger >= pressThreshold;
            if (!armed)
            {
                // Gripping the book or regaining tracking while holding Trigger cannot turn a page.
                armed = true;
                return;
            }
            if (triggerDown && !was)
            {
                // A Trigger press that just took another object (match, tray, key) is not a page turn.
                if (grabber != null && grabber.Held(other) != null)
                {
                    return;
                }
                // A press at the spine still advances. Read left and right in the held spread's frame.
                bool backward = turner.IsOpen && pageRenderer != null
                    && pageRenderer.transform.InverseTransformPoint(state.Position).x < -0.05f;
                TryTurnPage(other, backward);
            }
        }

        /// <summary>Turn one page as if <paramref name="turningHand"/> pressed Trigger (also the test seam).</summary>
        public bool TryTurnPage(Hand turningHand, bool backward = false)
        {
            if (turner == null || logbook == null || !turner.TryTurn(logbook.IsHeld, Time.time, backward))
            {
                return false;
            }
            Apply();
            if (sfx != null && pageSound != null)
            {
                sfx.PlayOneShot(pageSound);
            }
            if (hapticRequested != null)
            {
                hapticRequested.Raise(new HapticRequest(turningHand, pageHaptic.x, pageHaptic.y));
            }
            return true;
        }

        private void Apply()
        {
            if (pageRenderer == null)
            {
                return;
            }
            int page = turner.Page;
            pageRenderer.enabled = page > 0;
            if (page > 0 && page <= pageMaterials.Length)
            {
                pageRenderer.sharedMaterial = pageMaterials[page - 1];
            }
        }
    }
}
