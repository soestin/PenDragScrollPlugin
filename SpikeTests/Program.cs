using System.Numerics;
using OpenTabletDriver.Plugin.Tablet;
using PenDragScroll.Filters;
using PenDragScroll.Native;
using PenDragScroll.Native.Linux;
using PenDragScroll.Native.Linux.Evdev;
using PenDragScroll.State;

static void Equal<T>(T expected, T actual, string name) where T : IEquatable<T>
{
    if (!actual.Equals(expected))
        throw new InvalidOperationException($"{name}: expected {expected}, got {actual}");
}

if (args.Contains("--emit"))
{
    using var wheel = new LinuxMouseWheel();
    Console.WriteLine("uinput ready");
    Console.ReadLine();
    wheel.ScrollVertically(30);
    wheel.ScrollVertically(30);
    wheel.ScrollVertically(30);
    wheel.ScrollVertically(30);
    wheel.Flush();
    Console.WriteLine("events emitted");
    Console.ReadLine();
    return;
}

Equal(new Vector2(4, -3), ScrollMotion.GetDelta(new Vector2(4, -3), new Vector2(100, 100), true), "relative delta");
Equal(Vector2.Zero, ScrollMotion.GetAnchoredPosition(new Vector2(100, 100), true), "relative anchor");
Equal(new Vector2(4, -3), ScrollMotion.GetDelta(new Vector2(104, 97), new Vector2(100, 100), false), "absolute delta");
Equal(new Vector2(100, 100), ScrollMotion.GetAnchoredPosition(new Vector2(100, 100), false), "absolute anchor");

var filterWheel = new RecordingMouseWheel();
using (var filter = new PenDragScrollFilter(filterWheel)
{
    RelativeInput = true,
    AnchorCursor = true,
    VerticalUnitsPerPixel = 3,
    HorizontalUnitsPerPixel = 0,
})
{
    ITabletReport? emittedReport = null;
    filter.Emit += report => emittedReport = (ITabletReport)report;
    DragScrollStateStore.SetActive(null, true);
    try
    {
        var firstReport = new TabletReport(new byte[64]) { Position = new Vector2(100, 100) };
        filter.Consume(firstReport);
        Equal(Vector2.Zero, emittedReport!.Position, "filter first relative anchor");
        Equal(0, filterWheel.VerticalAmounts.Count, "filter first report scroll suppression");

        var secondReport = new TabletReport(new byte[64]) { Position = new Vector2(4, -3) };
        filter.Consume(secondReport);
        Equal(Vector2.Zero, emittedReport!.Position, "filter subsequent relative anchor");
        Equal(1, filterWheel.VerticalAmounts.Count, "filter vertical write count");
        Equal(9, filterWheel.VerticalAmounts[0], "filter relative vertical amount");
        Equal(1, filterWheel.FlushCount, "filter flush count");
    }
    finally
    {
        DragScrollStateStore.SetActive(null, false);
    }
}

var detents = new WheelDetentAccumulator();
Equal(0, detents.AddVertical(30), "vertical partial 1");
Equal(0, detents.AddVertical(30), "vertical partial 2");
Equal(0, detents.AddVertical(30), "vertical partial 3");
Equal(1, detents.AddVertical(30), "vertical detent");
Equal(0, detents.AddVertical(30), "vertical forward remainder");
Equal(0, detents.AddVertical(-30), "vertical reverse cancels remainder");
Equal(-1, detents.AddVertical(-120), "vertical reverse detent");
Equal(1, detents.AddHorizontal(120), "horizontal detent");

var eventDevice = new RecordingEventDevice();
using (var wheel = new LinuxMouseWheel(eventDevice))
{
    wheel.ScrollVertically(30);
    wheel.ScrollVertically(30);
    wheel.ScrollVertically(30);
    wheel.ScrollVertically(30);
    wheel.Flush();
}

Equal(true, eventDevice.Enabled.Contains((EventType.EV_KEY, EventCode.BTN_LEFT)), "mouse button capability");
Equal(true, eventDevice.Enabled.Contains((EventType.EV_REL, EventCode.REL_X)), "relative x capability");
Equal(true, eventDevice.Enabled.Contains((EventType.EV_REL, EventCode.REL_Y)), "relative y capability");
Equal(4, eventDevice.Writes.Count(item => item == (EventType.EV_REL, EventCode.REL_WHEEL_HI_RES, 30)), "high-resolution writes");
Equal(1, eventDevice.Writes.Count(item => item == (EventType.EV_REL, EventCode.REL_WHEEL, 1)), "legacy detent write");
Equal(1, eventDevice.SyncCount, "sync count");

Console.WriteLine("24 spike assertions passed");

internal sealed class RecordingMouseWheel : IMouseWheel
{
    public List<int> VerticalAmounts { get; } = [];
    public int FlushCount { get; private set; }

    public void ScrollVertically(int amount) => VerticalAmounts.Add(amount);

    public void ScrollHorizontally(int amount)
    {
    }

    public void Flush() => FlushCount++;

    public void Dispose()
    {
    }
}

internal sealed class RecordingEventDevice : IEventDevice
{
    public List<(EventType Type, EventCode Code)> Enabled { get; } = [];
    public List<(EventType Type, EventCode Code, int Value)> Writes { get; } = [];
    public int SyncCount { get; private set; }

    public ERRNO Initialize() => ERRNO.NONE;

    public void EnableTypeCodes(EventType type, params EventCode[] codes)
    {
        foreach (var code in codes)
            Enabled.Add((type, code));
    }

    public int Write(EventType type, EventCode code, int value)
    {
        Writes.Add((type, code, value));
        return 0;
    }

    public bool Sync()
    {
        SyncCount++;
        return true;
    }

    public void Dispose()
    {
    }
}
