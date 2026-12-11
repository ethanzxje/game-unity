using MyVrGame.Core.Flow;
using NUnit.Framework;

namespace MyVrGame.Core.Tests
{
    public sealed class SceneHistoryTests
    {
        [Test]
        public void New_HasNoCurrentNoPrevious()
        {
            var h = new SceneHistory();
            Assert.AreEqual("", h.Current);
            Assert.IsFalse(h.HasPrevious);
            Assert.IsFalse(h.TryGetReturnTarget(out _));
        }

        [Test]
        public void Entered_RemembersOldCurrentAsReturnTarget()
        {
            var h = new SceneHistory();
            h.Entered("RowingPool");
            Assert.IsFalse(h.HasPrevious, "first scene: nothing to return to");
            h.Entered("LampRoom");
            Assert.AreEqual("LampRoom", h.Current);
            Assert.IsTrue(h.TryGetReturnTarget(out string target));
            Assert.AreEqual("RowingPool", target);
        }

        [Test]
        public void Returned_ClearsReturnTarget()
        {
            var h = new SceneHistory();
            h.Entered("RowingPool");
            h.Entered("LampRoom");
            h.Returned("RowingPool");
            Assert.AreEqual("RowingPool", h.Current);
            Assert.IsFalse(h.HasPrevious, "a return is not itself remembered (no ping-pong)");
        }

        [Test]
        public void ReloadingCurrent_KeepsReturnTarget()
        {
            var h = new SceneHistory();
            h.Entered("RowingPool");
            h.Entered("LampRoom");
            h.Entered("LampRoom");
            Assert.AreEqual("RowingPool", h.Previous);
        }

        [Test]
        public void Adopt_SetsCurrentWithoutReturnTarget()
        {
            var h = new SceneHistory();
            h.Entered("A");
            h.Entered("B");
            h.Adopt("LampRoom");
            Assert.AreEqual("LampRoom", h.Current);
            Assert.IsFalse(h.HasPrevious);
        }
    }
}
