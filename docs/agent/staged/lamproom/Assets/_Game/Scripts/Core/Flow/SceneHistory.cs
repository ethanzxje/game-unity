namespace MyVrGame.Core.Flow
{
    /// <summary>
    /// Plain C# record of the current content scene and the one to return to (one level deep: a visit such as the
    /// lamp room returns to where the player came from, and the return itself is not remembered). Used by
    /// <see cref="GameFlow"/>; updated only after a scene change succeeded. Empty string = none.
    /// </summary>
    public sealed class SceneHistory
    {
        /// <summary>The active content scene, empty when none.</summary>
        public string Current { get; private set; } = "";

        /// <summary>The scene <see cref="TryGetReturnTarget"/> goes back to, empty when none.</summary>
        public string Previous { get; private set; } = "";

        /// <summary>True when there is a scene to return to.</summary>
        public bool HasPrevious => Previous.Length > 0;

        /// <summary>A scene that was already open at start (editor iteration): current, nothing to return to.</summary>
        public void Adopt(string scene)
        {
            Current = scene ?? "";
            Previous = "";
        }

        /// <summary>
        /// A forward change to <paramref name="scene"/> succeeded: the old current becomes the return target.
        /// Reloading the current scene keeps the return target.
        /// </summary>
        public void Entered(string scene)
        {
            scene = scene ?? "";
            if (scene == Current)
            {
                return;
            }
            Previous = Current;
            Current = scene;
        }

        /// <summary>A return to <paramref name="scene"/> succeeded: it is current, nothing left to return to.</summary>
        public void Returned(string scene)
        {
            Current = scene ?? "";
            Previous = "";
        }

        /// <summary>The scene to return to, if any.</summary>
        public bool TryGetReturnTarget(out string scene)
        {
            scene = Previous;
            return HasPrevious;
        }
    }
}
