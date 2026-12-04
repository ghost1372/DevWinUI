using Windows.System;

namespace DevWinUI;

public partial class HotkeyBoxChangedEventArgs(VirtualKey key, VirtualKeyModifiers modifiers, string hotkey) : EventArgs
{
    public VirtualKey Key { get; } = key;

    public VirtualKeyModifiers Modifiers { get; } = modifiers;

    public string Hotkey { get; } = hotkey;
}
