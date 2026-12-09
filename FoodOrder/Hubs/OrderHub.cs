using FoodOrder.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace FoodOrder.Hubs;

[Authorize(Roles = AppRoles.Admin + "," + AppRoles.Kitchen + "," + AppRoles.Waiter + "," + AppRoles.Cashier)]
public class OrderHub : Hub
{
}
