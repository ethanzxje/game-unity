using UnityEngine;

namespace MyVrGame.Boat
{
    /// <summary>Reads the visible Sea1 hull pose for water shading. Never moves the rig, boat or water physics.</summary>
    public sealed class Sea1WaterOpticalAnchor : MonoBehaviour
    {
        private static readonly int Hull = Shader.PropertyToID("_Sea1HullPose");
        private static readonly int Bow = Shader.PropertyToID("_Sea1HullBow");
        [SerializeField] private BoatBody boat;
        private float visibleSpeed;

        public void SetBoat(BoatBody source) => boat = source;

        private void LateUpdate()
        {
            if (boat == null || boat.Body == null)
            {
                return;
            }
            Transform t = boat.transform;
            Vector3 p = t.position;
            Vector3 z = t.forward;
            Shader.SetGlobalVector(Hull, new Vector4(p.x, p.z, p.y, 1f));
            // Only the optical wake energy is smoothed. Do not pass stepped Rigidbody speed into its opacity.
            visibleSpeed = Mathf.Lerp(visibleSpeed, boat.ForwardSpeed, 1f - Mathf.Exp(-Time.deltaTime / .10f));
            Shader.SetGlobalVector(Bow, new Vector4(z.x, z.z, visibleSpeed, 0f));
        }

        private void OnDisable()
        {
            visibleSpeed = 0f;
            Shader.SetGlobalVector(Hull, Vector4.zero);
            Shader.SetGlobalVector(Bow, Vector4.zero);
        }
    }
}
