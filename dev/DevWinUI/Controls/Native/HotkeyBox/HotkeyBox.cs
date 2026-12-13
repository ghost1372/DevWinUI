using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Input;
using System.Text;
using Windows.System;
using Windows.UI.Core;
using DispatcherQueueTimer = Microsoft.UI.Dispatching.DispatcherQueueTimer;

namespace DevWinUI;

[TemplatePart(Name = ClearButtonName, Type = typeof(Button))]
[TemplatePart(Name = KeysHostName, Type = typeof(ItemsControl))]
public sealed partial class HotkeyBox : Control
{
    private const string ClearButtonName = "PART_ClearButton";
    private const string KeysHostName = "PART_Keys";
    private Button? _clearButton;
    private ItemsControl? _keysHost;
    private string? _keysSignature;
    private DispatcherQueueTimer? _invalidTimer;
    private (VirtualKey Key, VirtualKeyModifiers Modifiers) _raised;
    private bool _isPointerOver;
    private bool _isUpdating;
    private bool _isInvalid;
    private bool _changePending;
    private bool _chordDone;
    private static readonly HotkeyBoxTemplate DefaultHotkeyBoxTemplateResources = [];
    private static readonly DataTemplateSelector DefaultHotkeyBoxTemplateSelectorTemplate =
        (DataTemplateSelector)DefaultHotkeyBoxTemplateResources["HotkeyBoxKeyPartTemplateSelector"];
    
    public HotkeyBox()
    {
        DefaultStyleKey = typeof(HotkeyBox);
        IsEnabledChanged += OnIsEnabledChanged;
        Unloaded += OnUnloaded;
    }

    public DataTemplateSelector ItemsDataTemplateSelector
    {
        get { return (DataTemplateSelector)GetValue(ItemsDataTemplateSelectorProperty); }
        set { SetValue(ItemsDataTemplateSelectorProperty, value); }
    }

    public static readonly DependencyProperty ItemsDataTemplateSelectorProperty =
        DependencyProperty.Register(nameof(ItemsDataTemplateSelector), typeof(DataTemplateSelector), typeof(HotkeyBox), new PropertyMetadata(DefaultHotkeyBoxTemplateSelectorTemplate));

    public VirtualKey Key
    {
        get { return (VirtualKey)GetValue(KeyProperty); }
        set { SetValue(KeyProperty, value); }
    }

    public static readonly DependencyProperty KeyProperty =
        DependencyProperty.Register(nameof(Key), typeof(VirtualKey), typeof(HotkeyBox), new PropertyMetadata(VirtualKey.None, OnHotkeyPropertyChanged));

    public VirtualKeyModifiers Modifiers
    {
        get { return (VirtualKeyModifiers)GetValue(ModifiersProperty); }
        set { SetValue(ModifiersProperty, value); }
    }

    public static readonly DependencyProperty ModifiersProperty =
        DependencyProperty.Register(nameof(Modifiers), typeof(VirtualKeyModifiers), typeof(HotkeyBox), new PropertyMetadata(VirtualKeyModifiers.None, OnHotkeyPropertyChanged));

    public HotkeyBoxDisplayMode DisplayMode
    {
        get { return (HotkeyBoxDisplayMode)GetValue(DisplayModeProperty); }
        set { SetValue(DisplayModeProperty, value); }
    }

    public static readonly DependencyProperty DisplayModeProperty =
        DependencyProperty.Register(nameof(DisplayMode), typeof(HotkeyBoxDisplayMode), typeof(HotkeyBox), new PropertyMetadata(HotkeyBoxDisplayMode.Keycaps, OnDisplayModeChanged));

    public string PlaceholderText
    {
        get { return (string)GetValue(PlaceholderTextProperty); }
        set { SetValue(PlaceholderTextProperty, value); }
    }

    public static readonly DependencyProperty PlaceholderTextProperty =
        DependencyProperty.Register(nameof(PlaceholderText), typeof(string), typeof(HotkeyBox), new PropertyMetadata(Strings.HotkeyBox_PlaceholderText.GetLocalized()));

    public bool RequireModifier
    {
        get { return (bool)GetValue(RequireModifierProperty); }
        set { SetValue(RequireModifierProperty, value); }
    }

    public static readonly DependencyProperty RequireModifierProperty =
        DependencyProperty.Register(nameof(RequireModifier), typeof(bool), typeof(HotkeyBox), new PropertyMetadata(true));

    public bool IsRecording
    {
        get { return (bool)GetValue(IsRecordingProperty); }
        private set { SetValue(IsRecordingProperty, value); }
    }

    public static readonly DependencyProperty IsRecordingProperty =
        DependencyProperty.Register(nameof(IsRecording), typeof(bool), typeof(HotkeyBox), new PropertyMetadata(false));

    public string DisplayText
    {
        get { return (string)GetValue(DisplayTextProperty); }
        private set { SetValue(DisplayTextProperty, value); }
    }

    public static readonly DependencyProperty DisplayTextProperty =
        DependencyProperty.Register(nameof(DisplayText), typeof(string), typeof(HotkeyBox), new PropertyMetadata(string.Empty));

    public string Hotkey
    {
        get { return (string)GetValue(HotkeyProperty); }
        private set { SetValue(HotkeyProperty, value); }
    }

    public static readonly DependencyProperty HotkeyProperty =
        DependencyProperty.Register(nameof(Hotkey), typeof(string), typeof(HotkeyBox), new PropertyMetadata(string.Empty));

    public event TypedEventHandler<HotkeyBox, HotkeyBoxChangedEventArgs>? HotkeyChanged;

    public event TypedEventHandler<HotkeyBox, HotkeyBoxChangingEventArgs>? HotkeyChanging;

    public void ClearHotkey()
    {
        SetHotkey(VirtualKey.None, VirtualKeyModifiers.None);
    }

    /// <summary>Sets the shortcut without raising <see cref="HotkeyChanging"/>.</summary>
    public void SetHotkey(VirtualKey key, VirtualKeyModifiers modifiers)
    {
        if (key == Key && modifiers == Modifiers)
        {
            return;
        }

        _isUpdating = true;
        try
        {
            Key = key;
            Modifiers = modifiers;
        }
        finally
        {
            _isUpdating = false;
        }

        UpdateDisplay();
        RaiseHotkeyChanged();
    }

    /// <summary>Formats a shortcut as text, for example "Ctrl + Shift + K".</summary>
    public static string Format(VirtualKeyModifiers modifiers, VirtualKey key)
    {
        var parts = ModifierNames(modifiers);
        if (key != VirtualKey.None)
        {
            parts.Add(FormatKey(key));
        }

        return string.Join(" + ", parts);
    }

    /// <summary>Parses text produced by <see cref="Format"/>. Empty text yields no shortcut.</summary>
    public static bool TryParse(string? text, out VirtualKey key, out VirtualKeyModifiers modifiers)
    {
        key = VirtualKey.None;
        modifiers = VirtualKeyModifiers.None;

        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        foreach (var part in text.Split(" + "))
        {
            var token = part.Trim();
            var flag = token.ToLowerInvariant() switch
            {
                "ctrl" => VirtualKeyModifiers.Control,
                "alt" => VirtualKeyModifiers.Menu,
                "shift" => VirtualKeyModifiers.Shift,
                "win" => VirtualKeyModifiers.Windows,
                _ => VirtualKeyModifiers.None
            };

            if (flag != VirtualKeyModifiers.None)
            {
                if (key == VirtualKey.None)
                {
                    modifiers |= flag;
                    continue;
                }
            }
            else if (key == VirtualKey.None && KeyNames.TryGetValue(token, out var parsed))
            {
                key = parsed;
                continue;
            }

            key = VirtualKey.None;
            modifiers = VirtualKeyModifiers.None;
            return false;
        }

        return true;
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new HotkeyBoxAutomationPeer(this);
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _clearButton?.Click -= OnClearButtonClick;

        _clearButton = GetTemplateChild(ClearButtonName) as Button;
        _keysHost = GetTemplateChild(KeysHostName) as ItemsControl;
        _keysSignature = null;

        _clearButton?.Click += OnClearButtonClick;

        UpdateDisplay();
    }

    protected override void OnGotFocus(RoutedEventArgs e)
    {
        base.OnGotFocus(e);
        IsRecording = true;
        UpdateDisplay();
    }

    protected override void OnLostFocus(RoutedEventArgs e)
    {
        base.OnLostFocus(e);
        IsRecording = false;
        _chordDone = false;
        UpdateDisplay();
    }

    protected override void OnPointerEntered(PointerRoutedEventArgs e)
    {
        base.OnPointerEntered(e);
        _isPointerOver = true;
        UpdateVisualState(true);
    }

    protected override void OnPointerExited(PointerRoutedEventArgs e)
    {
        base.OnPointerExited(e);
        _isPointerOver = false;
        UpdateVisualState(true);
    }

    protected override void OnPointerPressed(PointerRoutedEventArgs e)
    {
        base.OnPointerPressed(e);
        Focus(FocusState.Pointer);
    }

    protected override void OnKeyDown(KeyRoutedEventArgs e)
    {
        var key = e.Key;
        var modifiers = GetCurrentModifiers();

        if (IsPassThrough(key, modifiers))
        {
            base.OnKeyDown(e);
            return;
        }

        e.Handled = true;

        if (IsModifierKey(key))
        {
            _chordDone = false;
            UpdateDisplay();
            return;
        }

        if (modifiers == VirtualKeyModifiers.None && (key == VirtualKey.Back || key == VirtualKey.Delete))
        {
            ClearHotkey();
            return;
        }

        if (RequireModifier && !IsFunctionKey(key) &&
            (modifiers & (VirtualKeyModifiers.Control | VirtualKeyModifiers.Menu | VirtualKeyModifiers.Windows)) == VirtualKeyModifiers.None)
        {
            FlashInvalid();
            return;
        }

        _chordDone = true;
        Commit(key, modifiers);

        if (Key != key || Modifiers != modifiers)
        {
            _chordDone = false;
        }

        UpdateDisplay();
    }

    protected override void OnKeyUp(KeyRoutedEventArgs e)
    {
        base.OnKeyUp(e);

        var modifiers = GetCurrentModifiers();

        if (!IsPassThrough(e.Key, modifiers))
        {
            e.Handled = true;
        }

        if (modifiers == VirtualKeyModifiers.None)
        {
            _chordDone = false;
        }

        if (IsModifierKey(e.Key))
        {
            UpdateDisplay();
        }
    }

    private static Dictionary<string, VirtualKey> KeyNames
    {
        get { return field ??= BuildKeyNames(); }
    }

    private static Dictionary<string, VirtualKey> BuildKeyNames()
    {
        var map = new Dictionary<string, VirtualKey>(StringComparer.OrdinalIgnoreCase);

        foreach (var key in Enum.GetValues<VirtualKey>())
        {
            if (key != VirtualKey.None)
            {
                map.TryAdd(FormatKey(key), key);
            }
        }

        return map;
    }

    private static void OnDisplayModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var box = (HotkeyBox)d;
        box._keysSignature = null;
        box.UpdateDisplay();
    }

    private static void OnHotkeyPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var box = (HotkeyBox)d;
        box.UpdateDisplay();

        if (!box._isUpdating)
        {
            box.QueueHotkeyChanged();
        }
    }

    private void OnIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (!IsEnabled)
        {
            _isPointerOver = false;
        }

        UpdateVisualState(true);
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _invalidTimer?.Stop();
        _isInvalid = false;
        _isPointerOver = false;
        UpdateVisualState(false);
    }

    private void OnClearButtonClick(object sender, RoutedEventArgs e)
    {
        ClearHotkey();
        Focus(FocusState.Programmatic);
    }

    private void Commit(VirtualKey key, VirtualKeyModifiers modifiers)
    {
        if (key == Key && modifiers == Modifiers)
        {
            return;
        }

        var args = new HotkeyBoxChangingEventArgs(key, modifiers, Format(modifiers, key));
        HotkeyChanging?.Invoke(this, args);

        if (args.Cancel)
        {
            FlashInvalid();
            return;
        }

        SetHotkey(key, modifiers);
    }

    private void QueueHotkeyChanged()
    {
        if (!IsLoaded)
        {
            RaiseHotkeyChanged();
            return;
        }

        if (_changePending)
        {
            return;
        }

        _changePending = true;

        if (!DispatcherQueue.TryEnqueue(() =>
        {
            _changePending = false;
            RaiseHotkeyChanged();
        }))
        {
            _changePending = false;
            RaiseHotkeyChanged();
        }
    }

    private void RaiseHotkeyChanged()
    {
        var current = (Key, Modifiers);
        if (current == _raised)
        {
            return;
        }

        var oldText = Format(_raised.Modifiers, _raised.Key);
        var text = Format(Modifiers, Key);
        _raised = current;

        if (!IsLoaded)
        {
            return;
        }

        if (AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged) &&
            FrameworkElementAutomationPeer.FromElement(this) is HotkeyBoxAutomationPeer peer)
        {
            peer.RaiseValueChanged(oldText, text);
        }

        HotkeyChanged?.Invoke(this, new HotkeyBoxChangedEventArgs(Key, Modifiers, text));
    }

    private void FlashInvalid()
    {
        _isInvalid = true;
        UpdateVisualState(true);

        if (_invalidTimer == null)
        {
            _invalidTimer = DispatcherQueue.CreateTimer();
            _invalidTimer.Interval = TimeSpan.FromMilliseconds(600);
            _invalidTimer.IsRepeating = false;
            _invalidTimer.Tick += (_, _) =>
            {
                _isInvalid = false;
                UpdateVisualState(true);
            };
        }

        _invalidTimer.Stop();
        _invalidTimer.Start();
    }

    private void UpdateDisplay()
    {
        var text = Format(Modifiers, Key);
        Hotkey = text;

        var held = IsRecording && !_chordDone ? GetCurrentModifiers() : VirtualKeyModifiers.None;
        DisplayText = held != VirtualKeyModifiers.None ? Format(held, VirtualKey.None) + " + …" : text;
        UpdateKeycaps(held);
        UpdateVisualState(true);
    }

    private void UpdateKeycaps(VirtualKeyModifiers held)
    {
        if (_keysHost == null || DisplayMode != HotkeyBoxDisplayMode.Keycaps)
        {
            return;
        }

        var parts = new List<HotkeyBoxKeyPart>(6);

        if (held != VirtualKeyModifiers.None)
        {
            foreach (var name in ModifierNames(held))
            {
                parts.Add(new HotkeyBoxKeyPart(name, HotkeyBoxKeyPartKind.Pressed));
            }

            parts.Add(new HotkeyBoxKeyPart("…", HotkeyBoxKeyPartKind.Ghost));
        }
        else
        {
            foreach (var name in ModifierNames(Modifiers))
            {
                parts.Add(new HotkeyBoxKeyPart(name, HotkeyBoxKeyPartKind.Normal));
            }

            if (Key != VirtualKey.None)
            {
                parts.Add(new HotkeyBoxKeyPart(KeyLabel(Key), HotkeyBoxKeyPartKind.Normal));
            }
        }

        var signature = new StringBuilder();
        for (var i = 0; i < parts.Count; i++)
        {
            parts[i].SeparatorVisibility = i < parts.Count - 1 ? Visibility.Visible : Visibility.Collapsed;
            signature.Append((int)parts[i].Kind).Append(':').Append(parts[i].Text).Append('|');
        }

        var value = signature.ToString();
        if (value == _keysSignature)
        {
            return;
        }

        _keysSignature = value;
        _keysHost.ItemsSource = parts;
    }

    private void UpdateVisualState(bool useTransitions)
    {
        var common = !IsEnabled ? "Disabled" : IsRecording ? "Focused" : _isPointerOver ? "PointerOver" : "Normal";

        VisualStateManager.GoToState(this, common, useTransitions);
        VisualStateManager.GoToState(this, string.IsNullOrEmpty(DisplayText) ? "Empty" : "HasValue", useTransitions);
        VisualStateManager.GoToState(this, _isInvalid ? "Invalid" : "Valid", useTransitions);
        VisualStateManager.GoToState(this, DisplayMode == HotkeyBoxDisplayMode.Keycaps ? "KeycapMode" : "TextMode", useTransitions);
    }

    private static List<string> ModifierNames(VirtualKeyModifiers modifiers)
    {
        var names = new List<string>(5);
        if (modifiers.HasFlag(VirtualKeyModifiers.Control)) names.Add("Ctrl");
        if (modifiers.HasFlag(VirtualKeyModifiers.Menu)) names.Add("Alt");
        if (modifiers.HasFlag(VirtualKeyModifiers.Shift)) names.Add("Shift");
        if (modifiers.HasFlag(VirtualKeyModifiers.Windows)) names.Add("Win");
        return names;
    }

    private static string KeyLabel(VirtualKey key)
    {
        return key switch
        {
            VirtualKey.Left => "←",
            VirtualKey.Up => "↑",
            VirtualKey.Right => "→",
            VirtualKey.Down => "↓",
            _ => FormatKey(key)
        };
    }

    private static bool IsPassThrough(VirtualKey key, VirtualKeyModifiers modifiers)
    {
        return (key == VirtualKey.Tab && (modifiers & ~VirtualKeyModifiers.Shift) == VirtualKeyModifiers.None)
            || (key == VirtualKey.Escape && modifiers == VirtualKeyModifiers.None);
    }

    private static bool IsDown(VirtualKey key)
    {
        return InputKeyboardSource.GetKeyStateForCurrentThread(key).HasFlag(CoreVirtualKeyStates.Down);
    }

    private static VirtualKeyModifiers GetCurrentModifiers()
    {
        var modifiers = VirtualKeyModifiers.None;
        if (IsDown(VirtualKey.Control)) modifiers |= VirtualKeyModifiers.Control;
        if (IsDown(VirtualKey.Menu)) modifiers |= VirtualKeyModifiers.Menu;
        if (IsDown(VirtualKey.Shift)) modifiers |= VirtualKeyModifiers.Shift;
        if (IsDown(VirtualKey.LeftWindows) || IsDown(VirtualKey.RightWindows)) modifiers |= VirtualKeyModifiers.Windows;
        return modifiers;
    }

    private static bool IsModifierKey(VirtualKey key)
    {
        return key is VirtualKey.Control or VirtualKey.LeftControl or VirtualKey.RightControl
            or VirtualKey.Shift or VirtualKey.LeftShift or VirtualKey.RightShift
            or VirtualKey.Menu or VirtualKey.LeftMenu or VirtualKey.RightMenu
            or VirtualKey.LeftWindows or VirtualKey.RightWindows;
    }

    private static bool IsFunctionKey(VirtualKey key)
    {
        return key >= VirtualKey.F1 && key <= VirtualKey.F24;
    }

    private static string FormatKey(VirtualKey key)
    {
        if (key >= VirtualKey.Number0 && key <= VirtualKey.Number9)
        {
            return (key - VirtualKey.Number0).ToString();
        }

        if (key >= VirtualKey.NumberPad0 && key <= VirtualKey.NumberPad9)
        {
            return "Num " + (key - VirtualKey.NumberPad0);
        }

        return (int)key switch
        {
            8 => "Backspace",
            12 => "Clear",
            13 => "Enter",
            19 => "Pause",
            20 => "Caps Lock",
            27 => "Esc",
            32 => "Space",
            33 => "Page Up",
            34 => "Page Down",
            44 => "Print Screen",
            45 => "Ins",
            46 => "Del",
            93 => "Apps",
            106 => "Num *",
            107 => "Num +",
            109 => "Num -",
            110 => "Num .",
            111 => "Num /",
            144 => "Num Lock",
            145 => "Scroll Lock",
            186 => ";",
            187 => "=",
            188 => ",",
            189 => "-",
            190 => ".",
            191 => "/",
            192 => "`",
            219 => "[",
            220 => "\\",
            221 => "]",
            222 => "'",
            _ => key.ToString()
        };
    }
}
