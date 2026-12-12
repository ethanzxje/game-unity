using NUnit.Framework;

namespace MyVrGame.Radio.Tests
{
    /// <summary>02-gameplay.md §9: scripted lines in order; an answer is played before older scripted lines.</summary>
    public sealed class RadioQueueTests
    {
        private static int Pop(RadioQueue q)
        {
            Assert.IsTrue(q.TryPop(out RadioItem item));
            return item.Entry;
        }

        [Test]
        public void PushBack_ThreeLines_PopInOrder()
        {
            var q = new RadioQueue(4);
            q.PushBack(new RadioItem(1, -1));
            q.PushBack(new RadioItem(2, -1));
            q.PushBack(new RadioItem(3, -1));
            Assert.AreEqual(1, Pop(q));
            Assert.AreEqual(2, Pop(q));
            Assert.AreEqual(3, Pop(q));
            Assert.IsFalse(q.TryPop(out _));
        }

        [Test]
        public void PushFront_AnswerAfterScriptedLines_PlaysFirst()
        {
            var q = new RadioQueue(4);
            q.PushBack(new RadioItem(1, -1));
            q.PushBack(new RadioItem(2, -1));
            q.PushFront(new RadioItem(9, -1));
            Assert.AreEqual(9, Pop(q));
            Assert.AreEqual(1, Pop(q));
        }

        [Test]
        public void PushFront_RepeatLeadInThenLastLine_LeadInFirstThenLine()
        {
            var q = new RadioQueue(4);
            q.PushBack(new RadioItem(1, -1));
            q.PushFront(new RadioItem(5, 1));
            q.PushFront(new RadioItem(7, 0));
            Assert.AreEqual(7, Pop(q));
            Assert.IsTrue(q.TryPop(out RadioItem replay));
            Assert.AreEqual(5, replay.Entry);
            Assert.AreEqual(1, replay.Variant);
            Assert.AreEqual(1, Pop(q));
        }

        [Test]
        public void PushBack_WhenFull_DropsOldest()
        {
            var q = new RadioQueue(2);
            q.PushBack(new RadioItem(1, -1));
            q.PushBack(new RadioItem(2, -1));
            q.PushBack(new RadioItem(3, -1));
            Assert.AreEqual(2, q.Count);
            Assert.AreEqual(2, Pop(q));
            Assert.AreEqual(3, Pop(q));
        }

        [Test]
        public void PushFront_WhenFull_DropsNewestKeepsAnswer()
        {
            var q = new RadioQueue(2);
            q.PushBack(new RadioItem(1, -1));
            q.PushBack(new RadioItem(2, -1));
            q.PushFront(new RadioItem(9, -1));
            Assert.AreEqual(2, q.Count);
            Assert.AreEqual(9, Pop(q));
            Assert.AreEqual(1, Pop(q));
        }

        [Test]
        public void Clear_WithLines_Empty()
        {
            var q = new RadioQueue(3);
            q.PushBack(new RadioItem(1, -1));
            q.Clear();
            Assert.AreEqual(0, q.Count);
            Assert.IsFalse(q.TryPop(out _));
        }
    }
}
