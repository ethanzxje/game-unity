using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MyVrGame.UI
{
    /// <summary>
    /// The guide card's world-space canvas (built by <c>MenuBuilder</c>, layout of the sheet's sample card "Talk to
    /// father"): writes a <see cref="GuideCardDefinition"/>'s texts into it and fades it. Hidden = canvas disabled.
    /// </summary>
    public sealed class GuideCardView : MonoBehaviour
    {
        [SerializeField] private Canvas canvas;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TMP_Text chipSmall;
        [SerializeField] private TMP_Text buttonLabel;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text mainLine;
        [SerializeField] private TMP_Text subLine;
        [SerializeField] private TMP_Text chipLarge;
        [SerializeField] private GameObject chipLargeRoot;
        [SerializeField] private Image art;

        /// <summary>Current opacity (tests).</summary>
        public float Alpha => group != null ? group.alpha : 0f;

        /// <summary>True while the canvas draws.</summary>
        public bool Visible => canvas != null && canvas.enabled;

        /// <summary>Texts on the card now (tests).</summary>
        public string TitleText => title != null ? title.text : "";

        public void Show(GuideCardDefinition card)
        {
            SetText(chipSmall, card.Chip);
            SetText(chipLarge, card.Chip);
            SetText(buttonLabel, card.ButtonLabel);
            SetText(title, card.Title);
            SetText(mainLine, card.MainLine);
            SetText(subLine, card.SubLine);
            if (subLine != null)
            {
                subLine.gameObject.SetActive(!string.IsNullOrEmpty(card.SubLine));
            }
            bool hasArt = card.ControllerArt != null;
            if (art != null)
            {
                art.sprite = card.ControllerArt;
                art.enabled = hasArt;
            }
            if (chipLargeRoot != null)
            {
                chipLargeRoot.SetActive(!hasArt);
            }
        }

        public void SetAlpha(float alpha)
        {
            if (group != null)
            {
                group.alpha = alpha;
            }
            bool on = alpha > 0.001f;
            if (canvas != null && canvas.enabled != on)
            {
                canvas.enabled = on;
            }
        }

        private static void SetText(TMP_Text target, string value)
        {
            if (target != null)
            {
                target.text = value;
            }
        }
    }
}
