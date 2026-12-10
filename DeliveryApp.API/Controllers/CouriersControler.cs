using DeliveryApp.Application.DTOs.Couriers;
using DeliveryApp.Application.Interfaces.ServiceInterfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace DeliveryApp.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CouriersController : ControllerBase
    {
        private readonly ICourierService _courierService;

        public CouriersController(ICourierService courierService)
        {
            _courierService = courierService;
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CreateCourier([FromBody] CreateCourierDto dto)
        {
            var courier = await _courierService.CreateCourierAsync(dto);
            return CreatedAtAction(nameof(GetCourierById), new { id = courier.Id }, courier);
        }

        [HttpGet("{id:guid}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetCourierById([FromRoute] Guid id)
        {
            var courier = await _courierService.GetCourierByIdAsync(id);

            if (courier == null)
            {
                return NotFound(new { message = $"Courier with ID {id} not found." });
            }

            return Ok(courier);
        }

        [HttpGet("available")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAvailableCouriers()
        {
            var couriers = await _courierService.GetAvailableCouriersAsync();
            return Ok(couriers);
        }

        [HttpPatch("me/toggle-status")]
        [Authorize(Roles = "Courier")]
        public async Task<IActionResult> ToggleWorkingStatus()
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(new { message = "Invalid token claims." });
            }

            var isActive = await _courierService.ToggleWorkingStatusAsync(userId);
            return Ok(isActive);
        }

        [HttpPatch("{courierId:guid}/location")]
        [Authorize(Roles = "Courier")]
        public async Task<IActionResult> UpdateLocation([FromRoute] Guid courierId, [FromBody] UpdateCourierLocationDto dto)
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(new { message = "Invalid token claims." });
            }

            await _courierService.UpdateLocationAsync(courierId, dto, userId);
            return NoContent();
        }

        [HttpGet("{courierId}/location")]
        [Authorize(Roles = "Client")]
        public async Task<IActionResult> GetCourierLocation(Guid courierId)
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(new { message = "Invalid token claims." });
            }

            var location = await _courierService.GetCourierLocationAsync(courierId, userId);

            if (location == null)
            {
                return NotFound(new { message = "Courier location is currently unavailable." });
            }

            return Ok(location);
        }
    }
}
