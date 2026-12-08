using DeliveryApp.Domain.Enums;

namespace DeliveryApp.Application.DTOs.Users
{
    public class RegisterCourierDto
    {
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public VehicleType VehicleType { get; set; }
    }
}
