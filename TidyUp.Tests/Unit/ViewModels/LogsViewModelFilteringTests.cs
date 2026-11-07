using FluentAssertions;
using Moq;
using TidyUp.Data.Entities;
using TidyUp.Data.Repositories;
using TidyUp.ViewModels;

namespace TidyUp.Tests.Unit.ViewModels;

public class LogsViewModelFilteringTests
{
    private readonly Mock<IActionLogRepository> _repository = new();

    [Fact]
    public async Task ApplyFilters_UsesTheWholeSelectedEndDay()
    {
        _repository.Setup(repository => repository.GetFilteredAsync(
                It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<DateTime?>(), It.IsAny<DateTime?>(), It.IsAny<string?>(), 1000))
            .ReturnsAsync(new List<ActionLogEntity>());

        var viewModel = new LogsViewModel(_repository.Object)
        {
            StartDate = new DateTime(2026, 11, 1),
            EndDate = new DateTime(2026, 11, 4)
        };

        await viewModel.ApplyFiltersCommand.ExecuteAsync(null);

        _repository.Verify(repository => repository.GetFilteredAsync(
            "All",
            "All Rules",
            new DateTime(2026, 11, 1),
            new DateTime(2026, 11, 4).AddDays(1).AddTicks(-1),
            null,
            1000), Times.Once);
    }

    [Fact]
    public async Task ApplyFilters_WithAnInvalidDateRange_DoesNotQueryTheRepository()
    {
        var viewModel = new LogsViewModel(_repository.Object)
        {
            StartDate = new DateTime(2026, 11, 5),
            EndDate = new DateTime(2026, 11, 4)
        };

        await viewModel.ApplyFiltersCommand.ExecuteAsync(null);

        viewModel.StatusMessage.Should().Be("The start date must be on or before the end date.");
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public void EditingFilters_DoesNotQueryUntilApplyIsRequested()
    {
        var viewModel = new LogsViewModel(_repository.Object);

        viewModel.SelectedStatus = "Error";
        viewModel.SelectedRule = "Photos";
        viewModel.SearchText = "permission denied";
        viewModel.StartDate = new DateTime(2026, 10, 30);
        viewModel.EndDate = new DateTime(2026, 11, 4);

        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task DeleteOldLogs_UsesConfiguredRetentionAndRequiresConfirmation()
    {
        var viewModel = new LogsViewModel(_repository.Object)
        {
            RetentionDaysProvider = () => 14,
            ConfirmDeleteHandler = (_, _) => true
        };

        await viewModel.DeleteOldLogsCommand.ExecuteAsync(null);

        _repository.Verify(repository => repository.DeleteOlderThanAsync(
            It.Is<DateTime>(cutoff => cutoff <= DateTime.UtcNow.AddDays(-14).AddSeconds(1) && cutoff >= DateTime.UtcNow.AddDays(-14).AddSeconds(-1))), Times.Once);
    }
}
