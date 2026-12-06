using DeliveryApp.Application.Interfaces;
using DeliveryApp.Domain.Entities;
using DeliveryApp.Domain.Enums;
using DeliveryApp.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DeliveryApp.Infrastructure.Repositories
{
    public class OrderRepository : GenericRepository<Order>, IOrderRepository
    {

        public OrderRepository(ApplicationDbContext context) : base(context) { }

        public async Task<Order?> GetOrderWithDetailsAsync(Guid id)
        {
            return await _context.Orders
                .Include(o => o.Courier)
                .Include(o => o.Restaurant)
                .Include(o => o.Items)
                    .ThenInclude(oi => oi.MenuItem)
                .FirstOrDefaultAsync(o => o.Id == id);
        }

        public async Task<IReadOnlyList<Order>> GetOrdersByUserIdAsync(Guid userId)
        {
            return await _context.Orders
                .Include(o => o.Items)
                .Where(o => o.ClientId == userId)
                .ToListAsync();
        }

        public async Task<IReadOnlyList<Order>> GetOrdersByRestaurantIdAsync(Guid restaurantId)
        {
            return await _context.Orders
                .Include(o => o.Items)
                .Where(o => o.RestaurantId == restaurantId)
                .ToListAsync();
        }

        public async Task<IReadOnlyList<Order>> GetActiveCourierOrdersAsync(Guid courierId)
        {
            return await _context.Orders
                .AsNoTracking()
                .Include(o => o.Restaurant)
                .Include(o => o.Items)
                .Where(o => o.CourierId == courierId &&
                           (o.Status == OrderStatus.ReadyForPickup || o.Status == OrderStatus.inDelivery))
                .OrderBy(o => o.CreatedAt)
                .ToListAsync();
        }

        public async Task<IReadOnlyList<Order>> GetAvailableOrdersAsync()
        {
            return await _context.Orders
                .AsNoTracking()
                .Include(o => o.Restaurant)
                .Include(o => o.Items)
                .Where(o => o.CourierId == null &&
                            (o.Status == OrderStatus.Confirmed || o.Status == OrderStatus.Cooking || o.Status == OrderStatus.ReadyForPickup))
                .OrderBy(o => o.CreatedAt)
                .ToListAsync();
        }
    }
}
