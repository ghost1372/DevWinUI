using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Controls;

namespace DevWinUI;

internal partial class ScreenRulerSurface : Grid
{
    private readonly InputCursor _crosshairCursor = InputSystemCursor.Create(InputSystemCursorShape.Cross);
    private readonly InputCursor _arrowCursor = InputSystemCursor.Create(InputSystemCursorShape.Arrow);

    public ScreenRulerSurface()
    {
        ProtectedCursor = _crosshairCursor;
    }

    public void SetCrosshair(bool isCrosshair)
    {
        ProtectedCursor = isCrosshair ? _crosshairCursor : _arrowCursor;
    }
}
