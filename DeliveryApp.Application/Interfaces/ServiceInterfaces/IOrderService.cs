using DeliveryApp.Application.DTOs.Orders;

namespace DeliveryApp.Application.Interfaces.ServiceInterfaces
{
    public interface IOrderService
    {
        Task<OrderDto> CreateOrderAsync(CreateOrderDto dto);
        Task<OrderDto?> GetOrderByIdAsync(Guid id);
        Task<IReadOnlyList<OrderDto>> GetAllUserOrdersAsync(Guid userId);
        Task<bool> CancelOrderAsync(Guid id);
    }
}
