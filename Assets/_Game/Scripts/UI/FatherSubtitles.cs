using MyVrGame.Core.Events;
using MyVrGame.Core.Settings;
using TMPro;
using UnityEngine;

namespace MyVrGame.UI
{
    /// <summary>
    /// The father's lines as world-anchored subtitles (03-content.md "Subtitles", 15-video-360.md: 1.5 m away, 15°
    /// below the horizon, never stuck to the face). Each line is placed once in front of the head when it starts, in
    /// the rig's frame (it rides with the boat, it does not follow the head), and stays until the voice ends
    /// (<see cref="SubtitleTimer"/>). Switched by <c>GameSettings.subtitles</c> (06-ui-ux.md Accessibility, default
    /// on); switching off hides a shown line. 0 allocations per frame.
    /// </summary>
    public sealed class FatherSubtitles : MonoBehaviour
    {
        [SerializeField] private SubtitleEventChannel subtitleRequested;
        [SerializeField] private GameSettingsAnchor settings;
        [SerializeField] private Transform head;
        [Tooltip("The rig root: the subtitle is parented here so it moves with the boat but not with the head.")]
        [SerializeField] private Transform rigRoot;
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text text;
        [SerializeField] private float distance = 1.5f;
        [SerializeField] private float degreesBelowEye = 15f;

        private readonly SubtitleTimer timer = new SubtitleTimer();
        private System.Action<Subtitle> onSubtitle;
        private System.Action<GameSettings> onSettings;

        public bool Showing => panel != null && panel.activeSelf;
        public string Text => text != null ? text.text : "";

        private void Awake()
        {
            onSubtitle = OnSubtitle;
            onSettings = OnSettings;
            if (panel != null && rigRoot != null && panel.transform.parent != rigRoot)
            {
                panel.transform.SetParent(rigRoot, true);
            }
            SetVisible(false);
        }

        private void OnEnable()
        {
            if (subtitleRequested != null)
            {
                subtitleRequested.Raised += onSubtitle;
            }
            if (settings != null)
            {
                settings.Changed += onSettings;
            }
        }

        private void OnDisable()
        {
            if (subtitleRequested != null)
            {
                subtitleRequested.Raised -= onSubtitle;
            }
            if (settings != null)
            {
                settings.Changed -= onSettings;
            }
        }

        private bool Enabled => settings == null || settings.Current == null || settings.Current.subtitles;

        private void OnSettings(GameSettings value)
        {
            if (!Enabled)
            {
                timer.Hide();
                SetVisible(false);
            }
        }

        private void OnSubtitle(Subtitle line)
        {
            if (!timer.Show(line.Text, line.Seconds, Enabled))
            {
                return;
            }
            if (text != null)
            {
                text.text = line.Text;
            }
            if (head != null && panel != null)
            {
                PanelPlacement.Place(head.position, head.rotation, distance, degreesBelowEye, out Vector3 p, out Quaternion r);
                panel.transform.SetPositionAndRotation(p, r);
            }
            SetVisible(true);
        }

        private void Update()
        {
            if (timer.Tick(Time.deltaTime))
            {
                SetVisible(false);
            }
        }

        private void SetVisible(bool on)
        {
            if (panel != null && panel.activeSelf != on)
            {
                panel.SetActive(on);
            }
        }
    }
}
