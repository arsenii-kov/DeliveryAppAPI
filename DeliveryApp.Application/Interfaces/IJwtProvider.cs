using DeliveryApp.Domain.Entities;

namespace DeliveryApp.Application.Interfaces
{
    public interface IJwtProvider
    {
        string GenerateToken(User user);
    }
}
