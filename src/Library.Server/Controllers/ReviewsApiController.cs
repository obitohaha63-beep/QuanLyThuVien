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

[ApiController, Route("api/books/{bookId:int}/reviews")]
public class ReviewsApiController(IReaderService readers, IReviewService reviews) : ControllerBase
{
    /// <summary>Lists public reviews and indicates whether a row belongs to the current reader.</summary>
    [HttpGet] public async Task<ActionResult<List<ReviewDto>>> Get(int bookId)
        => Ok(await reviews.GetReviewsAsync(bookId, User.FindFirstValue(ClaimTypes.NameIdentifier)));
    /// <summary>Saves a rating from a reader who has borrowed the book.</summary>
    [Authorize(Roles = Roles.Reader), HttpPost] public async Task<IActionResult> Save(int bookId, ReviewRequest request)
    {
        var readerProfileId = await readers.GetReaderProfileIdAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        await reviews.SubmitReviewAsync(readerProfileId, bookId, request);
        return NoContent();
    }
}
