using DeliveryApp.Domain.Entities;

namespace DeliveryApp.Application.Interfaces
{
    public interface IOrderRepository : IGenericRepository<Order>
    {
        Task<Order?> GetOrderWithDetailsAsync(Guid id);
        Task<IReadOnlyList<Order>> GetOrdersByUserIdAsync(Guid userId);
        Task<IReadOnlyList<Order>> GetOrdersByRestaurantIdAsync(Guid restaurantId);
        Task<IReadOnlyList<Order>> GetActiveCourierOrdersAsync(Guid courierId);
        Task<IReadOnlyList<Order>> GetAvailableOrdersAsync();
    }
}
