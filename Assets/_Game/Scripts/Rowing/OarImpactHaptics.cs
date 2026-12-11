using MyVrGame.Boat;
using MyVrGame.Controls;
using UnityEngine;

namespace MyVrGame.Rowing
{
    /// <summary>
    /// Knocks the player feels in the hand of ONE oar (02-gameplay.md "Feedback matrix"): the oar's shaft or blade
    /// hitting a rock, the shore or a prop → a strong pulse on that hand; the hull hitting something → a pulse on
    /// both hands (each oar's component sends its own). Sits on the oar's Rigidbody object for the collision
    /// callback. Sends only on the impact (collision enter / the boat-collided event): nothing per frame.
    /// </summary>
    public sealed class OarImpactHaptics : MonoBehaviour
    {
        [SerializeField] private OarBody oar;
        [SerializeField] private OarRig rig;
        [SerializeField] private HapticRequestEventChannel hapticRequested;
        [SerializeField] private BoatCollidedEventChannel boatCollided;
        [Tooltip("Oar knock: impulse (N·s) under which nothing is felt / that gives full strength; weakest amplitude; pulse length, s.")]
        [SerializeField] private float oarMinImpulse = 0.5f;
        [SerializeField] private float oarFullImpulse = 8f;
        [SerializeField] private float oarLowAmplitude = 0.5f;
        [SerializeField] private float oarSeconds = 0.08f;
        [Tooltip("Hull knock: the same for the boat's collision impulse (N·s).")]
        [SerializeField] private float hullMinImpulse = 15f;
        [SerializeField] private float hullFullImpulse = 200f;
        [SerializeField] private float hullLowAmplitude = 0.4f;
        [SerializeField] private float hullSeconds = 0.12f;

        /// <summary>Amplitude of the last pulse sent (test evidence).</summary>
        public float LastAmplitude { get; private set; }
        public int PulseCount { get; private set; }

        private Hand Hand => oar != null && oar.Side == BoatSide.Left ? Hand.Left : Hand.Right;

        private void OnEnable()
        {
            if (boatCollided != null)
            {
                boatCollided.Raised += OnBoatCollided;
            }
        }

        private void OnDisable()
        {
            if (boatCollided != null)
            {
                boatCollided.Raised -= OnBoatCollided;
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            Knock(collision.impulse.magnitude);
        }

        /// <summary>The oar hit something with <paramref name="impulse"/> N·s (collision callback; public as a test seam).</summary>
        public void Knock(float impulse)
        {
            Send(ImpactHapticMath.Amplitude(impulse, oarMinImpulse, oarFullImpulse, oarLowAmplitude), oarSeconds);
        }

        private void OnBoatCollided(BoatCollision collision)
        {
            Send(ImpactHapticMath.Amplitude(collision.Impulse, hullMinImpulse, hullFullImpulse, hullLowAmplitude), hullSeconds);
        }

        private void Send(float amplitude, float seconds)
        {
            if (amplitude <= 0f || hapticRequested == null)
            {
                return;
            }
            Hand hand = Hand;
            if (rig != null && !rig.IsHeld(hand))
            {
                return;
            }
            LastAmplitude = amplitude;
            PulseCount++;
            hapticRequested.Raise(new HapticRequest(hand, amplitude, seconds));
        }
    }
}
