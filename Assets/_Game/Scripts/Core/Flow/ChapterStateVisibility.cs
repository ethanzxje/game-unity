using MyVrGame.Core.Events;
using UnityEngine;

namespace MyVrGame.Core.Flow
{
    /// <summary>
    /// Shows or hides <c>target</c> by chapter state (e.g. the present lamp room is hidden while the 360° memory overlay
    /// plays, 15-video-360.md "Present-day geometry around the player is hidden while the video plays"). Listens to
    /// GameFlow's <c>chapterStateApplied</c>, raised while the screen is black, so the change is never seen (comfort).
    /// </summary>
    public sealed class ChapterStateVisibility : MonoBehaviour
    {
        [SerializeField] private IntEventChannel chapterStateApplied;
        [SerializeField] private GameObject target;
        [SerializeField] private ChapterState[] hiddenIn = new ChapterState[0];

        private void OnEnable()
        {
            if (chapterStateApplied != null)
            {
                chapterStateApplied.Raised += OnState;
            }
        }

        private void OnDisable()
        {
            if (chapterStateApplied != null)
            {
                chapterStateApplied.Raised -= OnState;
            }
        }

        private void OnState(int state)
        {
            if (target == null)
            {
                return;
            }
            bool hide = false;
            for (int i = 0; i < hiddenIn.Length; i++)
            {
                hide |= (int)hiddenIn[i] == state;
            }
            if (target.activeSelf == hide)
            {
                target.SetActive(!hide);
            }
        }
    }
}
