using DeliveryApp.Application.DTOs.Couriers;
using DeliveryApp.Application.DTOs.Users;
using DeliveryApp.Application.Interfaces;
using DeliveryApp.Application.Interfaces.ServiceInterfaces;
using DeliveryApp.Domain.Entities;
using DeliveryApp.Domain.Enums;

namespace DeliveryApp.Application.Services
{
    public class UserService : IUserService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IJwtProvider _jwtProvider;

        public UserService(IUnitOfWork unitOfWork, IPasswordHasher passwordHasher, IJwtProvider jwtProvider)
        {
            _unitOfWork = unitOfWork;
            _passwordHasher = passwordHasher;
            _jwtProvider = jwtProvider;
        }

        public async Task<UserDto> RegisterAsync(RegisterUserDto dto)
        {
            var isExist = await _unitOfWork.Users.EmailExistsAsync(dto.Email);
            if (isExist)
            {
                throw new InvalidOperationException("User with this email already exists");
            }

            var hash = _passwordHasher.HashPassword(dto.Password);

            var newUser = new User
            {
                Name = dto.Name,
                Email = dto.Email,
                PasswordHash = hash,
                PhoneNumber = dto.PhoneNumber,
                CreatedAt = DateTime.UtcNow,
                Role = UserRole.Client,
            };

            
            await _unitOfWork.Users.CreateAsync(newUser);
            await _unitOfWork.SaveChangesAsync();

            return new UserDto
            {
                Id = newUser.Id,
                Name = newUser.Name,
                Email = newUser.Email,
                PhoneNumber = newUser.PhoneNumber,
                Role = newUser.Role,
                RestaurantId = newUser.RestaurantId,
                CreatedAt = newUser.CreatedAt,
            };
        }

        public async Task<CourierDto> RegisterCourierAsync(RegisterCourierDto dto)
        {
            var isExist = await _unitOfWork.Users.EmailExistsAsync(dto.Email);
            if (isExist)
            {
                throw new InvalidOperationException("User with this email already exists");
            }

            var hash = _passwordHasher.HashPassword(dto.Password);

            var newUser = new User
            {
                Name = dto.Name,
                Email = dto.Email,
                PasswordHash = hash,
                PhoneNumber = dto.PhoneNumber,
                CreatedAt = DateTime.UtcNow,
                Role = UserRole.Courier,
            };

            var newCourier = new Courier
            {
                UserId = newUser.Id,
                VehicleType = dto.VehicleType,
                IsActive = false,
                CurrentLatitude = null,
                CurrentLongitude = null,
            };

            await _unitOfWork.Users.CreateAsync(newUser);
            await _unitOfWork.Couriers.CreateAsync(newCourier);
            await _unitOfWork.SaveChangesAsync();

            return new CourierDto
            {
                Id = newCourier.Id,
                UserId = newCourier.UserId,
                VehicleType = newCourier.VehicleType,
                IsActive = newCourier.IsActive,
                CurrentLatitude = newCourier.CurrentLatitude,
                CurrentLongitude = newCourier.CurrentLongitude,
                CompletedOrders = newCourier.CompletedOrders,
                TotalEarnings = newCourier.TotalEarnings,
            };
        }

        public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
        {
            var user = await _unitOfWork.Users.GetByEmailAsync(dto.Email);

            if (user == null)
            {
                throw new UnauthorizedAccessException("Invalid email or password");
            }

            bool verifiedPassword = _passwordHasher.VerifyPassword(dto.Password, user.PasswordHash);

            if (!verifiedPassword)
            {
                throw new UnauthorizedAccessException("Invalid email or password");
            }

            var token = _jwtProvider.GenerateToken(user);

            return new AuthResponseDto
            {
                Token = token,
                User = new UserDto
                {
                    Id = user.Id,
                    Name = user.Name,
                    Email = user.Email,
                    PhoneNumber = user.PhoneNumber,
                    Role = user.Role,
                    RestaurantId = user.RestaurantId,
                    CreatedAt = user.CreatedAt,
                }
            };
        }

        public async Task<UserDto?> GetUserByIdAsync(Guid id)
        {
            var user = await _unitOfWork.Users.GetByIdAsync(id);

            if (user == null)
            {
                return null;
            }

            return new UserDto
            {
                Id = user.Id,
                Name = user.Name,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,
                Role = user.Role,
                RestaurantId = user.RestaurantId,
                CreatedAt = user.CreatedAt,
            };
        }

        public async Task<UserDto> UpdateUserRoleAsync(Guid userId, UpdateUserRoleDto dto)
        {
            var user = await _unitOfWork.Users.GetByIdAsync(userId);
            if (user == null)
            {
                throw new KeyNotFoundException("User not found.");
            }

            if (dto.RestaurantId.HasValue)
            {
                var restaurant = await _unitOfWork.Restaurants.GetByIdAsync(dto.RestaurantId.Value);
                if (restaurant == null)
                {
                    throw new KeyNotFoundException("Restaurant not found.");
                }
            }

            if (dto.Role == UserRole.Restaurant && !dto.RestaurantId.HasValue)
            {
                throw new InvalidOperationException("RestaurantId is required for Restaurant role.");
            }

            user.Role = dto.Role;

            if (dto.Role == UserRole.Restaurant)
            {
                user.RestaurantId = dto.RestaurantId;
            }
            else
            {
                user.RestaurantId = null;
            }

            await _unitOfWork.SaveChangesAsync();

            return new UserDto
            {
                Id = user.Id,
                Name = user.Name,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,
                Role = user.Role,
                RestaurantId = user.RestaurantId,
                CreatedAt = user.CreatedAt
            };
        }
    }
}
