using Microsoft.UI.Xaml.Controls.Primitives;

namespace DevWinUI;

[TemplateVisualState(Name = TodayStateName, GroupName = TodayStatesGroupName)]
[TemplateVisualState(Name = NotTodayStateName, GroupName = TodayStatesGroupName)]
public partial class WeekStripItem : ToggleButton
{
    private const string TodayStatesGroupName = "TodayStates";
    private const string TodayStateName = "Today";
    private const string NotTodayStateName = "NotToday";

    public WeekStripItem()
    {
        DefaultStyleKey = typeof(WeekStripItem);
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        UpdateTodayState(false);
    }

    protected override void OnToggle()
    {
    }

    private static void OnIsTodayChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((WeekStripItem)d).UpdateTodayState(true);
    }

    private void UpdateTodayState(bool useTransitions)
    {
        VisualStateManager.GoToState(this, IsToday ? TodayStateName : NotTodayStateName, useTransitions);
    }
}
