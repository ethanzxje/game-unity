using MyVrGame.Core.Events;
using UnityEngine;

namespace MyVrGame.Controls
{
    /// <summary>Event channel carrying a <see cref="HapticRequest"/> (raised by gameplay, consumed by InputGateway).</summary>
    [CreateAssetMenu(menuName = "MyVrGame/Events/Haptic Request Channel", fileName = "HapticRequested")]
    public sealed class HapticRequestEventChannel : EventChannel<HapticRequest>
    {
    }
}
