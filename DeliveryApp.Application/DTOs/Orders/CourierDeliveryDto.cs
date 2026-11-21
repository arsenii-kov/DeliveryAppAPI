namespace DeliveryApp.Application.DTOs.Orders
{
    public class CourierDeliveryDto
    {
        public Guid OrderId { get; set; }
        public string RestaurantName { get; set; } = string.Empty;
        public string RestaurantAddress { get; set; } = string.Empty;
        public double RestaurantLatitude { get; set; }  
        public double RestaurantLongitude { get; set; }
        public string DeliveryAddress { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public decimal DeliveryFee { get; set; }
        public DateTime CreatedAt { get; set; }
        public IReadOnlyList<OrderItemDto> OrderItems { get; set; } = null!;
    }
}
