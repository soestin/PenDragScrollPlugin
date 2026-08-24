namespace PenDragScroll.Native.Linux.Evdev;

internal interface IEventDevice : IDisposable
{
    ERRNO Initialize();
    void EnableTypeCodes(EventType type, params EventCode[] codes);
    int Write(EventType type, EventCode code, int value);
    bool Sync();
}
