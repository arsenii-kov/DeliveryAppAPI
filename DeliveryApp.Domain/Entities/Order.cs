using DeliveryApp.Domain.Enums;

namespace DeliveryApp.Domain.Entities
{
    public class Order
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid ClientId { get; set; }
        public User Client { get; set; } = null!;

        public Guid RestaurantId { get; set; }
        public Restaurant Restaurant { get; set; } = null!;

        public Guid? CourierId { get; set; }
        public Courier? Courier { get; set; } = null!;

        public OrderStatus Status { get; set; } = OrderStatus.Created;
        public decimal TotalAmount { get; set; }
        public decimal DeliveryFee { get; set; }
        public string DeliveryAddress { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? DeliveredAt { get; set; }

        public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();


        public void ChangeStatus(OrderStatus newStatus)
        {
            bool isValidTransition = (Status, newStatus) switch
            {
                (OrderStatus.Created, OrderStatus.Confirmed) => true,
                (OrderStatus.Created, OrderStatus.Cancelled) => true,

                (OrderStatus.Confirmed, OrderStatus.Cooking) => true,
                (OrderStatus.Confirmed, OrderStatus.Cancelled) => true,

                (OrderStatus.Cooking, OrderStatus.ReadyForPickup) => true,

                (OrderStatus.ReadyForPickup, OrderStatus.inDelivery) => true,

                (OrderStatus.inDelivery, OrderStatus.Delivered) => true,

                _ => false
            };

            if (!isValidTransition)
            {
                throw new InvalidOperationException($"You cannot change the order status from {Status} to {newStatus}.");
            }

            Status = newStatus;

            if (newStatus == OrderStatus.Delivered)
            {
                DeliveredAt = DateTime.UtcNow;
            }
        }

        public void AssignCourier(Guid courierId)
        {
            if (Status != OrderStatus.ReadyForPickup)
            {
                throw new InvalidOperationException("A courier can only pick up an order with the “ReadyForPickup” status.");
            }

            CourierId = courierId;
            ChangeStatus(OrderStatus.inDelivery);
        }
    }
}
