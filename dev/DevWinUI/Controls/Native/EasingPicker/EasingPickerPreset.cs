using System.Globalization;

namespace DevWinUI;

public sealed partial class EasingPickerPreset
{
    public const int SampleCount = 200;

    private const string LinearSnippet = "<!-- no EasingFunction -->";

    private readonly Func<EasingFunctionBase>? _factory;
    private EasingFunctionBase? _previewFunction;
    private (double Min, double Max)? _range;

    public EasingPickerPreset(string name, Func<EasingFunctionBase>? factory)
        : this(name, null, factory)
    {
    }

    public EasingPickerPreset(string name, string? xamlSnippet, Func<EasingFunctionBase>? factory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        Name = name;
        _factory = factory;

        if (xamlSnippet is not null)
        {
            XamlSnippet = xamlSnippet;
        }
    }

    public string Name { get; }

    public string XamlSnippet => field ??= BuildSnippet();

    public bool IsLinear => _factory is null;

    public static IReadOnlyList<EasingPickerPreset> All => field ??= Build();

    public static EasingPickerPreset Linear => All[0];

    public EasingFunctionBase? CreateFunction() => _factory?.Invoke();

    public double Evaluate(double t)
    {
        if (_factory is null)
        {
            return t;
        }

        _previewFunction ??= _factory();
        return _previewFunction.Ease(t);
    }

    public (double Min, double Max) GetRange()
    {
        if (_range is { } cached)
        {
            return cached;
        }

        double min = 0;
        double max = 1;

        for (var i = 0; i <= SampleCount; i++)
        {
            var value = Evaluate((double)i / SampleCount);
            if (double.IsFinite(value))
            {
                min = Math.Min(min, value);
                max = Math.Max(max, value);
            }
        }

        _range = (min, max);
        return (min, max);
    }

    public static EasingPickerPreset? FindByName(string name) => FindByName(All, name);

    public static EasingPickerPreset? FindByName(IEnumerable<EasingPickerPreset> source, string name)
    {
        ArgumentNullException.ThrowIfNull(source);

        if (string.IsNullOrEmpty(name))
        {
            return null;
        }

        foreach (var preset in source)
        {
            if (string.Equals(preset.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                return preset;
            }
        }

        return null;
    }

    public override string ToString() => Name;

    private string BuildSnippet()
    {
        if (_factory is null)
        {
            return LinearSnippet;
        }

        _previewFunction ??= _factory();
        var function = _previewFunction;
        var c = CultureInfo.InvariantCulture;

        var parameters = function switch
        {
            BackEase back => string.Create(c, $" Amplitude=\"{back.Amplitude}\""),
            ElasticEase elastic => string.Create(c, $" Oscillations=\"{elastic.Oscillations}\" Springiness=\"{elastic.Springiness}\""),
            BounceEase bounce => string.Create(c, $" Bounces=\"{bounce.Bounces}\" Bounciness=\"{bounce.Bounciness}\""),
            ExponentialEase exponential => string.Create(c, $" Exponent=\"{exponential.Exponent}\""),
            PowerEase power => string.Create(c, $" Power=\"{power.Power}\""),
            _ => string.Empty,
        };

        return $"<{function.GetType().Name} EasingMode=\"{function.EasingMode}\"{parameters} />";
    }

    private static List<EasingPickerPreset> Build()
    {
        var list = new List<EasingPickerPreset> { new("Linear", LinearSnippet, null) };

        var families = new (string Label, string TypeName, Func<EasingMode, EasingFunctionBase> Create)[]
        {
            ("Sine", nameof(SineEase), m => new SineEase { EasingMode = m }),
            ("Quad", nameof(QuadraticEase), m => new QuadraticEase { EasingMode = m }),
            ("Cubic", nameof(CubicEase), m => new CubicEase { EasingMode = m }),
            ("Quart", nameof(QuarticEase), m => new QuarticEase { EasingMode = m }),
            ("Quint", nameof(QuinticEase), m => new QuinticEase { EasingMode = m }),
            ("Expo", nameof(ExponentialEase), m => new ExponentialEase { EasingMode = m }),
            ("Circle", nameof(CircleEase), m => new CircleEase { EasingMode = m }),
            ("Back", nameof(BackEase), m => new BackEase { EasingMode = m }),
            ("Elastic", nameof(ElasticEase), m => new ElasticEase { EasingMode = m }),
            ("Bounce", nameof(BounceEase), m => new BounceEase { EasingMode = m }),
        };

        var modes = new[] { EasingMode.EaseIn, EasingMode.EaseOut, EasingMode.EaseInOut };

        foreach (var (label, typeName, create) in families)
        {
            foreach (var mode in modes)
            {
                list.Add(new EasingPickerPreset(
                    $"{label} · {mode}",
                    $"<{typeName} EasingMode=\"{mode}\" />",
                    () => create(mode)));
            }
        }

        return list;
    }
}
