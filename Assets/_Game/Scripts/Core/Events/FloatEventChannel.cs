using UnityEngine;

namespace MyVrGame.Core.Events
{
    /// <summary>Event channel carrying a float.</summary>
    [CreateAssetMenu(menuName = "MyVrGame/Events/Float Event Channel", fileName = "FloatEvent")]
    public sealed class FloatEventChannel : EventChannel<float>
    {
    }
}
