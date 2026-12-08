using DeliveryApp.Domain.Enums;

namespace DeliveryApp.Domain.Entities
{
    public class User
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public string PhoneNumber {  get; set; } = string.Empty;
        public UserRole Role { get; set; } = UserRole.Client;

        public Guid? RestaurantId { get; set; }
        public Restaurant? Restaurant { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
