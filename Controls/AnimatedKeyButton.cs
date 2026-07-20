using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace FlowKeys.Controls;

public sealed class AnimatedKeyButton : System.Windows.Controls.Button
{
    private readonly ScaleTransform scaleTransform = new(1, 1);
    private readonly TranslateTransform translateTransform = new();

    public static readonly DependencyProperty IsPhysicalPressedProperty = DependencyProperty.Register(
        nameof(IsPhysicalPressed),
        typeof(bool),
        typeof(AnimatedKeyButton),
        new PropertyMetadata(false, OnAnimationPropertyChanged));

    public static readonly DependencyProperty AnimationEnabledProperty = DependencyProperty.Register(
        nameof(AnimationEnabled),
        typeof(bool),
        typeof(AnimatedKeyButton),
        new PropertyMetadata(true, OnAnimationPropertyChanged));

    public static readonly DependencyProperty AnimationStyleProperty = DependencyProperty.Register(
        nameof(AnimationStyle),
        typeof(string),
        typeof(AnimatedKeyButton),
        new PropertyMetadata("Raise", OnAnimationPropertyChanged));

    public static readonly DependencyProperty AnimationDurationProperty = DependencyProperty.Register(
        nameof(AnimationDuration),
        typeof(double),
        typeof(AnimatedKeyButton),
        new PropertyMetadata(80d));

    public static readonly DependencyProperty AnimationScaleProperty = DependencyProperty.Register(
        nameof(AnimationScale),
        typeof(double),
        typeof(AnimatedKeyButton),
        new PropertyMetadata(2d, OnAnimationPropertyChanged));

    public AnimatedKeyButton()
    {
        RenderTransformOrigin = new System.Windows.Point(0.5, 0.5);
        RenderTransform = new TransformGroup
        {
            Children = new TransformCollection { scaleTransform, translateTransform }
        };
        PreviewMouseLeftButtonDown += (_, _) => Animate(true);
        PreviewMouseLeftButtonUp += (_, _) => Animate(IsPhysicalPressed);
        LostMouseCapture += (_, _) => Animate(IsPhysicalPressed);
    }

    public bool IsPhysicalPressed
    {
        get => (bool)GetValue(IsPhysicalPressedProperty);
        set => SetValue(IsPhysicalPressedProperty, value);
    }

    public bool AnimationEnabled
    {
        get => (bool)GetValue(AnimationEnabledProperty);
        set => SetValue(AnimationEnabledProperty, value);
    }

    public string AnimationStyle
    {
        get => (string)GetValue(AnimationStyleProperty);
        set => SetValue(AnimationStyleProperty, value);
    }

    public double AnimationDuration
    {
        get => (double)GetValue(AnimationDurationProperty);
        set => SetValue(AnimationDurationProperty, value);
    }

    public double AnimationScale
    {
        get => (double)GetValue(AnimationScaleProperty);
        set => SetValue(AnimationScaleProperty, value);
    }

    private static void OnAnimationPropertyChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs e)
    {
        if (dependencyObject is AnimatedKeyButton button)
            button.Animate(button.IsPhysicalPressed);
    }

    private void Animate(bool pressed)
    {
        double scale = 1;
        double offsetY = 0;
        if (AnimationEnabled && pressed)
        {
            switch (AnimationStyle)
            {
                case "Depress":
                    offsetY = 2 * AnimationScale;
                    break;
                case "Grow":
                    scale = 1 + 0.05 * AnimationScale;
                    break;
                case "Shrink":
                    scale = Math.Max(0.5, 1 - 0.05 * AnimationScale);
                    break;
                default:
                    offsetY = -2 * AnimationScale;
                    break;
            }
        }

        var duration = new Duration(TimeSpan.FromMilliseconds(Math.Clamp(AnimationDuration, 50, 300)));
        scaleTransform.BeginAnimation(ScaleTransform.ScaleXProperty, CreateAnimation(scale, duration));
        scaleTransform.BeginAnimation(ScaleTransform.ScaleYProperty, CreateAnimation(scale, duration));
        translateTransform.BeginAnimation(TranslateTransform.YProperty, CreateAnimation(offsetY, duration));
    }

    private static DoubleAnimation CreateAnimation(double target, Duration duration) => new()
    {
        To = target,
        Duration = duration,
        EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut },
        FillBehavior = FillBehavior.HoldEnd
    };
}
