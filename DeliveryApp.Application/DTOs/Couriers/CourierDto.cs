using DeliveryApp.Domain.Enums;

namespace DeliveryApp.Application.DTOs.Couriers
{
    public class CourierDto
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public VehicleType VehicleType { get; set; }
        public bool IsActive { get; set; }
        public double? CurrentLatitude { get; set; }
        public double? CurrentLongitude { get; set; }
        public int? CompletedOrders { get; set; }
        public decimal? TotalEarnings { get; set; }

    }
}
