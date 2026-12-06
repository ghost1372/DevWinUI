using Windows.System;

namespace DevWinUIGallery.Views;

public sealed partial class HotkeyBoxPage : Page
{
    private const string DefaultStatusText = "No changes yet";
    private const string DefaultValidationText = "Ctrl + C, Ctrl + V and Ctrl + X are reserved.";

    public HotkeyBoxPage()
    {
        InitializeComponent();

        PresetBox.Key = VirtualKey.K;
        PresetBox.Modifiers = VirtualKeyModifiers.Control | VirtualKeyModifiers.Shift;

        DisabledBox.Key = VirtualKey.S;
        DisabledBox.Modifiers = VirtualKeyModifiers.Control;
    }

    private void DefaultBox_HotkeyChanged(HotkeyBox sender, HotkeyBoxChangedEventArgs e)
    {
        var text = string.IsNullOrEmpty(e.Hotkey) ? "none" : e.Hotkey;
        StatusText.Text = $"Hotkey: {text}";
    }

    private void SetProgrammatically_Click(object sender, RoutedEventArgs e)
    {
        // SetHotkey raises HotkeyChanged but not HotkeyChanging.
        DefaultBox.SetHotkey(VirtualKey.P, VirtualKeyModifiers.Control | VirtualKeyModifiers.Menu);
    }

    private void Clear_Click(object sender, RoutedEventArgs e)
    {
        DefaultBox.ClearHotkey();
    }

    private void ValidationBox_HotkeyChanging(HotkeyBox sender, HotkeyBoxChangingEventArgs e)
    {
        var reserved = e.Modifiers == VirtualKeyModifiers.Control
            && e.Key is VirtualKey.C or VirtualKey.V or VirtualKey.X;

        if (reserved)
        {
            e.Cancel = true;
            ValidationText.Text = $"{e.Hotkey} is reserved, pick another shortcut.";
        }
    }

    private void ValidationBox_HotkeyChanged(HotkeyBox sender, HotkeyBoxChangedEventArgs e)
    {
        ValidationText.Text = string.IsNullOrEmpty(e.Hotkey)
            ? DefaultValidationText
            : $"Accepted: {e.Hotkey}";
    }

    private void ControlExample_ResetRequested(object? sender, EventArgs e)
    {
        DefaultBox.DisplayMode = HotkeyBoxDisplayMode.Keycaps;
        DefaultBox.PlaceholderText = "Press a shortcut";
        DefaultBox.IsEnabled = true;
        DefaultBox.RequireModifier = true;

        DefaultBox.ClearHotkey();
        StatusText.Text = DefaultStatusText;
    }
}
