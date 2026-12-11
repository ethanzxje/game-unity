using MyVrGame.Core.Events;
using UnityEngine;

namespace MyVrGame.Core.Telemetry
{
    /// <summary>Channel every system raises playtest events on; <see cref="TelemetryRecorder"/> writes them.</summary>
    [CreateAssetMenu(menuName = "MyVrGame/Events/Telemetry Event Channel", fileName = "TelemetryEvent")]
    public sealed class TelemetryEventChannel : EventChannel<TelemetryEvent>
    {
    }
}
