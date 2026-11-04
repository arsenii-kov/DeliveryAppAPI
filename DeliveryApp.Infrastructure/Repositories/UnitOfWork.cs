using DeliveryApp.Application.Interfaces;
using DeliveryApp.Infrastructure.Data;

namespace DeliveryApp.Infrastructure.Repositories
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly ApplicationDbContext _context;

        public IOrderRepository Orders { get; }
        public IUserRepository Users { get; }
        public IRestaurantRepository Restaurants { get; }
        public ICourierRepository Couriers { get; }
        public IMenuItemRepository MenuItems { get; }

        public UnitOfWork(
        ApplicationDbContext context,
        IOrderRepository orders,
        IUserRepository users,
        IRestaurantRepository restaurants,
        ICourierRepository couriers,
        IMenuItemRepository menuItems)
        {
            _context = context;
            Orders = orders;
            Users = users;
            Restaurants = restaurants;
            Couriers = couriers;
            MenuItems = menuItems;
        }

        public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            return await _context.SaveChangesAsync(cancellationToken);
        }

        public void Dispose()
        {
            _context.Dispose();
        }
    }
}
