using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MyVrGame.UI
{
    /// <summary>
    /// One interactive element of the pause menu (built by <c>MenuBuilder</c>): its id, its hit area (this
    /// RectTransform) and the graphics the view recolours for normal / hover / selected / pressed. Sliders also have a
    /// track, a fill, a knob and a value label. No logic of its own.
    /// </summary>
    public sealed class MenuControl : MonoBehaviour
    {
        [SerializeField] private MenuControlId id;
        [SerializeField] private Image fill;
        [SerializeField] private Image outline;
        [SerializeField] private TMP_Text label;
        [Header("Slider only")]
        [SerializeField] private RectTransform track;
        [SerializeField] private RectTransform trackFill;
        [SerializeField] private RectTransform knob;
        [SerializeField] private TMP_Text valueLabel;

        public MenuControlId Id => id;
        public Image Fill => fill;
        public Image Outline => outline;
        public TMP_Text Label => label;
        public RectTransform Track => track;
        public RectTransform TrackFill => trackFill;
        public RectTransform Knob => knob;
        public TMP_Text ValueLabel => valueLabel;
        public RectTransform Rect => (RectTransform)transform;
    }
}
