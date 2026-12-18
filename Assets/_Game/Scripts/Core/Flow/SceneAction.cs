namespace MyVrGame.Core.Flow
{
    /// <summary>What GameFlow does with the scenes on a chapter transition.</summary>
    public enum SceneAction
    {
        /// <summary>Nothing: the state changes inside the current scene.</summary>
        None,
        /// <summary>Unload the current content scene, load <c>Scene</c> behind a fade.</summary>
        Load,
    }
}
