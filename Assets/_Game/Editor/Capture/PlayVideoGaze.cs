using MyVrGame.Core.Flow;
using MyVrGame.Puzzle;
using UnityEditor;
using UnityEngine;

namespace MyVrGame.EditorTools.Capture
{
    /// <summary>
    /// Where the video camera looks in the lamp room (<see cref="PlayVideoRecorder"/>). The scripted scenario only
    /// poses the head once, straight ahead; a real player looks at the thing in their hands and at where it has to go.
    /// This turns the video camera (never the gameplay head: the puzzle and its tests see the same input as before)
    /// toward the object of the current step, glances between that object and its goal, leans a little toward it and
    /// adds the small sway of a head that is never perfectly still. Editor only.
    /// </summary>
    public static class PlayVideoGaze
    {
        /// <summary>What the scripted player is working on in the lamp room, from the puzzle state.</summary>
        public enum GazeFocus
        {
            None,
            Matchbox,
            Strike,
            Mirror,
            Ring,
            Lens,
            Beam,
        }

        /// <summary>One glance cycle: this long on the object in hand, then the rest on its goal, s.</summary>
        public const float CycleSeconds = 5f;
        public const float ToolSeconds = 3f;

        private const float TurnSeconds = 0.28f;
        private const float LeanMetres = 0.1f;
        private const float SwayDegrees = 0.9f;

        private static GameFlow flow;
        private static LampPuzzleController controller;
        private static Transform tray;
        private static Transform match;
        private static Transform striker;
        private static Transform mirror;
        private static Transform wick;
        private static Transform lensFrame;
        private static Transform sea;
        private static readonly Transform[] rings = new Transform[3];
        private static readonly Transform[] slots = new Transform[3];
        private static GazeFocus focus;
        private static float focusSeconds;
        private static bool hasPose;
        private static Quaternion rotation;
        private static Vector3 lean;
        private static int searchCountdown;

        /// <summary>The step the player is on (02-gameplay.md §5: tray and match, strikes, mirror, three rings, lens).</summary>
        public static GazeFocus FocusFor(bool hasMatch, int strikes, bool wickLit, bool ringsDone, bool lit)
        {
            if (lit)
            {
                return GazeFocus.Beam;
            }
            if (wickLit)
            {
                return ringsDone ? GazeFocus.Lens : GazeFocus.Ring;
            }
            if (!hasMatch)
            {
                return GazeFocus.Matchbox;
            }
            // The damp match takes two strikes; after them the player turns to the sunlight and the mirror.
            return strikes < 2 ? GazeFocus.Strike : GazeFocus.Mirror;
        }

        /// <summary>True in the part of the glance cycle spent on the goal (wick, slot, sea) instead of the object in hand.</summary>
        public static bool LooksAtGoal(float secondsInFocus)
        {
            return Mathf.Repeat(secondsInFocus, CycleSeconds) >= ToolSeconds;
        }

        public static void Reset()
        {
            flow = Object.FindFirstObjectByType<GameFlow>();
            controller = null;
            hasPose = false;
            focus = GazeFocus.None;
            focusSeconds = 0f;
            lean = Vector3.zero;
            searchCountdown = 0;
        }

        /// <summary>The camera pose for this frame: <paramref name="head"/> outside the lamp room, the gaze pose in it.</summary>
        public static Pose Apply(Pose head, float deltaTime)
        {
            // Frame the desk in the recording only. Follow scripted gaze for the box, memory and ship.
            if (flow != null)
            {
                var state = flow.ChapterState;
                if (state != ChapterState.Puzzle && state != ChapterState.LightOn)
                {
                    hasPose = false;
                    if (state == ChapterState.StartScreen)
                        head.rotation *= Quaternion.Euler(21f, 0f, 0f);
                    else if (state == ChapterState.Intro && UnityEngine.SceneManagement.SceneManager.GetSceneByName(ChapterScenes.Intro).isLoaded)
                        head.rotation *= Quaternion.Euler(34f, 0f, 0f);
                    else if (state == ChapterState.IntoBoat || state == ChapterState.RowToLighthouse)
                        head.rotation *= Quaternion.Euler(10f, 0f, 0f);
                    return head;
                }
            }
            if (controller == null && !FindController())
            {
                hasPose = false;
                return head;
            }
            LampPuzzle puzzle = controller.Puzzle;
            if (puzzle == null)
            {
                return head;
            }
            GazeFocus now = FocusFor(puzzle.HasMatch, puzzle.Strikes, puzzle.WickLit, puzzle.RingsDone, puzzle.IsLit);
            if (now != focus)
            {
                focus = now;
                focusSeconds = 0f;
            }
            focusSeconds += deltaTime;
            if (!Target(puzzle, head, out Vector3 point))
            {
                return head;
            }
            Vector3 to = point - head.position;
            Quaternion wanted = to.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(to, Vector3.up) : head.rotation;
            // A head turns fast and settles: exponential approach, the same at any frame rate.
            float k = 1f - Mathf.Exp(-deltaTime / TurnSeconds);
            if (!hasPose)
            {
                rotation = head.rotation;
                hasPose = true;
            }
            rotation = Quaternion.Slerp(rotation, wanted, k);
            Vector3 flat = new Vector3(to.x, 0f, to.z);
            Vector3 wantedLean = flat.sqrMagnitude > 1e-4f ? flat.normalized * LeanMetres : Vector3.zero;
            lean = Vector3.Lerp(lean, wantedLean, k * 0.5f);
            float t = Time.time;
            Quaternion sway = Quaternion.Euler(
                (Mathf.PerlinNoise(t * 0.31f, 3.7f) - 0.5f) * 2f * SwayDegrees,
                (Mathf.PerlinNoise(9.1f, t * 0.27f) - 0.5f) * 2f * SwayDegrees,
                0f);
            return new Pose(head.position + lean, rotation * sway);
        }

        private static bool Target(LampPuzzle puzzle, Pose head, out Vector3 point)
        {
            bool goal = LooksAtGoal(focusSeconds);
            Transform t = null;
            point = Vector3.zero;
            switch (focus)
            {
                case GazeFocus.Matchbox:
                    t = puzzle.TrayOpen && match != null ? match : tray;
                    break;
                case GazeFocus.Strike:
                    t = goal && match != null ? match : (striker != null ? striker : tray);
                    break;
                case GazeFocus.Mirror:
                    t = goal ? wick : mirror;
                    break;
                case GazeFocus.Ring:
                {
                    int i = Mathf.Clamp(puzzle.RingsLocked, 0, rings.Length - 1);
                    t = goal ? slots[i] : rings[i];
                    break;
                }
                case GazeFocus.Lens:
                    if (goal && sea != null && lensFrame != null)
                    {
                        point = lensFrame.position + sea.forward * 8f;
                        return true;
                    }
                    t = lensFrame;
                    break;
                case GazeFocus.Beam:
                    if (sea != null && lensFrame != null)
                    {
                        // The light is lit: the player looks out along the beam, then back at the lamp.
                        point = goal ? lensFrame.position : lensFrame.position + sea.forward * 12f + Vector3.down * 1.5f;
                        return true;
                    }
                    t = lensFrame;
                    break;
            }
            if (t == null)
            {
                return false;
            }
            point = t.position;
            return true;
        }

        private static bool FindController()
        {
            if (searchCountdown-- > 0)
            {
                return false;
            }
            searchCountdown = 30;
            LampPuzzleController[] found = Object.FindObjectsByType<LampPuzzleController>(FindObjectsSortMode.None);
            if (found.Length == 0)
            {
                return false;
            }
            controller = found[0];
            // The controller keeps its scene references private: read them the way the Inspector does.
            var so = new SerializedObject(controller);
            tray = Ref(so.FindProperty("tray"));
            match = Ref(so.FindProperty("match"));
            striker = Ref(so.FindProperty("striker"));
            mirror = Ref(so.FindProperty("mirror"));
            wick = Ref(so.FindProperty("wick"));
            lensFrame = Ref(so.FindProperty("lensFrame"));
            sea = Ref(so.FindProperty("sea"));
            SerializedProperty ringList = so.FindProperty("rings");
            SerializedProperty slotList = so.FindProperty("ringSlots");
            for (int i = 0; i < rings.Length; i++)
            {
                rings[i] = ringList != null && i < ringList.arraySize ? Ref(ringList.GetArrayElementAtIndex(i)) : null;
                slots[i] = slotList != null && i < slotList.arraySize ? Ref(slotList.GetArrayElementAtIndex(i)) : null;
            }
            focus = GazeFocus.None;
            focusSeconds = 0f;
            return true;
        }

        private static Transform Ref(SerializedProperty property)
        {
            Object value = property != null ? property.objectReferenceValue : null;
            Transform transform = value as Transform;
            if (transform != null)
            {
                return transform;
            }
            Component component = value as Component;
            return component != null ? component.transform : null;
        }
    }
}
