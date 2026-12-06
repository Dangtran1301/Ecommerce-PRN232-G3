using Microsoft.EntityFrameworkCore;
using OrderService.API.Models;
using SharedKernel.Infrastructure.Data;

namespace PaymentService.API.Data
{
    public class PaymentServiceDbContext : BaseDbContext
    {
        public PaymentServiceDbContext(DbContextOptions<PaymentServiceDbContext> options)
            : base(options)
        {
        }

        public DbSet<Order> Orders { get; set; }
    }
}