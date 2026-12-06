using OrderService.API.Models;
using SharedKernel.Application.Common;
using SharedKernel.Domain.Common.Results;

namespace PaymentService.API.Services.Interfaces;

public interface IPaymentService
{
    Task<Result> ProcessPaymentAsync(Guid orderId, decimal amount);
    Task<Result> ProcessPaymentSuccessCallbackAsync(Guid orderId);
}