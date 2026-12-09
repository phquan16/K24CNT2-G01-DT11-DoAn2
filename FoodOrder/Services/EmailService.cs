using FoodOrder.Data;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.EntityFrameworkCore;
using MimeKit;

namespace FoodOrder.Services;

public interface IEmailService
{
    bool IsEnabled { get; }
    Task<bool> TrySendOrderConfirmationAsync(string orderCode);
    Task<bool> TrySendPasswordResetAsync(string toEmail, string fullName, string resetLink);
}

public class EmailService : IEmailService
{
    private readonly FoodOrderContext _db;
    private readonly IConfiguration _config;
    private readonly ILogger<EmailService> _logger;

    public EmailService(FoodOrderContext db, IConfiguration config, ILogger<EmailService> logger)
    {
        _db = db;
        _config = config;
        _logger = logger;
    }

    public bool IsEnabled =>
        !string.IsNullOrWhiteSpace(_config["Email:SmtpHost"]) &&
        !string.IsNullOrWhiteSpace(_config["Email:FromAddress"]);

    public async Task<bool> TrySendOrderConfirmationAsync(string orderCode)
    {
        if (!IsEnabled) return false;

        var order = await _db.Orders.AsNoTracking()
            .Include(o => o.Table)
            .Include(o => o.OrderDetails).ThenInclude(d => d.Product)
            .FirstOrDefaultAsync(o => o.OrderCode == orderCode);
        if (order == null || string.IsNullOrWhiteSpace(order.CustomerEmail)) return false;

        var lines = string.Join("\n", order.OrderDetails
            .Where(d => d.ItemStatus != Models.ItemStatus.Cancelled)
            .Select(d => $"- {d.Product.ProductName} x{d.Quantity}: {d.UnitPrice * d.Quantity:N0} đ"));
        var body = $"Xin chào,\n\nĐơn {order.OrderCode} tại {order.Table.TableName} đã được ghi nhận.\n\n{lines}\n\nTổng tiền: {order.TotalAmount:N0} đ\nPhương thức: {order.PaymentMethod}\n\nCảm ơn bạn đã ghé nhà hàng.";

        return await SendAsync(order.CustomerEmail, $"Xác nhận đơn {order.OrderCode}", body);
    }

    public Task<bool> TrySendPasswordResetAsync(string toEmail, string fullName, string resetLink)
    {
        if (!IsEnabled) return Task.FromResult(false);

        var body = $"Xin chào {fullName},\n\nNhấn liên kết sau để đặt lại mật khẩu FoodOrder (hết hạn sau 24 giờ):\n{resetLink}\n\nNếu bạn không yêu cầu, hãy bỏ qua email này.";
        return SendAsync(toEmail, "Đặt lại mật khẩu FoodOrder", body);
    }

    private async Task<bool> SendAsync(string toEmail, string subject, string text)
    {
        try
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(
                _config["Email:FromName"] ?? "FoodOrder",
                _config["Email:FromAddress"]!));
            message.To.Add(MailboxAddress.Parse(toEmail));
            message.Subject = subject;
            message.Body = new TextPart("plain") { Text = text };

            using var client = new SmtpClient { Timeout = 15000 };
            var useStartTls = !string.Equals(_config["Email:UseStartTls"], "false", StringComparison.OrdinalIgnoreCase);
            await client.ConnectAsync(
                _config["Email:SmtpHost"]!,
                _config.GetValue("Email:SmtpPort", 587),
                useStartTls ? SecureSocketOptions.StartTlsWhenAvailable : SecureSocketOptions.None);

            var userName = _config["Email:UserName"];
            if (!string.IsNullOrWhiteSpace(userName))
                await client.AuthenticateAsync(userName, _config["Email:Password"] ?? string.Empty);

            await client.SendAsync(new SendRequest(message));
            await client.DisconnectAsync(true);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Không gửi được email tới {Email}", toEmail);
            return false;
        }
    }
}
