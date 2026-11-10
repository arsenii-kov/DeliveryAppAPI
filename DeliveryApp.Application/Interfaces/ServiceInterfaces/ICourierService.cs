using DeliveryApp.Application.DTOs.Couriers;

namespace DeliveryApp.Application.Interfaces.ServiceInterfaces
{
    public interface ICourierService
    {
        Task<CourierDto> CreateCourierAsync(CreateCourierDto dto);
        Task<CourierDto?> GetCourierByIdAsync(Guid id);
        Task<IReadOnlyList<CourierDto>> GetAvailableCouriersAsync();
        Task<bool> ToggleWorkingStatusAsync (Guid id);
        Task UpdateLocationAsync (Guid id, UpdateCourierLocationDto dto);
    }
}
