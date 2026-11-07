using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;

namespace TidyUp.Controls.Molecules;

/// <summary>
/// A section title, optional one-line description, and a slot for section-scoped actions.
/// This molecule intentionally owns no card, padding, or navigation behavior.
/// </summary>
[ContentProperty(nameof(Actions))]
public partial class SectionHeader : UserControl
{
    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(SectionHeader),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty DescriptionProperty =
        DependencyProperty.Register(nameof(Description), typeof(string), typeof(SectionHeader),
            new PropertyMetadata(string.Empty, OnDescriptionChanged));

    public static readonly DependencyProperty ActionsProperty =
        DependencyProperty.Register(nameof(Actions), typeof(object), typeof(SectionHeader),
            new PropertyMetadata(null));

    public SectionHeader()
    {
        InitializeComponent();
        UpdateDescriptionVisibility();
    }

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string Description
    {
        get => (string)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    public object? Actions
    {
        get => GetValue(ActionsProperty);
        set => SetValue(ActionsProperty, value);
    }

    private static void OnDescriptionChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs _)
    {
        ((SectionHeader)dependencyObject).UpdateDescriptionVisibility();
    }

    private void UpdateDescriptionVisibility()
    {
        DescriptionText.Visibility = string.IsNullOrWhiteSpace(Description)
            ? Visibility.Collapsed
            : Visibility.Visible;
    }
}
