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
        [Authorize (Roles = "Admin")]
        public async Task<IActionResult> CreateCourier([FromBody] CreateCourierDto dto)
        {
            try
            {
                var courier = await _courierService.CreateCourierAsync(dto);
                return CreatedAtAction(nameof(GetCourierById), new { id = courier.Id }, courier);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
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
        public async Task<IActionResult> ToggleWorkingStatus([FromRoute] Guid courierId)
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(new { message = "Invalid token claims." });
            }

            try
            {
                var isActive = await _courierService.ToggleWorkingStatusAsync(courierId, userId);
                return Ok(isActive);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound (new {message = ex.Message});
            }
            catch(UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
            }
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

            try
            {
                await _courierService.UpdateLocationAsync(courierId, dto, userId);
                return NoContent();
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
            }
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
