using UnityEngine;

namespace MyVrGame.UI
{
    /// <summary>
    /// One illustrated guide (G00–G09), shared by the in-game prompt and the Controls page.
    /// </summary>
    [CreateAssetMenu(menuName = "MyVrGame/UI/Guide Card", fileName = "GuideCard")]
    public sealed class GuideCardDefinition : ScriptableObject
    {
        [Tooltip("Sheet id, e.g. G01. Raised on the guide channels.")]
        [SerializeField] private string id = "";
        [Tooltip("Letter(s) in the gold chip, e.g. A, GRIP.")]
        [SerializeField] private string chip = "";
        [SerializeField] private string hand = "";
        [SerializeField] private string title = "";
        [SerializeField] private string mainLine = "";
        [Tooltip("Controller and action drawing with the active button in gold.")]
        [SerializeField] private Sprite controllerArt;
        [SerializeField] private GuideDoneRule doneRule = GuideDoneRule.External;
        [Tooltip("Seconds on screen before the card hides by itself; 0 = only when done.")]
        [SerializeField] private float timeoutSeconds;
        [Tooltip("Card yaw from the player's view when it appears (negative = left).")]
        [SerializeField] private float yawOffsetDegrees = -15f;
        [SerializeField] private float distance = 1.3f;
        [Tooltip("Card centre below eye level (sheet: 10–15°).")]
        [SerializeField] private float degreesBelowEye = 12f;

        public string Id => id;
        public string Chip => chip;
        public string Hand => hand;
        public string ButtonLabel => $"{chip} · {hand}";
        public string Title => title;
        public string MainLine => mainLine;
        public Sprite ControllerArt => controllerArt;
        public GuideDoneRule DoneRule => doneRule;
        public float TimeoutSeconds => timeoutSeconds;
        public float YawOffsetDegrees => yawOffsetDegrees;
        public float Distance => distance;
        public float DegreesBelowEye => degreesBelowEye;
    }
}
