using System.Collections;
using UnityEngine;

namespace MyVrGame.Core.Flow
{
    /// <summary>
    /// Fades the whole view of both eyes to a color and back (comfort rule: every scene change, teleport and
    /// load happens behind a fade). Sits on a quad parented to the XR camera; its material uses the
    /// MyVrGame/ScreenFade shader, which draws a full-screen triangle in clip space for each eye, so the quad's
    /// size and distance do not matter as long as it stays in front of the camera (not frustum-culled).
    /// The renderer is disabled while fully transparent, so the fader costs nothing during play.
    /// </summary>
    [RequireComponent(typeof(MeshRenderer))]
    public sealed class ScreenFader : MonoBehaviour
    {
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        /// <summary>
        /// Longest time one frame may advance a fade (s). A hitch frame (resume after focus loss, a load) can report
        /// an unscaled delta longer than the whole fade; without this cap the fade would jump to its end in one
        /// frame and the recenter / scene change it hides would be seen (07-comfort.md: changes behind a fade).
        /// </summary>
        public const float MaxFadeStep = 1f / 30f;

        /// <summary>Time one frame advances a fade: the frame delta, capped at <see cref="MaxFadeStep"/>.</summary>
        public static float FadeStep(float unscaledDeltaTime) => Mathf.Clamp(unscaledDeltaTime, 0f, MaxFadeStep);

        [SerializeField] private Color color = Color.black;
        [Tooltip("Seconds to fade to opaque. Value from the comfort doc (fade duration).")]
        [SerializeField] private float fadeOutSeconds = 0.2f;
        [Tooltip("Seconds to fade back to clear. Value from the comfort doc (fade duration).")]
        [SerializeField] private float fadeInSeconds = 0.2f;
        [Tooltip("Start fully opaque; GameFlow fades in once the first scene is ready.")]
        [SerializeField] private bool startOpaque = true;

        private MeshRenderer meshRenderer;
        private MaterialPropertyBlock block;
        private float alpha;
        private float cutAlpha;

        /// <summary>Scene and recenter opacity. Recenter must never restore a transient story fade.</summary>
        public float Alpha => alpha;
        public float ViewAlpha => Mathf.Max(alpha, cutAlpha);

        private void Awake()
        {
            meshRenderer = GetComponent<MeshRenderer>();
            block = new MaterialPropertyBlock();
            SetAlpha(startOpaque ? 1f : 0f);
        }

        /// <summary>Fade to <paramref name="target"/> opacity (0..1); yield it from a coroutine.</summary>
        public IEnumerator FadeTo(float target)
        {
            return FadeTo(target, Mathf.Clamp01(target) > alpha ? fadeOutSeconds : fadeInSeconds);
        }

        /// <summary>
        /// Fade to <paramref name="target"/> over <paramref name="seconds"/> (chapter changes use 0.5 s, 07-comfort.md);
        /// a value ≤ 0 falls back to the configured in-chapter duration.
        /// </summary>
        public IEnumerator FadeTo(float target, float seconds, bool cut = false)
        {
            target = Mathf.Clamp01(target);
            float start = cut ? cutAlpha : alpha;
            float duration = seconds > 0f ? seconds : (target > start ? fadeOutSeconds : fadeInSeconds);
            float t = 0f;
            while (t < duration)
            {
                // Unscaled time: fades must also work while the game is paused (timeScale 0).
                t += FadeStep(Time.unscaledDeltaTime);
                SetAlpha(Mathf.Lerp(start, target, duration > 0f ? t / duration : 1f), cut);
                yield return null;
            }
            SetAlpha(target, cut);
        }

        /// <summary>Set the opacity at once (no animation).</summary>
        public void SetAlpha(float value, bool cut = false)
        {
            if (cut) cutAlpha = Mathf.Clamp01(value);
            else alpha = Mathf.Clamp01(value);
            if (meshRenderer == null)
            {
                return;
            }
            Color c = color;
            c.a = ViewAlpha;
            block.SetColor(ColorId, c);
            meshRenderer.SetPropertyBlock(block);
            meshRenderer.enabled = c.a > 0f;
        }
    }
}
