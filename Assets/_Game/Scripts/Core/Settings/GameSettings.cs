using System;
using UnityEngine;

namespace MyVrGame.Core.Settings
{
    /// <summary>
    /// Player options that travel with the player (comfort, audio, accessibility, language), stored as JSON per
    /// device by <see cref="GameSettingsStore"/>. The quality tier is stored here too (default Auto, resolved once to
    /// the device default by <see cref="QualityTierDefaults"/>); other graphics options live elsewhere
    /// (skill vr-graphics-settings). Defaults and limits are starting points: the real values come from the comfort
    /// and UI/UX docs; change them there first.
    /// </summary>
    [Serializable]
    public sealed class GameSettings
    {
        /// <summary>Version written by this build.</summary>
        public const int CurrentVersion = 1;

        public int version;

        [Header("Comfort")]
        // Defaults from 07-comfort.md "Settings (Foundation scope)": boat motion None, vignette Off, paddling Physical,
        // handedness auto; no snap/smooth turn in v1. Quality tier: 09-performance.md "Quality tiers" (Quest 3 Medium).
        public TurnMode turnMode = TurnMode.None;
        public float snapTurnDegrees = 45f;
        public float smoothTurnDegreesPerSecond = 90f;
        public VignetteLevel vignette = VignetteLevel.Off;
        // On foot (02-gameplay.md 4b, user 2026-12-12): its own vignette, Low by default; the boat's stays Off.
        public VignetteLevel onFootVignette = VignetteLevel.Low;
        // On foot (07-comfort.md, user 2026-12-12): the stick walks where the head looks; LookAtStart is the option.
        public WalkDirection walkDirection = WalkDirection.Look;
        public BoatMotionLevel boatMotion = BoatMotionLevel.None;
        public PaddlingMode paddling = PaddlingMode.Physical;
        // 02-gameplay.md "Rowing": Easy (blades dip themselves, course assist) is the default; Realistic is the option.
        public RowingStyle rowing = RowingStyle.Easy;
        public bool seatedMode;
        public float heightOffsetMeters;
        public Handedness dominantHand = Handedness.Auto;

        [Header("Graphics")]
        public QualityTier qualityTier = QualityTier.Auto;

        [Header("Audio (0..1)")]
        public float masterVolume = 1f;
        public float musicVolume = 0.8f;
        public float effectsVolume = 1f;
        public float voiceVolume = 1f;

        [Header("Accessibility and language")]
        public bool subtitles = true;
        public string language = "";

        /// <summary>Defaults at the current version.</summary>
        public static GameSettings CreateDefault()
        {
            return new GameSettings { version = CurrentVersion };
        }

        /// <summary>Clamp every value into its valid range (after loading a file a player may have edited).</summary>
        /// <remarks>
        /// NaN and Infinity become the field default. v1 forces <see cref="TurnMode.None"/> (no stick turning,
        /// 07-comfort.md). With a headset model, a tier above the device maximum is capped (High on Quest 3S → Medium).
        /// </remarks>
        public void Sanitize(string headsetModel = null)
        {
            snapTurnDegrees = Mathf.Clamp(Finite(snapTurnDegrees, 45f), 15f, 90f);
            smoothTurnDegreesPerSecond = Mathf.Clamp(Finite(smoothTurnDegreesPerSecond, 90f), 30f, 180f);
            heightOffsetMeters = Mathf.Clamp(Finite(heightOffsetMeters, 0f), -1f, 1f);
            masterVolume = Mathf.Clamp01(Finite(masterVolume, 1f));
            musicVolume = Mathf.Clamp01(Finite(musicVolume, 0.8f));
            effectsVolume = Mathf.Clamp01(Finite(effectsVolume, 1f));
            voiceVolume = Mathf.Clamp01(Finite(voiceVolume, 1f));
            // v1: no stick turning, whatever the file says (07-comfort.md).
            turnMode = TurnMode.None;
            if (!Enum.IsDefined(typeof(VignetteLevel), vignette))
            {
                vignette = VignetteLevel.Off;
            }
            if (!Enum.IsDefined(typeof(VignetteLevel), onFootVignette))
            {
                onFootVignette = VignetteLevel.Low;
            }
            if (!Enum.IsDefined(typeof(WalkDirection), walkDirection))
            {
                walkDirection = WalkDirection.Look;
            }
            if (!Enum.IsDefined(typeof(BoatMotionLevel), boatMotion))
            {
                boatMotion = BoatMotionLevel.None;
            }
            if (!Enum.IsDefined(typeof(PaddlingMode), paddling))
            {
                paddling = PaddlingMode.Physical;
            }
            if (!Enum.IsDefined(typeof(RowingStyle), rowing))
            {
                rowing = RowingStyle.Easy;
            }
            if (!Enum.IsDefined(typeof(QualityTier), qualityTier))
            {
                qualityTier = QualityTier.Medium;
            }
            if (!Enum.IsDefined(typeof(Handedness), dominantHand))
            {
                dominantHand = Handedness.Auto;
            }
            qualityTier = QualityTierDefaults.ClampForDevice(qualityTier, headsetModel);
            if (language == null)
            {
                language = "";
            }
            version = CurrentVersion;
        }

        private static float Finite(float value, float fallback)
        {
            return float.IsNaN(value) || float.IsInfinity(value) ? fallback : value;
        }
    }
}
