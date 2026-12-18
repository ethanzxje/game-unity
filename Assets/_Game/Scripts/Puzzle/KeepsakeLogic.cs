using System;

namespace MyVrGame.Puzzle
{
    /// <summary>
    /// Scenes 6 → 7 as plain state: the light comes on (music, silence, "I left something for you"), the box is revealed
    /// and its key can be turned. Scene 7 starts on a deliberate turn or after ~1 s in view, then "Do you remember this
    /// music box?", "Wind it up" 3 s later, and one full key turn opens it (02-gameplay.md §6).
    /// </summary>
    public sealed class KeepsakeLogic
    {
        private enum Phase { Dark, LightOn, Find, Keepsake, Opened }

        private readonly KeepsakeRules rules;
        private Phase phase = Phase.Dark;
        private float timer;
        private float viewTimer;
        private bool lineSaid;
        private bool seen;
        private bool windSaid;
        private float key;
        private int notchesPassed;

        public event Action<KeepsakeCue> Cue;

        /// <summary>One key notch passed (click + haptic).</summary>
        public event Action Notch;

        public KeepsakeLogic(KeepsakeRules rules)
        {
            this.rules = rules;
            if (this.rules.Notches < 1)
            {
                this.rules.Notches = 1;
            }
        }

        /// <summary>The box can be seen (revealed by the beam).</summary>
        public bool BoxVisible => phase != Phase.Dark;

        /// <summary>Only the key can be taken, from reveal until the lid opens.</summary>
        public bool KeyGrabbable => BoxVisible && !IsOpened;

        public float KeyTurnDegrees => key;

        public bool IsOpened => phase == Phase.Opened;

        /// <summary>Event "Light is lit": scene 6 starts.</summary>
        public void LightOn()
        {
            if (phase != Phase.Dark)
            {
                return;
            }
            phase = Phase.LightOn;
            timer = 0f;
        }

        /// <summary>Scene 7 starts (GameFlow moved to Keepsake after <see cref="KeepsakeCue.Seen"/>).</summary>
        public void BeginKeepsake()
        {
            if (phase == Phase.Keepsake || phase == Phase.Opened)
            {
                return;
            }
            phase = Phase.Keepsake;
            timer = 0f;
            windSaid = false;
            Raise(KeepsakeCue.RememberLine);
        }

        /// <summary>Per frame: is the box in view, and the frame time.</summary>
        public void Tick(bool boxInView, float deltaTime)
        {
            switch (phase)
            {
                case Phase.LightOn:
                    timer += deltaTime;
                    if (!lineSaid && timer >= rules.LeftSomethingDelay)
                    {
                        lineSaid = true;
                        Raise(KeepsakeCue.LeftSomethingLine);
                    }
                    if (timer >= rules.LightSequenceSeconds)
                    {
                        FinishLight();
                    }
                    break;
                case Phase.Find:
                    viewTimer = boxInView ? viewTimer + deltaTime : 0f;
                    if (viewTimer >= rules.ViewSeconds) MarkSeen();
                    break;
                case Phase.Keepsake:
                    timer += deltaTime;
                    if (!windSaid && timer >= rules.WindLineDelay)
                    {
                        windSaid = true;
                        Raise(KeepsakeCue.WindItUpLine);
                    }
                    break;
            }
        }

        private void FinishLight()
        {
            phase = Phase.Find;
            viewTimer = 0f;
            Raise(KeepsakeCue.LightSequenceFinished);
        }

        private void MarkSeen()
        {
            if (seen) return;
            seen = true;
            Raise(KeepsakeCue.Seen);
        }

        /// <summary>The key turned by <paramref name="degrees"/> (winding direction positive; backwards is ignored).</summary>
        public void TurnKey(float degrees)
        {
            if (degrees <= 0f) return;
            // Winding proves the player found the box. GameFlow enters Keepsake on Seen.
            if (phase == Phase.LightOn) FinishLight();
            if (phase == Phase.Find) MarkSeen();
            if (phase != Phase.Keepsake) return;
            key = Math.Min(key + degrees, rules.FullTurnDegrees);
            float notchSize = rules.FullTurnDegrees / rules.Notches;
            int passed = (int)(key / notchSize + 1e-4f);
            while (notchesPassed < passed)
            {
                notchesPassed++;
                Notch?.Invoke();
            }
            if (key >= rules.FullTurnDegrees)
            {
                phase = Phase.Opened;
                Raise(KeepsakeCue.Opened);
            }
        }

        private void Raise(KeepsakeCue cue)
        {
            Cue?.Invoke(cue);
        }
    }
}
