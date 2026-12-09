using DeliveryApp.Application.DTOs.Orders;
using DeliveryApp.Application.Exceptions;
using DeliveryApp.Application.Interfaces;
using DeliveryApp.Application.Services;
using DeliveryApp.Domain.Entities;
using DeliveryApp.Domain.Enums;
using Moq;

namespace DeliveryApp.Tests.Application.Services
{
    public class OrderServiceTests
    {
        private readonly Mock<IUnitOfWork> _unitOfWorkMock;
        private readonly Mock<IUserRepository> _userRepositoryMock;
        private readonly Mock<IRestaurantRepository> _restaurantRepositoryMock;
        private readonly Mock<IMenuItemRepository> _menuItemRepositoryMock;
        private readonly Mock<IOrderRepository> _orderRepositoryMock;
        private readonly Mock<ICourierRepository> _courierRepositoryMock;
        private readonly Mock<IOrderNotificationService> _notificationServiceMock;
        private readonly OrderService _sut;

        public OrderServiceTests()
        {
            _unitOfWorkMock = new Mock<IUnitOfWork>();
            _userRepositoryMock = new Mock<IUserRepository>();
            _restaurantRepositoryMock = new Mock<IRestaurantRepository>();
            _menuItemRepositoryMock = new Mock<IMenuItemRepository>();
            _orderRepositoryMock = new Mock<IOrderRepository>();
            _courierRepositoryMock = new Mock<ICourierRepository>();
            _notificationServiceMock = new Mock<IOrderNotificationService>();

            _unitOfWorkMock.Setup(u => u.Users).Returns(_userRepositoryMock.Object);
            _unitOfWorkMock.Setup(u => u.Restaurants).Returns(_restaurantRepositoryMock.Object);
            _unitOfWorkMock.Setup(u => u.MenuItems).Returns(_menuItemRepositoryMock.Object);
            _unitOfWorkMock.Setup(u => u.Orders).Returns(_orderRepositoryMock.Object);
            _unitOfWorkMock.Setup(u => u.Couriers).Returns(_courierRepositoryMock.Object);

            _sut = new OrderService(_unitOfWorkMock.Object, _notificationServiceMock.Object);
        }

        [Fact]
        public async Task CreateOrderAsync_WhenClientNotFound_ShouldThrowKeyNotFoundException()
        {
            var clientId = Guid.NewGuid();
            var dto = new CreateOrderDto { RestaurantId = Guid.NewGuid(), OrderItems = new List<CreateOrderItemDto>() };

            _userRepositoryMock.Setup(r => r.GetByIdAsync(clientId)).ReturnsAsync((User?)null);

            await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.CreateOrderAsync(clientId, dto));
        }

        [Fact]
        public async Task CreateOrderAsync_WhenRestaurantNotFound_ShouldThrowKeyNotFoundException()
        {
            var clientId = Guid.NewGuid();
            var restaurantId = Guid.NewGuid();
            var dto = new CreateOrderDto { RestaurantId = restaurantId, OrderItems = new List<CreateOrderItemDto>() };

            _userRepositoryMock.Setup(r => r.GetByIdAsync(clientId)).ReturnsAsync(new User { Id = clientId });
            _restaurantRepositoryMock.Setup(r => r.GetByIdAsync(restaurantId)).ReturnsAsync((Restaurant?)null);

            await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.CreateOrderAsync(clientId, dto));
        }

        [Fact]
        public async Task CreateOrderAsync_WhenMenuItemNotFound_ShouldThrowKeyNotFoundException()
        {
            var clientId = Guid.NewGuid();
            var restaurantId = Guid.NewGuid();
            var menuItemId = Guid.NewGuid();
            var dto = new CreateOrderDto
            {
                RestaurantId = restaurantId,
                OrderItems = new List<CreateOrderItemDto> { new() { MenuItemId = menuItemId, Quantity = 1 } }
            };

            _userRepositoryMock.Setup(r => r.GetByIdAsync(clientId)).ReturnsAsync(new User { Id = clientId });
            _restaurantRepositoryMock.Setup(r => r.GetByIdAsync(restaurantId)).ReturnsAsync(new Restaurant { Id = restaurantId });
            _menuItemRepositoryMock.Setup(r => r.GetByIdAsync(menuItemId)).ReturnsAsync((MenuItem?)null);

            await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.CreateOrderAsync(clientId, dto));
        }

        [Fact]
        public async Task CreateOrderAsync_WhenMenuItemBelongsToAnotherRestaurant_ShouldThrowInvalidOperationException()
        {
            var clientId = Guid.NewGuid();
            var restaurantId = Guid.NewGuid();
            var menuItemId = Guid.NewGuid();
            var dto = new CreateOrderDto
            {
                RestaurantId = restaurantId,
                OrderItems = new List<CreateOrderItemDto> { new() { MenuItemId = menuItemId, Quantity = 1 } }
            };

            _userRepositoryMock.Setup(r => r.GetByIdAsync(clientId)).ReturnsAsync(new User { Id = clientId });
            _restaurantRepositoryMock.Setup(r => r.GetByIdAsync(restaurantId)).ReturnsAsync(new Restaurant { Id = restaurantId });
            _menuItemRepositoryMock.Setup(r => r.GetByIdAsync(menuItemId)).ReturnsAsync(new MenuItem
            {
                Id = menuItemId,
                RestaurantId = Guid.NewGuid(),
                IsAvailable = true
            });

            await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.CreateOrderAsync(clientId, dto));
        }

        [Fact]
        public async Task CreateOrderAsync_WhenMenuItemIsUnavailable_ShouldThrowInvalidOperationException()
        {
            var clientId = Guid.NewGuid();
            var restaurantId = Guid.NewGuid();
            var menuItemId = Guid.NewGuid();
            var dto = new CreateOrderDto
            {
                RestaurantId = restaurantId,
                OrderItems = new List<CreateOrderItemDto> { new() { MenuItemId = menuItemId, Quantity = 1 } }
            };

            _userRepositoryMock.Setup(r => r.GetByIdAsync(clientId)).ReturnsAsync(new User { Id = clientId });
            _restaurantRepositoryMock.Setup(r => r.GetByIdAsync(restaurantId)).ReturnsAsync(new Restaurant { Id = restaurantId });
            _menuItemRepositoryMock.Setup(r => r.GetByIdAsync(menuItemId)).ReturnsAsync(new MenuItem
            {
                Id = menuItemId,
                RestaurantId = restaurantId,
                Name = "Ramen",
                IsAvailable = false
            });

            await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.CreateOrderAsync(clientId, dto));
        }

        [Fact]
        public async Task CreateOrderAsync_WhenValid_ShouldCalculateTotalAndDeliveryFeeSaveAndNotifyRestaurant()
        {
            var clientId = Guid.NewGuid();
            var restaurantId = Guid.NewGuid();
            var item1Id = Guid.NewGuid();
            var item2Id = Guid.NewGuid();

            var dto = new CreateOrderDto
            {
                RestaurantId = restaurantId,
                DeliveryAddress = "Main Street 10",
                Latitude = 50.0,
                Longitude = 30.0,
                OrderItems = new List<CreateOrderItemDto>
                {
                    new() { MenuItemId = item1Id, Quantity = 2 },
                    new() { MenuItemId = item2Id, Quantity = 1 }
                }
            };

            _userRepositoryMock.Setup(r => r.GetByIdAsync(clientId)).ReturnsAsync(new User { Id = clientId });
            _restaurantRepositoryMock.Setup(r => r.GetByIdAsync(restaurantId)).ReturnsAsync(new Restaurant
            {
                Id = restaurantId,
                Latitude = 50.0,
                Longitude = 30.0
            });
            _menuItemRepositoryMock.Setup(r => r.GetByIdAsync(item1Id)).ReturnsAsync(new MenuItem
            {
                Id = item1Id,
                RestaurantId = restaurantId,
                Name = "Pizza",
                Price = 12.00m,
                IsAvailable = true
            });
            _menuItemRepositoryMock.Setup(r => r.GetByIdAsync(item2Id)).ReturnsAsync(new MenuItem
            {
                Id = item2Id,
                RestaurantId = restaurantId,
                Name = "Cola",
                Price = 3.00m,
                IsAvailable = true
            });

            Order? capturedOrder = null;
            _orderRepositoryMock
                .Setup(r => r.CreateAsync(It.IsAny<Order>()))
                .Callback<Order>(o => capturedOrder = o)
                .Returns(Task.CompletedTask);
            _unitOfWorkMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

            var result = await _sut.CreateOrderAsync(clientId, dto);

            Assert.NotNull(capturedOrder);
            Assert.Equal(capturedOrder.Id, result.Id);
            Assert.Equal(OrderStatus.Created.ToString(), result.Status);
            Assert.Equal(5.00m, result.DeliveryFee);
            Assert.Equal(32.00m, result.TotalAmount); // (12*2 + 3*1) + 5.00 base fee
            Assert.Equal(2, result.OrderItems.Count);

            _orderRepositoryMock.Verify(r => r.CreateAsync(It.IsAny<Order>()), Times.Once);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
            _notificationServiceMock.Verify(
                n => n.NotifyOrderCreatedAsync(restaurantId, It.Is<OrderDto>(d => d.Id == capturedOrder.Id)),
                Times.Once);
        }

        [Fact]
        public async Task GetOrderByIdAsync_WhenOrderNotFound_ShouldReturnNull()
        {
            var orderId = Guid.NewGuid();
            _orderRepositoryMock.Setup(r => r.GetOrderWithDetailsAsync(orderId)).ReturnsAsync((Order?)null);

            var result = await _sut.GetOrderByIdAsync(orderId, UserRole.Admin, Guid.NewGuid(), null);

            Assert.Null(result);
        }

        [Fact]
        public async Task GetOrderByIdAsync_WhenClientRequestsAnotherClientsOrder_ShouldThrowUnauthorizedAccessException()
        {
            var order = new Order { Id = Guid.NewGuid(), ClientId = Guid.NewGuid(), RestaurantId = Guid.NewGuid() };
            _orderRepositoryMock.Setup(r => r.GetOrderWithDetailsAsync(order.Id)).ReturnsAsync(order);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => _sut.GetOrderByIdAsync(order.Id, UserRole.Client, Guid.NewGuid(), null));
        }

        [Fact]
        public async Task GetOrderByIdAsync_WhenRestaurantRequestsAnotherRestaurantsOrder_ShouldThrowUnauthorizedAccessException()
        {
            var order = new Order { Id = Guid.NewGuid(), ClientId = Guid.NewGuid(), RestaurantId = Guid.NewGuid() };
            _orderRepositoryMock.Setup(r => r.GetOrderWithDetailsAsync(order.Id)).ReturnsAsync(order);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => _sut.GetOrderByIdAsync(order.Id, UserRole.Restaurant, Guid.NewGuid(), Guid.NewGuid()));
        }

        [Fact]
        public async Task GetOrderByIdAsync_WhenOwnerClientRequestsOrder_ShouldReturnMappedOrderDto()
        {
            var clientId = Guid.NewGuid();
            var order = new Order
            {
                Id = Guid.NewGuid(),
                ClientId = clientId,
                RestaurantId = Guid.NewGuid(),
                Status = OrderStatus.Cooking,
                TotalAmount = 40m,
                DeliveryFee = 6m,
                CreatedAt = DateTime.UtcNow,
                Items = new List<OrderItem>
                {
                    new() { MenuItemName = "Sushi", UnitPrice = 17m, Quantity = 2 }
                }
            };

            _orderRepositoryMock.Setup(r => r.GetOrderWithDetailsAsync(order.Id)).ReturnsAsync(order);

            var result = await _sut.GetOrderByIdAsync(order.Id, UserRole.Client, clientId, null);

            Assert.NotNull(result);
            Assert.Equal(order.Id, result.Id);
            Assert.Equal("Cooking", result.Status);
            Assert.Single(result.OrderItems);
            Assert.Equal("Sushi", result.OrderItems[0].Name);
        }

        [Fact]
        public async Task GetOrderByIdAsync_WhenRestaurantOwnerOrAdminRequestsOrder_ShouldReturnOrderDto()
        {
            var restaurantId = Guid.NewGuid();
            var order = new Order { Id = Guid.NewGuid(), ClientId = Guid.NewGuid(), RestaurantId = restaurantId, Status = OrderStatus.Confirmed };
            _orderRepositoryMock.Setup(r => r.GetOrderWithDetailsAsync(order.Id)).ReturnsAsync(order);

            var restaurantResult = await _sut.GetOrderByIdAsync(order.Id, UserRole.Restaurant, Guid.NewGuid(), restaurantId);
            var adminResult = await _sut.GetOrderByIdAsync(order.Id, UserRole.Admin, Guid.NewGuid(), null);

            Assert.NotNull(restaurantResult);
            Assert.NotNull(adminResult);
            Assert.Equal(order.Id, restaurantResult.Id);
            Assert.Equal(order.Id, adminResult.Id);
        }

        [Fact]
        public async Task GetAllUserOrdersAsync_WhenOrdersExist_ShouldReturnMappedList()
        {
            var userId = Guid.NewGuid();
            var orders = new List<Order>
            {
                new()
                {
                    Id = Guid.NewGuid(),
                    Status = OrderStatus.Delivered,
                    TotalAmount = 25m,
                    DeliveryFee = 5m,
                    Items = new List<OrderItem> { new() { MenuItemName = "Burger", UnitPrice = 20m, Quantity = 1 } }
                }
            };

            _orderRepositoryMock.Setup(r => r.GetOrdersByUserIdAsync(userId)).ReturnsAsync(orders);

            var result = await _sut.GetAllUserOrdersAsync(userId);

            Assert.Single(result);
            Assert.Equal(orders[0].Id, result[0].Id);
            Assert.Single(result[0].OrderItems);
        }

        [Fact]
        public async Task GetAllUserOrdersAsync_WhenRepositoryReturnsNull_ShouldReturnEmptyList()
        {
            var userId = Guid.NewGuid();
            _orderRepositoryMock.Setup(r => r.GetOrdersByUserIdAsync(userId)).ReturnsAsync((IReadOnlyList<Order>)null!);

            var result = await _sut.GetAllUserOrdersAsync(userId);

            Assert.Empty(result);
        }

        [Fact]
        public async Task GetAllRestaurantOrdersAsync_WhenOrdersExist_ShouldReturnMappedList()
        {
            var restaurantId = Guid.NewGuid();
            var orders = new List<Order>
            {
                new() { Id = Guid.NewGuid(), RestaurantId = restaurantId, Status = OrderStatus.Created, TotalAmount = 15m, DeliveryFee = 5m }
            };

            _orderRepositoryMock.Setup(r => r.GetOrdersByRestaurantIdAsync(restaurantId)).ReturnsAsync(orders);

            var result = await _sut.GetAllRestaurantOrdersAsync(restaurantId);

            Assert.Single(result);
            Assert.Equal(orders[0].Id, result[0].Id);
        }

        [Fact]
        public async Task GetAllRestaurantOrdersAsync_WhenRepositoryReturnsNull_ShouldReturnEmptyList()
        {
            var restaurantId = Guid.NewGuid();
            _orderRepositoryMock.Setup(r => r.GetOrdersByRestaurantIdAsync(restaurantId)).ReturnsAsync((IReadOnlyList<Order>)null!);

            var result = await _sut.GetAllRestaurantOrdersAsync(restaurantId);

            Assert.Empty(result);
        }

        [Fact]
        public async Task CancelOrderAsync_WhenOrderNotFound_ShouldReturnFalse()
        {
            var orderId = Guid.NewGuid();
            _orderRepositoryMock.Setup(r => r.GetOrderWithDetailsAsync(orderId)).ReturnsAsync((Order?)null);

            var result = await _sut.CancelOrderAsync(orderId, Guid.NewGuid(), UserRole.Client, null);

            Assert.False(result);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CancelOrderAsync_WhenClientDoesNotOwnOrder_ShouldThrowUnauthorizedAccessException()
        {
            var order = new Order { Id = Guid.NewGuid(), ClientId = Guid.NewGuid(), Status = OrderStatus.Created };
            _orderRepositoryMock.Setup(r => r.GetOrderWithDetailsAsync(order.Id)).ReturnsAsync(order);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => _sut.CancelOrderAsync(order.Id, Guid.NewGuid(), UserRole.Client, null));
        }

        [Fact]
        public async Task CancelOrderAsync_WhenRestaurantDoesNotOwnOrder_ShouldThrowUnauthorizedAccessException()
        {
            var order = new Order { Id = Guid.NewGuid(), RestaurantId = Guid.NewGuid(), Status = OrderStatus.Created };
            _orderRepositoryMock.Setup(r => r.GetOrderWithDetailsAsync(order.Id)).ReturnsAsync(order);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => _sut.CancelOrderAsync(order.Id, Guid.NewGuid(), UserRole.Restaurant, Guid.NewGuid()));
        }

        [Fact]
        public async Task CancelOrderAsync_WhenValidClientCancelsCreatedOrder_ShouldSaveNotifyAndReturnTrue()
        {
            var clientId = Guid.NewGuid();
            var courierUserId = Guid.NewGuid();
            var order = new Order
            {
                Id = Guid.NewGuid(),
                ClientId = clientId,
                RestaurantId = Guid.NewGuid(),
                Status = OrderStatus.Created,
                Courier = new Courier { UserId = courierUserId }
            };

            _orderRepositoryMock.Setup(r => r.GetOrderWithDetailsAsync(order.Id)).ReturnsAsync(order);
            _unitOfWorkMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

            var result = await _sut.CancelOrderAsync(order.Id, clientId, UserRole.Client, null);

            Assert.True(result);
            Assert.Equal(OrderStatus.Cancelled, order.Status);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
            _notificationServiceMock.Verify(
                n => n.NotifyOrderStatusChangedAsync(order.Id, clientId, order.RestaurantId, courierUserId, "Cancelled"),
                Times.Once);
        }

        [Fact]
        public async Task CancelOrderAsync_WhenStatusTransitionIsInvalid_ShouldThrowInvalidOperationException()
        {
            var clientId = Guid.NewGuid();
            var order = new Order { Id = Guid.NewGuid(), ClientId = clientId, Status = OrderStatus.inDelivery };

            _orderRepositoryMock.Setup(r => r.GetOrderWithDetailsAsync(order.Id)).ReturnsAsync(order);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => _sut.CancelOrderAsync(order.Id, clientId, UserRole.Client, null));

            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task UpdateStatusAsync_WhenOrderNotFound_ShouldThrowKeyNotFoundException()
        {
            var orderId = Guid.NewGuid();
            _orderRepositoryMock.Setup(r => r.GetOrderWithDetailsAsync(orderId)).ReturnsAsync((Order?)null);

            await Assert.ThrowsAsync<KeyNotFoundException>(
                () => _sut.UpdateStatusAsync(orderId, OrderStatus.Confirmed, Guid.NewGuid(), UserRole.Restaurant, Guid.NewGuid()));
        }

        [Fact]
        public async Task UpdateStatusAsync_WhenClientIsNotOwner_ShouldThrowUnauthorizedAccessException()
        {
            var order = new Order { Id = Guid.NewGuid(), ClientId = Guid.NewGuid(), Status = OrderStatus.Created };
            _orderRepositoryMock.Setup(r => r.GetOrderWithDetailsAsync(order.Id)).ReturnsAsync(order);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => _sut.UpdateStatusAsync(order.Id, OrderStatus.Cancelled, Guid.NewGuid(), UserRole.Client));
        }

        [Fact]
        public async Task UpdateStatusAsync_WhenRestaurantIsNotOwner_ShouldThrowUnauthorizedAccessException()
        {
            var order = new Order { Id = Guid.NewGuid(), RestaurantId = Guid.NewGuid(), Status = OrderStatus.Created };
            _orderRepositoryMock.Setup(r => r.GetOrderWithDetailsAsync(order.Id)).ReturnsAsync(order);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => _sut.UpdateStatusAsync(order.Id, OrderStatus.Confirmed, Guid.NewGuid(), UserRole.Restaurant, Guid.NewGuid()));
        }

        [Fact]
        public async Task UpdateStatusAsync_WhenCourierNotFoundOrNotAssigned_ShouldThrowUnauthorizedAccessException()
        {
            var userId = Guid.NewGuid();
            var order = new Order { Id = Guid.NewGuid(), CourierId = Guid.NewGuid(), Status = OrderStatus.ReadyForPickup };
            _orderRepositoryMock.Setup(r => r.GetOrderWithDetailsAsync(order.Id)).ReturnsAsync(order);
            _courierRepositoryMock.Setup(r => r.GetByUserIdAsync(userId)).ReturnsAsync(new Courier { Id = Guid.NewGuid(), UserId = userId });

            await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => _sut.UpdateStatusAsync(order.Id, OrderStatus.inDelivery, userId, UserRole.Courier));
        }

        [Fact]
        public async Task UpdateStatusAsync_WhenAssignedCourierPicksUpReadyOrder_ShouldUpdateSaveAndNotify()
        {
            var userId = Guid.NewGuid();
            var courier = new Courier { Id = Guid.NewGuid(), UserId = userId };
            var order = new Order
            {
                Id = Guid.NewGuid(),
                ClientId = Guid.NewGuid(),
                RestaurantId = Guid.NewGuid(),
                CourierId = courier.Id,
                Courier = courier,
                Status = OrderStatus.ReadyForPickup
            };

            _orderRepositoryMock.Setup(r => r.GetOrderWithDetailsAsync(order.Id)).ReturnsAsync(order);
            _courierRepositoryMock.Setup(r => r.GetByUserIdAsync(userId)).ReturnsAsync(courier);
            _unitOfWorkMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

            await _sut.UpdateStatusAsync(order.Id, OrderStatus.inDelivery, userId, UserRole.Courier);

            Assert.Equal(OrderStatus.inDelivery, order.Status);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
            _notificationServiceMock.Verify(
                n => n.NotifyOrderStatusChangedAsync(order.Id, order.ClientId, order.RestaurantId, userId, "inDelivery"),
                Times.Once);
        }

        [Fact]
        public async Task UpdateStatusAsync_WhenCourierAttemptsToSetDelivered_ShouldThrowInvalidOperationException()
        {
            var userId = Guid.NewGuid();
            var courier = new Courier { Id = Guid.NewGuid(), UserId = userId };
            var order = new Order
            {
                Id = Guid.NewGuid(),
                CourierId = courier.Id,
                Courier = courier,
                Status = OrderStatus.inDelivery
            };

            _orderRepositoryMock.Setup(r => r.GetOrderWithDetailsAsync(order.Id)).ReturnsAsync(order);
            _courierRepositoryMock.Setup(r => r.GetByUserIdAsync(userId)).ReturnsAsync(courier);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => _sut.UpdateStatusAsync(order.Id, OrderStatus.Delivered, userId, UserRole.Courier));

            Assert.Equal(OrderStatus.inDelivery, order.Status);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CompleteDeliveryAsync_WhenOrderNotFound_ShouldThrowKeyNotFoundException()
        {
            var orderId = Guid.NewGuid();
            _orderRepositoryMock.Setup(r => r.GetByIdAsync(orderId)).ReturnsAsync((Order?)null);

            await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.CompleteDeliveryAsync(orderId, Guid.NewGuid()));
        }

        [Fact]
        public async Task CompleteDeliveryAsync_WhenCourierNotFound_ShouldThrowKeyNotFoundException()
        {
            var order = new Order { Id = Guid.NewGuid(), Status = OrderStatus.inDelivery };
            var userId = Guid.NewGuid();

            _orderRepositoryMock.Setup(r => r.GetByIdAsync(order.Id)).ReturnsAsync(order);
            _courierRepositoryMock.Setup(r => r.GetByUserIdAsync(userId)).ReturnsAsync((Courier?)null);

            await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.CompleteDeliveryAsync(order.Id, userId));
        }

        [Fact]
        public async Task CompleteDeliveryAsync_WhenOrderAssignedToAnotherCourier_ShouldThrowUnauthorizedAccessException()
        {
            var userId = Guid.NewGuid();
            var courier = new Courier { Id = Guid.NewGuid(), UserId = userId };
            var order = new Order { Id = Guid.NewGuid(), CourierId = Guid.NewGuid(), Status = OrderStatus.inDelivery };

            _orderRepositoryMock.Setup(r => r.GetByIdAsync(order.Id)).ReturnsAsync(order);
            _courierRepositoryMock.Setup(r => r.GetByUserIdAsync(userId)).ReturnsAsync(courier);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _sut.CompleteDeliveryAsync(order.Id, userId));
        }

        [Fact]
        public async Task CompleteDeliveryAsync_WhenValid_ShouldDeliverOrderAddCourierRewardSaveAndReturnDto()
        {
            var userId = Guid.NewGuid();
            var courier = new Courier { Id = Guid.NewGuid(), UserId = userId, CompletedOrders = 3, TotalEarnings = 20m };
            var order = new Order
            {
                Id = Guid.NewGuid(),
                ClientId = Guid.NewGuid(),
                RestaurantId = Guid.NewGuid(),
                CourierId = courier.Id,
                Status = OrderStatus.inDelivery,
                DeliveryFee = 8.50m,
                TotalAmount = 58.50m,
                CreatedAt = DateTime.UtcNow.AddMinutes(-30)
            };

            _orderRepositoryMock.Setup(r => r.GetByIdAsync(order.Id)).ReturnsAsync(order);
            _courierRepositoryMock.Setup(r => r.GetByUserIdAsync(userId)).ReturnsAsync(courier);
            _unitOfWorkMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

            var result = await _sut.CompleteDeliveryAsync(order.Id, userId);

            Assert.Equal(OrderStatus.Delivered, order.Status);
            Assert.NotNull(order.DeliveredAt);
            Assert.Equal(4, courier.CompletedOrders);
            Assert.Equal(28.50m, courier.TotalEarnings);
            Assert.Equal(order.Id, result.Id);
            Assert.Equal("Delivered", result.Status);
            Assert.Equal(8.50m, result.DeliveryFee);
            Assert.Equal(58.50m, result.TotalAmount);

            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
            _notificationServiceMock.Verify(
                n => n.NotifyOrderStatusChangedAsync(order.Id, order.ClientId, order.RestaurantId, userId, "Delivered"),
                Times.Once);
        }

        [Fact]
        public async Task CompleteDeliveryAsync_WhenOrderStatusIsNotInDelivery_ShouldThrowInvalidOperationExceptionWithoutRewardingCourier()
        {
            var userId = Guid.NewGuid();
            var courier = new Courier { Id = Guid.NewGuid(), UserId = userId, CompletedOrders = 0, TotalEarnings = 0m };
            var order = new Order { Id = Guid.NewGuid(), CourierId = courier.Id, Status = OrderStatus.ReadyForPickup, DeliveryFee = 8.50m };

            _orderRepositoryMock.Setup(r => r.GetByIdAsync(order.Id)).ReturnsAsync(order);
            _courierRepositoryMock.Setup(r => r.GetByUserIdAsync(userId)).ReturnsAsync(courier);

            await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.CompleteDeliveryAsync(order.Id, userId));

            Assert.Equal(0, courier.CompletedOrders);
            Assert.Equal(0m, courier.TotalEarnings);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GetActiveCourierOrdersAsync_WhenCourierNotFound_ShouldThrowKeyNotFoundException()
        {
            var userId = Guid.NewGuid();
            _courierRepositoryMock.Setup(r => r.GetByUserIdAsync(userId)).ReturnsAsync((Courier?)null);

            await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.GetActiveCourierOrdersAsync(userId));
        }

        [Fact]
        public async Task GetActiveCourierOrdersAsync_WhenCourierExists_ShouldReturnMappedDeliveryDtos()
        {
            var userId = Guid.NewGuid();
            var courier = new Courier { Id = Guid.NewGuid(), UserId = userId };
            var orders = new List<Order>
            {
                new()
                {
                    Id = Guid.NewGuid(),
                    DeliveryAddress = "Client St 2",
                    Status = OrderStatus.inDelivery,
                    DeliveryFee = 7.50m,
                    CreatedAt = DateTime.UtcNow,
                    Restaurant = new Restaurant { Name = "Cafe", Address = "Rest St 1", Latitude = 50.1, Longitude = 30.2 },
                    Items = new List<OrderItem> { new() { MenuItemName = "Soup", UnitPrice = 9m, Quantity = 1 } }
                }
            };

            _courierRepositoryMock.Setup(r => r.GetByUserIdAsync(userId)).ReturnsAsync(courier);
            _orderRepositoryMock.Setup(r => r.GetActiveCourierOrdersAsync(courier.Id)).ReturnsAsync(orders);

            var result = await _sut.GetActiveCourierOrdersAsync(userId);

            Assert.Single(result);
            Assert.Equal(orders[0].Id, result[0].OrderId);
            Assert.Equal("Cafe", result[0].RestaurantName);
            Assert.Equal("Rest St 1", result[0].RestaurantAddress);
            Assert.Equal(50.1, result[0].RestaurantLatitude);
            Assert.Equal(30.2, result[0].RestaurantLongitude);
            Assert.Single(result[0].OrderItems);
            Assert.Equal("Soup", result[0].OrderItems[0].Name);
        }

        [Fact]
        public async Task GetAvailableOrdersAsync_WhenOrdersExist_ShouldReturnMappedAvailableOrderDtos()
        {
            var orders = new List<Order>
            {
                new()
                {
                    Id = Guid.NewGuid(),
                    DeliveryAddress = "Dest 1",
                    Status = OrderStatus.ReadyForPickup,
                    DeliveryFee = 6.25m,
                    CreatedAt = DateTime.UtcNow,
                    Restaurant = new Restaurant { Name = "Grill", Address = "Grill Rd 5", Latitude = 49.0, Longitude = 24.0 }
                }
            };

            _orderRepositoryMock.Setup(r => r.GetAvailableOrdersAsync()).ReturnsAsync(orders);

            var result = await _sut.GetAvailableOrdersAsync();

            Assert.Single(result);
            Assert.Equal(orders[0].Id, result[0].OrderId);
            Assert.Equal("Grill", result[0].RestaurantName);
            Assert.Equal("ReadyForPickup", result[0].Status);
            Assert.Equal(6.25m, result[0].DeliveryFee);
        }

        [Fact]
        public async Task GetAvailableOrdersAsync_WhenRepositoryReturnsNull_ShouldReturnEmptyList()
        {
            _orderRepositoryMock.Setup(r => r.GetAvailableOrdersAsync()).ReturnsAsync((IReadOnlyList<Order>)null!);

            var result = await _sut.GetAvailableOrdersAsync();

            Assert.Empty(result);
        }

        [Fact]
        public async Task TakeOrderAsync_WhenCourierNotFound_ShouldThrowKeyNotFoundException()
        {
            var userId = Guid.NewGuid();
            _courierRepositoryMock.Setup(r => r.GetByUserIdAsync(userId)).ReturnsAsync((Courier?)null);

            await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.TakeOrderAsync(Guid.NewGuid(), userId));
        }

        [Fact]
        public async Task TakeOrderAsync_WhenCourierIsNotActive_ShouldThrowInvalidOperationException()
        {
            var userId = Guid.NewGuid();
            _courierRepositoryMock.Setup(r => r.GetByUserIdAsync(userId)).ReturnsAsync(new Courier { Id = Guid.NewGuid(), UserId = userId, IsActive = false });

            await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.TakeOrderAsync(Guid.NewGuid(), userId));
        }

        [Fact]
        public async Task TakeOrderAsync_WhenCourierAlreadyHasTwoActiveOrders_ShouldThrowInvalidOperationException()
        {
            var userId = Guid.NewGuid();
            var courier = new Courier { Id = Guid.NewGuid(), UserId = userId, IsActive = true };

            _courierRepositoryMock.Setup(r => r.GetByUserIdAsync(userId)).ReturnsAsync(courier);
            _orderRepositoryMock
                .Setup(r => r.GetActiveCourierOrdersAsync(courier.Id))
                .ReturnsAsync(new List<Order> { new(), new() });

            await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.TakeOrderAsync(Guid.NewGuid(), userId));
        }

        [Fact]
        public async Task TakeOrderAsync_WhenOrderNotFound_ShouldThrowKeyNotFoundException()
        {
            var userId = Guid.NewGuid();
            var orderId = Guid.NewGuid();
            var courier = new Courier { Id = Guid.NewGuid(), UserId = userId, IsActive = true };

            _courierRepositoryMock.Setup(r => r.GetByUserIdAsync(userId)).ReturnsAsync(courier);
            _orderRepositoryMock.Setup(r => r.GetActiveCourierOrdersAsync(courier.Id)).ReturnsAsync(new List<Order>());
            _orderRepositoryMock.Setup(r => r.GetOrderWithDetailsAsync(orderId)).ReturnsAsync((Order?)null);

            await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.TakeOrderAsync(orderId, userId));
        }

        [Fact]
        public async Task TakeOrderAsync_WhenValidAndCourierHasLessThanTwoOrders_ShouldAssignSaveNotifyAndReturnDeliveryDto()
        {
            var userId = Guid.NewGuid();
            var courier = new Courier { Id = Guid.NewGuid(), UserId = userId, IsActive = true };
            var order = new Order
            {
                Id = Guid.NewGuid(),
                ClientId = Guid.NewGuid(),
                RestaurantId = Guid.NewGuid(),
                DeliveryAddress = "Client St 9",
                Status = OrderStatus.ReadyForPickup,
                DeliveryFee = 9.00m,
                CreatedAt = DateTime.UtcNow,
                Restaurant = new Restaurant { Name = "Taco Place", Address = "Taco Ave 1", Latitude = 50.5, Longitude = 30.5 },
                Items = new List<OrderItem> { new() { MenuItemName = "Taco", UnitPrice = 6m, Quantity = 3 } }
            };

            _courierRepositoryMock.Setup(r => r.GetByUserIdAsync(userId)).ReturnsAsync(courier);
            _orderRepositoryMock.Setup(r => r.GetActiveCourierOrdersAsync(courier.Id)).ReturnsAsync(new List<Order> { new() });
            _orderRepositoryMock.Setup(r => r.GetOrderWithDetailsAsync(order.Id)).ReturnsAsync(order);
            _unitOfWorkMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

            var result = await _sut.TakeOrderAsync(order.Id, userId);

            Assert.Equal(courier.Id, order.CourierId);
            Assert.Equal(order.Id, result.OrderId);
            Assert.Equal("Taco Place", result.RestaurantName);
            Assert.Equal("ReadyForPickup", result.Status);
            Assert.Single(result.OrderItems);

            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
            _notificationServiceMock.Verify(
                n => n.NotifyOrderStatusChangedAsync(order.Id, order.ClientId, order.RestaurantId, userId, "ReadyForPickup"),
                Times.Once);
        }

        [Fact]
        public async Task TakeOrderAsync_WhenOrderAlreadyAssignedOrInvalidStatus_ShouldThrowInvalidOperationException()
        {
            var userId = Guid.NewGuid();
            var courier = new Courier { Id = Guid.NewGuid(), UserId = userId, IsActive = true };
            var order = new Order
            {
                Id = Guid.NewGuid(),
                CourierId = Guid.NewGuid(),
                Status = OrderStatus.ReadyForPickup,
                Restaurant = new Restaurant()
            };

            _courierRepositoryMock.Setup(r => r.GetByUserIdAsync(userId)).ReturnsAsync(courier);
            _orderRepositoryMock.Setup(r => r.GetActiveCourierOrdersAsync(courier.Id)).ReturnsAsync(new List<Order>());
            _orderRepositoryMock.Setup(r => r.GetOrderWithDetailsAsync(order.Id)).ReturnsAsync(order);

            await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.TakeOrderAsync(order.Id, userId));

            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task TakeOrderAsync_WhenConcurrencyConflictOccurs_ShouldPropagateConcurrencyExceptionAndNotNotify()
        {
            var userId = Guid.NewGuid();
            var courier = new Courier { Id = Guid.NewGuid(), UserId = userId, IsActive = true };
            var order = new Order
            {
                Id = Guid.NewGuid(),
                ClientId = Guid.NewGuid(),
                RestaurantId = Guid.NewGuid(),
                Status = OrderStatus.ReadyForPickup,
                Restaurant = new Restaurant { Name = "Cafe" }
            };

            _courierRepositoryMock.Setup(r => r.GetByUserIdAsync(userId)).ReturnsAsync(courier);
            _orderRepositoryMock.Setup(r => r.GetActiveCourierOrdersAsync(courier.Id)).ReturnsAsync(new List<Order>());
            _orderRepositoryMock.Setup(r => r.GetOrderWithDetailsAsync(order.Id)).ReturnsAsync(order);
            _unitOfWorkMock
                .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ThrowsAsync(new ConcurrencyException("Conflict"));

            await Assert.ThrowsAsync<ConcurrencyException>(() => _sut.TakeOrderAsync(order.Id, userId));

            _notificationServiceMock.Verify(
                n => n.NotifyOrderStatusChangedAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid?>(), It.IsAny<string>()),
                Times.Never);
        }
    }
}
