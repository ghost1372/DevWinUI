using Microsoft.UI.Xaml.Automation;

namespace DevWinUI;

public sealed partial class MultiSelectComboBoxRow : Control
{
    private const string ExpanderButtonPartName = "PART_ExpanderButton";
    private const string CheckBoxPartName = "CheckBoxLayer";
    private const double IndentWidth = 28;

    private Button? _expanderButton;
    private CheckBox? _checkBox;
    private MultiSelectComboBoxOption? _attached;

    public MultiSelectComboBoxRow()
    {
        DefaultStyleKey = typeof(MultiSelectComboBoxRow);
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public MultiSelectComboBoxOption? Option
    {
        get { return (MultiSelectComboBoxOption?)GetValue(OptionProperty); }
        set { SetValue(OptionProperty, value); }
    }

    public static readonly DependencyProperty OptionProperty =
        DependencyProperty.Register(nameof(Option), typeof(MultiSelectComboBoxOption), typeof(MultiSelectComboBoxRow), new PropertyMetadata(null, OnOptionChanged));

    public string Label
    {
        get { return (string)GetValue(LabelProperty); }
        set { SetValue(LabelProperty, value); }
    }

    public static readonly DependencyProperty LabelProperty =
        DependencyProperty.Register(nameof(Label), typeof(string), typeof(MultiSelectComboBoxRow), new PropertyMetadata(string.Empty));

    public Thickness Indent
    {
        get { return (Thickness)GetValue(IndentProperty); }
        set { SetValue(IndentProperty, value); }
    }

    public static readonly DependencyProperty IndentProperty =
        DependencyProperty.Register(nameof(Indent), typeof(Thickness), typeof(MultiSelectComboBoxRow), new PropertyMetadata(new Thickness(0)));

    public string ExpanderName
    {
        get { return (string)GetValue(ExpanderNameProperty); }
        set { SetValue(ExpanderNameProperty, value); }
    }

    public static readonly DependencyProperty ExpanderNameProperty =
        DependencyProperty.Register(nameof(ExpanderName), typeof(string), typeof(MultiSelectComboBoxRow), new PropertyMetadata(string.Empty));

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _expanderButton?.Click -= OnExpanderClick;

        _expanderButton = GetTemplateChild(ExpanderButtonPartName) as Button;

        _expanderButton?.Click += OnExpanderClick;

        _checkBox = GetTemplateChild(CheckBoxPartName) as CheckBox;

        UpdateVisualStates();
    }

    private static void OnOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((MultiSelectComboBoxRow)d).Attach();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Attach();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded)
        {
            Detach();
        }
    }

    private void Attach()
    {
        Detach();

        if (!IsLoaded || Option is not { } option)
        {
            return;
        }

        option.Changed += Sync;
        _attached = option;
        Sync();
    }

    private void Detach()
    {
        _attached?.Changed -= Sync;

        _attached = null;
    }

    private void Sync()
    {
        if (Option is not { } option)
        {
            return;
        }

        Label = option.Label;
        Indent = new Thickness(option.Level * IndentWidth, 0, 0, 0);
        ExpanderName = option.ExpanderName;
        AutomationProperties.SetName(this, option.AccessibleName);
        UpdateVisualStates();
    }

    private void OnExpanderClick(object sender, RoutedEventArgs e)
    {
        if (Option is { } option)
        {
            option.SetExpanded(!option.IsExpanded);
        }
    }

    private void UpdateVisualStates()
    {
        var option = Option;

        // null means partly selected, so don't use ?? here
        _checkBox?.IsChecked = option is null ? false : option.CheckState;

        VisualStateManager.GoToState(this, option is { ShowCheckBox: true } ? "CheckBoxVisible" : "CheckBoxCollapsed", false);
        VisualStateManager.GoToState(this, option is { IsHighlighted: true } ? "HighlightVisible" : "HighlightCollapsed", false);
        VisualStateManager.GoToState(this, option is { CanExpand: true } ? "ExpanderVisible" : "ExpanderCollapsed", false);
        VisualStateManager.GoToState(this, option is { IsExpanded: false } ? "Collapsed" : "Expanded", false);
    }
}
