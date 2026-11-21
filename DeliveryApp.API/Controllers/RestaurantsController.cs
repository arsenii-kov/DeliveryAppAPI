using DeliveryApp.Application.DTOs.Restaurants;
using DeliveryApp.Application.Interfaces.ServiceInterfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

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
        [AllowAnonymous]
        public async Task<IActionResult> GetAllRestaurants()
        {
            var restaurants = await _restaurantService.GetAllRestaurantsAsync();

            return Ok(restaurants);
        }

        [HttpGet("{id:guid}")]
        [AllowAnonymous]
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
        [Authorize (Roles = "Admin")]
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

        [HttpPost("menu-items")]
        [Authorize(Roles = "Restaurant")]
        public async Task<IActionResult> CreateMenuItem([FromBody] CreateMenuItemDto dto)
        {
            var userRestaurantIdClaim = User.FindFirstValue("RestaurantId");

            if (string.IsNullOrEmpty(userRestaurantIdClaim) || !Guid.TryParse(userRestaurantIdClaim, out var userRestaurantId))
            {
                return Unauthorized(new { message = "Invalid token claims." });
            }

            try
            {
                var createdMenuItem = await _restaurantService.CreateMenuItemAsync(userRestaurantId, dto);
                return Ok(createdMenuItem);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }

        [HttpPatch("menu-items/{menuItemId:guid}/toggle")]
        [Authorize (Roles = "Restaurant")]
        public async Task<IActionResult> ToggleMenuItemAvailability([FromRoute] Guid menuItemId)
        {
            var userRestaurantIdClaim = User.FindFirstValue("RestaurantId");

            if (string.IsNullOrEmpty(userRestaurantIdClaim) || !Guid.TryParse(userRestaurantIdClaim, out var userRestaurantId))
            {
                return Unauthorized(new { message = "Invalid token claims." });
            }

            try
            {
                var menuItem = await _restaurantService.ToggleMenuItemAvailabilityAsync(menuItemId, userRestaurantId);
                return Ok(new { isAvailable = menuItem });
            }
            catch(KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
            }
        }

        [HttpPut("menu-items/{menuItemId:guid}")]
        [Authorize(Roles = "Restaurant")]
        public async Task<IActionResult> UpdateMenuItem([FromRoute] Guid menuItemId, [FromBody] UpdateMenuItemDto dto)
        {
            var userRestaurantIdClaim = User.FindFirstValue("RestaurantId");

            if (string.IsNullOrEmpty(userRestaurantIdClaim) || !Guid.TryParse(userRestaurantIdClaim, out var userRestaurantId))
            {
                return Unauthorized(new { message = "Invalid token claims." });
            }

            try
            {
                var menuItem = await _restaurantService.UpdateMenuItemAsync(menuItemId, dto, userRestaurantId);
                return Ok(menuItem);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new {message = ex.Message});
            }
            catch (UnauthorizedAccessException ex)
            {   
                return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
            }
        }
    }
}
