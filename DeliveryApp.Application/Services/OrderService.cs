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
        private readonly IOrderNotificationService _notificationService;

        public OrderService(IUnitOfWork unitOfWork, IOrderNotificationService notificationService)
        {
            _unitOfWork = unitOfWork;
            _notificationService = notificationService;
        }

        public async Task<OrderDto> CreateOrderAsync(Guid clientId, CreateOrderDto dto)
        {
            var user = await _unitOfWork.Users.GetByIdAsync(clientId);

            if (user == null)
            {
                throw new KeyNotFoundException("The user was not found");
            }

            var restaurant = await _unitOfWork.Restaurants.GetByIdAsync(dto.RestaurantId);

            if (restaurant == null)
            {
                throw new KeyNotFoundException("The restaurant was not found");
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

            var orderDto = new OrderDto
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

            await _notificationService.NotifyOrderCreatedAsync(order.RestaurantId, orderDto);

            return orderDto;
        }


        public async Task<OrderDto?> GetOrderByIdAsync(Guid id, UserRole userRole, Guid userId, Guid? userRestaurantId)
        {
            var order = await _unitOfWork.Orders.GetOrderWithDetailsAsync(id);

            if (order == null)
            {
                return null;
            }

            if(userRole == UserRole.Client)
            {
                if(order.ClientId != userId)
                {
                    throw new UnauthorizedAccessException("You can get only your own orders.");
                }
            }

            if (userRole == UserRole.Restaurant)
            {
                if (order.RestaurantId != userRestaurantId)
                {
                    throw new UnauthorizedAccessException("You can only get your restaurant's orders.");
                }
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

        public async Task<IReadOnlyList<OrderDto>> GetAllRestaurantOrdersAsync(Guid restaurantId)
        {
            var orders = await _unitOfWork.Orders.GetOrdersByRestaurantIdAsync(restaurantId);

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


        public async Task<bool> CancelOrderAsync(Guid id, Guid userId, UserRole userRole, Guid? userRestaurantId)
        {
            var order = await _unitOfWork.Orders.GetOrderWithDetailsAsync(id);

            if (order == null)
            {
                return false;
            }

            if (userRole == UserRole.Client && order.ClientId != userId)
            {
                throw new UnauthorizedAccessException("You can only cancel your own orders.");
            }

            if (userRole == UserRole.Restaurant && order.RestaurantId != userRestaurantId)
            {
                throw new UnauthorizedAccessException("You can only cancel your restaurant's orders.");
            }

            order.ChangeStatus(OrderStatus.Cancelled, userRole);

            await _unitOfWork.SaveChangesAsync();

            await _notificationService.NotifyOrderStatusChangedAsync(order.Id, order.ClientId, order.RestaurantId, order.Courier?.UserId, order.Status.ToString());

            return true;
        }

        public async Task UpdateStatusAsync(Guid orderId, OrderStatus newstatus, Guid userId, UserRole userRole, Guid? userRestaurantId = null)
        {
            var order = await _unitOfWork.Orders.GetOrderWithDetailsAsync(orderId);

            if (order == null)
            {
                throw new KeyNotFoundException("Order not found");
            }

            if (userRole == UserRole.Client && order.ClientId != userId)
            {
                throw new UnauthorizedAccessException("You can only cancel your own orders.");
            }

            if (userRole == UserRole.Restaurant && order.RestaurantId != userRestaurantId)
            {
                throw new UnauthorizedAccessException("You can only manage orders for your own restaurant.");
            }

            if (userRole == UserRole.Courier)
            {
                var courier = await _unitOfWork.Couriers.GetByUserIdAsync(userId);
                if (courier == null || order.CourierId != courier.Id)
                {
                    throw new UnauthorizedAccessException("You can only change the status of your own order.");
                }

                if(newstatus == OrderStatus.Delivered)
                {
                    throw new InvalidOperationException("Use the complete delivery endpoint to mark an order as delivered.");
                }
            }

            order.ChangeStatus(newstatus, userRole);
            await _unitOfWork.SaveChangesAsync();

            await _notificationService.NotifyOrderStatusChangedAsync(order.Id, order.ClientId, order.RestaurantId, order.Courier?.UserId, order.Status.ToString());
        }

        public async Task<OrderDto> CompleteDeliveryAsync(Guid orderId, Guid userId)
        {
            var order = await _unitOfWork.Orders.GetByIdAsync(orderId);
            
            if (order == null)
            {
                throw new KeyNotFoundException("Order not found");
            }
            
            var courier = await _unitOfWork.Couriers.GetByUserIdAsync(userId);

            if (courier == null)
            {
                throw new KeyNotFoundException("Courier not found");
            }

            if(order.CourierId != courier.Id)
            {
                throw new UnauthorizedAccessException("You can only complete your own deliveries.");
            }

            order.CompleteDelivery(courier.Id);
            courier.AddDeliveryReward(order.DeliveryFee);
            await _unitOfWork.SaveChangesAsync();

            await _notificationService.NotifyOrderStatusChangedAsync(order.Id, order.ClientId, order.RestaurantId, courier.UserId, order.Status.ToString());

            return new OrderDto
            {
                Id = order.Id,
                Status = order.Status.ToString(),
                CreatedAt = order.CreatedAt,
                TotalAmount = order.TotalAmount,
                DeliveryFee = order.DeliveryFee,
            };
        }

        public async Task<IReadOnlyList<CourierDeliveryDto>> GetActiveCourierOrdersAsync(Guid userId)
        {
            var courier = await _unitOfWork.Couriers.GetByUserIdAsync(userId);

            if (courier == null)
            {
                throw new KeyNotFoundException("Courier not found");
            }

            var orders = await _unitOfWork.Orders.GetActiveCourierOrdersAsync(courier.Id);

            return orders.Select(o => new CourierDeliveryDto
            {
                OrderId = o.Id,
                RestaurantName = o.Restaurant.Name,
                RestaurantAddress = o.Restaurant.Address,
                RestaurantLatitude = o.Restaurant.Latitude,
                RestaurantLongitude = o.Restaurant.Longitude,
                DeliveryAddress = o.DeliveryAddress,
                Status = o.Status.ToString(),
                DeliveryFee = o.DeliveryFee,
                CreatedAt = o.CreatedAt,
                OrderItems = o.Items.Select(oi => new OrderItemDto
                {
                    Name = oi.MenuItemName,
                    Price = oi.UnitPrice,
                    Quantity = oi.Quantity,
                }).ToList(),
            }).ToList();
        }

        public async Task<IReadOnlyList<AvailableOrderDto>> GetAvailableOrdersAsync()
        {
            var orders = await _unitOfWork.Orders.GetAvailableOrdersAsync();
            
            if(orders == null)
            {
                return new List<AvailableOrderDto>();
            }

            return orders.Select(o => new AvailableOrderDto
            {
                OrderId = o.Id,
                RestaurantName = o.Restaurant.Name,
                RestaurantAddress = o.Restaurant.Address,
                RestaurantLatitude = o.Restaurant.Latitude,
                RestaurantLongitude = o.Restaurant.Longitude,
                DeliveryAddress = o.DeliveryAddress,
                Status = o.Status.ToString(),
                DeliveryFee = o.DeliveryFee,
                CreatedAt = o.CreatedAt,
            }).ToList();
        }

        public async Task<CourierDeliveryDto> TakeOrderAsync(Guid orderId, Guid userId)
        {
            var courier = await _unitOfWork.Couriers.GetByUserIdAsync(userId);

            if (courier == null)
            {
                throw new KeyNotFoundException("Courier was not found");
            }

            if (!courier.IsActive)
            {
                throw new InvalidOperationException("Courier is currently not active/on shift");
            }

            var activeOrders = await _unitOfWork.Orders.GetActiveCourierOrdersAsync(courier.Id);

            if (activeOrders.Count >= 2)
            {
                throw new InvalidOperationException("Courier is busy");
            }

            var order = await _unitOfWork.Orders.GetOrderWithDetailsAsync(orderId);

            if (order == null)
            {
                throw new KeyNotFoundException("Order was not found");
            }

            order.AssignCourier(courier.Id);
            await _unitOfWork.SaveChangesAsync();

            await _notificationService.NotifyOrderStatusChangedAsync(order.Id, order.ClientId, order.RestaurantId, courier.UserId, order.Status.ToString());

            return new CourierDeliveryDto
            {
                OrderId = order.Id,
                RestaurantName = order.Restaurant.Name,
                RestaurantAddress = order.Restaurant.Address,
                RestaurantLatitude = order.Restaurant.Latitude,
                RestaurantLongitude = order.Restaurant.Longitude,
                DeliveryAddress = order.DeliveryAddress,
                Status = order.Status.ToString(),
                DeliveryFee = order.DeliveryFee,
                CreatedAt = order.CreatedAt,
                OrderItems = order.Items.Select(oi => new OrderItemDto
                {
                    Name = oi.MenuItemName,
                    Price = oi.UnitPrice,
                    Quantity = oi.Quantity,
                }).ToList(),
            };
        }
    }
}