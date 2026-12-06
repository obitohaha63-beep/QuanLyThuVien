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

[ApiController, Authorize(Roles = Roles.Manager), Route("api/metadata")]
public class MetadataApiController(IBookService books) : ControllerBase
{
    [HttpPost("{kind}")] public async Task<IActionResult> Create(string kind, [FromBody] NamedRequest request)
    { await books.SaveMetadataAsync(kind, null, request); return Ok(); }
    [HttpPut("{kind}/{id:int}")] public async Task<IActionResult> Update(string kind, int id, [FromBody] NamedRequest request)
    { await books.SaveMetadataAsync(kind, id, request); return Ok(); }
    [HttpDelete("{kind}/{id:int}")] public async Task<IActionResult> Delete(string kind, int id)
    { await books.DeleteMetadataAsync(kind, id); return NoContent(); }
}
