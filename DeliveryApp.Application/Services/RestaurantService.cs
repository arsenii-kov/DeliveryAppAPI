using DeliveryApp.Application.DTOs.Couriers;
using DeliveryApp.Application.DTOs.Restaurants;
using DeliveryApp.Application.Interfaces;
using DeliveryApp.Application.Interfaces.ServiceInterfaces;
using DeliveryApp.Domain.Entities;
using DeliveryApp.Domain.Enums;

namespace DeliveryApp.Application.Services
{
    public class RestaurantService : IRestaurantService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICacheService _cacheService;

        public RestaurantService(IUnitOfWork unitOfWork, ICacheService cacheService)
        {
            _unitOfWork = unitOfWork;
            _cacheService = cacheService;
        }

        public async Task<IReadOnlyList<RestaurantDto>> GetAllRestaurantsAsync()
        {
            var cacheKey = "restaurants:all";

            var cachedRestaurants = await _cacheService.GetAsync<List<RestaurantDto>>(cacheKey);
            if (cachedRestaurants != null)
            {
                return cachedRestaurants;
            }

            var restaurants = await _unitOfWork.Restaurants.GetActiveRestaurantsAsync(); 
            if (restaurants == null)
            {
                return new List<RestaurantDto>();
            }

            var restaurantDtos = restaurants.Select(r => new RestaurantDto
            {
                Id = r.Id,
                Name = r.Name,
                Address = r.Address,
                Latitude = r.Latitude,
                Longitude = r.Longitude,
                IsActive = r.IsActive,
                MenuItems = null,
            })
            .ToList();
                
            await _cacheService.SetAsync(cacheKey, restaurantDtos, TimeSpan.FromMinutes(10));

            return restaurantDtos;
        }

        public async Task<RestaurantDto?> GetRestaurantByIdAsync(Guid id)
        {
            var cacheKey = $"restaurant:{id}";

            var cachedRestaurant = await _cacheService.GetAsync<RestaurantDto>(cacheKey);
            if (cachedRestaurant != null)
            {
                return cachedRestaurant; 
            }

            var restaurant = await _unitOfWork.Restaurants.GetRestaurantWithMenuAsync(id);
            if (restaurant == null)
            {
                return null;
            }

            var restaurantDto = new RestaurantDto
            {
                Id = restaurant.Id,
                Name = restaurant.Name,
                Address = restaurant.Address,
                Latitude = restaurant.Latitude,
                Longitude = restaurant.Longitude,
                IsActive = restaurant.IsActive,
                MenuItems = restaurant.MenuItems?.Select(mi => new MenuItemDto
                {
                    Id = mi.Id,
                    Name = mi.Name,
                    Description = mi.Description,
                    Price = mi.Price,
                    Category = mi.Category,
                    IsAvailable = mi.IsAvailable
                }).ToList() ?? new List<MenuItemDto>()
            };

            await _cacheService.SetAsync(cacheKey, restaurantDto, TimeSpan.FromMinutes(10));

            return restaurantDto;
        }

        public async Task<RestaurantDto> CreateRestaurantAsync(CreateRestaurantDto dto)
        {
            var restaurant = new Restaurant
            {
                Name = dto.Name,
                Address = dto.Address,
                Latitude = dto.Latitude,
                Longitude = dto.Longitude,
                IsActive = true,
            };

            await _unitOfWork.Restaurants.CreateAsync(restaurant);
            await _unitOfWork.SaveChangesAsync();

            await _cacheService.RemoveAsync("restaurants:all");

            return new RestaurantDto
            {
                Id = restaurant.Id,
                Name = restaurant.Name,
                Address = restaurant.Address,
                Latitude = restaurant.Latitude,
                Longitude = restaurant.Longitude,
                IsActive = restaurant.IsActive,
                MenuItems = null,
            };
        }

        public async Task<MenuItemDto> CreateMenuItemAsync(Guid restaurantId, CreateMenuItemDto dto)
        {
            var restaurant = await _unitOfWork.Restaurants.GetByIdAsync(restaurantId);

            if (restaurant == null)
            {
                throw new KeyNotFoundException("Restaurant not found");
            }

            var menuItem = new MenuItem
            {
                RestaurantId = restaurantId,
                Name = dto.Name,
                Description = dto.Description,
                Price = dto.Price,
                Category = dto.Category,
                IsAvailable = true,
            };

            await _unitOfWork.MenuItems.CreateAsync(menuItem);
            await _unitOfWork.SaveChangesAsync();

            await _cacheService.RemoveAsync($"restaurant:{restaurantId}");

            return new MenuItemDto
            {
                Id = menuItem.Id,
                Name = menuItem.Name,
                Description = menuItem.Description,
                Price = menuItem.Price,
                Category = menuItem.Category,
                IsAvailable = menuItem.IsAvailable,
            };
        }

        public async Task<bool> ToggleMenuItemAvailabilityAsync(Guid menuItemId, Guid restaurantId)
        {
            var menuItem = await _unitOfWork.MenuItems.GetByIdAsync(menuItemId);

            if (menuItem == null)
            {
                throw new KeyNotFoundException("Menu item not found");
            }

            if (menuItem.RestaurantId != restaurantId)
            {
                throw new UnauthorizedAccessException("You can only toggle menu items of your own restaurant.");
            }

            menuItem.IsAvailable = !menuItem.IsAvailable;

            await _unitOfWork.SaveChangesAsync();

            await _cacheService.RemoveAsync($"restaurant:{restaurantId}");

            return menuItem.IsAvailable;
        }

        public async Task<MenuItemDto> UpdateMenuItemAsync(Guid menuItemId, UpdateMenuItemDto dto, Guid restaurantId)
        {
            var menuItem = await _unitOfWork.MenuItems.GetByIdAsync(menuItemId);

            if(menuItem == null)
            {
                throw new KeyNotFoundException("Menu item not found");
            }

            if (menuItem.RestaurantId != restaurantId)
            {
                throw new UnauthorizedAccessException("You can only toggle menu items of your own restaurant.");
            }

            menuItem.Name = dto.Name;
            menuItem.Description = dto.Description;
            menuItem.Price = dto.Price;

            await _unitOfWork.SaveChangesAsync();

            await _cacheService.RemoveAsync($"restaurant:{restaurantId}");

            return new MenuItemDto
            {
                Id = menuItem.Id,
                Name = menuItem.Name,
                Description = menuItem.Description,
                Price = menuItem.Price,
                Category = menuItem.Category,
                IsAvailable = menuItem.IsAvailable,
            };
        }

       
    }
}
