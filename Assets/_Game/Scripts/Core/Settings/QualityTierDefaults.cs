using System;

namespace MyVrGame.Core.Settings
{
    /// <summary>
    /// Device defaults and limits for the quality tier (09-performance.md "Quality tiers"). Pure functions of the
    /// headset model string; the bridge that reads the real device name comes later.
    /// </summary>
    public static class QualityTierDefaults
    {
        /// <summary>True for a Quest 3S (case-insensitive, spaces ignored); checked before "Quest 3".</summary>
        public static bool IsQuest3S(string headsetModel)
        {
            return Normalize(headsetModel).Contains("quest3s");
        }

        /// <summary>Default tier: Medium for Quest 3, Quest 3S and unknown or empty models.</summary>
        public static QualityTier ForDevice(string headsetModel)
        {
            return QualityTier.Medium;
        }

        /// <summary>Highest tier the device holds the target refresh rate with: Medium on a Quest 3S, else High.</summary>
        public static QualityTier MaxForDevice(string headsetModel)
        {
            return IsQuest3S(headsetModel) ? QualityTier.Medium : QualityTier.High;
        }

        /// <summary>Cap High to the device maximum; other tiers (including Auto) are unchanged.</summary>
        public static QualityTier ClampForDevice(QualityTier tier, string headsetModel)
        {
            if (tier == QualityTier.High && MaxForDevice(headsetModel) < QualityTier.High)
            {
                return MaxForDevice(headsetModel);
            }
            return tier;
        }

        /// <summary>The tier in effect: Auto means the default (Medium on every supported headset).</summary>
        public static QualityTier Effective(QualityTier tier)
        {
            return tier == QualityTier.Auto ? ForDevice("") : tier;
        }

        /// <summary>Turn Auto into the device default once. Returns true when the settings changed.</summary>
        public static bool Resolve(GameSettings settings, string headsetModel)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }
            if (settings.qualityTier != QualityTier.Auto)
            {
                return false;
            }
            settings.qualityTier = ForDevice(headsetModel);
            return true;
        }

        private static string Normalize(string model)
        {
            return string.IsNullOrEmpty(model)
                ? ""
                : model.Replace(" ", "").Replace("_", "").Replace("-", "").ToLowerInvariant();
        }
    }
}
