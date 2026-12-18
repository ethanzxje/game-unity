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
        /// <summary>
        /// Chapter states in which the player is in the lamp room (Puzzle through Title). The start screen comes after Title
        /// in the enum (appended) but is not in the lamp room (review 2026-12-14).
        /// </summary>
        public static bool InLampRoom(Core.Flow.ChapterState state) =>
            state >= Core.Flow.ChapterState.Puzzle && state <= Core.Flow.ChapterState.Title;

        /// <summary>Hint step once the light is lit.</summary>
        public const int LitStep = 8;

        private readonly PuzzleRules rules;
        private bool orderHintSaid;
        private bool removedOuter;
        private bool entered;
        private bool arrived;
        private bool trayOpen;
        private bool hasMatch;
        private int strikes;
        private bool sunLineSaid;
        private float dwell;
        private bool spotOnWick;
        private bool wickLit;
        private int ringsLocked;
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

        // Development entry at the music box skips the puzzle's dialogue and one-shot effects.
        internal void RestoreLit()
        {
            arrived = entered = wickLit = lensAimed = lit = true;
            ringsLocked = rules.RingCount;
            hintStep = LitStep;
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

        /// <summary>
        /// Scene 4 (16-scene-script.md): the lamp-room fade has ended; the father recognises the room. Said once, and
        /// always before the opening line of the puzzle (<see cref="Enter"/> calls this first).
        /// </summary>
        public void Arrive()
        {
            if (!arrived)
            {
                arrived = true;
                Say(PuzzleLine.RoomUnchanged);
            }
        }

        /// <summary>The puzzle's opening line has been requested (the player looked at the table).</summary>
        public bool Entered => entered;

        /// <summary>The arrival line has been requested.</summary>
        public bool Arrived => arrived;

        /// <summary>Step 0: the player looked at the table.</summary>
        public void Enter()
        {
            Arrive();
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

        /// <summary>The match head was dragged along the striker. The damp match flares briefly and cannot light the wick.</summary>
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

        public bool CanSeat(int index) => !lit && !RingsDone && index == ringsLocked;

        public void CheckOrder(int index)
        {
            if (!orderHintSaid && index > ringsLocked && index < RingCount)
            {
                orderHintSaid = true;
                Say(PuzzleLine.RingOrder);
            }
        }

        public bool CanRemove(int index) => !lit && index >= 0 && index == ringsLocked - 1;

        public bool TryRemove(int index, float outwardMetres)
        {
            if (!CanRemove(index) || outwardMetres < 0.06f)
            {
                return false;
            }
            ringsLocked--;
            removedOuter = ringsLocked == 0;
            Refresh();
            return true;
        }

        /// <summary>Ring <paramref name="index"/> (0–2) locked in its groove.</summary>
        public void RingLocked(int index)
        {
            if (!CanSeat(index))
            {
                CheckOrder(index);
                return;
            }
            entered = true;
            removedOuter = false;
            ringsLocked++;
            if (!RingsDone)
            {
                Say(PuzzleLine.RingPraise);
            }
            else
            {
                // "The lens is ready, but the lamp has no fire" is said once: turning the lens later does not repeat it.
                mixUpSaid |= !wickLit;
                Say(wickLit ? PuzzleLine.FaceTheSea : PuzzleLine.LensReadyNoFire);
            }
            Refresh();
            TryLight();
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
            bool fireFirst = !wickLit && ((ringsLocked == 0 && !removedOuter) || RingsDone);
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
