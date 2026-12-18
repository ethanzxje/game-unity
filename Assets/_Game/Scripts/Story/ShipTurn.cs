using UnityEngine;

namespace MyVrGame.Story
{
    /// <summary>The ending ship's turn away from the reef: smooth yaw from start to end over a duration.</summary>
    public static class ShipTurn
    {
        public static bool InView(Pose head, Vector3 target) =>
            Vector3.Dot(head.rotation * Vector3.forward, (target - head.position).normalized) >= .82f;

        public static bool Hit(Vector3 forward, Vector3 toSail)
        {
            float along = Vector3.Dot(forward, toSail);
            // The visible cone has a 3 m radius at 40 m.
            return along > 0f && (toSail - forward * along).sqrMagnitude <= Mathf.Pow(.075f * along, 2);
        }

        public static bool Ready(bool looking, bool beamHit, float approach) =>
            looking && (beamHit || approach >= 7f);

        public static float MusicLevel(float seconds)
        {
            float rise = Mathf.InverseLerp(ChapterTimelines.TitleAt - 3f, ChapterTimelines.TitleAt, seconds);
            float fall = Mathf.InverseLerp(ChapterTimelines.TitleAt, ChapterTimelines.EndingSeconds, seconds);
            return (.26f + .74f * rise) * (1f - fall);
        }

        public static float Yaw(float startYaw, float endYaw, float timeSinceTurn, float duration)
        {
            float t = duration > 0f ? Mathf.Clamp01(timeSinceTurn / duration) : 1f;
            return Mathf.Lerp(startYaw, endYaw, Mathf.SmoothStep(0f, 1f, t));
        }
    }
}
