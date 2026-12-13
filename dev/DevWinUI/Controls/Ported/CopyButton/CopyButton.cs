// Copyright (c) Microsoft Corporation and Contributors.
// Licensed under the MIT License.

namespace DevWinUI;
public sealed partial class CopyButton : Button
{
    public CopyButton()
    {
        this.DefaultStyleKey = typeof(CopyButton);
    }

    private void CopyButton_Click(object sender, RoutedEventArgs e)
    {
        if (GetTemplateChild("CopyToClipboardSuccessAnimation") is Storyboard _storyBoard)
        {
            _storyBoard.Begin();
        }
    }

    protected override void OnApplyTemplate()
    {
        Click -= CopyButton_Click;
        base.OnApplyTemplate();
        if (ToolTipService.GetToolTip(this) is null)
            ToolTipService.SetToolTip(this, Strings.CopyButton_ToolTip.GetLocalized());
        if (string.IsNullOrEmpty(Microsoft.UI.Xaml.Automation.AutomationProperties.GetName(this)))
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(this, Strings.CopyButton_ToolTip.GetLocalized());
        Click += CopyButton_Click;
    }
}

