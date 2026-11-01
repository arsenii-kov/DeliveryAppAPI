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

        public ICollection<Order> Orders { get; set; } = new List<Order>();
    }
}
