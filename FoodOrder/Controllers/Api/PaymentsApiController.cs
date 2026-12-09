using FoodOrder.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodOrder.Controllers.Api;

[ApiController]
[Route("api/payments")]
[AllowAnonymous]
public class PaymentsApiController : ControllerBase
{
    private readonly IPaymentService _payments;

    public PaymentsApiController(IPaymentService payments) => _payments = payments;

    [HttpGet("vnpay-ipn")]
    public async Task<IActionResult> VnPayIpn()
    {
        var query = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var pair in Request.Query) query[pair.Key] = pair.Value.ToString();

        var (rspCode, message) = await _payments.ApplyVnPayIpnAsync(query);
        return new JsonResult(new Dictionary<string, string>
        {
            ["RspCode"] = rspCode,
            ["Message"] = message
        });
    }
}
