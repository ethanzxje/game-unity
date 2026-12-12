using UnityEngine;

namespace MyVrGame.UI
{
    /// <summary>
    /// One guide card from the team sheet tab "guide" (G01–G09): the texts printed on it (English, decision
    /// 2026-12-12), when it hides, and where it floats. Built by <c>MenuBuilder</c> from the sheet snapshot in
    /// docs/game/team-sheet/04-puzzle-controls-guide.md; the controller drawing is filled in when Rose's art arrives.
    /// </summary>
    [CreateAssetMenu(menuName = "MyVrGame/UI/Guide Card", fileName = "GuideCard")]
    public sealed class GuideCardDefinition : ScriptableObject
    {
        [Tooltip("Sheet id, e.g. G01. Raised on the guide channels.")]
        [SerializeField] private string id = "";
        [Tooltip("Letter(s) in the gold chip, e.g. A, GRIP.")]
        [SerializeField] private string chip = "";
        [Tooltip("Button label line, e.g. A · RIGHT CONTROLLER.")]
        [SerializeField] private string buttonLabel = "";
        [SerializeField] private string title = "";
        [SerializeField] private string mainLine = "";
        [SerializeField] private string subLine = "";
        [Tooltip("Controller line drawing with the button in gold (sheet column E); empty = the chip is shown large.")]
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
        public string ButtonLabel => buttonLabel;
        public string Title => title;
        public string MainLine => mainLine;
        public string SubLine => subLine;
        public Sprite ControllerArt => controllerArt;
        public GuideDoneRule DoneRule => doneRule;
        public float TimeoutSeconds => timeoutSeconds;
        public float YawOffsetDegrees => yawOffsetDegrees;
        public float Distance => distance;
        public float DegreesBelowEye => degreesBelowEye;
    }
}
