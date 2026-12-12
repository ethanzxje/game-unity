using MyVrGame.Puzzle;
using NUnit.Framework;

namespace MyVrGame.Radio.Tests
{
    /// <summary>The radio cannot reference the puzzle module: the shared hint-context id must match by value.</summary>
    public sealed class RadioIdsTests
    {
        [Test]
        public void KeepsakeFindContext_SameAsPuzzleLineIds_Equal()
        {
            Assert.AreEqual(PuzzleLineIds.FindContext, RadioIds.KeepsakeFindContext);
        }
    }
}
