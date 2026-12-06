using Microsoft.AspNetCore.Mvc;
using PaymentService.API.Services.Interfaces;

namespace PaymentService.API.Controllers;

[ApiController]
[Route("api/payment")]
public class PaymentController : ControllerBase
{
    private readonly IPaymentService _paymentService;

    public PaymentController(IPaymentService paymentService)
    {
        _paymentService = paymentService;
    }

    [HttpPost("process")]
    public async Task<IActionResult> ProcessPayment(Guid orderId, decimal amount)
    {
        var result = await _paymentService.ProcessPaymentAsync(orderId, amount);

        if (result.IsFailure)
        {
            return BadRequest(new { Success = false, Error = result.Error });
        }

        return Ok(new { Success = true });
    }

    [HttpPost("success-callback")]
    public async Task<IActionResult> ProcessPaymentSuccessCallback(Guid orderId)
    {
        var result = await _paymentService.ProcessPaymentSuccessCallbackAsync(orderId);

        if (result.IsFailure)
        {
            return NotFound(new { Success = false, Error = result.Error });
        }

        return Ok(new { Success = true });
    }
}
