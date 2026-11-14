using DeliveryApp.Application.DTOs.Orders;
using DeliveryApp.Domain.Enums;

namespace DeliveryApp.Application.Interfaces.ServiceInterfaces
{
    public interface IOrderService
    {
        Task<OrderDto> CreateOrderAsync(CreateOrderDto dto);
        Task<OrderDto?> GetOrderByIdAsync(Guid id);
        Task<IReadOnlyList<OrderDto>> GetAllUserOrdersAsync(Guid userId);
        Task<bool> CancelOrderAsync(Guid id);
        Task UpdateStatusAsync(Guid orderId, OrderStatus newstatus, UserRole userRole);
        Task<OrderDto> AssignCourierAsync(Guid orderId, Guid courierId);
        Task<OrderDto> CompleteDeliveryAsync(Guid orderId, Guid courierId);
        
    }
}
