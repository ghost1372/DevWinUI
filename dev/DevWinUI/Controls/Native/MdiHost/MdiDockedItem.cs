using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace DevWinUI;

[TemplatePart(Name = TitleButtonPartName, Type = typeof(ButtonBase))]
[TemplatePart(Name = RestoreButtonPartName, Type = typeof(ButtonBase))]
[TemplatePart(Name = MaximizeButtonPartName, Type = typeof(ButtonBase))]
[TemplatePart(Name = CloseButtonPartName, Type = typeof(ButtonBase))]
public partial class MdiDockedItem : Control
{
    private const string TitleButtonPartName = "PART_TitleButton";
    private const string RestoreButtonPartName = "PART_RestoreButton";
    private const string MaximizeButtonPartName = "PART_MaximizeButton";
    private const string CloseButtonPartName = "PART_CloseButton";

    private ButtonBase? _titleButton;
    private ButtonBase? _restoreButton;
    private ButtonBase? _maximizeButton;
    private ButtonBase? _closeButton;

    public MdiDockedItem()
    {
        DefaultStyleKey = typeof(MdiDockedItem);
    }

    public string Title
    {
        get { return (string)GetValue(TitleProperty); }
        set { SetValue(TitleProperty, value); }
    }

    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(MdiDockedItem), new PropertyMetadata(string.Empty, OnTitleChanged));

    public event EventHandler? RestoreRequested;

    public event EventHandler? MaximizeRequested;

    public event EventHandler? CloseRequested;

    protected override void OnApplyTemplate()
    {
        _titleButton?.Click -= OnRestoreClick;

        _restoreButton?.Click -= OnRestoreClick;

        _maximizeButton?.Click -= OnMaximizeClick;

        _closeButton?.Click -= OnCloseClick;

        base.OnApplyTemplate();

        _titleButton = GetTemplateChild(TitleButtonPartName) as ButtonBase;
        _restoreButton = GetTemplateChild(RestoreButtonPartName) as ButtonBase;
        _maximizeButton = GetTemplateChild(MaximizeButtonPartName) as ButtonBase;
        _closeButton = GetTemplateChild(CloseButtonPartName) as ButtonBase;

        _titleButton?.Click += OnRestoreClick;

        _restoreButton?.Click += OnRestoreClick;

        _maximizeButton?.Click += OnMaximizeClick;

        _closeButton?.Click += OnCloseClick;
    }

    private static void OnTitleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var item = (MdiDockedItem)d;
        AutomationProperties.SetName(item, item.Title);
    }

    private void OnRestoreClick(object sender, RoutedEventArgs e) => RestoreRequested?.Invoke(this, EventArgs.Empty);

    private void OnMaximizeClick(object sender, RoutedEventArgs e) => MaximizeRequested?.Invoke(this, EventArgs.Empty);

    private void OnCloseClick(object sender, RoutedEventArgs e) => CloseRequested?.Invoke(this, EventArgs.Empty);
}
