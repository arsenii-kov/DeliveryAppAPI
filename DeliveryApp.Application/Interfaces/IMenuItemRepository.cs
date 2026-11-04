using DeliveryApp.Domain.Entities;

namespace DeliveryApp.Application.Interfaces
{
    public interface IMenuItemRepository : IGenericRepository<MenuItem>
    {
        Task<IReadOnlyList<MenuItem>> GetItemsByRestaurantIdAsync(Guid restaurantId);
    }
}
