using DeliveryApp.Domain.Entities;

namespace DeliveryApp.Application.Interfaces
{
    public interface ICourierRepository : IGenericRepository<Courier>
    {
        Task<IReadOnlyList<Courier>> GetAvailableCouriersAsync();
        Task<Courier?> GetCourierWithActiveOrdersAsync(Guid id);
        Task<Courier?> GetByUserIdAsync(Guid userId);
    }
}
