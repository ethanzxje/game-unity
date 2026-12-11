using UnityEngine;

namespace MyVrGame.Core.Events
{
    /// <summary>Event channel carrying a bool.</summary>
    [CreateAssetMenu(menuName = "MyVrGame/Events/Bool Event Channel", fileName = "BoolEvent")]
    public sealed class BoolEventChannel : EventChannel<bool>
    {
    }
}
