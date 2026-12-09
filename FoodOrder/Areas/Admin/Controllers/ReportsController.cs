using FoodOrder.Models;
using FoodOrder.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodOrder.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class ReportsController : Controller
{
    private readonly IReportService _reports;
    private readonly IExcelExportService _excel;

    public ReportsController(IReportService reports, IExcelExportService excel)
    {
        _reports = reports;
        _excel = excel;
    }

    public async Task<IActionResult> Index(DateTime? from, DateTime? to)
    {
        var end = (to ?? DateTime.Today).Date;
        var start = (from ?? end.AddDays(-6)).Date;
        if (start > end) (start, end) = (end, start);

        return View(await _reports.GetDashboardAsync(start, end));
    }

    public async Task<IActionResult> ExportExcel(DateTime? from, DateTime? to)
    {
        var end = (to ?? DateTime.Today).Date;
        var start = (from ?? end.AddDays(-6)).Date;
        if (start > end) (start, end) = (end, start);

        var bytes = _excel.BuildDashboardWorkbook(await _reports.GetDashboardAsync(start, end));
        return File(bytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"bao-cao-doanh-thu-{start:yyyyMMdd}-{end:yyyyMMdd}.xlsx");
    }
}
