using UnityEngine;

namespace MyVrGame.Core.Events
{
    /// <summary>Event channel carrying a string.</summary>
    [CreateAssetMenu(menuName = "MyVrGame/Events/String Event Channel", fileName = "StringEvent")]
    public sealed class StringEventChannel : EventChannel<string>
    {
    }
}
