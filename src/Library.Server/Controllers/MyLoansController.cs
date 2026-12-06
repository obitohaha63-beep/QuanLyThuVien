using Library.Core;
using Library.Server.Data;
using Library.Server.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
namespace Library.Server.Controllers;

[Authorize(Roles = Roles.Reader)]
public class MyLoansController(IBorrowService circulation, IReaderService readers) : Controller
{
    private string ReaderId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private async Task LoadAccountPanelsAsync()
    {
        ViewBag.BorrowRequests = await readers.BorrowRequestsAsync(ReaderId);
        ViewBag.Reservations = await readers.ReservationsAsync(ReaderId);
        ViewBag.ReaderFees = await readers.ReaderFeesAsync(ReaderId);
        ViewBag.Fines = await readers.FinesAsync(ReaderId);
    }

    public async Task<IActionResult> Details(int id, int page = 1)
    {
        var profileId = await readers.GetReaderProfileIdAsync(ReaderId);
        var result = await circulation.GetBorrowHistoryAsync(profileId, new BorrowHistoryFilter(false, false, null, null, page), id);
        return result.Total == 0 ? NotFound() : View(result);
    }
    public async Task<IActionResult> Index(bool active = true, DateOnly? from = null, DateOnly? to = null, int page = 1)
    {
        ViewBag.Active = active; ViewBag.From = from; ViewBag.To = to;
        if (from > to) { await LoadAccountPanelsAsync(); ViewBag.Error = "Ngày bắt đầu phải trước ngày kết thúc."; return View(new Page<LoanDto>([], 0, 1, 20)); }
        await LoadAccountPanelsAsync();
        var profileId = await readers.GetReaderProfileIdAsync(ReaderId);
        return View(await circulation.GetBorrowHistoryAsync(profileId, new BorrowHistoryFilter(active, false, from, to, page)));
    }
}
