using System.Windows;
using System.Windows.Controls;

namespace TidyUp.Controls.Organisms;

/// <summary>
/// Two-region organism that uses a weighted split when there is room and stacks its regions when
/// the content host becomes narrow. It measures host width, not monitor width.
/// </summary>
public sealed class AdaptiveSplitPanel : Panel
{
    public static readonly DependencyProperty StackBelowProperty =
        DependencyProperty.Register(nameof(StackBelow), typeof(double), typeof(AdaptiveSplitPanel),
            new FrameworkPropertyMetadata(760d, FrameworkPropertyMetadataOptions.AffectsMeasure),
            value => (double)value > 0);

    public static readonly DependencyProperty GapProperty =
        DependencyProperty.Register(nameof(Gap), typeof(double), typeof(AdaptiveSplitPanel),
            new FrameworkPropertyMetadata(16d, FrameworkPropertyMetadataOptions.AffectsMeasure),
            value => (double)value >= 0);

    public static readonly DependencyProperty PrimaryWeightProperty =
        DependencyProperty.Register(nameof(PrimaryWeight), typeof(double), typeof(AdaptiveSplitPanel),
            new FrameworkPropertyMetadata(1.4d, FrameworkPropertyMetadataOptions.AffectsMeasure),
            value => (double)value > 0);

    public double StackBelow
    {
        get => (double)GetValue(StackBelowProperty);
        set => SetValue(StackBelowProperty, value);
    }

    public double Gap
    {
        get => (double)GetValue(GapProperty);
        set => SetValue(GapProperty, value);
    }

    public double PrimaryWeight
    {
        get => (double)GetValue(PrimaryWeightProperty);
        set => SetValue(PrimaryWeightProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var children = InternalChildren.Cast<UIElement>().ToList();
        if (children.Count == 0)
        {
            return new Size();
        }

        var width = double.IsInfinity(availableSize.Width) ? StackBelow : Math.Max(0, availableSize.Width);
        var stack = width < StackBelow || children.Count != 2;

        if (stack)
        {
            foreach (var child in children)
            {
                child.Measure(new Size(width, double.PositiveInfinity));
            }

            return new Size(width,
                children.Sum(child => child.DesiredSize.Height) + (Gap * Math.Max(0, children.Count - 1)));
        }

        var usableWidth = Math.Max(0, width - Gap);
        var primaryWidth = usableWidth * (PrimaryWeight / (PrimaryWeight + 1d));
        var secondaryWidth = usableWidth - primaryWidth;
        children[0].Measure(new Size(primaryWidth, availableSize.Height));
        children[1].Measure(new Size(secondaryWidth, availableSize.Height));

        return new Size(width, Math.Max(children[0].DesiredSize.Height, children[1].DesiredSize.Height));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var children = InternalChildren.Cast<UIElement>().ToList();
        if (children.Count == 0)
        {
            return finalSize;
        }

        var stack = finalSize.Width < StackBelow || children.Count != 2;
        if (stack)
        {
            var y = 0d;
            foreach (var child in children)
            {
                child.Arrange(new Rect(0, y, finalSize.Width, child.DesiredSize.Height));
                y += child.DesiredSize.Height + Gap;
            }

            return finalSize;
        }

        var usableWidth = Math.Max(0, finalSize.Width - Gap);
        var primaryWidth = usableWidth * (PrimaryWeight / (PrimaryWeight + 1d));
        var secondaryWidth = usableWidth - primaryWidth;
        children[0].Arrange(new Rect(0, 0, primaryWidth, finalSize.Height));
        children[1].Arrange(new Rect(primaryWidth + Gap, 0, secondaryWidth, finalSize.Height));
        return finalSize;
    }
}
