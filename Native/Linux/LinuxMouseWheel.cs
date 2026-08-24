using PenDragScroll.Native.Linux.Evdev;

namespace PenDragScroll.Native.Linux;

internal sealed class LinuxMouseWheel : IMouseWheel
{
    private readonly IEventDevice _device;
    private readonly WheelDetentAccumulator _detents = new();
    private bool _dirty;

    public LinuxMouseWheel() : this(new EvdevDevice("OpenTabletDriver Pen Drag Scroll"))
    {
    }

    internal LinuxMouseWheel(IEventDevice device)
    {
        _device = device;
        _device.EnableTypeCodes(EventType.EV_KEY, EventCode.BTN_LEFT);
        _device.EnableTypeCodes(
            EventType.EV_REL,
            EventCode.REL_X,
            EventCode.REL_Y,
            EventCode.REL_WHEEL,
            EventCode.REL_WHEEL_HI_RES,
            EventCode.REL_HWHEEL,
            EventCode.REL_HWHEEL_HI_RES);

        _device.Initialize();
    }

    public void ScrollVertically(int amount)
    {
        _dirty = true;
        _device.Write(EventType.EV_REL, EventCode.REL_WHEEL_HI_RES, amount);
        int detents = _detents.AddVertical(amount);
        if (detents != 0)
            _device.Write(EventType.EV_REL, EventCode.REL_WHEEL, detents);
    }

    public void ScrollHorizontally(int amount)
    {
        _dirty = true;
        _device.Write(EventType.EV_REL, EventCode.REL_HWHEEL_HI_RES, amount);
        int detents = _detents.AddHorizontal(amount);
        if (detents != 0)
            _device.Write(EventType.EV_REL, EventCode.REL_HWHEEL, detents);
    }

    public void Flush()
    {
        if (_dirty)
        {
            _device.Sync();
            _dirty = false;
        }
    }

    public void Dispose() => _device.Dispose();
}
