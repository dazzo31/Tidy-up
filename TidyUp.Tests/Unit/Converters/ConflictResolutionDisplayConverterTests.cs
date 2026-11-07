using System.Globalization;
using FluentAssertions;
using TidyUp.Converters;
using TidyUp.Models.Enums;

namespace TidyUp.Tests.Unit.Converters;

public class ConflictResolutionDisplayConverterTests
{
    private readonly ConflictResolutionDisplayConverter _converter = new();

    [Theory]
    [InlineData(ConflictResolution.RenameNew, "Keep both files")]
    [InlineData(ConflictResolution.Overwrite, "Replace the existing file")]
    [InlineData(ConflictResolution.Skip, "Keep the existing file")]
    [InlineData(ConflictResolution.RenameOld, "Rename the existing file")]
    [InlineData(ConflictResolution.Prompt, "Ask before replacing")]
    public void Convert_UsesHumanReadableConflictLabels(ConflictResolution value, string expected)
    {
        _converter.Convert(value, typeof(string), null!, CultureInfo.InvariantCulture).Should().Be(expected);
    }
}
