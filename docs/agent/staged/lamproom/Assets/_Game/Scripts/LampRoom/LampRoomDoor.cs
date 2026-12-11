using UnityEngine;

namespace MyVrGame.LampRoom
{
    /// <summary>
    /// Thin bridge on <c>Door_Pivot</c> (pivot on the hinge): steps <see cref="DoorHinge"/> and rotates the pivot
    /// about the world vertical, from its closed pose. <see cref="Open"/>, <see cref="Close"/> and
    /// <see cref="Toggle"/> are for the interaction layer (Meta Interaction SDK, later). Flip the sign of
    /// <c>openAngle</c> if the door swings into the room.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LampRoomDoor : MonoBehaviour
    {
        [Tooltip("Open angle from closed, degrees (sign per model: the door opens outwards onto the balcony).")]
        [Range(-180f, 180f)]
        [SerializeField] private float openAngle = DoorHinge.DefaultOpenAngle;
        [Tooltip("Max swing speed, °/s.")]
        [Min(0f)]
        [SerializeField] private float degreesPerSecond = DoorHinge.DefaultDegreesPerSecond;
        [SerializeField] private bool startOpen;

        private DoorHinge hinge;
        private Quaternion closedRotation;
        private Vector3 hingeAxis;

        /// <summary>The hinge state (test seam).</summary>
        public DoorHinge Hinge => hinge;

        /// <summary>Open the door.</summary>
        public void Open()
        {
            hinge.Open();
        }

        /// <summary>Close the door.</summary>
        public void Close()
        {
            hinge.Close();
        }

        /// <summary>Open a closed door, close an open one (also mid-swing).</summary>
        public void Toggle()
        {
            hinge.Toggle();
        }

        private void Awake()
        {
            closedRotation = transform.localRotation;
            hingeAxis = transform.parent != null ? transform.parent.InverseTransformDirection(Vector3.up) : Vector3.up;
            hinge = new DoorHinge(openAngle, degreesPerSecond, startOpen);
            Apply();
        }

        private void Update()
        {
            if (!hinge.IsMoving)
            {
                return;
            }
            hinge.Step(Time.deltaTime);
            Apply();
        }

        private void Apply()
        {
            transform.localRotation = Quaternion.AngleAxis(hinge.Angle, hingeAxis) * closedRotation;
        }
    }
}
