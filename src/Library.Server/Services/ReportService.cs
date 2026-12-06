using Library.Core;
using Library.Server.Data;
using Microsoft.EntityFrameworkCore;
using System.IO.Compression;
using System.Xml.Linq;

namespace Library.Server.Services;

/// <summary>Builds the library reports and exports them in a small, dependency-free XLSX workbook.</summary>
public sealed class ReportService(LibraryDbContext db, IBusinessClock clock, IBorrowService borrowing, IReservationService reservations) : IReportService
{
    private static readonly XNamespace SheetNs = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace RelNs = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace PackageRelNs = "http://schemas.openxmlformats.org/package/2006/relationships";
    private static readonly XNamespace ContentNs = "http://schemas.openxmlformats.org/package/2006/content-types";

    /// <summary>Collects the summary and ranking data used by the staff reports page.</summary>
    public async Task<LibraryReportData> BuildLoanStatisticsAsync(DateOnly? from, DateOnly? to)
    {
        if (from > to) throw new BusinessException("DATE_RANGE", "Ngày bắt đầu phải trước hoặc bằng ngày kết thúc.");
        var dashboard = await GetDashboardAsync(from, to);
        var monthly = await GetMonthlyBorrowsAsync(from, to);
        var topBooks = await GetTopBooksAsync(from, to);
        var topReaders = await GetTopReadersAsync(from, to);
        var overduePage = await GetOverdueAsync(from, to, 1);
        var overdue = new List<LoanDto>(overduePage.Items);
        var pageCount = (int)Math.Ceiling(overduePage.Total / (double)overduePage.Size);
        for (var page = 2; page <= pageCount; page++)
            overdue.AddRange((await GetOverdueAsync(from, to, page)).Items);

        return new LibraryReportData(dashboard, monthly, topBooks, topReaders, overdue);
    }

    /// <summary>Builds the report from the DateTime range shown in the PRD signature table.</summary>
    public async Task<StatisticsVm> BuildLoanStatisticsAsync(DateTime from, DateTime to)
    {
        if (from.Date > to.Date) throw new BusinessException("DATE_RANGE", "Ngày bắt đầu phải trước hoặc bằng ngày kết thúc.");
        var report = await BuildLoanStatisticsAsync(DateOnly.FromDateTime(from), DateOnly.FromDateTime(to));
        return new StatisticsVm(report.Dashboard, report.Monthly, report.TopBooks, report.TopReaders, report.Overdue);
    }

    /// <summary>Returns the dashboard panel for the selected date range.</summary>
    public async Task<DashboardDto> GetDashboardAsync(DateOnly? from, DateOnly? to)
    {
        if (from > to) throw new BusinessException("DATE_RANGE", "Ngày bắt đầu phải trước hoặc bằng ngày kết thúc.");
        // Keep the existing expiry side effects in their owning services before taking the snapshot.
        await borrowing.BorrowRequestsAsync();
        await reservations.GetReservationsAsync(null);

        var readerRole = await db.Roles.SingleAsync(role => role.Name == Roles.Reader);
        var fineQuery = db.Fines.AsNoTracking().AsQueryable();
        var feeQuery = db.ReaderFees.AsNoTracking().AsQueryable();
        if (from.HasValue)
        {
            var start = from.Value.ToDateTime(TimeOnly.MinValue).AddHours(-7);
            fineQuery = fineQuery.Where(row => row.CreatedAt >= start || (row.PaidAt.HasValue && row.PaidAt >= start));
            feeQuery = feeQuery.Where(row => row.CreatedAt >= start || (row.PaidAt.HasValue && row.PaidAt >= start));
        }
        if (to.HasValue)
        {
            var end = to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue).AddHours(-7);
            fineQuery = fineQuery.Where(row => row.CreatedAt < end || (row.PaidAt.HasValue && row.PaidAt < end));
            feeQuery = feeQuery.Where(row => row.CreatedAt < end || (row.PaidAt.HasValue && row.PaidAt < end));
        }

        return new DashboardDto(await db.Books.CountAsync(), await db.Copies.CountAsync(),
            await db.UserRoles.CountAsync(row => row.RoleId == readerRole.Id),
            await db.LoanItems.CountAsync(row => row.Status == "ON_LOAN"),
            await db.BorrowRequests.CountAsync(row => row.Status == "PENDING" && row.ExpiresAt > clock.UtcNow),
            await db.Reservations.CountAsync(row => row.Status == "WAITING" || row.Status == "READY"),
            await fineQuery.Where(row => !row.Paid).SumAsync(row => (decimal?)row.Amount) ?? 0,
            await fineQuery.Where(row => row.Paid && (!from.HasValue || row.PaidAt >= from.Value.ToDateTime(TimeOnly.MinValue).AddHours(-7))
                && (!to.HasValue || row.PaidAt < to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue).AddHours(-7))).SumAsync(row => (decimal?)row.Amount) ?? 0,
            await feeQuery.Where(row => !row.Paid).SumAsync(row => (decimal?)row.Amount) ?? 0,
            await feeQuery.Where(row => row.Paid && (!from.HasValue || row.PaidAt >= from.Value.ToDateTime(TimeOnly.MinValue).AddHours(-7))
                && (!to.HasValue || row.PaidAt < to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue).AddHours(-7))).SumAsync(row => (decimal?)row.Amount) ?? 0);
    }

    /// <summary>Returns monthly official loans for the selected date window.</summary>
    public async Task<List<MonthlyBorrowDto>> GetMonthlyBorrowsAsync(DateOnly? from, DateOnly? to)
    {
        if (from > to) throw new BusinessException("DATE_RANGE", "Ngày bắt đầu phải trước hoặc bằng ngày kết thúc.");
        var query = db.Loans.AsNoTracking().AsQueryable();
        if (from.HasValue) query = query.Where(row => row.CreatedAt >= from.Value.ToDateTime(TimeOnly.MinValue).AddHours(-7));
        if (to.HasValue) query = query.Where(row => row.CreatedAt < to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue).AddHours(-7));
        var dates = await query.Select(row => row.CreatedAt).ToListAsync();
        return dates.Select(date => date.AddHours(7)).GroupBy(date => new { date.Year, date.Month })
            .Select(group => new MonthlyBorrowDto(group.Key.Year, group.Key.Month, group.Count()))
            .OrderBy(row => row.Year).ThenBy(row => row.Month).ToList();
    }

    /// <summary>Returns the ten most borrowed book titles during a selected period.</summary>
    public async Task<List<ReportRankDto>> GetTopBooksAsync(DateOnly? from, DateOnly? to)
    {
        if (from > to) throw new BusinessException("DATE_RANGE", "Ngày bắt đầu phải trước hoặc bằng ngày kết thúc.");
        var query = db.LoanItems.AsNoTracking().AsQueryable();
        if (from.HasValue) query = query.Where(row => row.Loan.CreatedAt >= from.Value.ToDateTime(TimeOnly.MinValue).AddHours(-7));
        if (to.HasValue) query = query.Where(row => row.Loan.CreatedAt < to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue).AddHours(-7));
        var rankings = await query.GroupBy(row => row.BookCopy.Book.Title)
            .Select(group => new { Name = group.Key, Count = group.Count() })
            .OrderByDescending(row => row.Count).ThenBy(row => row.Name).Take(10).ToListAsync();
        return rankings.Select(row => new ReportRankDto(row.Name, row.Count)).ToList();
    }

    /// <summary>Returns the ten readers with the most borrowed copies during a selected period.</summary>
    public async Task<List<ReportRankDto>> GetTopReadersAsync(DateOnly? from, DateOnly? to)
    {
        if (from > to) throw new BusinessException("DATE_RANGE", "Ngày bắt đầu phải trước hoặc bằng ngày kết thúc.");
        var query = db.LoanItems.AsNoTracking().AsQueryable();
        if (from.HasValue) query = query.Where(row => row.Loan.CreatedAt >= from.Value.ToDateTime(TimeOnly.MinValue).AddHours(-7));
        if (to.HasValue) query = query.Where(row => row.Loan.CreatedAt < to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue).AddHours(-7));
        var counts = await query.GroupBy(row => row.Loan.ReaderId)
            .Select(group => new { ReaderId = group.Key, Count = group.Count() })
            .OrderByDescending(row => row.Count).Take(10).ToListAsync();
        var readerIds = counts.Select(row => row.ReaderId).ToArray();
        var names = await db.Users.AsNoTracking().Where(user => readerIds.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id, user => user.FullName);
        return counts.Select(row => new ReportRankDto(names.GetValueOrDefault(row.ReaderId, row.ReaderId), row.Count)).ToList();
    }

    /// <summary>Returns one page of active overdue loans.</summary>
    public Task<Page<LoanDto>> GetOverdueAsync(DateOnly? from, DateOnly? to, int page)
        => borrowing.QueryAsync(null, true, true, from, to, page);
    /// <summary>Creates an Excel workbook with summary, monthly, ranking, and overdue sheets.</summary>
    public async Task<byte[]> ExportExcelAsync(DateOnly? from, DateOnly? to)
    {
        var data = await BuildLoanStatisticsAsync(from, to);
        var sheets = new (string Name, string[][] Rows)[]
        {
            ("Tong quan", SummaryRows(data.Dashboard)),
            ("Luot muon", MonthlyRows(data.Monthly)),
            ("Sach muon nhieu", RankingRows("Dau sach", data.TopBooks)),
            ("Doc gia tich cuc", RankingRows("Doc gia", data.TopReaders)),
            ("Sach qua han", OverdueRows(data.Overdue))
        };
        return CreateWorkbook(sheets);
    }

    /// <summary>Exports an XLSX workbook using the DateTime signature in the PRD.</summary>
    public Task<byte[]> ExportExcelAsync(DateTime from, DateTime to)
        => ExportExcelAsync(DateOnly.FromDateTime(from), DateOnly.FromDateTime(to));

    /// <summary>Exports report rows as UTF-8 CSV for spreadsheet programs.</summary>
    public async Task<byte[]> ExportCsvAsync(DateTime? from, DateTime? to)
    {
        var start = from ?? DateTime.UnixEpoch;
        var end = to ?? DateTime.Today;
        var data = await BuildLoanStatisticsAsync(start, end);
        var lines = new List<string> { "Loai,ChiTiet,SoLuong", $"Tong quan,Đầu sách,{data.Dashboard.BookCount}",
            $"Tong quan,Bản sao,{data.Dashboard.CopyCount}", $"Tong quan,Độc giả,{data.Dashboard.ReaderCount}",
            $"Tong quan,Sách đang mượn,{data.Dashboard.OnLoanCount}", $"Tài chính,Phạt đã thu,{data.Dashboard.PaidFineTotal}",
            $"Tài chính,Phạt còn nợ,{data.Dashboard.UnpaidFineTotal}", $"Tài chính,Phí thẻ đã thu,{data.Dashboard.PaidFeeTotal}",
            $"Tài chính,Phí thẻ còn nợ,{data.Dashboard.UnpaidFeeTotal}", "Lượt mượn,Tháng,SoLuong" };
        lines.AddRange(data.Monthly.Select(row => $"Lượt mượn,{row.Year:D4}-{row.Month:D2},{row.LoanCount}"));
        lines.Add("SachMuonNhieu,TenSach,SoLuot");
        lines.AddRange(data.TopBooks.Select(row => $"Sách mượn nhiều,\"{row.Name.Replace("\"", "\"\"")}\",{row.Count}"));
        lines.Add("DocGiaMuonNhieu,TenDocGia,SoLuot");
        lines.AddRange(data.TopReaders.Select(row => $"Độc giả mượn nhiều,\"{row.Name.Replace("\"", "\"\"")}\",{row.Count}"));
        lines.Add("SachQuaHan,MaPhieu,BanSao,DocGia,HanTra");
        lines.AddRange(data.Overdue.Select(row => $"Sách quá hạn,{row.LoanId},{row.CopyCode},\"{row.ReaderName.Replace("\"", "\"\"")}\",{row.DueDate:yyyy-MM-dd}"));
        return System.Text.Encoding.UTF8.GetPreamble()
            .Concat(System.Text.Encoding.UTF8.GetBytes(string.Join("\r\n", lines))).ToArray();
    }

    /// <summary>Creates the overview sheet rows from the current dashboard totals.</summary>
    private static string[][] SummaryRows(DashboardDto d) =>
    [
        ["Chi tieu", "Gia tri"],
        ["Dau sach", d.BookCount.ToString()],
        ["Ban sao", d.CopyCount.ToString()],
        ["Doc gia", d.ReaderCount.ToString()],
        ["Dang muon", d.OnLoanCount.ToString()],
        ["Yeu cau muon cho", d.PendingBorrowRequests.ToString()],
        ["Dat truoc cho", d.WaitingReservations.ToString()],
        ["Tien phat da thu", d.PaidFineTotal.ToString("0.##")],
        ["Tien phat con no", d.UnpaidFineTotal.ToString("0.##")],
        ["Phi the da thu", d.PaidFeeTotal.ToString("0.##")],
        ["Phi the con no", d.UnpaidFeeTotal.ToString("0.##")]
    ];

    /// <summary>Creates the monthly circulation sheet rows.</summary>
    private static string[][] MonthlyRows(List<MonthlyBorrowDto> rows) =>
        new[] { new[] { "Nam", "Thang", "Luot muon" } }
            .Concat(rows.Select(x => new[] { x.Year.ToString(), x.Month.ToString(), x.LoanCount.ToString() })).ToArray();

    /// <summary>Creates a ranking sheet for books or readers.</summary>
    private static string[][] RankingRows(string nameColumn, List<ReportRankDto> rows) =>
        new[] { new[] { nameColumn, "So luot" } }
            .Concat(rows.Select(x => new[] { x.Name, x.Count.ToString() })).ToArray();

    /// <summary>Creates the overdue-loan sheet rows.</summary>
    private static string[][] OverdueRows(List<LoanDto> rows) =>
        new[] { new[] { "Ma phieu", "Ma ban sao", "Dau sach", "Doc gia", "Han tra", "So ngay qua han" } }
            .Concat(rows.Select(x => new[] { x.LoanId.ToString(), x.CopyCode, x.Title, x.ReaderName,
                x.DueDate.ToString("yyyy-MM-dd"), x.DaysOverdue.ToString() })).ToArray();

    /// <summary>Packages worksheet XML files into a valid Open XML workbook container.</summary>
    private static byte[] CreateWorkbook((string Name, string[][] Rows)[] sheets)
    {
        using var output = new MemoryStream();
        using (var archive = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
        {
            WriteXml(archive, "[Content_Types].xml", new XDocument(
                new XElement(ContentNs + "Types",
                    new XElement(ContentNs + "Default", new XAttribute("Extension", "rels"), new XAttribute("ContentType", "application/vnd.openxmlformats-package.relationships+xml")),
                    new XElement(ContentNs + "Default", new XAttribute("Extension", "xml"), new XAttribute("ContentType", "application/xml")),
                    new XElement(ContentNs + "Override", new XAttribute("PartName", "/xl/workbook.xml"), new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml")),
                    sheets.Select((_, i) => new XElement(ContentNs + "Override", new XAttribute("PartName", $"/xl/worksheets/sheet{i + 1}.xml"),
                        new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"))))));

            WriteXml(archive, "_rels/.rels", new XDocument(new XElement(PackageRelNs + "Relationships",
                new XElement(PackageRelNs + "Relationship", new XAttribute("Id", "rId1"),
                    new XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument"),
                    new XAttribute("Target", "xl/workbook.xml")))));

            WriteXml(archive, "xl/workbook.xml", new XDocument(new XElement(SheetNs + "workbook",
                new XAttribute(XNamespace.Xmlns + "r", RelNs),
                new XElement(SheetNs + "sheets", sheets.Select((sheet, i) => new XElement(SheetNs + "sheet",
                    new XAttribute("name", sheet.Name), new XAttribute("sheetId", i + 1), new XAttribute(RelNs + "id", $"rId{i + 1}")))))));

            WriteXml(archive, "xl/_rels/workbook.xml.rels", new XDocument(new XElement(PackageRelNs + "Relationships",
                sheets.Select((_, i) => new XElement(PackageRelNs + "Relationship", new XAttribute("Id", $"rId{i + 1}"),
                    new XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet"),
                    new XAttribute("Target", $"worksheets/sheet{i + 1}.xml"))))));

            for (var i = 0; i < sheets.Length; i++)
                WriteXml(archive, $"xl/worksheets/sheet{i + 1}.xml", CreateWorksheet(sheets[i].Rows));
        }
        return output.ToArray();
    }

    /// <summary>Writes each sheet cell as an inline string so no shared-string table is needed.</summary>
    private static XDocument CreateWorksheet(string[][] rows)
    {
        var sheetData = new XElement(SheetNs + "sheetData");
        for (var rowIndex = 0; rowIndex < rows.Length; rowIndex++)
        {
            var row = new XElement(SheetNs + "row", new XAttribute("r", rowIndex + 1));
            for (var column = 0; column < rows[rowIndex].Length; column++)
            {
                var reference = ColumnName(column + 1) + (rowIndex + 1);
                row.Add(new XElement(SheetNs + "c", new XAttribute("r", reference), new XAttribute("t", "inlineStr"),
                    new XElement(SheetNs + "is", new XElement(SheetNs + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), rows[rowIndex][column] ?? ""))));
            }
            sheetData.Add(row);
        }
        return new XDocument(new XElement(SheetNs + "worksheet", sheetData));
    }

    /// <summary>Converts a one-based column number into its Excel A, B, ..., AA label.</summary>
    private static string ColumnName(int column)
    {
        var name = "";
        while (column > 0)
        {
            column--;
            name = (char)('A' + column % 26) + name;
            column /= 26;
        }
        return name;
    }

    /// <summary>Writes one XML document into the workbook archive.</summary>
    private static void WriteXml(ZipArchive archive, string path, XDocument document)
    {
        var entry = archive.CreateEntry(path, CompressionLevel.Optimal);
        using var stream = entry.Open();
        document.Save(stream);
    }
}

/// <summary>Holds the data shared by report screens and export formats.</summary>
public sealed record LibraryReportData(DashboardDto Dashboard, List<MonthlyBorrowDto> Monthly,
    List<ReportRankDto> TopBooks, List<ReportRankDto> TopReaders, List<LoanDto> Overdue);
