using DeliveryApp.Application.DTOs.Restaurants;

namespace DeliveryApp.Application.Interfaces.ServiceInterfaces
{
    public interface IRestaurantService
    {
        Task<IReadOnlyList<RestaurantDto>> GetAllRestaurantsAsync();
        Task<RestaurantDto?> GetRestaurantByIdAsync(Guid id);
        Task<RestaurantDto> CreateRestaurantAsync(CreateRestaurantDto dto);
        Task<MenuItemDto> CreateMenuItemAsync(Guid restaurantId, CreateMenuItemDto dto);
        Task<bool> ToggleMenuItemAvailabilityAsync(Guid menuItemId, Guid restaurantId);
        Task<MenuItemDto> UpdateMenuItemAsync(Guid menuItemId, UpdateMenuItemDto dto, Guid restaurantId);
    }
}
