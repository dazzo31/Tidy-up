using TidyUp.Services.Diagnostics;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using TidyUp.Data.Entities;
using TidyUp.Data.Repositories;

namespace TidyUp.ViewModels;

public partial class LogsViewModel : ObservableObject
{
    private readonly IActionLogRepository _logRepository;
    private readonly IOperationTelemetryService? _telemetryService;

    [ObservableProperty]
    private ObservableCollection<ActionLogEntity> _logs = new();

    [ObservableProperty]
    private ObservableCollection<string> _availableStatuses = ["All", "Success", "Warning", "Error"];

    [ObservableProperty]
    private ObservableCollection<string> _availableRules = ["All Rules"];

    [ObservableProperty]
    private string _selectedStatus = "All";

    [ObservableProperty]
    private string _selectedRule = "All Rules";

    [ObservableProperty]
    private DateTime _startDate = DateTime.Today.AddDays(-7);

    [ObservableProperty]
    private DateTime _endDate = DateTime.Today;

    [ObservableProperty]
    private string _searchText = "";

    [ObservableProperty]
    private string _statusMessage = "";

    [ObservableProperty]
    private string _errorMessage = "";

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private int _totalCount;

    [ObservableProperty]
    private int _successCount;

    [ObservableProperty]
    private int _errorCount;

    [ObservableProperty]
    private int _warningCount;

    /// <summary>Gets the current retention policy without coupling diagnostics to the Settings view.</summary>
    public Func<int> RetentionDaysProvider { get; set; } = () => 30;

    /// <summary>Allows the destructive retention action to be verified without a UI dialog.</summary>
    public Func<string, string, bool> ConfirmDeleteHandler { get; set; } = DefaultConfirmDelete;

    public LogsViewModel(
        IActionLogRepository logRepository,
        IOperationTelemetryService? telemetryService = null)
    {
        _logRepository = logRepository;
        _telemetryService = telemetryService;

        if (_telemetryService != null)
        {
            _telemetryService.OperationExecuted += OnOperationExecuted;
        }
    }

    private void OnOperationExecuted(object? sender, OperationTelemetryEvent e)
    {
        void Update()
        {
            TotalCount++;
            if (e.Outcome == "Success") SuccessCount++;
            else if (e.Outcome == "Warning") WarningCount++;
            else if (e.Outcome == "Error") ErrorCount++;

            if (!string.IsNullOrWhiteSpace(e.RuleName) && !AvailableRules.Contains(e.RuleName))
            {
                AvailableRules.Add(e.RuleName);
            }

            bool matchesStatus = SelectedStatus == "All" || string.Equals(SelectedStatus, e.Outcome, StringComparison.OrdinalIgnoreCase);
            bool matchesRule = SelectedRule == "All Rules" || string.Equals(SelectedRule, e.RuleName, StringComparison.OrdinalIgnoreCase);
            bool matchesSearch = string.IsNullOrWhiteSpace(SearchText) ||
                                 e.RuleName.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                                 e.SourcePath.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                                 e.ActionType.Contains(SearchText, StringComparison.OrdinalIgnoreCase);

            if (matchesStatus && matchesRule && matchesSearch)
            {
                Logs.Insert(0, new ActionLogEntity
                {
                    Id = e.ActionId,
                    Timestamp = e.Timestamp,
                    RuleId = e.RuleId ?? Guid.Empty,
                    RuleName = string.IsNullOrWhiteSpace(e.RuleName) ? "Manual / System" : e.RuleName,
                    FilePath = e.SourcePath,
                    ActionPerformed = e.ActionType,
                    ResultPath = e.TargetPath,
                    Status = e.Outcome,
                    ErrorMessage = e.ErrorMessage
                });
            }
        }

        if (System.Windows.Application.Current?.Dispatcher is { } dispatcher && !dispatcher.CheckAccess())
        {
            dispatcher.InvokeAsync(Update);
        }
        else
        {
            Update();
        }
    }

    [RelayCommand]
    private async Task LoadLogsAsync()
    {
        IsLoading = true;
        ErrorMessage = "";
        try
        {
            StatusMessage = "Loading logs...";

            // Load statistics via efficient COUNT queries
            var stats = await _logRepository.GetStatisticsAsync();
            TotalCount = stats.Total;
            SuccessCount = stats.Success;
            ErrorCount = stats.Error;
            WarningCount = stats.Warning;

            // Update available rules dropdown
            AvailableRules.Clear();
            AvailableRules.Add("All Rules");
            var ruleNames = await _logRepository.GetDistinctRuleNamesAsync();
            foreach (var ruleName in ruleNames)
            {
                AvailableRules.Add(ruleName);
            }

            // Load filtered results from database
            await ApplyFiltersAsync();

            StatusMessage = $"Loaded {TotalCount} log entries";
        }
        catch (Exception ex)
        {
            ErrorMessage = "Unable to load diagnostics. Check the application data store and try again.";
            StatusMessage = $"Error loading logs: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task ApplyFiltersAsync()
    {
        IsLoading = true;
        ErrorMessage = "";
        try
        {
            if (StartDate.Date > EndDate.Date)
            {
                StatusMessage = "The start date must be on or before the end date.";
                return;
            }

            // The UI presents dates, not timestamps. Query the entire selected end day without
            // showing users an artificial future date in the picker.
            var inclusiveEndDate = EndDate.Date.AddDays(1).AddTicks(-1);
            var filtered = await _logRepository.GetFilteredAsync(
                status: SelectedStatus,
                ruleName: SelectedRule,
                startDate: StartDate,
                endDate: inclusiveEndDate,
                searchText: string.IsNullOrWhiteSpace(SearchText) ? null : SearchText);

            Logs.Clear();
            foreach (var log in filtered)
            {
                Logs.Add(log);
            }

            StatusMessage = $"Showing {Logs.Count} of {TotalCount} log entries";
        }
        catch (Exception ex)
        {
            ErrorMessage = "Unable to apply diagnostic filters. Try again.";
            StatusMessage = $"Error applying filters: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task ClearFiltersAsync()
    {
        SelectedStatus = "All";
        SelectedRule = "All Rules";
        StartDate = DateTime.Today.AddDays(-7);
        EndDate = DateTime.Today;
        SearchText = "";
        await ApplyFiltersAsync();
    }

    [RelayCommand]
    private async Task ExportToCsvAsync()
    {
        try
        {
            var dialog = new SaveFileDialog
            {
                Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
                DefaultExt = "csv",
                FileName = $"tidyup-logs-{DateTime.Now:yyyy-MM-dd}.csv"
            };

            if (dialog.ShowDialog() == true)
            {
                StatusMessage = "Exporting to CSV...";

                var csv = new StringBuilder();
                csv.AppendLine("Timestamp,Rule Name,File Path,Action,Result Path,Status,Error Message");

                foreach (var log in Logs)
                {
                    csv.AppendLine($"\"{log.Timestamp:yyyy-MM-dd HH:mm:ss}\"," +
                                  $"\"{EscapeCsv(log.RuleName)}\"," +
                                  $"\"{EscapeCsv(log.FilePath)}\"," +
                                  $"\"{EscapeCsv(log.ActionPerformed)}\"," +
                                  $"\"{EscapeCsv(log.ResultPath ?? "")}\"," +
                                  $"\"{log.Status}\"," +
                                  $"\"{EscapeCsv(log.ErrorMessage ?? "")}\"");
                }

                await File.WriteAllTextAsync(dialog.FileName, csv.ToString());
                StatusMessage = $"Exported {Logs.Count} entries to {Path.GetFileName(dialog.FileName)}";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error exporting: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task DeleteOldLogsAsync()
    {
        try
        {
            var retentionDays = Math.Max(1, RetentionDaysProvider());
            var cutoffDate = DateTime.UtcNow.AddDays(-retentionDays);
            var displayCutoff = cutoffDate.ToLocalTime().ToString("D");

            if (!ConfirmDeleteHandler(
                    $"Delete diagnostic entries older than {displayCutoff} ({retentionDays} day retention)?\n\nThis cannot be undone.",
                    "Delete old diagnostics"))
            {
                StatusMessage = "Delete old diagnostics cancelled";
                return;
            }

            StatusMessage = "Deleting old logs...";

            await _logRepository.DeleteOlderThanAsync(cutoffDate);
            await LoadLogsAsync();

            StatusMessage = $"Deleted diagnostics older than {displayCutoff}";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error deleting logs: {ex.Message}";
        }
    }

    private static bool DefaultConfirmDelete(string message, string title) =>
        System.Windows.MessageBox.Show(
            message,
            title,
            System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Warning) == System.Windows.MessageBoxResult.Yes;

    [RelayCommand]
    private async Task ClearAllLogsAsync()
    {
        try
        {
            var result = System.Windows.MessageBox.Show(
                "Are you sure you want to delete ALL log entries?\n\nThis action cannot be undone.",
                "Clear All Logs",
                System.Windows.MessageBoxButton.YesNo,
                System.Windows.MessageBoxImage.Warning);

            if (result != System.Windows.MessageBoxResult.Yes)
            {
                StatusMessage = "Clear cancelled";
                return;
            }

            StatusMessage = "Clearing all logs...";

            await _logRepository.DeleteAllAsync();
            await LoadLogsAsync();

            StatusMessage = "All logs cleared";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error clearing logs: {ex.Message}";
        }
    }

    private static string EscapeCsv(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return "";

        return value.Replace("\"", "\"\"");
    }

}
