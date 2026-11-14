using DeliveryApp.Application.DTOs.Orders;
using DeliveryApp.Application.Interfaces.ServiceInterfaces;
using DeliveryApp.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace DeliveryApp.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class OrdersController : ControllerBase
    {
        private readonly IOrderService _orderService;

        public OrdersController(IOrderService orderService)
        {
            _orderService = orderService;
        }

        [HttpPost]
        public async Task<IActionResult> CreateOrder([FromBody] CreateOrderDto dto)
        {
            try
            {
                var createdOrder = await _orderService.CreateOrderAsync(dto);
                return CreatedAtAction(nameof(GetOrderById), new { id = createdOrder.Id }, createdOrder);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }

        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetOrderById(Guid id)
        {
            var order = await _orderService.GetOrderByIdAsync(id);

            if (order == null)
            {
                return NotFound(new { message = $"Order with ID {id} not found." });
            }

            return Ok(order);
        }

        [HttpGet("user/{userId:guid}")]
        public async Task<IActionResult> GetAllUserOrders(Guid userId)
        {
            var orders = await _orderService.GetAllUserOrdersAsync(userId);

            return Ok(orders);
        }

        [HttpPost("{id:guid}/cancel")]
        public async Task<IActionResult> CancelOrder(Guid id)
        {
            var success = await _orderService.CancelOrderAsync(id);

            if (!success)
            {
                return BadRequest(new { message = "Unable to cancel order. It either does not exist or has already progressed beyond the created state." });
            }

            return Ok(new { message = "Order successfully cancelled." });
        }

        [HttpPatch("{id:guid}/status")]
        public async Task<IActionResult> UpdateOrderStatus(Guid id, [FromBody] UpdateOrderStatusDto dto)
        {
            try
            {
                await _orderService.UpdateStatusAsync(id, dto.Status, dto.UserRole);
                return Ok(new { message = $"Order status successfully updated to {dto.Status}" });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while updating status.", detail = ex.Message });
            }
        }

        [HttpPatch("{orderId:guid}/assign-courier/{courierId:guid}")]
        public async Task<IActionResult> AssignCourier(Guid orderId, Guid courierId)
        {
            try
            {
                var result = await _orderService.AssignCourierAsync(orderId, courierId);
                return Ok(result);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPatch("{orderId:guid}/complete/{courierId:guid}")]
        public async Task<IActionResult> CompleteDelivery(Guid orderId, Guid courierId)
        {
            try
            {
                var result = await _orderService.CompleteDeliveryAsync(orderId, courierId);
                return Ok(result);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new {message = ex.Message});
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}
