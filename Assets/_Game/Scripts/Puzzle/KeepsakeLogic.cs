using System;

namespace MyVrGame.Puzzle
{
    /// <summary>
    /// Scenes 6 → 7 as plain state: the light comes on (music, silence, "I left something for you"), the box is revealed
    /// but only grabbable in scene 7, scene 7 starts after the box has been in view ~1 s, then "Do you remember this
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

        /// <summary>The box can be grabbed (scene 7 only).</summary>
        public bool BoxGrabbable => phase == Phase.Keepsake || phase == Phase.Opened;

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
                        phase = Phase.Find;
                        viewTimer = 0f;
                        Raise(KeepsakeCue.LightSequenceFinished);
                    }
                    break;
                case Phase.Find:
                    viewTimer = boxInView ? viewTimer + deltaTime : 0f;
                    if (!seen && viewTimer >= rules.ViewSeconds)
                    {
                        seen = true;
                        Raise(KeepsakeCue.Seen);
                    }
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

        /// <summary>The key turned by <paramref name="degrees"/> (winding direction positive; backwards is ignored).</summary>
        public void TurnKey(float degrees)
        {
            if (phase != Phase.Keepsake || degrees <= 0f)
            {
                return;
            }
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
