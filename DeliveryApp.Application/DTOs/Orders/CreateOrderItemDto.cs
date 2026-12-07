namespace DeliveryApp.Application.DTOs.Orders
{
    public class CreateOrderItemDto
    {
        public Guid MenuItemId { get; set; }
        public int Quantity { get; set; }
    }
}
