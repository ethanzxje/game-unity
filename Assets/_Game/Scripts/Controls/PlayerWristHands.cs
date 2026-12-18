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
            bool show = handsAllowed && (attached || (tracked.Tracked && !drawsNative));
            if (wrist.gameObject.activeSelf != show)
            {
                wrist.gameObject.SetActive(show);
            }
            if (show)
            {
                if (!visible[i] || posingGrip[i] != attached)
                {
                    AnimationClip clip = attached ? grip : open;
                    if (clip != null)
                    {
                        clip.SampleAnimation(wrist.gameObject,0f);
                    }
                }
                var rotation = attached ? socket.rotation : tracked.Rotation;
                var position = attached ? socket.position - rotation*GripCentre : tracked.Position;
                if (!attached && clamp != null) position += clamp.Offset(hand);
                wrist.SetPositionAndRotation(position,rotation);
            }
            visible[i] = show;
            posingGrip[i] = attached;
        }

        private void OnDisable()
        {
            if (leftWrist != null) leftWrist.gameObject.SetActive(false);
            if (rightWrist != null) rightWrist.gameObject.SetActive(false);
            visible[0] = visible[1] = false;
        }
    }
}
