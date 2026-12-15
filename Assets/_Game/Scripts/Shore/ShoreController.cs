using System.Collections;
using MyVrGame.Boat;
using MyVrGame.Controls;
using MyVrGame.Core.Events;
using MyVrGame.Core.Flow;
using UnityEngine;

namespace MyVrGame.Shore
{
    /// <summary>
    /// Stepping between the boat and the land (02-gameplay.md 4b). Seated: when the bow is within reach of a landing
    /// spot's dock and the boat is slow (<see cref="ShoreRules"/>), a haptic tick offers the step; A → fade out → boat
    /// moored, oars let go, the walking body stands on the spot and the rig follows it → fade in. On foot: next to the
    /// moored boat (bow or seat within reach) the same tick offers the way back; A → fade → seated, boat released with zero speed.
    /// Lives in the persistent scene. Reads A (right primary button) through the <see cref="InputGateway"/>; scripted
    /// runs press it with <see cref="InputGateway.SimulateButtons"/>.
    /// </summary>
    public sealed class ShoreController : MonoBehaviour
    {
        [SerializeField] private InputGatewayAnchor inputAnchor;
        [SerializeField] private BoatSeatAnchor seatAnchor;
        [SerializeField] private LandingSpotSet landingSpots;
        [SerializeField] private WalkBody walkBody;
        [SerializeField] private RigFollower rigFollower;
        [SerializeField] private ScreenFader fader;
        [SerializeField] private HapticRequestEventChannel hapticRequested;
        [Tooltip("Raised with true when the player is now on foot, false when back in the boat.")]
        [SerializeField] private BoolEventChannel onFootChanged;
        [Tooltip("Raised when a step becomes possible (true) or stops being possible (false): the radio leaves A to the step.")]
        [SerializeField] private BoolEventChannel stepOffered;
        [Tooltip("GameFlow's chapter state, raised while the screen is black: walking is frozen where the room is hidden (memory overlay).")]
        [SerializeField] private IntEventChannel chapterStateApplied;
        [Tooltip("Eye height above the feet on foot (m, 07-comfort.md).")]
        [SerializeField] private float standingEyeHeight = 1.6f;
        [Tooltip("Haptic tick when a step becomes possible (02-gameplay.md feedback matrix).")]
        [SerializeField] private float tickAmplitude = 0.3f;
        [SerializeField] private float tickSeconds = 0.05f;

        private ShoreState state = ShoreState.Seated;
        private BoatSeat seat;
        private BoatBody boat;
        private LandingSpot offeredSpot;
        private bool offered;
        private bool lastPrimary;
        private bool silentNextOffer;
        private bool fadeStartedHere;

        /// <summary>Where the player is.</summary>
        public ShoreState State => state;

        /// <summary>True while a step (ashore or back in) is offered.</summary>
        public bool StepOffered => offered;

        /// <summary>Number of haptic ticks given since enable (tests: no repeated ticks at the threshold).</summary>
        public int TickCount { get; private set; }

        /// <summary>Eye height above the feet on foot.</summary>
        public float StandingEyeHeight => standingEyeHeight;

        private void OnEnable()
        {
            if (seatAnchor != null)
            {
                seatAnchor.Changed += OnSeatChanged;
            }
            if (chapterStateApplied != null)
            {
                chapterStateApplied.Raised += OnChapterState;
            }
            OnSeatChanged();
        }

        private void OnDisable()
        {
            if (seatAnchor != null)
            {
                seatAnchor.Changed -= OnSeatChanged;
            }
            if (chapterStateApplied != null)
            {
                chapterStateApplied.Raised -= OnChapterState;
            }
            // Listeners (the radio's push-to-talk) must not keep a step that no longer exists.
            SetOffered(false);
            if (state == ShoreState.Stepping)
            {
                StopAllCoroutines();
                if (fadeStartedHere && fader != null)
                {
                    fader.SetAlpha(0f);
                }
                fadeStartedHere = false;
                state = walkBody != null && walkBody.Active ? ShoreState.OnFoot : ShoreState.Seated;
            }
        }

        private void OnSeatChanged()
        {
            BoatSeat next = seatAnchor != null ? seatAnchor.Seat : null;
            if (next == seat)
            {
                return;
            }
            seat = next;
            boat = seat != null && seat.Boat != null ? seat.Boat.GetComponent<BoatBody>() : null;
            SetOffered(false);
            // A content scene change (behind GameFlow's fade) while on foot: the new scene starts in its boat.
            if (state == ShoreState.OnFoot)
            {
                ReturnToSeat();
            }
            // A scene whose seat says so (the lamp room) starts with the player standing there. The scene change is
            // behind GameFlow's fade, so no fade of our own.
            if (seat != null && seat.StartOnFoot && walkBody != null && state == ShoreState.Seated)
            {
                BeginOnFootAtSeat();
            }
        }

        private void OnChapterState(int chapterState)
        {
            if (walkBody != null)
            {
                walkBody.Frozen = ShoreRules.FreezesWalking(chapterState);
            }
        }

        /// <summary>On foot at the seat's position and yaw, no boat involved: the rig follows the body at the standing eye height.</summary>
        private void BeginOnFootAtSeat()
        {
            seat.Occupied = false;
            walkBody.Activate(seat.transform.position, seat.transform.eulerAngles.y);
            if (rigFollower != null)
            {
                rigFollower.FollowBody(walkBody.transform, standingEyeHeight);
            }
            state = ShoreState.OnFoot;
            silentNextOffer = true;
            if (onFootChanged != null)
            {
                onFootChanged.Raise(true);
            }
        }

        private void SetOffered(bool value)
        {
            if (value == offered)
            {
                return;
            }
            offered = value;
            if (stepOffered != null)
            {
                stepOffered.Raise(value);
            }
        }

        private void Update()
        {
            InputGateway gateway = inputAnchor != null ? inputAnchor.Gateway : null;
            bool primary = gateway != null && gateway.GetHand(Hand.Right).Primary;
            bool pressed = primary && !lastPrimary;
            lastPrimary = primary;

            if (state == ShoreState.Stepping || seat == null || boat == null)
            {
                return;
            }

            bool now;
            LandingSpot spot = null;
            if (state == ShoreState.Seated)
            {
                float best = float.MaxValue;
                if (landingSpots != null)
                {
                    Vector3 bow = seat.BowWorld;
                    for (int i = 0; i < landingSpots.Count; i++)
                    {
                        LandingSpot s = landingSpots.Get(i);
                        float d = s != null ? s.BowDistance(bow) : float.MaxValue;
                        if (d < best)
                        {
                            best = d;
                            spot = s;
                        }
                    }
                }
                now = spot != null && ShoreRules.CanStepAshore(best, boat.Speed, offered);
            }
            else
            {
                // Measured to the nearer of the bow and the seat: a boat left 1.5 m off the dock end has its seat ~3 m
                // from the deck edge, but its bow is in reach.
                Vector3 feet = walkBody != null ? walkBody.transform.position : Vector3.zero;
                float d = Mathf.Min(ShoreRules.HorizontalDistance(feet, seat.transform.position),
                    ShoreRules.HorizontalDistance(feet, seat.BowWorld));
                now = walkBody != null && ShoreRules.CanStepIn(d, offered);
            }

            if (now && !offered && !silentNextOffer)
            {
                Tick();
            }
            silentNextOffer = false;
            SetOffered(now);
            offeredSpot = now ? spot : null;

            // Paused (time stopped) or another fade running: no step.
            if (now && pressed && Time.timeScale > 0f && (fader == null || fader.Alpha < 0.01f))
            {
                BeginStep();
            }
        }

        private void BeginStep()
        {
            StartCoroutine(state == ShoreState.Seated ? StepAshore(offeredSpot) : StepIn());
        }

        private IEnumerator StepAshore(LandingSpot spot)
        {
            state = ShoreState.Stepping;
            SetOffered(false);
            yield return FadeOut();
            if (spot == null || seat == null || boat == null || walkBody == null)
            {
                state = ShoreState.Seated;
                yield return FadeIn();
                yield break;
            }
            boat.SetMoored(true);
            seat.Occupied = false;
            walkBody.Activate(spot.StandPosition, spot.StandYaw);
            if (rigFollower != null)
            {
                rigFollower.FollowBody(walkBody.transform, standingEyeHeight);
            }
            state = ShoreState.OnFoot;
            // Landing next to the boat must not offer the way back with a tick at once.
            silentNextOffer = true;
            if (onFootChanged != null)
            {
                onFootChanged.Raise(true);
            }
            yield return FadeIn();
        }

        private IEnumerator StepIn()
        {
            state = ShoreState.Stepping;
            SetOffered(false);
            yield return FadeOut();
            ReturnToSeat();
            silentNextOffer = true;
            yield return FadeIn();
        }

        /// <summary>Seated again: body off, rig on the seat, boat released (no fade here).</summary>
        private void ReturnToSeat()
        {
            if (walkBody != null)
            {
                walkBody.Deactivate();
            }
            if (rigFollower != null)
            {
                rigFollower.FollowSeat();
            }
            if (seat != null)
            {
                seat.Occupied = true;
            }
            if (boat != null)
            {
                boat.SetMoored(false);
            }
            state = ShoreState.Seated;
            if (onFootChanged != null)
            {
                onFootChanged.Raise(false);
            }
        }

        private IEnumerator FadeOut()
        {
            if (fader == null)
            {
                yield break;
            }
            fadeStartedHere = true;
            yield return fader.FadeTo(1f);
        }

        private IEnumerator FadeIn()
        {
            if (fader != null)
            {
                yield return fader.FadeTo(0f);
            }
            fadeStartedHere = false;
        }

        private void Tick()
        {
            TickCount++;
            if (hapticRequested != null)
            {
                hapticRequested.Raise(new HapticRequest(Hand.Right, tickAmplitude, tickSeconds));
            }
        }
    }
}
