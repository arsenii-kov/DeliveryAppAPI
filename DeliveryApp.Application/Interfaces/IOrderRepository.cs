using DeliveryApp.Domain.Entities;

namespace DeliveryApp.Application.Interfaces
{
    public interface IOrderRepository : IGenericRepository<Order>
    {
        Task<Order?> GetOrderWithDetailsAsync(Guid id);
    }
}
