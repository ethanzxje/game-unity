using UnityEngine;

namespace MyVrGame.Shore
{
    /// <summary>
    /// Keeps the walking body from stepping off a dock, stair side or porch into the water (02-gameplay.md 4b): a probe
    /// ahead of the body must find ground no more than <c>maxDrop</c> below the feet; when the full move fails, the
    /// X-only or Z-only part may still slide along the edge.
    /// </summary>
    public static class LedgeGuard
    {
        /// <summary>Largest drop (m) the body steps down; beyond it the ground counts as a ledge.</summary>
        public const float MaxDrop = 0.35f;

        /// <summary>True when the probe found walkable ground: a hit no lower than <paramref name="maxDrop"/> below the feet.</summary>
        public static bool IsGround(float footY, bool hit, float groundY, float maxDrop)
        {
            return hit && footY - groundY <= maxDrop;
        }

        /// <summary>
        /// The allowed part of a move: all of it when the full move has ground, else the X and/or Z parts whose own probe
        /// had ground. The vertical part (gravity, ramps) is always kept.
        /// </summary>
        public static Vector3 Filter(Vector3 move, bool fullOk, bool xOk, bool zOk)
        {
            if (fullOk)
            {
                return move;
            }
            return new Vector3(xOk ? move.x : 0f, move.y, zOk ? move.z : 0f);
        }
    }
}
