using OrderService.API.Models;
using PaymentService.API.Data;
using PaymentService.API.Repositories.Interface;
using SharedKernel.Infrastructure.UnitOfWorks.Interfaces;
using SharedKernel.Infrastructure.UnitOfWorks.Repositories;

namespace PaymentService.API.Repositories.Implementations;

public class GatewayOrderRepository : EfRepository<Order, Guid>, IGatewayOrderRepository
{
    private readonly PaymentServiceDbContext _dbContext;

    public GatewayOrderRepository(PaymentServiceDbContext dbContext) : base(dbContext)
    {
        _dbContext = dbContext;
    }
}