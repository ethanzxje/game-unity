using System;
using System.Collections;
using MyVrGame.Core.Flow;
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
        [SerializeField] private ScreenFader fader;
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
            if (changingTier)
            {
                StopAllCoroutines();
                changingTier = false;
                if (fader != null) fader.SetAlpha(0f, ScreenFader.Layer.Quality);
            }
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
        private bool changingTier;

#if UNITY_ANDROID && !UNITY_EDITOR
        private void OnApplicationPause(bool paused)
        {
            // Quest recreates the OpenXR session and its eye buffers after sleep.
            if (!paused) appliedTier = -1;
        }
#endif

        private void Apply()
        {
            AudioListener.volume = current.masterVolume;
            if (walkingVignette != null)
            {
                walkingVignette.Level = current.onFootVignette;
            }
            if (changingTier || appliedTier == (int)current.qualityTier) return;
            if (appliedTier < 0 || fader == null ||
                QualityTierDefaults.Effective((QualityTier)appliedTier) == QualityTierDefaults.Effective(current.qualityTier))
            {
                ApplyTier();
                return;
            }
            StartCoroutine(ChangeTier());
        }

        private IEnumerator ChangeTier()
        {
            changingTier = true;
            do
            {
                yield return fader.FadeTo(1f, layer: ScreenFader.Layer.Quality);
                ApplyTier();
                yield return null; // The first frame with the new eye buffers stays black.
                yield return fader.FadeTo(0f, layer: ScreenFader.Layer.Quality);
            }
            while (appliedTier >= 0 && appliedTier != (int)current.qualityTier);
            changingTier = false;
        }

        private void ApplyTier()
        {
            if (!Application.isEditor)
            {
                QualitySettings.lodBias = QualityTierValues.LodBias(current.qualityTier);
                if (!QualityTierValues.SetsEyeScale(false, UnityEngine.XR.XRSettings.enabled))
                {
                    appliedTier = -1; // Retry on XR startup.
                    return;
                }
                // Auto, Medium and High share an eye scale. Avoid reallocating the swapchain between them.
                float scale = QualityTierValues.RenderScale(current.qualityTier);
                if (!Mathf.Approximately(UnityEngine.XR.XRSettings.eyeTextureResolutionScale, scale))
                {
                    UnityEngine.XR.XRSettings.eyeTextureResolutionScale = scale;
                }
#if UNITY_ANDROID && !UNITY_EDITOR
                OVRManager.foveatedRenderingLevel = QualityTierValues.Foveation(current.qualityTier);
#endif
            }
            appliedTier = (int)current.qualityTier;
        }
    }
}
