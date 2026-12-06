using Library.Core;

namespace Library.Desktop.Services;

/// <summary>Typed HTTP client for the statistics and Excel export sequence in the PRD.</summary>
public sealed class ReportApiClient(LibraryApiClient api) : ApiClientBase(api)
{
    /// <summary>Loads the report summary and detail rows for the selected date range.</summary>
    public Task<StatisticsVm> BuildLoanStatisticsAsync(DateTime fromDate, DateTime toDate)
        => Api.GetAsync<StatisticsVm>($"api/reports/statistics?from={fromDate:yyyy-MM-dd}&to={toDate:yyyy-MM-dd}");

    /// <summary>Downloads the multi-sheet Excel workbook for the selected date range.</summary>
    public Task<byte[]> ExportExcelAsync(DateTime fromDate, DateTime toDate)
        => Api.DownloadAsync($"api/reports/export.xlsx?from={fromDate:yyyy-MM-dd}&to={toDate:yyyy-MM-dd}");

    /// <summary>Downloads a comma-separated report for the selected range.</summary>
    public Task<byte[]> ExportCsvAsync(DateTime fromDate, DateTime toDate)
        => Api.DownloadAsync($"api/reports/export.csv?from={fromDate:yyyy-MM-dd}&to={toDate:yyyy-MM-dd}");
}
