using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using NexaIsland.Core.Presentation;

namespace NexaIsland.Services;

internal static class IslandMotion
{
    public static Storyboard CreateMorph(
        Window window,
        Border shell,
        FrameworkElement expandedArea,
        IslandWindowSize target,
        bool expanding)
    {
        var duration = TimeSpan.FromMilliseconds(expanding ? 280 : 200);
        var easing = new CubicEase { EasingMode = EasingMode.EaseOut };
        var storyboard = new Storyboard();

        var width = new DoubleAnimation(window.Width, target.Width, duration) { EasingFunction = easing };
        Storyboard.SetTarget(width, window);
        Storyboard.SetTargetProperty(width, new PropertyPath(Window.WidthProperty));
        storyboard.Children.Add(width);

        var height = new DoubleAnimation(window.Height, target.Height, duration) { EasingFunction = easing };
        Storyboard.SetTarget(height, window);
        Storyboard.SetTargetProperty(height, new PropertyPath(Window.HeightProperty));
        storyboard.Children.Add(height);

        var corner = new CornerRadiusAnimation
        {
            From = shell.CornerRadius,
            To = expanding ? new CornerRadius(18) : new CornerRadius(24),
            Duration = duration,
            EasingFunction = easing
        };
        Storyboard.SetTarget(corner, shell);
        Storyboard.SetTargetProperty(corner, new PropertyPath(Border.CornerRadiusProperty));
        storyboard.Children.Add(corner);

        var areaFade = new DoubleAnimation(
            expanding ? 0d : expandedArea.Opacity,
            expanding ? 1d : 0d,
            TimeSpan.FromMilliseconds(expanding ? 120 : 110))
        {
            BeginTime = expanding ? TimeSpan.FromMilliseconds(168) : TimeSpan.Zero,
            EasingFunction = easing
        };
        Storyboard.SetTarget(areaFade, expandedArea);
        Storyboard.SetTargetProperty(areaFade, new PropertyPath(UIElement.OpacityProperty));
        storyboard.Children.Add(areaFade);

        return storyboard;
    }

    public static Storyboard CreatePageEnter(FrameworkElement page)
    {
        var easing = new CubicEase { EasingMode = EasingMode.EaseOut };
        var translation = new TranslateTransform(0, 10);
        page.RenderTransform = translation;
        page.Opacity = 0;

        var storyboard = new Storyboard();
        var opacity = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(190)) { EasingFunction = easing };
        Storyboard.SetTarget(opacity, page);
        Storyboard.SetTargetProperty(opacity, new PropertyPath(UIElement.OpacityProperty));
        storyboard.Children.Add(opacity);

        var y = new DoubleAnimation(10, 0, TimeSpan.FromMilliseconds(210)) { EasingFunction = easing };
        Storyboard.SetTarget(y, translation);
        Storyboard.SetTargetProperty(y, new PropertyPath(TranslateTransform.YProperty));
        storyboard.Children.Add(y);
        return storyboard;
    }

    public static Storyboard? CreateStaggeredEntrance(IEnumerable<UIElement> elements)
    {
        var children = elements.Take(8).ToArray();
        if (children.Length == 0)
            return null;

        var storyboard = new Storyboard();
        var easing = new CubicEase { EasingMode = EasingMode.EaseOut };
        for (var index = 0; index < children.Length; index++)
        {
            var child = children[index];
            var delay = TimeSpan.FromMilliseconds(Math.Min(index * 28, 168));
            var transform = new TranslateTransform(0, 8);
            child.RenderTransform = transform;
            child.Opacity = 0;

            var opacity = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160))
            {
                BeginTime = delay,
                EasingFunction = easing
            };
            Storyboard.SetTarget(opacity, child);
            Storyboard.SetTargetProperty(opacity, new PropertyPath(UIElement.OpacityProperty));
            storyboard.Children.Add(opacity);

            var y = new DoubleAnimation(8, 0, TimeSpan.FromMilliseconds(180))
            {
                BeginTime = delay,
                EasingFunction = easing
            };
            Storyboard.SetTarget(y, transform);
            Storyboard.SetTargetProperty(y, new PropertyPath(TranslateTransform.YProperty));
            storyboard.Children.Add(y);
        }

        return storyboard;
    }

    public static Storyboard CreateMarkPulse(FrameworkElement mark)
    {
        if (mark.RenderTransform is not ScaleTransform)
        {
            mark.RenderTransformOrigin = new Point(0.5, 0.5);
            mark.RenderTransform = new ScaleTransform(1, 1);
        }

        var scale = (ScaleTransform)mark.RenderTransform;
        var storyboard = new Storyboard
        {
            RepeatBehavior = RepeatBehavior.Forever,
            AutoReverse = true
        };
        var easing = new SineEase { EasingMode = EasingMode.EaseInOut };

        var x = new DoubleAnimation(1, 1.025, TimeSpan.FromMilliseconds(1400))
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = easing
        };
        Storyboard.SetTarget(x, scale);
        Storyboard.SetTargetProperty(x, new PropertyPath(ScaleTransform.ScaleXProperty));
        storyboard.Children.Add(x);

        var y = new DoubleAnimation(1, 1.025, TimeSpan.FromMilliseconds(1400))
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = easing
        };
        Storyboard.SetTarget(y, scale);
        Storyboard.SetTargetProperty(y, new PropertyPath(ScaleTransform.ScaleYProperty));
        storyboard.Children.Add(y);

        return storyboard;
    }

    public static Storyboard CreateStatusEntrance(FrameworkElement status)
    {
        var translation = new TranslateTransform(0, 7);
        status.RenderTransform = translation;
        status.Opacity = 0;
        var easing = new CubicEase { EasingMode = EasingMode.EaseOut };
        var storyboard = new Storyboard();

        var opacity = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180)) { EasingFunction = easing };
        Storyboard.SetTarget(opacity, status);
        Storyboard.SetTargetProperty(opacity, new PropertyPath(UIElement.OpacityProperty));
        storyboard.Children.Add(opacity);

        var y = new DoubleAnimation(7, 0, TimeSpan.FromMilliseconds(200)) { EasingFunction = easing };
        Storyboard.SetTarget(y, translation);
        Storyboard.SetTargetProperty(y, new PropertyPath(TranslateTransform.YProperty));
        storyboard.Children.Add(y);
        return storyboard;
    }
}
