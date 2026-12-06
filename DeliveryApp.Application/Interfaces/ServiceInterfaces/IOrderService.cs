using DeliveryApp.Application.DTOs.Orders;
using DeliveryApp.Domain.Entities;
using DeliveryApp.Domain.Enums;

namespace DeliveryApp.Application.Interfaces.ServiceInterfaces
{
    public interface IOrderService
    {
        Task<OrderDto> CreateOrderAsync(Guid clientId,CreateOrderDto dto);
        Task<OrderDto?> GetOrderByIdAsync(Guid id, UserRole userRole, Guid userId, Guid? userRestaurantId = null);
        Task<IReadOnlyList<OrderDto>> GetAllUserOrdersAsync(Guid userId);
        Task<IReadOnlyList<OrderDto>> GetAllRestaurantOrdersAsync(Guid restaurantId);
        Task<bool> CancelOrderAsync(Guid id, Guid userId, UserRole userRole, Guid? userRestaurantId = null);
        Task UpdateStatusAsync(Guid orderId, OrderStatus newstatus, Guid userId, UserRole userRole, Guid? userRestaurantId = null);
        Task<OrderDto> CompleteDeliveryAsync(Guid orderId, Guid courierId);
        Task<IReadOnlyList<CourierDeliveryDto>> GetActiveCourierOrdersAsync(Guid userId);
        Task<IReadOnlyList<AvailableOrderDto>> GetAvailableOrdersAsync();
        Task<CourierDeliveryDto> TakeOrderAsync(Guid orderId, Guid courierId);
    }
}
