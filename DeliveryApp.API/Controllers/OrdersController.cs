using DeliveryApp.Application.DTOs.Orders;
using DeliveryApp.Application.Exceptions;
using DeliveryApp.Application.Interfaces.ServiceInterfaces;
using DeliveryApp.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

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
        [Authorize(Roles = "Client")]
        public async Task<IActionResult> CreateOrder([FromBody] CreateOrderDto dto)
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var clientId))
            {
                return Unauthorized(new { message = "Invalid token claims." });
            }

            try
            {
                var createdOrder = await _orderService.CreateOrderAsync(clientId, dto);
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
        [Authorize(Roles = "Client, Restaurant, Admin")]
        public async Task<IActionResult> GetOrderById(Guid id)
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var userRoleClaim = User.FindFirstValue(ClaimTypes.Role);

            if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId) ||
                string.IsNullOrEmpty(userRoleClaim) || !Enum.TryParse<UserRole>(userRoleClaim, out var userRole))
            {
                return Unauthorized(new { message = "Invalid token claims." });
            }

            Guid? userRestaurantId = null;
            if (userRole == UserRole.Restaurant)
            {
                var userRestaurantIdClaim = User.FindFirstValue("RestaurantId");
                if (string.IsNullOrEmpty(userRestaurantIdClaim) || !Guid.TryParse(userRestaurantIdClaim, out var parsedRestaurantId))
                {
                    return Unauthorized(new { message = "Invalid token claims." });
                }
                userRestaurantId = parsedRestaurantId;
            }

            try
            {
                var order = await _orderService.GetOrderByIdAsync(id, userRole, userId, userRestaurantId);

                if (order == null)
                {
                    return NotFound(new { message = $"Order with ID {id} not found." });
                }

                return Ok(order);
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
            }
        }

        [HttpGet("my")]
        [Authorize(Roles = "Client")]
        public async Task<IActionResult> GetMyOrders()
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(new { message = "Invalid token claims." });
            }

            var orders = await _orderService.GetAllUserOrdersAsync(userId);

            return Ok(orders);
        }

        [HttpGet("restaurant/my")]
        [Authorize(Roles = "Restaurant")]
        public async Task<IActionResult> GetRestaurantOrders()
        {
            var userRestaurantIdClaim = User.FindFirstValue("RestaurantId");

            if (string.IsNullOrEmpty(userRestaurantIdClaim) || !Guid.TryParse(userRestaurantIdClaim, out var userRestaurantId))
            {
                return Unauthorized(new { message = "Invalid token claims." });
            }

            var orders = await _orderService.GetAllRestaurantOrdersAsync(userRestaurantId);
            return Ok(orders);
        }

        [HttpPost("{id:guid}/cancel")]
        [Authorize(Roles = "Client, Restaurant, Admin")]
        public async Task<IActionResult> CancelOrder(Guid id)
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var userRoleClaim = User.FindFirstValue(ClaimTypes.Role);

            if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId) ||
                string.IsNullOrEmpty(userRoleClaim) || !Enum.TryParse<UserRole>(userRoleClaim, out var userRole))
            {
                return Unauthorized(new { message = "Invalid token claims." });
            }

            Guid? userRestaurantId = null;
            if (userRole == UserRole.Restaurant)
            {
                var userRestaurantIdClaim = User.FindFirstValue("RestaurantId");
                if (string.IsNullOrEmpty(userRestaurantIdClaim) || !Guid.TryParse(userRestaurantIdClaim, out var parsedRestaurantId))
                {
                    return Unauthorized(new { message = "Invalid token claims." });
                }
                userRestaurantId = parsedRestaurantId;
            }

            try
            {
                var success = await _orderService.CancelOrderAsync(id, userId, userRole, userRestaurantId);

                if (!success)
                {
                    return BadRequest(new { message = "Unable to cancel order. It either does not exist or has already progressed beyond the created state." });
                }

                return Ok(new { message = "Order successfully cancelled." });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (ConcurrencyException ex)
            {
                return Conflict(new { message = ex.Message });
            }
        }

        [HttpPatch("{id:guid}/status")]
        [Authorize(Roles = "Client,Restaurant,Courier,Admin")]
        public async Task<IActionResult> UpdateOrderStatus(Guid id, [FromBody] UpdateOrderStatusDto dto)
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var userRoleClaim = User.FindFirstValue(ClaimTypes.Role);

            if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId) ||
                string.IsNullOrEmpty(userRoleClaim) || !Enum.TryParse<UserRole>(userRoleClaim, out var userRole))
            {
                return Unauthorized(new { message = "Invalid token claims." });
            }

            Guid? userRestaurantId = null;
            if (userRole == UserRole.Restaurant)
            {
                var restaurantIdClaim = User.FindFirstValue("RestaurantId");
                if (string.IsNullOrEmpty(restaurantIdClaim) || !Guid.TryParse(restaurantIdClaim, out var parsedRestaurantId))
                {
                    return Unauthorized(new { message = "RestaurantId claim is missing for restaurant user." });
                }
                userRestaurantId = parsedRestaurantId;
            }

            try
            {
                await _orderService.UpdateStatusAsync(id, dto.Status, userId, userRole, userRestaurantId);
                return Ok(new { message = $"Order status successfully updated to {dto.Status}" });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (ConcurrencyException ex)
            {
                return Conflict(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while updating status.", detail = ex.Message });
            }
        }

        [HttpPatch("{orderId:guid}/complete")]
        [Authorize(Roles = "Courier")]
        public async Task<IActionResult> CompleteDelivery(Guid orderId)
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(new { message = "Invalid token claims." });
            }

            try
            {
                var result = await _orderService.CompleteDeliveryAsync(orderId, userId);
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
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(403, new { message = ex.Message });
            }
            catch (ConcurrencyException ex)
            {
                return Conflict(new { message = ex.Message });
            }
        }

        [HttpGet("my-deliveries")]
        [Authorize(Roles = "Courier")]
        public async Task<IActionResult> GetMyDeliveries()
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(new { message = "Invalid token claims." });
            }

            try
            {
                var deliveries = await _orderService.GetActiveCourierOrdersAsync(userId);
                return Ok(deliveries);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }

        [HttpGet("available")]
        [Authorize(Roles = "Courier")]
        public async Task<IActionResult> GetAvailableOrdersAsync()
        {
            var orders = await _orderService.GetAvailableOrdersAsync();
            return Ok(orders);
        }

        [HttpPost("{orderId}/take")]
        [Authorize(Roles = "Courier")]
        public async Task<IActionResult> TakeOrderAsync(Guid orderId)
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(new { message = "Invalid token claims." });
            }

            try
            {
                var takenOrder = await _orderService.TakeOrderAsync(orderId, userId);
                return Ok(takenOrder);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (ConcurrencyException ex)
            {
                return Conflict(new { message = ex.Message });
            }
        }
    }
}
