using OrderService.API.Models;
using PaymentService.API.Repositories.Interface;
using PaymentService.API.Services.Interfaces;
using SharedKernel.Application.Common;
using SharedKernel.Domain.Common.Results;

namespace PaymentService.API.Services;

public class PaymentService(IGatewayOrderRepository orderRepository) : IPaymentService
{
    private readonly IGatewayOrderRepository _orderRepository = orderRepository;

    public async Task<Result> ProcessPaymentAsync(Guid orderId, decimal amount)
    {
        // Simulate secure payment transaction
        // In production: integrate with real payment gateway (Stripe, PayPal, etc.)
        // Here we simulate success with 95% probability for demo purposes
        var random = new Random();
        var paymentSuccessful = random.NextDouble() > 0.05; // 95% success rate

        if (paymentSuccessful)
        {
            // Simulate secure transaction processing
            // In real implementation: call payment gateway API, handle encryption, etc.

            return Result.Ok();
        }

        return Result.Fail(new Error
        {
            Code = "PaymentFailed",
            Message = "Payment transaction failed. Please try again or use a different payment method."
        });
    }

    public async Task<Result> ProcessPaymentSuccessCallbackAsync(Guid orderId)
    {
        var order = await _orderRepository.GetByIdAsync(orderId);
        if (order is null)
        {
            return Result.Fail(new Error
            {
                Code = "OrderNotFound",
                Message = $"Order with ID {orderId} not found."
            });
        }

        if (order.Status == OrderStatus.Paid)
        {
            return Result.Ok();
        }

        // Update order status from Pending to Paid
        order.Status = OrderStatus.Paid;
        await _orderRepository.Update(order);

        return Result.Ok();
    }
}