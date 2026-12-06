using Library.Core;
using Library.Server.Data;
using Library.Server.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
namespace Library.Server.Controllers;

[ApiController, Authorize(Roles = Roles.Staff), Route("api/reports")]
public class ReportsApiController(IReportService reports) : ControllerBase
{
    /// <summary>Builds the complete report data set shared by the dashboard and export actions.</summary>
    [HttpGet("statistics")]
    public async Task<ActionResult<StatisticsVm>> BuildLoanStatisticsAsync(DateTime? from, DateTime? to)
    {
        var start = from ?? DateTime.UnixEpoch;
        var end = to ?? DateTime.Today;
        return Ok(await reports.BuildLoanStatisticsAsync(start, end));
    }
    /// <summary>Returns current library summary and fee/fine totals.</summary>
    [HttpGet("dashboard")] public async Task<ActionResult<DashboardDto>> Dashboard(DateOnly? from, DateOnly? to)
        => Ok(await reports.GetDashboardAsync(from, to));
    /// <summary>Returns monthly loan counts for a date range.</summary>
    [HttpGet("monthly-borrows")] public async Task<ActionResult<List<MonthlyBorrowDto>>> Monthly(DateOnly? from, DateOnly? to)
        => Ok(await reports.GetMonthlyBorrowsAsync(from, to));
    /// <summary>Returns the most borrowed books for a selected period.</summary>
    [HttpGet("top-books")] public async Task<ActionResult<List<ReportRankDto>>> TopBooks(DateOnly? from, DateOnly? to)
        => Ok(await reports.GetTopBooksAsync(from, to));
    /// <summary>Returns the most active readers for a selected period.</summary>
    [HttpGet("top-readers")] public async Task<ActionResult<List<ReportRankDto>>> TopReaders(DateOnly? from, DateOnly? to)
        => Ok(await reports.GetTopReadersAsync(from, to));
    /// <summary>Returns a filterable list of active overdue loans.</summary>
    [HttpGet("overdue")] public async Task<ActionResult<Page<LoanDto>>> Overdue(DateOnly? from, DateOnly? to, int page = 1)
        => Ok(await reports.GetOverdueAsync(from, to, page));
    /// <summary>Exports the report sheets as an Excel workbook for the Windows Forms client.</summary>
    [HttpGet("export.xlsx")] public async Task<IActionResult> ExportExcelAsync(DateTime? from, DateTime? to)
    {
        var start = from ?? DateTime.UnixEpoch;
        var end = to ?? DateTime.Today;
        var workbook = await reports.ExportExcelAsync(start, end);
        return File(workbook, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "bao-cao-thu-vien.xlsx");
    }
    /// <summary>Exports a compact statistics summary as a downloadable CSV file.</summary>
    [HttpGet("export.csv")] public async Task<IActionResult> ExportCsvAsync(DateTime? from, DateTime? to)
    {
        var content = await reports.ExportCsvAsync(from, to);
        return File(content,
            "text/csv; charset=utf-8", "bao-cao-thu-vien.csv");
    }
}

