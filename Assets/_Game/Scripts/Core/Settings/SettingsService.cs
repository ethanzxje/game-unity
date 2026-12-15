using System;
using MyVrGame.Core.Comfort;
using UnityEngine;

namespace MyVrGame.Core.Settings
{
    /// <summary>
    /// Owns the live <see cref="GameSettings"/> (persistent scene): loads <c>settings.json</c> on Awake
    /// (<see cref="GameSettingsStore"/>, 08-architecture.md Save data), registers them in the
    /// <see cref="GameSettingsAnchor"/>, applies what lives in Core (listener volume, walking vignette) and writes the
    /// file on <see cref="Save"/>. The pause menu edits <see cref="Current"/>, then calls <see cref="NotifyChanged"/>
    /// (live) and <see cref="Save"/> (when an edit is finished). Music / effects / voice volumes wait for the mixer.
    /// </summary>
    public sealed class SettingsService : MonoBehaviour
    {
        [SerializeField] private GameSettingsAnchor anchor;
        [Tooltip("Walking vignette on the rig (GameSettings.onFootVignette).")]
        [SerializeField] private ComfortVignette walkingVignette;
        [SerializeField] private string fileName = "settings.json";

        private GameSettingsStore store;
        private GameSettings current;

        /// <summary>The live settings (never null after Awake).</summary>
        public GameSettings Current => current;

        /// <summary>Number of successful writes (tests).</summary>
        public int SaveCount { get; private set; }

        /// <summary>True when the last <see cref="Save"/> could not write the file (the menu tells the player).</summary>
        public bool LastSaveFailed { get; private set; }

        /// <summary>True when the file existed but could not be read at start, so defaults are in use (menu notice).</summary>
        public bool LoadWasReset { get; private set; }

        private void Awake()
        {
            store = new GameSettingsStore(Application.persistentDataPath, fileName);
            try
            {
                current = store.Load(SystemInfo.deviceModel);
                LoadWasReset = store.LastLoadWasReset;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"SettingsService: could not read settings, using defaults ({e.Message}).");
                current = GameSettings.CreateDefault();
                current.Sanitize(SystemInfo.deviceModel);
                LoadWasReset = true;
            }
        }

        private void OnEnable()
        {
            Apply();
            if (anchor != null)
            {
                anchor.Set(current);
            }
        }

        private void OnDisable()
        {
            if (anchor != null)
            {
                anchor.Clear(current);
            }
        }

        private void Update()
        {
            // An Apply before XR was up left the tier pending (review 2026-12-14): apply it once XR runs. No allocation.
            if (current != null && QualityTierValues.TierPending(appliedTier, current.qualityTier, Application.isEditor,
                UnityEngine.XR.XRSettings.enabled))
            {
                Apply();
            }
        }

        /// <summary>Apply the live settings and tell every listener (after an edit; no file write).</summary>
        public void NotifyChanged()
        {
            Apply();
            if (anchor != null)
            {
                anchor.Raise();
            }
        }

        /// <summary>Write the live settings to disk (sanitized). A failed write is logged, never thrown at the menu.</summary>
        public void Save()
        {
            try
            {
                store.Save(current, SystemInfo.deviceModel);
                SaveCount++;
                LastSaveFailed = false;
            }
            catch (Exception e)
            {
                LastSaveFailed = true;
                Debug.LogWarning($"SettingsService: could not write {store.FilePath} ({e.Message}).");
            }
        }

        private int appliedTier = -1;

        private void Apply()
        {
            AudioListener.volume = current.masterVolume;
            if (walkingVignette != null)
            {
                walkingVignette.Level = current.onFootVignette;
            }
            // Quality tier (09-performance.md "Quality tiers"): render scale and LOD bias; other systems read the tier
            // from the settings anchor (e.g. water leaves).
            // Only on a tier change (review 2026-12-14): Apply runs on every slider step, and re-setting the eye
            // texture scale can reallocate the swapchain on Quest (a hitch).
            if (appliedTier == (int)current.qualityTier)
            {
                return;
            }
            if (!Application.isEditor)
            {
                // In the Editor this would write the project's quality settings asset; players only.
                QualitySettings.lodBias = QualityTierValues.LodBias(current.qualityTier);
            }
            if (QualityTierValues.SetsEyeScale(Application.isEditor, UnityEngine.XR.XRSettings.enabled))
            {
                UnityEngine.XR.XRSettings.eyeTextureResolutionScale = QualityTierValues.RenderScale(current.qualityTier);
                // Marked applied only once XR took it (review 2026-12-14): Update retries while TierPending.
                appliedTier = (int)current.qualityTier;
            }
        }
    }
}
