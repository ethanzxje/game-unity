using MyVrGame.Controls;
using MyVrGame.Core.Events;
using UnityEngine;

namespace MyVrGame.Puzzle
{
    /// <summary>
    /// Thin bridge between the lamp-room props and <see cref="LampPuzzle"/> (02-gameplay.md §5): reads the tray slide,
    /// the match against the striker, the mirror's reflected sunlight, lens-piece fits and the lens direction, and answers
    /// with haptics, sounds, father lines (<c>radioLineRequested</c>), the hint context, <c>puzzleStepChanged</c> and
    /// <c>lightIsLit</c>. Test seams <c>Simulate…</c> pose the props the way a player would; the same per-frame checks
    /// then run. 0 allocations per frame.
    /// </summary>
    [DefaultExecutionOrder(10)] // Sample both hands after HandGrabber.
    public sealed class LampPuzzleController : MonoBehaviour
    {
        [SerializeField] private PuzzleTuning tuning;
        [SerializeField] private InputGatewayAnchor gatewayAnchor;
        [SerializeField] private HapticRequestEventChannel hapticRequested;
        [SerializeField] private IntEventChannel puzzleStepChanged;
        [SerializeField] private VoidEventChannel lightIsLit;
        [SerializeField] private StringEventChannel radioLineRequested;
        [SerializeField] private StringEventChannel hintContextChanged;
        [Tooltip("Chapter state (int = ChapterState): Puzzle means the lamp-room fade has ended, so the father's scene-4 line plays.")]
        [SerializeField] private IntEventChannel chapterStateChanged;
        [Tooltip("Without a chapter state (a test bed with no GameFlow), the scene-4 line plays this long after the scene starts, s.")]
        [SerializeField] private float arriveFallbackSeconds = 1.5f;
        private const float ArriveCapSeconds = 5f;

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
        [SerializeField] private float strikerHalfLength = 0.026f;
        [SerializeField] private GameObject sparks;

        [Header("Step 3: mirror")]
        [SerializeField] private Grabbable mirror;
        [Tooltip("Mirror face normal = this transform's forward.")]
        [SerializeField] private Transform mirrorFace;
        [Tooltip("Sunlight direction = this transform's forward (the light travels this way).")]
        [SerializeField] private Transform sun;
        [SerializeField] private Transform wick;
        [Tooltip("Draws the reflected beam, the light spot, the aim halo and the dwell ring.")]
        [SerializeField] private MirrorLightView mirrorLight;
        [Tooltip("Colliders of the visible surfaces the light spot may land on (the HandSurface layer: room mesh, table tops, stands).")]
        [SerializeField] private LayerMask lightSurfaces = ~0;
        [Tooltip("Ceiling height: a reflected ray no collider stops ends on the wall cylinder, the floor or here, m.")]
        [SerializeField] private float ceilingY = 3f;
        [SerializeField] private GameObject flame;

        [Header("Steps 4–7: lens pieces and lens (lamp room v4)")]
        [Tooltip("The three loose pieces on the display table: index 0 = L (outer rim), 1 = M (middle ring), 2 = S (centre dome). " +
                 "Each one's pivot is the hole centre, so a seated piece takes its slot's pose.")]
        [SerializeField] private Grabbable[] rings = new Grabbable[3];
        [Tooltip("Slot of piece i (LensSlot_L/M/S, same index; all three at the hole centre, turning with the lens). A piece fits ONLY its own slot.")]
        [SerializeField] private Transform[] ringSlots = new Transform[3];
        [Tooltip("Faint copy of piece i's mesh at its slot, shown while that piece is held within the preview radius.")]
        [SerializeField] private GameObject[] ringGhosts = new GameObject[3];
        [Tooltip("The lens frame: turning it turns the hole, the slots and the beam (forward).")]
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

        private LampPuzzle puzzle;
        private MirrorGimbal gimbal;
        private Quaternion faceToRoot = Quaternion.identity;
        private bool mirrorWasHeld;
        private StrikeDetector strike;
        private ReturnToPlace[] returners;
        private bool[] ringNear;
        private bool[] ringSliding;
        private float[] ringSlideTime;
        private Pose[] ringSlideFrom;
        private Hand[] ringSlideHand;
        private bool[] pullingClear;
        private Transform[] looseParents;
        private float mirrorPulse;
        private Vector3 lastHead;
        private bool couldStrikeLastFrame;
        private Grabbable sleeve;
        private bool lensWasAimed;
        private float lensAlignedUntil;
        private bool entered;
        private bool stateSeen;
        private float sinceStart;
        private System.Action<int> onState;

        /// <summary>The puzzle state (tests, scenarios).</summary>
        public LampPuzzle Puzzle => puzzle;

        /// <summary>The mirror's two-axis mount (tests, scripted players).</summary>
        public MirrorGimbal MirrorMount => gimbal;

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
                : new StrikeDetector(0.012f, 0.3f, 1f);
            returners = new ReturnToPlace[returnables.Length];
            for (int i = 0; i < returners.Length; i++)
            {
                returners[i] = new ReturnToPlace(tuning != null ? tuning.returnToPlaceSeconds : 3f);
            }
            ringNear = new bool[rings.Length];
            ringSliding = new bool[rings.Length];
            ringSlideTime = new float[rings.Length];
            ringSlideFrom = new Pose[rings.Length];
            ringSlideHand = new Hand[rings.Length];
            pullingClear = new bool[rings.Length];
            looseParents = new Transform[rings.Length];
            for (int i = 0; i < rings.Length; i++)
            {
                if (rings[i] != null) looseParents[i] = rings[i].transform.parent;
            }
            if (striker != null && striker.parent != null)
            {
                sleeve = striker.parent.GetComponent<Grabbable>();
            }
            PlaceHole();
            if (mirror != null && mirrorFace != null && sun != null)
            {
                // The mount takes over the built start pose (inside its limits by LampRoomBuilder's start normal).
                faceToRoot = Quaternion.Inverse(mirrorFace.rotation) * mirror.transform.rotation;
                gimbal = new MirrorGimbal(tuning.MirrorMount(mirror.RimRadius), MirrorGimbal.YawOf(-sun.forward), mirrorFace.forward);
                if (mirror.RimRadius <= 0f)
                {
                    Debug.LogError("LampPuzzleController: the mirror has no rim radius; run LampRoomBuilder.RefreshMirrorLight.", this);
                }
            }
            else if (mirror != null)
            {
                // A bed without a mirror (other steps' tests) is fine; a mirror without its face or sun is a broken scene.
                Debug.LogError("LampPuzzleController: mirrorFace or sun is not assigned; the mirror cannot be turned.", this);
            }
            if (mirror != null && mirrorLight == null)
            {
                Debug.LogError("LampPuzzleController: mirrorLight is not assigned; the reflected light is not drawn (run LampRoomBuilder.RefreshMirrorLight).", this);
            }
            for (int i = 0; i < ringGhosts.Length; i++)
            {
                if (ringGhosts[i] != null)
                {
                    ringGhosts[i].SetActive(false);
                }
            }
            onState = OnChapterState;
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
            if (chapterStateChanged != null)
            {
                chapterStateChanged.Raised += onState;
            }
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
            if (chapterStateChanged != null)
            {
                chapterStateChanged.Raised -= onState;
            }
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
            if (hintContextChanged != null && !puzzle.IsLit)
            {
                hintContextChanged.Raise(PuzzleLineIds.Step(0));
            }
        }

        private void Update()
        {
            if (Time.timeScale == 0f)
            {
                // Never sweep across a break in tracking or a menu recenter.
                couldStrikeLastFrame = false;
                return;
            }
            float dt = Time.deltaTime;
            if (!puzzle.Arrived)
            {
                // Scene 4 (16-scene-script.md): the arrival line waits for the end of the lamp-room fade (chapter state
                // Puzzle); the puzzle's opening line is not checked before it, so the two always play in that order.
                sinceStart += dt;
                // Fallback (review 2026-12-14): no chapter state at all (sandbox) after 1.5 s, or a state that never
                // reached Puzzle after 5 s, still starts the puzzle.
                if ((!stateSeen && sinceStart >= arriveFallbackSeconds) || sinceStart >= ArriveCapSeconds)
                {
                    puzzle.Arrive();
                }
                UpdateReturns(dt);
                return;
            }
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

        private void OnChapterState(int state)
        {
            stateSeen = true;
            if (puzzle != null && LampPuzzle.InLampRoom((Core.Flow.ChapterState)state))
            {
                if (Debug.isDebugBuild && state == (int)Core.Flow.ChapterState.Keepsake && !puzzle.IsLit)
                {
                    puzzle.RestoreLit();
                    entered = true;
                    AlignLensToSea();
                    SimulateAimMirrorAtWick();
                    for (int i = 0; i < puzzle.RingCount; i++)
                    {
                        rings[i].Seated = true;
                        SeatRing(i);
                    }
                    OnWickLit();
                    LockOptics();
                }
                puzzle.Arrive();
            }
        }

        private void UpdateMatchbox(float dt)
        {
            if (tray != null && !puzzle.TrayOpen && tray.SlideOffset >= TrayOpenOffset())
            {
                puzzle.OpenTray();
                Haptic(tray.IsHeld ? tray.Holder : Hand.Left, tuning.trayHaptic);
                tray.CanGrab = false; // The next Trigger press takes the exposed match.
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
            // Measure in the moving sleeve frame, in metres. Both long sides carry a striker.
            Vector3 local = Quaternion.Inverse(striker.rotation) * (matchHead.position - striker.position);
            float width = striker.parent != null ? Vector3.Dot(striker.position - striker.parent.position, striker.up) * 2f : 0f;
            bool canStrike = match.IsHeld && (sleeve == null || !sleeve.Returning);
            if (canStrike && couldStrikeLastFrame && dt > 0f)
            {
                if (strike.Sweep(lastHead, local, width, strikerHalfLength, dt)) OnStrike(match.Holder);
            }
            else if (!match.IsHeld)
            {
                strike.Reset();
            }
            else
            {
                strike.BreakContact(dt);
            }
            lastHead = local;
            couldStrikeLastFrame = canStrike;
            if (sparks != null)
            {
                if (sparks.activeSelf != strike.SparkActive) sparks.SetActive(strike.SparkActive);
                if (strike.SparkActive)
                {
                    float height = .024f * Mathf.Min(1f, strike.SecondsLeft * 5f) * (1f + .12f * Mathf.Sin(Time.time * 32f));
                    sparks.transform.position = matchHead.position + Vector3.up * (height * .45f);
                    sparks.transform.localScale = new Vector3(height * .44f, height, height * .44f);
                }
            }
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
            Vector3 sunTravel = sun.forward;
            Vector3 centre = mirrorFace.position;
            Vector3 toWick = wick.position - centre;
            if (gimbal != null)
            {
                // Two-axis mount (playtest 2026-12-18): the rim follows the hand's position; the wrist is not read.
                gimbal.SunYaw = MirrorGimbal.YawOf(-sunTravel);
                // Fine-aim zone: the mirror angle that moves the spot by the precision radius at the wick's distance.
                float fine = Mathf.Atan2(tuning.mirrorPrecisionRadius, toWick.magnitude) * Mathf.Rad2Deg * 0.5f;
                gimbal.SetFocus(toWick.normalized - sunTravel.normalized, fine, tuning.mirrorPrecisionScale);
                bool held = mirror != null && mirror.IsHeld;
                if (held)
                {
                    Vector3 hand = mirror.HandPosition - centre;
                    if (mirrorWasHeld)
                    {
                        gimbal.Drag(hand);
                    }
                    else
                    {
                        gimbal.Begin(hand);
                    }
                    gimbal.Step(dt);
                }
                mirrorWasHeld = held;
                mirror.transform.rotation = gimbal.Rotation * faceToRoot;
            }
            Vector3 normal = mirrorFace.forward;
            float d = MirrorAim.SpotDistance(centre, normal, sunTravel, wick.position);
            bool onWick = d <= tuning.mirrorHitRadius;
            puzzle.MirrorUpdate(onWick, dt);
            bool lit = Vector3.Dot(sunTravel, normal) < 0f;
            bool guiding = lit && mirror != null && mirror.IsHeld && !puzzle.WickLit;
            mirrorPulse -= dt;
            if (guiding && mirrorPulse <= 0f && d < tuning.mirrorNearRadius)
            {
                Haptic(mirror.Holder, new Vector2(MirrorAim.Strength(d), 0.035f));
                mirrorPulse = 0.12f;
            }
            if (mirrorLight == null)
            {
                return;
            }
            var frame = new MirrorLightFrame
            {
                Lit = lit,
                BeamVisible = !puzzle.WickLit,
                AimHint = guiding,
                Heat = MirrorAim.Heat(d, tuning.mirrorNearRadius),
                Progress = puzzle.WickLit ? 0f : Mathf.Clamp01(puzzle.Dwell / Mathf.Max(0.01f, tuning.mirrorDwellSeconds)),
                Wick = wick.position,
                Eye = EyePoint(),
                Time = Time.time,
            };
            // Once the pieces are seated the wick ring becomes the turn indicator on the near side of the lens.
            if (puzzle.WickLit && puzzle.RingsDone && lensFrame != null && sea != null &&
                (!puzzle.IsLit || Time.time < lensAlignedUntil))
            {
                Vector3 axis = lensFrame.transform.position;
                Vector3 near = Vector3.ProjectOnPlane(frame.Eye - axis, Vector3.up).normalized;
                float yaw = Vector3.SignedAngle(lensFrame.transform.forward, sea.forward, Vector3.up);
                frame.LensTurn = -Mathf.Sign(yaw);
                frame.Progress = puzzle.IsLit ? 1f : Mathf.InverseLerp(180f, tuning.lensAngleTolerance, Mathf.Abs(yaw));
                frame.Wick = axis + near * LampRoomLayout.LensHoleRadius;
                frame.Wick.y = wick.position.y - 0.42f;
            }
            if (lit)
            {
                Vector3 dir = MirrorAim.Reflected(normal, sunTravel);
                Vector3 origin = centre + dir * 0.02f;
                frame.Origin = origin;
                if (onWick)
                {
                    // On target the light goes through the lens glass and rests on the wick.
                    frame.Point = origin + dir * Mathf.Max(0.05f, Vector3.Dot(wick.position - origin, dir));
                    frame.SurfaceNormal = -dir;
                }
                else if (Physics.Raycast(origin, dir, out RaycastHit hit, 12f, lightSurfaces, QueryTriggerInteraction.Ignore))
                {
                    // Off target it lands on the first visible surface (the lens, a wall, the floor, a table, a
                    // pedestal): never mid-air, and on the lens it is right in front of the player.
                    frame.Point = hit.point;
                    frame.SurfaceNormal = hit.normal;
                }
                else
                {
                    // Nothing solid that way (window glass): the wall line of the round room.
                    frame.Point = origin + dir * MirrorAim.RoomExit(origin, dir, LampRoomLayout.WallRadius, floorY, ceilingY);
                    frame.SurfaceNormal = -dir;
                }
            }
            mirrorLight.Show(frame, tuning);
        }

        private Vector3 EyePoint()
        {
            InputGateway gateway = gatewayAnchor != null ? gatewayAnchor.Gateway : null;
            if (gateway != null)
            {
                return gateway.HeadPose.position;
            }
            return seatEye != null ? seatEye.position : transform.position + Vector3.up * LampRoomLayout.EyeHeight;
        }

        /// <summary>
        /// Load-time turn of the lens (02-gameplay.md §5, user 2026-12-12): the hole faces a random yaw around the room
        /// (<see cref="LensHoleYaw"/>, seeded by <c>PuzzleTuning.panelSeed</c>; 0 = a new one each load), or the door when
        /// <c>lensHoleRandom</c> is off. The slots, the wick and the beam turn with the lens frame. The beam never starts
        /// within <c>lensStartMinAwayDegrees</c> of the sea, so step 7 is never already done. Once, so the per-frame code
        /// never allocates.
        /// </summary>
        private void PlaceHole()
        {
            if (lensFrame == null || sea == null || ringSlots.Length == 0 || ringSlots[0] == null)
            {
                return;
            }
            Transform lens = lensFrame.transform;
            Vector3 toHole = ringSlots[0].position - lens.position;
            float holeYaw = Mathf.Atan2(toHole.x, toHole.z) * Mathf.Rad2Deg;
            float beamYaw = Mathf.Atan2(lens.forward.x, lens.forward.z) * Mathf.Rad2Deg;
            float seaYaw = Mathf.Atan2(sea.forward.x, sea.forward.z) * Mathf.Rad2Deg;
            int seed = tuning.panelSeed != 0 ? tuning.panelSeed : System.Environment.TickCount;
            float target = LensHoleYaw.Pick(tuning.lensHoleRandom, seed, LensHoleYaw.Normalize(beamYaw - holeYaw), seaYaw,
                tuning.lensStartMinAwayDegrees);
            lens.rotation = Quaternion.AngleAxis(target - holeYaw, Vector3.up) * lens.rotation;
        }

        /// <summary>Piece <paramref name="i"/> against its own slot (the three slots share the hole centre: never another one).</summary>
        private RingProximity OwnSlotProximity(int i, float captureRadius, float previewRadius)
        {
            Transform t = rings[i].transform;
            Transform slot = ringSlots[i];
            // Local +X is the pieces' thickness axis in the model (the same frame as the slot); 180° = any facing.
            return RingStack.Proximity(t.position, t.right, slot.position, slot.right, captureRadius, previewRadius,
                tuning != null ? tuning.ringCaptureTilt : 180f);
        }

        private void SetGhost(int i, bool show)
        {
            if (i < ringGhosts.Length && ringGhosts[i] != null && ringGhosts[i].activeSelf != show)
            {
                ringGhosts[i].SetActive(show);
            }
        }

        private void UpdateRings(float dt)
        {
            float slideSeconds = tuning != null ? tuning.ringSlideSeconds : 0.3f;
            float capture = tuning != null ? tuning.ringCaptureRadius : 0.15f;
            float preview = tuning != null ? Mathf.Max(tuning.ringPreviewRadius, capture) : 0.30f;
            int n = Mathf.Min(rings.Length, ringSlots.Length);
            for (int i = 0; i < n; i++)
            {
                Grabbable r = rings[i];
                if (r == null || ringSlots[i] == null || i >= puzzle.RingCount)
                {
                    continue;
                }
                if (ringSliding[i])
                {
                    ringSlideTime[i] += dt;
                    var seat = new Pose(ringSlots[i].position, ringSlots[i].rotation);
                    Pose p = RingStack.SlidePose(ringSlideFrom[i], seat, ringSlideTime[i], slideSeconds);
                    r.transform.SetPositionAndRotation(p.position, p.rotation);
                    if (ringSlideTime[i] >= slideSeconds)
                    {
                        LockRing(i);
                    }
                    continue;
                }
                if (r.Seated)
                {
                    if (r.IsHeld && lensFrame != null)
                    {
                        Vector3 outward = Vector3.ProjectOnPlane(ringSlots[i].position - lensFrame.transform.position, Vector3.up).normalized;
                        if (puzzle.TryRemove(i, Vector3.Dot(r.PullDelta, outward)))
                        {
                            r.transform.SetParent(looseParents[i], true);
                            r.Seated = false;
                            pullingClear[i] = true;
                            RefreshGrips();
                        }
                    }
                    continue;
                }
                RingProximity near = r.IsHeld ? OwnSlotProximity(i, capture, preview) : RingProximity.Far;
                // Extraction is shorter than the magnet radius. Rearm only after clearing the seat.
                if (near != RingProximity.Capture) pullingClear[i] = false;
                if (!puzzle.CanSeat(i) || pullingClear[i])
                {
                    if (near != RingProximity.Far) puzzle.CheckOrder(i);
                    near = RingProximity.Far;
                }
                bool isNear = near != RingProximity.Far;
                if (isNear && !ringNear[i] && tuning != null)
                {
                    Haptic(r.Holder, tuning.ringNearHaptic);
                }
                ringNear[i] = isNear;
                if (near == RingProximity.Capture)
                {
                    // Close enough: it leaves the hand and goes in (Released -> OnRingReleased takes it).
                    r.EndGrab();
                    continue;
                }
                SetGhost(i, near == RingProximity.Preview);
            }
        }

        private void OnRingReleased(Hand hand, Grabbable ring)
        {
            int i = System.Array.IndexOf(rings, ring);
            if (i < 0 || i >= ringSlots.Length || ringSlots[i] == null || ring.Seated || pullingClear[i] || !puzzle.CanSeat(i))
            {
                return;
            }
            float capture = tuning != null ? tuning.ringCaptureRadius : 0.15f;
            if (OwnSlotProximity(i, capture, capture) != RingProximity.Capture)
            {
                return;
            }
            // Taken by its slot: no more grabbing; it slides to the slot pose and locks there (UpdateRings).
            ring.Seated = true;
            ring.CanGrab = false;
            if (i > 0) rings[i - 1].CanGrab = false;
            ringSliding[i] = true;
            ringSlideTime[i] = 0f;
            ringSlideFrom[i] = new Pose(ring.transform.position, ring.transform.rotation);
            ringSlideHand[i] = hand;
            ringNear[i] = false;
            SetGhost(i, false);
        }

        private void SeatRing(int i)
        {
            Grabbable ring = rings[i];
            ring.transform.SetParent(ringSlots[i], true);
            ring.transform.SetPositionAndRotation(ringSlots[i].position, ringSlots[i].rotation);
        }

        private void LockRing(int i)
        {
            ringSliding[i] = false;
            SeatRing(i);
            Haptic(ringSlideHand[i], tuning.ringLockHaptic);
            Play(clack);
            puzzle.RingLocked(i);
            RefreshGrips();
        }

        private void RefreshGrips()
        {
            for (int i = 0; i < rings.Length; i++)
            {
                if (rings[i] != null && rings[i].Seated) rings[i].CanGrab = puzzle.CanRemove(i);
            }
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
            if (aimed && puzzle.WickLit && puzzle.RingsDone && !puzzle.IsLit)
            {
                AlignLensToSea();
                lensAlignedUntil = Time.time + 0.8f;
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
                if (g == null || g.UsesHeldSweep || !g.CanGrab)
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
            return tuning != null ? tuning.trayTravel * tuning.trayOpenFraction : 0.038f;
        }

        private void OnMatchGrabbed(Hand hand, Grabbable g)
        {
            couldStrikeLastFrame = false;
            strike.Reset();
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
            LockOptics();
            if (lightIsLit != null)
            {
                lightIsLit.Raise();
            }
        }

        private void LockOptics()
        {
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
            if (gimbal != null)
            {
                gimbal.Aim(normal);
                mirror.transform.rotation = gimbal.Rotation * faceToRoot;
                return;
            }
            mirror.transform.rotation = Quaternion.LookRotation(normal, Vector3.up) * faceToRoot;
        }

        /// <summary>Put piece <paramref name="index"/> (0 = L, 1 = M, 2 = S) in its own slot and let go (steps 4–6, outside in).</summary>
        public void SimulatePlaceRing(int index)
        {
            if (ringSlots == null || index < 0 || index >= rings.Length || index >= ringSlots.Length || rings[index] == null ||
                ringSlots[index] == null || !puzzle.CanSeat(index) || rings[index].Seated)
            {
                return;
            }
            // Released 5 cm above its slot (inside the capture zone): it slides in and locks after
            // PuzzleTuning.ringSlideSeconds.
            rings[index].transform.SetPositionAndRotation(ringSlots[index].position + Vector3.up * 0.05f, ringSlots[index].rotation);
            OnRingReleased(Hand.Right, rings[index]);
        }

        /// <summary>Turn the lens frame so the beam points at the sea (step 7).</summary>
        public void SimulateAimLensAtSea()
        {
            if (lensFrame == null || sea == null)
            {
                return;
            }
            AlignLensToSea();
        }

        private void AlignLensToSea()
        {
            Vector3 f = sea.forward;
            f.y = 0f;
            lensFrame.transform.rotation = Quaternion.LookRotation(f.normalized, Vector3.up);
        }
    }
}
