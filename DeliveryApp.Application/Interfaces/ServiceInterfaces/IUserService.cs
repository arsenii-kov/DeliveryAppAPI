using DeliveryApp.Application.DTOs.Users;

namespace DeliveryApp.Application.Interfaces.ServiceInterfaces
{
    public interface IUserService
    {
        Task<UserDto> RegisterAsync(RegisterUserDto dto);
        Task<UserDto?> GetUserByIdAsync(Guid id);
        Task<AuthResponseDto> LoginAsync(LoginDto dto);
    }
}
