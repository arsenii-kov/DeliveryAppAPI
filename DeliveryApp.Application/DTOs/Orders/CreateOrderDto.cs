namespace DeliveryApp.Application.DTOs.Orders
{
    public class CreateOrderDto
    {
        public Guid UserId { get; set; }
        public Guid RestaurantId { get; set; }
        public string DeliveryAddress { get; set; } = string.Empty;
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public List<CreateOrderItemDto> OrderItems { get; set; } = null!;
    }
}
