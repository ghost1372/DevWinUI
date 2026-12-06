using System.Globalization;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Input;
using Windows.ApplicationModel.DataTransfer;
using Windows.System;

namespace DevWinUI;

public partial class Chip : Control
{
    private static readonly Windows.UI.ViewManagement.UISettings SystemSettings = new();

    private const string TextBlockPartName = "PART_TextBlock";
    private const string RemoveButtonPartName = "PART_RemoveButton";
    private const string EditBoxPartName = "PART_EditBox";

    private TextBlock? _textBlock;
    private Button? _removeButton;
    private ChipGroup? _owner;
    private bool _isPressed;
    private bool _isPointerOver;
    private bool _isSyncingSelection;
    private bool _ownsTabStop;
    private bool _ownsCanDrag;
    private bool _ownsStretch;
    private Microsoft.UI.Xaml.Controls.TextBox? _editBox;

    public Chip()
    {
        DefaultStyleKey = typeof(Chip);
        IsEnabledChanged += OnIsEnabledChanged;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        DragStarting += OnDragStarting;
        DropCompleted += OnDropCompleted;
        ActualThemeChanged += (_, _) => UpdateVisualStates();
        RegisterPropertyChangedCallback(CornerRadiusProperty, (_, _) => UpdateCorners());
        RegisterPropertyChangedCallback(BorderThicknessProperty, (_, _) => UpdateCorners());
    }

    public event EventHandler<ChipEditCommittingEventArgs>? EditCommitting;

    public bool IsEditing { get; private set; }

    public event EventHandler? RemoveRequested;

    public event EventHandler? Click;

    internal bool IsOwnedBy(ChipGroup group) => ReferenceEquals(_owner, group);

    internal bool IsSelectable => _owner is not null && _owner.SelectionMode != ChipSelectionMode.None;

    internal bool IsInteractive => IsClickEnabled || Command is not null || IsSelectable;

    internal bool CanTakeGroupFocus => IsEnabled && Visibility == Visibility.Visible && (IsInteractive || CanRemove || CanEdit || _owner is { CanReorderChips: true });

    // A value set on the chip wins; otherwise the group's default applies.
    internal bool CanRemove => IsSetLocally(IsRemovableProperty) ? IsRemovable : IsRemovable || _owner is { DefaultIsRemovable: true };

    internal bool CanEdit => IsSetLocally(IsEditableProperty) ? IsEditable : IsEditable || _owner is { DefaultIsEditable: true };

    internal ChipKind EffectiveKind =>
        IsSetLocally(KindProperty) || Kind != ChipKind.Standard || _owner is null ? Kind : _owner.DefaultKind;

    public void BeginEdit()
    {
        if (IsEditing || !IsEnabled || !CanEdit || _editBox is null)
        {
            return;
        }

        IsEditing = true;
        _isPressed = false;
        SetGroupDrag(false);
        _editBox.Text = Text;
        UpdateVisualStates();

        // The box has only just become visible, so focus it once layout has caught up.
        DispatcherQueue.TryEnqueue(() =>
        {
            if (IsEditing)
            {
                _editBox.Focus(FocusState.Programmatic);
                _editBox.SelectAll();
            }
        });
    }

    public void CommitEdit()
    {
        if (!IsEditing || _editBox is null)
        {
            return;
        }

        var newText = _editBox.Text.Trim();
        if (newText.Length == 0 || newText == Text)
        {
            CancelEdit();
            return;
        }

        var owner = ChipGroup.FindOwner(this, out var container);
        var args = new ChipEditCommittingEventArgs(this, owner?.ItemFromContainer(container), Text, newText);
        var hadFocus = HasFocusWithin();

        // Leave edit mode first so the focus changes below cannot commit twice.
        EndEdit(hadFocus);

        EditCommitting?.Invoke(this, args);

        if (args.Cancel)
        {
            return;
        }

        if (owner is not null)
        {
            owner.CommitChipEdit(this, args);
        }
        else if (!args.Handled && !string.IsNullOrWhiteSpace(args.NewText))
        {
            Text = args.NewText;
        }
    }

    public void CancelEdit()
    {
        if (IsEditing)
        {
            EndEdit(HasFocusWithin());
        }
    }

    protected override void OnDoubleTapped(DoubleTappedRoutedEventArgs e)
    {
        base.OnDoubleTapped(e);

        if (!e.Handled && !IsEditing && CanEdit)
        {
            BeginEdit();
            e.Handled = true;
        }
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        if (_editBox is not null)
        {
            _editBox.PreviewKeyDown -= OnEditBoxPreviewKeyDown;
            _editBox.LostFocus -= OnEditBoxLostFocus;
        }

        _editBox = GetTemplateChild(EditBoxPartName) as Microsoft.UI.Xaml.Controls.TextBox;
        AttachVisualParts();
        AttachSelectionParts();

        if (_editBox is not null)
        {
            _editBox.PreviewKeyDown += OnEditBoxPreviewKeyDown;
            _editBox.LostFocus += OnEditBoxLostFocus;
        }

        _textBlock?.IsTextTrimmedChanged -= OnTextTrimmedChanged;
        _removeButton?.Click -= OnRemoveButtonClick;

        _textBlock = GetTemplateChild(TextBlockPartName) as TextBlock;
        _removeButton = GetTemplateChild(RemoveButtonPartName) as Button;

        _textBlock?.IsTextTrimmedChanged += OnTextTrimmedChanged;
        _removeButton?.Click += OnRemoveButtonClick;

        UpdateRemoveButtonName();
        UpdateTextToolTip();
        UpdateInteraction();
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new ChipAutomationPeer(this);

    protected override void OnKeyDown(KeyRoutedEventArgs e)
    {
        base.OnKeyDown(e);

        if (e.Handled || IsEditing)
        {
            return;
        }

        if (e.Key == VirtualKey.F2 && CanEdit)
        {
            BeginEdit();
            e.Handled = true;
        }
        else if ((e.Key is VirtualKey.Delete or VirtualKey.Back) && RequestRemove())
        {
            e.Handled = true;
        }
        else if ((e.Key is VirtualKey.Enter or VirtualKey.Space) && IsInteractive)
        {
            if (!e.KeyStatus.WasKeyDown)
            {
                Activate();
            }

            e.Handled = true;
        }
    }

    protected override void OnPointerEntered(PointerRoutedEventArgs e)
    {
        base.OnPointerEntered(e);
        _isPointerOver = true;
        UpdateVisualStates();
    }

    protected override void OnPointerExited(PointerRoutedEventArgs e)
    {
        base.OnPointerExited(e);
        _isPointerOver = false;

        // A draggable chip holds no capture, so leaving it ends the press.
        if (CanDrag)
        {
            _isPressed = false;
        }

        UpdateVisualStates();
    }

    // The remove button handles its own pointer events, so these never fire for it.
    protected override void OnPointerPressed(PointerRoutedEventArgs e)
    {
        base.OnPointerPressed(e);

        if (IsInteractive && IsEnabled && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            // Capturing or handling the press would stop a drag from starting.
            if (CanDrag)
            {
                _isPressed = true;
            }
            else
            {
                _isPressed = CapturePointer(e.Pointer);
                e.Handled = true;
            }

            UpdateVisualStates();
        }
    }

    protected override void OnPointerReleased(PointerRoutedEventArgs e)
    {
        base.OnPointerReleased(e);

        if (!_isPressed)
        {
            return;
        }

        var point = e.GetCurrentPoint(this).Position;
        var isInside = point.X >= 0 && point.Y >= 0 && point.X <= ActualWidth && point.Y <= ActualHeight;

        _isPressed = false;
        ReleasePointerCapture(e.Pointer);
        e.Handled = true;
        UpdateVisualStates();

        if (isInside)
        {
            _owner?.SetCurrentChip(this);
            Focus(FocusState.Pointer);
            Activate();
        }
    }

    protected override void OnPointerCanceled(PointerRoutedEventArgs e)
    {
        base.OnPointerCanceled(e);
        ResetPointerState();
    }

    protected override void OnPointerCaptureLost(PointerRoutedEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _isPressed = false;
        UpdateVisualStates();
    }

    protected override void OnGotFocus(RoutedEventArgs e)
    {
        base.OnGotFocus(e);
        _owner?.SetCurrentChip(this);
    }

    internal void Activate()
    {
        if (!IsEnabled || !IsInteractive)
        {
            return;
        }

        var group = _owner;
        var args = group is null ? null : ChipGroup.CreateClickArgs(this);

        if (args is not null)
        {
            group!.ToggleSelection(args.Item);
        }

        Click?.Invoke(this, EventArgs.Empty);

        if (args is not null)
        {
            group!.RaiseChipClick(args);
        }

        var command = Command;
        var parameter = CommandParameter;
        if (command is not null && command.CanExecute(parameter))
        {
            command.Execute(parameter);
        }
    }

    internal void SetOwner(ChipGroup? owner, object? item)
    {
        if (ReferenceEquals(_owner, owner))
        {
            return;
        }

        _owner = owner;

        // Honour IsSelected set in markup before the chip joined the group.
        if (owner is not null && IsSelectable && IsSelected && item is not null)
        {
            owner.Select(item);
        }

        UpdateInteraction();
    }

    internal void SyncSelection(bool isSelected)
    {
        _isSyncingSelection = true;
        IsSelected = isSelected;
        _isSyncingSelection = false;
    }

    internal void SetGroupTabStop(bool isTabStop)
    {
        _ownsTabStop = true;
        IsTabStop = isTabStop;
    }

    internal void UpdateInteraction()
    {
        if (_owner is null)
        {
            if (IsInteractive || CanEdit)
            {
                _ownsTabStop = true;
                IsTabStop = true;
            }
            else if (_ownsTabStop)
            {
                _ownsTabStop = false;
                IsTabStop = false;
            }
        }

        // Inside a group the chip is the tab stop; Delete and Backspace replace tabbing to the button.
        _removeButton?.IsTabStop = _owner is null;

        UpdateVisualStates();
    }

    internal void SetGroupStretch(bool isStretched)
    {
        if (isStretched)
        {
            _ownsStretch = true;
            HorizontalAlignment = HorizontalAlignment.Stretch;
        }
        else if (_ownsStretch)
        {
            _ownsStretch = false;
            ClearValue(HorizontalAlignmentProperty);
        }
    }

    internal void SetGroupDrag(bool canDrag)
    {
        if (canDrag)
        {
            _ownsCanDrag = true;
            CanDrag = true;
        }
        else if (_ownsCanDrag)
        {
            _ownsCanDrag = false;
            CanDrag = false;
        }
    }

    private bool IsSetLocally(DependencyProperty property) => ReadLocalValue(property) != DependencyProperty.UnsetValue;

    private bool HasFocusWithin()
    {
        if (XamlRoot is null)
        {
            return false;
        }

        var current = FocusManager.GetFocusedElement(XamlRoot) as DependencyObject;
        while (current is not null && !ReferenceEquals(current, this))
        {
            current = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetParent(current);
        }

        return current is not null;
    }

    private void EndEdit(bool restoreFocus)
    {
        IsEditing = false;
        UpdateVisualStates();

        if (restoreFocus)
        {
            IsTabStop = true;
            Focus(FocusState.Programmatic);
        }

        _owner?.QueueRefresh();
    }

    private void OnEditBoxPreviewKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Enter)
        {
            e.Handled = true;
            CommitEdit();
        }
        else if (e.Key == VirtualKey.Escape)
        {
            e.Handled = true;
            CancelEdit();
        }
    }

    private void OnEditBoxLostFocus(object sender, RoutedEventArgs e)
    {
        // The box's own copy and paste menus take focus without ending the edit.
        if (_editBox is { ContextFlyout.IsOpen: true } or { SelectionFlyout.IsOpen: true })
        {
            return;
        }

        CommitEdit();
    }

    private void OnDragStarting(UIElement sender, DragStartingEventArgs args)
    {
        _isPressed = false;
        UpdateVisualStates();

        if (!_ownsCanDrag)
        {
            return;
        }

        if (_owner is null || !_owner.BeginDrag(this))
        {
            args.Cancel = true;
            return;
        }

        args.Data.SetText(Text);
        args.Data.RequestedOperation = DataPackageOperation.Move;
    }

    private void OnDropCompleted(UIElement sender, DropCompletedEventArgs args)
    {
        ChipGroup.EndDrag();
    }

    private void ResetPointerState()
    {
        _isPressed = false;
        _isPointerOver = false;
        UpdateVisualStates();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        var owner = ChipGroup.FindOwner(this, out var container);
        if (owner is not null)
        {
            SetOwner(owner, owner.ItemFromContainer(container));
            owner.QueueRefresh();
        }
        else
        {
            SetGroupDrag(false);
            UpdateInteraction();
        }
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        // Unloaded can arrive after the element has already been re-added.
        if (IsLoaded)
        {
            return;
        }

        // Only drop state here. The window may be closing, when touching visuals can throw; Loaded repaints.
        var owner = _owner;
        _owner = null;
        _isPressed = false;
        _isPointerOver = false;
        IsEditing = false;
        owner?.QueueRefresh();
    }

    private static void OnInteractionPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var chip = (Chip)d;
        chip.UpdateInteraction();
        chip._owner?.QueueRefresh();
    }

    private static void OnIsSelectedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var chip = (Chip)d;
        var isSelected = (bool)e.NewValue;

        if (!chip._isSyncingSelection && chip._owner is not null && chip.IsSelectable && ChipGroup.CreateClickArgs(chip) is { Item: { } item })
        {
            if (isSelected)
            {
                chip._owner.Select(item);
            }
            else
            {
                chip._owner.Deselect(item);
            }
        }

        chip.UpdateVisualStates();
        (FrameworkElementAutomationPeer.FromElement(chip) as ChipAutomationPeer)?.RaiseSelectionChanged(isSelected);
    }

    private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var chip = (Chip)d;
        chip.UpdateRemoveButtonName();
        chip.UpdateTextToolTip();
    }

    private static void OnVisualPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var chip = (Chip)d;
        chip.UpdateVisualStates();
        chip._owner?.QueueRefresh();
    }

    private static void OnRemoveButtonAutomationNameFormatChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((Chip)d).UpdateRemoveButtonName();
    }

    private void OnIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (!IsEnabled)
        {
            _isPressed = false;
            CancelEdit();
        }

        UpdateVisualStates();
        _owner?.QueueRefresh();
    }

    private void OnTextTrimmedChanged(TextBlock sender, IsTextTrimmedChangedEventArgs args)
    {
        UpdateTextToolTip();
    }

    private void OnRemoveButtonClick(object sender, RoutedEventArgs e)
    {
        RequestRemove();
    }

    internal bool RequestRemove()
    {
        if (!CanRemove || !IsEnabled || IsEditing)
        {
            return false;
        }

        // Resolve the group first: a handler may remove this chip from the tree.
        var args = ChipGroup.CreateRemoveArgs(this, out var group);
        group?.PrepareFocusAfterRemoval(this);

        RemoveRequested?.Invoke(this, EventArgs.Empty);

        if (args is not null)
        {
            group?.RaiseChipRemoveRequested(args);
        }

        var command = RemoveCommand;
        var parameter = RemoveCommandParameter;
        if (command is not null && command.CanExecute(parameter))
        {
            command.Execute(parameter);
        }

        return true;
    }

    private void UpdateRemoveButtonName()
    {
        if (_removeButton is null)
        {
            return;
        }

        var format = RemoveButtonAutomationNameFormat;
        var name = string.IsNullOrEmpty(format) ? Text : string.Format(CultureInfo.CurrentCulture, format, Text);
        AutomationProperties.SetName(_removeButton, name);
    }

    private void UpdateTextToolTip()
    {
        if (_textBlock is not null)
        {
            ToolTipService.SetToolTip(_textBlock, _textBlock.IsTextTrimmed ? Text : null);
        }
    }

    private void UpdateVisualStates()
    {
        VisualStateManager.GoToState(this, IsEnabled ? "Normal" : "Disabled", false);
        VisualStateManager.GoToState(this, GetKindState(), false);
        UpdateSelectedIcon();
        var showCheck = IsSelected && ShowsSelectedIcon && !HasAvatar;
        UpdateIcon();
        UpdateAvatar();
        var animateCheck = (_owner?.AreAnimationsEnabled ?? true) && SystemSettings.AnimationsEnabled;
        VisualStateManager.GoToState(this, showCheck ? "CheckVisible" : "CheckCollapsed", animateCheck);
        UpdateExtraVisualStates(animateCheck);
        VisualStateManager.GoToState(this, GetPointerState(), false);
        VisualStateManager.GoToState(this, IsEditing ? "Editing" : "NotEditing", false);
        VisualStateManager.GoToState(this, (Icon is null && IconSource is null) || HasAvatar ? "IconCollapsed" : "IconVisible", false);
        VisualStateManager.GoToState(this, string.IsNullOrEmpty(Badge) ? "BadgeCollapsed" : "BadgeVisible", false);
        VisualStateManager.GoToState(this, CanRemove ? "RemoveVisible" : "RemoveCollapsed", false);
    }

    private string GetPointerState()
    {
        if (!IsInteractive || !IsEnabled)
        {
            return "PointerNormal";
        }

        return _isPressed ? "PointerPressed" : _isPointerOver ? "PointerHover" : "PointerNormal";
    }

    private string GetKindState()
    {
        // Selection shares this group so the two never set the same property at once.
        if (IsSelected)
        {
            return GetSelectedState();
        }

        // A tint brings its own colors, so filled kinds give way to the standard text color.
        if (HasTint && EffectiveKind is not (ChipKind.Outline or ChipKind.Dashed))
        {
            return "Standard";
        }

        if (EffectiveKind == ChipKind.Fade && FadeBrush is not null && !ContrastSettings.HighContrast)
        {
            return "FadeCustom";
        }

        return EffectiveKind switch
        {
            ChipKind.Accent => "Accent",
            ChipKind.Stacked => "Stacked",
            ChipKind.Solid => "Solid",
            ChipKind.Light => "Light",
            ChipKind.Fade => "Fade",
            ChipKind.Success => "Success",
            ChipKind.Warning => "Warning",
            ChipKind.Critical => "Critical",
            ChipKind.Info => "Info",
            ChipKind.Outline => "Outline",
            ChipKind.Dashed => "Dashed",
            _ => "Standard",
        };
    }

    private static Brush? ToFadeBrush(Brush? brush)
    {
        if (brush is not SolidColorBrush solid)
        {
            return brush;
        }

        var color = solid.Color;
        var clear = Windows.UI.Color.FromArgb(0, color.R, color.G, color.B);

        var fade = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0), Opacity = solid.Opacity };
        fade.GradientStops.Add(new GradientStop { Color = color, Offset = 0 });
        fade.GradientStops.Add(new GradientStop { Color = color, Offset = 0.4 });
        fade.GradientStops.Add(new GradientStop { Color = clear, Offset = 1 });
        return fade;
    }

    private static bool ShowIconSource(ContentPresenter? host, IconSource? source)
    {
        if (host is null)
        {
            return false;
        }

        if (ReferenceEquals(host.Tag, source))
        {
            return host.Content is not null;
        }

        host.Tag = source;
        host.Content = null;

        if (source is null)
        {
            return false;
        }

        try
        {
            host.Content = new IconSourceElement { IconSource = source };
            return true;
        }
        catch (ArgumentException)
        {
            // An unusable source must not take the app down; the default icon shows instead.
            return false;
        }
    }
}
