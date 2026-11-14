using DeliveryApp.Domain.Enums;

namespace DeliveryApp.Domain.Entities
{
    public class Courier
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public User User { get; set; } = null!;
        public Guid UserId { get; set; }
        public VehicleType VehicleType { get; set; }
        public bool IsActive { get; set; } = false;
        public double? CurrentLatitude { get; set; }
        public double? CurrentLongitude { get; set; }
        public int CompletedOrders { get; set; } = 0;
        public decimal TotalEarnings { get; set; } = 0m;

        public ICollection<Order> Orders { get; set; } = new List<Order>();

        public void AddDeliveryReward(decimal deliveryFee)
        {
            if (deliveryFee < 0)
            {
                throw new ArgumentException("Amount can not be negative");
            }

            CompletedOrders++;
            TotalEarnings += deliveryFee;
        }
    }
}
