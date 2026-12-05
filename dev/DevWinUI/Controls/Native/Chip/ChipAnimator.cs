namespace DevWinUI;

internal static partial class ChipAnimator
{
    private static readonly TimeSpan EnterDuration = TimeSpan.FromMilliseconds(220);
    private static readonly TimeSpan MoveDuration = TimeSpan.FromMilliseconds(220);
    private static readonly TimeSpan ExitDuration = TimeSpan.FromMilliseconds(140);
    private static readonly TimeSpan Stagger = TimeSpan.FromMilliseconds(35);

    public static void Appear(UIElement element, Size size, ChipAnimation animation, int order)
    {
        if (animation == ChipAnimation.None)
        {
            return;
        }

        var visual = Prepare(element);
        var compositor = visual.Compositor;
        var delay = Stagger * Math.Min(order, 6);

        var fade = compositor.CreateScalarKeyFrameAnimation();
        fade.InsertKeyFrame(0, 0);
        fade.InsertKeyFrame(1, 1);
        Start(visual, "Opacity", fade, EnterDuration, delay);

        if (animation is ChipAnimation.Scale or ChipAnimation.Pop)
        {
            visual.CenterPoint = new Vector3((float)size.Width / 2, (float)size.Height / 2, 0);

            var scale = compositor.CreateVector3KeyFrameAnimation();
            scale.InsertKeyFrame(0, new Vector3(animation == ChipAnimation.Pop ? 0.5f : 0.85f, animation == ChipAnimation.Pop ? 0.5f : 0.85f, 1));
            if (animation == ChipAnimation.Pop)
            {
                scale.InsertKeyFrame(0.7f, new Vector3(1.08f, 1.08f, 1));
            }

            scale.InsertKeyFrame(1, Vector3.One, Decelerate(compositor));
            Start(visual, "Scale", scale, EnterDuration, delay);
        }
        else if (animation is ChipAnimation.SlideUp or ChipAnimation.SlideIn)
        {
            var slide = compositor.CreateVector3KeyFrameAnimation();
            slide.InsertKeyFrame(0, animation == ChipAnimation.SlideUp ? new Vector3(0, 12, 0) : new Vector3(24, 0, 0));
            slide.InsertKeyFrame(1, Vector3.Zero, Decelerate(compositor));
            Start(visual, "Translation", slide, EnterDuration, delay);
        }
    }

    public static void Move(UIElement element, Vector3 from)
    {
        var visual = Prepare(element);
        var slide = visual.Compositor.CreateVector3KeyFrameAnimation();
        slide.InsertKeyFrame(0, from);
        slide.InsertKeyFrame(1, Vector3.Zero, Decelerate(visual.Compositor));
        Start(visual, "Translation", slide, MoveDuration, TimeSpan.Zero);
    }

    public static void SetExit(UIElement element, bool isEnabled)
    {
        if (!isEnabled)
        {
            ElementCompositionPreview.SetImplicitHideAnimation(element, null);
            return;
        }

        var compositor = ElementCompositionPreview.GetElementVisual(element).Compositor;

        var fade = compositor.CreateScalarKeyFrameAnimation();
        fade.Target = "Opacity";
        fade.InsertKeyFrame(1, 0);
        fade.Duration = ExitDuration;

        var scale = compositor.CreateVector3KeyFrameAnimation();
        scale.Target = "Scale";
        scale.InsertKeyFrame(1, new Vector3(0.85f, 0.85f, 1));
        scale.Duration = ExitDuration;

        var group = compositor.CreateAnimationGroup();
        group.Add(fade);
        group.Add(scale);
        ElementCompositionPreview.SetImplicitHideAnimation(element, group);
    }

    // Clears anything a cancelled or exit animation may have left behind.
    public static void Reset(UIElement element)
    {
        var visual = Prepare(element);
        visual.StopAnimation("Opacity");
        visual.StopAnimation("Scale");
        visual.StopAnimation("Translation");
        visual.Opacity = 1;
        visual.Scale = Vector3.One;
        visual.Properties.InsertVector3("Translation", Vector3.Zero);
    }

    private static Visual Prepare(UIElement element)
    {
        ElementCompositionPreview.SetIsTranslationEnabled(element, true);
        return ElementCompositionPreview.GetElementVisual(element);
    }

    private static CubicBezierEasingFunction Decelerate(Compositor compositor)
    {
        return compositor.CreateCubicBezierEasingFunction(new Vector2(0.1f, 0.9f), new Vector2(0.2f, 1f));
    }

    private static void Start(Visual visual, string property, KeyFrameAnimation animation, TimeSpan duration, TimeSpan delay)
    {
        animation.Duration = duration;
        animation.DelayTime = delay;
        animation.DelayBehavior = AnimationDelayBehavior.SetInitialValueBeforeDelay;
        visual.StartAnimation(property, animation);
    }
}
