using FoodOrder.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace FoodOrder.Services;

public interface IRealtimeNotifier
{
    Task OrdersChangedAsync(string reason, object? data = null);
}

public class RealtimeNotifier : IRealtimeNotifier
{
    private readonly IHubContext<OrderHub> _hub;

    public RealtimeNotifier(IHubContext<OrderHub> hub) => _hub = hub;

    public Task OrdersChangedAsync(string reason, object? data = null) =>
        _hub.Clients.All.SendAsync("ordersChanged", new
        {
            reason,
            data,
            at = DateTimeOffset.Now
        });
}
