using DeliveryApp.Domain.Enums;

namespace DeliveryApp.Application.DTOs.Users
{
    public class UpdateUserRoleDto
    {
        public UserRole Role { get; set; }
        public Guid? RestaurantId { get; set; }
    }
}