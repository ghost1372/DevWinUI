// Copyright (c) Files Community
// Licensed under the MIT License.

using System.ComponentModel;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace DevWinUI;

public sealed partial class StatusCenterButton : Control
{
    public static readonly DependencyProperty NoItemsTextProperty =
        DependencyProperty.Register(nameof(NoItemsText), typeof(string), typeof(StatusCenterButton), new PropertyMetadata(Strings.StatusCenterButton_NoItemsText.GetLocalized(), OnNoItemsTextChanged));

    public static readonly DependencyProperty FlyoutPlacementProperty =
        DependencyProperty.Register(nameof(FlyoutPlacement), typeof(FlyoutPlacementMode), typeof(StatusCenterButton), new PropertyMetadata(FlyoutPlacementMode.BottomEdgeAlignedRight, OnFlyoutPlacementChanged));

    public static readonly DependencyProperty ShowProgressRingProperty =
        DependencyProperty.Register(nameof(ShowProgressRing), typeof(bool), typeof(StatusCenterButton), new PropertyMetadata(false));

    public static readonly DependencyProperty AverageOperationProgressValueProperty =
        DependencyProperty.Register(nameof(AverageOperationProgressValue), typeof(double), typeof(StatusCenterButton), new PropertyMetadata(0d));

    public static readonly DependencyProperty IsOperationProgressIndeterminateProperty =
        DependencyProperty.Register(nameof(IsOperationProgressIndeterminate), typeof(bool), typeof(StatusCenterButton), new PropertyMetadata(false));

    public static readonly DependencyProperty InfoBadgeValueProperty =
        DependencyProperty.Register(nameof(InfoBadgeValue), typeof(int), typeof(StatusCenterButton), new PropertyMetadata(-1));

    public static readonly DependencyProperty InfoBadgeStateProperty =
        DependencyProperty.Register(nameof(InfoBadgeState), typeof(int), typeof(StatusCenterButton), new PropertyMetadata(0));

    public static readonly DependencyProperty IconProperty =
        DependencyProperty.Register(nameof(Icon), typeof(UIElement), typeof(StatusCenterButton), new PropertyMetadata(null));

    public static readonly DependencyProperty ItemTemplateProperty =
        DependencyProperty.Register(nameof(ItemTemplate), typeof(DataTemplate), typeof(StatusCenterButton), new PropertyMetadata(null, OnItemTemplateChanged));

    public static readonly DependencyProperty ItemTemplateSelectorProperty =
        DependencyProperty.Register(nameof(ItemTemplateSelector), typeof(DataTemplateSelector), typeof(StatusCenterButton), new PropertyMetadata(null, OnItemTemplateSelectorChanged));

    private bool _isOpen;

    private Button? _showStatusCenterButton;
    private Flyout? _statusCenterFlyout;
    private StatusCenter? _statusCenter;

    private StatusCenterViewModel ViewModel { get; } = new();

    public string NoItemsText
    {
        get => (string)GetValue(NoItemsTextProperty);
        set => SetValue(NoItemsTextProperty, value);
    }

    public FlyoutPlacementMode FlyoutPlacement
    {
        get => (FlyoutPlacementMode)GetValue(FlyoutPlacementProperty);
        set => SetValue(FlyoutPlacementProperty, value);
    }

    public bool ShowProgressRing
    {
        get => (bool)GetValue(ShowProgressRingProperty);
        private set => SetValue(ShowProgressRingProperty, value);
    }

    public double AverageOperationProgressValue
    {
        get => (double)GetValue(AverageOperationProgressValueProperty);
        private set => SetValue(AverageOperationProgressValueProperty, value);
    }

    public bool IsOperationProgressIndeterminate
    {
        get => (bool)GetValue(IsOperationProgressIndeterminateProperty);
        private set => SetValue(IsOperationProgressIndeterminateProperty, value);
    }

    public int InfoBadgeValue
    {
        get => (int)GetValue(InfoBadgeValueProperty);
        private set => SetValue(InfoBadgeValueProperty, value);
    }

    public int InfoBadgeState
    {
        get => (int)GetValue(InfoBadgeStateProperty);
        private set => SetValue(InfoBadgeStateProperty, value);
    }

    public UIElement? Icon
    {
        get => (UIElement?)GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public DataTemplate? ItemTemplate
    {
        get => (DataTemplate?)GetValue(ItemTemplateProperty);
        set => SetValue(ItemTemplateProperty, value);
    }

    public DataTemplateSelector? ItemTemplateSelector
    {
        get => (DataTemplateSelector?)GetValue(ItemTemplateSelectorProperty);
        set => SetValue(ItemTemplateSelectorProperty, value);
    }

    public StatusCenterButton()
    {
        DefaultStyleKey = typeof(StatusCenterButton);

        ViewModel.PropertyChanged += OnViewModelPropertyChanged;
        Loaded += (_, _) => ViewModel.WindowHandle = WindowHelper.GetWindowHandle(this);

        ShowProgressRing = ViewModel.ShowProgressRing;
        AverageOperationProgressValue = ViewModel.AverageOperationProgressValue;
        IsOperationProgressIndeterminate = ViewModel.IsOperationProgressIndeterminate;
        InfoBadgeValue = ViewModel.InfoBadgeValue;
        InfoBadgeState = ViewModel.InfoBadgeState;
    }

    public SizeUnitTypes SizeUnitFormat
    {
        get => ViewModel.SizeUnitFormat;
        set => ViewModel.SizeUnitFormat = value;
    }

    public StatusCenterItem AddCard(
        ReturnResult status,
        string header,
        string subHeader,
        string message,
        StatusCenterItemIconKind iconKind = StatusCenterItemIconKind.None,
        bool canProvideProgress = true,
        long itemsCount = 0,
        long totalSize = 0,
        Func<StatusCenterItem, StatusCenterItemProgressModel, (string Header, string SubHeader, string Message)>? update = null,
        IconSource? iconSource = null)
        => ViewModel.AddCard(status, header, subHeader, message, iconKind, canProvideProgress, itemsCount, totalSize, update, iconSource);

    public bool RemoveItem(StatusCenterItem item)
        => ViewModel.RemoveItem(item);

    public void RemoveAllCompletedItems()
        => ViewModel.RemoveAllCompletedItems();

    public static void UpdateCardStrings(StatusCenterItem card, StatusCenterItemProgressModel? progressValue = null)
        => card.UpdateCardStrings(progressValue);

    public void Open()
    {
        if (_statusCenterFlyout is null || _showStatusCenterButton is null)
            return;

        if (_isOpen)
            _statusCenterFlyout.Hide();
        else
            _statusCenterFlyout.ShowAt(_showStatusCenterButton);
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _showStatusCenterButton = GetTemplateChild("ShowStatusCenterButton") as Button;
        _statusCenterFlyout = _showStatusCenterButton?.Flyout as Flyout;

        if (_statusCenterFlyout is null)
            return;

        ApplyFlyoutPlacement();
        _statusCenterFlyout.Opening += StatusCenterFlyout_Opening;
        _statusCenterFlyout.Opened += StatusCenterFlyout_Opened;
        _statusCenterFlyout.Closed += StatusCenterFlyout_Closed;

        _statusCenter = _statusCenterFlyout.Content as StatusCenter;

        if (_statusCenter is not null)
        {
            _statusCenter.ViewModel = ViewModel;
            _statusCenter.NoItemsText = NoItemsText;
            _statusCenter.ItemTemplate = ItemTemplate;
            _statusCenter.ItemTemplateSelector = ItemTemplateSelector;
        }
    }

    private static void OnFlyoutPlacementChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is StatusCenterButton button)
            button.ApplyFlyoutPlacement();
    }

    // FlyoutPlacementMode.Auto must never be set on the real Flyout (ShowAt throws "The parameter is incorrect"
    // when ShouldConstrainToRootBounds is false), so Auto is resolved to a concrete placement instead.
    private void ApplyFlyoutPlacement()
    {
        if (_statusCenterFlyout is null)
            return;

        _statusCenterFlyout.Placement = FlyoutPlacement == FlyoutPlacementMode.Auto
            ? ResolveAutoPlacement()
            : FlyoutPlacement;
    }

    private FlyoutPlacementMode ResolveAutoPlacement()
    {
        if (XamlRoot is null || _showStatusCenterButton is null)
            return FlyoutPlacementMode.BottomEdgeAlignedRight;

        var origin = _showStatusCenterButton.TransformToVisual(null).TransformPoint(new Point(0, 0));
        var buttonRight = origin.X + _showStatusCenterButton.ActualWidth;

        var flyoutWidth = _statusCenter?.Width is double w && !double.IsNaN(w) ? w : 400d;
        var needed = (_statusCenter?.MaxHeight is double h && !double.IsInfinity(h) ? h : 500d) + 24;

        var below = XamlRoot.Size.Height - (origin.Y + _showStatusCenterButton.ActualHeight);
        var above = origin.Y;
        var useBottom = below >= needed || below >= above;

        // Right-aligned grows to the left of the button's right edge; use left-aligned if there is no room.
        var alignRight = buttonRight >= flyoutWidth;

        return (useBottom, alignRight) switch
        {
            (true, true) => FlyoutPlacementMode.BottomEdgeAlignedRight,
            (true, false) => FlyoutPlacementMode.BottomEdgeAlignedLeft,
            (false, true) => FlyoutPlacementMode.TopEdgeAlignedRight,
            (false, false) => FlyoutPlacementMode.TopEdgeAlignedLeft,
        };
    }

    private void StatusCenterFlyout_Opening(object? sender, object e)
    {
        if (FlyoutPlacement == FlyoutPlacementMode.Auto)
            ApplyFlyoutPlacement();
    }

    private static void OnNoItemsTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is StatusCenterButton button && button._statusCenter is not null)
            button._statusCenter.NoItemsText = (string)e.NewValue;
    }

    private static void OnItemTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is StatusCenterButton button && button._statusCenter is not null)
            button._statusCenter.ItemTemplate = button.ItemTemplate;
    }

    private static void OnItemTemplateSelectorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is StatusCenterButton button && button._statusCenter is not null)
            button._statusCenter.ItemTemplateSelector = button.ItemTemplateSelector;
    }

    private void StatusCenterFlyout_Opened(object? sender, object e)
    {
        _isOpen = true;
        ViewModel.OnStatusCenterFlyoutOpened();
    }

    private void StatusCenterFlyout_Closed(object? sender, object e)
        => _isOpen = false;

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(StatusCenterViewModel.ShowProgressRing):
                ShowProgressRing = ViewModel.ShowProgressRing;
                break;
            case nameof(StatusCenterViewModel.AverageOperationProgressValue):
                AverageOperationProgressValue = ViewModel.AverageOperationProgressValue;
                break;
            case nameof(StatusCenterViewModel.IsOperationProgressIndeterminate):
                IsOperationProgressIndeterminate = ViewModel.IsOperationProgressIndeterminate;
                break;
            case nameof(StatusCenterViewModel.InfoBadgeValue):
                InfoBadgeValue = ViewModel.InfoBadgeValue;
                break;
            case nameof(StatusCenterViewModel.InfoBadgeState):
                InfoBadgeState = ViewModel.InfoBadgeState;
                break;
        }
    }
}
