using DeliveryApp.Domain.Enums;

namespace DeliveryApp.Application.DTOs.Orders
{
    public class UpdateOrderStatusDto
    {
        public OrderStatus Status { get; set; }
        public UserRole UserRole { get; set; }
    }
}
