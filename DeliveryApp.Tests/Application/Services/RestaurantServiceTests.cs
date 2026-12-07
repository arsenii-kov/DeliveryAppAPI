using DeliveryApp.Application.DTOs.Restaurants;
using DeliveryApp.Application.Interfaces;
using DeliveryApp.Application.Services;
using DeliveryApp.Domain.Entities;
using Moq;

namespace DeliveryApp.Tests.Application.Services
{
    public class RestaurantServiceTests
    {
        private readonly Mock<IUnitOfWork> _unitOfWorkMock;
        private readonly Mock<IRestaurantRepository> _restaurantRepositoryMock;
        private readonly Mock<IMenuItemRepository> _menuItemRepositoryMock;
        private readonly Mock<ICacheService> _cacheServiceMock;
        private readonly RestaurantService _sut;

        public RestaurantServiceTests()
        {
            _unitOfWorkMock = new Mock<IUnitOfWork>();
            _restaurantRepositoryMock = new Mock<IRestaurantRepository>();
            _menuItemRepositoryMock = new Mock<IMenuItemRepository>();
            _cacheServiceMock = new Mock<ICacheService>();

            _unitOfWorkMock.Setup(u => u.Restaurants).Returns(_restaurantRepositoryMock.Object);
            _unitOfWorkMock.Setup(u => u.MenuItems).Returns(_menuItemRepositoryMock.Object);

            _sut = new RestaurantService(_unitOfWorkMock.Object, _cacheServiceMock.Object);
        }

        [Fact]
        public async Task GetAllRestaurantsAsync_WhenCached_ShouldReturnCachedRestaurantsWithoutQueryingRepository()
        {
            var cached = new List<RestaurantDto>
            {
                new() { Id = Guid.NewGuid(), Name = "Pizza Place", Address = "Main St 1", IsActive = true }
            };

            _cacheServiceMock
                .Setup(c => c.GetAsync<List<RestaurantDto>>("restaurants:all", It.IsAny<CancellationToken>()))
                .ReturnsAsync(cached);

            var result = await _sut.GetAllRestaurantsAsync();

            Assert.Same(cached, result);
            _restaurantRepositoryMock.Verify(r => r.GetActiveRestaurantsAsync(), Times.Never);
            _cacheServiceMock.Verify(
                c => c.SetAsync(It.IsAny<string>(), It.IsAny<List<RestaurantDto>>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task GetAllRestaurantsAsync_WhenCacheMiss_ShouldQueryRepositoryMapAndCacheFor10Minutes()
        {
            var restaurants = new List<Restaurant>
            {
                new()
                {
                    Id = Guid.NewGuid(),
                    Name = "Sushi Bar",
                    Address = "Ocean Ave 5",
                    Latitude = 50.45,
                    Longitude = 30.52,
                    IsActive = true
                }
            };

            _cacheServiceMock
                .Setup(c => c.GetAsync<List<RestaurantDto>>("restaurants:all", It.IsAny<CancellationToken>()))
                .ReturnsAsync((List<RestaurantDto>?)null);
            _restaurantRepositoryMock
                .Setup(r => r.GetActiveRestaurantsAsync())
                .ReturnsAsync(restaurants);

            var result = await _sut.GetAllRestaurantsAsync();

            Assert.Single(result);
            Assert.Equal(restaurants[0].Id, result[0].Id);
            Assert.Equal("Sushi Bar", result[0].Name);
            Assert.Equal("Ocean Ave 5", result[0].Address);
            Assert.Equal(50.45, result[0].Latitude);
            Assert.Equal(30.52, result[0].Longitude);
            Assert.True(result[0].IsActive);
            Assert.Null(result[0].MenuItems);

            _cacheServiceMock.Verify(
                c => c.SetAsync("restaurants:all", It.Is<List<RestaurantDto>>(l => l.Count == 1), TimeSpan.FromMinutes(10), It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task GetAllRestaurantsAsync_WhenRepositoryReturnsNull_ShouldReturnEmptyListAndNotCache()
        {
            _cacheServiceMock
                .Setup(c => c.GetAsync<List<RestaurantDto>>("restaurants:all", It.IsAny<CancellationToken>()))
                .ReturnsAsync((List<RestaurantDto>?)null);
            _restaurantRepositoryMock
                .Setup(r => r.GetActiveRestaurantsAsync())
                .ReturnsAsync((IReadOnlyList<Restaurant>)null!);

            var result = await _sut.GetAllRestaurantsAsync();

            Assert.Empty(result);
            _cacheServiceMock.Verify(
                c => c.SetAsync(It.IsAny<string>(), It.IsAny<List<RestaurantDto>>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task GetRestaurantByIdAsync_WhenCached_ShouldReturnCachedDtoWithoutQueryingRepository()
        {
            var id = Guid.NewGuid();
            var cached = new RestaurantDto { Id = id, Name = "Cached Cafe" };

            _cacheServiceMock
                .Setup(c => c.GetAsync<RestaurantDto>($"restaurant:{id}", It.IsAny<CancellationToken>()))
                .ReturnsAsync(cached);

            var result = await _sut.GetRestaurantByIdAsync(id);

            Assert.Same(cached, result);
            _restaurantRepositoryMock.Verify(r => r.GetRestaurantWithMenuAsync(It.IsAny<Guid>()), Times.Never);
        }

        [Fact]
        public async Task GetRestaurantByIdAsync_WhenCacheMissAndNotFound_ShouldReturnNullAndNotCache()
        {
            var id = Guid.NewGuid();
            _cacheServiceMock
                .Setup(c => c.GetAsync<RestaurantDto>($"restaurant:{id}", It.IsAny<CancellationToken>()))
                .ReturnsAsync((RestaurantDto?)null);
            _restaurantRepositoryMock
                .Setup(r => r.GetRestaurantWithMenuAsync(id))
                .ReturnsAsync((Restaurant?)null);

            var result = await _sut.GetRestaurantByIdAsync(id);

            Assert.Null(result);
            _cacheServiceMock.Verify(
                c => c.SetAsync(It.IsAny<string>(), It.IsAny<RestaurantDto>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task GetRestaurantByIdAsync_WhenCacheMissAndFoundWithMenu_ShouldMapAndCacheFor10Minutes()
        {
            var id = Guid.NewGuid();
            var menuItemId = Guid.NewGuid();
            var restaurant = new Restaurant
            {
                Id = id,
                Name = "Burger House",
                Address = "Baker St 10",
                Latitude = 49.84,
                Longitude = 24.03,
                IsActive = true,
                MenuItems = new List<MenuItem>
                {
                    new()
                    {
                        Id = menuItemId,
                        RestaurantId = id,
                        Name = "Cheeseburger",
                        Description = "Beef & cheese",
                        Price = 12.99m,
                        Category = "Burgers",
                        IsAvailable = true
                    }
                }
            };

            _cacheServiceMock
                .Setup(c => c.GetAsync<RestaurantDto>($"restaurant:{id}", It.IsAny<CancellationToken>()))
                .ReturnsAsync((RestaurantDto?)null);
            _restaurantRepositoryMock
                .Setup(r => r.GetRestaurantWithMenuAsync(id))
                .ReturnsAsync(restaurant);

            var result = await _sut.GetRestaurantByIdAsync(id);

            Assert.NotNull(result);
            Assert.Equal(id, result.Id);
            Assert.Equal("Burger House", result.Name);
            Assert.NotNull(result.MenuItems);
            Assert.Single(result.MenuItems);
            Assert.Equal(menuItemId, result.MenuItems[0].Id);
            Assert.Equal("Cheeseburger", result.MenuItems[0].Name);
            Assert.Equal(12.99m, result.MenuItems[0].Price);

            _cacheServiceMock.Verify(
                c => c.SetAsync($"restaurant:{id}", It.Is<RestaurantDto>(d => d.Id == id), TimeSpan.FromMinutes(10), It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task GetRestaurantByIdAsync_WhenMenuItemsIsNull_ShouldMapEmptyMenuItemsList()
        {
            var id = Guid.NewGuid();
            var restaurant = new Restaurant
            {
                Id = id,
                Name = "Empty Menu",
                Address = "Street 1",
                MenuItems = null!
            };

            _cacheServiceMock
                .Setup(c => c.GetAsync<RestaurantDto>($"restaurant:{id}", It.IsAny<CancellationToken>()))
                .ReturnsAsync((RestaurantDto?)null);
            _restaurantRepositoryMock
                .Setup(r => r.GetRestaurantWithMenuAsync(id))
                .ReturnsAsync(restaurant);

            var result = await _sut.GetRestaurantByIdAsync(id);

            Assert.NotNull(result);
            Assert.NotNull(result.MenuItems);
            Assert.Empty(result.MenuItems);
        }

        [Fact]
        public async Task CreateRestaurantAsync_ShouldCreateSaveInvalidateCacheAndReturnDto()
        {
            var dto = new CreateRestaurantDto
            {
                Name = "New Bistro",
                Address = "Central Sq 3",
                Latitude = 50.1,
                Longitude = 30.2
            };

            Restaurant? captured = null;
            _restaurantRepositoryMock
                .Setup(r => r.CreateAsync(It.IsAny<Restaurant>()))
                .Callback<Restaurant>(r => captured = r)
                .Returns(Task.CompletedTask);
            _unitOfWorkMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

            var result = await _sut.CreateRestaurantAsync(dto);

            Assert.NotNull(captured);
            Assert.True(captured.IsActive);
            Assert.Equal(captured.Id, result.Id);
            Assert.Equal(dto.Name, result.Name);
            Assert.Equal(dto.Address, result.Address);
            Assert.Equal(dto.Latitude, result.Latitude);
            Assert.Equal(dto.Longitude, result.Longitude);
            Assert.True(result.IsActive);
            Assert.Null(result.MenuItems);

            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
            _cacheServiceMock.Verify(c => c.RemoveAsync("restaurants:all", It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task CreateMenuItemAsync_WhenRestaurantNotFound_ShouldThrowKeyNotFoundException()
        {
            var restaurantId = Guid.NewGuid();
            var dto = new CreateMenuItemDto { Name = "Pasta", Price = 10m, Category = "Main" };

            _restaurantRepositoryMock.Setup(r => r.GetByIdAsync(restaurantId)).ReturnsAsync((Restaurant?)null);

            await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.CreateMenuItemAsync(restaurantId, dto));

            _menuItemRepositoryMock.Verify(m => m.CreateAsync(It.IsAny<MenuItem>()), Times.Never);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
            _cacheServiceMock.Verify(c => c.RemoveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CreateMenuItemAsync_WhenRestaurantExists_ShouldCreateSaveInvalidateCacheAndReturnDto()
        {
            var restaurantId = Guid.NewGuid();
            var dto = new CreateMenuItemDto
            {
                Name = "Margherita",
                Description = "Classic tomato and mozzarella",
                Price = 14.50m,
                Category = "Pizza"
            };

            MenuItem? captured = null;
            _restaurantRepositoryMock
                .Setup(r => r.GetByIdAsync(restaurantId))
                .ReturnsAsync(new Restaurant { Id = restaurantId });
            _menuItemRepositoryMock
                .Setup(m => m.CreateAsync(It.IsAny<MenuItem>()))
                .Callback<MenuItem>(m => captured = m)
                .Returns(Task.CompletedTask);
            _unitOfWorkMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

            var result = await _sut.CreateMenuItemAsync(restaurantId, dto);

            Assert.NotNull(captured);
            Assert.Equal(restaurantId, captured.RestaurantId);
            Assert.True(captured.IsAvailable);
            Assert.Equal(captured.Id, result.Id);
            Assert.Equal(dto.Name, result.Name);
            Assert.Equal(dto.Description, result.Description);
            Assert.Equal(dto.Price, result.Price);
            Assert.Equal(dto.Category, result.Category);
            Assert.True(result.IsAvailable);

            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
            _cacheServiceMock.Verify(c => c.RemoveAsync($"restaurant:{restaurantId}", It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task ToggleMenuItemAvailabilityAsync_WhenMenuItemNotFound_ShouldThrowKeyNotFoundException()
        {
            var menuItemId = Guid.NewGuid();
            _menuItemRepositoryMock.Setup(m => m.GetByIdAsync(menuItemId)).ReturnsAsync((MenuItem?)null);

            await Assert.ThrowsAsync<KeyNotFoundException>(
                () => _sut.ToggleMenuItemAvailabilityAsync(menuItemId, Guid.NewGuid()));
        }

        [Fact]
        public async Task ToggleMenuItemAvailabilityAsync_WhenBelongsToAnotherRestaurant_ShouldThrowUnauthorizedAccessException()
        {
            var menuItem = new MenuItem { Id = Guid.NewGuid(), RestaurantId = Guid.NewGuid(), IsAvailable = true };
            _menuItemRepositoryMock.Setup(m => m.GetByIdAsync(menuItem.Id)).ReturnsAsync(menuItem);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => _sut.ToggleMenuItemAvailabilityAsync(menuItem.Id, Guid.NewGuid()));

            Assert.True(menuItem.IsAvailable);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Theory]
        [InlineData(true, false)]
        [InlineData(false, true)]
        public async Task ToggleMenuItemAvailabilityAsync_WhenAuthorized_ShouldFlipAvailabilitySaveAndInvalidateCache(
            bool initialAvailability,
            bool expectedAvailability)
        {
            var restaurantId = Guid.NewGuid();
            var menuItem = new MenuItem
            {
                Id = Guid.NewGuid(),
                RestaurantId = restaurantId,
                IsAvailable = initialAvailability
            };

            _menuItemRepositoryMock.Setup(m => m.GetByIdAsync(menuItem.Id)).ReturnsAsync(menuItem);
            _unitOfWorkMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

            var result = await _sut.ToggleMenuItemAvailabilityAsync(menuItem.Id, restaurantId);

            Assert.Equal(expectedAvailability, result);
            Assert.Equal(expectedAvailability, menuItem.IsAvailable);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
            _cacheServiceMock.Verify(c => c.RemoveAsync($"restaurant:{restaurantId}", It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task UpdateMenuItemAsync_WhenMenuItemNotFound_ShouldThrowKeyNotFoundException()
        {
            var menuItemId = Guid.NewGuid();
            var dto = new UpdateMenuItemDto { Name = "Updated", Description = "Desc", Price = 20m };

            _menuItemRepositoryMock.Setup(m => m.GetByIdAsync(menuItemId)).ReturnsAsync((MenuItem?)null);

            await Assert.ThrowsAsync<KeyNotFoundException>(
                () => _sut.UpdateMenuItemAsync(menuItemId, dto, Guid.NewGuid()));
        }

        [Fact]
        public async Task UpdateMenuItemAsync_WhenBelongsToAnotherRestaurant_ShouldThrowUnauthorizedAccessException()
        {
            var menuItem = new MenuItem
            {
                Id = Guid.NewGuid(),
                RestaurantId = Guid.NewGuid(),
                Name = "Original",
                Price = 10m
            };
            var dto = new UpdateMenuItemDto { Name = "Hacked", Description = "Desc", Price = 1m };

            _menuItemRepositoryMock.Setup(m => m.GetByIdAsync(menuItem.Id)).ReturnsAsync(menuItem);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => _sut.UpdateMenuItemAsync(menuItem.Id, dto, Guid.NewGuid()));

            Assert.Equal("Original", menuItem.Name);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task UpdateMenuItemAsync_WhenAuthorized_ShouldUpdateFieldsSaveInvalidateCacheAndReturnDto()
        {
            var restaurantId = Guid.NewGuid();
            var menuItem = new MenuItem
            {
                Id = Guid.NewGuid(),
                RestaurantId = restaurantId,
                Name = "Old Name",
                Description = "Old Desc",
                Price = 10.00m,
                Category = "Pizza",
                IsAvailable = true
            };
            var dto = new UpdateMenuItemDto
            {
                Name = "New Name",
                Description = "New Desc",
                Price = 15.50m
            };

            _menuItemRepositoryMock.Setup(m => m.GetByIdAsync(menuItem.Id)).ReturnsAsync(menuItem);
            _unitOfWorkMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

            var result = await _sut.UpdateMenuItemAsync(menuItem.Id, dto, restaurantId);

            Assert.Equal(menuItem.Id, result.Id);
            Assert.Equal("New Name", result.Name);
            Assert.Equal("New Desc", result.Description);
            Assert.Equal(15.50m, result.Price);
            Assert.Equal("Pizza", result.Category);
            Assert.True(result.IsAvailable);

            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
            _cacheServiceMock.Verify(c => c.RemoveAsync($"restaurant:{restaurantId}", It.IsAny<CancellationToken>()), Times.Once);
        }
    }
}
