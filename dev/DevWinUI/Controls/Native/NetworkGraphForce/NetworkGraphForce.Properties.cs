using System.Collections.Specialized;

namespace DevWinUI;

public sealed partial class NetworkGraphForce
{
    public event EventHandler<NetworkGraphNode>? NodeInvoked;

    public event EventHandler<NetworkGraphNode?>? NodeHovered;

    public event EventHandler<NetworkGraphNode?>? SelectedNodeChanged;

    public event EventHandler<NetworkGraphSelectionChangedEventArgs>? SelectionChanged;

    public NetworkGraphNode? SelectedNode
    {
        get { return (NetworkGraphNode?)GetValue(SelectedNodeProperty); }
        set { SetValue(SelectedNodeProperty, value); }
    }

    public static readonly DependencyProperty SelectedNodeProperty =
        DependencyProperty.Register(nameof(SelectedNode), typeof(NetworkGraphNode), typeof(NetworkGraphForce), new PropertyMetadata(null, OnSelectedNodeChanged));

    public NetworkGraphSelectionMode SelectionMode
    {
        get { return (NetworkGraphSelectionMode)GetValue(SelectionModeProperty); }
        set { SetValue(SelectionModeProperty, value); }
    }

    public static readonly DependencyProperty SelectionModeProperty =
        DependencyProperty.Register(nameof(SelectionMode), typeof(NetworkGraphSelectionMode), typeof(NetworkGraphForce), new PropertyMetadata(NetworkGraphSelectionMode.Single, OnSelectionModeChanged));

    public IReadOnlyList<NetworkGraphNode> SelectedNodes
    {
        get { return _selection; }
    }

    public Brush? SelectionBrush
    {
        get { return (Brush?)GetValue(SelectionBrushProperty); }
        set { SetValue(SelectionBrushProperty, value); }
    }

    public static readonly DependencyProperty SelectionBrushProperty =
        DependencyProperty.Register(nameof(SelectionBrush), typeof(Brush), typeof(NetworkGraphForce), new PropertyMetadata(null));

    public IEnumerable<NetworkGraphNode>? Nodes
    {
        get { return (IEnumerable<NetworkGraphNode>?)GetValue(NodesProperty); }
        set { SetValue(NodesProperty, value); }
    }

    public static readonly DependencyProperty NodesProperty =
        DependencyProperty.Register(nameof(Nodes), typeof(IEnumerable<NetworkGraphNode>), typeof(NetworkGraphForce), new PropertyMetadata(null, OnGraphChanged));

    public IEnumerable<NetworkGraphEdge>? Edges
    {
        get { return (IEnumerable<NetworkGraphEdge>?)GetValue(EdgesProperty); }
        set { SetValue(EdgesProperty, value); }
    }

    public static readonly DependencyProperty EdgesProperty =
        DependencyProperty.Register(nameof(Edges), typeof(IEnumerable<NetworkGraphEdge>), typeof(NetworkGraphForce), new PropertyMetadata(null, OnGraphChanged));

    public double LinkDistance
    {
        get { return (double)GetValue(LinkDistanceProperty); }
        set { SetValue(LinkDistanceProperty, value); }
    }

    public static readonly DependencyProperty LinkDistanceProperty =
        DependencyProperty.Register(nameof(LinkDistance), typeof(double), typeof(NetworkGraphForce), new PropertyMetadata(80.0, OnForceChanged));

    public double Repulsion
    {
        get { return (double)GetValue(RepulsionProperty); }
        set { SetValue(RepulsionProperty, value); }
    }

    public static readonly DependencyProperty RepulsionProperty =
        DependencyProperty.Register(nameof(Repulsion), typeof(double), typeof(NetworkGraphForce), new PropertyMetadata(4000.0, OnForceChanged));

    public double CenterGravity
    {
        get { return (double)GetValue(CenterGravityProperty); }
        set { SetValue(CenterGravityProperty, value); }
    }

    public static readonly DependencyProperty CenterGravityProperty =
        DependencyProperty.Register(nameof(CenterGravity), typeof(double), typeof(NetworkGraphForce), new PropertyMetadata(0.03, OnForceChanged));

    public double SpringStrength
    {
        get { return (double)GetValue(SpringStrengthProperty); }
        set { SetValue(SpringStrengthProperty, value); }
    }

    public static readonly DependencyProperty SpringStrengthProperty =
        DependencyProperty.Register(nameof(SpringStrength), typeof(double), typeof(NetworkGraphForce), new PropertyMetadata(0.08, OnForceChanged));

    public double Damping
    {
        get { return (double)GetValue(DampingProperty); }
        set { SetValue(DampingProperty, value); }
    }

    public static readonly DependencyProperty DampingProperty =
        DependencyProperty.Register(nameof(Damping), typeof(double), typeof(NetworkGraphForce), new PropertyMetadata(0.6, OnForceChanged));

    public double NodeRadius
    {
        get { return (double)GetValue(NodeRadiusProperty); }
        set { SetValue(NodeRadiusProperty, value); }
    }

    public static readonly DependencyProperty NodeRadiusProperty =
        DependencyProperty.Register(nameof(NodeRadius), typeof(double), typeof(NetworkGraphForce), new PropertyMetadata(8.0, OnVisualChanged));

    public bool ShowLabels
    {
        get { return (bool)GetValue(ShowLabelsProperty); }
        set { SetValue(ShowLabelsProperty, value); }
    }

    public static readonly DependencyProperty ShowLabelsProperty =
        DependencyProperty.Register(nameof(ShowLabels), typeof(bool), typeof(NetworkGraphForce), new PropertyMetadata(true, OnVisualChanged));

    public bool PinOnDrag
    {
        get { return (bool)GetValue(PinOnDragProperty); }
        set { SetValue(PinOnDragProperty, value); }
    }

    public static readonly DependencyProperty PinOnDragProperty =
        DependencyProperty.Register(nameof(PinOnDrag), typeof(bool), typeof(NetworkGraphForce), new PropertyMetadata(false));

    private static void OnGraphChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (NetworkGraphForce)d;

        if (e.OldValue is INotifyCollectionChanged oldSource)
        {
            oldSource.CollectionChanged -= control.OnSourceCollectionChanged;
        }

        if (control.IsLoaded && e.NewValue is INotifyCollectionChanged newSource)
        {
            newSource.CollectionChanged += control.OnSourceCollectionChanged;
        }

        control.QueueRebuild();
    }

    private static void OnForceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((NetworkGraphForce)d).Reheat(0.8);
    }

    private static void OnVisualChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (NetworkGraphForce)d;
        control.AssignRadii();
        control.BuildVisuals();

        if (!control._viewTouched)
        {
            control.ZoomToFit();
        }
    }

    private static void OnSelectedNodeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (NetworkGraphForce)d;
        var node = e.NewValue as NetworkGraphNode;

        if (!control._updatingSelection)
        {
            if (node == null)
            {
                control.ClearSelection();
            }
            else
            {
                control.SetSelection([node]);
            }

            if (!ReferenceEquals(control.SelectedNode, node))
            {
                return;
            }
        }

        control.SelectedNodeChanged?.Invoke(control, node);
    }

    private static void OnSelectionModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (NetworkGraphForce)d;
        control.SetSelection(control._selection);
    }
}
