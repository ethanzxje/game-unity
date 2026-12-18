using System;
using NUnit.Framework;

namespace MyVrGame.Puzzle.Tests
{
    /// <summary>Logbook pages, including the cover, with 0.3 s between turns in either direction.</summary>
    public sealed class PageTurnerTests
    {
        [Test]
        public void StartsClosed()
        {
            var t = new PageTurner(3, 0.3f);
            Assert.AreEqual(0, t.Page);
            Assert.IsFalse(t.IsOpen);
        }

        [Test]
        public void FirstTurnOpensTheCover_ThenPagesInOrder()
        {
            var t = new PageTurner(3, 0.3f);
            Assert.IsTrue(t.TryTurn(true, 0f));
            Assert.AreEqual(1, t.Page);
            Assert.IsTrue(t.IsOpen);
            Assert.IsTrue(t.TryTurn(true, 1f));
            Assert.AreEqual(2, t.Page);
            Assert.IsTrue(t.TryTurn(true, 2f));
            Assert.AreEqual(3, t.Page);
        }

        [Test]
        public void ForwardStopsAtLastPage()
        {
            var t = new PageTurner(2, 0.3f);
            t.TryTurn(true, 0f);
            t.TryTurn(true, 1f);
            Assert.IsTrue(t.IsLastPage);
            Assert.IsFalse(t.CanTurn(true, 5f));
            Assert.IsFalse(t.TryTurn(true, 5f));
            Assert.AreEqual(2, t.Page);
        }

        [Test]
        public void BackwardReturnsToCover_AndSharesTheTurnInterval()
        {
            var t = new PageTurner(2, 0.3f);
            Assert.IsFalse(t.TryTurn(true, 0f, backward: true));
            Assert.IsTrue(t.TryTurn(true, 0f));
            Assert.IsTrue(t.TryTurn(true, 1f));
            Assert.IsFalse(t.TryTurn(true, 1.2f, backward: true));
            Assert.IsFalse(t.TryTurn(false, 2f, backward: true));
            Assert.IsTrue(t.TryTurn(true, 2f, backward: true));
            Assert.AreEqual(1, t.Page);
            Assert.IsFalse(t.TryTurn(true, 2.1f));
            Assert.IsTrue(t.TryTurn(true, 3f, backward: true));
            Assert.IsFalse(t.IsOpen);
            Assert.IsFalse(t.TryTurn(true, 4f, backward: true));
            Assert.AreEqual(0, t.Page);
            Assert.IsTrue(t.TryTurn(true, 4f));
            Assert.AreEqual(1, t.Page);
        }

        [Test]
        public void NotHeld_NeverTurns()
        {
            var t = new PageTurner(3, 0.3f);
            Assert.IsFalse(t.TryTurn(false, 0f));
            Assert.AreEqual(0, t.Page);
        }

        [Test]
        public void MinimumIntervalBetweenTurns()
        {
            var t = new PageTurner(5, 0.3f);
            Assert.IsTrue(t.TryTurn(true, 10f));
            Assert.IsFalse(t.TryTurn(true, 10.2f));
            Assert.AreEqual(1, t.Page);
            Assert.IsTrue(t.TryTurn(true, 10.3f));
            Assert.AreEqual(2, t.Page);
        }

        [Test]
        public void RejectedTurnDoesNotRestartTheInterval()
        {
            var t = new PageTurner(5, 0.3f);
            t.TryTurn(true, 0f);
            t.TryTurn(true, 0.2f);
            Assert.IsTrue(t.TryTurn(true, 0.31f));
        }

        [Test]
        public void ClockGoingBackwards_DoesNotBlock()
        {
            var t = new PageTurner(5, 0.3f);
            t.TryTurn(true, 100f);
            Assert.IsTrue(t.TryTurn(true, 0.1f));
        }

        [Test]
        public void Reset_ClosesTheBook()
        {
            var t = new PageTurner(2, 0.3f);
            t.TryTurn(true, 0f);
            t.Reset();
            Assert.AreEqual(0, t.Page);
            Assert.IsTrue(t.TryTurn(true, 0f));
        }

        [Test]
        public void InvalidArguments_Throw()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new PageTurner(0, 0.3f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PageTurner(2, -1f));
        }
    }
}
