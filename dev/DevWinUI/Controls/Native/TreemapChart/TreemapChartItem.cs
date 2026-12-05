using Microsoft.UI.Xaml.Markup;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using BindableAttribute = Microsoft.UI.Xaml.Data.BindableAttribute;

namespace DevWinUI;

[Bindable]
[ContentProperty(Name = nameof(Children))]
public partial class TreemapChartItem : INotifyPropertyChanged
{
    private string? _label;
    private double _value;
    private double? _colorValue;
    private object? _group;

    public TreemapChartItem()
    {
    }

    public TreemapChartItem(string? label, double value, object? group = null, double? colorValue = null)
    {
        _label = label;
        _value = value;
        _group = group;
        _colorValue = colorValue;
    }

    public TreemapChartItem(string? label, IEnumerable<TreemapChartItem> children)
    {
        _label = label;

        foreach (var child in children)
        {
            Children.Add(child);
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ObservableCollection<TreemapChartItem> Children { get; } = [];

    public bool HasChildren
    {
        get { return Children.Count > 0; }
    }

    public double TotalValue
    {
        get
        {
            if (Children.Count == 0)
            {
                return Sanitize(_value);
            }

            double total = 0;

            foreach (var child in Children)
            {
                total += child.TotalValue;
            }

            return total;
        }
    }

    public string? Label
    {
        get { return _label; }
        set { SetProperty(ref _label, value); }
    }

    public double Value
    {
        get { return _value; }
        set { SetProperty(ref _value, value); }
    }

    public double? ColorValue
    {
        get { return _colorValue; }
        set { SetProperty(ref _colorValue, value); }
    }

    public object? Group
    {
        get { return _group; }
        set { SetProperty(ref _group, value); }
    }

    public Brush? Fill
    {
        get;
        set { SetProperty(ref field, value); }
    }

    public IconSource? Icon
    {
        get;
        set { SetProperty(ref field, value); }
    }

    public object? Tag
    {
        get;
        set { SetProperty(ref field, value); }
    }

    private static double Sanitize(double value)
    {
        return value > 0 && double.IsFinite(value) ? value : 0;
    }

    private void SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return;
        }

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
