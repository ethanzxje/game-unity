using UnityEngine;

namespace MyVrGame.Puzzle
{
    /// <summary>What <see cref="MirrorLightView"/> draws this frame (filled by LampPuzzleController).</summary>
    public struct MirrorLightFrame
    {
        /// <summary>Sunlight reaches the mirror's face (always, inside the mount's limits).</summary>
        public bool Lit;
        /// <summary>The reflected beam is drawn (until the wick burns).</summary>
        public bool BeamVisible;
        /// <summary>Show the aim halo on the wick (only while the player holds the mirror, wick not lit).</summary>
        public bool AimHint;
        /// <summary>Where the beam leaves the mirror and where it lands, world.</summary>
        public Vector3 Origin;
        public Vector3 Point;
        /// <summary>Normal of the surface the spot lies on (out of the surface).</summary>
        public Vector3 SurfaceNormal;
        /// <summary>Hot/cold 0..1 (<see cref="MirrorAim.Heat"/>).</summary>
        public float Heat;
        /// <summary>Dwell on the wick, 0..1.</summary>
        public float Progress;
        // Signed horizontal drag direction for the final lens turn. Zero uses the wick marker.
        public float LensTurn;
        public Vector3 Wick;
        public Vector3 Eye;
        /// <summary>Scene time, s (halo pulse).</summary>
        public float Time;
    }
}
