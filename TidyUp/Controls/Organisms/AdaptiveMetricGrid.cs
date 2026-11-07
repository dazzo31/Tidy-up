using System.Windows;
using System.Windows.Controls;

namespace TidyUp.Controls.Organisms;

/// <summary>
/// Responsive metric-strip organism. It lays out metric molecules in equal-width columns and
/// reduces the column count before a child becomes narrower than <see cref="MinimumItemWidth"/>.
/// </summary>
public sealed class AdaptiveMetricGrid : Panel
{
    public static readonly DependencyProperty MinimumItemWidthProperty =
        DependencyProperty.Register(nameof(MinimumItemWidth), typeof(double), typeof(AdaptiveMetricGrid),
            new FrameworkPropertyMetadata(210d, FrameworkPropertyMetadataOptions.AffectsMeasure),
            value => (double)value > 0);

    public static readonly DependencyProperty HorizontalSpacingProperty =
        DependencyProperty.Register(nameof(HorizontalSpacing), typeof(double), typeof(AdaptiveMetricGrid),
            new FrameworkPropertyMetadata(8d, FrameworkPropertyMetadataOptions.AffectsMeasure),
            value => (double)value >= 0);

    public static readonly DependencyProperty VerticalSpacingProperty =
        DependencyProperty.Register(nameof(VerticalSpacing), typeof(double), typeof(AdaptiveMetricGrid),
            new FrameworkPropertyMetadata(8d, FrameworkPropertyMetadataOptions.AffectsMeasure),
            value => (double)value >= 0);

    public static readonly DependencyProperty MaximumColumnsProperty =
        DependencyProperty.Register(nameof(MaximumColumns), typeof(int), typeof(AdaptiveMetricGrid),
            new FrameworkPropertyMetadata(4, FrameworkPropertyMetadataOptions.AffectsMeasure),
            value => (int)value > 0);

    public double MinimumItemWidth
    {
        get => (double)GetValue(MinimumItemWidthProperty);
        set => SetValue(MinimumItemWidthProperty, value);
    }

    public double HorizontalSpacing
    {
        get => (double)GetValue(HorizontalSpacingProperty);
        set => SetValue(HorizontalSpacingProperty, value);
    }

    public double VerticalSpacing
    {
        get => (double)GetValue(VerticalSpacingProperty);
        set => SetValue(VerticalSpacingProperty, value);
    }

    public int MaximumColumns
    {
        get => (int)GetValue(MaximumColumnsProperty);
        set => SetValue(MaximumColumnsProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var count = InternalChildren.Count;
        if (count == 0)
        {
            return new Size();
        }

        var availableWidth = double.IsInfinity(availableSize.Width)
            ? (MinimumItemWidth * Math.Min(count, MaximumColumns)) +
              (HorizontalSpacing * (Math.Min(count, MaximumColumns) - 1))
            : Math.Max(0, availableSize.Width);

        var columns = CalculateColumns(availableWidth, count);
        var itemWidth = CalculateItemWidth(availableWidth, columns);
        var rowHeights = new double[(int)Math.Ceiling(count / (double)columns)];

        for (var index = 0; index < count; index++)
        {
            var child = InternalChildren[index];
            child.Measure(new Size(itemWidth, double.PositiveInfinity));
            var row = index / columns;
            rowHeights[row] = Math.Max(rowHeights[row], child.DesiredSize.Height);
        }

        var desiredHeight = rowHeights.Sum() + (VerticalSpacing * Math.Max(0, rowHeights.Length - 1));
        return new Size(availableWidth, desiredHeight);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var count = InternalChildren.Count;
        if (count == 0)
        {
            return finalSize;
        }

        var columns = CalculateColumns(finalSize.Width, count);
        var itemWidth = CalculateItemWidth(finalSize.Width, columns);
        var rowHeights = new double[(int)Math.Ceiling(count / (double)columns)];

        for (var index = 0; index < count; index++)
        {
            var row = index / columns;
            rowHeights[row] = Math.Max(rowHeights[row], InternalChildren[index].DesiredSize.Height);
        }

        var y = 0d;
        for (var row = 0; row < rowHeights.Length; row++)
        {
            for (var column = 0; column < columns; column++)
            {
                var index = (row * columns) + column;
                if (index >= count)
                {
                    break;
                }

                var x = column * (itemWidth + HorizontalSpacing);
                InternalChildren[index].Arrange(new Rect(x, y, itemWidth, rowHeights[row]));
            }

            y += rowHeights[row] + VerticalSpacing;
        }

        return finalSize;
    }

    private int CalculateColumns(double width, int childCount)
    {
        if (width <= 0)
        {
            return 1;
        }

        var fittingColumns = (int)Math.Floor((width + HorizontalSpacing) /
                                             (MinimumItemWidth + HorizontalSpacing));
        return Math.Clamp(fittingColumns, 1, Math.Min(childCount, MaximumColumns));
    }

    private double CalculateItemWidth(double width, int columns) =>
        Math.Max(0, (width - (HorizontalSpacing * Math.Max(0, columns - 1))) / columns);
}
