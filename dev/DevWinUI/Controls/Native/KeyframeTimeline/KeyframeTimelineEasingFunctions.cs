namespace DevWinUI;

internal static partial class KeyframeTimelineEasingFunctions
{
    private const double Tolerance = 1e-6;

    public static double Ease(KeyframeTimelineKeyframe keyframe, double progress)
    {
        progress = Math.Clamp(progress, 0, 1);

        switch (keyframe.Easing)
        {
            case KeyframeTimelineEasing.Hold:
                return 0;
            case KeyframeTimelineEasing.EaseIn:
                return progress * progress * progress;
            case KeyframeTimelineEasing.EaseOut:
                var inverse = 1 - progress;
                return 1 - inverse * inverse * inverse;
            case KeyframeTimelineEasing.EaseInOut:
                return progress < 0.5
                    ? 4 * progress * progress * progress
                    : 1 - Math.Pow(-2 * progress + 2, 3) / 2;
            case KeyframeTimelineEasing.CubicBezier:
                return CubicBezier(keyframe.ControlPoint1, keyframe.ControlPoint2, progress);
            default:
                return progress;
        }
    }

    private static double CubicBezier(Point p1, Point p2, double x)
    {
        if (x <= 0)
        {
            return 0;
        }

        if (x >= 1)
        {
            return 1;
        }

        var t = x;

        for (var i = 0; i < 8; i++)
        {
            var error = Sample(p1.X, p2.X, t) - x;
            if (Math.Abs(error) < Tolerance)
            {
                return Sample(p1.Y, p2.Y, t);
            }

            var slope = Slope(p1.X, p2.X, t);
            if (Math.Abs(slope) < Tolerance)
            {
                break;
            }

            t = Math.Clamp(t - error / slope, 0, 1);
        }

        var low = 0.0;
        var high = 1.0;
        t = x;

        for (var i = 0; i < 32; i++)
        {
            var sample = Sample(p1.X, p2.X, t);
            if (Math.Abs(sample - x) < Tolerance)
            {
                break;
            }

            if (sample < x)
            {
                low = t;
            }
            else
            {
                high = t;
            }

            t = (low + high) / 2;
        }

        return Sample(p1.Y, p2.Y, t);
    }

    private static double Sample(double a, double b, double t)
    {
        var u = 1 - t;
        return 3 * u * u * t * a + 3 * u * t * t * b + t * t * t;
    }

    private static double Slope(double a, double b, double t)
    {
        var u = 1 - t;
        return 3 * u * u * a + 6 * u * t * (b - a) + 3 * t * t * (1 - b);
    }
}
