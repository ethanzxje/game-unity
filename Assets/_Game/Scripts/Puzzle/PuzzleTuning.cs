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
        [Header("02-gameplay.md §5 parameters")]
        [Tooltip("Mirror spot dwell on the wick, s")] public float mirrorDwellSeconds = 2f;
        [Tooltip("Mirror spot hit radius on the wick, m")] public float mirrorHitRadius = 0.03f;
        [Tooltip("Ring alignment threshold, position, m")] public float ringPositionTolerance = 0.015f;
        [Tooltip("Ring alignment threshold, angle, degrees")] public float ringAngleTolerance = 10f;
        [Tooltip("Lens direction threshold, degrees")] public float lensAngleTolerance = 10f;
        [Tooltip("Match spark duration before it dies, s")] public float sparkSeconds = 1f;
        [Tooltip("Strikes before the father mentions the sun")] public int strikesBeforeSunLine = 2;
        [Tooltip("Object out of reach returns to its place after, s")] public float returnToPlaceSeconds = 3f;

        [Header("Cut plan (02-gameplay.md §5)")]
        [Tooltip("Fresnel rings to seat: 3, cut plan 1")] [Range(1, 3)] public int ringCount = 3;
        [Tooltip("Step 7 played; cut plan: off = the lamp faces the sea by itself")] public bool lensTurnRequired = true;

        [Header("Open questions (recommended values)")]
        [Tooltip("Ring 'near the fit' haptic within this distance, m")] public float ringNearDistance = 0.05f;
        [Tooltip("Matchbox tray travel, m")] public float trayTravel = 0.06f;
        [Tooltip("Tray counts as fully open at this fraction of its travel")] public float trayOpenFraction = 0.95f;
        [Tooltip("Match head within this distance of the striker, m")] public float strikeDistance = 0.02f;
        [Tooltip("Match head speed along the striker for a strike, m/s")] public float strikeSpeed = 0.3f;
        [Tooltip("Out of reach: farther than this from the seated eye point, m")] public float reachRadius = 0.9f;
        [Tooltip("An object counts as 'in view' within this angle of the gaze, degrees")] public float viewAngle = 25f;
        [Tooltip("Grab radius around a grabbable's grab point, m")] public float grabRadius = 0.12f;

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
