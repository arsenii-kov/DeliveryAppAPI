using DeliveryApp.Application.DTOs.Couriers;
using DeliveryApp.Application.Interfaces;
using DeliveryApp.Application.Interfaces.ServiceInterfaces;
using DeliveryApp.Domain.Entities;
using DeliveryApp.Domain.Enums;

namespace DeliveryApp.Application.Services
{
    public class CourierService : ICourierService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IOrderNotificationService _notificationService;
        private readonly ICacheService _cacheService;

        public CourierService (IUnitOfWork unitOfWork, IOrderNotificationService notificationService, ICacheService cacheService)
        {
            _unitOfWork = unitOfWork;
            _notificationService = notificationService;
            _cacheService = cacheService;
        }

        public async Task<CourierDto> CreateCourierAsync(CreateCourierDto dto)
        {
            var user = await _unitOfWork.Users.GetByIdAsync(dto.UserId);

            if (user == null)
            {
                throw new KeyNotFoundException("User not found");
            }

            var courier = new Courier
            {
                UserId = dto.UserId,
                VehicleType = dto.VehicleType,
                IsActive = false,
                CurrentLatitude = null,
                CurrentLongitude = null,
            };

            await _unitOfWork.Couriers.CreateAsync(courier);
            await _unitOfWork.SaveChangesAsync();

            return new CourierDto
            {
                Id = courier.Id,
                UserId = courier.UserId,
                VehicleType = courier.VehicleType,
                IsActive = courier.IsActive,
                CurrentLatitude = courier.CurrentLatitude,
                CurrentLongitude= courier.CurrentLongitude,
                CompletedOrders = courier.CompletedOrders,
                TotalEarnings = courier.TotalEarnings, 
            };
        }
        
        public async Task<CourierDto?> GetCourierByIdAsync(Guid id)
        {
            var courier = await _unitOfWork.Couriers.GetByIdAsync(id);

            if (courier == null)
            {
                return null;
            }

            return new CourierDto
            {
                Id = courier.Id,
                UserId = courier.UserId,
                VehicleType = courier.VehicleType,
                IsActive = courier.IsActive,
                CurrentLatitude = courier.CurrentLatitude,
                CurrentLongitude = courier.CurrentLongitude,
                CompletedOrders = courier.CompletedOrders,
                TotalEarnings = courier.TotalEarnings,
            };
        }

        public async Task<IReadOnlyList<CourierDto>> GetAvailableCouriersAsync()
        {
            var couriers = await _unitOfWork.Couriers.GetAvailableCouriersAsync();

            if (couriers == null)
            {
                return new List<CourierDto>();
            }

            return couriers.Select(c => new CourierDto
            {
                Id = c.Id,
                UserId = c.UserId,
                VehicleType = c.VehicleType,
                IsActive = c.IsActive,
                CurrentLatitude = c.CurrentLatitude,
                CurrentLongitude = c.CurrentLongitude,
            }).ToList();
        }

        public async Task<bool> ToggleWorkingStatusAsync(Guid courierId, Guid userId)
        {
            var courier = await _unitOfWork.Couriers.GetByIdAsync(courierId);

            if (courier == null)
            {
                throw new KeyNotFoundException("Courier not found");
            }

            if (courier.UserId != userId)
            {
                throw new UnauthorizedAccessException("You can only toggle status of your account.");
            }

            if (courier.IsActive)
            {
                var activeOrders = await _unitOfWork.Orders.GetActiveCourierOrdersAsync(courier.Id);

                if (activeOrders.Any())
                {
                    throw new InvalidOperationException("You cannot go offline while you have active orders.");
                }
            }

            courier.IsActive = !courier.IsActive;

            await _unitOfWork.SaveChangesAsync();
            return courier.IsActive;
        }

        public async Task UpdateLocationAsync(Guid id, UpdateCourierLocationDto dto, Guid userId)
        {
            //
            var ownerCacheKey = $"courier:owner:{id}";
            var ownerUserId = await _cacheService.GetAsync<Guid?>(ownerCacheKey);
            
            if (ownerUserId == null)
            {
                var courier = await _unitOfWork.Couriers.GetByIdAsync(id);
                if (courier == null)
                {
                    throw new KeyNotFoundException("Courier not found");
                }

                ownerUserId = courier.UserId;
                await _cacheService.SetAsync(ownerCacheKey, ownerUserId, TimeSpan.FromMinutes(10));
            }
            
            if (ownerUserId != userId)
            {
                throw new UnauthorizedAccessException("You can only update location of your own account."); 
            }

            //
            var locationCacheKey = $"courier:location:{id}";
            var existingLocation = await _cacheService.GetAsync<CourierLocationCacheDto>(locationCacheKey);

            var newLocation = new CourierLocationCacheDto
            {
                Latitude = dto.Latitude,
                Longitude = dto.Longitude,
                UpdatedAt = DateTime.UtcNow
            };

            await _cacheService.SetAsync(locationCacheKey, newLocation, TimeSpan.FromMinutes(3));

            if (existingLocation == null)
            {
                var courier = await _unitOfWork.Couriers.GetByIdAsync(id);
                if (courier != null)
                {
                    courier.CurrentLatitude = dto.Latitude;
                    courier.CurrentLongitude = dto.Longitude;
                    await _unitOfWork.SaveChangesAsync();
                }
            }

            // signalr
            var activeOrders = await _unitOfWork.Orders.GetActiveCourierOrdersAsync(id);

            foreach (var order in activeOrders.Where(o => o.Status == OrderStatus.inDelivery))
            {
                await _notificationService.NotifyCourierLocationUpdatedAsync(
                    order.Id,
                    order.ClientId,
                    dto.Latitude,
                    dto.Longitude);
            }
        }

        public async Task<CourierLocationCacheDto?> GetCourierLocationAsync(Guid courierId, Guid clientId)
        {
            var activeOrders = await _unitOfWork.Orders.GetActiveCourierOrdersAsync(courierId);

            var hasActiveOrderWithClient = activeOrders.Any(o =>
                o.ClientId == clientId &&
                o.Status == OrderStatus.inDelivery);

            if (!hasActiveOrderWithClient)
            {
                throw new UnauthorizedAccessException("You can only track a courier delivering your active order.");
            }

            //
            var locationCacheKey = $"courier:location:{courierId}";
            var cachedLocation = await _cacheService.GetAsync<CourierLocationCacheDto>(locationCacheKey);

            if (cachedLocation != null)
            {
                return cachedLocation;
            }

            //
            var courier = await _unitOfWork.Couriers.GetByIdAsync(courierId);

            if (courier == null || courier.CurrentLatitude == null || courier.CurrentLongitude == null)
            {
                return null;
            }

            return new CourierLocationCacheDto
            {
                Latitude = courier.CurrentLatitude.Value,
                Longitude = courier.CurrentLongitude.Value,
                UpdatedAt = DateTime.UtcNow
            };
        }
    }
}
