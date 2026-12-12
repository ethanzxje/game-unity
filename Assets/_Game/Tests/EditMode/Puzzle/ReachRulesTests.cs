using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Puzzle.Tests
{
    /// <summary>02-gameplay.md §5 (user 2026-12-12): the player stands and walks, so "out of reach" is measured from the head.</summary>
    public sealed class ReachRulesTests
    {
        private static readonly Vector3 Head = new Vector3(0f, 1.6f, 2.3f);

        [Test]
        public void IsOutOfReach_OnATableAnArmAway_False()
        {
            // Table top 0.76 m, 0.5 m in front of the standing player: 0.5 m ahead, 0.84 m down = 0.98 m.
            Assert.IsFalse(ReachRules.IsOutOfReach(new Vector3(0f, 0.76f, 1.8f), Head, 1.2f, 0f));
        }

        [Test]
        public void IsOutOfReach_TwoMetresAway_True()
        {
            Assert.IsTrue(ReachRules.IsOutOfReach(new Vector3(0f, 1.2f, 0.3f), Head, 1.2f, 0f));
        }

        [Test]
        public void IsOutOfReach_OnTheFloorBesideThePlayer_True()
        {
            Assert.IsTrue(ReachRules.IsOutOfReach(new Vector3(0f, 0.02f, 2.2f), Head, 3f, 0f));
        }

        [Test]
        public void IsOutOfReach_MovesWithTheHead()
        {
            var p = new Vector3(-2.3f, 1.0f, 0.2f);
            Assert.IsTrue(ReachRules.IsOutOfReach(p, Head, 1.2f, 0f), "player at the door");
            Assert.IsFalse(ReachRules.IsOutOfReach(p, new Vector3(-1.5f, 1.6f, 0.4f), 1.2f, 0f), "player walked to the mirror");
        }
    }
}
