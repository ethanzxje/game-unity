using UnityEngine;
using UnityEngine.Rendering;

namespace MyVrGame.Environment
{
    /// <summary>One shared blade fan. Submit before URP starts culling the XR camera.</summary>
    public sealed class Sea1Grass : MonoBehaviour
    {
        public Mesh blades;
        public Material material;
        public Matrix4x4[] placements;
        // The last blade is gone at 24 m in Sea1Tuft. Leave a metre for late head tracking.
        public const float DrawDistance = 25f;

        private readonly Matrix4x4[] batch = new Matrix4x4[128];
        private Camera eye;
        private float nextLookup;
        private bool warned;

        // The tracked eye lives in Persistent, loaded before Sea1. Retry while the rig is not up yet.
        private void FindEye()
        {
            if (Time.unscaledTime < nextLookup) return;
            nextLookup = Time.unscaledTime + 1f;
            eye = Camera.main;
            if (!eye && !warned && Time.unscaledTime > 5f)
            {
                warned = true;
                Debug.LogWarning("Sea1Grass: no MainCamera yet; blade fans are not drawn.", this);
            }
        }

        private void LateUpdate()
        {
            if (!eye) FindEye();
            if (!eye || !eye.isActiveAndEnabled || placements == null || !blades || !material) return;
            Vector3 head = eye.transform.position;
            var draw = new RenderParams(material)
            {
                // Keep the XR eye and the Editor's mono reference camera on the same instance list.
                layer = gameObject.layer,
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = true,
                // Instanced draws get no per-instance probe data; Off binds the scene ambient probe, not
                // whatever SH the previous renderer left behind.
                lightProbeUsage = LightProbeUsage.Off,
                reflectionProbeUsage = ReflectionProbeUsage.Off,
            };
            int count = 0;
            foreach (var placement in placements)
            {
                if ((placement.GetPosition() - head).sqrMagnitude > DrawDistance * DrawDistance) continue;
                batch[count++] = placement;
                if (count < batch.Length) continue;
                Graphics.RenderMeshInstanced(draw, blades, 0, batch, count);
                count = 0;
            }
            if (count > 0) Graphics.RenderMeshInstanced(draw, blades, 0, batch, count);
        }
    }
}
