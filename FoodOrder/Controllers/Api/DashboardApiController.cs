using FoodOrder.Models;
using FoodOrder.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodOrder.Controllers.Api;

[ApiController]
[Route("api/dashboard")]
[Authorize(Roles = AppRoles.Admin)]
public class DashboardApiController : ControllerBase
{
    private readonly IReportService _reports;

    public DashboardApiController(IReportService reports) => _reports = reports;

    [HttpGet]
    public async Task<IActionResult> Get(DateTime? from, DateTime? to)
    {
        var end = (to ?? DateTime.Today).Date;
        var start = (from ?? end.AddDays(-6)).Date;
        if (start > end) (start, end) = (end, start);

        return Ok(await _reports.GetDashboardAsync(start, end));
    }
}
