using DeliveryApp.API.Hubs;
using DeliveryApp.Application.DTOs.Orders;
using DeliveryApp.Application.Interfaces;
using Microsoft.AspNetCore.SignalR;

namespace DeliveryApp.API.Services
{
    public class OrderNotificationService : IOrderNotificationService
    {
        private readonly IHubContext<DeliveryHub> _hubContext;

        public OrderNotificationService(IHubContext<DeliveryHub> hubContext)
        {
            _hubContext = hubContext;
        }

        public async Task NotifyOrderCreatedAsync(Guid restaurantId, OrderDto order)
        {
            // Отправляем новый заказ в комнату конкретного ресторана
            await _hubContext.Clients
                .Group($"restaurant_{restaurantId}")
                .SendAsync("OrderCreated", order);
        }

        public async Task NotifyOrderStatusChangedAsync(Guid orderId, Guid clientId, Guid restaurantId, Guid? courierUserId, string newStatus)
        {
            var payload = new
            {
                OrderId = orderId,
                Status = newStatus,
            };

            await _hubContext.Clients
                .Group($"user_{clientId}")
                .SendAsync("OrderStatusChanged", payload);

            await _hubContext.Clients
                .Group($"restaurant_{restaurantId}")
                .SendAsync("OrderStatusChanged", payload);

            if (courierUserId.HasValue)
            {
                await _hubContext.Clients
                    .Group($"user_{courierUserId.Value}")
                    .SendAsync("OrderStatusChanged", payload);
            }
        }

        public async Task NotifyCourierLocationUpdatedAsync(Guid orderId, Guid clientId, double latitude, double longitude)
        {
            var payload = new
            {
                OrderId = orderId,
                Latitude = latitude,
                Longitude = longitude
            };

            await _hubContext.Clients
                .Group($"user_{clientId}")
                .SendAsync("CourierLocationUpdated", payload);
        }
    }
}
