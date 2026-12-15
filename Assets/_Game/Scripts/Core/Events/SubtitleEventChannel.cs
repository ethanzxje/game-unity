using UnityEngine;

namespace MyVrGame.Core.Events
{
    /// <summary>Event channel carrying a <see cref="Subtitle"/> (the father's lines: radio, intro video, memory).</summary>
    [CreateAssetMenu(menuName = "MyVrGame/Events/Subtitle Event Channel", fileName = "SubtitleEvent")]
    public sealed class SubtitleEventChannel : EventChannel<Subtitle>
    {
    }
}
