namespace DevWinUI;

public readonly partial record struct MinimapScrollViewerMinimapMarker(double Offset, double Length, Brush? Brush = null);

public readonly partial record struct MinimapScrollViewerMinimapLineMarker(int Line, int LineCount = 1, Brush? Brush = null);
