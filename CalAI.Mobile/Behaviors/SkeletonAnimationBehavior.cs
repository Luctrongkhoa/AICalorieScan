namespace CalAI.Mobile.Behaviors;

public sealed class SkeletonAnimationBehavior : Behavior<VisualElement>
{
    private const string AnimationName = "SkeletonPulse";
    private VisualElement? element;

    public static readonly BindableProperty IsActiveProperty = BindableProperty.Create(
        nameof(IsActive),
        typeof(bool),
        typeof(SkeletonAnimationBehavior),
        false,
        propertyChanged: OnIsActiveChanged);

    public bool IsActive
    {
        get => (bool)GetValue(IsActiveProperty);
        set => SetValue(IsActiveProperty, value);
    }

    protected override void OnAttachedTo(VisualElement bindable)
    {
        base.OnAttachedTo(bindable);
        element = bindable;
        if (IsActive)
        {
            Start();
        }
    }

    protected override void OnDetachingFrom(VisualElement bindable)
    {
        Stop();
        element = null;
        base.OnDetachingFrom(bindable);
    }

    private static void OnIsActiveChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var behavior = (SkeletonAnimationBehavior)bindable;
        if ((bool)newValue)
        {
            behavior.Start();
        }
        else
        {
            behavior.Stop();
        }
    }

    private void Start()
    {
        if (element is null)
        {
            return;
        }

        element.AbortAnimation(AnimationName);
        new Animation(value => element.Opacity = value, 0.38, 0.82, Easing.CubicInOut)
            .Commit(element, AnimationName, 16, 820, repeat: () => IsActive);
    }

    private void Stop()
    {
        if (element is null)
        {
            return;
        }

        element.AbortAnimation(AnimationName);
        element.Opacity = 1;
    }
}
