namespace DirectPixels.Abstractions.Pixels;

/// <summary>
///     Immutable integer rectangle in top-left pixel coordinates with exclusive <see cref="Right"/> and <see cref="Bottom"/> bounds.
/// </summary>
/// <param name="X">Left edge coordinate in pixels.</param>
/// <param name="Y">Top edge coordinate in pixels.</param>
/// <param name="Width">Horizontal extent in pixels.</param>
/// <param name="Height">Vertical extent in pixels.</param>
public readonly record struct PixelRect(int X, int Y, int Width, int Height)
{
    /// <summary>
    ///     Empty zero-sized rectangle at the origin.
    /// </summary>
    public static PixelRect Empty => default;

    /// <summary>
    ///     Exclusive right edge coordinate (<c>X + Width</c>).
    /// </summary>
    public int Right => X + Width;

    /// <summary>
    ///     Exclusive bottom edge coordinate (<c>Y + Height</c>).
    /// </summary>
    public int Bottom => Y + Height;

    /// <summary>
    ///     Indicates whether the rectangle covers zero pixels (<see cref="Width"/> or <see cref="Height"/> is non-positive).
    /// </summary>
    public bool IsEmpty => Width <= 0 || Height <= 0;

    /// <summary>
    ///     Returns the overlapping region between this rectangle and <paramref name="other"/>, or <see cref="Empty"/> when they do not overlap.
    /// </summary>
    /// <param name="other">Rectangle to intersect with.</param>
    /// <returns>The intersecting rectangle, or <see cref="Empty"/>.</returns>
    public PixelRect Intersect(PixelRect other)
    {
        if (IsEmpty || other.IsEmpty)
        {
            return Empty;
        }

        int x0 = Math.Max(X, other.X);
        int y0 = Math.Max(Y, other.Y);
        int x1 = Math.Min(Right, other.Right);
        int y1 = Math.Min(Bottom, other.Bottom);
        return x1 > x0 && y1 > y0 ? new PixelRect(x0, y0, x1 - x0, y1 - y0) : Empty;
    }

    /// <summary>
    ///     Returns the smallest bounding rectangle covering both this rectangle and <paramref name="other"/>.
    /// </summary>
    /// <param name="other">Rectangle to include in the bounding box.</param>
    /// <returns>The union bounding rectangle, ignoring either operand when empty.</returns>
    public PixelRect Union(PixelRect other)
    {
        if (IsEmpty)
        {
            return other;
        }

        if (other.IsEmpty)
        {
            return this;
        }

        int x0 = Math.Min(X, other.X);
        int y0 = Math.Min(Y, other.Y);
        int x1 = Math.Max(Right, other.Right);
        int y1 = Math.Max(Bottom, other.Bottom);
        return new PixelRect(x0, y0, x1 - x0, y1 - y0);
    }

    /// <summary>
    ///     Tests whether <paramref name="point"/> falls inside the half-open bounds <c>[X, Right) x [Y, Bottom)</c>.
    /// </summary>
    /// <param name="point">Coordinate to test.</param>
    /// <returns><see langword="true"/> if the point lies inside this rectangle; otherwise <see langword="false"/>.</returns>
    public bool Contains(PixelPoint point)
        => !IsEmpty
            && point.X >= X
            && point.X < Right
            && point.Y >= Y
            && point.Y < Bottom;
}
