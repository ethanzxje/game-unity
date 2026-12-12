using MyVrGame.Core.Events;
using UnityEngine;

namespace MyVrGame.Core.Pause
{
    /// <summary>
    /// Pauses the game on focus loss (store rule: nothing simulates while the system menu is open or the headset is
    /// off), on OS pause and on the menu button. Sets <c>Time.timeScale</c> 0 and pauses audio; raises
    /// <c>pauseChanged</c> (true = paused). Resume restores time scale; the rig recenters behind a fade on resume
    /// (RigFollower listens to <c>pauseChanged</c>). Lives in the persistent scene.
    /// </summary>
    public sealed class PauseController : MonoBehaviour
    {
        [Tooltip("From InputGateway: true = app has input focus.")]
        [SerializeField] private BoolEventChannel inputFocusChanged;
        [Tooltip("Menu button: toggles the menu pause reason (opens / closes the pause menu, 06-ui-ux.md).")]
        [SerializeField] private VoidEventChannel menuPressed;
        [Tooltip("Raised with true when the game pauses, false when it resumes.")]
        [SerializeField] private BoolEventChannel pauseChanged;
        [Tooltip("Raised with true when the menu reason is set (menu opens), false when it is cleared.")]
        [SerializeField] private BoolEventChannel menuOpenChanged;

        private readonly PauseState state = new PauseState();

        /// <summary>True while paused for any reason.</summary>
        public bool IsPaused => state.IsPaused;

        /// <summary>True while the pause menu reason is set.</summary>
        public bool MenuOpen => (state.Reasons & PauseReason.Menu) != 0;

        /// <summary>Set or clear one pause reason (menu, tests).</summary>
        public void SetReason(PauseReason reason, bool active)
        {
            bool menuBefore = MenuOpen;
            bool pausedChanged = state.Set(reason, active);
            if (MenuOpen != menuBefore && menuOpenChanged != null)
            {
                menuOpenChanged.Raise(MenuOpen);
            }
            if (!pausedChanged)
            {
                return;
            }
            bool paused = state.IsPaused;
            Time.timeScale = paused ? 0f : 1f;
            AudioListener.pause = paused;
            if (pauseChanged != null)
            {
                pauseChanged.Raise(paused);
            }
        }

        private void OnEnable()
        {
            if (inputFocusChanged != null)
            {
                inputFocusChanged.Raised += OnInputFocusChanged;
            }
            if (menuPressed != null)
            {
                menuPressed.Raised += OnMenuPressed;
            }
        }

        private void OnDisable()
        {
            if (inputFocusChanged != null)
            {
                inputFocusChanged.Raised -= OnInputFocusChanged;
            }
            if (menuPressed != null)
            {
                menuPressed.Raised -= OnMenuPressed;
            }
        }

        private void OnApplicationPause(bool pause)
        {
            SetReason(PauseReason.AppPaused, pause);
        }

        private void OnInputFocusChanged(bool hasFocus)
        {
            SetReason(PauseReason.FocusLost, !hasFocus);
        }

        private void OnMenuPressed()
        {
            SetReason(PauseReason.Menu, !MenuOpen);
        }
    }
}
