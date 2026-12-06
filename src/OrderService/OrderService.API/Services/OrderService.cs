using AutoMapper;
using CatalogService.Application.Services.Interfaces;
using OrderService.API.DTOs;
using OrderService.API.Errors;
using OrderService.API.Models;
using OrderService.API.Repositories.Interfaces;
using OrderService.API.Services.Interfaces;
using OrderService.API.Specifications;
using SharedKernel.Application.Common;
using SharedKernel.Domain.Common.Results;
using SharedKernel.Infrastructure.UnitOfWorks.Interfaces;

namespace OrderService.API.Services
{
    public class OrderService(
        IOrderRepository repository,
        ISpecificationRepository<Order> specificationRepository,
        IDynamicRepository<Order> dynamicRepository,
        IMapper mapper,
        IStockService stockService
    ) : IOrderService
    {
        private readonly IStockService _stockService = stockService;

        public async Task<Result<OrderDto>> GetByIdAsync(Guid id)
        {
            var order = await repository.GetByIdAsync(id);
            return order is null
                ? OrderErrors.NotFound(id)
                : mapper.Map<OrderDto>(order);
        }

        public async Task<Result<IReadOnlyList<OrderDto>>> GetAllAsync()
        {
            var orders = await repository.GetAllAsync();
            return Result.Ok(mapper.Map<IReadOnlyList<OrderDto>>(orders));
        }

        public async Task<Result> CreateAsync(CreateOrderRequest request)
        {
            // Validate order items
            if (request.Items == null || request.Items.Count == 0)
                return OrderErrors.EmptyOrderItems();

            // Map to order entity
            var entity = mapper.Map<Order>(request);
            entity.Status = OrderStatus.Pending;
            entity.OrderDate = DateTime.UtcNow;

            // Add order to repository
            await repository.AddAsync(entity);

            // Try to reduce stock for each item
            foreach (var item in request.Items)
            {
                var stockResult = await _stockService.ReduceStockAsync(item.ProductId, item.Quantity);
                if (stockResult.IsFailure)
                {
                    // If stock reduction fails, rollback the order
                    await repository.Remove(entity);
                    return stockResult.Error;
                }
            }

            // Transition from Pending to Paid (simulating payment confirmation)
            entity.Status = OrderStatus.Paid;
            await repository.Update(entity);

            // Transition from Paid to Completed
            entity.Status = OrderStatus.Completed;
            await repository.Update(entity);

            return Result.Ok();
        }

        public async Task<Result> UpdateAsync(Guid id, UpdateOrderRequest request)
        {
            var entity = await repository.GetByIdAsync(id);
            if (entity is null)
                return OrderErrors.NotFound(id);

            // Handle status transitions
            if (request.Status.HasValue)
            {
                var statusTransitionResult = ValidateStatusTransition(entity.Status, request.Status.Value);
                if (statusTransitionResult.IsFailure)
                    return statusTransitionResult.Error;

                entity.Status = request.Status.Value;
            }

            mapper.Map(request, entity);
            await repository.Update(entity);
            return Result.Ok();
        }

        public async Task<Result> DeleteAsync(Guid id)
        {
            var entity = await repository.GetByIdAsync(id);
            if (entity is null)
                return OrderErrors.NotFound(id);

            await repository.Remove(entity);
            return Result.Ok();
        }

        public async Task<Result<IReadOnlyList<OrderDto>>> GetByCustomerIdAsync(Guid customerId)
        {
            var orders = await repository.GetOrdersByCustomerIdAsync(customerId);
            return Result.Ok(mapper.Map<IReadOnlyList<OrderDto>>(orders));
        }

        public async Task<Result<OrderDto>> GetOrderWithItemsAsync(Guid orderId)
        {
            var order = await repository.GetOrderWithItemsAsync(orderId);
            return order is null
                ? OrderErrors.NotFound(orderId)
                : mapper.Map<OrderDto>(order);
        }

        public async Task<Result<PagedResult<OrderDto>>> FilterPaged(PagedRequest request)
        {
            var result = await repository.GetPagedAsync(request);
            var dto = result.Map(mapper.Map<IReadOnlyList<OrderDto>>(result.Items));
            return Result.Ok(dto);
        }

        public async Task<Result<PagedResult<OrderDto>>> GetAllPagedAsync(int pageIndex, int pageSize)
        {
            var request = new PagedRequest
            {
                PageNumber = pageIndex,
                PageSize = pageSize
            };

            var result = await repository.GetPagedAsync(request);
            var dto = result.Map(mapper.Map<IReadOnlyList<OrderDto>>(result.Items));
            return Result.Ok(dto);
        }

        public async Task<Result<PagedResult<OrderDto>>> FilterByDynamic(DynamicQuery query)
        {
            var result = await dynamicRepository.GetPagedAsync(query);
            var dto = result.Map(mapper.Map<IReadOnlyList<OrderDto>>(result.Items));
            return Result.Ok(dto);
        }

        public async Task<Result<IReadOnlyList<OrderDto>>> FilterBySpecification(OrderFilterDto filter)
        {
            var spec = new OrderFilterSpecification(filter);
            var list = await specificationRepository.ListAsync(spec);
            return Result.Ok(mapper.Map<IReadOnlyList<OrderDto>>(list));
        }

        private Result ValidateStatusTransition(OrderStatus fromStatus, OrderStatus toStatus)
        {
            // Define valid status transitions
            var validTransitions = new Dictionary<(OrderStatus from, OrderStatus to), bool>
            {
                [(OrderStatus.Pending, OrderStatus.Paid)] = true,
                [(OrderStatus.Paid, OrderStatus.Completed)] = true,
                [(OrderStatus.Pending, OrderStatus.Cancelled)] = true,
                [(OrderStatus.Cancelled, OrderStatus.Pending)] = true, // Allow reopening cancelled orders
            };

            if (validTransitions.TryGetValue((fromStatus, toStatus), out var isValid) && isValid)
                return Result.Ok();

            return OrderErrors.InvalidStatusTransition(fromStatus.ToString(), toStatus.ToString());
        }
    }
}