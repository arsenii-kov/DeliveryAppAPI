using DeliveryApp.Application.DTOs.Couriers;
using DeliveryApp.Application.Interfaces;
using DeliveryApp.Application.Services;
using DeliveryApp.Domain.Entities;
using DeliveryApp.Domain.Enums;
using Moq;

namespace DeliveryApp.Tests.Application.Services
{
    public class CourierServiceTests
    {
        private readonly Mock<IUnitOfWork> _unitOfWorkMock;
        private readonly Mock<IUserRepository> _userRepositoryMock;
        private readonly Mock<ICourierRepository> _courierRepositoryMock;
        private readonly Mock<IOrderRepository> _orderRepositoryMock;
        private readonly Mock<IOrderNotificationService> _notificationServiceMock;
        private readonly Mock<ICacheService> _cacheServiceMock;
        private readonly CourierService _sut;

        public CourierServiceTests()
        {
            _unitOfWorkMock = new Mock<IUnitOfWork>();
            _userRepositoryMock = new Mock<IUserRepository>();
            _courierRepositoryMock = new Mock<ICourierRepository>();
            _orderRepositoryMock = new Mock<IOrderRepository>();
            _notificationServiceMock = new Mock<IOrderNotificationService>();
            _cacheServiceMock = new Mock<ICacheService>();

            _unitOfWorkMock.Setup(u => u.Users).Returns(_userRepositoryMock.Object);
            _unitOfWorkMock.Setup(u => u.Couriers).Returns(_courierRepositoryMock.Object);
            _unitOfWorkMock.Setup(u => u.Orders).Returns(_orderRepositoryMock.Object);

            _sut = new CourierService(
                _unitOfWorkMock.Object,
                _notificationServiceMock.Object,
                _cacheServiceMock.Object);
        }

        [Fact]
        public async Task CreateCourierAsync_WhenUserNotFound_ShouldThrowKeyNotFoundException()
        {
            var dto = new CreateCourierDto { UserId = Guid.NewGuid(), VehicleType = VehicleType.Car };
            _userRepositoryMock.Setup(r => r.GetByIdAsync(dto.UserId)).ReturnsAsync((User?)null);

            await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.CreateCourierAsync(dto));

            _courierRepositoryMock.Verify(r => r.CreateAsync(It.IsAny<Courier>()), Times.Never);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CreateCourierAsync_WhenUserExists_ShouldCreateInactiveCourierAndReturnDto()
        {
            var userId = Guid.NewGuid();
            var dto = new CreateCourierDto { UserId = userId, VehicleType = VehicleType.Scooter };

            Courier? captured = null;
            _userRepositoryMock.Setup(r => r.GetByIdAsync(userId)).ReturnsAsync(new User { Id = userId });
            _courierRepositoryMock
                .Setup(r => r.CreateAsync(It.IsAny<Courier>()))
                .Callback<Courier>(c => captured = c)
                .Returns(Task.CompletedTask);
            _unitOfWorkMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

            var result = await _sut.CreateCourierAsync(dto);

            Assert.NotNull(captured);
            Assert.Equal(captured.Id, result.Id);
            Assert.Equal(userId, result.UserId);
            Assert.Equal(VehicleType.Scooter, result.VehicleType);
            Assert.False(result.IsActive);
            Assert.Null(result.CurrentLatitude);
            Assert.Null(result.CurrentLongitude);
            Assert.Equal(0, result.CompletedOrders);
            Assert.Equal(0m, result.TotalEarnings);

            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task GetCourierByIdAsync_WhenCourierExists_ShouldReturnMappedDto()
        {
            var courier = new Courier
            {
                Id = Guid.NewGuid(),
                UserId = Guid.NewGuid(),
                VehicleType = VehicleType.Bycycle,
                IsActive = true,
                CurrentLatitude = 50.45,
                CurrentLongitude = 30.52,
                CompletedOrders = 7,
                TotalEarnings = 95.50m
            };

            _courierRepositoryMock.Setup(r => r.GetByIdAsync(courier.Id)).ReturnsAsync(courier);

            var result = await _sut.GetCourierByIdAsync(courier.Id);

            Assert.NotNull(result);
            Assert.Equal(courier.Id, result.Id);
            Assert.Equal(courier.UserId, result.UserId);
            Assert.Equal(VehicleType.Bycycle, result.VehicleType);
            Assert.True(result.IsActive);
            Assert.Equal(50.45, result.CurrentLatitude);
            Assert.Equal(30.52, result.CurrentLongitude);
            Assert.Equal(7, result.CompletedOrders);
            Assert.Equal(95.50m, result.TotalEarnings);
        }

        [Fact]
        public async Task GetCourierByIdAsync_WhenCourierDoesNotExist_ShouldReturnNull()
        {
            var id = Guid.NewGuid();
            _courierRepositoryMock.Setup(r => r.GetByIdAsync(id)).ReturnsAsync((Courier?)null);

            var result = await _sut.GetCourierByIdAsync(id);

            Assert.Null(result);
        }

        [Fact]
        public async Task GetAvailableCouriersAsync_WhenCouriersExist_ShouldReturnMappedList()
        {
            var couriers = new List<Courier>
            {
                new() { Id = Guid.NewGuid(), UserId = Guid.NewGuid(), VehicleType = VehicleType.Foot, IsActive = true, CurrentLatitude = 50.1, CurrentLongitude = 30.2 },
                new() { Id = Guid.NewGuid(), UserId = Guid.NewGuid(), VehicleType = VehicleType.Car, IsActive = true }
            };

            _courierRepositoryMock.Setup(r => r.GetAvailableCouriersAsync()).ReturnsAsync(couriers);

            var result = await _sut.GetAvailableCouriersAsync();

            Assert.Equal(2, result.Count);
            Assert.Equal(couriers[0].Id, result[0].Id);
            Assert.Equal(VehicleType.Foot, result[0].VehicleType);
            Assert.Equal(50.1, result[0].CurrentLatitude);
            Assert.Equal(couriers[1].Id, result[1].Id);
        }

        [Fact]
        public async Task GetAvailableCouriersAsync_WhenRepositoryReturnsNull_ShouldReturnEmptyList()
        {
            _courierRepositoryMock
                .Setup(r => r.GetAvailableCouriersAsync())
                .ReturnsAsync((IReadOnlyList<Courier>)null!);

            var result = await _sut.GetAvailableCouriersAsync();

            Assert.Empty(result);
        }

        [Fact]
        public async Task ToggleWorkingStatusAsync_WhenCourierNotFound_ShouldThrowKeyNotFoundException()
        {
            var courierId = Guid.NewGuid();
            _courierRepositoryMock.Setup(r => r.GetByIdAsync(courierId)).ReturnsAsync((Courier?)null);

            await Assert.ThrowsAsync<KeyNotFoundException>(
                () => _sut.ToggleWorkingStatusAsync(courierId, Guid.NewGuid()));
        }

        [Fact]
        public async Task ToggleWorkingStatusAsync_WhenUserIsNotOwner_ShouldThrowUnauthorizedAccessException()
        {
            var courier = new Courier { Id = Guid.NewGuid(), UserId = Guid.NewGuid(), IsActive = false };
            _courierRepositoryMock.Setup(r => r.GetByIdAsync(courier.Id)).ReturnsAsync(courier);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => _sut.ToggleWorkingStatusAsync(courier.Id, Guid.NewGuid()));

            Assert.False(courier.IsActive);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task ToggleWorkingStatusAsync_WhenInactive_ShouldActivateWithoutCheckingActiveOrders()
        {
            var userId = Guid.NewGuid();
            var courier = new Courier { Id = Guid.NewGuid(), UserId = userId, IsActive = false };
            _courierRepositoryMock.Setup(r => r.GetByIdAsync(courier.Id)).ReturnsAsync(courier);
            _unitOfWorkMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

            var result = await _sut.ToggleWorkingStatusAsync(courier.Id, userId);

            Assert.True(result);
            Assert.True(courier.IsActive);
            _orderRepositoryMock.Verify(r => r.GetActiveCourierOrdersAsync(It.IsAny<Guid>()), Times.Never);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task ToggleWorkingStatusAsync_WhenActiveAndNoActiveOrders_ShouldDeactivateAndSave()
        {
            var userId = Guid.NewGuid();
            var courier = new Courier { Id = Guid.NewGuid(), UserId = userId, IsActive = true };

            _courierRepositoryMock.Setup(r => r.GetByIdAsync(courier.Id)).ReturnsAsync(courier);
            _orderRepositoryMock.Setup(r => r.GetActiveCourierOrdersAsync(courier.Id)).ReturnsAsync(new List<Order>());
            _unitOfWorkMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

            var result = await _sut.ToggleWorkingStatusAsync(courier.Id, userId);

            Assert.False(result);
            Assert.False(courier.IsActive);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task ToggleWorkingStatusAsync_WhenActiveAndHasActiveOrders_ShouldThrowInvalidOperationException()
        {
            var userId = Guid.NewGuid();
            var courier = new Courier { Id = Guid.NewGuid(), UserId = userId, IsActive = true };

            _courierRepositoryMock.Setup(r => r.GetByIdAsync(courier.Id)).ReturnsAsync(courier);
            _orderRepositoryMock
                .Setup(r => r.GetActiveCourierOrdersAsync(courier.Id))
                .ReturnsAsync(new List<Order> { new() { Id = Guid.NewGuid(), Status = OrderStatus.inDelivery } });

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => _sut.ToggleWorkingStatusAsync(courier.Id, userId));

            Assert.True(courier.IsActive);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task UpdateLocationAsync_WhenOwnerCacheMissAndCourierNotFound_ShouldThrowKeyNotFoundException()
        {
            var courierId = Guid.NewGuid();
            var dto = new UpdateCourierLocationDto { Latitude = 50.45, Longitude = 30.52 };

            _cacheServiceMock
                .Setup(c => c.GetAsync<Guid?>($"courier:owner:{courierId}", It.IsAny<CancellationToken>()))
                .ReturnsAsync((Guid?)null);
            _courierRepositoryMock.Setup(r => r.GetByIdAsync(courierId)).ReturnsAsync((Courier?)null);

            await Assert.ThrowsAsync<KeyNotFoundException>(
                () => _sut.UpdateLocationAsync(courierId, dto, Guid.NewGuid()));
        }

        [Fact]
        public async Task UpdateLocationAsync_WhenOwnerMismatchFromCache_ShouldThrowUnauthorizedAccessException()
        {
            var courierId = Guid.NewGuid();
            var realOwnerId = Guid.NewGuid();
            var otherUserId = Guid.NewGuid();
            var dto = new UpdateCourierLocationDto { Latitude = 50.45, Longitude = 30.52 };

            _cacheServiceMock
                .Setup(c => c.GetAsync<Guid?>($"courier:owner:{courierId}", It.IsAny<CancellationToken>()))
                .ReturnsAsync(realOwnerId);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => _sut.UpdateLocationAsync(courierId, dto, otherUserId));

            _courierRepositoryMock.Verify(r => r.GetByIdAsync(It.IsAny<Guid>()), Times.Never);
            _notificationServiceMock.Verify(
                n => n.NotifyCourierLocationUpdatedAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<double>(), It.IsAny<double>()),
                Times.Never);
        }

        [Fact]
        public async Task UpdateLocationAsync_WhenOwnerAndLocationCacheMiss_ShouldCacheOwnerUpdateDbAndNotifyInDeliveryOrdersOnly()
        {
            var courierId = Guid.NewGuid();
            var userId = Guid.NewGuid();
            var courier = new Courier { Id = courierId, UserId = userId };
            var dto = new UpdateCourierLocationDto { Latitude = 50.45, Longitude = 30.52 };

            var inDeliveryOrder = new Order { Id = Guid.NewGuid(), ClientId = Guid.NewGuid(), Status = OrderStatus.inDelivery };
            var cookingOrder = new Order { Id = Guid.NewGuid(), ClientId = Guid.NewGuid(), Status = OrderStatus.Cooking };

            _cacheServiceMock
                .Setup(c => c.GetAsync<Guid?>($"courier:owner:{courierId}", It.IsAny<CancellationToken>()))
                .ReturnsAsync((Guid?)null);
            _cacheServiceMock
                .Setup(c => c.GetAsync<CourierLocationCacheDto>($"courier:location:{courierId}", It.IsAny<CancellationToken>()))
                .ReturnsAsync((CourierLocationCacheDto?)null);
            _courierRepositoryMock.Setup(r => r.GetByIdAsync(courierId)).ReturnsAsync(courier);
            _orderRepositoryMock
                .Setup(r => r.GetActiveCourierOrdersAsync(courierId))
                .ReturnsAsync(new List<Order> { inDeliveryOrder, cookingOrder });
            _unitOfWorkMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

            await _sut.UpdateLocationAsync(courierId, dto, userId);

            Assert.Equal(50.45, courier.CurrentLatitude);
            Assert.Equal(30.52, courier.CurrentLongitude);

            _cacheServiceMock.Verify(
                c => c.SetAsync($"courier:owner:{courierId}", (Guid?)userId, TimeSpan.FromMinutes(10), It.IsAny<CancellationToken>()),
                Times.Once);
            _cacheServiceMock.Verify(
                c => c.SetAsync(
                    $"courier:location:{courierId}",
                    It.Is<CourierLocationCacheDto>(l => l.Latitude == 50.45 && l.Longitude == 30.52),
                    TimeSpan.FromMinutes(3),
                    It.IsAny<CancellationToken>()),
                Times.Once);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);

            _notificationServiceMock.Verify(
                n => n.NotifyCourierLocationUpdatedAsync(inDeliveryOrder.Id, inDeliveryOrder.ClientId, 50.45, 30.52),
                Times.Once);
            _notificationServiceMock.Verify(
                n => n.NotifyCourierLocationUpdatedAsync(cookingOrder.Id, It.IsAny<Guid>(), It.IsAny<double>(), It.IsAny<double>()),
                Times.Never);
        }

        [Fact]
        public async Task UpdateLocationAsync_WhenLocationAlreadyCached_ShouldUpdateCacheOnlyWithoutSavingToDb()
        {
            var courierId = Guid.NewGuid();
            var userId = Guid.NewGuid();
            var dto = new UpdateCourierLocationDto { Latitude = 50.46, Longitude = 30.53 };

            _cacheServiceMock
                .Setup(c => c.GetAsync<Guid?>($"courier:owner:{courierId}", It.IsAny<CancellationToken>()))
                .ReturnsAsync(userId);
            _cacheServiceMock
                .Setup(c => c.GetAsync<CourierLocationCacheDto>($"courier:location:{courierId}", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new CourierLocationCacheDto { Latitude = 50.45, Longitude = 30.52 });
            _orderRepositoryMock
                .Setup(r => r.GetActiveCourierOrdersAsync(courierId))
                .ReturnsAsync(new List<Order>());

            await _sut.UpdateLocationAsync(courierId, dto, userId);

            _cacheServiceMock.Verify(
                c => c.SetAsync(
                    $"courier:location:{courierId}",
                    It.Is<CourierLocationCacheDto>(l => l.Latitude == 50.46 && l.Longitude == 30.53),
                    TimeSpan.FromMinutes(3),
                    It.IsAny<CancellationToken>()),
                Times.Once);
            _courierRepositoryMock.Verify(r => r.GetByIdAsync(It.IsAny<Guid>()), Times.Never);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GetCourierLocationAsync_WhenClientHasNoInDeliveryOrderWithCourier_ShouldThrowUnauthorizedAccessException()
        {
            var courierId = Guid.NewGuid();
            var clientId = Guid.NewGuid();

            _orderRepositoryMock
                .Setup(r => r.GetActiveCourierOrdersAsync(courierId))
                .ReturnsAsync(new List<Order>
                {
                    new() { ClientId = clientId, Status = OrderStatus.ReadyForPickup },
                    new() { ClientId = Guid.NewGuid(), Status = OrderStatus.inDelivery }
                });

            await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => _sut.GetCourierLocationAsync(courierId, clientId));
        }

        [Fact]
        public async Task GetCourierLocationAsync_WhenLocationIsCached_ShouldReturnCachedLocationWithoutQueryingDb()
        {
            var courierId = Guid.NewGuid();
            var clientId = Guid.NewGuid();
            var cached = new CourierLocationCacheDto { Latitude = 50.45, Longitude = 30.52, UpdatedAt = DateTime.UtcNow };

            _orderRepositoryMock
                .Setup(r => r.GetActiveCourierOrdersAsync(courierId))
                .ReturnsAsync(new List<Order> { new() { ClientId = clientId, Status = OrderStatus.inDelivery } });
            _cacheServiceMock
                .Setup(c => c.GetAsync<CourierLocationCacheDto>($"courier:location:{courierId}", It.IsAny<CancellationToken>()))
                .ReturnsAsync(cached);

            var result = await _sut.GetCourierLocationAsync(courierId, clientId);

            Assert.Same(cached, result);
            _courierRepositoryMock.Verify(r => r.GetByIdAsync(It.IsAny<Guid>()), Times.Never);
        }

        [Fact]
        public async Task GetCourierLocationAsync_WhenCacheMiss_ShouldFallbackToDatabaseCoordinates()
        {
            var courierId = Guid.NewGuid();
            var clientId = Guid.NewGuid();
            var courier = new Courier { Id = courierId, CurrentLatitude = 49.84, CurrentLongitude = 24.03 };

            _orderRepositoryMock
                .Setup(r => r.GetActiveCourierOrdersAsync(courierId))
                .ReturnsAsync(new List<Order> { new() { ClientId = clientId, Status = OrderStatus.inDelivery } });
            _cacheServiceMock
                .Setup(c => c.GetAsync<CourierLocationCacheDto>($"courier:location:{courierId}", It.IsAny<CancellationToken>()))
                .ReturnsAsync((CourierLocationCacheDto?)null);
            _courierRepositoryMock.Setup(r => r.GetByIdAsync(courierId)).ReturnsAsync(courier);

            var result = await _sut.GetCourierLocationAsync(courierId, clientId);

            Assert.NotNull(result);
            Assert.Equal(49.84, result.Latitude);
            Assert.Equal(24.03, result.Longitude);
        }

        [Fact]
        public async Task GetCourierLocationAsync_WhenCacheMissAndCourierHasNoCoordinates_ShouldReturnNull()
        {
            var courierId = Guid.NewGuid();
            var clientId = Guid.NewGuid();
            var courier = new Courier { Id = courierId, CurrentLatitude = null, CurrentLongitude = null };

            _orderRepositoryMock
                .Setup(r => r.GetActiveCourierOrdersAsync(courierId))
                .ReturnsAsync(new List<Order> { new() { ClientId = clientId, Status = OrderStatus.inDelivery } });
            _cacheServiceMock
                .Setup(c => c.GetAsync<CourierLocationCacheDto>($"courier:location:{courierId}", It.IsAny<CancellationToken>()))
                .ReturnsAsync((CourierLocationCacheDto?)null);
            _courierRepositoryMock.Setup(r => r.GetByIdAsync(courierId)).ReturnsAsync(courier);

            var result = await _sut.GetCourierLocationAsync(courierId, clientId);

            Assert.Null(result);
        }
    }
}
