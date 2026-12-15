using MyVrGame.Core.Settings;
using UnityEngine;

namespace MyVrGame.UI
{
    /// <summary>
    /// What each settings control of the pause menu does to <see cref="GameSettings"/> (06-ui-ux.md Settings page),
    /// and which value a control shows as selected. Plain C#.
    /// </summary>
    public static class SettingsEdits
    {
        public static bool IsSlider(MenuControlId id)
        {
            return id == MenuControlId.MasterVolume || id == MenuControlId.MusicVolume
                || id == MenuControlId.EffectsVolume || id == MenuControlId.VoiceVolume;
        }

        /// <summary>Volume 0..1 behind a slider (0 for anything else).</summary>
        public static float GetVolume(MenuControlId id, GameSettings s)
        {
            switch (id)
            {
                case MenuControlId.MasterVolume: return s.masterVolume;
                case MenuControlId.MusicVolume: return s.musicVolume;
                case MenuControlId.EffectsVolume: return s.effectsVolume;
                case MenuControlId.VoiceVolume: return s.voiceVolume;
                default: return 0f;
            }
        }

        /// <summary>Set a volume, clamped to 0..1 and snapped to <paramref name="step"/>; true when it changed.</summary>
        public static bool SetVolume(MenuControlId id, GameSettings s, float value01, float step)
        {
            float v = Mathf.Clamp01(float.IsNaN(value01) ? 0f : value01);
            if (step > 0f)
            {
                v = Mathf.Clamp01(Mathf.Round(v / step) * step);
            }
            float before = GetVolume(id, s);
            if (Mathf.Abs(before - v) < 1e-4f)
            {
                return false;
            }
            switch (id)
            {
                case MenuControlId.MasterVolume: s.masterVolume = v; break;
                case MenuControlId.MusicVolume: s.musicVolume = v; break;
                case MenuControlId.EffectsVolume: s.effectsVolume = v; break;
                case MenuControlId.VoiceVolume: s.voiceVolume = v; break;
                default: return false;
            }
            return true;
        }

        /// <summary>Apply a button press; true when a setting changed. Vignette arrows stop at Off and High.</summary>
        public static bool Apply(MenuControlId id, GameSettings s)
        {
            switch (id)
            {
                case MenuControlId.RowingEasy: return Set(ref s.rowing, RowingStyle.Easy);
                case MenuControlId.RowingRealistic: return Set(ref s.rowing, RowingStyle.Realistic);
                case MenuControlId.BoatMotionNone: return Set(ref s.boatMotion, BoatMotionLevel.None);
                case MenuControlId.BoatMotionSubtle: return Set(ref s.boatMotion, BoatMotionLevel.Subtle);
                case MenuControlId.WalkDirectionLook: return Set(ref s.walkDirection, WalkDirection.Look);
                case MenuControlId.WalkDirectionLookAtStart: return Set(ref s.walkDirection, WalkDirection.LookAtStart);
                case MenuControlId.QualityLow: return Set(ref s.qualityTier, QualityTier.Low);
                case MenuControlId.QualityMedium: return Set(ref s.qualityTier, QualityTier.Medium);
                case MenuControlId.QualityHigh: return Set(ref s.qualityTier, QualityTier.High);
                case MenuControlId.SubtitlesOn: return SetBool(ref s.subtitles, true);
                case MenuControlId.SubtitlesOff: return SetBool(ref s.subtitles, false);
                case MenuControlId.VignettePrevious:
                    return Set(ref s.onFootVignette, (VignetteLevel)Mathf.Max((int)VignetteLevel.Off, (int)s.onFootVignette - 1));
                case MenuControlId.VignetteNext:
                    return Set(ref s.onFootVignette, (VignetteLevel)Mathf.Min((int)VignetteLevel.High, (int)s.onFootVignette + 1));
                default:
                    return false;
            }
        }

        /// <summary>True when a segmented control shows <paramref name="id"/> as the chosen value.</summary>
        public static bool IsSelected(MenuControlId id, GameSettings s)
        {
            switch (id)
            {
                case MenuControlId.RowingEasy: return s.rowing == RowingStyle.Easy;
                case MenuControlId.RowingRealistic: return s.rowing == RowingStyle.Realistic;
                case MenuControlId.BoatMotionNone: return s.boatMotion == BoatMotionLevel.None;
                case MenuControlId.BoatMotionSubtle: return s.boatMotion == BoatMotionLevel.Subtle;
                case MenuControlId.WalkDirectionLook: return s.walkDirection == WalkDirection.Look;
                case MenuControlId.WalkDirectionLookAtStart: return s.walkDirection == WalkDirection.LookAtStart;
                // Auto shows as the device default it resolves to (QualityTierDefaults, Medium on every Quest).
                case MenuControlId.SubtitlesOn: return s.subtitles;
                case MenuControlId.SubtitlesOff: return !s.subtitles;
                case MenuControlId.QualityLow: return QualityTierDefaults.Effective(s.qualityTier) == QualityTier.Low;
                case MenuControlId.QualityMedium: return QualityTierDefaults.Effective(s.qualityTier) == QualityTier.Medium;
                case MenuControlId.QualityHigh: return QualityTierDefaults.Effective(s.qualityTier) == QualityTier.High;
                default: return false;
            }
        }

        private static bool SetBool(ref bool field, bool value)
        {
            if (field == value)
            {
                return false;
            }
            field = value;
            return true;
        }

        private static bool Set<T>(ref T field, T value) where T : struct, System.Enum
        {
            if (System.Collections.Generic.EqualityComparer<T>.Default.Equals(field, value))
            {
                return false;
            }
            field = value;
            return true;
        }
    }
}
