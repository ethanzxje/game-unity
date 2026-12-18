using UnityEngine;

namespace MyVrGame.Puzzle
{
    /// <summary>
    /// Every number of the lamp puzzle and the keepsake (02-gameplay.md §5–6 parameter tables and feedback matrix).
    /// Values without a doc number are marked "open question" (11-open-questions.md) with the recommended value.
    /// Built by LampRoomBuilder; tuned values get a row in the gameplay doc's tuning table.
    /// </summary>
    [CreateAssetMenu(menuName = "MyVrGame/Tuning/Puzzle Tuning", fileName = "PuzzleTuning")]
    public sealed class PuzzleTuning : ScriptableObject
    {
        /// <summary>
        /// Bump when a default changes: the builder (ChapterAssetsBuilder) resets an asset of an older version to the
        /// defaults, so a changed number reaches the scene. 2 = 2026-12-12: ring capture zone, grab radius 15 cm.
        /// 3 = 2026-12-12: lens panels instead of rings on a spindle (socket capture, random picks).
        /// 4 = 2026-12-12: the player stands and walks in the widened lamp room: reach is measured from the head, 1.2 m.
        /// 5 = 2026-12-12: 15 cm capture, any facing, 30 cm preview.
        /// 6 = 2026-12-12: the modeler's lamp room v4: three nested lens pieces L/M/S, each fits only its own slot at the
        /// hole centre (outside in); the hole starts at a random yaw (<see cref="lensHoleRandom"/>).
        /// 7: real drawer travel and contact distance on the long striker.
        /// </summary>
        public const int CurrentVersion = 7;

        [SerializeField, HideInInspector] private int version;

        /// <summary>Version of the defaults this asset holds (0 = written before versioning).</summary>
        public int Version => version;

        /// <summary>Builder only: mark the asset as holding the current defaults.</summary>
        public void MarkCurrentVersion() => version = CurrentVersion;

        [Header("02-gameplay.md §5 parameters")]
        [Tooltip("Mirror spot dwell on the wick, s")] public float mirrorDwellSeconds = 2f;
        [Tooltip("Mirror spot hit radius on the wick, m")] public float mirrorHitRadius = 0.07f;
        [Tooltip("Lens piece capture: a held piece whose pivot comes this close to ITS OWN slot (LensSlot_L/M/S, all at the hole centre) leaves the hand and goes in, m")] public float ringCaptureRadius = 0.15f;
        [Tooltip("Lens piece capture: largest angle between the piece's axis and its slot's, degrees (180 = any facing; the slide turns it)")] public float ringCaptureTilt = 180f;
        [Tooltip("Lens piece preview: within this distance of its own slot the ghost piece shows there and the hand ticks, m")] public float ringPreviewRadius = 0.30f;
        [Tooltip("Lens piece slide into its slot after release, s")] public float ringSlideSeconds = 0.3f;
        [Tooltip("Lens direction threshold, degrees")] public float lensAngleTolerance = 10f;
        [Tooltip("Match flame duration before it dies, s")] public float sparkSeconds = 1f;
        [Tooltip("Strikes before the father mentions the sun")] public int strikesBeforeSunLine = 2;
        [Tooltip("Object out of reach returns to its place after, s")] public float returnToPlaceSeconds = 3f;

        [Header("Lens hole (02-gameplay.md §5: the lens' hole starts at a random yaw)")]
        [Tooltip("The hole starts facing a random direction around the room; off = it faces the door (the vendor README)")] public bool lensHoleRandom = true;
        [Tooltip("The beam never starts within this angle of the sea direction, degrees (so step 7 is never already done); the lens turns with the hole")] public float lensStartMinAwayDegrees = 45f;
        [Tooltip("Seed of the random hole yaw; 0 = a new yaw every load (tests and scenarios set a number)")] public int panelSeed;

        [Header("Superseded by lamp room v4 (PuzzleLens is no longer placed; kept for its prefab tests)")]
        [Tooltip("Unused: lowest panel centre that may go missing, m")] public float panelMinHeight = 0.8f;
        [Tooltip("Unused: highest panel centre that may go missing, m")] public float panelMaxHeight = 1.7f;
        [Tooltip("Unused: missing panels are at least this far apart, degrees")] public float panelMinSpreadDegrees = 60f;

        [Header("Cut plan (02-gameplay.md §5)")]
        [Tooltip("Fresnel rings to seat: 3, cut plan 1")] [Range(1, 3)] public int ringCount = 3;
        [Tooltip("Step 7 played; cut plan: off = the lamp faces the sea by itself")] public bool lensTurnRequired = true;

        [Header("Open questions (recommended values)")]
        [Tooltip("Matchbox tray travel, m")] public float trayTravel = 0.04f;
        [Tooltip("Tray counts as fully open at this fraction of its travel")] public float trayOpenFraction = 0.95f;
        [Tooltip("Match head within this distance of the striker, m")] public float strikeDistance = 0.012f;
        [Tooltip("Match head speed along the striker for a strike, m/s")] public float strikeSpeed = 0.3f;
        [Tooltip("Out of reach: farther than this from the player's head (standing, walking), m")] public float reachRadius = 1.2f;
        [Tooltip("An object counts as 'in view' within this angle of the gaze, degrees")] public float viewAngle = 25f;
        [Tooltip("Grab radius around a grabbable's grab point, measured from the palm point, m (user 2026-12-12)")] public float grabRadius = 0.15f;
        [Tooltip("Palm point in the hand anchor's frame, m (0 = the anchor; measure on the headset)")] public Vector3 palmOffset = Vector3.zero;

        [Header("Scenes 6–7 (02-gameplay.md §6)")]
        [Tooltip("Silence after the light before 'I left something', s")] public float leftSomethingDelay = 6f;
        [Tooltip("Light music = scene 6 length, s (15–20)")] public float lightSequenceSeconds = 18f;
        [Tooltip("Box in view before scene 7, s (~1)")] public float boxViewSeconds = 1f;
        [Tooltip("'Remember?' → 'Wind it up', s")] public float windLineDelay = 3f;
        [Tooltip("Key notches per full turn")] public int keyNotches = 12;

        [Header("Haptics (feedback matrix: amplitude 0–1, s)")]
        public Vector2 grabHaptic = new Vector2(0.2f, 0.02f);
        public Vector2 trayHaptic = new Vector2(0.2f, 0.03f);
        public Vector2 strikeHaptic = new Vector2(0.3f, 0.04f);
        public Vector2 wickHaptic = new Vector2(0.2f, 0.04f);
        public Vector2 ringNearHaptic = new Vector2(0.15f, 0.02f);
        [Tooltip("Tick when an object becomes the one Grip would take (02-gameplay.md controls), amplitude / s")]
        public Vector2 grabHoverHaptic = new Vector2(0.1f, 0.01f);
        public Vector2 ringLockHaptic = new Vector2(0.6f, 0.05f);
        public Vector2 lensHaptic = new Vector2(0.4f, 0.04f);
        public Vector2 litHaptic = new Vector2(0.3f, 0.6f);
        public Vector2 notchHaptic = new Vector2(0.15f, 0.015f);

        public PuzzleRules Rules => new PuzzleRules
        {
            MirrorDwellSeconds = mirrorDwellSeconds,
            StrikesBeforeSunLine = strikesBeforeSunLine,
            LensAngleDegrees = lensAngleTolerance,
            RingCount = ringCount,
            LensTurnRequired = lensTurnRequired,
        };

        public KeepsakeRules Keepsake => new KeepsakeRules
        {
            LeftSomethingDelay = leftSomethingDelay,
            LightSequenceSeconds = lightSequenceSeconds,
            ViewSeconds = boxViewSeconds,
            WindLineDelay = windLineDelay,
            Notches = keyNotches,
            FullTurnDegrees = 360f,
        };
    }
}
