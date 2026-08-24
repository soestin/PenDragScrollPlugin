using System.Numerics;

namespace PenDragScroll.Filters;

internal static class ScrollMotion
{
    public static Vector2 GetDelta(Vector2 current, Vector2 previous, bool relativeInput)
        => relativeInput ? current : current - previous;

    public static Vector2 GetAnchoredPosition(Vector2 anchor, bool relativeInput)
        => relativeInput ? Vector2.Zero : anchor;
}
