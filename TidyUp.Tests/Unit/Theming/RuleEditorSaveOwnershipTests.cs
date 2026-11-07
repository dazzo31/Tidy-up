using FluentAssertions;
using TidyUp.Tests.TestInfrastructure;

namespace TidyUp.Tests.Unit.Theming;

public class RuleEditorSaveOwnershipTests
{
    [Fact]
    public void ShellSaveFooter_IsVisibleOnlyForAdvancedEditor()
    {
        var xaml = File.ReadAllText(AppSourceFiles.Find("MainWindow.xaml"));

        xaml.Should().Contain("Binding CurrentEditorMode")
            .And.Contain("Value=\"AdvancedTabs\"")
            .And.Contain("Content=\"Save changes\"")
            .And.NotContain("Content=\"Save Rule\"");
    }

    [Fact]
    public void GuidedWizard_IsTheOnlyVisibleRuleSaveOwner()
    {
        var wizard = File.ReadAllText(AppSourceFiles.Find("Views/RuleEditor/RuleWizardView.xaml"));

        wizard.Should().Contain("Visibility=\"{Binding IsReviewStage")
            .And.Contain("Command=\"{Binding SaveRuleCommand}\"")
            .And.Contain("Text=\"Save Rule\"");
    }
}
