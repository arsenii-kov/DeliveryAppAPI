using DeliveryApp.Domain.Enums;

namespace DeliveryApp.Application.DTOs.Couriers
{
    public class CreateCourierDto
    {
        public Guid UserId { get; set; }
        public VehicleType VehicleType { get; set; }
    }
}
