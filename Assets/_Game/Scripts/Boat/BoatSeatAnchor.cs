using System;
using UnityEngine;

namespace MyVrGame.Boat
{
    /// <summary>
    /// Runtime anchor asset: the boat seat in the loaded content scene registers here, the rig in the persistent
    /// scene reads it (cross-scene reference without Find or singletons). <see cref="Changed"/> fires on set/clear.
    /// </summary>
    [CreateAssetMenu(menuName = "MyVrGame/Anchors/Boat Seat Anchor", fileName = "BoatSeatAnchor")]
    public sealed class BoatSeatAnchor : ScriptableObject
    {
        [NonSerialized] private BoatSeat seat;

        /// <summary>Raised when the seat is set or cleared.</summary>
        public event Action Changed;

        /// <summary>The current seat, or null.</summary>
        public BoatSeat Seat => seat;

        /// <summary>Register <paramref name="value"/> as the current seat.</summary>
        public void Set(BoatSeat value)
        {
            seat = value;
            Changed?.Invoke();
        }

        /// <summary>Clear the seat if it is still <paramref name="value"/>.</summary>
        public void Clear(BoatSeat value)
        {
            if (seat == value)
            {
                seat = null;
                Changed?.Invoke();
            }
        }
    }
}
