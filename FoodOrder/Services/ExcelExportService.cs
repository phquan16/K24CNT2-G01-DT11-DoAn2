using ClosedXML.Excel;
using FoodOrder.ViewModels;

namespace FoodOrder.Services;

public interface IExcelExportService
{
    byte[] BuildDashboardWorkbook(DashboardViewModel dashboard);
    byte[] BuildOrdersWorkbook(IEnumerable<OrderRowViewModel> orders);
}

public class ExcelExportService : IExcelExportService
{
    private const string MoneyFormat = "#,##0 \"đ\"";

    public byte[] BuildDashboardWorkbook(DashboardViewModel dashboard)
    {
        using var workbook = new XLWorkbook();

        var overview = workbook.Worksheets.Add("Tổng quan");
        overview.Cell(1, 1).Value = "Báo cáo doanh thu";
        overview.Cell(1, 1).Style.Font.Bold = true;
        overview.Cell(2, 1).Value = "Từ ngày";
        overview.Cell(2, 2).Value = dashboard.From;
        overview.Cell(3, 1).Value = "Đến ngày";
        overview.Cell(3, 2).Value = dashboard.To;
        overview.Cell(5, 1).Value = "Doanh thu đã thanh toán";
        overview.Cell(5, 2).Value = dashboard.RevenueInRange;
        overview.Cell(5, 2).Style.NumberFormat.Format = MoneyFormat;
        overview.Cell(6, 1).Value = "Đơn đã thanh toán";
        overview.Cell(6, 2).Value = dashboard.PaidOrderCount;
        overview.Cell(7, 1).Value = "Đơn đang mở";
        overview.Cell(7, 2).Value = dashboard.OpenOrderCount;
        overview.Cell(8, 1).Value = "Mặt hàng sắp hết";
        overview.Cell(8, 2).Value = dashboard.LowStockCount;
        overview.Columns(1, 2).AdjustToContents();

        var revenue = workbook.Worksheets.Add("Doanh thu theo ngày");
        revenue.Cell(1, 1).Value = "Ngày";
        revenue.Cell(1, 2).Value = "Số đơn";
        revenue.Cell(1, 3).Value = "Doanh thu";
        var row = 2;
        foreach (var item in dashboard.RevenueByDay)
        {
            revenue.Cell(row, 1).Value = item.RevenueDate;
            revenue.Cell(row, 1).Style.DateFormat.Format = "dd/MM/yyyy";
            revenue.Cell(row, 2).Value = item.OrderCount ?? 0;
            revenue.Cell(row, 3).Value = item.Revenue ?? 0;
            revenue.Cell(row, 3).Style.NumberFormat.Format = MoneyFormat;
            row++;
        }
        revenue.Columns().AdjustToContents();

        var top = workbook.Worksheets.Add("Top món");
        top.Cell(1, 1).Value = "Món";
        top.Cell(1, 2).Value = "Số lượng";
        top.Cell(1, 3).Value = "Doanh thu";
        row = 2;
        foreach (var item in dashboard.TopProducts)
        {
            top.Cell(row, 1).Value = item.ProductName;
            top.Cell(row, 2).Value = item.TotalQty ?? 0;
            top.Cell(row, 3).Value = item.TotalRevenue ?? 0;
            top.Cell(row, 3).Style.NumberFormat.Format = MoneyFormat;
            row++;
        }
        top.Columns().AdjustToContents();

        var hours = workbook.Worksheets.Add("Giờ cao điểm");
        hours.Cell(1, 1).Value = "Giờ";
        hours.Cell(1, 2).Value = "Số đơn";
        hours.Cell(1, 3).Value = "Doanh thu";
        row = 2;
        foreach (var item in dashboard.PeakHours)
        {
            hours.Cell(row, 1).Value = item.HourOfDay ?? 0;
            hours.Cell(row, 2).Value = item.OrderCount ?? 0;
            hours.Cell(row, 3).Value = item.Revenue ?? 0;
            hours.Cell(row, 3).Style.NumberFormat.Format = MoneyFormat;
            row++;
        }
        hours.Columns().AdjustToContents();

        var stock = workbook.Worksheets.Add("Cảnh báo tồn kho");
        stock.Cell(1, 1).Value = "Loại";
        stock.Cell(1, 2).Value = "Tên";
        stock.Cell(1, 3).Value = "Tồn hiện tại";
        stock.Cell(1, 4).Value = "Ngưỡng";
        row = 2;
        foreach (var item in dashboard.LowStock)
        {
            stock.Cell(row, 1).Value = item.ItemType;
            stock.Cell(row, 2).Value = item.ItemName;
            stock.Cell(row, 3).Value = item.CurrentQty ?? 0;
            stock.Cell(row, 4).Value = item.ThresholdQty ?? 0;
            row++;
        }
        stock.Columns().AdjustToContents();

        return Save(workbook);
    }

    public byte[] BuildOrdersWorkbook(IEnumerable<OrderRowViewModel> orders)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Đơn hàng");
        sheet.Cell(1, 1).Value = "Mã đơn";
        sheet.Cell(1, 2).Value = "Bàn";
        sheet.Cell(1, 3).Value = "Khu vực";
        sheet.Cell(1, 4).Value = "Trạng thái";
        sheet.Cell(1, 5).Value = "Thanh toán";
        sheet.Cell(1, 6).Value = "Số món";
        sheet.Cell(1, 7).Value = "Tổng tiền";
        sheet.Cell(1, 8).Value = "Thời gian";

        var row = 2;
        foreach (var order in orders)
        {
            sheet.Cell(row, 1).Value = order.OrderCode;
            sheet.Cell(row, 2).Value = order.TableName;
            sheet.Cell(row, 3).Value = order.Area ?? string.Empty;
            sheet.Cell(row, 4).Value = order.Status;
            sheet.Cell(row, 5).Value = order.PaymentStatus;
            sheet.Cell(row, 6).Value = order.ItemCount;
            sheet.Cell(row, 7).Value = order.TotalAmount;
            sheet.Cell(row, 7).Style.NumberFormat.Format = MoneyFormat;
            sheet.Cell(row, 8).Value = order.CreatedAt;
            sheet.Cell(row, 8).Style.DateFormat.Format = "dd/MM/yyyy HH:mm";
            row++;
        }

        sheet.SheetView.FreezeRows(1);
        sheet.Columns().AdjustToContents();
        return Save(workbook);
    }

    private static byte[] Save(XLWorkbook workbook)
    {
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }
}
