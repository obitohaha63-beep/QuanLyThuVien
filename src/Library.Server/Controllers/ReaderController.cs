using Library.Core;
using Library.Server.Data;
using Library.Server.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
namespace Library.Server.Controllers;

[Authorize(Roles = Roles.Reader)]
public class ReaderController(IReaderService readers, IFeeService fees) : Controller
{
    /// <summary>Shows the signed-in reader's card status and annual fee history.</summary>
    public async Task<IActionResult> FeesAsync()
    {
        var accountId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var readerProfileId = await readers.GetReaderProfileIdAsync(accountId);
        ViewBag.ReaderFees = await fees.GetReaderFeesAsync(readerProfileId);
        return View(await readers.GetReaderProfileAsync(readerProfileId));
    }

    /// <summary>Shows the card status through the same reader-owned data path.</summary>
    public Task<IActionResult> CardStatusAsync() => FeesAsync();
}
