using Microsoft.UI.Xaml.Shapes;

namespace DevWinUI;

internal sealed partial class SpoilerBlockEngineShapePart(DependencyPropertyChangedCallback onFillChanged)
{
    private Shape? _part;
    private long _token;

    public Brush? Fill
    {
        get { return _part?.Fill; }
    }

    public void Attach(Shape? part)
    {
        _part?.UnregisterPropertyChangedCallback(Shape.FillProperty, _token);
        _part = part;

        if (_part != null)
        {
            _token = _part.RegisterPropertyChangedCallback(Shape.FillProperty, onFillChanged);
        }
    }
}
