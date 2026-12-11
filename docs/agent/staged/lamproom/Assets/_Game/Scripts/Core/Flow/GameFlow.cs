using System.Collections;
using MyVrGame.Core.Events;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVrGame.Core.Flow
{
    /// <summary>
    /// The only owner of scene changes (lint CS011). Lives in the persistent scene; loads one content scene at a time
    /// additively, always behind the <see cref="ScreenFader"/>. Other systems request a scene by raising
    /// <c>loadSceneRequested</c> with the scene name, or a return to the previous content scene by raising
    /// <c>returnSceneRequested</c>; <c>sceneLoaded</c> is raised once the new scene is active and the view is clear
    /// again. The player is placed in the new scene by the rig (boat seat or <see cref="PlayerSpawnPoint"/>) while the
    /// view is black; this class never touches the rig.
    /// </summary>
    public sealed class GameFlow : MonoBehaviour
    {
        /// <summary>The lighthouse lamp room interior, entered from the lighthouse dock (own scene).</summary>
        public const string LampRoomScene = "LampRoom";

        [SerializeField] private ScreenFader fader;
        [SerializeField] private StringEventChannel loadSceneRequested;
        [Tooltip("Optional: go back to the previous content scene (e.g. leaving the lamp room).")]
        [SerializeField] private VoidEventChannel returnSceneRequested;
        [SerializeField] private StringEventChannel sceneLoaded;
        [Tooltip("Scene loaded at start when no content scene is open yet (empty = stay in the persistent scene).")]
        [SerializeField] private string firstScene = "";

        private readonly SceneHistory history = new SceneHistory();
        private bool busy;

        /// <summary>True while a scene change (fade, unload, load) is running.</summary>
        public bool IsBusy => busy;

        /// <summary>Name of the active content scene, empty when none.</summary>
        public string CurrentScene => history.Current;

        /// <summary>Scene <see cref="ReturnToPrevious"/> goes back to, empty when none.</summary>
        public string PreviousScene => history.Previous;

        private void OnEnable()
        {
            if (loadSceneRequested != null)
            {
                loadSceneRequested.Raised += Load;
            }
            if (returnSceneRequested != null)
            {
                returnSceneRequested.Raised += ReturnToPrevious;
            }
        }

        private void OnDisable()
        {
            if (loadSceneRequested != null)
            {
                loadSceneRequested.Raised -= Load;
            }
            if (returnSceneRequested != null)
            {
                returnSceneRequested.Raised -= ReturnToPrevious;
            }
        }

        private void Start()
        {
            // Play pressed with a content scene already open next to the persistent one: adopt it (fast iteration).
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (s != gameObject.scene && s.isLoaded)
                {
                    history.Adopt(s.name);
                    SceneManager.SetActiveScene(s);
                    break;
                }
            }
            if (history.Current.Length > 0 || string.IsNullOrEmpty(firstScene))
            {
                StartCoroutine(fader.FadeTo(0f));
                return;
            }
            Load(firstScene);
        }

        /// <summary>Change to <paramref name="sceneName"/> behind a fade. Ignored (with a warning) while busy.</summary>
        public void Load(string sceneName)
        {
            if (busy)
            {
                Debug.LogWarning($"GameFlow: '{sceneName}' requested while a scene change is running; ignored.");
                return;
            }
            StartCoroutine(LoadRoutine(sceneName, false));
        }

        /// <summary>Enter the lighthouse lamp room behind a fade; <see cref="ReturnToPrevious"/> comes back.</summary>
        public void EnterLampRoom()
        {
            Load(LampRoomScene);
        }

        /// <summary>
        /// Go back to the content scene that was active before the current one, behind a fade. Ignored (with a
        /// warning) while busy or when there is nothing to return to.
        /// </summary>
        public void ReturnToPrevious()
        {
            if (busy)
            {
                Debug.LogWarning("GameFlow: return requested while a scene change is running; ignored.");
                return;
            }
            if (!history.TryGetReturnTarget(out string target))
            {
                Debug.LogWarning("GameFlow: return requested but there is no previous scene; ignored.");
                return;
            }
            StartCoroutine(LoadRoutine(target, true));
        }

        private IEnumerator LoadRoutine(string sceneName, bool isReturn)
        {
            busy = true;
            yield return fader.FadeTo(1f);
            if (Application.CanStreamedLevelBeLoaded(sceneName) == false)
            {
                // Not in the build list: stay where we are, visibly, instead of leaving the player in black.
                Debug.LogError($"GameFlow: scene '{sceneName}' is not in the build list (run the scene builder).");
                yield return fader.FadeTo(0f);
                busy = false;
                yield break;
            }
            string current = history.Current;
            if (current.Length > 0)
            {
                AsyncOperation unload = SceneManager.UnloadSceneAsync(current);
                while (unload != null && !unload.isDone)
                {
                    yield return null;
                }
            }
            AsyncOperation load = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
            while (load != null && !load.isDone)
            {
                yield return null;
            }
            SceneManager.SetActiveScene(SceneManager.GetSceneByName(sceneName));
            if (isReturn)
            {
                history.Returned(sceneName);
            }
            else
            {
                history.Entered(sceneName);
            }
            // One frame under the black: the rig places the player at the new seat / spawn point (LateUpdate).
            yield return null;
            yield return fader.FadeTo(0f);
            busy = false;
            if (sceneLoaded != null)
            {
                sceneLoaded.Raise(sceneName);
            }
        }
    }
}
