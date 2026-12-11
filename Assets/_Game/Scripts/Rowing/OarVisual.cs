using UnityEngine;

namespace MyVrGame.Rowing
{
    /// <summary>
    /// Shows the boat model's own oar meshes on the physics oars (02-gameplay.md "Rowing" rule 4: the visual is the
    /// model with its oars; no second set of oars). The model's oar nodes are posed in the oar frame of
    /// <see cref="OarMath"/> by the art builder; here they copy the interpolated pose of their oar body after the
    /// physics, every frame. No allocation.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class OarVisual : MonoBehaviour
    {
        [SerializeField] private OarBody leftOar;
        [SerializeField] private OarBody rightOar;
        [SerializeField] private Transform leftVisual;
        [SerializeField] private Transform rightVisual;

        private void LateUpdate()
        {
            Follow(leftOar, leftVisual);
            Follow(rightOar, rightVisual);
        }

        private static void Follow(OarBody oar, Transform visual)
        {
            if (oar == null || visual == null)
            {
                return;
            }
            Transform t = oar.transform;
            visual.SetPositionAndRotation(t.position, t.rotation);
        }
    }
}
