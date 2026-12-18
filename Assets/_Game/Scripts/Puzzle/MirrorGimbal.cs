using UnityEngine;

namespace MyVrGame.Puzzle
{
    /// <summary>Limits and feel of the mirror's two-axis mount (PuzzleTuning, 02-gameplay.md §5 step 3).</summary>
    public struct MirrorGimbalSettings
    {
        /// <summary>Lowest and highest elevation of the mirror normal, degrees (+ = the face looks up).</summary>
        public float PitchMin;
        public float PitchMax;
        /// <summary>The normal's bearing stays within this angle of the sun's bearing, degrees.</summary>
        public float YawHalfRange;
        /// <summary>Time constant of the orientation smoothing, s (0 = none).</summary>
        public float SmoothSeconds;
        /// <summary>Damping lever: a hand point nearer a mount axis than this hardly turns it (no spin from noise), m.</summary>
        public float MinLever;
        /// <summary>Effective lever length for hand travel, m.</summary>
        public float LeverRadius;
    }

    /// <summary>
    /// The mirror on its stand (02-gameplay.md §5 step 3): a yoke that turns about the vertical and a head that tilts in
    /// the yoke, no roll. The hand holds the rim like a rigid handle and drags it; only the hand's position is read,
    /// never the wrist's rotation. A grab on the upper or lower half holds the top or bottom of the rim: push it back or
    /// pull it to tilt, slide it sideways to turn, even when the mirror is upright. A grab on a side holds that side of the rim, which lies on the
    /// tilt axis: swinging it around the stand turns the yoke, lifting or lowering the hand tilts the head as if the
    /// hand held a longer lever for finer control. The result is clamped so the face always looks at the sun, eased toward
    /// the wick pose for fine aiming (<see cref="SetFocus"/>) and followed with a frame-rate-independent exponential
    /// filter. Plain math: hand offsets and delta time come in as parameters. No allocations.
    /// </summary>
    public sealed class MirrorGimbal
    {
        /// <summary>Largest turn solved from one hand sample, degrees (a tracking jump cannot throw the mirror round).</summary>
        public const float MaxStepDegrees = 6f;
        private const float LateralSlack = 0.004f;

        private MirrorGimbalSettings settings;
        private Vector3 handle;
        private Vector3 grabOffset;
        private float grabYaw;
        private float grabPitch;
        private float rawYaw;
        private float rawPitch;
        private float focusYaw;
        private float focusPitch;
        private float focusRadius;
        private float focusScale = 1f;

        public MirrorGimbal(MirrorGimbalSettings settings, float sunYaw, Vector3 startNormal)
        {
            this.settings = settings;
            // A lever of no size would divide by zero in the side-held lever.
            this.settings.LeverRadius = Mathf.Max(0.01f, settings.LeverRadius);
            SunYaw = sunYaw;
            Aim(startNormal);
        }

        /// <summary>Bearing of the direction TO the sun, degrees (atan2(x, z)); the yaw range is centred on it.</summary>
        public float SunYaw { get; set; }

        /// <summary>Shown (smoothed) bearing and elevation of the mirror normal, degrees.</summary>
        public float Yaw { get; private set; }
        public float Pitch { get; private set; }

        /// <summary>Where the hand has dragged the mirror to (clamped, eased near the wick), degrees; <see cref="Step"/> follows it.</summary>
        public float TargetYaw { get; private set; }
        public float TargetPitch { get; private set; }

        /// <summary>World rotation whose forward is the mirror normal; roll is always 0.</summary>
        public Quaternion Rotation => RotationOf(Yaw, Pitch);

        /// <summary>The mirror normal now (unit).</summary>
        public Vector3 Normal => NormalOf(Yaw, Pitch);

        /// <summary>The virtual handle at the held side of the rim, in the mirror's frame (x right, y up, z out of the face), m.</summary>
        public Vector3 Handle => handle;

        /// <summary>True when the hand holds a side of the rim (on the tilt axis), false for its top or bottom.</summary>
        public bool SideHeld => handle.y == 0f;

        /// <summary>
        /// Where the holding hand has to be (hand position − mirror centre, world, m) for the mount to be asked for this
        /// pose: the inverse of <see cref="Drag"/> without the fine-aim easing (scripted players, tests).
        /// </summary>
        public Vector3 HandFor(float yaw, float pitch)
        {
            if (SideHeld)
            {
                float lift = settings.LeverRadius * Mathf.Sin((pitch - grabPitch) * Mathf.Deg2Rad);
                return RotationOf(yaw, 0f) * handle + Vector3.up * lift - grabOffset;
            }
            float turn = Mathf.DeltaAngle(grabYaw, yaw);
            float slide = turn == 0f ? 0f : turn * Mathf.Deg2Rad * settings.LeverRadius + Mathf.Sign(turn) * LateralSlack;
            return RotationOf(grabYaw, pitch) * (handle - Vector3.right * slide) - grabOffset;
        }

        /// <summary>Rotation of a mount at this bearing and elevation (degrees): forward = the normal, no roll.</summary>
        public static Quaternion RotationOf(float yaw, float pitch) => Quaternion.Euler(-pitch, yaw, 0f);

        /// <summary>Unit normal of a mirror at this bearing and elevation (degrees).</summary>
        public static Vector3 NormalOf(float yaw, float pitch)
        {
            float y = yaw * Mathf.Deg2Rad;
            float p = pitch * Mathf.Deg2Rad;
            float flat = Mathf.Cos(p);
            return new Vector3(Mathf.Sin(y) * flat, Mathf.Sin(p), Mathf.Cos(y) * flat);
        }

        /// <summary>Bearing (degrees, atan2(x, z)) of a direction.</summary>
        public static float YawOf(Vector3 direction) => Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;

        /// <summary>Elevation (degrees) of a direction.</summary>
        public static float PitchOf(Vector3 direction)
        {
            float flat = Mathf.Sqrt(direction.x * direction.x + direction.z * direction.z);
            return Mathf.Atan2(direction.y, flat) * Mathf.Rad2Deg;
        }

        /// <summary>
        /// Fine aiming: within <paramref name="radiusDegrees"/> of the pose whose normal is <paramref name="normal"/> the
        /// mirror moves <paramref name="scale"/> times as far as the hand asks (0.5 = half the sensitivity), blending back
        /// to 1:1 at twice that angle; the mapping is continuous, so nothing jumps. Radius 0 switches it off.
        /// </summary>
        public void SetFocus(Vector3 normal, float radiusDegrees, float scale)
        {
            focusYaw = YawOf(normal);
            focusPitch = PitchOf(normal);
            focusRadius = Mathf.Max(0f, radiusDegrees);
            focusScale = Mathf.Clamp(scale, 0.05f, 1f);
        }

        /// <summary>Put the mirror at <paramref name="normal"/> at once, inside the limits (start pose, test seam).</summary>
        public void Aim(Vector3 normal)
        {
            TargetYaw = ClampYaw(YawOf(normal));
            TargetPitch = Mathf.Clamp(PitchOf(normal), settings.PitchMin, settings.PitchMax);
            Yaw = TargetYaw;
            Pitch = TargetPitch;
            rawYaw = TargetYaw;
            rawPitch = TargetPitch;
        }

        /// <summary>The hand took the rim: <paramref name="handFromCentre"/> = hand position − mirror centre, world, m.</summary>
        public void Begin(Vector3 handFromCentre)
        {
            // Continue from where the mirror is aimed, undoing the fine-aim easing so the grab itself moves nothing.
            TargetYaw = Yaw;
            TargetPitch = Pitch;
            Unfocus(Yaw, Pitch, out rawYaw, out rawPitch);
            Quaternion pose = RotationOf(rawYaw, rawPitch);
            Vector3 local = Quaternion.Inverse(pose) * handFromCentre;
            float r = settings.LeverRadius;
            bool side = Mathf.Abs(local.x) > Mathf.Abs(local.y);
            handle = side ? new Vector3(local.x >= 0f ? r : -r, 0f, 0f) : new Vector3(0f, local.y >= 0f ? r : -r, 0f);
            grabYaw = rawYaw;
            grabPitch = rawPitch;
            grabOffset = (side ? RotationOf(rawYaw, 0f) : pose) * handle - handFromCentre;
        }

        /// <summary>The held hand moved to <paramref name="handFromCentre"/> (world, m): turn the mount to keep its handle there.</summary>
        public void Drag(Vector3 handFromCentre)
        {
            Vector3 wanted = handFromCentre + grabOffset;
            float yaw = rawYaw;
            float pitch = rawPitch;
            float damping = settings.MinLever * settings.MinLever;
            if (SideHeld)
            {
                // The side of the rim stays level: its bearing is the yoke's, the hand's height is the tilt lever.
                float sign = handle.x >= 0f ? 1f : -1f;
                if (wanted.x * wanted.x + wanted.z * wanted.z > damping)
                {
                    yaw = Mathf.Atan2(-wanted.z * sign, wanted.x * sign) * Mathf.Rad2Deg;
                }
                pitch = grabPitch + Mathf.Asin(Mathf.Clamp(wanted.y / settings.LeverRadius, -1f, 1f)) * Mathf.Rad2Deg;
            }
            else
            {
                // The upright rim sits on the yaw axis. Separate sideways travel from push/pull in the grab frame.
                Vector3 local = Quaternion.Inverse(RotationOf(grabYaw, 0f)) * wanted;
                float travel = Mathf.Max(0f, Mathf.Abs(local.x) - LateralSlack);
                yaw = grabYaw - Mathf.Sign(local.x) * travel / settings.LeverRadius * Mathf.Rad2Deg;
                if (local.y * local.y + local.z * local.z > damping)
                {
                    float sign = Mathf.Sign(handle.y);
                    pitch = Mathf.Atan2(-local.z * sign, local.y * sign) * Mathf.Rad2Deg;
                }
            }
            rawYaw = ClampYaw(rawYaw + Mathf.Clamp(Mathf.DeltaAngle(rawYaw, yaw), -MaxStepDegrees, MaxStepDegrees));
            rawPitch = Mathf.Clamp(rawPitch + Mathf.Clamp(pitch - rawPitch, -MaxStepDegrees, MaxStepDegrees), settings.PitchMin, settings.PitchMax);
            Focus(rawYaw, rawPitch, out float targetYaw, out float targetPitch);
            // Leaving fine aim can amplify a sample. Limit the resulting motion as well.
            TargetYaw = Mathf.MoveTowards(TargetYaw, ClampYaw(targetYaw), MaxStepDegrees);
            TargetPitch = Mathf.MoveTowards(TargetPitch, Mathf.Clamp(targetPitch, settings.PitchMin, settings.PitchMax), MaxStepDegrees);
        }

        /// <summary>Move the shown orientation toward the target; the same path at any frame rate.</summary>
        public void Step(float deltaTime)
        {
            float k = settings.SmoothSeconds > 1e-5f ? 1f - Mathf.Exp(-deltaTime / settings.SmoothSeconds) : 1f;
            Yaw = ClampYaw(Yaw + Mathf.DeltaAngle(Yaw, TargetYaw) * k);
            Pitch += (TargetPitch - Pitch) * k;
        }

        /// <summary>Hand pose → aimed pose: errors from the focus pose shrink by the scale inside the radius.</summary>
        private void Focus(float yaw, float pitch, out float outYaw, out float outPitch)
        {
            float ey = Mathf.DeltaAngle(focusYaw, yaw);
            float ep = pitch - focusPitch;
            float e = Mathf.Sqrt(ey * ey + ep * ep);
            float a = focusRadius;
            if (a <= 0f || e >= 2f * a || e < 1e-6f)
            {
                outYaw = yaw;
                outPitch = pitch;
                return;
            }
            float eased = e <= a ? e * focusScale : a * focusScale + (e - a) * (2f - focusScale);
            outYaw = focusYaw + ey * (eased / e);
            outPitch = focusPitch + ep * (eased / e);
        }

        /// <summary>The inverse of <see cref="Focus"/>.</summary>
        private void Unfocus(float yaw, float pitch, out float outYaw, out float outPitch)
        {
            float ey = Mathf.DeltaAngle(focusYaw, yaw);
            float ep = pitch - focusPitch;
            float e = Mathf.Sqrt(ey * ey + ep * ep);
            float a = focusRadius;
            if (a <= 0f || e >= 2f * a || e < 1e-6f)
            {
                outYaw = yaw;
                outPitch = pitch;
                return;
            }
            float raw = e <= a * focusScale ? e / focusScale : a + (e - a * focusScale) / (2f - focusScale);
            outYaw = focusYaw + ey * (raw / e);
            outPitch = focusPitch + ep * (raw / e);
        }

        private float ClampYaw(float yaw)
        {
            float off = Mathf.Clamp(Mathf.DeltaAngle(SunYaw, yaw), -settings.YawHalfRange, settings.YawHalfRange);
            return SunYaw + off;
        }
    }
}
