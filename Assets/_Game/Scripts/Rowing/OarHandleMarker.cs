using UnityEngine;

namespace MyVrGame.Rowing
{
    /// <summary>
    /// Teaching aid (02-gameplay.md "Rowing", feedback): a small ball on the oar's handle, where the hand belongs.
    /// It swells while the blade is in the water, so the player sees the catch and the release of every stroke and
    /// finds the rhythm. A child of the oar, so it moves with it; only its scale changes here. No allocation.
    /// </summary>
    public sealed class OarHandleMarker : MonoBehaviour
    {
        [SerializeField] private OarBody oar;
        [Tooltip("Diameter out of the water / in the water, m.")]
        [SerializeField] private float restSize = 0.05f;
        [SerializeField] private float catchSize = 0.08f;
        [Tooltip("Seconds to grow or shrink.")]
        [SerializeField] private float blend = 0.08f;

        private float size;

        private void OnEnable()
        {
            size = restSize;
            transform.localScale = Vector3.one * size;
        }

        private void Update()
        {
            if (oar == null)
            {
                return;
            }
            float target = oar.InWater ? catchSize : restSize;
            size = Mathf.MoveTowards(size, target, Mathf.Abs(catchSize - restSize) * Time.deltaTime / Mathf.Max(1e-3f, blend));
            transform.localScale = Vector3.one * size;
        }
    }
}
