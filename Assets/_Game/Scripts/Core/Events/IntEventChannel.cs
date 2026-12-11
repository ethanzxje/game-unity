using UnityEngine;

namespace MyVrGame.Core.Events
{
    /// <summary>Event channel carrying a int.</summary>
    [CreateAssetMenu(menuName = "MyVrGame/Events/Int Event Channel", fileName = "IntEvent")]
    public sealed class IntEventChannel : EventChannel<int>
    {
    }
}
