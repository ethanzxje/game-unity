using MyVrGame.Water;
using UnityEngine;

namespace MyVrGame.Boat
{
    /// <summary>
    /// Water forces on a floating body from its closed hull proxy (kit boat-physics, reference §1): every triangle is
    /// cut at the local water surface; each submerged piece gets the exact hydrostatic force and torque of a linear
    /// pressure field (no residual torque from applying the force at the centre) and a drag from its velocity relative
    /// to the water (current and orbital velocity subtracted), anisotropic in the body axes. Plain C#, no allocation
    /// per call: one water sample per vertex into preallocated buffers.
    /// </summary>
    public sealed class HullForces
    {
        private readonly HullMesh mesh;
        private readonly Vector3[] world;
        private readonly float[] depth;
        private readonly Vector3[] waterVelocity;

        // Accumulators of the running Compute call (fields: no closures, no ref structs through the helpers).
        private Vector3 force;
        private Vector3 torque;
        private Vector3 buoyancy;
        private float volume;
        private float wetted;
        private Vector3 com;
        private Vector3 velocity;
        private Vector3 angularVelocity;
        private Quaternion rotation;
        private Quaternion inverseRotation;
        private HullDrag drag;

        public HullForces(HullMesh mesh)
        {
            this.mesh = mesh;
            world = new Vector3[mesh.Vertices.Length];
            depth = new float[mesh.Vertices.Length];
            waterVelocity = new Vector3[mesh.Vertices.Length];
        }

        public HullMesh Mesh => mesh;

        /// <summary>
        /// Water force and torque on the body at <paramref name="position"/> / <paramref name="bodyRotation"/> (pose
        /// of the mesh frame), moving with <paramref name="linearVelocity"/> (of the centre of mass) and
        /// <paramref name="bodyAngularVelocity"/>, at water time <paramref name="t"/>. Torque is about
        /// <paramref name="centerOfMass"/> (world). A null <paramref name="water"/> gives zero (no water loaded).
        /// </summary>
        public void Compute(Vector3 position, Quaternion bodyRotation, Vector3 centerOfMass, Vector3 linearVelocity,
            Vector3 bodyAngularVelocity, WaterQuery water, float t, in HullDrag coefficients, out HullResult result)
        {
            result = default;
            if (water == null)
            {
                return;
            }
            force = Vector3.zero;
            torque = Vector3.zero;
            buoyancy = Vector3.zero;
            volume = 0f;
            wetted = 0f;
            com = centerOfMass;
            velocity = linearVelocity;
            angularVelocity = bodyAngularVelocity;
            rotation = bodyRotation;
            inverseRotation = Quaternion.Inverse(bodyRotation);
            drag = coefficients;

            Vector3[] local = mesh.Vertices;
            float maxDepth = float.NegativeInfinity;
            for (int i = 0; i < local.Length; i++)
            {
                Vector3 w = position + bodyRotation * local[i];
                water.Sample(w.x, w.z, t, out WaterPoint p);
                world[i] = w;
                depth[i] = p.SurfaceY - w.y;
                waterVelocity[i] = p.Velocity;
                if (depth[i] > maxDepth)
                {
                    maxDepth = depth[i];
                }
            }

            int[] tris = mesh.Triangles;
            Vector3[] normals = mesh.Normals;
            for (int i = 0, n = 0; i < tris.Length; i += 3, n++)
            {
                int ia = tris[i], ib = tris[i + 1], ic = tris[i + 2];
                float ha = depth[ia], hb = depth[ib], hc = depth[ic];
                if (ha <= 0f && hb <= 0f && hc <= 0f)
                {
                    continue;
                }
                Vector3 normal = bodyRotation * normals[n];
                Vector3 flow = (waterVelocity[ia] + waterVelocity[ib] + waterVelocity[ic]) * (1f / 3f);
                Vector3 a = world[ia], b = world[ib], c = world[ic];
                // Sort so that ha ≥ hb ≥ hc (the normal is kept, so the order of the corners does not matter).
                if (ha < hb) { Swap(ref a, ref b); Swap(ref ha, ref hb); }
                if (hb < hc) { Swap(ref b, ref c); Swap(ref hb, ref hc); }
                if (ha < hb) { Swap(ref a, ref b); Swap(ref ha, ref hb); }
                if (hc >= 0f)
                {
                    AddPiece(a, b, c, ha, hb, hc, normal, flow);
                }
                else if (hb >= 0f)
                {
                    Vector3 ac = a + (c - a) * (ha / (ha - hc));
                    Vector3 bc = b + (c - b) * (hb / (hb - hc));
                    AddPiece(a, b, bc, ha, hb, 0f, normal, flow);
                    AddPiece(a, bc, ac, ha, 0f, 0f, normal, flow);
                }
                else
                {
                    Vector3 ab = a + (b - a) * (ha / (ha - hb));
                    Vector3 ac = a + (c - a) * (ha / (ha - hc));
                    AddPiece(a, ab, ac, ha, 0f, 0f, normal, flow);
                }
            }

            // Radiation-style angular damping (kit boat-physics rule 6), scaled by how much of the hull is wet.
            if (wetted > 0f && drag.ReferenceWettedArea > 0f)
            {
                float share = Mathf.Clamp01(wetted / drag.ReferenceWettedArea);
                Vector3 w = inverseRotation * bodyAngularVelocity;
                Vector3 damp = new Vector3(
                    -(drag.AngularLinear.x + drag.AngularQuadratic.x * Mathf.Abs(w.x)) * w.x,
                    -(drag.AngularLinear.y + drag.AngularQuadratic.y * Mathf.Abs(w.y)) * w.y,
                    -(drag.AngularLinear.z + drag.AngularQuadratic.z * Mathf.Abs(w.z)) * w.z) * share;
                torque += bodyRotation * damp;
            }

            result.Force = force;
            result.Torque = torque;
            result.Buoyancy = buoyancy;
            result.SubmergedVolume = volume;
            result.WettedArea = wetted;
            result.Draft = maxDepth;
        }

        private void AddPiece(Vector3 a, Vector3 b, Vector3 c, float ha, float hb, float hc, Vector3 normal, Vector3 flow)
        {
            float area = 0.5f * Vector3.Cross(b - a, c - a).magnitude;
            if (area < 1e-9f)
            {
                return;
            }
            float hSum = ha + hb + hc;
            float rhoG = drag.Density * drag.Gravity;
            Vector3 ra = a - com, rb = b - com, rc = c - com;

            // Hydrostatic: pressure ρ·g·h is linear over the piece, so force and first moment are exact.
            Vector3 fb = normal * (-rhoG * area * hSum * (1f / 3f));
            Vector3 moment = (hSum * (ra + rb + rc) + ha * ra + hb * rb + hc * rc) * (area * (1f / 12f));
            force += fb;
            buoyancy += fb;
            torque += Vector3.Cross(moment, normal) * -rhoG;
            volume += hSum * (1f / 3f) * area * -normal.y;
            wetted += area;

            // Drag at the piece centre from the velocity relative to the water, per body axis.
            Vector3 r = (ra + rb + rc) * (1f / 3f);
            Vector3 v = inverseRotation * (velocity + Vector3.Cross(angularVelocity, r) - flow);
            Vector3 fl = new Vector3(
                -(drag.Linear.x + drag.Quadratic.x * Mathf.Abs(v.x)) * v.x,
                -(drag.Linear.y + drag.Quadratic.y * Mathf.Abs(v.y)) * v.y,
                -(drag.Linear.z + drag.Quadratic.z * Mathf.Abs(v.z)) * v.z) * area;
            Vector3 fd = rotation * fl;
            force += fd;
            torque += Vector3.Cross(r, fd);
        }

        private static void Swap(ref Vector3 x, ref Vector3 y)
        {
            Vector3 t = x;
            x = y;
            y = t;
        }

        private static void Swap(ref float x, ref float y)
        {
            float t = x;
            x = y;
            y = t;
        }
    }
}
