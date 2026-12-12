using UnityEngine;

namespace MyVrGame.UI
{
    /// <summary>
    /// Guide card yaw around the player (tab guide, anchoring rule): the card stays put while the player looks around; only
    /// when the head has been more than <see cref="MaxAwayDegrees"/> away for longer than <see cref="DelaySeconds"/>
    /// does it slide back in front at <see cref="SlideDegreesPerSecond"/> (never follows each head movement). Plain C#.
    /// </summary>
    public sealed class CardFollow
    {
        public const float MaxAwayDegrees = 60f;
        public const float DelaySeconds = 1f;
        public const float SlideDegreesPerSecond = 45f;

        private float awaySeconds;
        private bool sliding;

        /// <summary>True while the card slides back in front.</summary>
        public bool Sliding => sliding;

        /// <summary>New card yaw (degrees) for this update.</summary>
        public float Update(float cardYaw, float headYaw, float deltaTime)
        {
            float delta = Mathf.DeltaAngle(cardYaw, headYaw);
            if (sliding)
            {
                float step = SlideDegreesPerSecond * deltaTime;
                if (Mathf.Abs(delta) <= step)
                {
                    sliding = false;
                    awaySeconds = 0f;
                    return cardYaw + delta;
                }
                return cardYaw + Mathf.Sign(delta) * step;
            }
            if (Mathf.Abs(delta) > MaxAwayDegrees)
            {
                awaySeconds += deltaTime;
                if (awaySeconds > DelaySeconds)
                {
                    sliding = true;
                }
            }
            else
            {
                awaySeconds = 0f;
            }
            return cardYaw;
        }

        public void Reset()
        {
            awaySeconds = 0f;
            sliding = false;
        }
    }
}
