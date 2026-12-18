using UnityEngine;

namespace MyVrGame.Controls
{
    /// <summary>
    /// One player hand per side. The live Meta hands draw while free; our wrist-only,
    /// articulated authored grip substitutes exactly once on each owned oar. In a controller runtime
    /// that has a tracked pose but no native hand mesh, the same asset shows the open hand on that pose.
    /// </summary>
    [DefaultExecutionOrder(320)]
    public sealed class PlayerWristHands : MonoBehaviour
    {
        // Centre of the cylinder inside the artist's closed Grip pose, relative to the real wrist pivot.
        public static readonly Vector3 GripCentre = new Vector3(0f,-.025f,.081f);

        [SerializeField] private InputGateway gateway;
        [SerializeField] private Transform leftNative;
        [SerializeField] private Transform rightNative;
        [SerializeField] private SkinnedMeshRenderer leftSource;
        [SerializeField] private SkinnedMeshRenderer rightSource;
        [SerializeField] private Transform leftWrist;
        [SerializeField] private Transform rightWrist;
        [SerializeField] private AnimationClip leftOpen;
        [SerializeField] private AnimationClip rightOpen;
        [SerializeField] private AnimationClip leftGrip;
        [SerializeField] private AnimationClip rightGrip;

        private HandVisualClamp clamp;

        private void Awake()
        {
            clamp = GetComponent<HandVisualClamp>();
        }

        private readonly bool[] posingGrip = new bool[2];
        private readonly bool[] visible = new bool[2];
        private readonly bool[] pinching = new bool[2];

        public bool IsDrawingGrip(Hand hand) => posingGrip[(int)hand] && visible[(int)hand];

        private void LateUpdate()
        {
            Step(Hand.Left,leftNative,leftSource,leftWrist,leftOpen,leftGrip);
            Step(Hand.Right,rightNative,rightSource,rightWrist,rightOpen,rightGrip);
        }

        private void Step(Hand hand, Transform native, SkinnedMeshRenderer source, Transform wrist,
            AnimationClip open, AnimationClip grip)
        {
            if (wrist == null || gateway == null)
            {
                return;
            }
            int i = (int)hand;
            bool handsAllowed = native != null && native.gameObject.activeInHierarchy && !gateway.IsVisualHidden(hand);
            var tracked = gateway.GetHand(hand);
            bool attached = gateway.TryGetOarGrip(hand,out Pose socket);
            bool drawsNative = source != null && source.enabled && !source.forceRenderingOff && source.sharedMesh != null;
            bool puzzle = gateway.PuzzleHands;
            Quaternion? pinch = puzzle && !attached ? gateway.PinchRotation(hand) : null;
            bool closed = attached || pinch.HasValue || (puzzle && (tracked.GripHeld || tracked.Trigger >= GripLatch.PressThreshold));
            bool show = handsAllowed && (attached || (tracked.Tracked && (puzzle || !drawsNative)));
            if (wrist.gameObject.activeSelf != show)
            {
                wrist.gameObject.SetActive(show);
            }
            if (show)
            {
                if (!visible[i] || posingGrip[i] != closed || pinching[i] != pinch.HasValue)
                {
                    AnimationClip clip = closed ? grip : open;
                    if (clip != null)
                    {
                        clip.SampleAnimation(wrist.gameObject,0f);
                        if (pinch.HasValue) PosePinch(wrist, hand);
                    }
                }
                var rotation = attached ? socket.rotation : tracked.Rotation;
                var position = attached ? socket.position - rotation*GripCentre : tracked.Position;
                if (pinch.HasValue && gateway.TryGetVisualAttach(hand, out Vector3 tip))
                {
                    rotation = pinch.Value * Quaternion.Euler(-34f, hand == Hand.Right ? -31f : 31f, 0f);
                    // Centre between the thumb and index pads in the wrist model.
                    Vector3 pads = new Vector3(hand == Hand.Right ? -.030f : .030f, -.056f, .094f);
                    position = tip - rotation * pads;
                }
                else if (!attached)
                {
                    if (clamp != null) position += clamp.Offset(hand);
                    if (puzzle) position -= rotation * GripCentre;
                }
                wrist.SetPositionAndRotation(position,rotation);
            }
            pinching[i] = pinch.HasValue;
            visible[i] = show;
            posingGrip[i] = closed;
        }

        // Keep the other three fingers curled from the rowing clip. Mirror the joint angles for the left wrist.
        private static void PosePinch(Transform wrist, Hand hand)
        {
            bool right = hand == Hand.Right;
            float side = right ? 1f : -1f;
            Transform palm = wrist.Find(right ? "Hand_R_Rig/Forearm.R/Hand.R" : "Hand_L_Rig/Forearm.L/Hand.L");
            Transform index = palm.Find(right ? "Index_01.R" : "Index_01.L");
            Transform thumb = palm.Find(right ? "Thumb_01.R" : "Thumb_01.L");
            index.localRotation = Quaternion.Euler(-54f, 9f * side, -3f * side);
            index.GetChild(0).localRotation = Quaternion.Euler(-67f, 0f, 0f);
            index.GetChild(0).GetChild(0).localRotation = Quaternion.Euler(-29f, 0f, 0f);
            thumb.localRotation = Quaternion.Euler(14f, 80f * side, -41f * side);
            thumb.GetChild(0).localRotation = Quaternion.Euler(-8f, -3f * side, 11f * side);
            thumb.GetChild(0).GetChild(0).localRotation = Quaternion.Euler(-19f, -4f * side, 9f * side);
        }

        private void OnDisable()
        {
            if (leftWrist != null) leftWrist.gameObject.SetActive(false);
            if (rightWrist != null) rightWrist.gameObject.SetActive(false);
            visible[0] = visible[1] = false;
        }
    }
}
