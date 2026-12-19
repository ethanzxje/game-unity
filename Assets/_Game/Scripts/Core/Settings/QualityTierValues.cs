namespace MyVrGame.Core.Settings
{
    /// <summary>
    /// What a quality tier changes at run time, from 09-performance.md "Quality tiers" (starting points): the eye
    /// texture's render scale, fixed foveation and LOD bias. MSAA and shadows stay on the shared Mobile asset.
    /// </summary>
    public static class QualityTierValues
    {
        public static OVRManager.FoveatedRenderingLevel Foveation(QualityTier tier)
        {
            return QualityTierDefaults.Effective(tier) switch
            {
                QualityTier.Low => OVRManager.FoveatedRenderingLevel.High,
                QualityTier.High => OVRManager.FoveatedRenderingLevel.Low,
                _ => OVRManager.FoveatedRenderingLevel.Medium
            };
        }

        /// <summary>Render scale: Low 0.8, Medium 1.0, High 1.0 (1.2 only with measured headroom ≥ 20 %).</summary>
        public static float RenderScale(QualityTier tier)
        {
            return QualityTierDefaults.Effective(tier) == QualityTier.Low ? 0.8f : 1f;
        }

        /// <summary>
        /// Whether the eye texture scale is set here: players with XR running only. In the Editor (Meta XR Simulator) it
        /// does not change the eye texture (width stayed 1344 at 0.8, 2026-12-14), and setting it on every Persistent
        /// load is the prime suspect for the Editor crash in XRDisplaySubsystem::Shutdown after a full PlayMode run.
        /// </summary>
        public static bool SetsEyeScale(bool isEditor, bool xrEnabled)
        {
            return !isEditor && xrEnabled;
        }

        /// <summary>
        /// Whether the tier still has to be applied to the eye texture: it differs from the applied one and it can be
        /// set here now. Polled each frame by SettingsService so a start before XR is up applies once XR runs.
        /// </summary>
        public static bool TierPending(int appliedTier, QualityTier tier, bool isEditor, bool xrEnabled)
        {
            return appliedTier != (int)tier && SetsEyeScale(isEditor, xrEnabled);
        }

        /// <summary>LOD bias: Low 0.7, Medium 1.0, High 1.5.</summary>
        public static float LodBias(QualityTier tier)
        {
            switch (QualityTierDefaults.Effective(tier))
            {
                case QualityTier.Low: return 0.7f;
                case QualityTier.High: return 1.5f;
                default: return 1f;
            }
        }
    }
}
