using MyVrGame.Controls;
using MyVrGame.Core.Audio;
using MyVrGame.Core.Events;
using MyVrGame.Core.Flow;
using UnityEngine;

namespace MyVrGame.Puzzle
{
    /// <summary>
    /// Scenes 6–7 bridge (02-gameplay.md §6): drives <see cref="KeepsakeLogic"/> from <c>lightIsLit</c>, the gaze and
    /// the key's twist; shows the music box only after the light, lets it be grabbed only in scene 7; raises
    /// <c>lightSequenceFinished</c>, <c>keepsakeSeen</c>, <c>keepsakeOpened</c>; requests the father's lines; clicks and
    /// vibrates per key notch and plays the tune. 0 allocations per frame.
    /// </summary>
    public sealed class KeepsakeController : MonoBehaviour
    {
        [SerializeField] private PuzzleTuning tuning;
        [SerializeField] private InputGatewayAnchor gatewayAnchor;
        [SerializeField] private HapticRequestEventChannel hapticRequested;
        [SerializeField] private VoidEventChannel lightIsLit;
        [SerializeField] private IntEventChannel chapterStateChanged;
        [SerializeField] private VoidEventChannel lightSequenceFinished;
        [SerializeField] private VoidEventChannel keepsakeSeen;
        [SerializeField] private VoidEventChannel keepsakeOpened;
        [SerializeField] private StringEventChannel radioLineRequested;
        [SerializeField] private StringEventChannel hintContextChanged;

        [SerializeField] private GameObject boxVisual;
        [SerializeField] private Grabbable box;
        [SerializeField] private Grabbable key;
        [SerializeField] private Transform lid;
        [SerializeField] private float lidOpenDegrees = -70f;
        [SerializeField] private Light reveal;
        [SerializeField] private AudioSource sfx;
        [SerializeField] private AudioClip notchClick;
        /// <summary>The other notch clicks of the winding (alternated with <c>notchClick</c>, 05-audio.md).</summary>
        [SerializeField] private AudioClip[] moreNotchClicks;
        /// <summary>A fast turn passes notches quicker than this: the extra clicks are dropped (the haptic stays).</summary>
        [SerializeField] private float notchClickGap = 0.14f;
        /// <summary>The notch click is the brightest sound of the game; kept well under the tune.</summary>
        [SerializeField, Range(0f, 1f)] private float notchClickVolume = 0.35f;
        [SerializeField] private AudioSource tune;

        private KeepsakeLogic logic;
        private OneShotSpacer notchSpacer;
        private float lidT = -1f;

        public KeepsakeLogic Logic => logic;

        private void Awake()
        {
            logic = new KeepsakeLogic(tuning != null ? tuning.Keepsake : KeepsakeRules.Default);
            logic.Cue += OnCue;
            logic.Notch += OnNotch;
            notchSpacer = new OneShotSpacer(notchClickGap, 1 + (moreNotchClicks != null ? moreNotchClicks.Length : 0));
            ApplyVisibility();
        }

        private void OnEnable()
        {
            if (lightIsLit != null)
            {
                lightIsLit.Raised += OnLit;
            }
            if (chapterStateChanged != null)
            {
                chapterStateChanged.Raised += OnChapterState;
            }
        }

        private void OnDisable()
        {
            if (lightIsLit != null)
            {
                lightIsLit.Raised -= OnLit;
            }
            if (chapterStateChanged != null)
            {
                chapterStateChanged.Raised -= OnChapterState;
            }
        }

        private void OnLit()
        {
            logic.LightOn();
            ApplyVisibility();
        }

        private void OnChapterState(int state)
        {
            if ((ChapterState)state == ChapterState.Keepsake)
            {
                logic.BeginKeepsake();
                ApplyVisibility();
                if (hintContextChanged != null)
                {
                    hintContextChanged.Raise(PuzzleLineIds.WindContext);
                }
            }
        }

        private void Update()
        {
            logic.Tick(BoxInView(), Time.deltaTime);
            if (key != null)
            {
                float twist = key.ConsumeTwist();
                if (twist != 0f)
                {
                    logic.TurnKey(twist);
                }
            }
            if (lid != null && lidT >= 0f && lidT < 1f)
            {
                lidT = Mathf.Min(1f, lidT + Time.deltaTime);
                lid.localRotation = Quaternion.Euler(lidOpenDegrees * Mathf.SmoothStep(0f, 1f, lidT), 0f, 0f);
            }
        }

        private bool BoxInView()
        {
            InputGateway gateway = gatewayAnchor != null ? gatewayAnchor.Gateway : null;
            if (gateway == null || boxVisual == null || !logic.BoxVisible)
            {
                return false;
            }
            Pose head = gateway.HeadPose;
            Vector3 to = boxVisual.transform.position - head.position;
            return to.sqrMagnitude > 1e-6f &&
                   Vector3.Angle(head.rotation * Vector3.forward, to) <= (tuning != null ? tuning.viewAngle : 25f);
        }

        private void ApplyVisibility()
        {
            if (boxVisual != null && boxVisual.activeSelf != logic.BoxVisible)
            {
                boxVisual.SetActive(logic.BoxVisible);
            }
            if (reveal != null)
            {
                reveal.enabled = logic.BoxVisible;
            }
            if (box != null)
            {
                box.CanGrab = logic.BoxGrabbable;
            }
            if (key != null)
            {
                key.CanGrab = logic.BoxGrabbable && !logic.IsOpened;
            }
        }

        private void OnCue(KeepsakeCue cue)
        {
            switch (cue)
            {
                case KeepsakeCue.LeftSomethingLine:
                    Line(PuzzleLineIds.LeftSomething);
                    break;
                case KeepsakeCue.LightSequenceFinished:
                    if (hintContextChanged != null)
                    {
                        hintContextChanged.Raise(PuzzleLineIds.FindContext);
                    }
                    Raise(lightSequenceFinished);
                    break;
                case KeepsakeCue.Seen:
                    Raise(keepsakeSeen);
                    break;
                case KeepsakeCue.RememberLine:
                    Line(PuzzleLineIds.Remember);
                    break;
                case KeepsakeCue.WindItUpLine:
                    Line(PuzzleLineIds.WindItUp);
                    break;
                case KeepsakeCue.Opened:
                    lidT = 0f;
                    if (tune != null)
                    {
                        tune.Play();
                    }
                    ApplyVisibility();
                    Raise(keepsakeOpened);
                    break;
            }
        }

        private void OnNotch()
        {
            int v = notchSpacer.Request(Time.time);
            AudioClip clip = v <= 0 ? notchClick : moreNotchClicks[v - 1];
            if (v >= 0 && sfx != null && clip != null)
            {
                sfx.PlayOneShot(clip, notchClickVolume);
            }
            if (hapticRequested != null && tuning != null)
            {
                Hand hand = key != null && key.IsHeld ? key.Holder : Hand.Right;
                hapticRequested.Raise(new HapticRequest(hand, tuning.notchHaptic.x, tuning.notchHaptic.y));
            }
        }

        private void Line(string id)
        {
            if (radioLineRequested != null)
            {
                radioLineRequested.Raise(id);
            }
        }

        private static void Raise(VoidEventChannel channel)
        {
            if (channel != null)
            {
                channel.Raise();
            }
        }

        // ---- Test seams ----

        /// <summary>Turn the key by <paramref name="degrees"/> as the player's Trigger hand would.</summary>
        public void SimulateTurnKey(float degrees)
        {
            if (key != null && key.CanGrab)
            {
                key.Twist(degrees);
            }
        }
    }
}
