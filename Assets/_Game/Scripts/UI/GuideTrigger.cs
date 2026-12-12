using MyVrGame.Core.Events;
using UnityEngine;

namespace MyVrGame.UI
{
    /// <summary>
    /// Requests one guide card a fixed game time after the scene starts. Stand-in for the story triggers that do not
    /// exist yet (G01 belongs after the father's line (1) at the start of scene 3, 06-ui-ux.md "Guide cards").
    /// </summary>
    public sealed class GuideTrigger : MonoBehaviour
    {
        [SerializeField] private StringEventChannel guideRequested;
        [SerializeField] private string cardId = "G01";
        [SerializeField] private float delaySeconds = 8f;

        private float elapsed;
        private bool fired;

        private void OnEnable()
        {
            elapsed = 0f;
            fired = false;
        }

        private void Update()
        {
            if (fired)
            {
                return;
            }
            elapsed += Time.deltaTime;
            if (elapsed >= delaySeconds && guideRequested != null)
            {
                fired = true;
                guideRequested.Raise(cardId);
            }
        }
    }
}
