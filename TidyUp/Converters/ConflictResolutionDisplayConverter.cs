using System.Globalization;
using System.Windows.Data;
using TidyUp.Models.Enums;

namespace TidyUp.Converters;

/// <summary>Maps persisted conflict-resolution values to concise user-facing choices.</summary>
public sealed class ConflictResolutionDisplayConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value switch
    {
        ConflictResolution.RenameNew => "Keep both files",
        ConflictResolution.Overwrite => "Replace the existing file",
        ConflictResolution.Skip => "Keep the existing file",
        ConflictResolution.RenameOld => "Rename the existing file",
        ConflictResolution.Prompt => "Ask before replacing",
        _ => "Choose how to handle conflicts"
    };

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException("Conflict-resolution labels are display-only.");
}
