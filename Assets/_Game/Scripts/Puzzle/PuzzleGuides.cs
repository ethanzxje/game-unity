using System;

namespace MyVrGame.Puzzle
{
    /// <summary>What the lamp-room guide rules look at each frame (filled by <see cref="LampRoomGuides"/>).</summary>
    public struct PuzzleGuideInput
    {
        /// <summary>The puzzle's opening line (scene 5, "puzzle.wickout") has been requested.</summary>
        public bool OpeningLineSaid;
        public bool RadioSpeaking;
        /// <summary>A hand is near a grabbable object (it glows).</summary>
        public bool HandNearGrabbable;
        public bool AnyHeld;
        public bool MatchboxHeld;
        public bool MatchTaken;
        public bool Struck;
        public bool MirrorHeld;
        public bool WickLit;
        public bool RingHeld;
        public bool RingLocked;
        public bool LensHeld;
        public bool Lit;
        public bool LogbookHeld;
        public int LogbookPage;
        /// <summary>The father's "wind the key" line (scene 7, "keepsake.windit") has been requested.</summary>
        public bool WindLineSaid;
        public bool KeyInReach;
        public bool KeepsakeOpened;
    }

    /// <summary>
    /// When the lamp-room guide cards G02–G09 show and hide (team sheet tab "guide", section B; 06-ui-ux.md "Guide
    /// cards"). Plain C#: <see cref="Tick"/> with the frame's <see cref="PuzzleGuideInput"/> raises
    /// <see cref="Requested"/> / <see cref="Done"/> with the card id. Each card is requested at most once per run and
    /// only "done" after it was requested; a card whose action is already done is never requested. The puzzle cards
    /// (mirror, ring, lens) show only after the player picked that object up on their own (no solution hints).
    /// </summary>
    public sealed class PuzzleGuides
    {
        public const string PickUp = "G02";
        public const string OpenMatchbox = "G03";
        public const string StrikeMatch = "G04";
        public const string AngleMirror = "G05";
        public const string FitRing = "G06";
        public const string TurnLens = "G07";
        public const string ReadLogbook = "G08";
        public const string WindMusicBox = "G09";

        /// <summary>G03 shows after the matchbox has been held this long, s (team sheet tab "guide", G03: the box held for 1 s).</summary>
        public const float MatchboxHoldSeconds = 1f;

        private const int Count = 8;
        private static readonly string[] Ids = { PickUp, OpenMatchbox, StrikeMatch, AngleMirror, FitRing, TurnLens, ReadLogbook, WindMusicBox };

        private readonly bool[] requested = new bool[Count];
        private readonly bool[] finished = new bool[Count];
        private float matchboxHeldFor;
        private bool mirrorWasHeld;
        private bool lensWasHeld;
        private int logbookPageAtShow;

        public event Action<string> Requested;
        public event Action<string> Done;

        public bool WasRequested(string id) => requested[Index(id)];
        public bool IsDone(string id) => finished[Index(id)];

        public void Tick(in PuzzleGuideInput s, float deltaTime)
        {
            // G02 pick up: after the opening line, when a hand first comes near a grabbable; done on the first grab.
            if (s.AnyHeld)
            {
                Finish(0);
            }
            else if (s.OpeningLineSaid && !s.RadioSpeaking && s.HandNearGrabbable)
            {
                Request(0);
            }

            // G03 open the matchbox: held 1 s; done when a match is taken.
            matchboxHeldFor = s.MatchboxHeld ? matchboxHeldFor + deltaTime : 0f;
            if (s.MatchTaken)
            {
                Finish(1);
            }
            else if (matchboxHeldFor >= MatchboxHoldSeconds)
            {
                Request(1);
            }

            // G04 strike: a match just taken; done on the first strike.
            if (s.Struck)
            {
                Finish(2);
            }
            else if (s.MatchTaken)
            {
                Request(2);
            }

            // G05 mirror: first grab of the mirror; done when it is let go or the wick catches.
            if (s.WickLit || (requested[3] && mirrorWasHeld && !s.MirrorHeld))
            {
                Finish(3);
            }
            else if (s.MirrorHeld)
            {
                Request(3);
            }
            mirrorWasHeld = s.MirrorHeld;

            // G06 lens ring: first grab of a ring; done when the first ring locks.
            if (s.RingLocked)
            {
                Finish(4);
            }
            else if (s.RingHeld)
            {
                Request(4);
            }

            // G07 lens: first grab of the frame; done when it is let go or the light is lit.
            if (s.Lit || (requested[5] && lensWasHeld && !s.LensHeld))
            {
                Finish(5);
            }
            else if (s.LensHeld)
            {
                Request(5);
            }
            lensWasHeld = s.LensHeld;

            // G08 logbook: first grab; done when a page is turned.
            if (requested[6] && s.LogbookPage != logbookPageAtShow)
            {
                Finish(6);
            }
            else if (s.LogbookHeld && !requested[6] && !finished[6])
            {
                logbookPageAtShow = s.LogbookPage;
                Request(6);
            }

            // G09 music box: the hand reaches the key and the father has said "wind the key"; done when the tune plays.
            if (s.KeepsakeOpened)
            {
                Finish(7);
            }
            else if (s.WindLineSaid && !s.RadioSpeaking && s.KeyInReach)
            {
                Request(7);
            }
        }

        /// <summary>New run: every card can show again.</summary>
        public void Reset()
        {
            Array.Clear(requested, 0, Count);
            Array.Clear(finished, 0, Count);
            matchboxHeldFor = 0f;
            mirrorWasHeld = false;
            lensWasHeld = false;
        }

        private void Request(int i)
        {
            if (requested[i] || finished[i])
            {
                return;
            }
            requested[i] = true;
            Requested?.Invoke(Ids[i]);
        }

        /// <summary>The card's action is done: tell the director once if it was shown, never show it later.</summary>
        private void Finish(int i)
        {
            if (finished[i])
            {
                return;
            }
            finished[i] = true;
            if (requested[i])
            {
                Done?.Invoke(Ids[i]);
            }
        }

        private static int Index(string id)
        {
            for (int i = 0; i < Count; i++)
            {
                if (Ids[i] == id)
                {
                    return i;
                }
            }
            throw new ArgumentException("unknown guide card " + id, nameof(id));
        }
    }
}
