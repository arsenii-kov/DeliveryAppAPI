using DeliveryApp.Application.DTOs.Restaurants;
using DeliveryApp.Application.Interfaces.ServiceInterfaces;
using Microsoft.AspNetCore.Mvc;

namespace DeliveryApp.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class RestaurantsController : ControllerBase
    {
        private readonly IRestaurantService _restaurantService;
        public RestaurantsController(IRestaurantService restaurantService)
        {
            _restaurantService = restaurantService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAllRestaurants()
        {
            var restaurants = await _restaurantService.GetAllRestaurantsAsync();

            return Ok(restaurants);
        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetRestaurantById([FromRoute] Guid id)
        {
            var restaurant = await _restaurantService.GetRestaurantByIdAsync(id);

            if (restaurant == null)
            {
                return NotFound(new { message = $"Restaurant with ID {id} not found." });
            }

            return Ok(restaurant);
        }

        [HttpPost]
        public async Task<IActionResult> CreateRestaurant([FromBody] CreateRestaurantDto dto)
        {
            try
            {
                var createdRestaurant = await _restaurantService.CreateRestaurantAsync(dto);
                return CreatedAtAction(nameof(GetRestaurantById), new { id = createdRestaurant.Id }, createdRestaurant);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new {message = ex.Message});
            }
        }

        [HttpPost("{restaurantId:guid}/menu-items")]
        public async Task<IActionResult> CreateMenuItemAsync([FromRoute] Guid restaurantId, [FromBody] CreateMenuItemDto dto)
        {
            try
            {
                var createdMenuItem = await _restaurantService.CreateMenuItemAsync(restaurantId, dto);
                return Ok(createdMenuItem);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }

        [HttpPatch("menu-items/{menuItemId:guid}/toggle")]
        public async Task<IActionResult> ToggleMenuItemAvailabilityAsync([FromRoute] Guid menuItemId)
        {
            try
            {
                var menuItem = await _restaurantService.ToggleMenuItemAvailabilityAsync(menuItemId);
                return Ok(new { isAvailable = menuItem });
            }
            catch(KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }

        [HttpPut("menu-items/{menuItemId:guid}")]
        public async Task<IActionResult> UpdateMenuItem(Guid menuItemId, UpdateMenuItemDto dto)
        {
            try
            {
                var menuItem = await _restaurantService.UpdateMenuItemAsync(menuItemId, dto);
                return Ok(new {menuItem});
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new {message = ex.Message});
            }
        }
    }
}
