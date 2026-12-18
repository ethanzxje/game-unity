using MyVrGame.Core.Events;
using UnityEngine;

namespace MyVrGame.Core.Flow
{
    /// <summary>
    /// Toggles a visual when GameFlow applies a state, e.g. tracked hands during the desk intro.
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
