using DeliveryApp.Application.DTOs.Users;
using DeliveryApp.Application.Interfaces;
using DeliveryApp.Application.Services;
using DeliveryApp.Domain.Entities;
using DeliveryApp.Domain.Enums;
using Moq;

namespace DeliveryApp.Tests.Application.Services
{
    public class UserServiceTests
    {
        private readonly Mock<IUnitOfWork> _unitOfWorkMock;
        private readonly Mock<IUserRepository> _userRepositoryMock;
        private readonly Mock<IRestaurantRepository> _restaurantRepositoryMock;
        private readonly Mock<ICourierRepository> _courierRepositoryMock;
        private readonly Mock<IPasswordHasher> _passwordHasherMock;
        private readonly Mock<IJwtProvider> _jwtProviderMock;
        private readonly UserService _sut;

        public UserServiceTests()
        {
            _unitOfWorkMock = new Mock<IUnitOfWork>();
            _userRepositoryMock = new Mock<IUserRepository>();
            _restaurantRepositoryMock = new Mock<IRestaurantRepository>();
            _courierRepositoryMock = new Mock<ICourierRepository>();
            _passwordHasherMock = new Mock<IPasswordHasher>();
            _jwtProviderMock = new Mock<IJwtProvider>();

            _unitOfWorkMock.Setup(u => u.Users).Returns(_userRepositoryMock.Object);
            _unitOfWorkMock.Setup(u => u.Restaurants).Returns(_restaurantRepositoryMock.Object);
            _unitOfWorkMock.Setup(u => u.Couriers).Returns(_courierRepositoryMock.Object);

            _sut = new UserService(
                _unitOfWorkMock.Object,
                _passwordHasherMock.Object,
                _jwtProviderMock.Object);
        }

        [Fact]
        public async Task RegisterAsync_WhenEmailIsUnique_ShouldHashPasswordCreateUserAndReturnDto()
        {
            var dto = new RegisterUserDto
            {
                Name = "Alice",
                Email = "alice@example.com",
                Password = "Password123!",
                PhoneNumber = "+380501234567"
            };

            User? capturedUser = null;
            _userRepositoryMock.Setup(r => r.EmailExistsAsync(dto.Email)).ReturnsAsync(false);
            _passwordHasherMock.Setup(h => h.HashPassword(dto.Password)).Returns("hashed-password");
            _userRepositoryMock
                .Setup(r => r.CreateAsync(It.IsAny<User>()))
                .Callback<User>(u => capturedUser = u)
                .Returns(Task.CompletedTask);
            _unitOfWorkMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

            var result = await _sut.RegisterAsync(dto);

            Assert.NotNull(capturedUser);
            Assert.Equal("hashed-password", capturedUser.PasswordHash);
            Assert.Equal(capturedUser.Id, result.Id);
            Assert.Equal(dto.Name, result.Name);
            Assert.Equal(dto.Email, result.Email);
            Assert.Equal(dto.PhoneNumber, result.PhoneNumber);
            Assert.Equal(UserRole.Client, result.Role);
            Assert.Null(result.RestaurantId);

            _userRepositoryMock.Verify(r => r.CreateAsync(It.IsAny<User>()), Times.Once);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task RegisterAsync_WhenEmailAlreadyExists_ShouldThrowInvalidOperationException()
        {
            var dto = new RegisterUserDto
            {
                Name = "Alice",
                Email = "existing@example.com",
                Password = "Password123!",
                PhoneNumber = "+380501234567"
            };

            _userRepositoryMock.Setup(r => r.EmailExistsAsync(dto.Email)).ReturnsAsync(true);

            await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.RegisterAsync(dto));

            _passwordHasherMock.Verify(h => h.HashPassword(It.IsAny<string>()), Times.Never);
            _userRepositoryMock.Verify(r => r.CreateAsync(It.IsAny<User>()), Times.Never);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task RegisterCourierAsync_WhenEmailIsUnique_ShouldCreateUserAndCourierAtomically()
        {
            var dto = new RegisterCourierDto
            {
                Name = "Alex",
                Email = "alex.courier@example.com",
                Password = "Password123!",
                PhoneNumber = "+380501234567",
                VehicleType = VehicleType.Scooter
            };

            User? capturedUser = null;
            Courier? capturedCourier = null;
            _userRepositoryMock.Setup(r => r.EmailExistsAsync(dto.Email)).ReturnsAsync(false);
            _passwordHasherMock.Setup(h => h.HashPassword(dto.Password)).Returns("hashed-password");
            _userRepositoryMock
                .Setup(r => r.CreateAsync(It.IsAny<User>()))
                .Callback<User>(u => capturedUser = u)
                .Returns(Task.CompletedTask);
            _courierRepositoryMock
                .Setup(r => r.CreateAsync(It.IsAny<Courier>()))
                .Callback<Courier>(c => capturedCourier = c)
                .Returns(Task.CompletedTask);
            _unitOfWorkMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(2);

            var result = await _sut.RegisterCourierAsync(dto);

            Assert.NotNull(capturedUser);
            Assert.NotNull(capturedCourier);
            Assert.Equal(UserRole.Courier, capturedUser.Role);
            Assert.Equal("hashed-password", capturedUser.PasswordHash);
            Assert.Equal(capturedUser.Id, capturedCourier.UserId);
            Assert.Equal(capturedCourier.Id, result.Id);
            Assert.Equal(capturedUser.Id, result.UserId);
            Assert.Equal(VehicleType.Scooter, result.VehicleType);
            Assert.False(result.IsActive);

            _userRepositoryMock.Verify(r => r.CreateAsync(It.IsAny<User>()), Times.Once);
            _courierRepositoryMock.Verify(r => r.CreateAsync(It.IsAny<Courier>()), Times.Once);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task RegisterCourierAsync_WhenEmailAlreadyExists_ShouldThrowInvalidOperationException()
        {
            var dto = new RegisterCourierDto
            {
                Name = "Alex",
                Email = "existing@example.com",
                Password = "Password123!",
                PhoneNumber = "+380501234567",
                VehicleType = VehicleType.Car
            };

            _userRepositoryMock.Setup(r => r.EmailExistsAsync(dto.Email)).ReturnsAsync(true);

            await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.RegisterCourierAsync(dto));

            _userRepositoryMock.Verify(r => r.CreateAsync(It.IsAny<User>()), Times.Never);
            _courierRepositoryMock.Verify(r => r.CreateAsync(It.IsAny<Courier>()), Times.Never);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task LoginAsync_WhenCredentialsAreValid_ShouldReturnAuthResponseWithTokenAndUser()
        {
            var restaurantId = Guid.NewGuid();
            var user = new User
            {
                Id = Guid.NewGuid(),
                Name = "Bob",
                Email = "bob@example.com",
                PasswordHash = "stored-hash",
                PhoneNumber = "+380509876543",
                Role = UserRole.Restaurant,
                RestaurantId = restaurantId,
                CreatedAt = DateTime.UtcNow.AddDays(-1)
            };
            var dto = new LoginDto { Email = user.Email, Password = "secret" };

            _userRepositoryMock.Setup(r => r.GetByEmailAsync(dto.Email)).ReturnsAsync(user);
            _passwordHasherMock.Setup(h => h.VerifyPassword(dto.Password, user.PasswordHash)).Returns(true);
            _jwtProviderMock.Setup(j => j.GenerateToken(user)).Returns("jwt-token-value");

            var result = await _sut.LoginAsync(dto);

            Assert.Equal("jwt-token-value", result.Token);
            Assert.NotNull(result.User);
            Assert.Equal(user.Id, result.User.Id);
            Assert.Equal(user.Name, result.User.Name);
            Assert.Equal(user.Email, result.User.Email);
            Assert.Equal(user.PhoneNumber, result.User.PhoneNumber);
            Assert.Equal(user.Role, result.User.Role);
            Assert.Equal(restaurantId, result.User.RestaurantId);
        }

        [Fact]
        public async Task LoginAsync_WhenUserNotFound_ShouldThrowUnauthorizedAccessException()
        {
            var dto = new LoginDto { Email = "missing@example.com", Password = "secret" };
            _userRepositoryMock.Setup(r => r.GetByEmailAsync(dto.Email)).ReturnsAsync((User?)null);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _sut.LoginAsync(dto));

            _passwordHasherMock.Verify(h => h.VerifyPassword(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
            _jwtProviderMock.Verify(j => j.GenerateToken(It.IsAny<User>()), Times.Never);
        }

        [Fact]
        public async Task LoginAsync_WhenPasswordIsInvalid_ShouldThrowUnauthorizedAccessException()
        {
            var user = new User
            {
                Email = "bob@example.com",
                PasswordHash = "stored-hash"
            };
            var dto = new LoginDto { Email = user.Email, Password = "wrong-password" };

            _userRepositoryMock.Setup(r => r.GetByEmailAsync(dto.Email)).ReturnsAsync(user);
            _passwordHasherMock.Setup(h => h.VerifyPassword(dto.Password, user.PasswordHash)).Returns(false);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _sut.LoginAsync(dto));

            _jwtProviderMock.Verify(j => j.GenerateToken(It.IsAny<User>()), Times.Never);
        }

        [Fact]
        public async Task GetUserByIdAsync_WhenUserExists_ShouldReturnMappedUserDto()
        {
            var user = new User
            {
                Id = Guid.NewGuid(),
                Name = "Charlie",
                Email = "charlie@example.com",
                PhoneNumber = "+380671112233",
                Role = UserRole.Client,
                RestaurantId = null,
                CreatedAt = DateTime.UtcNow
            };

            _userRepositoryMock.Setup(r => r.GetByIdAsync(user.Id)).ReturnsAsync(user);

            var result = await _sut.GetUserByIdAsync(user.Id);

            Assert.NotNull(result);
            Assert.Equal(user.Id, result.Id);
            Assert.Equal(user.Name, result.Name);
            Assert.Equal(user.Email, result.Email);
            Assert.Equal(user.PhoneNumber, result.PhoneNumber);
            Assert.Equal(user.Role, result.Role);
            Assert.Equal(user.CreatedAt, result.CreatedAt);
        }

        [Fact]
        public async Task GetUserByIdAsync_WhenUserDoesNotExist_ShouldReturnNull()
        {
            var userId = Guid.NewGuid();
            _userRepositoryMock.Setup(r => r.GetByIdAsync(userId)).ReturnsAsync((User?)null);

            var result = await _sut.GetUserByIdAsync(userId);

            Assert.Null(result);
        }

        [Fact]
        public async Task UpdateUserRoleAsync_WhenUserNotFound_ShouldThrowKeyNotFoundException()
        {
            var userId = Guid.NewGuid();
            var dto = new UpdateUserRoleDto { Role = UserRole.Courier };
            _userRepositoryMock.Setup(r => r.GetByIdAsync(userId)).ReturnsAsync((User?)null);

            await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.UpdateUserRoleAsync(userId, dto));

            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task UpdateUserRoleAsync_WhenRestaurantIdProvidedButNotFound_ShouldThrowKeyNotFoundException()
        {
            var user = new User { Id = Guid.NewGuid(), Role = UserRole.Client };
            var restaurantId = Guid.NewGuid();
            var dto = new UpdateUserRoleDto { Role = UserRole.Restaurant, RestaurantId = restaurantId };

            _userRepositoryMock.Setup(r => r.GetByIdAsync(user.Id)).ReturnsAsync(user);
            _restaurantRepositoryMock.Setup(r => r.GetByIdAsync(restaurantId)).ReturnsAsync((Restaurant?)null);

            await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.UpdateUserRoleAsync(user.Id, dto));

            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task UpdateUserRoleAsync_WhenRoleIsRestaurantWithoutRestaurantId_ShouldThrowInvalidOperationException()
        {
            var user = new User { Id = Guid.NewGuid(), Role = UserRole.Client };
            var dto = new UpdateUserRoleDto { Role = UserRole.Restaurant, RestaurantId = null };

            _userRepositoryMock.Setup(r => r.GetByIdAsync(user.Id)).ReturnsAsync(user);

            await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.UpdateUserRoleAsync(user.Id, dto));

            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task UpdateUserRoleAsync_WhenAssigningRestaurantRoleWithValidRestaurant_ShouldUpdateRoleAndRestaurantId()
        {
            var restaurantId = Guid.NewGuid();
            var user = new User
            {
                Id = Guid.NewGuid(),
                Name = "Manager",
                Email = "manager@example.com",
                Role = UserRole.Client,
                RestaurantId = null
            };
            var dto = new UpdateUserRoleDto { Role = UserRole.Restaurant, RestaurantId = restaurantId };

            _userRepositoryMock.Setup(r => r.GetByIdAsync(user.Id)).ReturnsAsync(user);
            _restaurantRepositoryMock.Setup(r => r.GetByIdAsync(restaurantId)).ReturnsAsync(new Restaurant { Id = restaurantId });
            _unitOfWorkMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

            var result = await _sut.UpdateUserRoleAsync(user.Id, dto);

            Assert.Equal(UserRole.Restaurant, user.Role);
            Assert.Equal(restaurantId, user.RestaurantId);
            Assert.Equal(UserRole.Restaurant, result.Role);
            Assert.Equal(restaurantId, result.RestaurantId);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Theory]
        [InlineData(UserRole.Client)]
        [InlineData(UserRole.Courier)]
        [InlineData(UserRole.Admin)]
        public async Task UpdateUserRoleAsync_WhenAssigningNonRestaurantRole_ShouldClearRestaurantId(UserRole targetRole)
        {
            var existingRestaurantId = Guid.NewGuid();
            var user = new User
            {
                Id = Guid.NewGuid(),
                Role = UserRole.Restaurant,
                RestaurantId = existingRestaurantId
            };
            var dto = new UpdateUserRoleDto { Role = targetRole, RestaurantId = null };

            _userRepositoryMock.Setup(r => r.GetByIdAsync(user.Id)).ReturnsAsync(user);
            _unitOfWorkMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

            var result = await _sut.UpdateUserRoleAsync(user.Id, dto);

            Assert.Equal(targetRole, user.Role);
            Assert.Null(user.RestaurantId);
            Assert.Equal(targetRole, result.Role);
            Assert.Null(result.RestaurantId);
            _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }
    }
}
