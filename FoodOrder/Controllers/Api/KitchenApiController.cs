using System.Security.Claims;
using FoodOrder.Models;
using FoodOrder.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodOrder.Controllers.Api;

public class UpdateItemStatusRequest
{
    public string Status { get; set; } = string.Empty;
    public string? Note { get; set; }
}

[ApiController]
[Route("api/kitchen")]
[Authorize(Roles = AppRoles.Admin + "," + AppRoles.Kitchen + "," + AppRoles.Waiter)]
public class KitchenApiController : ControllerBase
{
    private static readonly string[] AllowedStatuses =
        { ItemStatus.Cooking, ItemStatus.Done, ItemStatus.Cancelled };

    private readonly IKitchenService _kitchen;

    public KitchenApiController(IKitchenService kitchen) => _kitchen = kitchen;

    [HttpGet("queue")]
    public async Task<IActionResult> Queue() => Ok(await _kitchen.GetQueueAsync());

    [HttpGet("ready")]
    public async Task<IActionResult> Ready() => Ok(await _kitchen.GetReadyAsync());

    [HttpPost("items/{id:long}/status")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(long id, [FromBody] UpdateItemStatusRequest request)
    {
        if (!AllowedStatuses.Contains(request.Status))
            return BadRequest(new { ok = false, error = "Trạng thái không hợp lệ." });

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        if (request.Status == ItemStatus.Cancelled) note ??= "Bếp hủy món";

        var (ok, error) = await _kitchen.UpdateItemAsync(id, request.Status, userId, note, false);
        return ok ? Ok(new { ok = true }) : BadRequest(new { ok = false, error });
    }
}
