namespace MyVrGame.Core.Flow
{
    /// <summary>What GameFlow does with the scenes on a chapter transition.</summary>
    public enum SceneAction
    {
        /// <summary>Nothing: the state changes inside the current scene.</summary>
        None,
        /// <summary>Unload the current content scene (and any overlay), load <c>Scene</c> behind a fade.</summary>
        Load,
        /// <summary>Load <c>Scene</c> additively on top of the current one behind a fade (360° memory).</summary>
        PushOverlay,
        /// <summary>Unload the overlay behind a fade; the scene under it becomes active again.</summary>
        PopOverlay,
    }
}
