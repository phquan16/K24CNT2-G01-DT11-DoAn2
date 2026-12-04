using FoodOrder.Data;
using FoodOrder.Models;
using Microsoft.EntityFrameworkCore;

namespace FoodOrder.Services;

public interface ITableSessionService
{
    Task<TableSession?> GetValidAsync(Guid token, int tableId);
    Task<TableSession?> GetOpenAsync(int tableId);
    Task<TableSession> StartAsync(int tableId);
}

public class TableSessionService : ITableSessionService
{
    private readonly FoodOrderContext _db;
    public TableSessionService(FoodOrderContext db) => _db = db;

    // Phiên hợp lệ = đúng token, đúng bàn, chưa đóng, chưa hết hạn
    public async Task<TableSession?> GetValidAsync(Guid token, int tableId) =>
        await _db.TableSessions.FirstOrDefaultAsync(s =>
            s.SessionToken == token && s.TableId == tableId &&
            !s.IsClosed && s.ExpiredAt > DateTime.Now);

    // Phiên đang mở gần nhất của bàn: dùng lại khi khách chưa có cookie
    // (ví dụ phục vụ đặt món hộ trước khi khách quét QR).
    public Task<TableSession?> GetOpenAsync(int tableId) =>
        _db.TableSessions
            .Where(s => s.TableId == tableId && !s.IsClosed && s.ExpiredAt > DateTime.Now)
            .OrderByDescending(s => s.StartedAt)
            .FirstOrDefaultAsync();

    public async Task<TableSession> StartAsync(int tableId)
    {
        var session = new TableSession
        {
            TableId = tableId,
            SessionToken = Guid.NewGuid(),
            StartedAt = DateTime.Now,
            ExpiredAt = DateTime.Now.AddHours(4),
            IsClosed = false
        };
        _db.TableSessions.Add(session);
        await _db.SaveChangesAsync();
        return session;
    }
}