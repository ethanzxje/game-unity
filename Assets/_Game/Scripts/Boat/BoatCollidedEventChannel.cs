using MyVrGame.Core.Events;
using UnityEngine;

namespace MyVrGame.Boat
{
    /// <summary>Event channel raised when the boat hits something (08-architecture.md: <c>BoatCollided(impulse)</c>).</summary>
    [CreateAssetMenu(menuName = "MyVrGame/Events/Boat Collided Channel", fileName = "BoatCollided")]
    public sealed class BoatCollidedEventChannel : EventChannel<BoatCollision>
    {
    }
}
