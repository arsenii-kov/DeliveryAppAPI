using DeliveryApp.Domain.Enums;
using System.Runtime.Intrinsics.Arm;

namespace DeliveryApp.Domain.Entities
{
    public class Order
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid ClientId { get; set; }
        public User Client { get; set; } = null!;

        public Guid RestarauntId { get; set; }
        public Restaurant Restaurant { get; set; } = null!;

        public Guid? CourierId { get; set; }
        public Courier? Courier { get; set; } = null!;

        public OrderStatus Status { get; set; } = OrderStatus.Created;
        public decimal TotalAmount { get; set; }
        public decimal DeliveryFee { get; set; }
        public string DeliveryAdress { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime DeliveredAt { get; set; }

        public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
    }
}
