using UnityEngine;

namespace MyVrGame.Controls
{
    /// <summary>
    /// A swept palm sphere against the world, as <see cref="HandSurfaceMath.Solve"/> needs it. The runtime answers with
    /// a physics sphere cast (<see cref="HandVisualClamp"/>); tests answer with planes.
    /// </summary>
    public interface ISurfaceSweep
    {
        /// <summary>
        /// Sweep the palm sphere from <paramref name="origin"/> along the unit <paramref name="direction"/> for
        /// <paramref name="distance"/> m. True on a hit: <paramref name="hitDistance"/> is how far the centre travels
        /// until the sphere touches, <paramref name="normal"/> the unit direction from the touch point to the sphere
        /// centre. Surfaces the sphere already overlaps at the start are not reported.
        /// </summary>
        bool Sweep(Vector3 origin, Vector3 direction, float distance, out float hitDistance, out Vector3 normal);
    }
}
