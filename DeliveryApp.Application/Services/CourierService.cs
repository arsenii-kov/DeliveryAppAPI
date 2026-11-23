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

        public CourierService (IUnitOfWork unitOfWork, IOrderNotificationService notificationService)
        {
            _unitOfWork = unitOfWork;
            _notificationService = notificationService;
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

            courier.IsActive = !courier.IsActive;

            await _unitOfWork.SaveChangesAsync();
            return courier.IsActive;
        }

        public async Task UpdateLocationAsync(Guid id, UpdateCourierLocationDto dto, Guid userId)
        {
            var courier = await _unitOfWork.Couriers.GetByIdAsync(id);

            if (courier == null)
            {
                throw new KeyNotFoundException("Courier not found");
            }

            if (courier.UserId != userId)
            {
                throw new UnauthorizedAccessException("You can only update location of your own account."); 
            }

            courier.CurrentLatitude = dto.Latitude;
            courier.CurrentLongitude = dto.Longitude;

            await _unitOfWork.SaveChangesAsync();

            var activeOrders = await _unitOfWork.Orders.GetActiveCourierOrdersAsync(courier.Id);

            foreach (var order in activeOrders.Where(o => o.Status == OrderStatus.inDelivery))
            {
                await _notificationService.NotifyCourierLocationUpdatedAsync(
                    order.Id,
                    order.ClientId,
                    dto.Latitude,
                    dto.Longitude);
            }
        }
    }
}
