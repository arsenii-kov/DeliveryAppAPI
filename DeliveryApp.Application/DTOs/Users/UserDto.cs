using DeliveryApp.Domain.Enums;

namespace DeliveryApp.Application.DTOs.Users
{
    public class UserDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public UserRole Role { get; set; }
        public Guid? RestaurantId { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
