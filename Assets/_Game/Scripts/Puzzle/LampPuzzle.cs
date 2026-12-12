using System;

namespace MyVrGame.Puzzle
{
    /// <summary>
    /// The lighting puzzle of lighthouse 1 as plain state (02-gameplay.md §5). Props report what the player did
    /// (tray opened, match taken, strike, mirror spot on the wick for a frame, ring locked, lens angle to the sea);
    /// the puzzle answers with father lines, the hint step (0–7, 8 = lit) and <see cref="Lit"/>.
    /// Fire chain (steps 1–3) and ring chain (4–6) run in either order; step 7 needs both. The match never lights
    /// (red herring); the wick is lit by the mirror only.
    /// </summary>
    public sealed class LampPuzzle
    {
        /// <summary>Hint step once the light is lit.</summary>
        public const int LitStep = 8;

        private readonly PuzzleRules rules;
        private readonly bool[] rings = new bool[3];
        private bool entered;
        private bool trayOpen;
        private bool hasMatch;
        private int strikes;
        private bool sunLineSaid;
        private float dwell;
        private bool spotOnWick;
        private bool wickLit;
        private int ringsLocked;
        private int ringsPraised;
        private bool faceSeaSaid;
        private bool lensReadyNoFireSaid;
        private bool lensAimed;
        private bool mixUpSaid;
        private bool lit;
        private int hintStep;

        /// <summary>A scripted father line should play.</summary>
        public event Action<PuzzleLine> LineRequested;

        /// <summary>The step the father's hints are about changed (0–7, 8 = lit).</summary>
        public event Action<int> HintStepChanged;

        /// <summary>The light spot reached the wick (light vibration, 02-gameplay.md feedback matrix).</summary>
        public event Action SpotTouchedWick;

        /// <summary>The wick caught fire.</summary>
        public event Action WickLitChanged;

        /// <summary>Wick burning + rings locked + lens to the sea: event "Light is lit".</summary>
        public event Action Lit;

        public LampPuzzle(PuzzleRules rules)
        {
            this.rules = rules;
            if (this.rules.RingCount < 1 || this.rules.RingCount > 3)
            {
                this.rules.RingCount = 3;
            }
        }

        public bool TrayOpen => trayOpen;
        public bool HasMatch => hasMatch;
        public int Strikes => strikes;
        public bool WickLit => wickLit;
        public int RingsLocked => ringsLocked;
        public int RingCount => rules.RingCount;
        public bool RingsDone => ringsLocked >= rules.RingCount;
        public bool IsLit => lit;
        public int HintStep => hintStep;
        /// <summary>Seconds the mirror spot has rested on the wick without leaving it.</summary>
        public float Dwell => dwell;

        /// <summary>Step 0: the player looked at the table.</summary>
        public void Enter()
        {
            if (!entered)
            {
                entered = true;
                Say(PuzzleLine.WickOutFrameEmpty);
            }
            Refresh();
        }

        /// <summary>The matchbox tray reached its full travel.</summary>
        public void OpenTray()
        {
            entered = true;
            trayOpen = true;
            Refresh();
        }

        /// <summary>Try to pick a match; refused while the tray is not fully open (§5 step 1).</summary>
        public bool TakeMatch()
        {
            if (!trayOpen)
            {
                return false;
            }
            entered = true;
            hasMatch = true;
            Refresh();
            return true;
        }

        /// <summary>The match head was dragged along the striker. Returns true when it sparked (never a flame).</summary>
        public bool Strike()
        {
            if (!hasMatch)
            {
                return false;
            }
            strikes++;
            if (strikes >= rules.StrikesBeforeSunLine && !sunLineSaid)
            {
                sunLineSaid = true;
                Say(PuzzleLine.MatchesDamp);
            }
            Refresh();
            return true;
        }

        /// <summary>Per frame while the mirror can be aimed: is the light spot on the wick (within the hit radius)?</summary>
        public void MirrorUpdate(bool onWick, float deltaTime)
        {
            if (onWick && !spotOnWick)
            {
                SpotTouchedWick?.Invoke();
            }
            spotOnWick = onWick;
            if (wickLit)
            {
                return;
            }
            dwell = onWick ? dwell + deltaTime : 0f;
            if (dwell >= rules.MirrorDwellSeconds)
            {
                entered = true;
                wickLit = true;
                WickLitChanged?.Invoke();
                Say(PuzzleLine.WickPraise);
                Refresh();
                TryLight();
            }
        }

        /// <summary>Ring <paramref name="index"/> (0–2) locked in its groove.</summary>
        public void RingLocked(int index)
        {
            if (index < 0 || index >= rules.RingCount || rings[index])
            {
                return;
            }
            entered = true;
            rings[index] = true;
            ringsLocked++;
            // A panel taken out and put back does not repeat a line: praise once per count reached, and each of the two
            // "all panels in" lines at most once (the one that fits the flame when the panels are complete).
            if (!RingsDone)
            {
                if (ringsLocked > ringsPraised)
                {
                    ringsPraised = ringsLocked;
                    Say(PuzzleLine.RingPraise);
                }
            }
            else if (wickLit)
            {
                if (!faceSeaSaid)
                {
                    faceSeaSaid = true;
                    Say(PuzzleLine.FaceTheSea);
                }
            }
            else if (!lensReadyNoFireSaid)
            {
                // "The lens is ready, but the lamp has no fire" is said once: turning the lens later does not repeat it.
                lensReadyNoFireSaid = true;
                mixUpSaid = true;
                Say(PuzzleLine.LensReadyNoFire);
            }
            Refresh();
            TryLight();
        }

        /// <summary>
        /// Ring <paramref name="index"/> was taken out of its groove again (02-gameplay.md §5: a seated panel can be
        /// pulled out until the light is lit). Returns false when refused: not locked, or the light is already lit.
        /// </summary>
        public bool RingUnlocked(int index)
        {
            if (lit || index < 0 || index >= rules.RingCount || !rings[index])
            {
                return false;
            }
            rings[index] = false;
            ringsLocked--;
            Refresh();
            return true;
        }

        /// <summary>Per change of the lens frame: horizontal angle between the beam and the sea direction, degrees.</summary>
        public void LensUpdate(float angleToSeaDegrees)
        {
            bool aimed = angleToSeaDegrees <= rules.LensAngleDegrees;
            if (aimed && !lensAimed && !lit && !(wickLit && RingsDone) && !mixUpSaid)
            {
                // Order mix-up said once when the player turns an unfinished lamp to the sea (§5).
                if (wickLit && !RingsDone)
                {
                    mixUpSaid = true;
                    Say(PuzzleLine.FireNoLens);
                }
                else if (!wickLit && RingsDone)
                {
                    mixUpSaid = true;
                    lensReadyNoFireSaid = true;
                    Say(PuzzleLine.LensReadyNoFire);
                }
            }
            lensAimed = aimed;
            TryLight();
        }

        private void TryLight()
        {
            if (lit || !wickLit || !RingsDone || (rules.LensTurnRequired && !lensAimed))
            {
                return;
            }
            lit = true;
            Refresh();
            Lit?.Invoke();
        }

        private void Say(PuzzleLine line)
        {
            LineRequested?.Invoke(line);
        }

        private void Refresh()
        {
            int step = ComputeHintStep();
            if (step != hintStep)
            {
                hintStep = step;
                HintStepChanged?.Invoke(step);
            }
        }

        private int ComputeHintStep()
        {
            if (lit)
            {
                return LitStep;
            }
            if (!entered)
            {
                return 0;
            }
            bool fireFirst = !wickLit && (ringsLocked == 0 || RingsDone);
            if (fireFirst)
            {
                if (!hasMatch)
                {
                    return 1;
                }
                return strikes < rules.StrikesBeforeSunLine ? 2 : 3;
            }
            if (!RingsDone)
            {
                return 4 + ringsLocked;
            }
            return 7;
        }
    }
}
