using FluentAssertions;
using TidyUp.Tests.TestInfrastructure;

namespace TidyUp.Tests.Unit.Theming;

public class FirstRunCompletionTests
{
    [Fact]
    public void FinishAction_LivesInTheFixedFooter_NotTheScrollableFinishBody()
    {
        var xaml = File.ReadAllText(AppSourceFiles.Find("Views/FirstRunWindow.xaml"));
        var footerStart = xaml.IndexOf("<!-- Footer with Navigation -->", StringComparison.Ordinal);
        var finishButton = xaml.IndexOf("AutomationProperties.Name=\"Finish setup\"", StringComparison.Ordinal);

        footerStart.Should().BeGreaterThan(-1);
        finishButton.Should().BeGreaterThan(footerStart, "Finish must remain visible while the step body scrolls");
        xaml.Should().NotContain("Content=\"Start Using TidyUp\"");
    }

    [Fact]
    public void Onboarding_UsesARestrainedSemanticHeaderAndExamplePanels()
    {
        var xaml = File.ReadAllText(AppSourceFiles.Find("Views/FirstRunWindow.xaml"));

        xaml.Should().Contain("Set up your first rule")
            .And.Contain("DsSurfaceBrush")
            .And.Contain("DsSurfaceSubtleBrush")
            .And.NotContain("Automate Your File Management")
            .And.NotContain("MaterialDesignChipBackground");
    }
}
