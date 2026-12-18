using System;

namespace MyVrGame.Puzzle
{
    /// <summary>
    /// Page state of the keeper's logbook (red herring, 02-gameplay.md §5): page 0 is the closed cover, the first turn
    /// opens it. Turns can go in either direction between the cover and the last page. A turn
    /// needs the book to be held and at least <c>minIntervalSeconds</c> since the last turn. Plain C#, no puzzle state.
    /// </summary>
    public sealed class PageTurner
    {
        private readonly float minInterval;
        private float lastTurnAt = float.NegativeInfinity;

        /// <param name="pageCount">Pages after the cover (page 1 = first page shown when the cover opens).</param>
        /// <param name="minIntervalSeconds">Shortest time between two turns, s (0.3).</param>
        public PageTurner(int pageCount, float minIntervalSeconds)
        {
            if (pageCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(pageCount), "A logbook needs at least one page.");
            }
            if (minIntervalSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(minIntervalSeconds));
            }
            PageCount = pageCount;
            minInterval = minIntervalSeconds;
        }

        public int PageCount { get; }

        /// <summary>0 = closed cover, 1..<see cref="PageCount"/> = the page shown.</summary>
        public int Page { get; private set; }

        public bool IsOpen => Page > 0;

        public bool IsLastPage => Page >= PageCount;

        /// <summary>True when a turn would be accepted now.</summary>
        public bool CanTurn(bool held, float now, bool backward = false)
        {
            if (!held || (backward ? !IsOpen : IsLastPage))
            {
                return false;
            }
            // A clock that went backwards (scene reload) never blocks.
            return now < lastTurnAt || now - lastTurnAt >= minInterval;
        }

        /// <summary>Turn one page if allowed; returns true when the shown page changed.</summary>
        public bool TryTurn(bool held, float now, bool backward = false)
        {
            if (!CanTurn(held, now, backward))
            {
                return false;
            }
            Page += backward ? -1 : 1;
            lastTurnAt = now;
            return true;
        }

        /// <summary>Close the book again (scene setup).</summary>
        public void Reset()
        {
            Page = 0;
            lastTurnAt = float.NegativeInfinity;
        }
    }
}
