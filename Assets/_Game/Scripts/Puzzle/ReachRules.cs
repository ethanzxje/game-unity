using UnityEngine;

namespace MyVrGame.Puzzle
{
    /// <summary>
    /// "Out of reach" for puzzle objects that are not held (02-gameplay.md §5, <see cref="ReturnToPlace"/>). The player
    /// stands and walks in the lamp room, so reach is measured from the player's head, not from a seat.
    /// </summary>
    public static class ReachRules
    {
        /// <summary>
        /// True when <paramref name="position"/> is farther than <paramref name="radius"/> from <paramref name="head"/>, or
        /// lies on the floor (below <paramref name="floorY"/> + 5 cm: dropped, nothing a standing player picks up again).
        /// </summary>
        public static bool IsOutOfReach(Vector3 position, Vector3 head, float radius, float floorY)
        {
            return (position - head).sqrMagnitude > radius * radius || position.y < floorY + 0.05f;
        }
    }
}
