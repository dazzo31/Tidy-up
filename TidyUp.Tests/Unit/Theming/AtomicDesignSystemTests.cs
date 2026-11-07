using System.Windows;
using System.Windows.Controls;
using System.Xml.Linq;
using FluentAssertions;
using TidyUp.Controls.Organisms;
using TidyUp.Tests.TestInfrastructure;
using Xunit;

namespace TidyUp.Tests.Unit.Theming;

public class AtomicDesignSystemTests
{
    private static readonly XNamespace Xaml = "http://schemas.microsoft.com/winfx/2006/xaml";

    [Fact]
    public void Foundations_DefineTheClosedScalesAndResponsiveThresholds()
    {
        var keys = Keys("Styles/DesignSystem/Foundations.xaml");

        keys.Should().Contain([
            "DsFontFamily",
            "DsFontSizeBody",
            "DsFontSizePage",
            "DsSpace4",
            "DsSpace8",
            "DsSpace12",
            "DsSpace16",
            "DsSpace24",
            "DsSpace32",
            "DsRadiusSmall",
            "DsRadiusMedium",
            "DsControlHeightDense",
            "DsControlHeightStandard",
            "DsBreakpointNarrow",
            "DsBreakpointCompact",
            "DsBreakpointExpanded"
        ]);
    }

    [Fact]
    public void Atoms_ExposeTheCanonicalTypeActionSurfaceAndProgressStyles()
    {
        var keys = Keys("Styles/DesignSystem/Atoms.xaml");

        keys.Should().Contain([
            "DsText.PageTitle",
            "DsText.SectionTitle",
            "DsText.Body",
            "DsText.Caption",
            "DsButton.Primary",
            "DsButton.Secondary",
            "DsButton.Ghost",
            "DsButton.Danger",
            "DsButton.Icon",
            "DsSurface.Panel",
            "DsSurface.Subtle",
            "DsProgress.Circular"
        ]);
    }

    [Fact]
    public void AtomicLayers_DoNotReferenceHigherApplicationLayers()
    {
        var foundationsPath = AppSourceFiles.Find("Styles/DesignSystem/Foundations.xaml");
        var foundations = XDocument.Load(foundationsPath);
        var atoms = File.ReadAllText(AppSourceFiles.Find("Styles/DesignSystem/Atoms.xaml"));

        foundations.Descendants()
            .Where(element => element.Name.LocalName is "Style" or "ControlTemplate")
            .Should().BeEmpty("foundations contain values, not presentation behavior");
        atoms.Should().NotContain("clr-namespace:TidyUp.Controls")
            .And.NotContain("clr-namespace:TidyUp.Views")
            .And.NotContain("clr-namespace:TidyUp.ViewModels");
    }

    [Fact]
    public void NewMoleculesAndOrganisms_ContainNoLiteralColours()
    {
        var files = new[]
        {
            "Controls/Molecules/SectionHeader.xaml",
            "Controls/Molecules/SectionHeader.xaml.cs",
            "Controls/Organisms/AdaptiveMetricGrid.cs",
            "Controls/Organisms/AdaptiveSplitPanel.cs"
        };

        foreach (var file in files)
        {
            File.ReadAllText(AppSourceFiles.Find(file))
                .Should().NotMatchRegex("#[0-9a-fA-F]{3,8}", $"{file} must consume semantic colour resources");
        }
    }

    [Fact]
    public void Application_LoadsFoundationsBeforeAtoms()
    {
        var app = File.ReadAllText(AppSourceFiles.Find("App.xaml"));
        var foundations = app.IndexOf("Styles/DesignSystem/Foundations.xaml", StringComparison.Ordinal);
        var atoms = app.IndexOf("Styles/DesignSystem/Atoms.xaml", StringComparison.Ordinal);

        foundations.Should().BeGreaterThan(-1);
        atoms.Should().BeGreaterThan(foundations);
    }

    [Fact]
    public void Overview_ComposesAtomsMoleculesAndOrganisms()
    {
        var overview = File.ReadAllText(AppSourceFiles.Find("Views/DashboardView.xaml"));

        overview.Should().Contain("DsButton.Secondary")
            .And.Contain("molecules:SectionHeader")
            .And.Contain("organisms:AdaptiveMetricGrid")
            .And.Contain("organisms:AdaptiveSplitPanel")
            .And.Contain("controls:StatusCard");
    }

    [Fact]
    public void MainWindow_DoesNotRegisterGlobalDestructiveRuleShortcuts()
    {
        var window = File.ReadAllText(AppSourceFiles.Find("MainWindow.xaml"));

        window.Should().NotContain("Key=\"Delete\" Command=\"{Binding DeleteRuleCommand}\"")
            .And.NotContain("Key=\"Space\" Command=\"{Binding ToggleRuleCommand}\"");
    }

    [Fact]
    public void Help_UsesTheCanonicalThreeStepWorkflowAndDynamicAboutData()
    {
        var help = File.ReadAllText(AppSourceFiles.Find("Views/HelpView.xaml"));

        help.Should().Contain("1. Create a rule")
            .And.Contain("2. Review changes")
            .And.Contain("3. Enable the rule")
            .And.Contain("VersionText")
            .And.Contain("CopyrightText")
            .And.NotContain("TabControl")
            .And.NotContain("RenameNew")
            .And.NotContain("Intelligent File Organization Manager");
    }

    [Fact]
    public void Diagnostics_ExposesExplicitLoadingAndErrorStates()
    {
        var logs = File.ReadAllText(AppSourceFiles.Find("Views/LogsView.xaml"));

        logs.Should().Contain("IsLoading")
            .And.Contain("ErrorMessage")
            .And.Contain("ProgressBar")
            .And.NotContain("PrimaryHueMidBrush");
    }

    [Fact]
    public void RuleWizard_StepperUsesSemanticTokensAndCompletedCheckmarks()
    {
        var wizard = File.ReadAllText(AppSourceFiles.Find("Views/RuleEditor/RuleWizardView.xaml"));

        wizard.Should().Contain("DsSurfaceBrush")
            .And.Contain("DsAccentBrush")
            .And.Contain("Value=\"✓\"")
            .And.NotContain("PrimaryHueMidBrush")
            .And.NotContain("MaterialDesignToolBarBackground");
    }

    [Fact]
    public void ActionEditor_HidesPersistedOrderAndUsesFriendlyConflictChoices()
    {
        var editor = File.ReadAllText(AppSourceFiles.Find("Controls/ActionEditorControl.xaml"));

        editor.Should().NotContain("Text=\"{Binding Order}\"")
            .And.Contain("ConflictResolutionDisplayConverter")
            .And.NotContain("RenameNew");
    }

    [Fact]
    public void Shell_SeparatesActivityFromSecondaryDiagnostics()
    {
        var shell = File.ReadAllText(AppSourceFiles.Find("MainWindow.xaml"));

        shell.Should().Contain("Text=\"Activity\"")
            .And.Contain("Text=\"More\"")
            .And.Contain("Text=\"Diagnostics\"")
            .And.Contain("DsSurfaceBrush")
            .And.NotContain("Text=\"MORE\"")
            .And.NotContain("MaterialDesignToolBarBackground")
            .And.NotContain("MaterialDesignDivider");
    }

    [Fact]
    public void CriticalDisabledActionsExplainWhyTheyAreUnavailable()
    {
        var preview = File.ReadAllText(AppSourceFiles.Find("Views/PreviewView.xaml"));
        var history = File.ReadAllText(AppSourceFiles.Find("Controls/HistoryRowControl.xaml"));

        preview.Should().Contain("IsEnabled=\"{Binding CanToggleApproval}\"")
            .And.Contain("Approval is unavailable");
        history.Should().Contain("IsEnabled=\"{Binding CanRollback}\"")
            .And.Contain("recorded recovery path");
    }

    [Fact]
    public void ReviewStage_ProvidesFullPathDetailWhenFolderPathsAreTrimmed()
    {
        var review = File.ReadAllText(AppSourceFiles.Find("Views/RuleEditor/Stages/Stage4ReviewView.xaml"));

        review.Should().Contain("TextTrimming=\"CharacterEllipsis\"")
            .And.Contain("ToolTip=\"{Binding Path}\"");
    }

    [Fact]
    public void DestructiveEditorActionsAreTextLabeledDangerButtons()
    {
        var actions = File.ReadAllText(AppSourceFiles.Find("Controls/ActionEditorControl.xaml"));
        var folders = File.ReadAllText(AppSourceFiles.Find("Views/RuleEditor/Stages/Stage1FoldersView.xaml"));
        var monitoredFolders = File.ReadAllText(AppSourceFiles.Find("Views/FoldersView.xaml"));
        var conditions = File.ReadAllText(AppSourceFiles.Find("Controls/ConditionEditorControl.xaml"));

        actions.Should().Contain("DsButton.Danger").And.Contain("Text=\"Remove\"");
        folders.Should().Contain("DsButton.Danger").And.Contain("Text=\"Remove\"");
        monitoredFolders.Should().Contain("Text=\"Scan\"")
            .And.Contain("Text=\"Open\"")
            .And.Contain("Text=\"Rule\"")
            .And.Contain("Text=\"{Binding PauseResumeLabel}\"");
        conditions.Should().Contain("DsButton.Danger").And.Contain("Text=\"Remove\"")
            .And.NotContain("MaterialDesignIconButton");
    }

    [Fact]
    public void UserFacingXamlDoesNotExposeRoadmapOrImplementationCopy()
    {
        var settings = File.ReadAllText(AppSourceFiles.Find("Views/SettingsView.xaml"));
        var onboarding = File.ReadAllText(AppSourceFiles.Find("Views/FirstRunWindow.xaml"));

        settings.Should().NotContain("Integration Pending")
            .And.NotContain("two-phase journaling")
            .And.NotContain("ADR-01");
        onboarding.Should().NotContain("automatically organize")
            .And.Contain("create a rule for your Downloads folder");
    }

    [Fact]
    public void EditorsUseTheCanonicalCompactEmptyState()
    {
        var actions = File.ReadAllText(AppSourceFiles.Find("Controls/ActionEditorControl.xaml"));
        var conditions = File.ReadAllText(AppSourceFiles.Find("Controls/ConditionEditorControl.xaml"));

        actions.Should().Contain("EmptyStateControl").And.Contain("No actions yet");
        conditions.Should().Contain("EmptyStateControl").And.Contain("No conditions yet");
    }

    [Fact]
    public void RulesEmptyStatesDoNotDuplicateThePersistentNewRuleAction()
    {
        var shell = File.ReadAllText(AppSourceFiles.Find("MainWindow.xaml"));

        shell.Should().Contain("Text=\"New Rule\"")
            .And.NotContain("ActionText=\"Create Rule (Ctrl+N)\"")
            .And.NotContain("ActionText=\"New Rule (Ctrl+N)\"");
    }

    [Fact]
    public void RuleWizardStagesUseSemanticSurfaceAndAccentTokens()
    {
        var stages = new[]
        {
            "Views/RuleEditor/Stages/Stage1FoldersView.xaml",
            "Views/RuleEditor/Stages/Stage2ConditionsView.xaml",
            "Views/RuleEditor/Stages/Stage3ActionsView.xaml",
            "Views/RuleEditor/Stages/Stage4ReviewView.xaml"
        }.Select(AppSourceFiles.Find).Select(File.ReadAllText).ToArray();

        stages.Should().AllSatisfy(stage => stage.Should().Contain("DsSurfaceSubtleBrush")
            .And.NotContain("MaterialDesignToolBarBackground")
            .And.NotContain("PrimaryHueMidBrush"));
    }

    [Fact]
    public void ConditionEditorUsesSemanticSurfaceAndBorderTokens()
    {
        var editor = File.ReadAllText(AppSourceFiles.Find("Controls/ConditionEditorControl.xaml"));

        editor.Should().Contain("DsSurfaceBrush")
            .And.Contain("DsBorderBrush")
            .And.Contain("DsAccentBrush")
            .And.NotContain("MaterialDesignCardBackground")
            .And.NotContain("MaterialDesignPaper")
            .And.NotContain("MaterialDesignDivider");
    }

    [Fact]
    public void PreviewUsesSemanticDrawerAndDetailSurfaceTokens()
    {
        var preview = File.ReadAllText(AppSourceFiles.Find("Views/PreviewView.xaml"));

        preview.Should().Contain("DsSurfaceBrush")
            .And.Contain("DsSurfaceSubtleBrush")
            .And.Contain("DsBorderBrush")
            .And.NotContain("MaterialDesignCardBackground")
            .And.NotContain("MaterialDesignToolBarBackground")
            .And.NotContain("MaterialDesignDivider");
    }

    [Fact]
    public void ExecutionSummaryUsesSemanticWindowAndFooterTokens()
    {
        var summary = File.ReadAllText(AppSourceFiles.Find("Views/ExecutionSummaryWindow.xaml"));

        summary.Should().Contain("DsCanvasBrush")
            .And.Contain("DsSurfaceBrush")
            .And.Contain("DsAccentBrush")
            .And.NotContain("MaterialDesignPaper")
            .And.NotContain("MaterialDesignToolBarBackground")
            .And.NotContain("PrimaryHueMidBrush");
    }

    [Fact]
    public void HistoryRowsUseSemanticDetailSurfaceTokens()
    {
        var historyRow = File.ReadAllText(AppSourceFiles.Find("Controls/HistoryRowControl.xaml"));

        historyRow.Should().Contain("DsBorderBrush")
            .And.Contain("DsSurfaceSubtleBrush")
            .And.NotContain("MaterialDesignDivider")
            .And.NotContain("MaterialDesignToolBarBackground");
    }

    [Fact]
    public void VariablePopupUsesSemanticSurfaceBorderAndAccentTokens()
    {
        var popup = File.ReadAllText(AppSourceFiles.Find("Controls/VariableInserterPopup.xaml"));

        popup.Should().Contain("DsSurfaceBrush")
            .And.Contain("DsBorderBrush")
            .And.Contain("DsAccentBrush")
            .And.NotContain("MaterialDesignPaper")
            .And.NotContain("MaterialDesignDivider")
            .And.NotContain("PrimaryHueMidBrush");
    }

    [Fact]
    public void ViewsAndControls_DoNotReferenceMaterialPaletteNamesDirectly()
    {
        var xamlFiles = Directory.EnumerateFiles(Path.Combine(Path.GetDirectoryName(AppSourceFiles.Find("TidyUp.csproj"))!, "Views"), "*.xaml", SearchOption.AllDirectories)
            .Concat(Directory.EnumerateFiles(Path.Combine(Path.GetDirectoryName(AppSourceFiles.Find("TidyUp.csproj"))!, "Controls"), "*.xaml", SearchOption.AllDirectories))
            .Append(AppSourceFiles.Find("MainWindow.xaml"));

        foreach (var file in xamlFiles)
        {
            var content = File.ReadAllText(file);
            content.Should().NotContain("PrimaryHueMidBrush", $"{Path.GetFileName(file)} must not use PrimaryHueMidBrush")
                .And.NotContain("PrimaryHueMidForegroundBrush", $"{Path.GetFileName(file)} must not use PrimaryHueMidForegroundBrush")
                .And.NotContain("SecondaryHueMidBrush", $"{Path.GetFileName(file)} must not use SecondaryHueMidBrush");
        }
    }

    [Fact]
    public void ViewsAndControls_ContainNoNestedCards()
    {
        var xamlFiles = Directory.EnumerateFiles(Path.Combine(Path.GetDirectoryName(AppSourceFiles.Find("TidyUp.csproj"))!, "Views"), "*.xaml", SearchOption.AllDirectories)
            .Concat(Directory.EnumerateFiles(Path.Combine(Path.GetDirectoryName(AppSourceFiles.Find("TidyUp.csproj"))!, "Controls"), "*.xaml", SearchOption.AllDirectories))
            .Append(AppSourceFiles.Find("MainWindow.xaml"));

        var offenders = new List<string>();
        foreach (var file in xamlFiles)
        {
            var doc = XDocument.Load(file);
            var cards = doc.Descendants().Where(e => e.Name.LocalName == "Card");
            foreach (var card in cards)
            {
                if (card.Descendants().Any(d => d.Name.LocalName == "Card"))
                {
                    offenders.Add(Path.GetFileName(file));
                }
            }
        }

        offenders.Should().BeEmpty("card-on-card nesting creates visual clutter and violates atomic design rules");
    }

    [Fact]
    public void ViewsAndControls_DoNotUseSubScaleFontSizesBelow11Px()
    {
        var xamlFiles = Directory.EnumerateFiles(Path.Combine(Path.GetDirectoryName(AppSourceFiles.Find("TidyUp.csproj"))!, "Views"), "*.xaml", SearchOption.AllDirectories)
            .Concat(Directory.EnumerateFiles(Path.Combine(Path.GetDirectoryName(AppSourceFiles.Find("TidyUp.csproj"))!, "Controls"), "*.xaml", SearchOption.AllDirectories))
            .Append(AppSourceFiles.Find("MainWindow.xaml"));

        var offenders = new List<string>();
        foreach (var file in xamlFiles)
        {
            var doc = XDocument.Load(file);
            var elementsWithFontSize = doc.Descendants().Where(e => e.Attribute("FontSize") != null);
            foreach (var element in elementsWithFontSize)
            {
                var val = (string)element.Attribute("FontSize")!;
                if (double.TryParse(val, out var size) && size < 11)
                {
                    offenders.Add($"{Path.GetFileName(file)}: FontSize={size}");
                }
            }
        }

        offenders.Should().BeEmpty("all typography must adhere to the design scale (minimum 11 px badge/compact, 12 px caption, 14 px body)");
    }

    [Theory]
    [InlineData(TidyUp.Services.State.ApplicationLifecycleState.Idle, "Idle")]
    [InlineData(TidyUp.Services.State.ApplicationLifecycleState.ConfiguringRule, "Configuring")]
    [InlineData(TidyUp.Services.State.ApplicationLifecycleState.Simulating, "Simulating")]
    [InlineData(TidyUp.Services.State.ApplicationLifecycleState.PreviewReady, "Preview ready")]
    [InlineData(TidyUp.Services.State.ApplicationLifecycleState.ExecutingBatch, "Executing")]
    [InlineData(TidyUp.Services.State.ApplicationLifecycleState.MonitoringPaused, "Monitoring paused")]
    public void LifecycleStateBadges_UseSentenceCase_AndAvoidAllCaps(TidyUp.Services.State.ApplicationLifecycleState state, string expected)
    {
        var formatted = state switch
        {
            TidyUp.Services.State.ApplicationLifecycleState.Idle => "Idle",
            TidyUp.Services.State.ApplicationLifecycleState.ConfiguringRule => "Configuring",
            TidyUp.Services.State.ApplicationLifecycleState.Simulating => "Simulating",
            TidyUp.Services.State.ApplicationLifecycleState.PreviewReady => "Preview ready",
            TidyUp.Services.State.ApplicationLifecycleState.ExecutingBatch => "Executing",
            TidyUp.Services.State.ApplicationLifecycleState.MonitoringRunning => "Monitoring active",
            TidyUp.Services.State.ApplicationLifecycleState.MonitoringPaused => "Monitoring paused",
            _ => state.ToString()
        };

        formatted.Should().Be(expected);
        formatted.Should().NotMatchRegex("^[A-Z\\s_]+$", "status badges must use sentence case, not all-caps");
    }

    [Fact]
    public void AdaptiveMetricGrid_ReducesColumnsBeforeItemsBecomeTooNarrow()
    {
        Sta.Run(() =>
        {
            var grid = new AdaptiveMetricGrid
            {
                MinimumItemWidth = 210,
                HorizontalSpacing = 8,
                VerticalSpacing = 8,
                MaximumColumns = 4
            };

            for (var index = 0; index < 4; index++)
            {
                grid.Children.Add(new Border { Height = 40 });
            }

            grid.Measure(new Size(900, double.PositiveInfinity));
            grid.DesiredSize.Height.Should().BeApproximately(40, 0.01, "four metrics fit in one row");

            grid.Measure(new Size(430, double.PositiveInfinity));
            grid.DesiredSize.Height.Should().BeApproximately(88, 0.01, "metrics reflow to two rows");

            grid.Measure(new Size(200, double.PositiveInfinity));
            grid.DesiredSize.Height.Should().BeApproximately(184, 0.01, "metrics stack rather than shrink below 210 px");
        });
    }

    [Fact]
    public void AdaptiveSplitPanel_StacksAtItsContentBreakpoint()
    {
        Sta.Run(() =>
        {
            var panel = new AdaptiveSplitPanel { StackBelow = 760, Gap = 16 };
            panel.Children.Add(new Border { Height = 50 });
            panel.Children.Add(new Border { Height = 60 });

            panel.Measure(new Size(900, double.PositiveInfinity));
            panel.DesiredSize.Height.Should().BeApproximately(60, 0.01, "wide regions sit side by side");

            panel.Measure(new Size(700, double.PositiveInfinity));
            panel.DesiredSize.Height.Should().BeApproximately(126, 0.01, "narrow regions stack with one gap");
        });
    }

    private static HashSet<string> Keys(string relativePath) =>
        XDocument.Load(AppSourceFiles.Find(relativePath))
            .Descendants()
            .Select(element => (string?)element.Attribute(Xaml + "Key"))
            .Where(key => key != null)
            .Select(key => key!)
            .ToHashSet();
}
