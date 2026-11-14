using DeliveryApp.Application.DTOs.Orders;
using DeliveryApp.Application.Interfaces;
using DeliveryApp.Application.Interfaces.ServiceInterfaces;
using DeliveryApp.Domain.Entities;
using DeliveryApp.Domain.Enums;

namespace DeliveryApp.Application.Services
{
    public class OrderService : IOrderService
    {
        private readonly IUnitOfWork _unitOfWork;
        public OrderService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<OrderDto> CreateOrderAsync(CreateOrderDto dto)
        {
            // Проверки
            var user = await _unitOfWork.Users.GetByIdAsync(dto.UserId);

            if (user == null)
            {
                throw new KeyNotFoundException("The user was not found");
            }

            var restaurant = await _unitOfWork.Restaurants.GetByIdAsync(dto.RestaurantId);

            if (restaurant == null)
            {
                throw new KeyNotFoundException("The restaurant was not found");
            }

            if (dto.OrderItems == null || !dto.OrderItems.Any())
            {
                throw new InvalidOperationException("You cannot create an order without at least one dish.");
            }


            decimal totalAmount = 0;
            var orderItems = new List<OrderItem>();

            foreach (var item in dto.OrderItems)
            {
                // Проверка позиций заказа
                var menuItem = await _unitOfWork.MenuItems.GetByIdAsync(item.MenuItemId);

                if (menuItem == null)
                {
                    throw new KeyNotFoundException("Dish not found");
                }

                if (menuItem.RestaurantId != restaurant.Id)
                {
                    throw new InvalidOperationException("The dish does not belong to this restaurant");
                }

                if (item.Quantity <= 0)
                {
                    throw new InvalidOperationException("Quantity must be greater than zero");
                }

                if (!menuItem.IsAvailable)
                {
                    throw new InvalidOperationException($"Dish '{menuItem.Name}' is currently not available");
                }

                // Расчет цены и добавление позиций заказа в список
                var itemPrice = menuItem.Price * item.Quantity;
                totalAmount += itemPrice;
                var orderItem = new OrderItem
                {
                    MenuItemId = menuItem.Id,
                    MenuItemName = menuItem.Name,
                    Quantity = item.Quantity,
                    UnitPrice = menuItem.Price
                };
                orderItems.Add(orderItem);
            }

            // Создания заказа и регистрация его через юнит оф ворк
            var order = new Order
            {
                ClientId = user.Id,
                RestaurantId = restaurant.Id,
                DeliveryAddress = dto.DeliveryAddress,
                TotalAmount = totalAmount,
                Latitude = dto.Latitude,
                Longitude = dto.Longitude,
                Status = OrderStatus.Created,
                CreatedAt = DateTime.UtcNow,
                Items = orderItems,
            };

            order.CalculateDeliveryFee(restaurant.Latitude, restaurant.Longitude);

            await _unitOfWork.Orders.CreateAsync(order);
            await _unitOfWork.SaveChangesAsync();


            return new OrderDto
            {
                Id = order.Id,
                OrderItems = order.Items.Select(oi => new OrderItemDto
                {
                    Name = oi.MenuItemName,
                    Price = oi.UnitPrice,
                    Quantity = oi.Quantity,
                }).ToList(),
                Status = order.Status.ToString(),
                CreatedAt = order.CreatedAt,
                TotalAmount = order.TotalAmount,
                DeliveryFee = order.DeliveryFee,
            };
        }



        public async Task<OrderDto?> GetOrderByIdAsync(Guid id)
        {
            var order = await _unitOfWork.Orders.GetOrderWithDetailsAsync(id);

            if (order == null)
            {
                return null;
            }

            return new OrderDto
            {
                Id = order.Id,
                OrderItems = order.Items.Select(oi => new OrderItemDto
                {
                    Name = oi.MenuItemName,
                    Price = oi.UnitPrice,
                    Quantity = oi.Quantity,
                }).ToList(),
                Status = order.Status.ToString(),
                CreatedAt = order.CreatedAt,
                TotalAmount = order.TotalAmount,
                DeliveryFee = order.DeliveryFee,
            };
        }


        public async Task<IReadOnlyList<OrderDto>> GetAllUserOrdersAsync(Guid userId)
        {
            var orders = await _unitOfWork.Orders.GetOrdersByUserIdAsync(userId);

            if (orders == null)
            {
                return new List<OrderDto>();
            }


            return orders.Select(o => new OrderDto
            {
                Id = o.Id,
                OrderItems = o.Items.Select(oi => new OrderItemDto
                {
                    Name = oi.MenuItemName,
                    Price = oi.UnitPrice,
                    Quantity = oi.Quantity,
                }).ToList(),
                Status = o.Status.ToString(),
                CreatedAt = o.CreatedAt,
                TotalAmount = o.TotalAmount,
                DeliveryFee = o.DeliveryFee,
            })
            .ToList();
        }


        public async Task<bool> CancelOrderAsync(Guid id)
        {
            var order = await _unitOfWork.Orders.GetByIdAsync(id);

            if (order == null)
            {
                return false;
            }

            if (order.Status != OrderStatus.Created)
            {
                return false;
            }

            order.Status = OrderStatus.Cancelled;

            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task UpdateStatusAsync(Guid orderId, OrderStatus newstatus, UserRole userRole)
        {
            var order = await _unitOfWork.Orders.GetByIdAsync(orderId);

            if (order == null)
            {
                throw new KeyNotFoundException("Order not found");
            }

            order.ChangeStatus(newstatus, userRole);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task<OrderDto> AssignCourierAsync(Guid orderId, Guid courierId)
        {
            var order = await _unitOfWork.Orders.GetByIdAsync(orderId);

            if (order == null)
            {
                throw new KeyNotFoundException("Order not found");
            }

            var courier = await _unitOfWork.Couriers.GetCourierWithActiveOrdersAsync(courierId);

            if (courier == null)
            {
                throw new KeyNotFoundException("Courier not found");
            }

            if (!courier.IsActive)
            {
                throw new InvalidOperationException("Courier is currently not active/on shift");
            }

            if (courier.Orders.Count >= 2)
            {
                throw new InvalidOperationException("Courier is busy");
            }

            order.AssignCourier(courier.Id);
            await _unitOfWork.SaveChangesAsync();

            return new OrderDto
            {
                Id = order.Id,
                Status = order.Status.ToString(),
                CreatedAt = order.CreatedAt,
                TotalAmount = order.TotalAmount,
                DeliveryFee = order.DeliveryFee,
            };
        }

        public async Task<OrderDto> CompleteDeliveryAsync(Guid orderId, Guid courierId)
        {
            var order = await _unitOfWork.Orders.GetByIdAsync(orderId);
            
            if (order == null)
            {
                throw new KeyNotFoundException("Order not found");
            }

            var courier = await _unitOfWork.Couriers.GetByIdAsync(courierId);

            if (courier == null)
            {
                throw new KeyNotFoundException("Courier not found");
            }

            order.CompleteDelivery(courier.Id);
            courier.AddDeliveryReward(order.DeliveryFee);
            await _unitOfWork.SaveChangesAsync();

            return new OrderDto
            {
                Id = order.Id,
                Status = order.Status.ToString(),
                CreatedAt = order.CreatedAt,
                TotalAmount = order.TotalAmount,
                DeliveryFee = order.DeliveryFee,
            };
        }
    }
}