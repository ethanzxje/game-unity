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
        [Tooltip("Fallback eye point when no head is tracked (tests): reach and return-to-place are measured from the player's head, " +
                 "which is the input gateway's head pose; the player stands and walks in the lamp room.")]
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

        [Header("Steps 4–7: lens panels and lens (random 3 of N each load)")]
        [Tooltip("The 3 loose panels on the tray; each is bound at load to one randomly picked socket.")]
        [SerializeField] private Grabbable[] rings = new Grabbable[3];
        [Tooltip("Where loose panel i lies on the tray (pose = its home).")]
        [SerializeField] private Transform[] trayHomes = new Transform[3];
        [Tooltip("Every socket a panel may be taken from (centre of the panel, +Z outward, +Y up).")]
        [SerializeField] private Transform[] sockets = new Transform[0];
        [Tooltip("The fixed glass panel of each socket (same index); the picked ones are hidden at load.")]
        [SerializeField] private Transform[] socketGlass = new Transform[0];
        [Tooltip("Faint preview of each loose panel on its socket, shown while that panel is held in the capture zone.")]
        [SerializeField] private GameObject[] ringGhosts = new GameObject[3];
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
        private bool[] ringLocked;
        private bool[] ringArmed;
        private Transform[] ringParent;
        private int[] returnableRing;
        private bool[] ringSliding;
        private float[] ringSlideTime;
        private Pose[] ringSlideFrom;
        private Hand[] ringSlideHand;
        private Transform[] slots;
        private Transform[] slotGlass;
        private MeshFilter[] slotMesh;
        private Vector3[] socketCentres;
        private Vector3[] socketNormals;
        private bool[] socketFree;
        private bool[] ghostWanted;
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
            ringLocked = new bool[rings.Length];
            ringArmed = new bool[rings.Length];
            ringParent = new Transform[rings.Length];
            for (int i = 0; i < rings.Length; i++)
            {
                ringArmed[i] = true;
                ringParent[i] = rings[i] != null ? rings[i].transform.parent : null;
            }
            returnableRing = new int[returnables.Length];
            for (int i = 0; i < returnables.Length; i++)
            {
                returnableRing[i] = System.Array.IndexOf(rings, returnables[i]);
            }
            ringSliding = new bool[rings.Length];
            ringSlideTime = new float[rings.Length];
            ringSlideFrom = new Pose[rings.Length];
            ringSlideHand = new Hand[rings.Length];
            socketCentres = new Vector3[rings.Length];
            socketNormals = new Vector3[rings.Length];
            socketFree = new bool[rings.Length];
            ghostWanted = new bool[rings.Length];
            BindPanels(rules.RingCount);
            for (int i = 0; i < ringGhosts.Length; i++)
            {
                if (ringGhosts[i] != null)
                {
                    ringGhosts[i].SetActive(false);
                }
            }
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
                    rings[i].Grabbed += OnRingGrabbed;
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
                    rings[i].Grabbed -= OnRingGrabbed;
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
            UpdateRings(dt);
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

        private RingCaptureZone CaptureZone() => new RingCaptureZone
        {
            Radius = tuning != null ? tuning.ringCaptureRadius : 0.15f,
            MaxAngleDegrees = tuning != null ? tuning.ringCaptureTilt : 180f,
        };

        /// <summary>
        /// Load-time pick (02-gameplay.md §5): chooses which sockets are missing (<see cref="LensPanelPicker"/>), hides
        /// their fixed glass, shows each picked panel's mesh on the loose panel and its ghost, and lays the loose panels
        /// on the tray. Done once, so the per-frame code never allocates.
        /// </summary>
        private void BindPanels(int ringCount)
        {
            slots = new Transform[rings.Length];
            slotGlass = new Transform[rings.Length];
            slotMesh = new MeshFilter[rings.Length];
            int available = Mathf.Min(sockets.Length, socketGlass.Length);
            if (available == 0)
            {
                return;
            }
            var candidates = new LensPanelCandidate[available];
            Vector3 axis = lensFrame != null ? lensFrame.transform.position : Vector3.zero;
            for (int k = 0; k < available; k++)
            {
                Vector3 d = sockets[k].position - axis;
                candidates[k] = new LensPanelCandidate
                {
                    AzimuthDegrees = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg,
                    HeightAboveFloor = sockets[k].position.y - floorY,
                };
            }
            int seed = tuning.panelSeed != 0 ? tuning.panelSeed : System.Environment.TickCount;
            int[] picks = LensPanelPicker.Pick(candidates, Mathf.Min(rings.Length, ringCount), seed,
                tuning.panelMinHeight, tuning.panelMaxHeight, tuning.panelMinSpreadDegrees);
            for (int i = 0; i < picks.Length; i++)
            {
                Transform socket = sockets[picks[i]];
                Transform glass = socketGlass[picks[i]];
                slots[i] = socket;
                MeshFilter source = glass.GetComponent<MeshFilter>();
                slotGlass[i] = glass;
                slotMesh[i] = source;
                ShowMesh(rings[i] != null ? rings[i].transform : null, source, socket, glass);
                if (i < ringGhosts.Length && ringGhosts[i] != null)
                {
                    Transform ghost = ringGhosts[i].transform;
                    ghost.SetParent(socket, false);
                    ghost.localPosition = Vector3.zero;
                    ghost.localRotation = Quaternion.identity;
                    ShowMesh(ghost, source, socket, glass);
                }
                glass.gameObject.SetActive(false);
                if (rings[i] != null && i < trayHomes.Length && trayHomes[i] != null)
                {
                    var home = new Pose(trayHomes[i].position, trayHomes[i].rotation);
                    rings[i].transform.SetPositionAndRotation(home.position, home.rotation);
                    rings[i].SetHome(home);
                }
            }
        }

        /// <summary>
        /// Copy of the panel's mesh as the child "Visual" of <paramref name="root"/>, in the same place against the
        /// socket as the fixed panel has (so a root at the socket's pose shows it exactly where it was).
        /// </summary>
        private static void ShowMesh(Transform root, MeshFilter source, Transform socket, Transform glass)
        {
            if (root == null || source == null)
            {
                return;
            }
            Transform visual = root.Find("Visual");
            if (visual == null)
            {
                return;
            }
            visual.GetComponent<MeshFilter>().sharedMesh = source.sharedMesh;
            visual.localPosition = socket.InverseTransformPoint(glass.position);
            visual.localRotation = Quaternion.Inverse(socket.rotation) * glass.rotation;
            visual.localScale = glass.lossyScale;
        }

        /// <summary>
        /// Nearest free socket within <paramref name="radius"/> of held panel <paramref name="i"/>, or -1 (user 2026-12-12:
        /// any loose panel fits any missing gap). A socket is free while its panel is neither sliding nor locked in it.
        /// </summary>
        private int FreeSocketNear(int i, float radius)
        {
            int n = Mathf.Min(rings.Length, slots.Length);
            for (int j = 0; j < n; j++)
            {
                Transform s = slots[j];
                socketFree[j] = s != null && rings[j] != null && !ringSliding[j] && !ringLocked[j];
                socketCentres[j] = s != null ? s.position : Vector3.zero;
                socketNormals[j] = s != null ? s.forward : Vector3.forward;
            }
            Transform t = rings[i].transform;
            RingCaptureZone zone = CaptureZone();
            return RingStack.NearestFreeSocket(t.position, t.forward, socketCentres, socketNormals, socketFree, n, radius,
                zone.MaxAngleDegrees);
        }

        /// <summary>
        /// Panel <paramref name="i"/> takes socket <paramref name="j"/>: the two loose panels swap sockets (and the meshes
        /// of their gaps), so every index keeps one panel, one socket and one ghost.
        /// </summary>
        private void AssignSocket(int i, int j)
        {
            if (i == j)
            {
                return;
            }
            (slots[i], slots[j]) = (slots[j], slots[i]);
            (slotGlass[i], slotGlass[j]) = (slotGlass[j], slotGlass[i]);
            (slotMesh[i], slotMesh[j]) = (slotMesh[j], slotMesh[i]);
            if (i < ringGhosts.Length && j < ringGhosts.Length)
            {
                (ringGhosts[i], ringGhosts[j]) = (ringGhosts[j], ringGhosts[i]);
            }
            ShowMesh(rings[i].transform, slotMesh[i], slots[i], slotGlass[i]);
            if (rings[j] != null)
            {
                ShowMesh(rings[j].transform, slotMesh[j], slots[j], slotGlass[j]);
            }
        }

        private void UpdateRings(float dt)
        {
            float slideSeconds = tuning != null ? tuning.ringSlideSeconds : 0.3f;
            float capture = tuning != null ? tuning.ringCaptureRadius : 0.15f;
            float preview = tuning != null ? Mathf.Max(tuning.ringPreviewRadius, capture) : 0.30f;
            int n = Mathf.Min(rings.Length, slots.Length);
            for (int j = 0; j < n; j++)
            {
                ghostWanted[j] = false;
            }
            for (int i = 0; i < n; i++)
            {
                Grabbable r = rings[i];
                if (r == null || slots[i] == null)
                {
                    continue;
                }
                if (ringSliding[i])
                {
                    ringSlideTime[i] += dt;
                    var seat = new Pose(slots[i].position, slots[i].rotation);
                    Pose p = RingStack.SlidePose(ringSlideFrom[i], seat, ringSlideTime[i], slideSeconds);
                    r.transform.SetPositionAndRotation(p.position, p.rotation);
                    if (ringSlideTime[i] >= slideSeconds)
                    {
                        LockRing(i);
                    }
                    continue;
                }
                if (r.IsHeld && !ringArmed[i])
                {
                    // Just pulled out of its gap: no capture until it has left the capture distance of every free gap,
                    // or it would be taken straight back in.
                    ringArmed[i] = FreeSocketNear(i, capture) < 0;
                    ringNear[i] = false;
                    continue;
                }
                int near = r.IsHeld ? FreeSocketNear(i, preview) : -1;
                bool isNear = near >= 0;
                if (isNear && !ringNear[i] && tuning != null)
                {
                    Haptic(r.Holder, tuning.ringNearHaptic);
                }
                ringNear[i] = isNear;
                if (!isNear)
                {
                    continue;
                }
                if ((socketCentres[near] - r.transform.position).sqrMagnitude <= capture * capture)
                {
                    // Close enough: it leaves the hand and goes in (Released -> OnRingReleased takes it).
                    AssignSocket(i, near);
                    r.EndGrab();
                    continue;
                }
                ghostWanted[near] = true;
            }
            for (int j = 0; j < n && j < ringGhosts.Length; j++)
            {
                bool show = ghostWanted[j] && !ringSliding[j];
                if (ringGhosts[j] != null && ringGhosts[j].activeSelf != show)
                {
                    ringGhosts[j].SetActive(show);
                }
            }
        }

        private void OnRingReleased(Hand hand, Grabbable ring)
        {
            int i = System.Array.IndexOf(rings, ring);
            if (i < 0 || slots == null || i >= slots.Length || ringSliding[i])
            {
                return;
            }
            // Let go next to a gap (also right after pulling it out): it goes (back) in.
            ringArmed[i] = true;
            int j = FreeSocketNear(i, tuning != null ? tuning.ringCaptureRadius : 0.15f);
            if (j < 0)
            {
                return;
            }
            AssignSocket(i, j);
            ring.KeepWhereReleased(); // the gap takes it: no glide back to the tray
            // Taken by its socket: no more grabbing; it slides to the socket pose and locks there (UpdateRings).
            ring.CanGrab = false;
            ringSliding[i] = true;
            ringSlideTime[i] = 0f;
            ringSlideFrom[i] = new Pose(ring.transform.position, ring.transform.rotation);
            ringSlideHand[i] = hand;
            ringNear[i] = false;
            if (i < ringGhosts.Length && ringGhosts[i] != null)
            {
                ringGhosts[i].SetActive(false);
            }
        }

        private void LockRing(int i)
        {
            ringSliding[i] = false;
            ringLocked[i] = true;
            Grabbable ring = rings[i];
            ring.transform.SetParent(slots[i], true);
            ring.transform.SetPositionAndRotation(slots[i].position, slots[i].rotation);
            Haptic(ringSlideHand[i], tuning.ringLockHaptic);
            Play(clack);
            puzzle.RingLocked(i);
            // A locked panel can be pulled out again until the light is lit (02-gameplay.md §5; OnLit locks everything).
            ring.CanGrab = !puzzle.IsLit;
        }

        /// <summary>
        /// A hand took panel <paramref name="ring"/>: when it sat locked in a gap it comes out (02-gameplay.md §5,
        /// user 2026-12-12: a seated panel can be taken out again), the gap is free again and the step count drops.
        /// </summary>
        private void OnRingGrabbed(Hand hand, Grabbable ring)
        {
            int i = System.Array.IndexOf(rings, ring);
            if (i < 0 || ringLocked == null || !ringLocked[i])
            {
                return;
            }
            if (!puzzle.RingUnlocked(i))
            {
                // Refused (light lit): let go and stay seated, no glide out of the gap.
                ring.CanGrab = false;
                ring.KeepWhereReleased();
                return;
            }
            ringLocked[i] = false;
            ringArmed[i] = false;
            ringNear[i] = false;
            ring.transform.SetParent(ringParent[i], true);
            if (tuning != null)
            {
                Haptic(hand, tuning.ringNearHaptic);
            }
            Play(clack);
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
            InputGateway gateway = gatewayAnchor != null ? gatewayAnchor.Gateway : null;
            if (gateway == null && seatEye == null)
            {
                return;
            }
            float reach = tuning != null ? tuning.reachRadius : 1.2f;
            Vector3 eye = gateway != null ? gateway.HeadPose.position : seatEye.position;
            for (int i = 0; i < returnables.Length; i++)
            {
                Grabbable g = returnables[i];
                int ring = returnableRing[i];
                if (g == null || !g.CanGrab || (ring >= 0 && ringLocked[ring]))
                {
                    continue;
                }
                Vector3 p = g.transform.position;
                bool outOfReach = ReachRules.IsOutOfReach(p, eye, reach, floorY);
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

        /// <summary>Put loose panel <paramref name="index"/> back in its socket and let go (steps 4–6).</summary>
        public void SimulatePlaceRing(int index)
        {
            if (slots == null || index < 0 || index >= rings.Length || rings[index] == null || slots[index] == null)
            {
                return;
            }
            // Released 5 cm out from its socket along the outward normal (inside the capture zone): it slides in and
            // locks after PuzzleTuning.ringSlideSeconds.
            rings[index].transform.SetPositionAndRotation(slots[index].position + slots[index].forward * 0.05f, slots[index].rotation);
            OnRingReleased(Hand.Right, rings[index]);
        }

        /// <summary>
        /// Take locked panel <paramref name="index"/> out of its gap and let go of it <paramref name="pullOut"/> m out
        /// along the gap's outward normal (beyond the capture distance: like any loose panel it glides back to the tray). Returns false when the panel was
        /// not locked or may no longer be taken (light lit).
        /// </summary>
        public bool SimulateRemoveRing(int index, float pullOut = 0.3f)
        {
            if (ringLocked == null || index < 0 || index >= rings.Length || rings[index] == null || !ringLocked[index] ||
                !rings[index].CanGrab)
            {
                return false;
            }
            Grabbable r = rings[index];
            Transform socket = slots[index];
            r.BeginGrab(Hand.Right, new Pose(r.transform.position, r.transform.rotation));
            if (!r.IsHeld || ringLocked[index])
            {
                return false;
            }
            r.transform.position = socket.position + socket.forward * pullOut;
            UpdateRings(0f);
            r.EndGrab();
            return true;
        }

        /// <summary>Loose panel <paramref name="index"/> (tests, scenarios).</summary>
        public Grabbable Ring(int index) => index >= 0 && index < rings.Length ? rings[index] : null;

        /// <summary>The gap panel <paramref name="index"/> is bound to now (tests, scenarios).</summary>
        public Transform RingSocket(int index) => slots != null && index >= 0 && index < slots.Length ? slots[index] : null;

        /// <summary>Panel <paramref name="index"/> sits locked in a gap (tests, scenarios).</summary>
        public bool IsRingLocked(int index) => ringLocked != null && index >= 0 && index < ringLocked.Length && ringLocked[index];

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
