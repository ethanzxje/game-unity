using MyVrGame.Controls;
using MyVrGame.Core.Events;
using UnityEngine;

namespace MyVrGame.Puzzle
{
    /// <summary>
    /// Thin bridge between the lamp-room props and <see cref="LampPuzzle"/> (02-gameplay.md §5): reads the tray slide,
    /// the match against the striker, the mirror's reflected sunlight, ring fits and the lens direction, and answers
    /// with haptics, sounds, father lines (<c>radioLineRequested</c>), the hint context, <c>puzzleStepChanged</c> and
    /// <c>lightIsLit</c>. Test seams <c>Simulate…</c> pose the props the way a player would; the same per-frame checks
    /// then run. 0 allocations per frame.
    /// </summary>
    public sealed class LampPuzzleController : MonoBehaviour
    {
        [SerializeField] private PuzzleTuning tuning;
        [SerializeField] private InputGatewayAnchor gatewayAnchor;
        [SerializeField] private HapticRequestEventChannel hapticRequested;
        [SerializeField] private IntEventChannel puzzleStepChanged;
        [SerializeField] private VoidEventChannel lightIsLit;
        [SerializeField] private StringEventChannel radioLineRequested;
        [SerializeField] private StringEventChannel hintContextChanged;

        [Header("Seat and look target")]
        [Tooltip("Seated eye point: reach and return-to-place are measured from here.")]
        [SerializeField] private Transform seatEye;
        [SerializeField] private float floorY;
        [SerializeField] private Transform table;

        [Header("Steps 1–2: matchbox")]
        [SerializeField] private Grabbable tray;
        [SerializeField] private Grabbable match;
        [SerializeField] private Transform matchHead;
        [Tooltip("Striker strip: local +Z along the strip, local +Y out of the box side.")]
        [SerializeField] private Transform striker;
        [SerializeField] private float strikerHalfLength = 0.035f;
        [SerializeField] private GameObject sparks;

        [Header("Step 3: mirror")]
        [SerializeField] private Grabbable mirror;
        [Tooltip("Mirror face normal = this transform's forward.")]
        [SerializeField] private Transform mirrorFace;
        [Tooltip("Sunlight direction = this transform's forward (the light travels this way).")]
        [SerializeField] private Transform sun;
        [SerializeField] private Transform wick;
        [SerializeField] private Transform lightSpot;
        [SerializeField] private GameObject flame;

        [Header("Steps 4–7: rings and lens")]
        [SerializeField] private Grabbable[] rings = new Grabbable[3];
        [SerializeField] private Transform[] slots = new Transform[3];
        [SerializeField] private Grabbable lensFrame;
        [Tooltip("Direction of the sea from the lamp = this transform's forward.")]
        [SerializeField] private Transform sea;

        [Header("Sounds (placeholders)")]
        [SerializeField] private AudioSource sfx;
        [SerializeField] private AudioClip traySlide;
        [SerializeField] private AudioClip scrape;
        [SerializeField] private AudioClip crackle;
        [SerializeField] private AudioClip clack;
        [SerializeField] private AudioClip lensTurn;

        [Header("Return to place")]
        [SerializeField] private Grabbable[] returnables = new Grabbable[0];

        private readonly RaycastHit[] hits = new RaycastHit[4];
        private LampPuzzle puzzle;
        private StrikeDetector strike;
        private ReturnToPlace[] returners;
        private bool[] ringNear;
        private Vector3 lastHead;
        private bool matchWasHeld;
        private bool lensWasAimed;
        private bool entered;

        /// <summary>The puzzle state (tests, scenarios).</summary>
        public LampPuzzle Puzzle => puzzle;

        private void Awake()
        {
            if (tuning == null)
            {
                Debug.LogError("LampPuzzleController: PuzzleTuning is not assigned; the puzzle is off.", this);
                enabled = false;
                return;
            }
            PuzzleRules rules = tuning != null ? tuning.Rules : PuzzleRules.Default;
            puzzle = new LampPuzzle(rules);
            strike = tuning != null
                ? new StrikeDetector(tuning.strikeDistance, tuning.strikeSpeed, tuning.sparkSeconds)
                : new StrikeDetector(0.02f, 0.3f, 1f);
            returners = new ReturnToPlace[returnables.Length];
            for (int i = 0; i < returners.Length; i++)
            {
                returners[i] = new ReturnToPlace(tuning != null ? tuning.returnToPlaceSeconds : 3f);
            }
            ringNear = new bool[rings.Length];
            puzzle.LineRequested += OnLine;
            puzzle.HintStepChanged += OnStep;
            puzzle.SpotTouchedWick += OnSpotTouched;
            puzzle.WickLitChanged += OnWickLit;
            puzzle.Lit += OnLit;
            for (int i = 0; i < rings.Length; i++)
            {
                if (i >= rules.RingCount && rings[i] != null)
                {
                    rings[i].gameObject.SetActive(false);
                }
            }
            if (flame != null)
            {
                flame.SetActive(false);
            }
            if (sparks != null)
            {
                sparks.SetActive(false);
            }
            if (match != null)
            {
                match.CanGrab = false;
            }
        }

        private void OnEnable()
        {
            for (int i = 0; i < rings.Length; i++)
            {
                if (rings[i] != null)
                {
                    rings[i].Released += OnRingReleased;
                }
            }
            if (match != null)
            {
                match.Grabbed += OnMatchGrabbed;
            }
        }

        private void OnDisable()
        {
            for (int i = 0; i < rings.Length; i++)
            {
                if (rings[i] != null)
                {
                    rings[i].Released -= OnRingReleased;
                }
            }
            if (match != null)
            {
                match.Grabbed -= OnMatchGrabbed;
            }
        }

        private void Start()
        {
            if (hintContextChanged != null)
            {
                hintContextChanged.Raise(PuzzleLineIds.Step(0));
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (!entered && InView(table))
            {
                entered = true;
                puzzle.Enter();
            }
            UpdateMatchbox(dt);
            UpdateMirror(dt);
            UpdateRings();
            UpdateLens();
            UpdateReturns(dt);
        }

        private void UpdateMatchbox(float dt)
        {
            if (tray != null && !puzzle.TrayOpen && tray.SlideOffset >= TrayOpenOffset())
            {
                puzzle.OpenTray();
                Haptic(tray.IsHeld ? tray.Holder : Hand.Left, tuning.trayHaptic);
                Play(traySlide);
                if (match != null)
                {
                    match.CanGrab = true;
                }
            }
            if (match == null || matchHead == null || striker == null)
            {
                return;
            }
            Vector3 head = matchHead.position;
            if (match.IsHeld)
            {
                Vector3 local = striker.InverseTransformPoint(head);
                float distance = Mathf.Abs(local.y);
                if (Mathf.Abs(local.z) > strikerHalfLength || Mathf.Abs(local.x) > 0.02f)
                {
                    distance = float.PositiveInfinity;
                }
                float speed = matchWasHeld && dt > 0f
                    ? Mathf.Abs(Vector3.Dot(head - lastHead, striker.forward)) / dt
                    : 0f;
                if (strike.Update(distance, speed, dt))
                {
                    OnStrike(match.Holder);
                }
            }
            else
            {
                strike.Update(float.PositiveInfinity, 0f, dt);
            }
            if (sparks != null && sparks.activeSelf != strike.SparkActive)
            {
                sparks.SetActive(strike.SparkActive);
            }
            matchWasHeld = match.IsHeld;
            lastHead = head;
        }

        private void OnStrike(Hand hand)
        {
            if (puzzle.Strike())
            {
                Haptic(hand, tuning.strikeHaptic);
                Play(scrape);
            }
        }

        private void UpdateMirror(float dt)
        {
            if (mirrorFace == null || sun == null || wick == null)
            {
                return;
            }
            Vector3 normal = mirrorFace.forward;
            float d = MirrorAim.SpotDistance(mirrorFace.position, normal, sun.forward, wick.position);
            puzzle.MirrorUpdate(d <= tuning.mirrorHitRadius, dt);
            if (lightSpot == null)
            {
                return;
            }
            bool lit = Vector3.Dot(sun.forward, normal) < 0f;
            if (lightSpot.gameObject.activeSelf != lit)
            {
                lightSpot.gameObject.SetActive(lit);
            }
            if (!lit)
            {
                return;
            }
            Vector3 dir = MirrorAim.Reflected(normal, sun.forward);
            Vector3 origin = mirrorFace.position + dir * 0.02f;
            float along = Mathf.Max(0.05f, Vector3.Dot(wick.position - origin, dir));
            Vector3 point = origin + dir * along;
            int n = Physics.RaycastNonAlloc(origin, dir, hits, along + 3f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.PositiveInfinity;
            for (int i = 0; i < n; i++)
            {
                if (hits[i].distance < best && hits[i].distance > along)
                {
                    best = hits[i].distance;
                }
            }
            if (d > tuning.mirrorHitRadius && best < float.PositiveInfinity)
            {
                point = origin + dir * best;
            }
            lightSpot.position = point;
            lightSpot.rotation = Quaternion.LookRotation(-dir);
        }

        private void UpdateRings()
        {
            float near = tuning != null ? tuning.ringNearDistance : 0.05f;
            for (int i = 0; i < rings.Length && i < slots.Length; i++)
            {
                Grabbable r = rings[i];
                if (r == null || !r.IsHeld || slots[i] == null)
                {
                    continue;
                }
                bool isNear = Vector3.Distance(r.transform.position, slots[i].position) <= near;
                if (isNear && !ringNear[i])
                {
                    Haptic(r.Holder, tuning.ringNearHaptic);
                }
                ringNear[i] = isNear;
            }
        }

        private void OnRingReleased(Hand hand, Grabbable ring)
        {
            int i = System.Array.IndexOf(rings, ring);
            if (i < 0 || i >= slots.Length || slots[i] == null)
            {
                return;
            }
            var ringPose = new Pose(ring.transform.position, ring.transform.rotation);
            var slotPose = new Pose(slots[i].position, slots[i].rotation);
            if (!RingFit.Evaluate(ringPose, slotPose, tuning.ringPositionTolerance, tuning.ringAngleTolerance).Fits)
            {
                return;
            }
            ring.CanGrab = false;
            ring.transform.SetParent(slots[i], false);
            ring.transform.localPosition = Vector3.zero;
            ring.transform.localRotation = Quaternion.identity;
            Haptic(hand, tuning.ringLockHaptic);
            Play(clack);
            puzzle.RingLocked(i);
        }

        private void UpdateLens()
        {
            if (lensFrame == null || sea == null)
            {
                return;
            }
            float angle = LensAim.AngleToSea(lensFrame.transform.forward, sea.forward);
            bool aimed = angle <= tuning.lensAngleTolerance;
            if (aimed && !lensWasAimed && lensFrame.IsHeld)
            {
                Haptic(lensFrame.Holder, tuning.lensHaptic);
                Play(lensTurn);
            }
            lensWasAimed = aimed;
            puzzle.LensUpdate(angle);
        }

        private void UpdateReturns(float dt)
        {
            if (seatEye == null)
            {
                return;
            }
            float reach = tuning != null ? tuning.reachRadius : 0.9f;
            Vector3 eye = seatEye.position;
            for (int i = 0; i < returnables.Length; i++)
            {
                Grabbable g = returnables[i];
                if (g == null || !g.CanGrab)
                {
                    continue;
                }
                Vector3 p = g.transform.position;
                bool outOfReach = (p - eye).sqrMagnitude > reach * reach || p.y < floorY + 0.05f;
                if (returners[i].Update(g.IsHeld, outOfReach, dt))
                {
                    g.ReturnHome();
                }
            }
        }

        private bool InView(Transform target)
        {
            InputGateway gateway = gatewayAnchor != null ? gatewayAnchor.Gateway : null;
            if (target == null || gateway == null)
            {
                return false;
            }
            Pose head = gateway.HeadPose;
            Vector3 to = target.position - head.position;
            return to.sqrMagnitude > 1e-6f &&
                   Vector3.Angle(head.rotation * Vector3.forward, to) <= (tuning != null ? tuning.viewAngle : 25f);
        }

        private float TrayOpenOffset()
        {
            return tuning != null ? tuning.trayTravel * tuning.trayOpenFraction : 0.057f;
        }

        private void OnMatchGrabbed(Hand hand, Grabbable g)
        {
            puzzle.TakeMatch();
        }

        private void OnLine(PuzzleLine line)
        {
            if (radioLineRequested != null)
            {
                radioLineRequested.Raise(PuzzleLineIds.Line(line));
            }
        }

        private void OnStep(int step)
        {
            if (puzzleStepChanged != null)
            {
                puzzleStepChanged.Raise(step);
            }
            if (hintContextChanged != null)
            {
                hintContextChanged.Raise(PuzzleLineIds.Step(step));
            }
        }

        private void OnSpotTouched()
        {
            Haptic(mirror != null && mirror.IsHeld ? mirror.Holder : Hand.Right, tuning.wickHaptic);
        }

        private void OnWickLit()
        {
            if (flame != null)
            {
                flame.SetActive(true);
            }
            Play(crackle);
        }

        private void OnLit()
        {
            Haptic(Hand.Left, tuning.litHaptic);
            Haptic(Hand.Right, tuning.litHaptic);
            for (int i = 0; i < rings.Length; i++)
            {
                if (rings[i] != null)
                {
                    rings[i].CanGrab = false;
                }
            }
            if (lensFrame != null)
            {
                lensFrame.CanGrab = false;
            }
            if (lightIsLit != null)
            {
                lightIsLit.Raise();
            }
        }

        private void Haptic(Hand hand, Vector2 spec)
        {
            if (hapticRequested != null)
            {
                hapticRequested.Raise(new HapticRequest(hand, spec.x, spec.y));
            }
        }

        private void Play(AudioClip clip)
        {
            if (sfx != null && clip != null)
            {
                sfx.PlayOneShot(clip);
            }
        }

        // ---- Test seams (scripted scenarios): pose the props as a player would; Update does the rest. ----

        /// <summary>Gaze at the repair table (step 0).</summary>
        public void SimulateLookAtTable()
        {
            entered = true;
            puzzle.Enter();
        }

        /// <summary>Pull the tray to its full travel (step 1).</summary>
        public void SimulateOpenTray()
        {
            if (tray != null)
            {
                tray.SetSlideOffset(tuning.trayTravel);
            }
        }

        /// <summary>Take a match (step 1; refused while the tray is closed, like the real grab).</summary>
        public bool SimulateTakeMatch()
        {
            return match != null && match.CanGrab && puzzle.TakeMatch();
        }

        /// <summary>One strike along the striker (step 2).</summary>
        public void SimulateStrike()
        {
            OnStrike(Hand.Right);
        }

        /// <summary>Turn the mirror so the reflected sunlight rests on the wick (step 3).</summary>
        public void SimulateAimMirrorAtWick()
        {
            if (mirror == null || mirrorFace == null)
            {
                return;
            }
            Vector3 toWick = (wick.position - mirrorFace.position).normalized;
            Vector3 normal = (toWick - sun.forward.normalized).normalized;
            Quaternion faceToRoot = Quaternion.Inverse(mirrorFace.rotation) * mirror.transform.rotation;
            mirror.transform.rotation = Quaternion.LookRotation(normal, Vector3.up) * faceToRoot;
        }

        /// <summary>Set ring <paramref name="index"/> into its groove and let go (steps 4–6).</summary>
        public void SimulatePlaceRing(int index)
        {
            if (index < 0 || index >= rings.Length || rings[index] == null || slots[index] == null)
            {
                return;
            }
            rings[index].transform.SetPositionAndRotation(slots[index].position, slots[index].rotation);
            OnRingReleased(Hand.Right, rings[index]);
        }

        /// <summary>Turn the lens frame so the beam points at the sea (step 7).</summary>
        public void SimulateAimLensAtSea()
        {
            if (lensFrame == null || sea == null)
            {
                return;
            }
            Vector3 f = sea.forward;
            f.y = 0f;
            lensFrame.transform.rotation = Quaternion.LookRotation(f.normalized, Vector3.up);
        }
    }
}
