using System.Globalization;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

namespace DevWinUI;

[TemplatePart(Name = BadgePartName, Type = typeof(InfoBadge))]
[TemplatePart(Name = WidthReservePartName, Type = typeof(TextBlock))]
[TemplateVisualState(GroupName = "CommonStates", Name = "Normal")]
[TemplateVisualState(GroupName = "CommonStates", Name = "PointerOver")]
[TemplateVisualState(GroupName = "CommonStates", Name = "Pressed")]
[TemplateVisualState(GroupName = "CommonStates", Name = "Disabled")]
[TemplateVisualState(GroupName = "CommonStates", Name = "Selected")]
[TemplateVisualState(GroupName = "CommonStates", Name = "SelectedPointerOver")]
[TemplateVisualState(GroupName = "CommonStates", Name = "SelectedPressed")]
[TemplateVisualState(GroupName = "CommonStates", Name = "SelectedDisabled")]
[TemplateVisualState(GroupName = "CommonStates", Name = "SelectedUnderline")]
[TemplateVisualState(GroupName = "CommonStates", Name = "SelectedPointerOverUnderline")]
[TemplateVisualState(GroupName = "CommonStates", Name = "SelectedPressedUnderline")]
[TemplateVisualState(GroupName = "CommonStates", Name = "SelectedDisabledUnderline")]
[TemplateVisualState(GroupName = "CommonStates", Name = "SelectedRaised")]
[TemplateVisualState(GroupName = "CommonStates", Name = "SelectedPointerOverRaised")]
[TemplateVisualState(GroupName = "CommonStates", Name = "SelectedPressedRaised")]
[TemplateVisualState(GroupName = "CommonStates", Name = "SelectedDisabledRaised")]
[TemplateVisualState(GroupName = "IconStates", Name = "NoIcon")]
[TemplateVisualState(GroupName = "IconStates", Name = "HasIcon")]
[TemplateVisualState(GroupName = "IconStates", Name = "HasSelectedIcon")]
[TemplateVisualState(GroupName = "ContentStates", Name = "HasContent")]
[TemplateVisualState(GroupName = "ContentStates", Name = "NoContent")]
[TemplateVisualState(GroupName = "BadgeStates", Name = "NoBadge")]
[TemplateVisualState(GroupName = "BadgeStates", Name = "HasBadge")]
[TemplateVisualState(GroupName = "BadgeStates", Name = "HasBadgeSelected")]
[TemplateVisualState(GroupName = "DensityStates", Name = "Standard")]
[TemplateVisualState(GroupName = "DensityStates", Name = "Compact")]
[TemplateVisualState(GroupName = "IconLayoutStates", Name = "IconLeft")]
[TemplateVisualState(GroupName = "IconLayoutStates", Name = "IconTop")]
[TemplateVisualState(GroupName = "IconSpacingStates", Name = "IconSpacingStandard")]
[TemplateVisualState(GroupName = "IconSpacingStates", Name = "IconSpacingStacked")]
[TemplateVisualState(GroupName = "IconSpacingStates", Name = "IconSpacingNone")]
[TemplateVisualState(GroupName = "LabelWeightStates", Name = "LabelRegular")]
[TemplateVisualState(GroupName = "LabelWeightStates", Name = "LabelSemibold")]
public partial class SegmentedToggleItem : ContentControl
{
    private const string BadgePartName = "PART_Badge";
    private const string WidthReservePartName = "PART_WidthReserve";

    private bool _isPointerOver;
    private bool _isPressed;
    private bool _isCompact;
    private SegmentedToggleKind _kind = SegmentedToggleKind.Fill;
    private bool _showSelectionIndicator = true;
    private SegmentedToggleIconPlacement _iconPlacement;
    private InfoBadge? _badge;
    private TextBlock? _widthReserve;

    public SegmentedToggleItem()
    {
        DefaultStyleKey = typeof(SegmentedToggleItem);
        IsEnabledChanged += OnIsEnabledChanged;
        SizeChanged += OnSizeChanged;
    }

    public bool IsSelected
    {
        get { return (bool)GetValue(IsSelectedProperty); }
        set { SetValue(IsSelectedProperty, value); }
    }

    public static readonly DependencyProperty IsSelectedProperty =
        DependencyProperty.Register(nameof(IsSelected), typeof(bool), typeof(SegmentedToggleItem), new PropertyMetadata(false, OnIsSelectedChanged));

    public IconSource? Icon
    {
        get { return (IconSource?)GetValue(IconProperty); }
        set { SetValue(IconProperty, value); }
    }

    public static readonly DependencyProperty IconProperty =
        DependencyProperty.Register(nameof(Icon), typeof(IconSource), typeof(SegmentedToggleItem), new PropertyMetadata(null, OnIconChanged));

    public IconSource? SelectedIcon
    {
        get { return (IconSource?)GetValue(SelectedIconProperty); }
        set { SetValue(SelectedIconProperty, value); }
    }

    public static readonly DependencyProperty SelectedIconProperty =
        DependencyProperty.Register(nameof(SelectedIcon), typeof(IconSource), typeof(SegmentedToggleItem), new PropertyMetadata(null, OnIconChanged));

    public object? Badge
    {
        get { return (object?)GetValue(BadgeProperty); }
        set { SetValue(BadgeProperty, value); }
    }

    public static readonly DependencyProperty BadgeProperty =
        DependencyProperty.Register(nameof(Badge), typeof(object), typeof(SegmentedToggleItem), new PropertyMetadata(null, OnBadgeChanged));

    private SegmentedToggle? Owner
    {
        get { return ItemsControl.ItemsControlFromItemContainer(this) as SegmentedToggle; }
    }

    private static void OnIsSelectedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var item = (SegmentedToggleItem)d;
        var oldValue = (bool)e.OldValue;
        var newValue = (bool)e.NewValue;

        item.UpdateVisualState(true);

        if (FrameworkElementAutomationPeer.FromElement(item) is SegmentedToggleItemAutomationPeer peer)
        {
            peer.RaiseIsSelectedChanged(oldValue, newValue);
        }

        item.Owner?.OnContainerIsSelectedChanged(item, newValue);
    }

    private static void OnIconChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SegmentedToggleItem)d).UpdateVisualState(false);
    }

    private static void OnBadgeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var item = (SegmentedToggleItem)d;
        item.UpdateBadge();
        item.UpdateVisualState(false);
    }

    internal bool TryGetBadge(out int value)
    {
        int? resolved = null;

        switch (Badge)
        {
            case int count:
                resolved = count;
                break;
            case bool flag:
                if (flag)
                {
                    resolved = -1;
                }
                break;
            case string text:
                if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
                {
                    resolved = parsed;
                }
                else if (bool.TryParse(text, out var parsedFlag) && parsedFlag)
                {
                    resolved = -1;
                }
                break;
        }

        if (resolved is null or 0)
        {
            value = -1;
            return false;
        }

        value = resolved.Value < 0 ? -1 : resolved.Value;
        return true;
    }

    internal void SetOwnerState(bool isCompact, SegmentedToggleKind kind, SegmentedToggleIconPlacement iconPlacement, bool showSelectionIndicator)
    {
        if (_isCompact == isCompact && _kind == kind && _iconPlacement == iconPlacement && _showSelectionIndicator == showSelectionIndicator)
        {
            return;
        }

        _isCompact = isCompact;
        _kind = kind;
        _iconPlacement = iconPlacement;
        _showSelectionIndicator = showSelectionIndicator;
        UpdateVisualState(false);
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _badge = GetTemplateChild(BadgePartName) as InfoBadge;
        _widthReserve = GetTemplateChild(WidthReservePartName) as TextBlock;

        UpdateBadge();
        UpdateWidthReserve();
        UpdateVisualState(false);
    }

    protected override void OnContentChanged(object oldContent, object newContent)
    {
        base.OnContentChanged(oldContent, newContent);
        UpdateWidthReserve();
        UpdateVisualState(false);
    }

    protected override void OnContentTemplateChanged(DataTemplate oldContentTemplate, DataTemplate newContentTemplate)
    {
        base.OnContentTemplateChanged(oldContentTemplate, newContentTemplate);
        UpdateWidthReserve();
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new SegmentedToggleItemAutomationPeer(this);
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
        _isPressed = false;
        UpdateVisualState(true);
    }

    protected override void OnPointerPressed(PointerRoutedEventArgs e)
    {
        base.OnPointerPressed(e);

        if (e.Pointer.PointerDeviceType != PointerDeviceType.Mouse || e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            _isPressed = true;
            UpdateVisualState(true);
        }
    }

    protected override void OnPointerReleased(PointerRoutedEventArgs e)
    {
        base.OnPointerReleased(e);
        _isPressed = false;
        UpdateVisualState(true);
    }

    protected override void OnPointerCanceled(PointerRoutedEventArgs e)
    {
        base.OnPointerCanceled(e);
        ResetPointerState();
    }

    protected override void OnPointerCaptureLost(PointerRoutedEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        ResetPointerState();
    }

    protected override void OnTapped(TappedRoutedEventArgs e)
    {
        base.OnTapped(e);

        if (Owner is SegmentedToggle owner)
        {
            owner.Focus(FocusState.Pointer);
            owner.SelectContainer(this);
            e.Handled = true;
        }
    }

    private void OnIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (!IsEnabled)
        {
            _isPointerOver = false;
            _isPressed = false;
        }

        UpdateVisualState(true);
    }

    private void OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        Owner?.OnContainerSizeChanged();
    }

    internal void ResetPointerState()
    {
        _isPointerOver = false;
        _isPressed = false;
        UpdateVisualState(true);
    }

    private void UpdateBadge()
    {
        if (_badge is not null && TryGetBadge(out var value))
        {
            _badge.Value = value;
        }
    }

    private void UpdateWidthReserve()
    {
        if (_widthReserve is null)
        {
            return;
        }

        var canReserve = ContentTemplate is null && ContentTemplateSelector is null && Content is not null and not UIElement;
        _widthReserve.Text = canReserve ? Content?.ToString() ?? string.Empty : string.Empty;
    }

    private void UpdateVisualState(bool useTransitions)
    {
        // Without the pill, on-accent text would be unreadable, so use the unselected visuals.
        var useSelectedColors = IsSelected && (_kind != SegmentedToggleKind.Fill || _showSelectionIndicator);

        string commonState;

        if (!IsEnabled)
        {
            commonState = useSelectedColors ? "SelectedDisabled" : "Disabled";
        }
        else if (_isPressed)
        {
            commonState = useSelectedColors ? "SelectedPressed" : "Pressed";
        }
        else if (_isPointerOver)
        {
            commonState = useSelectedColors ? "SelectedPointerOver" : "PointerOver";
        }
        else
        {
            commonState = useSelectedColors ? "Selected" : "Normal";
        }

        if (useSelectedColors)
        {
            commonState += _kind switch
            {
                SegmentedToggleKind.Underline => "Underline",
                SegmentedToggleKind.Standard => "Raised",
                _ => string.Empty
            };
        }

        string iconState;

        if (IsSelected && SelectedIcon is not null)
        {
            iconState = "HasSelectedIcon";
        }
        else if (Icon is not null)
        {
            iconState = "HasIcon";
        }
        else
        {
            iconState = "NoIcon";
        }

        string badgeState;

        if (!TryGetBadge(out _))
        {
            badgeState = "NoBadge";
        }
        else if (useSelectedColors && _kind == SegmentedToggleKind.Fill)
        {
            badgeState = "HasBadgeSelected";
        }
        else
        {
            badgeState = "HasBadge";
        }

        var hasContent = Content is not null && !(Content is string text && text.Length == 0);

        VisualStateManager.GoToState(this, commonState, useTransitions);
        VisualStateManager.GoToState(this, iconState, useTransitions);
        VisualStateManager.GoToState(this, badgeState, useTransitions);
        VisualStateManager.GoToState(this, hasContent ? "HasContent" : "NoContent", useTransitions);
        VisualStateManager.GoToState(this, _isCompact ? "Compact" : "Standard", useTransitions);

        var isStacked = _iconPlacement == SegmentedToggleIconPlacement.Top;
        var spacingState = !hasContent ? "IconSpacingNone" : isStacked ? "IconSpacingStacked" : "IconSpacingStandard";

        VisualStateManager.GoToState(this, isStacked ? "IconTop" : "IconLeft", useTransitions);
        VisualStateManager.GoToState(this, spacingState, useTransitions);
        VisualStateManager.GoToState(this, IsSelected ? "LabelSemibold" : "LabelRegular", useTransitions);
    }
}
