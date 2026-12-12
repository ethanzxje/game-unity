namespace MyVrGame.Radio
{
    /// <summary>One queued radio line: an entry of the line table and the recorded variant (−1 = pick one when played).</summary>
    public readonly struct RadioItem
    {
        public readonly int Entry;
        public readonly int Variant;

        public RadioItem(int entry, int variant)
        {
            Entry = entry;
            Variant = variant;
        }
    }

    /// <summary>
    /// The father's line queue (02-gameplay.md §9): scripted lines go to the back; an answer to the player goes to the
    /// front, ahead of older scripted lines. Fixed capacity, no allocation after construction. When full, a push to the
    /// back drops the oldest line and a push to the front drops the newest.
    /// </summary>
    public sealed class RadioQueue
    {
        private readonly RadioItem[] items;
        private int head;
        private int count;

        public RadioQueue(int capacity)
        {
            items = new RadioItem[capacity < 1 ? 1 : capacity];
        }

        public int Count => count;
        public int Capacity => items.Length;

        public void PushBack(RadioItem item)
        {
            if (count == items.Length)
            {
                head = (head + 1) % items.Length;
                count--;
            }
            items[(head + count) % items.Length] = item;
            count++;
        }

        public void PushFront(RadioItem item)
        {
            if (count == items.Length)
            {
                count--;
            }
            head = (head - 1 + items.Length) % items.Length;
            items[head] = item;
            count++;
        }

        public bool TryPop(out RadioItem item)
        {
            if (count == 0)
            {
                item = default;
                return false;
            }
            item = items[head];
            head = (head + 1) % items.Length;
            count--;
            return true;
        }

        public void Clear()
        {
            head = 0;
            count = 0;
        }
    }
}
