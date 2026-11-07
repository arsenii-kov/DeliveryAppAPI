namespace DeliveryApp.Application.DTOs.Orders
{
    public class CreateOrderDto
    {
        public Guid UserId { get; set; }
        public Guid RestaurantId { get; set; }
        public string DeliveryAddress { get; set; } = string.Empty;
        public List<CreateOrderItemDto> OrderItems { get; set; } = null!;
    }
}
