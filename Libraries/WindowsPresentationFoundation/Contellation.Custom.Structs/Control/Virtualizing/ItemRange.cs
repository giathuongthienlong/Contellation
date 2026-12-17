namespace Contellation.Custom.Structs.Control
{
    public readonly struct ItemRange
    {
        public int StartIndex { get; }

        public int EndIndex { get; }

        public ItemRange(int startIndex, int endIndex) : this()
        {
            StartIndex = startIndex;
            EndIndex = endIndex;
        }

        public readonly bool Contains(int itemIndex) => itemIndex >= StartIndex && itemIndex <= EndIndex;
    }
}
