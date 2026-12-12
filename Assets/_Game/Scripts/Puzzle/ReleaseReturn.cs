using UnityEngine;

namespace MyVrGame.Puzzle
{
    /// <summary>
    /// The glide of a let-go object back to its place (02-gameplay.md controls "Let go of a loose object", user
    /// 2026-12-12): from where the hand released it to its home pose over a short time, eased in and out, so it never
    /// stays floating in the air or lies where the hand left it. Plain C#, no allocations.
    /// </summary>
    public sealed class ReleaseReturn
    {
        private Pose from;
        private Pose to;
        private float duration;
        private float elapsed;

        /// <summary>True while the object is on its way home.</summary>
        public bool Active { get; private set; }

        /// <summary>Start a glide from <paramref name="start"/> to <paramref name="home"/> lasting <paramref name="seconds"/> (0 = at once).</summary>
        public void Begin(Pose start, Pose home, float seconds)
        {
            from = start;
            to = home;
            duration = Mathf.Max(0f, seconds);
            elapsed = 0f;
            Active = true;
        }

        /// <summary>Stop where it is (taken again, captured by a socket, put home at once).</summary>
        public void Cancel()
        {
            Active = false;
        }

        /// <summary>Advance by <paramref name="deltaTime"/>; the pose to show now. The last step lands exactly on the home pose and ends the glide.</summary>
        public Pose Step(float deltaTime)
        {
            if (!Active)
            {
                return to;
            }
            elapsed += Mathf.Max(0f, deltaTime);
            if (duration <= 0f || elapsed >= duration)
            {
                Active = false;
                return to;
            }
            float t = elapsed / duration;
            t = t * t * (3f - 2f * t);
            return new Pose(Vector3.LerpUnclamped(from.position, to.position, t), Quaternion.SlerpUnclamped(from.rotation, to.rotation, t));
        }
    }
}
