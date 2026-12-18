using MyVrGame.Controls;
using UnityEngine;

namespace MyVrGame.Puzzle
{
    /// <summary>Held props use the same slide and crease rules as the visual palm, sweeping the box centre, not the model pivot.</summary>
    public static class HeldSweep
    {
        public const float Skin = 0.001f;
        public const float ReturnSeconds = 0.4f;
        internal const float TableTolerance = 0.005f;

        public static Vector3 Move(Vector3 from, Vector3 target, Vector3 offset, ISurfaceSweep box)
        {
            return HandSurfaceMath.Solve(from + offset, target + offset, box, Skin) - offset;
        }

        public static bool OnTable(Vector3 centre, float bottom)
        {
            return Supported(centre, bottom, LampRoomLayout.RepairTablePolar, LampRoomLayout.RepairTableSize, 0.02f)
                || Supported(centre, bottom, LampRoomLayout.LensTablePolar, LampRoomLayout.RepairTableSize, 0.02f)
                || Supported(centre, bottom, LampRoomLayout.DisplayTablePolar, LampRoomLayout.DisplayTableSize, 0f);
        }

        private static bool Supported(Vector3 centre, float bottom, Vector3 polar, Vector2 size, float topOffset)
        {
            if (Mathf.Abs(bottom - polar.z - topOffset) > TableTolerance)
            {
                return false;
            }
            Vector3 delta = centre - LampRoomLayout.Point(polar);
            Vector3 along = LampRoomLayout.Tangent(polar.x);
            return Mathf.Abs(Vector3.Dot(delta, along)) <= size.x * 0.5f &&
                Mathf.Abs(Vector3.Cross(delta, along).y) <= size.y * 0.5f;
        }
    }

    /// <summary>Oriented, query-only child box on HandSurface. Hands ignore triggers, other held boxes see them.</summary>
    internal sealed class HeldBox : ISurfaceSweep
    {
        private readonly RaycastHit[] hits = new RaycastHit[24];
        private readonly Collider[] overlaps = new Collider[24];
        private readonly BoxCollider shape;
        private readonly Transform lensSlot;
        private readonly int mask;
        private readonly Vector3 half;
        private readonly Vector3 offset;
        private Quaternion rotation;

        public HeldBox(BoxCollider shape, Transform lensSlot)
        {
            this.shape = shape;
            this.lensSlot = lensSlot;
            mask = 1 << shape.gameObject.layer;
            Vector3 scale = shape.transform.lossyScale;
            offset = Vector3.Scale(shape.center, scale);
            half = Vector3.Scale(shape.size, new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z))) * 0.5f;
        }

        public bool OnTable(Pose pose)
        {
            Vector3 centre = pose.position + pose.rotation * offset;
            Vector3 up = Quaternion.Inverse(pose.rotation) * Vector3.up;
            float height = Mathf.Abs(up.x) * half.x + Mathf.Abs(up.y) * half.y + Mathf.Abs(up.z) * half.z;
            float bottom = centre.y - height;
            if (!HeldSweep.OnTable(centre, bottom))
            {
                return false;
            }
            // A tilted book can have its centre over the table but its lowest edge hanging in space.
            const float probe = HeldSweep.TableTolerance + HeldSweep.Skin;
            int count = Physics.BoxCastNonAlloc(centre + Vector3.up * probe, half, Vector3.down, hits,
                pose.rotation, 2f * probe, mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = hits[i];
                if (hit.distance > 0f && hit.normal.y > 0.98f && Mathf.Abs(hit.point.y - bottom) <= HeldSweep.TableTolerance)
                {
                    return true;
                }
            }
            return false;
        }

        // The square proxy's corners overhang the round seat. Only its own lens assembly gets clearance near the hole.
        private bool AtSocket(Collider other, Vector3 centre)
        {
            return lensSlot != null && (centre - lensSlot.position).sqrMagnitude <= 0.30f * 0.30f &&
                other.transform.IsChildOf(lensSlot.parent);
        }

        public Pose Move(Pose from, Pose target)
        {
            rotation = from.rotation;
            Vector3 position = HeldSweep.Move(from.position, target.position, rotation * offset, this);
            // A cast translates at fixed orientation. Sample large turns too: a 180° flip can have two clear ends.
            int steps = Mathf.Max(1, Mathf.CeilToInt(Quaternion.Angle(from.rotation, target.rotation) / 10f));
            for (int step = 1; step <= steps; step++)
            {
                Quaternion next = step == steps ? target.rotation : Quaternion.Slerp(from.rotation, target.rotation, (float)step / steps);
                int count = Physics.OverlapBoxNonAlloc(position + next * offset, half, overlaps, next, mask, QueryTriggerInteraction.Collide);
                for (int i = 0; i < count; i++)
                {
                    if (overlaps[i] != shape && !AtSocket(overlaps[i], position))
                    {
                        return new Pose(position, rotation);
                    }
                }
                rotation = next;
            }
            return new Pose(position, rotation);
        }

        public Vector3 Unstick(Pose pose)
        {
            // Re-grabbing a gliding prop can start inside a surface. Cast queries alone cannot resolve that pose.
            int count = Physics.OverlapBoxNonAlloc(pose.position + pose.rotation * offset, half, overlaps, pose.rotation,
                mask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                Collider other = overlaps[i];
                if (other != shape && !AtSocket(other, pose.position) && Physics.ComputePenetration(shape, pose.position, pose.rotation, other,
                    other.transform.position, other.transform.rotation, out Vector3 normal, out float depth))
                {
                    pose.position += normal * (depth + HeldSweep.Skin);
                }
            }
            return pose.position;
        }

        public bool Sweep(Vector3 origin, Vector3 direction, float distance, out float hitDistance, out Vector3 normal)
        {
            // Exact resting contact is reported as an initial overlap with normal = -direction. A sub-skin inset
            // keeps a box resting on its authored table free to lift and slide.
            Vector3 inset = half - Vector3.one * 0.00025f;
            int count = Physics.BoxCastNonAlloc(origin, inset, direction, hits, rotation, distance, mask, QueryTriggerInteraction.Collide);
            hitDistance = float.PositiveInfinity;
            normal = Vector3.zero;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = hits[i];
                if (hit.collider == shape || hit.distance >= hitDistance || AtSocket(hit.collider, origin + direction * hit.distance))
                {
                    continue;
                }
                hitDistance = hit.distance;
                normal = hit.normal;
            }
            return hitDistance < float.PositiveInfinity;
        }
    }
}
