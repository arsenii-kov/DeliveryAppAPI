using DeliveryApp.Domain.Entities;

namespace DeliveryApp.Application.Interfaces
{
    public interface IRestaurantRepository : IGenericRepository<Restaurant>
    {
        Task<Restaurant?> GetRestaurantWithMenuAsync(Guid id);

        Task<IReadOnlyList<Restaurant>?> GetActiveRestaurantsAsync();

    }
}
