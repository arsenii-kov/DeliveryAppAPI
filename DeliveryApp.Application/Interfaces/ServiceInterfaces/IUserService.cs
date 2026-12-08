using DeliveryApp.Application.DTOs.Couriers;
using DeliveryApp.Application.DTOs.Users;

namespace DeliveryApp.Application.Interfaces.ServiceInterfaces
{
    public interface IUserService
    {
        Task<UserDto> RegisterAsync(RegisterUserDto dto);
        Task<CourierDto> RegisterCourierAsync(RegisterCourierDto dto);
        Task<UserDto?> GetUserByIdAsync(Guid id);
        Task<AuthResponseDto> LoginAsync(LoginDto dto);
        Task<UserDto> UpdateUserRoleAsync(Guid userId, UpdateUserRoleDto dto);
    }
}
