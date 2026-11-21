using DeliveryApp.Application.Interfaces;
using DeliveryApp.Domain.Entities;
using DeliveryApp.Domain.Enums;
using DeliveryApp.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DeliveryApp.Infrastructure.Repositories
{
    public class CourierRepository : GenericRepository<Courier>, ICourierRepository
    {
        public CourierRepository(ApplicationDbContext context) : base(context) { }

        public async Task<IReadOnlyList<Courier>> GetAvailableCouriersAsync()
        {
            return await _context.Couriers
                .Where(c => c.IsActive)
                .ToListAsync();
        }

        public async Task<Courier?> GetCourierWithActiveOrdersAsync(Guid id)
        {
            return await _context.Couriers
                .Include(c => c.Orders.Where(o => o.Status != OrderStatus.Delivered && o.Status != OrderStatus.Cancelled))
                .FirstOrDefaultAsync(c => c.Id == id);
        }

        public async Task<Courier?> GetByUserIdAsync(Guid userId)
        {
            return await _context.Couriers
                .FirstOrDefaultAsync(c => c.UserId == userId);
        }

    }
}
