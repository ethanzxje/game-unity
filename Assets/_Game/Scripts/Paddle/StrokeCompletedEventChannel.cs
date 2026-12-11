using MyVrGame.Core.Events;
using UnityEngine;

namespace MyVrGame.Paddle
{
    /// <summary>Event channel raised when the blade leaves the water after a stroke (08-architecture.md).</summary>
    [CreateAssetMenu(menuName = "MyVrGame/Events/Stroke Completed Channel", fileName = "StrokeCompleted")]
    public sealed class StrokeCompletedEventChannel : EventChannel<StrokeCompleted>
    {
    }
}
