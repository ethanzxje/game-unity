using MyVrGame.Controls;
using UnityEngine;

namespace MyVrGame.Puzzle
{
    /// <summary>
    /// A decoration the player may pick up and put back (the oil can, the keeper's logbook; 03-content.md §3 "decoration
    /// only"). It never feeds the lamp puzzle. Left out of reach it returns to its place after the tuning's delay
    /// (02-gameplay.md §5, <see cref="ReturnToPlace"/>); released near its place it plays a soft clink. 0 allocations
    /// per frame.
    /// </summary>
    public sealed class DecorProp : MonoBehaviour
    {
        [SerializeField] private Grabbable grabbable;
        [SerializeField] private PuzzleTuning tuning;
        [Tooltip("Seated eye point; reach is measured from here.")]
        [SerializeField] private Transform seatEye;
        [SerializeField] private AudioSource sfx;
        [Tooltip("Sound on release near the table (optional until the sound exists).")]
        [SerializeField] private AudioClip releaseSound;
        [Tooltip("Release sound plays only within this distance of the home spot, m.")]
        [SerializeField] private float soundRadius = 0.4f;
        [Tooltip("Below this height the object counts as dropped on the floor, m.")]
        [SerializeField] private float floorY = 0f;

        private ReturnToPlace returner;
        private Vector3 homePosition;

        private void Awake()
        {
            returner = new ReturnToPlace(tuning != null ? tuning.returnToPlaceSeconds : 3f);
            homePosition = grabbable != null ? grabbable.transform.position : transform.position;
        }

        private void OnEnable()
        {
            if (grabbable != null)
            {
                grabbable.Released += OnReleased;
            }
        }

        private void OnDisable()
        {
            if (grabbable != null)
            {
                grabbable.Released -= OnReleased;
            }
        }

        private void Update()
        {
            if (grabbable == null || seatEye == null || !grabbable.CanGrab)
            {
                return;
            }
            float reach = tuning != null ? tuning.reachRadius : 0.9f;
            Vector3 p = grabbable.transform.position;
            bool outOfReach = (p - seatEye.position).sqrMagnitude > reach * reach || p.y < floorY + 0.05f;
            if (returner.Update(grabbable.IsHeld, outOfReach, Time.deltaTime))
            {
                grabbable.ReturnHome();
            }
        }

        private void OnReleased(Hand hand, Grabbable released)
        {
            if (sfx == null || releaseSound == null)
            {
                return;
            }
            Vector3 d = released.transform.position - homePosition;
            if (d.sqrMagnitude <= soundRadius * soundRadius)
            {
                sfx.transform.position = released.transform.position;
                sfx.PlayOneShot(releaseSound);
            }
        }
    }
}
