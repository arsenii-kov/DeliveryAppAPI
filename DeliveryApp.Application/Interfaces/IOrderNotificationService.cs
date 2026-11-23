using DeliveryApp.Application.DTOs.Orders;

namespace DeliveryApp.Application.Interfaces
{
    public interface IOrderNotificationService
    {
        Task NotifyOrderCreatedAsync(Guid restaurantId, OrderDto order);

        Task NotifyOrderStatusChangedAsync(
            Guid orderId,
            Guid clientId,
            Guid restaurantId,
            Guid? courierUserId,
            string newStatus);

        Task NotifyCourierLocationUpdatedAsync(
            Guid orderId,
            Guid clientId,
            double latitude,
            double longitude);
    }
}
