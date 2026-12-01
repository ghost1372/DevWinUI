using Microsoft.UI.Xaml.Shapes;

namespace DevWinUI;

public sealed partial class TypingIndicator
{
    private void Rebuild()
    {
        if (_dotsPanel is null)
        {
            return;
        }

        if (_storyboard is not null)
        {
            _storyboard.Completed -= OnStoryboardCompleted;
            _storyboard.Stop();
        }

        IsAnimating = false;
        _dotsPanel.Children.Clear();

        var cycle = Math.Max(CycleDuration.TotalSeconds, MinCycleSeconds);
        var count = Math.Clamp(DotCount, 1, MaxDotCount);

        Storyboard storyboard = new()
        {
            RepeatBehavior = RepeatCount > 0 ? new RepeatBehavior(RepeatCount) : RepeatBehavior.Forever,
        };

        for (var i = 0; i < count; i++)
        {
            var dot = CreateDot();
            dot.SetBinding(Shape.FillProperty, new Binding
            {
                Source = this,
                Path = new PropertyPath(nameof(DotBrush)),
            });

            CompositeTransform transform = new();
            dot.RenderTransform = transform;
            dot.RenderTransformOrigin = new Point(0.5, 0.5);
            _dotsPanel.Children.Add(dot);

            var begin = TimeSpan.FromMilliseconds(StaggerDelay.TotalMilliseconds * i);
            AddAnimations(storyboard, dot, transform, begin, cycle);
        }

        storyboard.Completed += OnStoryboardCompleted;
        _storyboard = storyboard;
        UpdateState();
    }

    private void AddAnimations(Storyboard storyboard, Shape dot, CompositeTransform transform, TimeSpan begin, double cycle)
    {
        TimeSpan At(double fraction) => TimeSpan.FromSeconds(cycle * fraction);

        void Add(DependencyObject target, string property, params DoubleKeyFrame[] frames)
        {
            DoubleAnimationUsingKeyFrames animation = new() { BeginTime = begin };
            foreach (var frame in frames)
            {
                animation.KeyFrames.Add(frame);
            }

            Storyboard.SetTarget(animation, target);
            Storyboard.SetTargetProperty(animation, property);
            storyboard.Children.Add(animation);
        }

        void AddOscillation(string property, double amplitude)
        {
            Add(
                transform,
                property,
                CreateFrame(TimeSpan.Zero, 0, null),
                CreateFrame(At(0.25), -amplitude, EasingMode.EaseInOut),
                CreateFrame(At(0.5), 0, EasingMode.EaseInOut),
                CreateFrame(At(0.75), amplitude, EasingMode.EaseInOut),
                CreateFrame(At(1), 0, EasingMode.EaseInOut));
        }

        switch (AnimationKind)
        {
            case TypingIndicatorAnimation.Fade:
                Add(
                    dot,
                    nameof(UIElement.Opacity),
                    CreateFrame(TimeSpan.Zero, 1, null),
                    CreateFrame(At(0.227), FadeLowOpacity, EasingMode.EaseOut),
                    CreateFrame(At(0.4545), 1, EasingMode.EaseIn),
                    CreateFrame(At(1), 1, null));
                break;

            case TypingIndicatorAnimation.Wave:
                AddOscillation(nameof(CompositeTransform.TranslateY), BounceHeight);
                break;

            case TypingIndicatorAnimation.Swing:
                AddOscillation(nameof(CompositeTransform.TranslateX), BounceHeight);
                break;

            case TypingIndicatorAnimation.Pulse:
                foreach (var property in new[] { nameof(CompositeTransform.ScaleX), nameof(CompositeTransform.ScaleY) })
                {
                    Add(
                        transform,
                        property,
                        CreateFrame(TimeSpan.Zero, 1, null),
                        CreateFrame(At(0.25), 1.6, EasingMode.EaseOut),
                        CreateFrame(At(0.55), 1, EasingMode.EaseIn),
                        CreateFrame(At(1), 1, null));
                }

                break;

            case TypingIndicatorAnimation.Blink:
                Add(
                    dot,
                    nameof(UIElement.Opacity),
                    new DiscreteDoubleKeyFrame { KeyTime = KeyTime.FromTimeSpan(TimeSpan.Zero), Value = 1 },
                    new DiscreteDoubleKeyFrame { KeyTime = KeyTime.FromTimeSpan(At(0.2)), Value = 0.1 },
                    new DiscreteDoubleKeyFrame { KeyTime = KeyTime.FromTimeSpan(At(0.5)), Value = 1 },
                    new DiscreteDoubleKeyFrame { KeyTime = KeyTime.FromTimeSpan(At(1)), Value = 1 });
                break;

            case TypingIndicatorAnimation.Spin:
                Add(
                    transform,
                    nameof(CompositeTransform.Rotation),
                    CreateFrame(TimeSpan.Zero, 0, null),
                    CreateFrame(At(0.6), 360, EasingMode.EaseInOut),
                    CreateFrame(At(1), 360, null));
                break;

            case TypingIndicatorAnimation.Flip:
                Add(
                    transform,
                    nameof(CompositeTransform.ScaleY),
                    CreateFrame(TimeSpan.Zero, 1, null),
                    CreateFrame(At(0.25), 0.05, EasingMode.EaseIn),
                    CreateFrame(At(0.5), 1, EasingMode.EaseOut),
                    CreateFrame(At(1), 1, null));
                break;

            default:
                Add(
                    transform,
                    nameof(CompositeTransform.TranslateY),
                    CreateFrame(TimeSpan.Zero, 0, null),
                    CreateFrame(At(0.227), -BounceHeight, EasingMode.EaseOut),
                    CreateFrame(At(0.4545), 0, EasingMode.EaseIn),
                    CreateFrame(At(1), 0, null));
                break;
        }
    }

    private Shape CreateDot()
    {
        var s = Math.Max(DotSize, 1);

        return DotShape switch
        {
            TypingDotShape.Square => new Rectangle { Width = s, Height = s },
            TypingDotShape.RoundedSquare => new Rectangle { Width = s, Height = s, RadiusX = s * 0.3, RadiusY = s * 0.3 },
            TypingDotShape.Diamond => CreatePolygon(s, new Point(s / 2, 0), new Point(s, s / 2), new Point(s / 2, s), new Point(0, s / 2)),
            TypingDotShape.Triangle => CreatePolygon(s, new Point(s / 2, 0), new Point(s, s), new Point(0, s)),
            TypingDotShape.Star => CreatePolygon(s, CreateStarPoints(s)),
            _ => new Ellipse { Width = s, Height = s },
        };
    }

    private static Polygon CreatePolygon(double size, params Point[] points)
    {
        Polygon polygon = new() { Width = size, Height = size, Points = [] };
        foreach (var point in points)
        {
            polygon.Points.Add(point);
        }

        return polygon;
    }

    private static Point[] CreateStarPoints(double size)
    {
        var outer = size / 2;
        var inner = outer * 0.45;
        var points = new Point[10];

        for (var i = 0; i < 10; i++)
        {
            var radius = i % 2 == 0 ? outer : inner;
            var angle = -Math.PI / 2 + i * Math.PI / 5;
            points[i] = new Point(outer + radius * Math.Cos(angle), outer + radius * Math.Sin(angle));
        }

        return points;
    }

    private static EasingDoubleKeyFrame CreateFrame(TimeSpan time, double value, EasingMode? mode)
    {
        EasingDoubleKeyFrame frame = new() { KeyTime = KeyTime.FromTimeSpan(time), Value = value };
        if (mode.HasValue)
        {
            frame.EasingFunction = new SineEase { EasingMode = mode.Value };
        }

        return frame;
    }
}
