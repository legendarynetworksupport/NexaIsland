using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace NexaIsland.Services;

internal readonly record struct IslandWindowTarget(double Width, double Height, double Left, double Top);

/// <summary>
/// Event-driven WPF motion for the island. No DispatcherTimer or idle storyboard is created:
/// every animation starts from a user/media/status event and is explicitly stopped on hide.
/// </summary>
internal sealed class IslandMotionService
{
    private static readonly TimeSpan ExpandDuration = TimeSpan.FromMilliseconds(280);
    private static readonly TimeSpan CollapseDuration = TimeSpan.FromMilliseconds(220);

    private readonly Window _window;
    private readonly Border _shell;
    private readonly FrameworkElement _expandedArea;
    private readonly System.Windows.Controls.Image _brandMark;
    private readonly TextBlock _statusText;
    private readonly FrameworkElement _navigationHost;
    private readonly Border _navigationIndicator;
    private readonly ScaleTransform _brandScale = new(1, 1);
    private readonly HashSet<FrameworkElement> _seenCards = [];
    private readonly Dictionary<FrameworkElement, Transform> _activePageTransforms = [];
    private readonly Dictionary<RangeBase, long> _rangeAnimationGenerations = [];

    private long _rangeAnimationVersion;
    private long _morphVersion;
    private long _pageVersion;
    private long _navigationVersion;
    private long _statusVersion;
    private Transform? _statusOriginalTransform;
    private TransformGroup? _activeStatusTransform;
    private bool _musicPulseActive;

    public IslandMotionService(
        Window window,
        Border shell,
        FrameworkElement expandedArea,
        System.Windows.Controls.Image brandMark,
        TextBlock statusText,
        FrameworkElement navigationHost,
        Border navigationIndicator)
    {
        _window = window;
        _shell = shell;
        _expandedArea = expandedArea;
        _brandMark = brandMark;
        _statusText = statusText;
        _navigationHost = navigationHost;
        _navigationIndicator = navigationIndicator;

        _brandMark.RenderTransformOrigin = new System.Windows.Point(0.5, 0.5);
        _brandMark.RenderTransform = _brandScale;
        _navigationIndicator.IsHitTestVisible = false;
        _statusText.RenderTransformOrigin = new System.Windows.Point(0.5, 0.5);
    }

    public void MorphWindow(IslandWindowTarget target, bool expanded, bool reducedMotion, Action completed)
    {
        ArgumentNullException.ThrowIfNull(completed);

        var fromWidth = _window.ActualWidth > 0 ? _window.ActualWidth : _window.Width;
        var fromHeight = _window.ActualHeight > 0 ? _window.ActualHeight : _window.Height;
        var fromLeft = _window.Left;
        var fromTop = _window.Top;
        var fromRadius = _shell.CornerRadius;

        CancelWindowMorph(keepCurrent: true);
        _window.Width = target.Width;
        _window.Height = target.Height;
        _window.Left = target.Left;
        _window.Top = target.Top;

        var toRadius = expanded ? new CornerRadius(24) : new CornerRadius(33);
        _shell.CornerRadius = toRadius;

        var animate = !reducedMotion && SystemParameters.ClientAreaAnimation && _window.IsLoaded;
        if (!animate)
        {
            ApplyExpandedAreaInstant(expanded);
            _shell.BeginAnimation(Border.CornerRadiusProperty, null);
            _shell.CornerRadius = toRadius;
            completed();
            return;
        }

        var generation = ++_morphVersion;
        var duration = expanded ? ExpandDuration : CollapseDuration;
        var easing = new CubicEase { EasingMode = EasingMode.EaseOut };

        var widthAnimation = CreateDoubleAnimation(fromWidth, target.Width, duration, easing);
        widthAnimation.Completed += (_, _) =>
        {
            if (generation != _morphVersion)
                return;

            ClearWindowAnimations();
            _window.Width = target.Width;
            _window.Height = target.Height;
            _window.Left = target.Left;
            _window.Top = target.Top;
            _shell.BeginAnimation(Border.CornerRadiusProperty, null);
            _shell.CornerRadius = toRadius;
            ApplyExpandedAreaInstant(expanded);
            completed();
        };

        _window.BeginAnimation(FrameworkElement.WidthProperty, widthAnimation, HandoffBehavior.SnapshotAndReplace);
        _window.BeginAnimation(FrameworkElement.HeightProperty,
            CreateDoubleAnimation(fromHeight, target.Height, duration, easing), HandoffBehavior.SnapshotAndReplace);
        _window.BeginAnimation(Window.LeftProperty,
            CreateDoubleAnimation(fromLeft, target.Left, duration, easing), HandoffBehavior.SnapshotAndReplace);
        _window.BeginAnimation(Window.TopProperty,
            CreateDoubleAnimation(fromTop, target.Top, duration, easing), HandoffBehavior.SnapshotAndReplace);
        _shell.BeginAnimation(Border.CornerRadiusProperty, new CornerRadiusAnimation
        {
            From = fromRadius,
            To = toRadius,
            Duration = new Duration(duration),
            EasingFunction = easing
        }, HandoffBehavior.SnapshotAndReplace);

        if (expanded)
            RevealExpandedArea(duration, easing);
        else
            ConcealExpandedArea(easing);
    }

    public void CancelWindowMorph(bool keepCurrent)
    {
        var width = _window.Width;
        var height = _window.Height;
        var left = _window.Left;
        var top = _window.Top;
        var radius = _shell.CornerRadius;

        _morphVersion++;
        ClearWindowAnimations();
        _shell.BeginAnimation(Border.CornerRadiusProperty, null);

        if (keepCurrent)
        {
            if (!double.IsNaN(width) && width > 0) _window.Width = width;
            if (!double.IsNaN(height) && height > 0) _window.Height = height;
            if (!double.IsNaN(left)) _window.Left = left;
            if (!double.IsNaN(top)) _window.Top = top;
            _shell.CornerRadius = radius;
        }
    }

    private void ClearWindowAnimations()
    {
        _window.BeginAnimation(FrameworkElement.WidthProperty, null);
        _window.BeginAnimation(FrameworkElement.HeightProperty, null);
        _window.BeginAnimation(Window.LeftProperty, null);
        _window.BeginAnimation(Window.TopProperty, null);
    }

    private void RevealExpandedArea(TimeSpan morphDuration, IEasingFunction easing)
    {
        _expandedArea.Visibility = Visibility.Visible;
        _expandedArea.Opacity = 0;
        var translate = new TranslateTransform(0, 8);
        _expandedArea.RenderTransformOrigin = new System.Windows.Point(0.5, 0.5);
        _expandedArea.RenderTransform = translate;

        var choreographyDelay = TimeSpan.FromMilliseconds(morphDuration.TotalMilliseconds * 0.60);
        var fade = CreateDoubleAnimation(0, 1, TimeSpan.FromMilliseconds(105), easing);
        fade.BeginTime = choreographyDelay;
        fade.Completed += (_, _) =>
        {
            _expandedArea.BeginAnimation(UIElement.OpacityProperty, null);
            _expandedArea.Opacity = 1;
        };
        _expandedArea.BeginAnimation(UIElement.OpacityProperty, fade, HandoffBehavior.SnapshotAndReplace);

        var translateAnimation = CreateDoubleAnimation(8, 0, TimeSpan.FromMilliseconds(110), easing);
        translateAnimation.BeginTime = choreographyDelay;
        translateAnimation.Completed += (_, _) =>
        {
            translate.BeginAnimation(TranslateTransform.YProperty, null);
            translate.Y = 0;
        };
        translate.BeginAnimation(TranslateTransform.YProperty, translateAnimation, HandoffBehavior.SnapshotAndReplace);
    }

    private void ConcealExpandedArea(IEasingFunction easing)
    {
        _expandedArea.Visibility = Visibility.Visible;
        var translate = _expandedArea.RenderTransform as TranslateTransform ?? new TranslateTransform();
        _expandedArea.RenderTransformOrigin = new System.Windows.Point(0.5, 0.5);
        _expandedArea.RenderTransform = translate;

        var fade = CreateDoubleAnimation(_expandedArea.Opacity, 0, TimeSpan.FromMilliseconds(95), easing);
        fade.Completed += (_, _) =>
        {
            _expandedArea.BeginAnimation(UIElement.OpacityProperty, null);
            _expandedArea.Opacity = 0;
        };
        _expandedArea.BeginAnimation(UIElement.OpacityProperty, fade, HandoffBehavior.SnapshotAndReplace);

        var slide = CreateDoubleAnimation(translate.Y, 6, TimeSpan.FromMilliseconds(95), easing);
        translate.BeginAnimation(TranslateTransform.YProperty, slide, HandoffBehavior.SnapshotAndReplace);
    }

    private void ApplyExpandedAreaInstant(bool expanded)
    {
        _expandedArea.BeginAnimation(UIElement.OpacityProperty, null);
        _expandedArea.Opacity = 1;
        _expandedArea.RenderTransform = Transform.Identity;
        _expandedArea.Visibility = expanded ? Visibility.Visible : Visibility.Collapsed;
    }

    public void AnimatePageTransition(FrameworkElement page, bool reducedMotion)
    {
        ArgumentNullException.ThrowIfNull(page);
        CancelPageTransitions();

        if (reducedMotion || !SystemParameters.ClientAreaAnimation || !_window.IsVisible)
            return;

        var generation = _pageVersion;
        _window.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
        {
            if (generation != _pageVersion || !_window.IsVisible || !page.IsVisible || page.ActualWidth <= 0)
                return;

            AnimateElement(page, fromY: 9, delay: TimeSpan.Zero, duration: TimeSpan.FromMilliseconds(155), generation);

            var cards = EnumerateDescendants(page)
                .OfType<Border>()
                .Where(card => card.ActualWidth >= 150 && card.ActualHeight >= 56 && _seenCards.Add(card))
                .Take(4)
                .Cast<FrameworkElement>()
                .ToArray();

            for (var index = 0; index < cards.Length; index++)
            {
                AnimateElement(
                    cards[index],
                    fromY: 7,
                    delay: TimeSpan.FromMilliseconds(25 * (index + 1)),
                    duration: TimeSpan.FromMilliseconds(100),
                    generation);
            }
        }));
    }

    private void AnimateElement(FrameworkElement element, double fromY, TimeSpan delay, TimeSpan duration, long generation)
    {
        var originalTransform = element.RenderTransform ?? Transform.Identity;
        _activePageTransforms[element] = originalTransform;
        element.RenderTransformOrigin = new System.Windows.Point(0.5, 0.5);
        var translate = new TranslateTransform(0, fromY);
        element.RenderTransform = translate;
        element.Opacity = 0;

        var easing = new CubicEase { EasingMode = EasingMode.EaseOut };
        var fade = CreateDoubleAnimation(0, 1, duration, easing);
        fade.BeginTime = delay;
        fade.Completed += (_, _) =>
        {
            if (generation != _pageVersion)
                return;
            element.BeginAnimation(UIElement.OpacityProperty, null);
            element.Opacity = 1;
            translate.BeginAnimation(TranslateTransform.YProperty, null);
            translate.Y = 0;
            element.RenderTransform = originalTransform;
            _activePageTransforms.Remove(element);
        };
        element.BeginAnimation(UIElement.OpacityProperty, fade, HandoffBehavior.SnapshotAndReplace);

        var move = CreateDoubleAnimation(fromY, 0, duration, easing);
        move.BeginTime = delay;
        translate.BeginAnimation(TranslateTransform.YProperty, move, HandoffBehavior.SnapshotAndReplace);
    }

    public void CancelPageTransitions()
    {
        _pageVersion++;
        foreach (var pair in _activePageTransforms.ToArray())
        {
            pair.Key.BeginAnimation(UIElement.OpacityProperty, null);
            pair.Key.Opacity = 1;
            if (pair.Key.RenderTransform is TranslateTransform translate)
            {
                translate.BeginAnimation(TranslateTransform.YProperty, null);
                translate.Y = 0;
            }
            pair.Key.RenderTransform = pair.Value;
        }
        _activePageTransforms.Clear();
    }

    public void MoveNavigationIndicator(System.Windows.Controls.Button? selected, bool reducedMotion)
    {
        var generation = ++_navigationVersion;
        if (selected is null)
        {
            _navigationIndicator.Visibility = Visibility.Collapsed;
            return;
        }

        _window.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
        {
            if (generation != _navigationVersion || !selected.IsVisible || _navigationHost.ActualHeight <= 0)
                return;

            try
            {
                var point = selected.TransformToAncestor(_navigationHost).Transform(new System.Windows.Point(0, 0));
                var targetY = point.Y + Math.Max(0, (selected.ActualHeight - _navigationIndicator.ActualHeight) / 2);
                _navigationIndicator.Visibility = Visibility.Visible;
                var offset = _navigationIndicator.RenderTransform as TranslateTransform ?? new TranslateTransform();
                _navigationIndicator.RenderTransform = offset;

                if (reducedMotion || !SystemParameters.ClientAreaAnimation)
                {
                    offset.BeginAnimation(TranslateTransform.YProperty, null);
                    offset.Y = targetY;
                    return;
                }

                var animation = CreateDoubleAnimation(offset.Y, targetY, TimeSpan.FromMilliseconds(160),
                    new CubicEase { EasingMode = EasingMode.EaseOut });
                animation.Completed += (_, _) =>
                {
                    if (generation != _navigationVersion) return;
                    offset.BeginAnimation(TranslateTransform.YProperty, null);
                    offset.Y = targetY;
                };
                offset.BeginAnimation(TranslateTransform.YProperty, animation, HandoffBehavior.SnapshotAndReplace);
            }
            catch (InvalidOperationException)
            {
                _navigationIndicator.Visibility = Visibility.Collapsed;
            }
        }));
    }

    public void SetMusicPulse(bool active, bool reducedMotion)
    {
        active &= !reducedMotion && SystemParameters.ClientAreaAnimation && _window.IsVisible;
        if (active == _musicPulseActive)
            return;

        _musicPulseActive = active;
        _brandScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
        _brandScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);

        if (!active)
        {
            _brandScale.ScaleX = 1;
            _brandScale.ScaleY = 1;
            return;
        }

        _brandScale.BeginAnimation(ScaleTransform.ScaleXProperty,
            new DoubleAnimation(1, 1.025, TimeSpan.FromMilliseconds(900))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            }, HandoffBehavior.SnapshotAndReplace);
        _brandScale.BeginAnimation(ScaleTransform.ScaleYProperty,
            new DoubleAnimation(1, 1.025, TimeSpan.FromMilliseconds(900))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            }, HandoffBehavior.SnapshotAndReplace);
    }

    public void ShowStatusNotification(bool reducedMotion)
    {
        var generation = ++_statusVersion;
        ResetStatusAnimation();
        if (reducedMotion || !SystemParameters.ClientAreaAnimation || !_window.IsVisible ||
            _expandedArea.Visibility != Visibility.Visible)
            return;

        var group = CreateStatusTransform();
        _statusText.Opacity = 0;
        _statusText.RenderTransform = group;
        var easing = new CubicEase { EasingMode = EasingMode.EaseOut };
        group.Children.OfType<TranslateTransform>().Single().BeginAnimation(
            TranslateTransform.YProperty, CreateDoubleAnimation(7, 0, TimeSpan.FromMilliseconds(145), easing));
        var scale = group.Children.OfType<ScaleTransform>().Single();
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, CreateDoubleAnimation(0.96, 1, TimeSpan.FromMilliseconds(145), easing));
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, CreateDoubleAnimation(0.96, 1, TimeSpan.FromMilliseconds(145), easing));
        var fade = CreateDoubleAnimation(0, 1, TimeSpan.FromMilliseconds(145), easing);
        fade.Completed += (_, _) =>
        {
            if (generation == _statusVersion) ResetStatusAnimation();
        };
        _statusText.BeginAnimation(UIElement.OpacityProperty, fade, HandoffBehavior.SnapshotAndReplace);
    }

    public void StopStatusNotification()
    {
        _statusVersion++;
        ResetStatusAnimation();
    }

    public void HideStatusNotification(bool reducedMotion, Action completed)
    {
        ArgumentNullException.ThrowIfNull(completed);
        var generation = ++_statusVersion;
        if (reducedMotion || !SystemParameters.ClientAreaAnimation || !_window.IsVisible ||
            _expandedArea.Visibility != Visibility.Visible)
        {
            ResetStatusAnimation();
            completed();
            return;
        }

        var group = _activeStatusTransform ?? CreateStatusTransform();
        _statusText.RenderTransform = group;
        var translate = group.Children.OfType<TranslateTransform>().Single();
        var scale = group.Children.OfType<ScaleTransform>().Single();
        var easing = new CubicEase { EasingMode = EasingMode.EaseIn };
        translate.BeginAnimation(TranslateTransform.YProperty,
            CreateDoubleAnimation(translate.Y, -5, TimeSpan.FromMilliseconds(110), easing));
        scale.BeginAnimation(ScaleTransform.ScaleXProperty,
            CreateDoubleAnimation(1, 0.96, TimeSpan.FromMilliseconds(110), easing));
        scale.BeginAnimation(ScaleTransform.ScaleYProperty,
            CreateDoubleAnimation(1, 0.96, TimeSpan.FromMilliseconds(110), easing));
        var fade = CreateDoubleAnimation(_statusText.Opacity, 0, TimeSpan.FromMilliseconds(110), easing);
        fade.Completed += (_, _) =>
        {
            if (generation != _statusVersion) return;
            ResetStatusAnimation();
            completed();
        };
        _statusText.BeginAnimation(UIElement.OpacityProperty, fade, HandoffBehavior.SnapshotAndReplace);
    }

    public void StopContentAnimations()
    {
        CancelPageTransitions();
        CancelRangeAnimations();
        SetMusicPulse(false, reducedMotion: true);

        _navigationVersion++;
        if (_navigationIndicator.RenderTransform is TranslateTransform navigationOffset)
        {
            var y = navigationOffset.Y;
            navigationOffset.BeginAnimation(TranslateTransform.YProperty, null);
            navigationOffset.Y = y;
        }

        StopStatusNotification();
    }

    public void StopTransientAnimations(bool expanded)
    {
        CancelWindowMorph(keepCurrent: true);
        CancelPageTransitions();
        CancelRangeAnimations();
        SetMusicPulse(false, reducedMotion: true);

        _navigationVersion++;
        if (_navigationIndicator.RenderTransform is TranslateTransform navigationOffset)
        {
            var y = navigationOffset.Y;
            navigationOffset.BeginAnimation(TranslateTransform.YProperty, null);
            navigationOffset.Y = y;
        }

        _statusVersion++;
        ResetStatusAnimation();
        _expandedArea.BeginAnimation(UIElement.OpacityProperty, null);
        _expandedArea.Opacity = 1;
        _expandedArea.RenderTransform = Transform.Identity;
        _expandedArea.Visibility = expanded ? Visibility.Visible : Visibility.Collapsed;
    }

    public void StopAll(bool expanded)
    {
        StopTransientAnimations(expanded);
        _expandedArea.BeginAnimation(UIElement.OpacityProperty, null);
        _expandedArea.Opacity = 1;
        _expandedArea.RenderTransform = Transform.Identity;
    }

    public void AnimateProgress(System.Windows.Controls.ProgressBar progress, double value, bool reducedMotion)
        => AnimateRangeValue(progress, value, reducedMotion);

    public void AnimateSlider(Slider slider, double value, bool reducedMotion)
        => AnimateRangeValue(slider, value, reducedMotion);

    private void AnimateRangeValue(RangeBase control, double value, bool reducedMotion)
    {
        var target = Math.Clamp(value, control.Minimum, control.Maximum);
        var from = control.Value;
        control.BeginAnimation(RangeBase.ValueProperty, null);
        control.Value = target;

        if (reducedMotion || !SystemParameters.ClientAreaAnimation || Math.Abs(target - from) < 0.01)
        {
            _rangeAnimationGenerations.Remove(control);
            return;
        }

        var generation = ++_rangeAnimationVersion;
        _rangeAnimationGenerations[control] = generation;
        var animation = CreateDoubleAnimation(from, target, TimeSpan.FromMilliseconds(220),
            new CubicEase { EasingMode = EasingMode.EaseOut });
        animation.Completed += (_, _) =>
        {
            if (!_rangeAnimationGenerations.TryGetValue(control, out var active) || active != generation)
                return;
            control.BeginAnimation(RangeBase.ValueProperty, null);
            control.Value = target;
            _rangeAnimationGenerations.Remove(control);
        };
        control.BeginAnimation(RangeBase.ValueProperty, animation, HandoffBehavior.SnapshotAndReplace);
    }

    public void CancelContentAnimation(RangeBase control)
    {
        ArgumentNullException.ThrowIfNull(control);
        if (!_rangeAnimationGenerations.Remove(control))
            return;

        var currentValue = control.Value;
        control.BeginAnimation(RangeBase.ValueProperty, null);
        control.Value = currentValue;
    }

    private void CancelRangeAnimations()
    {
        foreach (var control in _rangeAnimationGenerations.Keys.ToArray())
        {
            var currentValue = control.Value;
            control.BeginAnimation(RangeBase.ValueProperty, null);
            control.Value = currentValue;
        }
        _rangeAnimationGenerations.Clear();
        _rangeAnimationVersion++;
    }

    private TransformGroup CreateStatusTransform()
    {
        _statusOriginalTransform ??= _statusText.RenderTransform ?? Transform.Identity;
        _activeStatusTransform = new TransformGroup
        {
            Children =
            {
                new ScaleTransform(1, 1),
                new TranslateTransform(0, 0)
            }
        };
        return _activeStatusTransform;
    }

    private void ResetStatusAnimation()
    {
        _statusText.BeginAnimation(UIElement.OpacityProperty, null);
        if (_activeStatusTransform is TransformGroup group)
        {
            foreach (var child in group.Children)
            {
                if (child is ScaleTransform scale)
                {
                    scale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                    scale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                }
                else if (child is TranslateTransform translate)
                {
                    translate.BeginAnimation(TranslateTransform.XProperty, null);
                    translate.BeginAnimation(TranslateTransform.YProperty, null);
                }
            }
        }
        _statusText.Opacity = 1;
        _statusText.RenderTransform = _statusOriginalTransform ?? Transform.Identity;
        _activeStatusTransform = null;
    }

    private static DoubleAnimation CreateDoubleAnimation(
        double from, double to, TimeSpan duration, IEasingFunction easing)
        => new(from, to, new Duration(duration)) { EasingFunction = easing };

    private static IEnumerable<DependencyObject> EnumerateDescendants(DependencyObject root)
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < count; index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            yield return child;
            foreach (var nested in EnumerateDescendants(child))
                yield return nested;
        }
    }
}

internal sealed class CornerRadiusAnimation : AnimationTimeline
{
    public static readonly DependencyProperty FromProperty = DependencyProperty.Register(
        nameof(From), typeof(CornerRadius), typeof(CornerRadiusAnimation), new PropertyMetadata(new CornerRadius(24)));

    public static readonly DependencyProperty ToProperty = DependencyProperty.Register(
        nameof(To), typeof(CornerRadius), typeof(CornerRadiusAnimation), new PropertyMetadata(new CornerRadius(24)));

    public static readonly DependencyProperty EasingFunctionProperty = DependencyProperty.Register(
        nameof(EasingFunction), typeof(IEasingFunction), typeof(CornerRadiusAnimation), new PropertyMetadata(null));

    public CornerRadius From
    {
        get => (CornerRadius)GetValue(FromProperty);
        set => SetValue(FromProperty, value);
    }

    public CornerRadius To
    {
        get => (CornerRadius)GetValue(ToProperty);
        set => SetValue(ToProperty, value);
    }

    public IEasingFunction? EasingFunction
    {
        get => (IEasingFunction?)GetValue(EasingFunctionProperty);
        set => SetValue(EasingFunctionProperty, value);
    }

    public override Type TargetPropertyType => typeof(CornerRadius);

    protected override Freezable CreateInstanceCore() => new CornerRadiusAnimation();

    public override object GetCurrentValue(
        object defaultOriginValue,
        object defaultDestinationValue,
        AnimationClock animationClock)
    {
        var progress = animationClock.CurrentProgress ?? 1;
        progress = EasingFunction?.Ease(progress) ?? progress;
        return new CornerRadius(
            Lerp(From.TopLeft, To.TopLeft, progress),
            Lerp(From.TopRight, To.TopRight, progress),
            Lerp(From.BottomRight, To.BottomRight, progress),
            Lerp(From.BottomLeft, To.BottomLeft, progress));
    }

    private static double Lerp(double from, double to, double progress)
        => from + ((to - from) * progress);
}
