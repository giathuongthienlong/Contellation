namespace Contellation.Genaral.Structs.QRCoder
{
    public readonly struct Point : IEquatable<Point>
    {
        public int X { get; }

        public int Y { get; }

        public Point(int x, int y)
        {
            X = x;
            Y = y;
        }

        public bool Equals(Point other) => X == other.X && Y == other.Y;

        public override bool Equals(object? obj) => obj is Point point && Equals(point);

        public override int GetHashCode()
#if NET5_0_OR_GREATER
            => HashCode.Combine(X, Y);
#else
            => X ^ (int)(((uint)Y << 16) | ((uint)Y >> 16));
#endif
    }
}
