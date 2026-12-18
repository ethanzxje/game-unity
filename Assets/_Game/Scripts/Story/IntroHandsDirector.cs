using MyVrGame.Controls;
using UnityEngine;

namespace MyVrGame.Story
{
    /// <summary>Two authored hands act in the fixed desk frame. Only the radio and its actors move.</summary>
    public sealed class IntroHandsDirector : MonoBehaviour
    {
        [SerializeField] private Transform radio;
        [SerializeField] private Transform button;
        [SerializeField] private Transform left;
        [SerializeField] private Transform right;
        [SerializeField] private Transform thumb;
        [SerializeField] private AnimationClip leftOpen;
        [SerializeField] private AnimationClip rightOpen;
        [SerializeField] private AnimationClip leftGrip;
        [SerializeField] private AnimationClip rightGrip;
        private Vector3 desk;
        private Vector3 rest;
        private Transform[] joints;
        private Quaternion[] open, grip;
        private float lastClose = -1f;
        private Quaternion thumbBase;

        private void Awake()
        {
            desk = transform.InverseTransformPoint(radio.position);
            rest = button.localPosition;
            var bones = new System.Collections.Generic.List<Transform>(left.GetComponentsInChildren<Transform>());
            bones.AddRange(right.GetComponentsInChildren<Transform>());
            joints = bones.ToArray();
            open = CapturePose(leftOpen, rightOpen);
            grip = CapturePose(leftGrip, rightGrip);
            // The stock fist wraps a thin oar. Stop the fingers at the rear face of the 54 mm cabinet.
            for (int i = 0; i < joints.Length; i++)
            {
                string name = joints[i].name;
                if (name.StartsWith("Thumb", System.StringComparison.Ordinal)) continue;
                float curl = name.StartsWith("Pinky", System.StringComparison.Ordinal) ? .46f : .48f;
                Quaternion fist = grip[i];
                grip[i] = Quaternion.Slerp(open[i], fist, curl);
                open[i] = Quaternion.Slerp(open[i], fist, .12f);
            }
            Sample(0f);
        }

        private Quaternion[] CapturePose(AnimationClip l, AnimationClip r)
        {
            l.SampleAnimation(left.gameObject, 0f);
            r.SampleAnimation(right.gameObject, 0f);
            var rotations = new Quaternion[joints.Length];
            for (int i = 0; i < joints.Length; i++) rotations[i] = joints[i].localRotation;
            return rotations;
        }

        public static float Press(float seconds)
        {
            float distance = Mathf.Min(Mathf.Abs(seconds - ChapterTimelines.ClickAt),
                Mathf.Abs(seconds - ChapterTimelines.StaticAt));
            distance = Mathf.Min(distance, Mathf.Abs(seconds - ChapterTimelines.VoiceAt));
            return Mathf.SmoothStep(1f, 0f, Mathf.Clamp01(distance / .16f));
        }

        public void Sample(float seconds)
        {
            float close = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.78f, 2.19f, seconds));
            float lift = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.27f, 3.73f, seconds));
            float arc = Mathf.Sin(lift * Mathf.PI);
            // Ease the weight back into the palms, then let both hands move with the set as the keeper listens.
            float settle = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.38f, 4.18f, seconds));
            float breath = settle * Mathf.Sin((seconds - 4.18f) * 1.38f);
            Vector3 centre = Vector3.Lerp(desk, new Vector3(-.016f, 1.28f, .42f), lift);
            centre += new Vector3(-.018f, .045f, .028f) * arc;
            centre += new Vector3(.007f * settle, -.013f * settle + .003f * breath, -.008f * settle);
            if (close != lastClose)
            {
                for (int i = 0; i < joints.Length; i++)
                    joints[i].localRotation = Quaternion.Slerp(open[i], grip[i], close);
                thumbBase = thumb.localRotation;
                lastClose = close;
            }
            radio.SetPositionAndRotation(transform.TransformPoint(centre),
                transform.rotation * Quaternion.Euler(-16f * lift + 3f * settle + .4f * breath,
                    180f + 4f * arc + 2f * settle, -3f * arc - 1.2f * settle));
            PoseHand(left, -1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.69f, 2.08f, seconds)));
            PoseHand(right, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.55f, 1.99f, seconds)));
            float press = Press(seconds);
            thumb.localRotation = thumbBase * Quaternion.AngleAxis(6f * press, Vector3.forward);
            button.localPosition = rest + button.parent.InverseTransformVector(-radio.right * (.003f * press));
        }

        private void PoseHand(Transform hand, float side, float reach)
        {
            // Keep both palms locked to the cabinet throughout the lift.
            Quaternion holdRotation = radio.rotation * Quaternion.Inverse(Quaternion.Euler(-12f, 180f, 0f))
                * Quaternion.Euler(0f, -side * 10f, -side * 90f);
            Quaternion rotation = Quaternion.Slerp(transform.rotation * Quaternion.Euler(15f, -side * 28f, -side * 47f),
                holdRotation, reach);
            Vector3 start = transform.TransformPoint(new Vector3(.23f * side, .89f, .2f));
            Vector3 hold = radio.TransformPoint(side < 0f ? new Vector3(.131f, .058f, 0f) : new Vector3(-.129f, .046f, .001f));
            Vector3 position = Vector3.Lerp(start, hold - rotation * PlayerWristHands.GripCentre, reach);
            position += transform.TransformVector(new Vector3(side * .034f, .066f, 0f)) * Mathf.Sin(reach * Mathf.PI);
            hand.SetPositionAndRotation(position, rotation);
        }
    }
}
