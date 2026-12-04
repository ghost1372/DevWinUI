using Windows.System;

namespace DevWinUI;

public sealed partial class HotkeyBoxChangingEventArgs(VirtualKey key, VirtualKeyModifiers modifiers, string hotkey) : HotkeyBoxChangedEventArgs(key, modifiers, hotkey)
{
    public bool Cancel { get; set; }
}
