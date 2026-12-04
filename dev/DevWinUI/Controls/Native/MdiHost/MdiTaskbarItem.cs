using Microsoft.UI.Xaml.Automation;

namespace DevWinUI;

[TemplateVisualState(GroupName = ActivationStatesGroup, Name = InactiveState)]
[TemplateVisualState(GroupName = ActivationStatesGroup, Name = ActiveState)]
[TemplateVisualState(GroupName = WindowStatesGroup, Name = RestoredState)]
[TemplateVisualState(GroupName = WindowStatesGroup, Name = MinimizedState)]
public partial class MdiTaskbarItem : Button
{
    private const string ActivationStatesGroup = "ActivationStates";
    private const string InactiveState = "Inactive";
    private const string ActiveState = "Active";
    private const string WindowStatesGroup = "WindowStates";
    private const string RestoredState = "Restored";
    private const string MinimizedState = "Minimized";

    public MdiTaskbarItem()
    {
        DefaultStyleKey = typeof(MdiTaskbarItem);
    }

    public string Title
    {
        get { return (string)GetValue(TitleProperty); }
        set { SetValue(TitleProperty, value); }
    }

    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(MdiTaskbarItem), new PropertyMetadata(string.Empty, OnTitleChanged));

    public bool IsActive
    {
        get { return (bool)GetValue(IsActiveProperty); }
        set { SetValue(IsActiveProperty, value); }
    }

    public static readonly DependencyProperty IsActiveProperty =
        DependencyProperty.Register(nameof(IsActive), typeof(bool), typeof(MdiTaskbarItem), new PropertyMetadata(false, OnStateChanged));

    public bool IsMinimized
    {
        get { return (bool)GetValue(IsMinimizedProperty); }
        set { SetValue(IsMinimizedProperty, value); }
    }

    public static readonly DependencyProperty IsMinimizedProperty =
        DependencyProperty.Register(nameof(IsMinimized), typeof(bool), typeof(MdiTaskbarItem), new PropertyMetadata(false, OnStateChanged));

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        UpdateVisualStates(false);
    }

    private static void OnTitleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var item = (MdiTaskbarItem)d;
        AutomationProperties.SetName(item, item.Title);
        ToolTipService.SetToolTip(item, string.IsNullOrEmpty(item.Title) ? null : item.Title);
    }

    private static void OnStateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((MdiTaskbarItem)d).UpdateVisualStates(true);
    }

    private void UpdateVisualStates(bool useTransitions)
    {
        VisualStateManager.GoToState(this, IsActive ? ActiveState : InactiveState, useTransitions);
        VisualStateManager.GoToState(this, IsMinimized ? MinimizedState : RestoredState, useTransitions);
    }
}
