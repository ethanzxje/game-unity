using MyVrGame.Core.Events;
using UnityEngine;

namespace MyVrGame.Rowing
{
    /// <summary>Event channel raised when the blade enters the water (08-architecture.md).</summary>
    [CreateAssetMenu(menuName = "MyVrGame/Events/Blade Entered Water Channel", fileName = "BladeEnteredWater")]
    public sealed class BladeEnteredWaterEventChannel : EventChannel<BladeEnteredWater>
    {
    }
}
