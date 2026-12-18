using MyVrGame.Core.Events;
using MyVrGame.Core.Flow;
using UnityEngine;

namespace MyVrGame.Story
{
    /// <summary>Scene 8 stays in LampRoom. Both sounds come from the music box.</summary>
    public sealed class MemoryDirector : MonoBehaviour
    {
        [SerializeField] private IntEventChannel chapterStateChanged;
        [SerializeField] private FloatEventChannel cutFadeRequested;
        [SerializeField] private VoidEventChannel memoryFinished;
        [SerializeField] private AudioSource tune;
        [SerializeField] private AudioSource narration;

        private CueTimeline timeline;
        private float volume;

        private void OnEnable() => chapterStateChanged.Raised += OnState;

        private void OnDisable()
        {
            chapterStateChanged.Raised -= OnState;
            StopMemory();
        }

        private void OnState(int state)
        {
            if ((ChapterState)state != ChapterState.Memory)
            {
                StopMemory();
                return;
            }
            if (timeline != null) return;
            volume = tune.volume;
            timeline = ChapterTimelines.Memory(narration.clip.length);
            timeline.Fired += OnCue;
            timeline.Advance(0f);
        }

        private void OnCue(Cue cue)
        {
            switch (cue.Id)
            {
                case ChapterTimelines.FadeIn:
                    tune.Play();
                    cutFadeRequested.Raise(.55f);
                    break;
                case ChapterTimelines.MemoryNarration:
                    narration.Play();
                    cutFadeRequested.Raise(0f);
                    break;
                case ChapterTimelines.FadeOut:
                    cutFadeRequested.Raise(.55f);
                    break;
            }
        }

        private void Update()
        {
            if (timeline == null || Time.deltaTime <= 0f) return;
            timeline.Advance(Time.deltaTime);
            float remaining = timeline.Length - timeline.Time;
            if (remaining < ChapterTimelines.MemoryFadeOutSeconds)
                tune.volume = volume * Mathf.Clamp01(remaining / ChapterTimelines.MemoryFadeOutSeconds);
            if (!timeline.Finished) return;
            StopMemory();
            memoryFinished.Raise();
        }

        private void StopMemory()
        {
            if (timeline == null) return;
            timeline = null;
            // During scene unload the box and its audio sources may already be gone.
            if (tune != null)
            {
                tune.Stop();
                tune.volume = volume;
            }
            if (narration != null) narration.Stop();
            cutFadeRequested.Raise(0f);
        }
    }
}
