using MyVrGame.Controls;
using MyVrGame.Core.Events;
using MyVrGame.Core.Flow;
using MyVrGame.Core.Pause;
using MyVrGame.Core.Settings;
using TMPro;
using UnityEngine;

namespace MyVrGame.UI
{
    /// <summary>
    /// The pause menu panel (06-ui-ux.md "Screens and panels", reference Menu1.png): opens when the menu pause reason is
    /// set (<c>menuOpenChanged</c> from <see cref="PauseController"/>), is placed once in front of the head, and is
    /// driven by a controller ray + trigger (B = back). State and rules are in <see cref="MenuModel"/>; settings edits
    /// go through the <see cref="SettingsService"/> (applied live, written when an edit ends). Runs in LateUpdate
    /// after the <see cref="InputGateway"/> (unscaled: the game is paused). No allocation per frame.
    /// Test seams: <see cref="SimulatePointer"/>, <see cref="TryGetControlPoint"/>, <see cref="Model"/>.
    /// </summary>
    [DefaultExecutionOrder(210)]
    public sealed class PauseMenuView : MonoBehaviour
    {
        public const float HoverHapticAmplitude = 0.15f;
        public const float HoverHapticSeconds = 0.02f;

        [Header("Systems")]
        [SerializeField] private PauseController pause;
        [Tooltip("New Journey is refused while a scene change runs.")]
        [SerializeField] private GameFlow flow;
        [SerializeField] private SettingsService settings;
        [SerializeField] private GuideCardDirector guides;
        [SerializeField] private InputGatewayAnchor inputAnchor;
        [Tooltip("Centre eye (head) of the rig.")]
        [SerializeField] private Transform head;
        [SerializeField] private UiText text;
        [Header("Channels")]
        [SerializeField] private BoolEventChannel menuOpenChanged;
        [SerializeField] private VoidEventChannel recenterRequested;
        [SerializeField] private StringEventChannel loadSceneRequested;
        [SerializeField] private VoidEventChannel newJourneyRequested;
        [SerializeField] private VoidEventChannel restartCheckpointRequested;
        private bool chapterSeen;
        [Tooltip("New Journey keeps the game paused until the new scene is loaded and the view is clear.")]
        [SerializeField] private StringEventChannel sceneLoaded;
        [Tooltip("Raised by RigFollower after a recenter (Calibrate, system recenter): the open panel re-places itself.")]
        [SerializeField] private VoidEventChannel recenterApplied;
        [SerializeField] private HapticRequestEventChannel hapticRequested;
        [Tooltip("Chapter state (int = ChapterState): StartScreen opens this panel as the start screen.")]
        [SerializeField] private IntEventChannel chapterStateChanged;
        [Tooltip("Raised when Start is pressed on the start screen (GameFlow starts the chapter).")]
        [SerializeField] private VoidEventChannel startRequested;
        [Tooltip("Scene New Journey loads (the first content scene).")]
        [SerializeField] private string firstScene = "";
        [Header("Placement (06-ui-ux.md)")]
        [SerializeField] private float distance = 1.4f;
        [SerializeField] private float degreesBelowEye = 8f;
        [SerializeField] private float maxRayDistance = 6f;
        [Header("Visuals")]
        [SerializeField] private GameObject panel;
        [SerializeField] private RectTransform canvasRect;
        [SerializeField] private MenuControl[] controls = new MenuControl[0];
        [SerializeField] private GameObject settingsPage;
        [SerializeField] private GameObject controlsPage;
        [SerializeField] private GameObject confirmPage;
        [SerializeField] private GameObject graphicsPage;
        [SerializeField] private TMP_Text pageHeader;
        [SerializeField] private TMP_Text confirmText;
        [SerializeField] private TMP_Text vignetteValue;
        [SerializeField] private TMP_Text boatVignetteValue;
        [SerializeField] private TMP_Text controlsEmpty;
        [Tooltip("One line about the settings file (could not be saved / was reset).")]
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private GameObject[] controlsRows = new GameObject[0];
        [SerializeField] private UnityEngine.UI.Image[] controlsRowArt = new UnityEngine.UI.Image[0];
        [SerializeField] private TMP_Text[] controlsRowLabel = new TMP_Text[0];
        [SerializeField] private TMP_Text[] controlsRowTitle = new TMP_Text[0];
        [SerializeField] private TMP_Text[] controlsRowLine = new TMP_Text[0];
        [SerializeField] private LineRenderer ray;
        [SerializeField] private RectTransform cursor;
        [Header("Colours (06-ui-ux.md Visual language)")]
        [SerializeField] private Color rowFill = new Color(0.075f, 0.224f, 0.251f, 1f);
        [SerializeField] private Color rowBorder = new Color(0.184f, 0.361f, 0.388f, 1f);
        [SerializeField] private Color gold = new Color(0.957f, 0.776f, 0.420f, 1f);
        [SerializeField] private Color selectedFill = new Color(0.45f, 0.38f, 0.2f, 1f);
        [SerializeField] private Color pressedFill = new Color(0.62f, 0.5f, 0.26f, 1f);
        [SerializeField] private Color cream = new Color(0.953f, 0.922f, 0.867f, 1f);

        private readonly MenuModel model = new MenuModel();
        private readonly TriggerEdge[] triggers = { new TriggerEdge(), new TriggerEdge() };
        private readonly bool[] secondaryWas = new bool[2];
        private readonly Vector3[] corners = new Vector3[4];
        private Rect[] rects;
        private Rect[] trackRects;
        private bool[] active;
        private Hand activeHand = Hand.Right;
        private int hover = -1;
        private int pressed = -1;
        private int dragging = -1;
        private bool dragChanged;
        private bool resumeOnSceneLoaded;
        private bool simulating;
        private Vector3 simOrigin;
        private Vector3 simDirection;
        private float simTrigger;
        private System.Action<int> onChapterState;

        public MenuModel Model => model;

        /// <summary>Control under the ray, None when there is none (tests).</summary>
        public MenuControlId Hovered => hover >= 0 ? controls[hover].Id : MenuControlId.None;

        public bool PanelVisible => panel != null && panel.activeSelf;

        public Transform PanelTransform => canvasRect;

        private void Awake()
        {
            if (canvasRect == null || panel == null || settings == null || pause == null)
            {
                Debug.LogError("PauseMenuView: panel, canvasRect, settings or pause is not wired (run SceneBuilder.BuildAll).", this);
                enabled = false;
                return;
            }
            int n = controls.Length;
            rects = new Rect[n];
            trackRects = new Rect[n];
            active = new bool[n];
            for (int i = 0; i < n; i++)
            {
                rects[i] = LocalRect(controls[i].Rect);
                trackRects[i] = controls[i].Track != null ? LocalRect(controls[i].Track) : rects[i];
            }
            model.HighTierAllowed = QualityTierDefaults.MaxForDevice(SystemInfo.deviceModel) == QualityTier.High;
            onChapterState = OnChapterState;
            ShowPanel(false);
        }

        private void OnEnable()
        {
            if (chapterStateChanged != null)
            {
                chapterStateChanged.Raised += onChapterState;
            }
            if (menuOpenChanged != null)
            {
                menuOpenChanged.Raised += OnMenuOpenChanged;
            }
            if (sceneLoaded != null)
            {
                sceneLoaded.Raised += OnSceneLoaded;
            }
            if (recenterApplied != null)
            {
                recenterApplied.Raised += OnRecenterApplied;
            }
        }

        private void OnDisable()
        {
            if (chapterStateChanged != null)
            {
                chapterStateChanged.Raised -= onChapterState;
            }
            if (menuOpenChanged != null)
            {
                menuOpenChanged.Raised -= OnMenuOpenChanged;
            }
            if (sceneLoaded != null)
            {
                sceneLoaded.Raised -= OnSceneLoaded;
            }
            if (recenterApplied != null)
            {
                recenterApplied.Raised -= OnRecenterApplied;
            }
        }

        private void OnRecenterApplied()
        {
            if (model.IsOpen)
            {
                PlaceInFront();
            }
        }

        private void OnSceneLoaded(string sceneName)
        {
            if (!resumeOnSceneLoaded)
            {
                return;
            }
            resumeOnSceneLoaded = false;
            pause.SetReason(PauseReason.Menu, false);
        }

        /// <summary>
        /// Test seam: point a ray from <paramref name="origin"/> along <paramref name="direction"/> with the trigger at
        /// <paramref name="trigger"/> (0..1) instead of the controllers, until <see cref="StopSimulation"/>.
        /// </summary>
        public void SimulatePointer(Vector3 origin, Vector3 direction, float trigger)
        {
            simulating = true;
            simOrigin = origin;
            simDirection = direction.normalized;
            simTrigger = trigger;
        }

        public void StopSimulation()
        {
            simulating = false;
        }

        /// <summary>World point at the centre of control <paramref name="id"/> (tests aim the ray there).</summary>
        public bool TryGetControlPoint(MenuControlId id, out Vector3 world)
        {
            for (int i = 0; i < controls.Length; i++)
            {
                if (controls[i].Id == id)
                {
                    world = canvasRect.TransformPoint(rects[i].center);
                    return true;
                }
            }
            world = Vector3.zero;
            return false;
        }

        /// <summary>World point at <paramref name="value01"/> along slider <paramref name="id"/>'s track (tests).</summary>
        public bool TryGetSliderPoint(MenuControlId id, float value01, out Vector3 world)
        {
            for (int i = 0; i < controls.Length; i++)
            {
                if (controls[i].Id == id)
                {
                    Rect t = trackRects[i];
                    world = canvasRect.TransformPoint(new Vector2(Mathf.Lerp(t.xMin, t.xMax, value01), rects[i].center.y));
                    return true;
                }
            }
            world = Vector3.zero;
            return false;
        }

        /// <summary>
        /// The start screen is this panel in its start mode, open while the chapter is at StartScreen. Wired to
        /// ChapterStateApplied (raised once the scene is loaded): the panel opens and the Menu pause clears behind the
        /// black, not while the old scene still shows (review 2026-12-14).
        /// </summary>
        private void OnChapterState(int state)
        {
            if (!enabled)
            {
                return;
            }
            // A last Menu press during the loading fade cannot be dismissed once the intro locks input.
            if (((ChapterState)state == ChapterState.Intro || resumeOnSceneLoaded) && pause != null)
            {
                resumeOnSceneLoaded = false;
                pause.SetReason(PauseReason.Menu, false);
            }
            chapterSeen = state != (int)ChapterState.None;
            bool start = (ChapterState)state == ChapterState.StartScreen;
            // Starting through the event channel can bypass the menu button (e.g. after credits).
            if (model.IsStartScreen && (ChapterState)state == ChapterState.Intro && guides != null)
            {
                guides.ResetRun();
            }
            if (start && !model.IsStartScreen)
            {
                if (pause != null)
                {
                    pause.SetReason(PauseReason.Menu, false);
                }
                OpenPanel(true);
            }
            else if (!start && model.IsStartScreen)
            {
                EndDrag();
                model.Close();
                ShowPanel(false);
            }
        }

        private void OpenPanel(bool startScreen)
        {
            if (startScreen)
            {
                model.OpenStartScreen();
            }
            else
            {
                model.Open();
            }
            PlaceInFront();
            triggers[0].Reset();
            triggers[1].Reset();
            secondaryWas[0] = true;
            secondaryWas[1] = true;
            hover = -1;
            pressed = -1;
            dragging = -1;
            ShowPanel(true);
            Refresh();
        }

        private void OnMenuOpenChanged(bool open)
        {
            if (!enabled || model.IsStartScreen)
            {
                // The start screen stays up; the Menu button does not toggle it.
                return;
            }
            if (open)
            {
                model.Open();
                PlaceInFront();
                triggers[0].Reset();
                triggers[1].Reset();
                secondaryWas[0] = true; // the button that opened nothing yet: ignore a B held at open
                secondaryWas[1] = true;
                hover = -1;
                pressed = -1;
                dragging = -1;
                ShowPanel(true);
                Refresh();
            }
            else
            {
                EndDrag();
                model.Close();
                ShowPanel(false);
            }
        }

        private void LateUpdate()
        {
            if (!model.IsOpen)
            {
                return;
            }
            InputGateway gateway = inputAnchor != null ? inputAnchor.Gateway : null;

            // Back (B / Y) on either hand.
            for (int h = 0; h < 2; h++)
            {
                bool b = !simulating && gateway != null && gateway.GetHand((Hand)h).Secondary;
                if (b && !secondaryWas[h])
                {
                    Handle(model.Back());
                    if (!model.IsOpen)
                    {
                        return;
                    }
                }
                secondaryWas[h] = b;
            }

            // Pointer: the hand whose trigger went down last owns the ray.
            Vector3 origin;
            Vector3 direction;
            TriggerEdge trigger;
            if (simulating)
            {
                triggers[1].Update(simTrigger);
                trigger = triggers[1];
                origin = simOrigin;
                direction = simDirection;
            }
            else
            {
                for (int h = 0; h < 2; h++)
                {
                    HandState s = gateway != null ? gateway.GetHand((Hand)h) : default;
                    triggers[h].Update(s.Tracked ? s.Trigger : 0f);
                    if (triggers[h].Pressed)
                    {
                        activeHand = (Hand)h;
                    }
                }
                HandState hand = gateway != null ? gateway.GetHand(activeHand) : default;
                trigger = triggers[(int)activeHand];
                if (!hand.Tracked)
                {
                    SetHover(-1);
                    ShowRay(false, Vector3.zero, Vector3.zero, Vector2.zero, false);
                    if (trigger.Released || !trigger.Held)
                    {
                        EndDrag();
                    }
                    return;
                }
                origin = hand.Position;
                direction = hand.Rotation * Vector3.forward;
            }

            bool hit = PanelRayMath.Hit(origin, direction, canvasRect.position, canvasRect.forward, maxRayDistance, out float d);
            Vector3 point = origin + direction * (hit ? d : 0.5f);
            Vector2 local = hit ? (Vector2)canvasRect.InverseTransformPoint(point) : Vector2.zero;
            for (int i = 0; i < controls.Length; i++)
            {
                active[i] = controls[i].gameObject.activeInHierarchy && model.IsAvailable(controls[i].Id);
            }
            int index = hit ? PanelRayMath.HitIndex(local, rects, active, controls.Length) : -1;
            ShowRay(true, origin, point, local, hit);

            if (dragging >= 0)
            {
                if (trigger.Held)
                {
                    if (hit)
                    {
                        Rect t = trackRects[dragging];
                        float v = PanelRayMath.SliderValue(local.x, t.xMin, t.xMax);
                        if (model.SetSlider(controls[dragging].Id, v, settings.Current) == MenuAction.SettingsChanged)
                        {
                            dragChanged = true;
                            settings.NotifyChanged();
                            RefreshSliders();
                        }
                    }
                    return;
                }
                EndDrag();
            }

            SetHover(index);
            if (trigger.Pressed && index >= 0)
            {
                MenuControlId id = controls[index].Id;
                if (SettingsEdits.IsSlider(id))
                {
                    dragging = index;
                    dragChanged = false;
                    Rect t = trackRects[index];
                    if (model.SetSlider(id, PanelRayMath.SliderValue(local.x, t.xMin, t.xMax), settings.Current) == MenuAction.SettingsChanged)
                    {
                        dragChanged = true;
                        settings.NotifyChanged();
                    }
                    RefreshSliders();
                    return;
                }
                pressed = index;
                RefreshControl(index);
                Handle(model.Press(id, settings.Current));
            }
            else if (trigger.Released && pressed >= 0)
            {
                int was = pressed;
                pressed = -1;
                if (was < controls.Length)
                {
                    RefreshControl(was);
                }
            }
        }

        private void Handle(MenuAction action)
        {
            switch (action)
            {
                case MenuAction.Resume:
                    if (pause != null)
                    {
                        pause.SetReason(PauseReason.Menu, false);
                    }
                    return;
                case MenuAction.RestartCheckpoint:
                case MenuAction.NewJourney:
                    bool checkpoint = action == MenuAction.RestartCheckpoint;
                    VoidEventChannel request = checkpoint ? restartCheckpointRequested : newJourneyRequested;
                    string sandbox = checkpoint && flow != null ? flow.CurrentScene : firstScene;
                    if ((flow != null && flow.IsBusy) || (chapterSeen ? request == null :
                        loadSceneRequested == null || string.IsNullOrEmpty(sandbox)))
                    {
                        break; // a scene change is running: stay in the menu
                    }
                    if (guides != null)
                    {
                        guides.ResetRun(keepHistory: checkpoint);
                    }
                    // Resume under black on ChapterStateApplied, or on SceneLoaded outside the chapter.
                    resumeOnSceneLoaded = true;
                    EndDrag();
                    model.Close();
                    ShowPanel(false);
                    if (chapterSeen)
                    {
                        request.Raise();
                    }
                    else
                    {
                        loadSceneRequested.Raise(sandbox);
                    }
                    return;
                case MenuAction.StartGame:
                    if (flow != null && flow.IsBusy)
                    {
                        break; // a scene change is running: stay on the start screen
                    }
                    if (guides != null)
                    {
                        guides.ResetRun();
                    }
                    if (pause != null)
                    {
                        pause.SetReason(PauseReason.Menu, false);
                    }
                    EndDrag();
                    model.Close();
                    ShowPanel(false);
                    if (startRequested != null)
                    {
                        startRequested.Raise();
                    }
                    return;
                case MenuAction.Quit:
                    Application.Quit();
                    return;
                case MenuAction.Recenter:
                    if (recenterRequested != null)
                    {
                        recenterRequested.Raise();
                    }
                    break;
                case MenuAction.SettingsChanged:
                    settings.NotifyChanged();
                    settings.Save();
                    break;
            }
            Refresh();
        }

        private void EndDrag()
        {
            if (dragging >= 0 && dragChanged && settings != null)
            {
                settings.Save();
            }
            dragging = -1;
            dragChanged = false;
        }

        private void PlaceInFront()
        {
            if (head == null || canvasRect == null)
            {
                return;
            }
            PanelPlacement.Place(head.position, head.rotation, distance, degreesBelowEye, out Vector3 p, out Quaternion r);
            canvasRect.SetPositionAndRotation(p, r);
        }

        private void ShowPanel(bool on)
        {
            if (panel != null)
            {
                panel.SetActive(on);
            }
            if (!on)
            {
                ShowRay(false, Vector3.zero, Vector3.zero, Vector2.zero, false);
            }
        }

        private void ShowRay(bool on, Vector3 from, Vector3 to, Vector2 local, bool onPanel)
        {
            if (ray != null)
            {
                if (ray.enabled != on)
                {
                    ray.enabled = on;
                }
                if (on)
                {
                    ray.SetPosition(0, from);
                    ray.SetPosition(1, to);
                }
            }
            if (cursor != null)
            {
                bool showCursor = on && onPanel;
                if (cursor.gameObject.activeSelf != showCursor)
                {
                    cursor.gameObject.SetActive(showCursor);
                }
                if (showCursor)
                {
                    cursor.anchoredPosition = local;
                }
            }
        }

        private void SetHover(int index)
        {
            if (index == hover)
            {
                return;
            }
            int was = hover;
            hover = index;
            if (was >= 0)
            {
                RefreshControl(was);
            }
            if (index >= 0)
            {
                RefreshControl(index);
                if (hapticRequested != null && !simulating)
                {
                    hapticRequested.Raise(new HapticRequest(activeHand, HoverHapticAmplitude, HoverHapticSeconds));
                }
            }
        }

        /// <summary>Redraw everything from the model and the settings (on open and after a press; never per frame).</summary>
        private void Refresh()
        {
            bool asking = model.Confirm != MenuConfirm.None;
            SetActive(settingsPage, !asking && model.Page == MenuPage.Settings);
            SetActive(controlsPage, !asking && model.Page == MenuPage.Controls);
            SetActive(graphicsPage, !asking && model.Page == MenuPage.Graphics);
            SetActive(confirmPage, asking);
            for (int i = 0; i < controls.Length; i++)
            {
                MenuControlId id = controls[i].Id;
                if (MenuModel.IsNavigation(id) || id == MenuControlId.QualityHigh || id == MenuControlId.MusicVolume ||
                    id == MenuControlId.EffectsVolume || id == MenuControlId.VoiceVolume)
                {
                    bool shown = model.IsVisible(id);
                    SetActive(controls[i].gameObject, shown);
                    // A slider's row label is a sibling, not a child (2026-12-14: "Music / Effects / Voice" showed
                    // without their sliders): hide it with the control.
                    if (controls[i].Track != null && controls[i].Label != null)
                    {
                        SetActive(controls[i].Label.gameObject, shown);
                    }
                }
            }
            if (text != null)
            {
                if (pageHeader != null)
                {
                    pageHeader.text = model.Page == MenuPage.Controls ? text.ControlsHeader
                        : model.Page == MenuPage.Graphics ? text.GraphicsHeader : text.SettingsHeader;
                }
                if (confirmText != null && asking)
                {
                    confirmText.text = model.Confirm switch
                    {
                        MenuConfirm.RestartCheckpoint => text.ConfirmRestartCheckpoint,
                        MenuConfirm.NewJourney => text.ConfirmNewJourney,
                        _ => text.ConfirmQuit,
                    };
                }
                if (boatVignetteValue != null)
                {
                    boatVignetteValue.text = text.VignetteName(settings.Current.vignette);
                }
                if (vignetteValue != null)
                {
                    vignetteValue.text = text.VignetteName(settings.Current.onFootVignette);
                }
                if (statusText != null)
                {
                    statusText.text = settings.LastSaveFailed ? text.SaveFailed : (settings.LoadWasReset ? text.SettingsReset : "");
                }
            }
            RefreshSliders();
            RefreshControlsPage();
            for (int i = 0; i < controls.Length; i++)
            {
                RefreshControl(i);
            }
        }

        private void RefreshSliders()
        {
            if (settings == null)
            {
                return;
            }
            for (int i = 0; i < controls.Length; i++)
            {
                MenuControl c = controls[i];
                if (!SettingsEdits.IsSlider(c.Id))
                {
                    continue;
                }
                float v = SettingsEdits.GetVolume(c.Id, settings.Current);
                if (c.TrackFill != null)
                {
                    c.TrackFill.anchorMax = new Vector2(v, 1f);
                }
                if (c.Knob != null)
                {
                    c.Knob.anchorMin = new Vector2(v, 0.5f);
                    c.Knob.anchorMax = new Vector2(v, 0.5f);
                }
                if (c.ValueLabel != null)
                {
                    c.ValueLabel.SetText("{0}%", Mathf.Round(v * 100f));
                }
            }
        }

        private void RefreshControlsPage()
        {
            int seen = guides != null ? guides.SeenCount : 0;
            for (int i = 0; i < controlsRows.Length; i++)
            {
                bool on = i < seen;
                SetActive(controlsRows[i], on);
                if (!on)
                {
                    continue;
                }
                GuideCardDefinition card = guides.SeenCard(i);
                controlsRowArt[i].sprite = card.ControllerArt;
                controlsRowLabel[i].text = card.ButtonLabel;
                controlsRowTitle[i].text = card.Title;
                controlsRowLine[i].text = card.MainLine;
            }
            if (controlsEmpty != null)
            {
                SetActive(controlsEmpty.gameObject, seen == 0);
                if (text != null)
                {
                    controlsEmpty.text = text.ControlsEmpty;
                }
            }
        }

        private void RefreshControl(int i)
        {
            MenuControl c = controls[i];
            bool selected = (MenuModel.IsNavigation(c.Id) && IsCurrentPage(c.Id))
                || (settings != null && SettingsEdits.IsSelected(c.Id, settings.Current));
            bool lit = selected || i == hover;
            if (c.Fill != null)
            {
                c.Fill.color = i == pressed ? pressedFill : (selected ? selectedFill : rowFill);
            }
            if (c.Outline != null)
            {
                c.Outline.color = lit ? gold : rowBorder;
            }
            if (c.Label != null)
            {
                c.Label.color = i == hover && !selected ? gold : cream;
            }
        }

        private bool IsCurrentPage(MenuControlId id)
        {
            if (model.Confirm != MenuConfirm.None)
            {
                return false;
            }
            return (id == MenuControlId.Settings && model.Page == MenuPage.Settings)
                || (id == MenuControlId.Controls && model.Page == MenuPage.Controls)
                || (id == MenuControlId.Graphics && model.Page == MenuPage.Graphics);
        }

        private Rect LocalRect(RectTransform rt)
        {
            rt.GetWorldCorners(corners);
            Vector3 a = canvasRect.InverseTransformPoint(corners[0]);
            Vector3 b = canvasRect.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        private static void SetActive(GameObject go, bool on)
        {
            if (go != null && go.activeSelf != on)
            {
                go.SetActive(on);
            }
        }
    }
}
