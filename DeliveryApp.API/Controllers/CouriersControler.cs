using DeliveryApp.Application.DTOs.Couriers;
using DeliveryApp.Application.Interfaces.ServiceInterfaces;
using Microsoft.AspNetCore.Mvc;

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
        public async Task<IActionResult> GetAvailableCouriers()
        {
            var couriers = await _courierService.GetAvailableCouriersAsync();

            return Ok(couriers);
        }

        [HttpPatch("{id:guid}/toggle-status")]
        public async Task<IActionResult> ToggleWorkingStatus([FromRoute] Guid id)
        {
            try
            {
                var isActive = await _courierService.ToggleWorkingStatusAsync(id);
                return Ok(isActive);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound (new {message = ex.Message});
            }
        }

        [HttpPatch("{id:guid}/location")]
        public async Task<IActionResult> UpdateLocation([FromRoute] Guid id, [FromBody] UpdateCourierLocationDto dto)
        {
            try
            {
                await _courierService.UpdateLocationAsync(id, dto);
                return NoContent();
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }
    }
}
