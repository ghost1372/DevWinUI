using Microsoft.UI.Xaml.Shapes;

namespace DevWinUI;

public partial class Chip
{
    private const string LayoutRootPartName = "LayoutRoot";
    private const string BackgroundPartName = "BackgroundLayer";
    private const string PointerPartName = "PointerLayer";

    private Grid? _layoutRoot;
    private Rectangle? _backgroundLayer;
    private Rectangle? _pointerLayer;

    internal ChipSize EffectiveSize =>
        IsSetLocally(SizeProperty) || Size != ChipSize.Medium || _owner is null ? Size : _owner.DefaultSize;

    internal ChipShape EffectiveShape =>
        IsSetLocally(ShapeProperty) || Shape != ChipShape.Auto || _owner is null ? Shape : _owner.DefaultShape;

    private bool HasAvatar => AvatarSource is not null || !string.IsNullOrEmpty(AvatarDisplayName);

    private void AttachVisualParts()
    {
        _layoutRoot?.SizeChanged -= OnLayoutRootSizeChanged;

        _layoutRoot = GetTemplateChild(LayoutRootPartName) as Grid;
        _backgroundLayer = GetTemplateChild(BackgroundPartName) as Rectangle;
        _pointerLayer = GetTemplateChild(PointerPartName) as Rectangle;
        AttachPaintParts();
        AttachIconParts();
        AttachSelectionStyleParts();

        _layoutRoot?.SizeChanged += OnLayoutRootSizeChanged;
    }

    private void UpdateExtraVisualStates(bool animate)
    {
        var status = EffectiveStatus;
        var hasStatus = status != ChipStatus.None;

        VisualStateManager.GoToState(this, hasStatus ? $"Status{status}" : "StatusNone", false);
        VisualStateManager.GoToState(this, hasStatus && IsStatusPulsing && IsEnabled && animate ? "PulseOn" : "PulseOff", false);
        VisualStateManager.GoToState(this, HasAvatar ? "AvatarVisible" : "AvatarCollapsed", false);

        // Size and avatar both affect the avatar, so the size state is applied last.
        VisualStateManager.GoToState(this, EffectiveSize switch
        {
            ChipSize.Small => "SizeSmall",
            ChipSize.Large => "SizeLarge",
            _ => "SizeMedium",
        }, false);

        UpdateCorners();
        UpdatePaint();
    }

    internal ChipStatus EffectiveStatus => Status != ChipStatus.Auto ? Status : EffectiveKind switch
    {
        ChipKind.Success => ChipStatus.Success,
        ChipKind.Warning => ChipStatus.Warning,
        ChipKind.Critical => ChipStatus.Critical,
        ChipKind.Info => ChipStatus.Info,
        _ => ChipStatus.Neutral,
    };

    // Done in code because kind and shape both influence the same corners.
    private void UpdateCorners()
    {
        var pill = new CornerRadius((_layoutRoot?.ActualHeight ?? 28) / 2);
        var radius = EffectiveShape switch
        {
            ChipShape.Pill => pill,
            ChipShape.Square => new CornerRadius(0),
            ChipShape.Rounded => CornerRadius,
            _ => EffectiveKind == ChipKind.Accent ? pill : CornerRadius,
        };

        // No CornerRadius on the layout root: that clips the children and leaves jagged edges.
        SetRadius(_backgroundLayer, radius);
        SetRadius(_pointerLayer, radius);
        UpdatePaintCorners(radius);

        _backgroundLayer?.StrokeThickness = GetOutlineThickness(GetKindState());
    }

    private static void SetRadius(Rectangle? shape, CornerRadius radius)
    {
        if (shape is not null)
        {
            shape.RadiusX = radius.TopLeft;
            shape.RadiusY = radius.TopLeft;
        }
    }

    private void OnLayoutRootSizeChanged(object sender, SizeChangedEventArgs e)
    {
        UpdateCorners();
    }
}
