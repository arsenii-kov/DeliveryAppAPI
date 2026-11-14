namespace DeliveryApp.Application.DTOs.Orders
{
    public class OrderDto
    {
        public Guid Id { get; set; }
        public decimal TotalAmount { get; set; }
        public string Status { get; set; } = string.Empty;
        public decimal DeliveryFee { get; set; }
        public DateTime CreatedAt { get; set; }
        public IReadOnlyList<OrderItemDto> OrderItems { get; set; } = null!;
    }
}
