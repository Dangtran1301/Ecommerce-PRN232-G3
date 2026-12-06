using OrderService.API.Models;
using SharedKernel.Infrastructure.UnitOfWorks.Interfaces;

namespace PaymentService.API.Repositories.Interface;

public interface IGatewayOrderRepository : IRepository<Order, Guid>
{
}
