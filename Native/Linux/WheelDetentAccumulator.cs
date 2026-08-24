namespace PenDragScroll.Native.Linux;

internal sealed class WheelDetentAccumulator
{
    private const int UnitsPerDetent = 120;
    private int _verticalUnits;
    private int _horizontalUnits;

    public int AddVertical(int units) => Add(ref _verticalUnits, units);

    public int AddHorizontal(int units) => Add(ref _horizontalUnits, units);

    private static int Add(ref int accumulatedUnits, int units)
    {
        accumulatedUnits += units;
        int detents = accumulatedUnits / UnitsPerDetent;
        accumulatedUnits -= detents * UnitsPerDetent;
        return detents;
    }
}
